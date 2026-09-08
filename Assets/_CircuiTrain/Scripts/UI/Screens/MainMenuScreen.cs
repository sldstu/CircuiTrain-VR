using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The shell's entry screen. Owns the five top-level navigation buttons and a rank chip fed by
    /// <see cref="Data.IPlayerProgressProvider"/>.
    ///
    /// <para>
    /// Play routes to the Hub; Modules skips it and goes straight to Mission Select.
    /// </para>
    /// </summary>
    public class MainMenuScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.MainMenu;

        [Header("Navigation Buttons")]
        [SerializeField]
        private Button playButton;

        [SerializeField]
        private Button modulesButton;

        [SerializeField]
        private Button optionsButton;

        [SerializeField]
        private Button creditsButton;

        [SerializeField]
        private Button exitButton;

        [Header("Rank Chip")]
        [SerializeField]
        [Tooltip("Shows the learner's current rank title.")]
        private Text rankLabel;

        [SerializeField]
        [Tooltip("Shows total XP and progress toward the next rank.")]
        private Text xpLabel;

        [SerializeField]
        [Tooltip("Fills to show progress toward the next rank. Styled via the shared UI style kit.")]
        private Components.ProgressBarView rankBarView;

        private bool isSubscribedToProgress;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            AddListener(playButton, OnPlayPressed);
            AddListener(modulesButton, OnModulesPressed);
            AddListener(optionsButton, OnOptionsPressed);
            AddListener(creditsButton, OnCreditsPressed);
            AddListener(exitButton, OnExitPressed);
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            SubscribeToProgress();
            RefreshRank();
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            UnsubscribeFromProgress();
        }

        private void OnDestroy()
        {
            UnsubscribeFromProgress();
        }

        /// <summary>
        /// "Play" — goes to the Hub, which sits between here and Mission Select.
        ///
        /// <para>
        /// "Modules" below still jumps straight to Mission Select. Play is the "carry on with
        /// training" route and lands on the Hub's rank, drills, and next-module summary; Modules is
        /// the "let me pick something specific" shortcut and skips it.
        /// </para>
        /// </summary>
        public void OnPlayPressed()
        {
            Debug.Log("[MainMenuScreen] Play pressed.");
            Flow.GoTo(ScreenId.Hub);
        }

        /// <summary>"Modules" — goes straight to Mission Select, bypassing the Hub.</summary>
        public void OnModulesPressed()
        {
            Debug.Log("[MainMenuScreen] Modules pressed.");
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>"Options" — goes to the Options stub.</summary>
        public void OnOptionsPressed()
        {
            Debug.Log("[MainMenuScreen] Options pressed.");
            Flow.GoTo(ScreenId.Options);
        }

        /// <summary>"Credits" — goes to the Credits stub.</summary>
        public void OnCreditsPressed()
        {
            Debug.Log("[MainMenuScreen] Credits pressed.");
            Flow.GoTo(ScreenId.Credits);
        }

        /// <summary>"Exit" — leaves Play mode in the Editor, or quits the application in a build.</summary>
        public void OnExitPressed()
        {
            Debug.Log("[MainMenuScreen] Exit pressed.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshRank()
        {
            if (Progress == null)
            {
                if (rankLabel != null)
                {
                    rankLabel.text = "No progress provider";
                }

                return;
            }

            if (rankLabel != null)
            {
                rankLabel.text = Progress.RankTitle;
            }

            if (xpLabel != null)
            {
                xpLabel.text = $"{Progress.TotalXp} XP";
            }

            if (rankBarView != null)
            {
                rankBarView.SetValue(Progress.RankProgress01);
            }
        }

        private void SubscribeToProgress()
        {
            if (isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged += RefreshRank;
            isSubscribedToProgress = true;
        }

        private void UnsubscribeFromProgress()
        {
            if (!isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged -= RefreshRank;
            isSubscribedToProgress = false;
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
            {
                Debug.LogWarning("[MainMenuScreen] A navigation button is not assigned — that option will do nothing.");
                return;
            }

            button.onClick.AddListener(action);
        }
    }
}
