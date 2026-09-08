using System.Collections.Generic;

using CircuiTrain.UI.Components;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The learner's home base, sitting between the Main Menu and Mission Select. Three regions:
    /// a sidebar of top-level destinations, a hero panel carrying the wordmark, and a right column
    /// showing who the learner is and what today's practice is.
    ///
    /// <para>
    /// <b>Every navigation item here has somewhere real to go.</b> The sidebar is Missions,
    /// Handbook, Options, Exit — no Garage, Operations, or Leaderboards, because no such systems
    /// exist and a hub full of dead buttons teaches a learner to distrust the whole interface.
    /// </para>
    ///
    /// <para>
    /// <b>The trainee card shows a rank, not a level number.</b> Rank comes from
    /// <see cref="IPlayerProgressProvider.RankTitle"/>, which derives it from XP earned against
    /// TESDA competency outcomes (see <see cref="Data.ProgressRules"/>). A bare numeric level would
    /// imply a scoring model the assessment backend does not have.
    /// </para>
    ///
    /// <para>
    /// <b>Daily Drills are a selection over the catalog</b>, supplied by
    /// <see cref="IDailyDrillProvider"/>. Each row quotes a real objective from a real module and
    /// launches it, so the panel cannot advertise practice the learner is unable to do.
    /// </para>
    /// </summary>
    public class HubScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Hub;

        [Header("Sidebar")]
        [SerializeField]
        [Tooltip("MISSIONS — opens Mission Select.")]
        private Button missionsButton;

        [SerializeField]
        [Tooltip("HANDBOOK — opens the Handbook screen.")]
        private Button handbookButton;

        [SerializeField]
        [Tooltip("OPTIONS — opens the Options screen.")]
        private Button optionsButton;

        [SerializeField]
        [Tooltip("EXIT — returns to the Main Menu. The Main Menu owns quitting the application.")]
        private Button exitButton;

        [Header("Hero")]
        [SerializeField]
        [Tooltip("Optional line under the wordmark naming the module the learner would continue with.")]
        [Style.OptionalReference("the hero can be purely decorative")]
        private Text heroCaptionLabel;

        [SerializeField]
        [Tooltip("Optional hero call-to-action. Opens the next available module's briefing directly.")]
        [Style.OptionalReference("the hero can be purely decorative")]
        private Button heroContinueButton;

        // The card heading is static text the builder sets once through the style kit's header
        // casing. Nothing here ever changes it, so it is not held as a reference.
        [Header("Trainee Card")]
        [SerializeField]
        [Tooltip("Current rank title, e.g. 'Apprentice Electrician'.")]
        private Text rankLabel;

        [SerializeField]
        [Tooltip("Total XP earned.")]
        private Text xpLabel;

        [SerializeField]
        [Tooltip("Progress toward the next rank.")]
        private ProgressBarView rankBarView;

        [SerializeField]
        [Tooltip("How many modules have been passed, out of the catalog total.")]
        private Text modulesCompletedLabel;

        [Header("Daily Drills")]
        [SerializeField]
        [Tooltip("Panel subheading showing which period the drills cover.")]
        private Text drillPeriodLabel;

        [SerializeField]
        [Tooltip("Parent the drill rows are spawned under.")]
        private RectTransform drillList;

        [SerializeField]
        [Tooltip("Row prefab instantiated once per drill.")]
        private DailyDrillRowView drillRowPrefab;

        [SerializeField]
        [Tooltip("Shown in place of the list when no drills are available.")]
        [Style.OptionalReference("an empty-state label is optional")]
        private Text drillEmptyLabel;

        [Header("Audio")]
        [SerializeField]
        [Tooltip("Rebound after the drill rows are spawned so runtime rows get their button sounds.")]
        [Style.OptionalReference("the scene-level binder covers this if left empty")]
        private Audio.UiSoundBinder soundBinder;

        private readonly List<DailyDrillRowView> spawnedRows = new List<DailyDrillRowView>();

        private bool isSubscribedToProgress;

        /// <summary>The day's drills. Null when no provider is wired.</summary>
        private IDailyDrillProvider Drills => Services != null ? Services.Drills : null;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            AddListener(missionsButton, OnMissionsPressed, nameof(missionsButton));
            AddListener(handbookButton, OnHandbookPressed, nameof(handbookButton));
            AddListener(optionsButton, OnOptionsPressed, nameof(optionsButton));
            AddListener(exitButton, OnExitPressed, nameof(exitButton));
            AddListener(heroContinueButton, OnHeroContinuePressed, null);
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            SubscribeToProgress();
            RefreshTrainee();
            RefreshHero();
            RefreshDrills();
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

        /// <summary>"MISSIONS" — opens Mission Select.</summary>
        public void OnMissionsPressed()
        {
            Debug.Log("[HubScreen] Missions pressed.");
            Flow.GoTo(ScreenId.MissionSelect);
        }

        /// <summary>"HANDBOOK" — opens the Handbook screen.</summary>
        public void OnHandbookPressed()
        {
            Debug.Log("[HubScreen] Handbook pressed.");
            Flow.GoTo(ScreenId.Handbook);
        }

        /// <summary>"OPTIONS" — opens the Options screen.</summary>
        public void OnOptionsPressed()
        {
            Debug.Log("[HubScreen] Options pressed.");
            Flow.GoTo(ScreenId.Options);
        }

        /// <summary>
        /// "EXIT" — returns to the Main Menu rather than quitting. From a hub, exit means leaving
        /// the hub; the Main Menu is the one place that ends the application, so a mis-click here
        /// cannot close a session mid-training.
        /// </summary>
        public void OnExitPressed()
        {
            Debug.Log("[HubScreen] Exit pressed — returning to the Main Menu.");
            Flow.GoTo(ScreenId.Dashboard);
        }

        /// <summary>Hero call-to-action — briefs the next module the learner has not yet passed.</summary>
        public void OnHeroContinuePressed()
        {
            MissionInfo next = FindNextAvailableMission();
            if (next == null)
            {
                Debug.Log("[HubScreen] No available module to continue — falling back to Mission Select.");
                Flow.GoTo(ScreenId.MissionSelect);
                return;
            }

            Debug.Log($"[HubScreen] Continue pressed — briefing '{next.MissionId}'.");
            Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(next.MissionId));
        }

        private void RefreshTrainee()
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

            if (modulesCompletedLabel != null)
            {
                modulesCompletedLabel.text = BuildModulesCompletedText();
            }
        }

        private string BuildModulesCompletedText()
        {
            if (Missions == null)
            {
                return string.Empty;
            }

            IReadOnlyList<MissionInfo> all = Missions.GetAllMissions();
            int passed = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && Progress.GetLockState(all[i].MissionId) == MissionLockState.Completed)
                {
                    passed++;
                }
            }

            return $"{passed} / {all.Count} modules";
        }

        private void RefreshHero()
        {
            if (heroCaptionLabel == null && heroContinueButton == null)
            {
                return;
            }

            MissionInfo next = FindNextAvailableMission();

            if (heroCaptionLabel != null)
            {
                // Named from the catalog, never invented: the caption is the module's own title.
                heroCaptionLabel.text = next != null
                    ? $"Next up: {next.Title}"
                    : "All modules complete";
            }

            if (heroContinueButton != null)
            {
                heroContinueButton.interactable = next != null;
            }
        }

        /// <summary>
        /// The first module in catalog order that is available and not yet passed, or null when
        /// every unlocked module is done.
        /// </summary>
        private MissionInfo FindNextAvailableMission()
        {
            if (Missions == null || Progress == null)
            {
                return null;
            }

            IReadOnlyList<MissionInfo> all = Missions.GetAllMissions();
            for (int i = 0; i < all.Count; i++)
            {
                MissionInfo mission = all[i];
                if (mission != null && Progress.GetLockState(mission.MissionId) == MissionLockState.Unlocked)
                {
                    return mission;
                }
            }

            return null;
        }

        private void RefreshDrills()
        {
            ClearDrillRows();

            IDailyDrillProvider drills = Drills;
            IReadOnlyList<DailyDrillInfo> today = drills != null
                ? drills.GetTodaysDrills()
                : null;

            if (drillPeriodLabel != null)
            {
                drillPeriodLabel.text = drills != null ? drills.PeriodLabel : string.Empty;
            }

            bool isEmpty = today == null || today.Count == 0;

            if (drillEmptyLabel != null)
            {
                drillEmptyLabel.gameObject.SetActive(isEmpty);
                drillEmptyLabel.text = drills == null
                    ? "No drill provider"
                    : "No drills available";
            }

            if (isEmpty || drillList == null || drillRowPrefab == null)
            {
                if (!isEmpty && (drillList == null || drillRowPrefab == null))
                {
                    Debug.LogWarning("[HubScreen] Drill list or row prefab is not assigned — Daily Drills will be empty.");
                }

                return;
            }

            for (int i = 0; i < today.Count; i++)
            {
                DailyDrillRowView row = Instantiate(drillRowPrefab, drillList);
                row.gameObject.SetActive(true);
                row.Bind(today[i], LaunchDrill);
                spawnedRows.Add(row);
            }

            // Rows are created here, after the scene-level sweep has already run, so they would be
            // mute without this.
            if (soundBinder != null)
            {
                soundBinder.Rebind();
            }
        }

        private void LaunchDrill(DailyDrillInfo drill)
        {
            if (drill == null || string.IsNullOrEmpty(drill.MissionId))
            {
                return;
            }

            Debug.Log($"[HubScreen] Drill selected — briefing '{drill.MissionId}'.");
            Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(drill.MissionId));
        }

        private void ClearDrillRows()
        {
            for (int i = 0; i < spawnedRows.Count; i++)
            {
                if (spawnedRows[i] != null)
                {
                    Destroy(spawnedRows[i].gameObject);
                }
            }

            spawnedRows.Clear();
        }

        private void SubscribeToProgress()
        {
            if (isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged += HandleProgressChanged;
            isSubscribedToProgress = true;
        }

        private void UnsubscribeFromProgress()
        {
            if (!isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged -= HandleProgressChanged;
            isSubscribedToProgress = false;
        }

        private void HandleProgressChanged()
        {
            RefreshTrainee();
            RefreshHero();
            RefreshDrills();
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action, string fieldName)
        {
            if (button == null)
            {
                if (fieldName != null)
                {
                    Debug.LogWarning($"[HubScreen] '{fieldName}' is not assigned — that option will do nothing.");
                }

                return;
            }

            button.onClick.AddListener(action);
        }
    }
}
