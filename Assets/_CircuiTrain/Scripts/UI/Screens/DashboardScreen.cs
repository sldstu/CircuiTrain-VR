using CircuiTrain.Graph;
using CircuiTrain.Session;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The Main Menu rebuilt as a dashboard, to the approved <c>main_menu_reference.html</c>: a
    /// top bar over three columns — navigation on the left, the wordmark and open hero space in
    /// the middle, and standing / mission map / player stats on the right.
    ///
    /// <para>
    /// This is what <see cref="MainMenuScreen"/>'s wordmark-and-list becomes. <see
    /// cref="ScreenId.Dashboard"/> is a new id rather than a reuse of <see cref="ScreenId.MainMenu"/>,
    /// which is now retired.
    /// </para>
    ///
    /// <para>
    /// <b>Aug 30 rework:</b> the top bar's Safety Compliance pill and the hero stat row (Line
    /// Voltage / Load / Efficiency / Circuit State) were placeholders with no real data source
    /// behind them and read as electrical-simulation stats rather than player stats, so they were
    /// dropped rather than kept as decoration. The XP pill moved down into the Standing card
    /// alongside a matching Level pill, and the right column's Stats card now shows only real,
    /// player-scoped numbers: missions completed, total stars earned, and session time.
    /// </para>
    /// </summary>
    public partial class DashboardScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Dashboard;

        [Header("Layout")]
        [SerializeField]
        [Tooltip("The 1240px column everything sits in. Re-measured whenever a value below changes its width.")]
        private RectTransform appColumn;

        [Header("Top bar")]
        [SerializeField]
        [Tooltip(".versionTag — filled from Application.version, not from a literal.")]
        private Text versionTag;

        [SerializeField]
        [Tooltip("The gear button at the top right.")]
        private Button optionsButton;

        [Header("Sidebar")]
        [SerializeField]
        [Tooltip(".sidebar-foot — filled from Application.version, not from a literal.")]
        private Text buildFooter;

        [SerializeField]
        [Tooltip("Missions — the primary nav item. Routed in the navigation step.")]
        private Button missionsButton;

        [SerializeField]
        [Tooltip("Handbook — Reference & Procedures.")]
        private Button handbookButton;

        [SerializeField]
        [Tooltip("Options — Settings. The same destination as the gear button in the top bar.")]
        private Button optionsNavButton;

        [SerializeField]
        [Tooltip("Credits — Team & Thanks.")]
        private Button creditsButton;

        [SerializeField]
        [Tooltip("Exit — Quit to Desktop.")]
        private Button exitButton;

        [Header("Sidebar profile (was \"SYSTEM STATUS / ONLINE\" — replaced Aug 31 with the real logged-in profile)")]
        [SerializeField]
        [Tooltip(".sidebar .profile .full-name — PlayerProfileStore.Load().FullName. Falls back to a guest label when no profile exists yet.")]
        private Text sidebarFullNameValue;

        [SerializeField]
        [Tooltip(".sidebar .profile .username — \"@\" + PlayerProfileStore.Load().username. Hidden when there is no profile yet.")]
        private Text sidebarUsernameValue;

        [Header("Standing (rank card)")]
        [SerializeField]
        [Tooltip("The XP pill's value, now living in the Standing card rather than the top bar. Reads IPlayerProgressProvider.TotalXp.")]
        private Text xpValue;

        [SerializeField]
        [Tooltip("The Level pill's value, styled to match the XP pill. Reads IPlayerProgressProvider.RankLevel.")]
        private Text rankLevelValue;

        [SerializeField]
        [Tooltip("The XP bar fill's RectTransform — its anchorMax.x is driven directly by IPlayerProgressProvider.RankProgress01 (0..1), not a sizeDelta.")]
        private RectTransform xpFillRect;

        [Header("Right column")]
        [SerializeField]
        [Tooltip("\"View Full Map\" — opens Mission Select. Lives in the right column's map-preview panel.")]
        private Button mapButton;

        [Header("Player stats")]
        [SerializeField]
        [Tooltip("Missions completed out of the catalog total. Counts MissionLockState.Completed across IMissionDataProvider.GetAllMissions().")]
        private Text missionsDoneValue;

        [SerializeField]
        [Tooltip("Wall-clock time since this Editor/build session started (Time.realtimeSinceStartup). Read once on show, not live-ticking.")]
        private Text sessionTimeValue;

        [SerializeField]
        [Tooltip("Total stars earned, summed via IPlayerProgressProvider.GetStars() across every mission in the catalog.")]
        private Text totalStarsValue;

        [Header("Resume CTA")]
        [SerializeField]
        [Tooltip("The Resume Mission CTA. Routed in the navigation step.")]
        private Button resumeButton;

        [SerializeField]
        [Tooltip("The CTA's second line — the mission it would resume.")]
        private Text resumeSubtitle;

        [Header("Placeholders")]
        [SerializeField]
        [Tooltip("PLACEHOLDER — the CTA's subtitle when there is no mission in progress. This is " +
                 "the mission the reference shows; nothing in the project records a last-played " +
                 "mission to resume into yet.")]
        private string resumeSubtitlePlaceholder = "Lighting Circuit — Living Room";

        /// <summary>
        /// Wires every button once. Dashboard had no navigation at all before this — the sidebar
        /// and the Resume Mission CTA rendered but did nothing. Same AddListener + Flow.GoTo
        /// pattern as <see cref="HubScreen"/> and <see cref="MainMenuScreen"/>.
        /// </summary>
        protected override void OnInitialize()
        {
            BuildHome();
            AddListener(missionsButton, OnMissionsPressed, nameof(missionsButton));
            AddListener(handbookButton, OnHandbookPressed, nameof(handbookButton));
            AddListener(optionsButton, OnOptionsPressed, nameof(optionsButton));
            AddListener(optionsNavButton, OnOptionsPressed, nameof(optionsNavButton));
            AddListener(creditsButton, OnCreditsPressed, nameof(creditsButton));
            AddListener(exitButton, OnExitPressed, nameof(exitButton));
            AddListener(resumeButton, OnResumeMissionPressed, nameof(resumeButton));
            AddListener(mapButton, OnMapPressed, nameof(mapButton));
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            RefreshTopBar();
            RefreshSidebarProfile();
            RefreshStanding();
            RefreshPlayerStats();
            RefreshResumeSubtitle();
            Relayout();
            RefreshHome();
        }

        /// <inheritdoc />
        protected override void OnHide() { PlayLogo(false); }

        /// <summary>Sidebar "MISSIONS" — opens Mission Select.</summary>
        /// <inheritdoc />
        public override Selectable DefaultSelection =>
            continueButton != null && continueButton.gameObject.activeInHierarchy ? continueButton
            : resumeButton != null && resumeButton.IsInteractable() && resumeButton.gameObject.activeInHierarchy ? resumeButton
            : missionsButton != null && missionsButton.gameObject.activeInHierarchy ? missionsButton : base.DefaultSelection;

        public void OnMissionsPressed()
        {
            Debug.Log("[DashboardScreen] Missions pressed.");
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>Sidebar "HANDBOOK" — opens the Handbook screen.</summary>
        public void OnHandbookPressed()
        {
            Debug.Log("[DashboardScreen] Handbook pressed.");
            Flow.GoTo(ScreenId.Handbook);
        }

        /// <summary>The gear icon and sidebar "OPTIONS" both open the Options screen.</summary>
        public void OnOptionsPressed()
        {
            Debug.Log("[DashboardScreen] Options pressed.");
            Flow.GoTo(ScreenId.Options);
        }

        /// <summary>Sidebar "CREDITS" — opens the Credits screen.</summary>
        public void OnCreditsPressed()
        {
            Debug.Log("[DashboardScreen] Credits pressed.");
            Flow.GoTo(ScreenId.Credits);
        }

        /// <summary>
        /// Sidebar "EXIT" — quits the application. Dashboard is the real entry point now that the
        /// old Main Menu is gone, so unlike a sub-screen's Exit this one actually ends the session.
        /// </summary>
        public void OnExitPressed()
        {
            Debug.Log("[DashboardScreen] Exit pressed.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>The Resume Mission CTA — routes into Mission Select, same as the Missions nav item.</summary>
        public void OnResumeMissionPressed()
        {
            Debug.Log("[DashboardScreen] Resume Mission pressed.");
            if (Services.Training != null)
            {
                Flow.GoTo(ScreenId.Training, ScreenContext.ForMission(Session.ActiveMissionId));
                return;
            }
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>Right column "VIEW FULL MAP" — opens the same Mission Select map.</summary>
        public void OnMapPressed()
        {
            Debug.Log("[DashboardScreen] View Full Map pressed.");
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>Fills the top bar. Everything here is real — no placeholders left in it.</summary>
        private void RefreshTopBar()
        {
            if (versionTag != null)
            {
                versionTag.text = $"VER. {Application.version}";
            }

            if (buildFooter != null)
            {
                buildFooter.text = $"BUILD CT-VR-{Application.version}";
            }
        }

        /// <summary>
        /// Fills the sidebar's profile block with the signed-in player's name, from
        /// <see cref="PlayerProfileStore"/> — the same local profile the Login/Register screens
        /// read and write. Replaces the old "SYSTEM STATUS / ONLINE" indicator, which had no real
        /// data behind it.
        /// </summary>
        private void RefreshSidebarProfile()
        {
            if (Services.Training != null)
            {
                var account = Services.Training.Account;
                if (sidebarFullNameValue != null) sidebarFullNameValue.text = account?.FullName ?? "Guest";
                if (sidebarUsernameValue != null) {
                    sidebarUsernameValue.text = account==null ? "" : "@"+account.username;
                    sidebarUsernameValue.gameObject.SetActive(account != null);
                }
                return;
            }
            PlayerProfile profile = PlayerProfileStore.Load();

            if (sidebarFullNameValue != null)
            {
                sidebarFullNameValue.text = profile != null && !string.IsNullOrEmpty(profile.FullName)
                    ? profile.FullName
                    : "Guest";
            }

            if (sidebarUsernameValue != null)
            {
                sidebarUsernameValue.text = profile != null && !string.IsNullOrEmpty(profile.username)
                    ? $"@{profile.username}"
                    : string.Empty;
                sidebarUsernameValue.gameObject.SetActive(profile != null && !string.IsNullOrEmpty(profile.username));
            }
        }

        /// <summary>Fills the Standing card's XP and Level pills. Both real, from IPlayerProgressProvider.</summary>
        private void RefreshStanding()
        {
            if (xpValue != null)
            {
                xpValue.text = Progress != null ? Progress.TotalXp.ToString() : "0";
            }

            if (rankLevelValue != null)
            {
                rankLevelValue.text = Progress != null ? Progress.RankLevel.ToString() : "0";
            }

            if (xpFillRect != null)
            {
                float progress01 = Progress != null ? Mathf.Clamp01(Progress.RankProgress01) : 0f;
                xpFillRect.anchorMax = new Vector2(progress01, xpFillRect.anchorMax.y);
            }
        }

        /// <summary>
        /// Fills the Stats card. All three numbers are derived from real provider data —
        /// nothing here is a placeholder or an invented system.
        /// </summary>
        private void RefreshPlayerStats()
        {
            int missionCount = 0;
            int missionsDone = 0;
            int starsEarned = 0;

            if (Missions != null && Progress != null)
            {
                foreach (MissionInfo mission in Missions.GetAllMissions())
                {
                    missionCount++;

                    if (Progress.GetLockState(mission.MissionId) == MissionLockState.Completed)
                    {
                        missionsDone++;
                    }

                    starsEarned += Progress.GetStars(mission.MissionId);
                }
            }

            if (missionsDoneValue != null)
            {
                // Count only the current route. Historical passes remain in personal history.
                missionsDoneValue.text = $"{missionsDone} / {missionCount}";
            }

            if (totalStarsValue != null)
            {
                totalStarsValue.text = starsEarned.ToString();
            }

            if (sessionTimeValue != null)
            {
                float elapsed = Time.realtimeSinceStartup;
                int minutes = Mathf.FloorToInt(elapsed / 60f);
                int seconds = Mathf.FloorToInt(elapsed % 60f);
                sessionTimeValue.text = $"{minutes:00}:{seconds:00}";
            }
        }

        /// <summary>The CTA's second line — the mission it would resume, if there is one.</summary>
        private void RefreshResumeSubtitle()
        {
            if (resumeSubtitle == null)
            {
                return;
            }

            string missionId = Session != null ? Session.ActiveMissionId : null;
            MissionInfo mission = !string.IsNullOrEmpty(missionId) && Missions != null
                ? Missions.GetMission(missionId)
                : null;

            resumeSubtitle.text = mission != null && !string.IsNullOrEmpty(mission.Title)
                ? mission.Title
                : resumeSubtitlePlaceholder;
        }

        /// <summary>Re-measures the whole column after any text has changed width.</summary>
        private void Relayout()
        {
            if (appColumn != null)
            {
                RebuildDepthFirst(appColumn);
            }
        }

        /// <summary>
        /// Sizes every box under <paramref name="rect"/> before <paramref name="rect"/> itself.
        ///
        /// <para>
        /// uGUI rebuilds layouts parents-first, so the grid row measures its three columns before
        /// those columns have resized around their own contents, and each level ends up one
        /// generation behind the one below it. This dashboard is four fitters deep in places, so
        /// going deepest-first is what settles it in the frame it is shown rather than over the
        /// following few.
        /// </para>
        /// </summary>
        private static void RebuildDepthFirst(RectTransform rect)
        {
            for (int i = 0; i < rect.childCount; i++)
            {
                if (rect.GetChild(i) is RectTransform child && child.gameObject.activeSelf)
                {
                    RebuildDepthFirst(child);
                }
            }

            if (rect.GetComponent<ILayoutController>() != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action, string fieldName)
        {
            if (button == null)
            {
                if (fieldName != null)
                {
                    Debug.LogWarning($"[DashboardScreen] '{fieldName}' is not assigned — that option will do nothing.");
                }

                return;
            }

            button.onClick.AddListener(action);
        }
    }
}
