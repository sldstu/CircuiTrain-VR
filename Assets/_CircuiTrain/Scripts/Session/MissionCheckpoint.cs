using System.Collections.Generic;
using CircuiTrain.Graph;

namespace CircuiTrain.Session
{
    /// <summary>
    /// An immutable snapshot of an attempt at one moment, taken by <see cref="CheckpointManager"/>
    /// and consumed by "Retry from Checkpoint".
    ///
    /// <para>
    /// This records assessment-relevant state only — how far through the objectives the learner
    /// was, and what it had cost them. It deliberately does not snapshot the 3D rig (wire
    /// positions, tool placement, enclosure contents). Restoring the world is a much larger
    /// problem, and pretending to solve it here would produce a checkpoint that silently restores
    /// the score but not the scene. See <see cref="CheckpointManager"/> for what a restore does
    /// and does not put back.
    /// </para>
    /// </summary>
    public sealed class MissionCheckpoint
    {
        /// <summary>Which mission this checkpoint belongs to. A restore is refused if it does not match the active mission.</summary>
        public string MissionId;

        /// <summary>
        /// Learner-facing label, e.g. "Mission start" or "Step 2 complete". Shown on the pause
        /// overlay so "Retry from Checkpoint" says what it will actually return to.
        /// </summary>
        public string Label;

        /// <summary>Index into the objective list that evaluation resumes at.</summary>
        public int ObjectiveIndex;

        /// <summary>Ids of the objectives already complete at the moment of capture.</summary>
        public IReadOnlyList<string> CompletedObjectiveIds;

        /// <summary>Seconds elapsed at capture. A restore rewinds the timer to this.</summary>
        public float ElapsedSeconds;

        /// <summary>Electrical Integrity at capture, 0-1.</summary>
        public float Integrity01;

        /// <summary>Hazard incidents recorded at capture.</summary>
        public int HazardIncidentCount;

        /// <summary>Circuit state at capture.</summary>
        public CircuitState CircuitState;
    }

    /// <summary>
    /// Implemented by a session provider that can be rewound to a <see cref="MissionCheckpoint"/>.
    ///
    /// <para>
    /// Kept off <see cref="CircuiTrain.UI.Data.ISessionStateProvider"/> on purpose. That interface
    /// is the read-side contract every screen depends on, and not every future implementation will
    /// be able to rewind — a provider driven by a live 3D rig may only be able to restart. A
    /// provider that cannot restore simply does not implement this, and
    /// <see cref="CheckpointManager"/> falls back to a full restart and says so.
    /// </para>
    /// </summary>
    public interface ICheckpointRestorable
    {
        /// <summary>
        /// Rewinds the attempt to <paramref name="checkpoint"/>. Returns false if the checkpoint
        /// does not apply (wrong mission, no active session), leaving state untouched.
        /// </summary>
        bool RestoreCheckpoint(MissionCheckpoint checkpoint);
    }
}
