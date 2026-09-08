using System;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Shared behaviour for the two end-of-attempt screens. Both read the same
    /// <see cref="MissionResultInfo"/> and show the same run statistics; they differ in framing and
    /// in what the buttons offer.
    ///
    /// <para>
    /// The result is read from <see cref="ISessionStateProvider.Result"/> rather than carried
    /// through the screen transition, so a screen re-shown after a retry cannot render stale
    /// numbers.
    /// </para>
    /// </summary>
    public abstract class ResultScreen : UiScreen
    {
        [Header("Header")]
        [SerializeField]
        [Tooltip("The competency verdict, e.g. COMPETENT or NOT YET COMPETENT.")]
        protected Text bannerText;

        [SerializeField]
        protected Text missionTitleText;

        [SerializeField]
        [Tooltip("Why the attempt ended, straight from the session result.")]
        protected Text reasonText;

        [Header("Statistics")]
        [SerializeField]
        protected Text timeValueText;

        [SerializeField]
        protected Text integrityValueText;

        [SerializeField]
        protected Text hazardValueText;

        [SerializeField]
        protected Text objectivesValueText;

        [Header("Navigation")]
        [SerializeField]
        protected Button retryButton;

        /// <summary>The result being displayed, or null if none could be resolved.</summary>
        protected MissionResultInfo Result { get; private set; }

        /// <summary>The mission the result belongs to, or null if it could not be resolved.</summary>
        protected MissionInfo Mission { get; private set; }

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryPressed);
            }

            OnInitializeResultScreen();
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            Result = Session?.Result;

            if (Result == null)
            {
                Debug.LogWarning($"[{GetType().Name}] Shown with no session result available.");
                Mission = null;
                OnPopulate(null, null);
                return;
            }

            Mission = Missions?.GetMission(Result.MissionId);

            PopulateShared(Result, Mission);
            OnPopulate(Result, Mission);
        }

        /// <summary>Additional one-time setup for the concrete screen.</summary>
        protected virtual void OnInitializeResultScreen() { }

        /// <summary>
        /// Populates the parts specific to the concrete screen. Both arguments are null when no
        /// result could be resolved.
        /// </summary>
        protected abstract void OnPopulate(MissionResultInfo result, MissionInfo mission);

        /// <summary>Retry — restarts the same mission and returns to the HUD.</summary>
        public void OnRetryPressed()
        {
            if (Result == null || Session == null)
            {
                Debug.LogWarning($"[{GetType().Name}] Retry pressed with no result or session provider. Ignoring.");
                return;
            }

            string missionId = Result.MissionId;
            Debug.Log($"[{GetType().Name}] Retrying '{missionId}'.");

            Session.BeginSession(missionId);
            Flow.GoTo(ScreenId.Hud, ScreenContext.ForMission(missionId));
        }

        private void PopulateShared(MissionResultInfo result, MissionInfo mission)
        {
            SetText(missionTitleText, mission != null ? mission.Title : result.MissionId);
            SetText(reasonText, result.Reason);
            SetText(timeValueText, FormatTime(result.ElapsedSeconds));
            SetText(integrityValueText, $"{Mathf.RoundToInt(result.FinalIntegrity01 * 100f)}%");
            SetText(hazardValueText, result.HazardIncidentCount.ToString());
            SetText(objectivesValueText, $"{result.ObjectivesCompleted} / {result.ObjectivesTotal}");
        }

        /// <summary>Assigns text to a label, tolerating an unassigned reference.</summary>
        protected static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value ?? string.Empty;
            }
        }

        /// <summary>Formats seconds as mm:ss, matching the HUD timer and UIManager.</summary>
        protected static string FormatTime(float seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return $"{(int)span.TotalMinutes:00}:{span.Seconds:00}";
        }
    }
}
