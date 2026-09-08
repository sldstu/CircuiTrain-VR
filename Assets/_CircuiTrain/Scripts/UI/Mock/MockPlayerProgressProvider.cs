using System;
using System.Collections.Generic;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI.Mock
{
    /// <summary>
    /// In-memory learner progress for the UI shell. Seeds a part-finished profile so every mission
    /// card state (locked, unlocked-unattempted, passed) is visible on the Mission Select grid
    /// without having to play through anything.
    ///
    /// <para>
    /// Progress is not persisted — it resets every time Play mode starts. Star and XP arithmetic is
    /// delegated to <see cref="ProgressRules"/> rather than reimplemented here, so the real
    /// provider will produce identical numbers.
    /// </para>
    /// </summary>
    public class MockPlayerProgressProvider : MonoBehaviour, IPlayerProgressProvider
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Must implement IMissionDataProvider. Supplies the module order for the unlock chain. Falls back to a component on this GameObject.")]
        private MonoBehaviour missionDataProviderSource;

        [Header("Seeded Profile")]
        [SerializeField]
        [Tooltip("How many modules, from the start of the catalog, begin already passed.")]
        private int seededCompletedCount = 2;

        [SerializeField]
        [Tooltip("Star rating given to each seeded completed module, in order.")]
        private int[] seededStars = { 3, 2 };

        private readonly Dictionary<string, int> starsByMission = new Dictionary<string, int>();
        private readonly Dictionary<string, CompetencyRating> ratingsByMission = new Dictionary<string, CompetencyRating>();

        private IMissionDataProvider missionData;
        private int totalXp;
        private bool isSeeded;

        /// <inheritdoc />
        public int TotalXp
        {
            get
            {
                EnsureSeeded();
                return totalXp;
            }
        }

        /// <inheritdoc />
        public string RankTitle
        {
            get
            {
                EnsureSeeded();
                return ProgressRules.ResolveRankTitle(totalXp);
            }
        }

        /// <inheritdoc />
        public int RankLevel
        {
            get
            {
                EnsureSeeded();
                return ProgressRules.ResolveRankLevel(totalXp);
            }
        }

        /// <inheritdoc />
        public float RankProgress01
        {
            get
            {
                EnsureSeeded();
                return ProgressRules.ResolveRankProgress01(totalXp);
            }
        }

        /// <inheritdoc />
        public event Action OnProgressChanged;

        private void Awake()
        {
            ResolveMissionData();
            EnsureSeeded();
        }

        /// <inheritdoc />
        public MissionLockState GetLockState(string missionId)
        {
            EnsureSeeded();

            if (ratingsByMission.TryGetValue(missionId, out CompetencyRating rating) && rating == CompetencyRating.Competent)
            {
                return MissionLockState.Completed;
            }

            int index = IndexOf(missionId);
            if (index < 0)
            {
                return MissionLockState.Locked;
            }

            // A module is available once every module before it has been passed. The first is
            // always available.
            if (index == 0)
            {
                return MissionLockState.Unlocked;
            }

            var ordered = OrderedMissionIds();
            for (int i = 0; i < index; i++)
            {
                if (!ratingsByMission.TryGetValue(ordered[i], out CompetencyRating prior) || prior != CompetencyRating.Competent)
                {
                    return MissionLockState.Locked;
                }
            }

            return MissionLockState.Unlocked;
        }

        /// <inheritdoc />
        public int GetStars(string missionId)
        {
            EnsureSeeded();
            return starsByMission.TryGetValue(missionId, out int stars) ? stars : 0;
        }

        /// <inheritdoc />
        public CompetencyRating? GetRating(string missionId)
        {
            EnsureSeeded();
            return ratingsByMission.TryGetValue(missionId, out CompetencyRating rating) ? rating : (CompetencyRating?)null;
        }

        /// <inheritdoc />
        public string GetUnlockRequirement(string missionId)
        {
            if (GetLockState(missionId) != MissionLockState.Locked)
            {
                return null;
            }

            int index = IndexOf(missionId);
            if (index <= 0)
            {
                return "Not yet available.";
            }

            var ordered = OrderedMissionIds();
            for (int i = 0; i < index; i++)
            {
                if (!ratingsByMission.TryGetValue(ordered[i], out CompetencyRating prior) || prior != CompetencyRating.Competent)
                {
                    MissionInfo blocker = missionData != null ? missionData.GetMission(ordered[i]) : null;
                    string title = blocker != null ? blocker.Title : ordered[i];
                    return $"Complete {title} to unlock";
                }
            }

            return "Not yet available.";
        }

        /// <inheritdoc />
        public void RecordResult(MissionResultInfo result)
        {
            if (result == null || string.IsNullOrEmpty(result.MissionId))
            {
                Debug.LogWarning("[MockPlayerProgressProvider] RecordResult called with a null or unidentified result. Ignoring.");
                return;
            }

            EnsureSeeded();

            // Keep the best star rating, and never downgrade a Competent rating with a later
            // Not Yet Competent attempt.
            int previousStars = GetStars(result.MissionId);
            if (result.StarsEarned > previousStars)
            {
                starsByMission[result.MissionId] = result.StarsEarned;
            }

            bool alreadyCompetent = ratingsByMission.TryGetValue(result.MissionId, out CompetencyRating existing)
                                    && existing == CompetencyRating.Competent;

            if (!alreadyCompetent)
            {
                ratingsByMission[result.MissionId] = result.Rating;
            }

            // XP is awarded only for improvement, so replaying a passed module cannot farm rank.
            int previousXp = ProgressRules.CalculateXp(CompetencyRating.Competent, previousStars);
            int newXp = ProgressRules.CalculateXp(result.Rating, GetStars(result.MissionId));
            int delta = Mathf.Max(0, newXp - (alreadyCompetent ? previousXp : 0));

            totalXp += delta;

            Debug.Log($"[MockPlayerProgressProvider] Recorded '{result.MissionId}' — {result.Rating}, " +
                      $"{result.StarsEarned} star(s), +{delta} XP (total {totalXp}, rank '{ProgressRules.ResolveRankTitle(totalXp)}').");

            OnProgressChanged?.Invoke();
        }

        private void EnsureSeeded()
        {
            if (isSeeded)
            {
                return;
            }

            isSeeded = true;
            ResolveMissionData();

            var ordered = OrderedMissionIds();
            int completed = Mathf.Clamp(seededCompletedCount, 0, ordered.Count);

            for (int i = 0; i < completed; i++)
            {
                int stars = i < seededStars.Length ? Mathf.Clamp(seededStars[i], 0, ProgressRules.MaxStars) : 1;

                starsByMission[ordered[i]] = stars;
                ratingsByMission[ordered[i]] = CompetencyRating.Competent;
                totalXp += ProgressRules.CalculateXp(CompetencyRating.Competent, stars);
            }

            Debug.Log($"[MockPlayerProgressProvider] Seeded profile — {completed} module(s) passed, " +
                      $"{totalXp} XP, rank '{ProgressRules.ResolveRankTitle(totalXp)}'.");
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
                Debug.LogError("[MockPlayerProgressProvider] No IMissionDataProvider available — every module will report Locked.");
            }
        }

        private List<string> OrderedMissionIds()
        {
            var ids = new List<string>();
            if (missionData == null)
            {
                return ids;
            }

            foreach (var mission in missionData.GetAllMissions())
            {
                ids.Add(mission.MissionId);
            }

            return ids;
        }

        private int IndexOf(string missionId)
        {
            return OrderedMissionIds().IndexOf(missionId);
        }
    }
}
