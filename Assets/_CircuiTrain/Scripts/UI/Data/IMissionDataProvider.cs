using System.Collections.Generic;

namespace CircuiTrain.UI.Data
{
    /// <summary>
    /// Supplies the static training-module catalog: what modules exist, and what each one contains.
    /// Nothing here changes during a session — learner-specific state (lock status, stars, ratings)
    /// belongs to <see cref="IPlayerProgressProvider"/>, and live run state to
    /// <see cref="ISessionStateProvider"/>.
    ///
    /// Implemented by <c>MockMissionDataProvider</c> for the UI shell. A real implementation will
    /// read from a persistent catalog asset — note that no such catalog exists in the project yet
    /// (<see cref="CircuiTrain.Missions.MissionManager"/> is a per-mission component with
    /// Inspector-authored objectives, with nothing that enumerates all modules).
    /// </summary>
    public interface IMissionDataProvider
    {
        /// <summary>
        /// Every training module, in the order they should appear on the Mission Select grid.
        /// Never null; returns an empty list rather than null when no catalog is configured.
        /// </summary>
        IReadOnlyList<MissionInfo> GetAllMissions();

        /// <summary>
        /// Looks up a single module by id, or returns null if <paramref name="missionId"/> is
        /// unknown. Callers must handle null — the Briefing and Results screens both resolve a
        /// mission from an id carried across a screen transition.
        /// </summary>
        MissionInfo GetMission(string missionId);

        /// <summary>
        /// Every training module, in the order their map locations appear. Never null; returns an
        /// empty list when no catalog is configured.
        /// </summary>
        IReadOnlyList<ModuleInfo> GetAllModules();

        /// <summary>
        /// Looks up a single module by id, or returns null if <paramref name="moduleId"/> is
        /// unknown. Callers must handle null.
        /// </summary>
        ModuleInfo GetModule(string moduleId);
    }
}
