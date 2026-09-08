using System;
using System.Collections.Generic;
using CircuiTrain.Graph;
using CircuiTrain.Missions;
using CircuiTrain.Session;
using CircuiTrain.UI.Data;
using CircuiTrain.Validation;
using UnityEngine;

namespace CircuiTrain.UI.Mock
{
    /// <summary>
    /// Fake live-session state for the UI shell. Runs a mission timer, drains Electrical Integrity
    /// while the circuit is hazardous, and ends the session under the same conditions
    /// <see cref="MissionManager"/> uses (all objectives met, hazard allowance exceeded, or time
    /// limit reached) — but nothing behind it is real: no circuit is validated and no PEC rule is
    /// evaluated.
    ///
    /// <para>
    /// The <c>Debug*</c> methods at the bottom are what make the shell navigable without gameplay.
    /// They are <b>not</b> part of <see cref="ISessionStateProvider"/> — the HUD reads the
    /// interface, while the shell-only debug panel calls these directly. That keeps the screens
    /// clean of anything that has to be deleted when the real backend arrives.
    /// </para>
    /// </summary>
    public class MockSessionStateProvider : MonoBehaviour, ISessionStateProvider, ICheckpointRestorable
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Must implement IMissionDataProvider. Supplies the mission being attempted. Falls back to a component on this GameObject.")]
        private MonoBehaviour missionDataProviderSource;

        [Header("Simulated Behaviour")]
        [SerializeField]
        [Tooltip("Integrity lost per second while the circuit is LiveHazardous.")]
        private float hazardDrainPerSecond = 0.05f;

        [SerializeField]
        [Tooltip("Seconds a violation stays on the HUD before auto-clearing, matching UIManager's auto-dismiss.")]
        private float violationAutoClearSeconds = 5f;

        private readonly List<ObjectiveStatus> objectives = new List<ObjectiveStatus>();
        private readonly List<ToolSlotInfo> toolSlots = new List<ToolSlotInfo>();

        private IMissionDataProvider missionData;
        private MissionInfo activeMission;
        private CircuitState lastNonHazardState = CircuitState.PowerOff;
        private float violationClearAt;
        private int nextViolationIndex;

        /// <inheritdoc />
        public MissionRunState RunState { get; private set; } = MissionRunState.NotStarted;

        /// <inheritdoc />
        public string ActiveMissionId => activeMission != null ? activeMission.MissionId : null;

        /// <inheritdoc />
        public float ElapsedSeconds { get; private set; }

        /// <inheritdoc />
        public float TimeLimitSeconds => activeMission != null ? activeMission.TimeLimitSeconds : 0f;

        /// <inheritdoc />
        public CircuitState CircuitState { get; private set; } = CircuitState.PowerOff;

        /// <inheritdoc />
        public int HazardIncidentCount { get; private set; }

        /// <inheritdoc />
        public ViolationInfo ActiveViolation { get; private set; }

        /// <inheritdoc />
        public float ElectricalIntegrity01 { get; private set; } = 1f;

        /// <inheritdoc />
        public float BossHealth01
        {
            get
            {
                if (objectives.Count == 0)
                {
                    return 1f;
                }

                int completed = 0;
                foreach (var objective in objectives)
                {
                    if (objective.IsComplete)
                    {
                        completed++;
                    }
                }

                return Mathf.Clamp01(1f - (completed / (float)objectives.Count));
            }
        }

        /// <inheritdoc />
        public string BossDisplayName => activeMission != null ? activeMission.BossDisplayName : "—";

        /// <inheritdoc />
        public IReadOnlyList<ObjectiveStatus> Objectives => objectives;

        /// <inheritdoc />
        public int CurrentObjectiveIndex { get; private set; }

        /// <inheritdoc />
        public IReadOnlyList<ToolSlotInfo> ToolSlots => toolSlots;

        /// <inheritdoc />
        public int SelectedToolIndex { get; private set; } = -1;

        /// <inheritdoc />
        public MissionResultInfo Result { get; private set; }

        /// <inheritdoc />
        public event Action OnCircuitStateChanged;

        /// <inheritdoc />
        public event Action<ObjectiveStatus> OnObjectiveCompleted;

        /// <inheritdoc />
        public event Action<ViolationInfo> OnViolationRaised;

        /// <inheritdoc />
        public event Action OnViolationCleared;

        /// <inheritdoc />
        public event Action<MissionResultInfo> OnSessionEnded;

        private void Awake()
        {
            ResolveMissionData();
        }

        private void Update()
        {
            if (RunState != MissionRunState.InProgress)
            {
                return;
            }

            ElapsedSeconds += Time.deltaTime;

            if (CircuitState == CircuitState.LiveHazardous)
            {
                AdjustIntegrity(-hazardDrainPerSecond * Time.deltaTime);
            }

            if (ActiveViolation != null && Time.time >= violationClearAt)
            {
                ClearViolation();
            }

            if (ElectricalIntegrity01 <= 0f)
            {
                EndSession(CompetencyRating.NotYetCompetent, "Electrical integrity depleted — the circuit was left in a hazardous state for too long.");
                return;
            }

            if (TimeLimitSeconds > 0f && ElapsedSeconds >= TimeLimitSeconds)
            {
                EndSession(CompetencyRating.NotYetCompetent, $"Time limit of {TimeLimitSeconds:0}s exceeded (TESDA practical assessment time allotment).");
            }
        }

        /// <inheritdoc />
        public void BeginSession(string missionId)
        {
            ResolveMissionData();

            MissionInfo mission = missionData != null ? missionData.GetMission(missionId) : null;
            if (mission == null)
            {
                Debug.LogError($"[MockSessionStateProvider] BeginSession: unknown mission '{missionId}'. Session not started.");
                return;
            }

            activeMission = mission;

            objectives.Clear();
            for (int i = 0; i < mission.Objectives.Count; i++)
            {
                objectives.Add(new ObjectiveStatus
                {
                    Info = mission.Objectives[i],
                    IsComplete = false,
                    IsCurrent = i == 0
                });
            }

            BuildToolSlots(mission);

            RunState = MissionRunState.InProgress;
            CurrentObjectiveIndex = 0;
            ElapsedSeconds = 0f;
            HazardIncidentCount = 0;
            ElectricalIntegrity01 = 1f;
            CircuitState = CircuitState.PowerOff;
            lastNonHazardState = CircuitState.PowerOff;
            ActiveViolation = null;
            Result = null;
            nextViolationIndex = 0;
            SelectedToolIndex = toolSlots.Count > 0 ? 0 : -1;

            Debug.Log($"[MockSessionStateProvider] Session started — '{mission.Title}' with {objectives.Count} objective(s), " +
                      $"time limit {mission.TimeLimitSeconds:0}s, hazard allowance {mission.MaxAllowedHazardIncidents}.");

            OnCircuitStateChanged?.Invoke();
        }

        /// <inheritdoc />
        public void AbortSession()
        {
            Debug.Log($"[MockSessionStateProvider] Session aborted for '{ActiveMissionId}'.");

            RunState = MissionRunState.NotStarted;
            activeMission = null;
            objectives.Clear();
            toolSlots.Clear();
            CurrentObjectiveIndex = 0;
            ElapsedSeconds = 0f;
            HazardIncidentCount = 0;
            ElectricalIntegrity01 = 1f;
            CircuitState = CircuitState.PowerOff;
            lastNonHazardState = CircuitState.PowerOff;
            ActiveViolation = null;
            Result = null;
            SelectedToolIndex = -1;

            OnCircuitStateChanged?.Invoke();
        }

        /// <summary>
        /// Rewinds this attempt to <paramref name="checkpoint"/>, restoring objective progress,
        /// the timer, integrity, and the hazard count.
        ///
        /// <para>
        /// The mock has no world to restore, so here the snapshot is the whole of the state and
        /// the restore is exact. A real provider backed by a 3D rig will not be able to say that —
        /// see <see cref="CheckpointManager"/>.
        /// </para>
        /// </summary>
        public bool RestoreCheckpoint(MissionCheckpoint checkpoint)
        {
            if (checkpoint == null || activeMission == null)
            {
                return false;
            }

            if (checkpoint.MissionId != activeMission.MissionId)
            {
                Debug.LogWarning($"[MockSessionStateProvider] Refused a checkpoint for '{checkpoint.MissionId}' " +
                                 $"while '{activeMission.MissionId}' is active.");
                return false;
            }

            var completed = new HashSet<string>(checkpoint.CompletedObjectiveIds ?? new List<string>());

            for (int i = 0; i < objectives.Count; i++)
            {
                objectives[i].IsComplete = objectives[i].Info != null && completed.Contains(objectives[i].Info.Id);
                objectives[i].IsCurrent = i == checkpoint.ObjectiveIndex;
            }

            RunState = MissionRunState.InProgress;
            CurrentObjectiveIndex = Mathf.Clamp(checkpoint.ObjectiveIndex, 0, objectives.Count);
            ElapsedSeconds = checkpoint.ElapsedSeconds;
            ElectricalIntegrity01 = Mathf.Clamp01(checkpoint.Integrity01);
            HazardIncidentCount = checkpoint.HazardIncidentCount;
            CircuitState = checkpoint.CircuitState;
            lastNonHazardState = checkpoint.CircuitState == CircuitState.LiveHazardous
                ? CircuitState.PowerOff
                : checkpoint.CircuitState;
            Result = null;

            // The alert on screen belongs to the run being undone, so clear it rather than leaving
            // a violation banner for something that no longer happened.
            if (ActiveViolation != null)
            {
                ActiveViolation = null;
                OnViolationCleared?.Invoke();
            }

            Debug.Log($"[MockSessionStateProvider] Restored checkpoint '{checkpoint.Label}' — " +
                      $"objective {CurrentObjectiveIndex}/{objectives.Count}, integrity {ElectricalIntegrity01:P0}.");

            OnCircuitStateChanged?.Invoke();
            return true;
        }

        /// <inheritdoc />
        public void SelectTool(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= toolSlots.Count)
            {
                return;
            }

            if (!toolSlots[slotIndex].IsAvailable)
            {
                Debug.Log($"[MockSessionStateProvider] Tool slot {slotIndex} ('{toolSlots[slotIndex].DisplayName}') is not available.");
                return;
            }

            SelectedToolIndex = slotIndex;
            Debug.Log($"[MockSessionStateProvider] Tool selected: '{toolSlots[slotIndex].DisplayName}'.");
        }

        // -- Shell-only debug hooks ---------------------------------------------------------------
        // Not part of ISessionStateProvider. Called by the HUD's debug panel so the shell can be
        // driven end-to-end without gameplay. Both these methods and that panel are deleted when
        // the real backend is wired in.

        /// <summary>Marks the current objective complete and advances, ending the session once all are done.</summary>
        public void DebugCompleteCurrentObjective()
        {
            if (RunState != MissionRunState.InProgress || CurrentObjectiveIndex >= objectives.Count)
            {
                return;
            }

            ObjectiveStatus completed = objectives[CurrentObjectiveIndex];
            completed.IsComplete = true;
            completed.IsCurrent = false;

            SetCircuitState(completed.Info.RequiredState);

            CurrentObjectiveIndex++;
            if (CurrentObjectiveIndex < objectives.Count)
            {
                objectives[CurrentObjectiveIndex].IsCurrent = true;
            }

            Debug.Log($"[MockSessionStateProvider] Objective '{completed.Info.Id}' complete ({CurrentObjectiveIndex}/{objectives.Count}).");
            OnObjectiveCompleted?.Invoke(completed);

            if (CurrentObjectiveIndex >= objectives.Count)
            {
                string reason = HazardIncidentCount == 0
                    ? "All objectives completed with no safety hazard incidents."
                    : $"All objectives completed with {HazardIncidentCount} safety hazard incident(s) (within the allowed limit of {activeMission.MaxAllowedHazardIncidents}).";

                EndSession(CompetencyRating.Competent, reason);
            }
        }

        /// <summary>Raises the next canned PEC violation, counting it as a hazard incident.</summary>
        public void DebugRaiseViolation()
        {
            if (RunState != MissionRunState.InProgress)
            {
                return;
            }

            ViolationInfo violation = CannedViolations[nextViolationIndex % CannedViolations.Length];
            nextViolationIndex++;

            ActiveViolation = violation;
            violationClearAt = Time.time + violationAutoClearSeconds;

            AdjustIntegrity(-IntegrityCostFor(violation.Severity));
            SetCircuitState(Graph.CircuitState.LiveHazardous);

            HazardIncidentCount++;
            Debug.LogWarning($"[MockSessionStateProvider] Safety hazard incident #{HazardIncidentCount}: PEC-{violation.RuleNumber:00} ({violation.Severity}) {violation.RuleDescription}");

            OnViolationRaised?.Invoke(violation);

            if (activeMission != null && HazardIncidentCount > activeMission.MaxAllowedHazardIncidents)
            {
                EndSession(CompetencyRating.NotYetCompetent,
                    $"Safety hazard limit exceeded ({HazardIncidentCount} incident(s), max allowed {activeMission.MaxAllowedHazardIncidents}): {violation.RuleDescription}");
            }
        }

        /// <summary>Removes integrity directly, for exercising the bar's colour thresholds.</summary>
        public void DebugDamageIntegrity(float amount01)
        {
            if (RunState != MissionRunState.InProgress)
            {
                return;
            }

            AdjustIntegrity(-Mathf.Abs(amount01));
        }

        /// <summary>Ends the session as Competent regardless of remaining objectives.</summary>
        public void DebugForceComplete()
        {
            if (RunState != MissionRunState.InProgress)
            {
                return;
            }

            foreach (var objective in objectives)
            {
                objective.IsComplete = true;
                objective.IsCurrent = false;
            }

            CurrentObjectiveIndex = objectives.Count;
            EndSession(CompetencyRating.Competent, "Forced completion (shell debug control).");
        }

        /// <summary>Ends the session as Not Yet Competent.</summary>
        public void DebugForceFail()
        {
            if (RunState != MissionRunState.InProgress)
            {
                return;
            }

            EndSession(CompetencyRating.NotYetCompetent, "Forced failure (shell debug control).");
        }

        // -- Internals ----------------------------------------------------------------------------

        private void ClearViolation()
        {
            if (ActiveViolation == null)
            {
                return;
            }

            ActiveViolation = null;
            SetCircuitState(lastNonHazardState);

            Debug.Log("[MockSessionStateProvider] Violation cleared.");
            OnViolationCleared?.Invoke();
        }

        private void SetCircuitState(CircuitState newState)
        {
            if (newState != Graph.CircuitState.LiveHazardous)
            {
                lastNonHazardState = newState;
            }

            if (CircuitState == newState)
            {
                return;
            }

            CircuitState previous = CircuitState;
            CircuitState = newState;

            Debug.Log($"[MockSessionStateProvider] Circuit state: {previous} -> {newState}.");
            OnCircuitStateChanged?.Invoke();
        }

        private void AdjustIntegrity(float delta)
        {
            ElectricalIntegrity01 = Mathf.Clamp01(ElectricalIntegrity01 + delta);
        }

        private void EndSession(CompetencyRating rating, string reason)
        {
            int completed = 0;
            foreach (var objective in objectives)
            {
                if (objective.IsComplete)
                {
                    completed++;
                }
            }

            int stars = ProgressRules.CalculateStars(rating, HazardIncidentCount, ElapsedSeconds, TimeLimitSeconds);

            Result = new MissionResultInfo
            {
                MissionId = ActiveMissionId,
                Rating = rating,
                Reason = reason,
                StarsEarned = stars,
                XpEarned = ProgressRules.CalculateXp(rating, stars),
                FinalIntegrity01 = ElectricalIntegrity01,
                ElapsedSeconds = ElapsedSeconds,
                HazardIncidentCount = HazardIncidentCount,
                ObjectivesCompleted = completed,
                ObjectivesTotal = objectives.Count
            };

            RunState = rating == CompetencyRating.Competent ? MissionRunState.Passed : MissionRunState.Failed;
            ActiveViolation = null;

            Debug.Log($"[MockSessionStateProvider] Session ended — {rating}, {stars} star(s), {Result.XpEarned} XP. {reason}");
            OnSessionEnded?.Invoke(Result);
        }

        private void BuildToolSlots(MissionInfo mission)
        {
            toolSlots.Clear();

            foreach (var tool in mission.RequiredTools)
            {
                toolSlots.Add(new ToolSlotInfo
                {
                    ToolId = tool.Id,
                    DisplayName = tool.DisplayName,
                    Icon = tool.Icon,
                    IsAvailable = true
                });
            }

            // Pad to six slots so the HUD quick-bar keeps a stable width across missions.
            while (toolSlots.Count < 6)
            {
                toolSlots.Add(new ToolSlotInfo
                {
                    ToolId = $"tool-empty-{toolSlots.Count}",
                    DisplayName = "—",
                    Icon = null,
                    IsAvailable = false
                });
            }
        }

        private void ResolveMissionData()
        {
            if (missionData != null)
            {
                return;
            }

            if (missionDataProviderSource == null)
            {
                missionDataProviderSource = GetComponent<MockMissionDataProvider>();
            }

            missionData = missionDataProviderSource as IMissionDataProvider;

            if (missionData == null)
            {
                Debug.LogError("[MockSessionStateProvider] No IMissionDataProvider available — sessions cannot start.");
            }
        }

        private static float IntegrityCostFor(ViolationSeverity severity)
        {
            switch (severity)
            {
                case ViolationSeverity.Warning:
                    return 0.05f;
                case ViolationSeverity.Major:
                    return 0.15f;
                case ViolationSeverity.Critical:
                default:
                    return 0.30f;
            }
        }

        /// <summary>
        /// The six violations <see cref="PECRuleEngine"/> can actually produce, with its exact rule
        /// numbers, descriptions, and severities. Note that the engine has no Warning-severity rule
        /// today — every rule is Critical except Open Neutral, which is Major — so the HUD's
        /// warning colour path is currently unreachable from the real backend.
        /// </summary>
        private static readonly ViolationInfo[] CannedViolations =
        {
            new ViolationInfo
            {
                RuleNumber = 1,
                RuleDescription = "Wire Gauge vs Load (PEC Art. 2.20 — branch-circuit conductor ampacity)",
                ViolationType = PecViolationType.OverloadedConductor,
                Severity = ViolationSeverity.Critical,
                Details = "Device 'outlet-01' draws 22A over a Awg14 conductor rated for 15A.",
                FaultNodeId = "outlet-01"
            },
            new ViolationInfo
            {
                RuleNumber = 6,
                RuleDescription = "Open Neutral (PEC Art. 3.0 — continuity of the grounded conductor)",
                ViolationType = PecViolationType.OpenNeutral,
                Severity = ViolationSeverity.Major,
                Details = "Device 'fixture-02' has no continuous Neutral-conductor path back to the neutral busbar.",
                FaultNodeId = "fixture-02"
            },
            new ViolationInfo
            {
                RuleNumber = 2,
                RuleDescription = "Reverse Polarity (PEC Art. 2.00 — polarity of connections)",
                ViolationType = PecViolationType.ReversePolarity,
                Severity = ViolationSeverity.Critical,
                Details = "Terminal 'term-hot-01' expects Line but is wired with a Neutral conductor.",
                FaultNodeId = "term-hot-01"
            },
            new ViolationInfo
            {
                RuleNumber = 3,
                RuleDescription = "Missing Ground (PEC Art. 2.50 — equipment grounding conductor required)",
                ViolationType = PecViolationType.MissingGround,
                Severity = ViolationSeverity.Critical,
                Details = "No equipment grounding conductor (Ground edge) found anywhere in the circuit.",
                FaultNodeId = "panel-main"
            },
            new ViolationInfo
            {
                RuleNumber = 5,
                RuleDescription = "Improper Breaker Sizing (PEC Art. 2.30 — OCPD rating vs conductor ampacity)",
                ViolationType = PecViolationType.OversizedBreaker,
                Severity = ViolationSeverity.Critical,
                Details = "Breaker 'brk-01' is rated 30A, exceeding the 15A ampacity of the Awg14 conductor it protects.",
                FaultNodeId = "brk-01"
            },
            new ViolationInfo
            {
                RuleNumber = 4,
                RuleDescription = "Unprotected Branch Circuit (PEC Art. 2.30 — overcurrent protection required)",
                ViolationType = PecViolationType.UnprotectedCircuit,
                Severity = ViolationSeverity.Critical,
                Details = "No circuit breaker or fuse (Protection node) found in the circuit.",
                FaultNodeId = "panel-main"
            }
        };
    }
}
