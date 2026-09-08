using System;
using CircuiTrain.Missions;

namespace CircuiTrain.UI.Data
{
    /// <summary>
    /// Supplies learner-specific progress that persists across sessions: rank, XP, which modules
    /// are unlocked, and the best result recorded per module.
    ///
    /// <para>
    /// <b>On stars and XP.</b> Neither exists in the assessment backend. <see cref="MissionManager"/>
    /// deliberately rates a learner Competent / Not Yet Competent per unit of competency and never
    /// assigns a numeric score, matching TESDA practical assessment. Stars and XP are therefore a
    /// presentation layer derived from that rating, and the derivation lives behind this interface —
    /// not inside a screen script — so the mock and the eventual real implementation compute them
    /// from the same inputs and the numbers do not change when the backend is wired in.
    /// </para>
    ///
    /// <para>Agreed derivation:</para>
    /// <list type="bullet">
    ///   <item><description>
    ///     <b>Stars (0-3):</b> <see cref="CompetencyRating.NotYetCompetent"/> scores 0.
    ///     <see cref="CompetencyRating.Competent"/> scores 1, +1 for zero hazard incidents,
    ///     +1 for finishing inside the time limit (or when the mission is untimed).
    ///   </description></item>
    ///   <item><description><b>XP:</b> 50 for completion plus 100 per star.</description></item>
    ///   <item><description>
    ///     <b>Rank thresholds:</b> 0 Trainee, 300 Apprentice Electrician, 800 Journeyman,
    ///     1500 Master Electrician.
    ///   </description></item>
    /// </list>
    /// </summary>
    public interface IPlayerProgressProvider
    {
        /// <summary>Total XP accumulated across all modules.</summary>
        int TotalXp { get; }

        /// <summary>Display name of the current rank, e.g. "Apprentice Electrician".</summary>
        string RankTitle { get; }

        /// <summary>Zero-based rank index, for rank-badge selection.</summary>
        int RankLevel { get; }

        /// <summary>Progress toward the next rank, 0-1. Returns 1 at the maximum rank.</summary>
        float RankProgress01 { get; }

        /// <summary>Whether the given module is locked, available, or already passed.</summary>
        MissionLockState GetLockState(string missionId);

        /// <summary>Best star rating earned on the module, 0-3. Returns 0 if never attempted.</summary>
        int GetStars(string missionId);

        /// <summary>
        /// Best competency rating recorded for the module, or null if it has never been attempted.
        /// The mission card renders "never attempted" and "attempted, Not Yet Competent"
        /// differently, so callers must distinguish the two rather than coalescing null.
        /// </summary>
        CompetencyRating? GetRating(string missionId);

        /// <summary>
        /// Learner-facing text explaining why a locked module is locked, e.g. "Complete Wire
        /// Termination to unlock". Returns null when the module is not locked.
        /// </summary>
        string GetUnlockRequirement(string missionId);

        /// <summary>
        /// Records the outcome of a finished attempt: updates the best star rating, awards XP, and
        /// unlocks whatever the result makes available. Raises <see cref="OnProgressChanged"/>.
        /// Called by the Results screen's Continue button.
        /// </summary>
        void RecordResult(MissionResultInfo result);

        /// <summary>
        /// Raised after any progress value changes, so screens showing rank or lock state can
        /// refresh without polling.
        /// </summary>
        event Action OnProgressChanged;
    }
}
