using System;
using System.Collections.Generic;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI.Mock
{
    /// <summary>
    /// Picks the day's drills out of the module catalog. Not a mock in the sense the other
    /// providers here are — it holds no invented data at all. Every drill it returns is a real
    /// objective from a real module, so the Hub's Daily Drills panel cannot drift away from what
    /// the learner can actually go and play.
    ///
    /// <para>
    /// Selection is a deterministic walk over the catalog seeded by the calendar date, so the list
    /// is stable for a whole day and across Editor restarts, and different from one day to the
    /// next. It is not random per launch — a list that reshuffles every time Play is pressed reads
    /// as a bug during a demo.
    /// </para>
    ///
    /// <para>
    /// Per the adviser's note that a static list is acceptable for this pass, nothing here tracks
    /// per-drill completion independently: a drill reports complete when its source module has
    /// been passed. A later implementation can record per-objective drill attempts behind
    /// <see cref="IDailyDrillProvider"/> without the Hub screen changing.
    /// </para>
    /// </summary>
    public class StaticDailyDrillProvider : MonoBehaviour, IDailyDrillProvider
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Must implement IMissionDataProvider. Supplies the catalog drills are drawn from. Falls back to a component on this GameObject.")]
        private MonoBehaviour missionDataProviderSource;

        [SerializeField]
        [Tooltip("Must implement IPlayerProgressProvider. Used only to mark a drill complete when its module has been passed. Optional — drills render as incomplete without it.")]
        private MonoBehaviour playerProgressProviderSource;

        [Header("Selection")]
        [SerializeField]
        [Tooltip("How many drills the Hub lists. The panel is sized for three.")]
        private int drillCount = 3;

        [SerializeField]
        [Tooltip("Skip modules the learner has not unlocked yet. Off shows the same list to everyone, which is easier to demo.")]
        private bool unlockedOnly;

        private readonly List<DailyDrillInfo> drills = new List<DailyDrillInfo>();

        private IMissionDataProvider missionData;
        private IPlayerProgressProvider progress;
        private int builtForDay = int.MinValue;

        /// <inheritdoc />
        public string PeriodLabel => "Today";

        private void Awake()
        {
            missionData = Resolve<IMissionDataProvider>(missionDataProviderSource);
            progress = Resolve<IPlayerProgressProvider>(playerProgressProviderSource);

            if (missionData == null)
            {
                Debug.LogError("[StaticDailyDrillProvider] No IMissionDataProvider available — the Hub's Daily Drills panel will be empty.");
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<DailyDrillInfo> GetTodaysDrills()
        {
            EnsureBuiltForToday();
            return drills;
        }

        /// <summary>
        /// Rebuilds the list when the calendar day changes. Cheap enough to check on every call,
        /// and it means a session left running overnight rolls over rather than going stale.
        /// </summary>
        private void EnsureBuiltForToday()
        {
            int today = DateTime.Now.DayOfYear;
            if (builtForDay == today && drills.Count > 0)
            {
                return;
            }

            builtForDay = today;
            Build(today);
        }

        private void Build(int daySeed)
        {
            drills.Clear();

            if (missionData == null)
            {
                return;
            }

            IReadOnlyList<MissionInfo> catalog = missionData.GetAllMissions();
            if (catalog == null || catalog.Count == 0)
            {
                return;
            }

            // Walk the catalog from a date-derived offset, taking one objective per module so the
            // three drills never all come from the same lesson.
            int wanted = Mathf.Max(1, drillCount);
            int start = catalog.Count > 0 ? Mathf.Abs(daySeed) % catalog.Count : 0;

            for (int step = 0; step < catalog.Count && drills.Count < wanted; step++)
            {
                MissionInfo mission = catalog[(start + step) % catalog.Count];
                if (mission == null || mission.Objectives == null || mission.Objectives.Count == 0)
                {
                    continue;
                }

                if (unlockedOnly && progress != null && progress.GetLockState(mission.MissionId) == MissionLockState.Locked)
                {
                    continue;
                }

                // Rotate which objective within the module is drilled, so a learner who sees the
                // same module tomorrow does not get the identical task.
                ObjectiveInfo objective = mission.Objectives[(daySeed + step) % mission.Objectives.Count];
                if (objective == null)
                {
                    continue;
                }

                drills.Add(new DailyDrillInfo
                {
                    MissionId = mission.MissionId,
                    MissionTitle = mission.Title,
                    ObjectiveId = objective.Id,
                    ObjectiveDescription = objective.Description,
                    IsComplete = IsMissionPassed(mission.MissionId)
                });
            }

            Debug.Log($"[StaticDailyDrillProvider] Built {drills.Count} drill(s) for day {daySeed}.");
        }

        private bool IsMissionPassed(string missionId)
        {
            if (progress == null)
            {
                return false;
            }

            CompetencyRating? rating = progress.GetRating(missionId);
            return rating.HasValue && rating.Value == CompetencyRating.Competent;
        }

        /// <summary>
        /// Casts a serialized source to its interface, falling back to a sibling component on this
        /// GameObject — the same lenient resolution the other providers use, so the scene builder
        /// can drop all four providers on one object and wire nothing.
        /// </summary>
        private T Resolve<T>(MonoBehaviour source) where T : class
        {
            if (source is T assigned)
            {
                return assigned;
            }

            foreach (var behaviour in GetComponents<MonoBehaviour>())
            {
                if (behaviour is T sibling)
                {
                    return sibling;
                }
            }

            return null;
        }
    }
}
