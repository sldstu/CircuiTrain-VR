using System.Collections;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Shown when an attempt ends Competent. Leads with the TESDA verdict, with stars and XP as the
    /// reward layer beneath it — that ordering is deliberate, since the competency rating is the
    /// assessment outcome and the rest is presentation derived from it.
    /// </summary>
    public class CompleteScreen : ResultScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Complete;

        [Header("Reward")]
        [SerializeField]
        [Tooltip("Three icons revealed in sequence for the stars earned.")]
        private Image[] starIcons;

        [SerializeField]
        private Text xpValueText;

        [SerializeField]
        private Text rankLabel;

        [SerializeField]
        private Slider rankProgressBar;

        [Header("Navigation")]
        [SerializeField]
        private Button continueButton;

        [Header("Colors")]
        [SerializeField]
        private Color starFilledColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [SerializeField]
        private Color starEmptyColor = new Color32(0x2A, 0x2C, 0x48, 0xFF);

        [SerializeField]
        private Color competentColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        [Header("Animation")]
        [SerializeField]
        [Tooltip("Delay between each earned star appearing.")]
        private float starRevealStagger = 0.15f;

        private Coroutine starRevealRoutine;
        private bool hasRecordedResult;

        /// <inheritdoc />
        protected override void OnInitializeResultScreen()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinuePressed);
            }

            if (rankProgressBar != null)
            {
                rankProgressBar.minValue = 0f;
                rankProgressBar.maxValue = 1f;
                rankProgressBar.interactable = false;
            }
        }

        /// <inheritdoc />
        protected override void OnPopulate(MissionResultInfo result, MissionInfo mission)
        {
            hasRecordedResult = false;

            if (result == null)
            {
                SetText(bannerText, "NO RESULT");
                return;
            }

            SetText(bannerText, result.Rating == CompetencyRating.Competent ? "COMPETENT" : "NOT YET COMPETENT");

            if (bannerText != null)
            {
                bannerText.color = competentColor;
            }

            SetText(xpValueText, $"+{result.XpEarned} XP");

            // Rank still reflects the pre-Continue total — RecordResult has not run yet, so the
            // learner sees where they were, then the bar moves when they bank the result.
            RefreshRank();
            StartStarReveal(result.StarsEarned);
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            if (starRevealRoutine != null)
            {
                StopCoroutine(starRevealRoutine);
                starRevealRoutine = null;
            }
        }

        /// <summary>
        /// Continue — banks the result into player progress (which is what unlocks the next module)
        /// and returns to Mission Select.
        /// </summary>
        public void OnContinuePressed()
        {
            if (Result != null && Progress != null && !hasRecordedResult)
            {
                Progress.RecordResult(Result);
                hasRecordedResult = true;
            }

            Debug.Log("[CompleteScreen] Continue pressed.");
            Flow.GoTo(ScreenId.MissionSelect);
        }

        private void RefreshRank()
        {
            if (Progress == null)
            {
                return;
            }

            SetText(rankLabel, Progress.RankTitle);

            if (rankProgressBar != null)
            {
                rankProgressBar.value = Progress.RankProgress01;
            }
        }

        private void StartStarReveal(int earnedStars)
        {
            if (starIcons == null)
            {
                return;
            }

            foreach (var star in starIcons)
            {
                if (star != null)
                {
                    star.color = starEmptyColor;
                }
            }

            if (starRevealRoutine != null)
            {
                StopCoroutine(starRevealRoutine);
            }

            starRevealRoutine = StartCoroutine(RevealStars(earnedStars));
        }

        private IEnumerator RevealStars(int earnedStars)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (i >= earnedStars)
                {
                    break;
                }

                if (starIcons[i] != null)
                {
                    starIcons[i].color = starFilledColor;
                }

                yield return new WaitForSeconds(starRevealStagger);
            }

            starRevealRoutine = null;
        }
    }
}
