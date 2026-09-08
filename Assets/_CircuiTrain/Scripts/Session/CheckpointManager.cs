using System.Collections.Generic;
using CircuiTrain.Missions;
using CircuiTrain.UI;
using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.Session
{
    /// <summary>
    /// Snapshots the attempt at defined moments so the pause overlay can offer "Retry from
    /// Checkpoint" as something distinct from "Retry Mission".
    ///
    /// <para>
    /// <b>When it captures.</b> One checkpoint at mission start, then one per completed objective
    /// step — that is the whole rule this pass. Objective completion is the only event in the
    /// session contract that reliably marks forward progress, and it maps one-to-one onto how a
    /// learner thinks about where they got to.
    /// </para>
    ///
    /// <para>
    /// <b>What a restore actually restores.</b> Objective progress, the timer, Electrical
    /// Integrity, and the hazard count — everything the assessment is scored from. It does
    /// <i>not</i> restore the 3D rig, because nothing in the project models that yet: wires, tools,
    /// and enclosure state live in the scene, not in the session provider. On a mission whose
    /// objectives are satisfied by physical work, a checkpoint restore therefore returns the
    /// learner's <i>score</i> to the checkpoint while leaving the rig as they left it. That is a
    /// real limitation, not a rounding error, and it is why <see cref="CanRestore"/> exists — the
    /// pause overlay disables the button rather than offering a restore that would half-work.
    /// </para>
    ///
    /// <para>
    /// Restoring is delegated to the session provider through <see cref="ICheckpointRestorable"/>.
    /// A provider that cannot rewind is not a failure case: <see cref="RestoreLatest"/> reports it
    /// and the caller falls back to a full retry.
    /// </para>
    /// </summary>
    public class CheckpointManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Supplies the session this manager checkpoints. Required.")]
        private UiServices services;

        [Header("Behaviour")]
        [SerializeField]
        [Tooltip("Capture a checkpoint as each objective completes. Off leaves only the mission-start checkpoint.")]
        private bool checkpointPerObjective = true;

        [SerializeField]
        [Tooltip("How many checkpoints to keep. Only the most recent is offered, but keeping a few makes the log readable when diagnosing a bad restore.")]
        private int historyLimit = 16;

        private readonly List<MissionCheckpoint> history = new List<MissionCheckpoint>();

        private ISessionStateProvider session;
        private string capturedMissionId;
        private bool isSubscribed;

        /// <summary>The checkpoint "Retry from Checkpoint" would return to, or null if there is none.</summary>
        public MissionCheckpoint Latest => history.Count > 0 ? history[history.Count - 1] : null;

        /// <summary>How many checkpoints have been captured this attempt.</summary>
        public int Count => history.Count;

        /// <summary>
        /// True when a restore would actually do something: there is a checkpoint, it belongs to
        /// the active mission, and the session can be rewound. The pause overlay disables its
        /// "Retry from Checkpoint" button when this is false.
        /// </summary>
        public bool CanRestore
        {
            get
            {
                MissionCheckpoint latest = Latest;
                return latest != null
                       && session is ICheckpointRestorable
                       && !string.IsNullOrEmpty(session.ActiveMissionId)
                       && latest.MissionId == session.ActiveMissionId;
            }
        }

        private void Awake()
        {
            if (services == null)
            {
                services = FindAnyObjectByType<UiServices>();
            }

            if (services == null)
            {
                Debug.LogError("[CheckpointManager] No UiServices available — no checkpoints will be captured.");
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            // UiServices resolves its providers in Awake and Unity does not order that against this
            // component's OnEnable. Subscribe is idempotent, so retrying here is free.
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (session == null)
            {
                return;
            }

            // The session contract has no "session started" event — only OnSessionEnded. Watching
            // the active mission id is how a new attempt is detected without adding an event that
            // every future provider would have to remember to raise.
            string active = session.ActiveMissionId;
            if (active == capturedMissionId)
            {
                return;
            }

            capturedMissionId = active;
            history.Clear();

            if (!string.IsNullOrEmpty(active) && session.RunState == MissionRunState.InProgress)
            {
                Capture("Mission start");
            }
        }

        /// <summary>
        /// Takes a checkpoint now, labelled <paramref name="label"/>. Public so a mission script can
        /// mark a checkpoint moment that is not an objective completion.
        /// </summary>
        public void Capture(string label)
        {
            if (session == null || string.IsNullOrEmpty(session.ActiveMissionId))
            {
                return;
            }

            var completed = new List<string>();
            IReadOnlyList<ObjectiveStatus> objectives = session.Objectives;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (objectives[i] != null && objectives[i].IsComplete && objectives[i].Info != null)
                {
                    completed.Add(objectives[i].Info.Id);
                }
            }

            history.Add(new MissionCheckpoint
            {
                MissionId = session.ActiveMissionId,
                Label = label,
                ObjectiveIndex = session.CurrentObjectiveIndex,
                CompletedObjectiveIds = completed,
                ElapsedSeconds = session.ElapsedSeconds,
                Integrity01 = session.ElectricalIntegrity01,
                HazardIncidentCount = session.HazardIncidentCount,
                CircuitState = session.CircuitState
            });

            while (history.Count > Mathf.Max(1, historyLimit))
            {
                history.RemoveAt(0);
            }

            Debug.Log($"[CheckpointManager] Captured '{label}' — objective {session.CurrentObjectiveIndex}, " +
                      $"integrity {session.ElectricalIntegrity01:P0}, {history.Count} in history.");
        }

        /// <summary>
        /// Rewinds the session to the most recent checkpoint. Returns false — changing nothing — if
        /// there is no checkpoint or the session cannot be rewound, so the caller can fall back to
        /// a full retry rather than leaving the learner on a pause menu that did nothing.
        /// </summary>
        public bool RestoreLatest()
        {
            MissionCheckpoint latest = Latest;
            if (latest == null)
            {
                Debug.LogWarning("[CheckpointManager] No checkpoint to restore.");
                return false;
            }

            if (!(session is ICheckpointRestorable restorable))
            {
                Debug.LogWarning($"[CheckpointManager] The active session provider " +
                                 $"('{session?.GetType().Name ?? "none"}') cannot be rewound — it does not implement " +
                                 "ICheckpointRestorable. Fall back to a full retry.");
                return false;
            }

            if (!restorable.RestoreCheckpoint(latest))
            {
                Debug.LogWarning($"[CheckpointManager] The session refused checkpoint '{latest.Label}'.");
                return false;
            }

            // Everything after the restored point is no longer reachable, so drop it — otherwise a
            // second restore would jump forward to progress the learner has just undone.
            int index = history.IndexOf(latest);
            if (index >= 0 && index < history.Count - 1)
            {
                history.RemoveRange(index + 1, history.Count - index - 1);
            }

            Debug.Log($"[CheckpointManager] Restored '{latest.Label}'.");
            return true;
        }

        /// <summary>Drops every checkpoint. Called when an attempt is abandoned or fully restarted.</summary>
        public void Clear()
        {
            history.Clear();
            capturedMissionId = null;
        }

        private void HandleObjectiveCompleted(ObjectiveStatus completed)
        {
            if (!checkpointPerObjective)
            {
                return;
            }

            int step = session != null ? session.CurrentObjectiveIndex : 0;
            string description = completed?.Info?.Description;

            // Label with the step number and, when it fits, the objective's own text — never
            // invented copy, so the pause overlay quotes the mission rather than paraphrasing it.
            string label = string.IsNullOrEmpty(description)
                ? $"Step {step} complete"
                : $"Step {step} — {description}";

            Capture(label);
        }

        private void HandleSessionEnded(MissionResultInfo result)
        {
            // The attempt is over; its checkpoints cannot be returned to. Clearing here stops a
            // stale checkpoint being offered on the next mission.
            history.Clear();
            capturedMissionId = null;
        }

        private void Subscribe()
        {
            if (isSubscribed || services == null)
            {
                return;
            }

            session = services.Session;
            if (session == null)
            {
                return;
            }

            session.OnObjectiveCompleted += HandleObjectiveCompleted;
            session.OnSessionEnded += HandleSessionEnded;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || session == null)
            {
                return;
            }

            session.OnObjectiveCompleted -= HandleObjectiveCompleted;
            session.OnSessionEnded -= HandleSessionEnded;
            isSubscribed = false;
        }
    }
}
