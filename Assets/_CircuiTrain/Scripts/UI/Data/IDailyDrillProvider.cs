using System.Collections.Generic;

namespace CircuiTrain.UI.Data
{
    /// <summary>
    /// Supplies the short "Daily Drills" list shown on the Hub screen: a handful of objectives
    /// pulled out of the module catalog and offered as the day's practice.
    ///
    /// <para>
    /// This is deliberately thin. Drills are not a separate authored content type — every drill
    /// points at a real <see cref="ObjectiveInfo"/> inside a real <see cref="MissionInfo"/>, so the
    /// Hub can never show a task the learner cannot actually go and do. A drill is a *selection*
    /// over the catalog, not new copy.
    /// </para>
    ///
    /// <para>
    /// The shipping implementation is <c>StaticDailyDrillProvider</c>, which picks the same set
    /// for a given calendar day rather than rotating randomly per launch. Per the adviser's note,
    /// a static list is acceptable for this pass; the interface exists so a server-driven or
    /// progress-aware selection can replace it without touching the Hub screen.
    /// </para>
    /// </summary>
    public interface IDailyDrillProvider
    {
        /// <summary>
        /// The day's drills, in display order. Never null; returns an empty list when no catalog
        /// is available rather than null.
        /// </summary>
        IReadOnlyList<DailyDrillInfo> GetTodaysDrills();

        /// <summary>
        /// Learner-facing label for the period the current drill set covers, e.g. "Today" or
        /// "Week 3". Shown as the Daily Drills panel's subheading.
        /// </summary>
        string PeriodLabel { get; }
    }

    /// <summary>
    /// One entry in the Daily Drills list. Every field is resolved from the module catalog — this
    /// type carries no authored copy of its own.
    /// </summary>
    public sealed class DailyDrillInfo
    {
        /// <summary>The module this drill is drawn from. Used to launch it from the Hub.</summary>
        public string MissionId;

        /// <summary>Display title of the source module, e.g. "Wire Termination".</summary>
        public string MissionTitle;

        /// <summary>Id of the specific objective being drilled, matching <see cref="ObjectiveInfo.Id"/>.</summary>
        public string ObjectiveId;

        /// <summary>
        /// The objective's own description, verbatim from the catalog. This is the drill's task
        /// text — nothing is paraphrased here.
        /// </summary>
        public string ObjectiveDescription;

        /// <summary>
        /// True once the learner has passed the source module. Drills are practice, so a completed
        /// one is still selectable; it just renders as already done.
        /// </summary>
        public bool IsComplete;
    }
}
