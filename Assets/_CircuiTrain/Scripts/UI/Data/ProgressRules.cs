using CircuiTrain.Missions;
using UnityEngine;

namespace CircuiTrain.UI.Data
{
    /// <summary>
    /// The agreed derivation from TESDA competency outcomes to the game's reward layer.
    ///
    /// <para>
    /// Stars and XP do not exist in the assessment backend — <see cref="MissionManager"/>
    /// deliberately rates a learner Competent / Not Yet Competent and never assigns a numeric
    /// score. These rules live here, as executable code rather than as documentation, so that the
    /// mock providers and the eventual real providers cannot drift apart: both call these methods
    /// instead of each reimplementing the arithmetic. If the reward curve is retuned, it is
    /// retuned once, here.
    /// </para>
    /// </summary>
    public static class ProgressRules
    {
        /// <summary>XP awarded for finishing a mission at all, before the per-star bonus.</summary>
        public const int CompletionXp = 50;

        /// <summary>XP awarded per star earned.</summary>
        public const int XpPerStar = 100;

        /// <summary>Highest star rating a single attempt can earn.</summary>
        public const int MaxStars = 3;

        /// <summary>Total XP required to reach each rank, ascending.</summary>
        public static readonly int[] RankThresholds = { 0, 300, 800, 1500 };

        /// <summary>Display name of each rank, parallel to <see cref="RankThresholds"/>.</summary>
        public static readonly string[] RankTitles =
        {
            "Trainee",
            "Apprentice Electrician",
            "Journeyman Electrician",
            "Master Electrician"
        };

        /// <summary>
        /// Stars earned for one attempt, 0-3. Not Yet Competent scores 0. Competent scores 1,
        /// plus 1 for taking no hazard incidents, plus 1 for finishing inside the time limit
        /// (an untimed mission always earns the time star).
        /// </summary>
        public static int CalculateStars(CompetencyRating rating, int hazardIncidentCount, float elapsedSeconds, float timeLimitSeconds)
        {
            if (rating != CompetencyRating.Competent)
            {
                return 0;
            }

            int stars = 1;

            if (hazardIncidentCount == 0)
            {
                stars++;
            }

            bool untimed = timeLimitSeconds <= 0f;
            if (untimed || elapsedSeconds <= timeLimitSeconds)
            {
                stars++;
            }

            return Mathf.Clamp(stars, 0, MaxStars);
        }

        /// <summary>XP awarded for an attempt: a flat completion award plus a per-star bonus. Not Yet Competent earns nothing.</summary>
        public static int CalculateXp(CompetencyRating rating, int stars)
        {
            if (rating != CompetencyRating.Competent)
            {
                return 0;
            }

            return CompletionXp + (XpPerStar * Mathf.Clamp(stars, 0, MaxStars));
        }

        /// <summary>Zero-based rank index for a given XP total.</summary>
        public static int ResolveRankLevel(int totalXp)
        {
            int level = 0;
            for (int i = 0; i < RankThresholds.Length; i++)
            {
                if (totalXp >= RankThresholds[i])
                {
                    level = i;
                }
            }

            return level;
        }

        /// <summary>Display name of the rank for a given XP total.</summary>
        public static string ResolveRankTitle(int totalXp)
        {
            return RankTitles[ResolveRankLevel(totalXp)];
        }

        /// <summary>
        /// Progress from the current rank toward the next, 0-1. Returns 1 once the highest rank
        /// has been reached.
        /// </summary>
        public static float ResolveRankProgress01(int totalXp)
        {
            int level = ResolveRankLevel(totalXp);
            if (level >= RankThresholds.Length - 1)
            {
                return 1f;
            }

            int current = RankThresholds[level];
            int next = RankThresholds[level + 1];
            int span = next - current;

            return span <= 0 ? 1f : Mathf.Clamp01((totalXp - current) / (float)span);
        }
    }
}
