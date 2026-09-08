using System;
using System.Collections.Generic;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.Events;

namespace CircuiTrain.Missions
{
    /// <summary>Lifecycle state of a <see cref="MissionManager"/> training session.</summary>
    public enum MissionRunState
    {
        NotStarted,
        InProgress,
        Passed,
        Failed
    }

    /// <summary>
    /// TESDA Competency-Based Assessment outcome terminology (PACBET/CBLM practical assessment
    /// rating): a learner is rated Competent (CO) or Not Yet Competent (NYC) per unit of
    /// competency, never a numeric score. <see cref="MissionManager"/> mirrors that at the
    /// mission level rather than inventing its own pass/fail scale.
    /// </summary>
    public enum CompetencyRating
    {
        NotYetCompetent,
        Competent
    }

    /// <summary>
    /// A single step of a TESDA EIM NC II competency (e.g. "Terminate the phase conductor at the
    /// breaker" or "Achieve a live, PEC-compliant circuit"). Completed when the assigned
    /// <see cref="CircuitStateMachine"/> reaches <see cref="RequiredState"/> — and, if
    /// <see cref="RequirePecCompliance"/> is set, only while the circuit has no Critical PEC
    /// violations.
    /// </summary>
    [Serializable]
    public class MissionObjective
    {
        public string Id;

        [TextArea]
        public string Description;

        /// <summary>The CircuitStateMachine state that marks this objective complete.</summary>
        public CircuitState RequiredState = CircuitState.LiveSafe;

        /// <summary>
        /// If true, <see cref="RequiredState"/> alone isn't enough — the assigned PECRuleEngine
        /// (if any) must also report zero Critical violations. Usually redundant with a
        /// CircuitStateMachine that already has its own PEC checker wired in, but lets a mission
        /// require compliance even when the FSM doesn't gate on it itself.
        /// </summary>
        public bool RequirePecCompliance = true;

        /// <summary>Set once this objective's completion criteria have been met. Reset by <see cref="MissionManager.ResetMission"/>.</summary>
        [NonSerialized]
        public bool IsComplete;
    }

    /// <summary>UnityEvent carrying the objective that was just completed, for HUD/dashboard hooks.</summary>
    [Serializable]
    public class MissionObjectiveEvent : UnityEvent<MissionObjective> { }

    /// <summary>UnityEvent carrying the final competency rating when a mission ends (passed or failed).</summary>
    [Serializable]
    public class MissionResultEvent : UnityEvent<CompetencyRating, string> { }

    /// <summary>Payload delivered to <see cref="MissionManager.OnMissionResult"/> subscribers.</summary>
    public readonly struct MissionResultEventArgs
    {
        public readonly CompetencyRating Rating;
        public readonly string Reason;

        public MissionResultEventArgs(CompetencyRating rating, string reason)
        {
            Rating = rating;
            Reason = reason;
        }
    }

    /// <summary>
    /// Drives a TESDA EIM NC II competency training module: an ordered list of
    /// <see cref="MissionObjective"/>s checked against a <see cref="CircuitStateMachine"/> as the
    /// learner wires the rig, with an optional practical-exam time limit and a zero-tolerance
    /// count on live safety hazards (PEC Rule 2.0-series "no live hazard" criteria are typically
    /// graded pass/fail rather than partial credit). Ends the session with a
    /// <see cref="CompetencyRating"/> matching TESDA's Competent / Not Yet Competent rating scale.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("The FSM this mission listens to for objective/hazard evaluation.")]
        private CircuitStateMachine circuitStateMachine;

        [SerializeField]
        [Tooltip("Optional. Used only when an objective sets RequirePecCompliance and the FSM itself isn't already gating on PEC compliance.")]
        private PECRuleEngine pecRuleEngine;

        [Header("Mission Definition (TESDA EIM NC II competency, in order)")]
        [SerializeField]
        private string missionId;

        [SerializeField]
        private string missionTitle;

        [SerializeField]
        private List<MissionObjective> objectives = new List<MissionObjective>();

        [Header("TESDA Practical Assessment Rules")]
        [SerializeField]
        [Tooltip("Seconds allowed for the whole mission. 0 = untimed.")]
        private float timeLimitSeconds = 0f;

        [SerializeField]
        [Tooltip("How many LiveHazardous incidents are tolerated before the mission auto-fails. TESDA EIM practical exams treat live safety hazards as critical, so 0 is the typical setting.")]
        private int maxAllowedHazardIncidents = 0;

        [Header("Feedback Hooks")]
        [SerializeField]
        private UnityEvent onMissionStarted;

        [SerializeField]
        private MissionObjectiveEvent onObjectiveCompleted;

        [SerializeField]
        private MissionResultEvent onMissionCompleted;

        /// <summary>The mission's current lifecycle state.</summary>
        public MissionRunState CurrentState { get; private set; } = MissionRunState.NotStarted;

        /// <summary>Read-only view of this mission's objectives, in order.</summary>
        public IReadOnlyList<MissionObjective> Objectives => objectives;

        /// <summary>Index into <see cref="Objectives"/> of the objective currently being evaluated.</summary>
        public int CurrentObjectiveIndex { get; private set; }

        /// <summary>Seconds elapsed since <see cref="StartMission"/>, while <see cref="CurrentState"/> is InProgress.</summary>
        public float ElapsedTime { get; private set; }

        /// <summary>Number of times the circuit has gone LiveHazardous since the mission started.</summary>
        public int HazardIncidentCount { get; private set; }

        /// <summary>Human-readable reason the mission failed, or null if it hasn't failed.</summary>
        public string LastFailureReason { get; private set; }

        /// <summary>The rating awarded when the mission ended, or null while NotStarted/InProgress.</summary>
        public CompetencyRating? FinalRating { get; private set; }

        /// <summary>
        /// Raised after the mission ends (passed or failed), independent of the Inspector-wired
        /// <see cref="onMissionCompleted"/> hook — for InstructorDashboard/UIManager code
        /// subscribers.
        /// </summary>
        public event Action<MissionResultEventArgs> OnMissionResult;

        private bool isSubscribedToFsm;

        private void Awake()
        {
            if (circuitStateMachine == null)
            {
                Debug.LogWarning("[MissionManager] No CircuitStateMachine assigned — StartMission() will be a no-op until one is set.");
            }
        }

        private void OnEnable()
        {
            SubscribeToFsm();
        }

        private void OnDisable()
        {
            UnsubscribeFromFsm();
        }

        private void Update()
        {
            if (CurrentState != MissionRunState.InProgress || timeLimitSeconds <= 0f)
            {
                return;
            }

            ElapsedTime += Time.deltaTime;
            if (ElapsedTime >= timeLimitSeconds)
            {
                FailMission($"Time limit of {timeLimitSeconds:0}s exceeded (TESDA practical assessment time allotment).");
            }
        }

        /// <summary>
        /// Begins (or restarts) the mission: resets progress, timer, and hazard count, then
        /// starts listening for CircuitStateMachine transitions to evaluate objectives against.
        /// </summary>
        public void StartMission()
        {
            if (circuitStateMachine == null)
            {
                Debug.LogWarning("[MissionManager] StartMission: no CircuitStateMachine assigned — cannot start.");
                return;
            }

            foreach (var objective in objectives)
            {
                objective.IsComplete = false;
            }

            CurrentState = MissionRunState.InProgress;
            CurrentObjectiveIndex = 0;
            ElapsedTime = 0f;
            HazardIncidentCount = 0;
            LastFailureReason = null;
            FinalRating = null;

            SubscribeToFsm();

            Debug.Log($"[MissionManager] Mission '{missionTitle}' ({missionId}) started with {objectives.Count} objective(s).");
            onMissionStarted?.Invoke();
        }

        /// <summary>
        /// Resets the mission back to <see cref="MissionRunState.NotStarted"/> without starting
        /// it again — for a learner retry after a Not Yet Competent result.
        /// </summary>
        public void ResetMission()
        {
            foreach (var objective in objectives)
            {
                objective.IsComplete = false;
            }

            CurrentState = MissionRunState.NotStarted;
            CurrentObjectiveIndex = 0;
            ElapsedTime = 0f;
            HazardIncidentCount = 0;
            LastFailureReason = null;
            FinalRating = null;

            Debug.Log($"[MissionManager] Mission '{missionTitle}' ({missionId}) reset.");
        }

        private void SubscribeToFsm()
        {
            if (isSubscribedToFsm || circuitStateMachine == null)
            {
                return;
            }

            circuitStateMachine.OnStateChanged += HandleCircuitStateChanged;
            isSubscribedToFsm = true;
        }

        private void UnsubscribeFromFsm()
        {
            if (!isSubscribedToFsm || circuitStateMachine == null)
            {
                return;
            }

            circuitStateMachine.OnStateChanged -= HandleCircuitStateChanged;
            isSubscribedToFsm = false;
        }

        private void HandleCircuitStateChanged(CircuitStateChangedEventArgs args)
        {
            if (CurrentState != MissionRunState.InProgress)
            {
                return;
            }

            if (args.NewState == CircuitState.LiveHazardous)
            {
                HazardIncidentCount++;
                Debug.LogWarning($"[MissionManager] Safety hazard incident #{HazardIncidentCount} recorded: {args.Message}");

                if (HazardIncidentCount > maxAllowedHazardIncidents)
                {
                    FailMission($"Safety hazard limit exceeded ({HazardIncidentCount} incident(s), max allowed {maxAllowedHazardIncidents}): {args.Message}");
                }

                return;
            }

            EvaluateCurrentObjective(args.NewState);
        }

        private void EvaluateCurrentObjective(CircuitState currentCircuitState)
        {
            if (CurrentObjectiveIndex >= objectives.Count)
            {
                return;
            }

            var objective = objectives[CurrentObjectiveIndex];
            if (currentCircuitState != objective.RequiredState)
            {
                return;
            }

            if (objective.RequirePecCompliance && pecRuleEngine != null && !pecRuleEngine.IsCompliant(circuitStateMachine.Graph))
            {
                Debug.Log($"[MissionManager] Objective '{objective.Id}' reached {currentCircuitState} but still has Critical PEC violations — not yet complete.");
                return;
            }

            objective.IsComplete = true;
            CurrentObjectiveIndex++;

            Debug.Log($"[MissionManager] Objective '{objective.Id}' complete ({CurrentObjectiveIndex}/{objectives.Count}).");
            onObjectiveCompleted?.Invoke(objective);

            if (CurrentObjectiveIndex >= objectives.Count)
            {
                CompleteMission();
            }
        }

        private void CompleteMission()
        {
            CurrentState = MissionRunState.Passed;
            FinalRating = CompetencyRating.Competent;

            string reason = HazardIncidentCount == 0
                ? "All objectives completed with no safety hazard incidents."
                : $"All objectives completed with {HazardIncidentCount} safety hazard incident(s) (within the allowed limit of {maxAllowedHazardIncidents}).";

            Debug.Log($"[MissionManager] Mission '{missionTitle}' ({missionId}) PASSED — rating: {FinalRating}. {reason}");

            UnsubscribeFromFsm();
            onMissionCompleted?.Invoke(FinalRating.Value, reason);
            OnMissionResult?.Invoke(new MissionResultEventArgs(FinalRating.Value, reason));
        }

        private void FailMission(string reason)
        {
            CurrentState = MissionRunState.Failed;
            FinalRating = CompetencyRating.NotYetCompetent;
            LastFailureReason = reason;

            Debug.LogWarning($"[MissionManager] Mission '{missionTitle}' ({missionId}) FAILED — rating: {FinalRating}. Reason: {reason}");

            UnsubscribeFromFsm();
            onMissionCompleted?.Invoke(FinalRating.Value, reason);
            OnMissionResult?.Invoke(new MissionResultEventArgs(FinalRating.Value, reason));
        }

        /// <summary>Editor context menu hook to log current mission progress without entering Play mode UI.</summary>
        [ContextMenu("Debug/Log Mission Status")]
        private void DebugLogMissionStatus()
        {
            Debug.Log($"[MissionManager] '{missionTitle}' ({missionId}) — state: {CurrentState}, objective {CurrentObjectiveIndex}/{objectives.Count}, elapsed {ElapsedTime:0.0}s, hazards {HazardIncidentCount}.");
        }
    }
}
