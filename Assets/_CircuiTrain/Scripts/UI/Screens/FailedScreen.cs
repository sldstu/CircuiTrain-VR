using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Shown when an attempt ends Not Yet Competent.
    ///
    /// <para>
    /// The wording is deliberately "NOT YET COMPETENT" rather than a game-style failure banner:
    /// that is the term already in <see cref="CircuiTrain.Missions.CompetencyRating"/>, and it
    /// carries the retry-friendly framing the TESDA assessment model intends.
    /// <see cref="MissionResultInfo.Reason"/> is shown verbatim because
    /// <see cref="CircuiTrain.Missions.MissionManager"/> already produces learner-readable
    /// failure strings.
    /// </para>
    /// </summary>
    public class FailedScreen : ResultScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Failed;

        [Header("Coaching")]
        [SerializeField]
        [Tooltip("Guidance chosen from what actually ended the attempt.")]
        private Text hintText;

        [Header("Navigation")]
        [SerializeField]
        private Button abortButton;

        [Header("Colors")]
        [SerializeField]
        private Color notYetCompetentColor = new Color32(0xFF, 0x6B, 0x76, 0xFF);

        /// <inheritdoc />
        protected override void OnInitializeResultScreen()
        {
            if (abortButton != null)
            {
                abortButton.onClick.AddListener(OnAbortPressed);
            }
        }

        /// <inheritdoc />
        protected override void OnPopulate(MissionResultInfo result, MissionInfo mission)
        {
            if (result == null)
            {
                SetText(bannerText, "NO RESULT");
                SetText(hintText, string.Empty);
                return;
            }

            SetText(bannerText, "NOT YET COMPETENT");

            if (bannerText != null)
            {
                bannerText.color = notYetCompetentColor;
            }

            SetText(hintText, BuildHint(result, mission));
        }

        /// <summary>Abort — clears the session and returns to Mission Select.</summary>
        public void OnAbortPressed()
        {
            Debug.Log("[FailedScreen] Abort pressed.");

            Session?.AbortSession();
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>
        /// Picks coaching text from the run data rather than by parsing the reason string, so it
        /// stays correct when the real backend supplies its own wording.
        /// </summary>
        private static string BuildHint(MissionResultInfo result, MissionInfo mission)
        {
            if (result.FinalIntegrity01 <= 0f)
            {
                return "The circuit was left energised in a hazardous state. De-energise and verify zero potential before working on any conductor.";
            }

            if (result.HazardIncidentCount > 0)
            {
                return "A live safety hazard was recorded. Check polarity, grounding, and overcurrent protection before energising.";
            }

            if (mission != null && mission.TimeLimitSeconds > 0f && result.ElapsedSeconds >= mission.TimeLimitSeconds)
            {
                return "The time allotment ran out. Prepare tools and materials before starting the roughing-in work.";
            }

            return "Review the objectives and try again. Work through them in order and confirm each before moving on.";
        }
    }
}
