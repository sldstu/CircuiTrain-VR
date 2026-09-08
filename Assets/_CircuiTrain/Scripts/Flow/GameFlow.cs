using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.Flow
{
    /// <summary>
    /// Single-scene-swap router. Main is the home hub (map, briefing, results). Starting a mission
    /// loads that mission's own scene; finishing loads Main back. Static fields survive a single
    /// scene load, so they carry the little state we need across the swap.
    /// </summary>
    public static class GameFlow
    {
        public const string HubScene = "Main";

        public static string PendingMissionId { get; private set; }
        public static string ReturnLocationId { get; private set; }
        public static bool HasResult { get; private set; }
        public static bool LastMissionPassed { get; private set; }

        /// <summary>Scene name for a mission id, or null if it has no dedicated scene yet.</summary>
        public static string SceneForMission(string missionId)
        {
            if (string.IsNullOrEmpty(missionId)) return null;
            if (missionId.Contains("basic-tools")) return "Mission_ToolWorkshop";
            if (missionId.Contains("electrical-symbols")) return "Mission_Blueprint";
            if (missionId.Contains("wire-termination")) return "Mission_WireTermination";
            return null;
        }

        public static bool HasSceneFor(string missionId)
        {
            return !string.IsNullOrEmpty(SceneForMission(missionId));
        }

        public static void StartMission(string missionId, string locationId)
        {
            string scene = SceneForMission(missionId);
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogWarning("[GameFlow] No scene mapped for mission '" + missionId + "'.");
                return;
            }
            PendingMissionId = missionId;
            ReturnLocationId = locationId;
            HasResult = false;
            Debug.Log("[GameFlow] Loading mission scene '" + scene + "' for '" + missionId + "'.");
            SceneManager.LoadScene(scene);
        }

        public static void ClearResult() { HasResult = false; }

        public static void ReturnToHub(bool passed)
        {
            LastMissionPassed = passed;
            HasResult = true;
            Debug.Log("[GameFlow] Returning to hub. passed=" + passed);
            SceneManager.LoadScene(HubScene);
        }
    }
}
