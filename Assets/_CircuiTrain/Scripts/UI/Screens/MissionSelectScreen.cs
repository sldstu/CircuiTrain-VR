using System.Collections.Generic;
using CircuiTrain.Missions;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The module list. Builds one <see cref="ModuleListItemView"/> per entry in
    /// <see cref="IMissionDataProvider"/>, decorated with lock state and difficulty from
    /// <see cref="IPlayerProgressProvider"/>.
    ///
    /// <para>
    /// The reference storyboard lays modules out as a numbered vertical list with one row carrying
    /// an amber highlight, so this replaced the 3x2 card grid from the previous pass. The
    /// highlighted row is the learner's next module — the first that is unlocked and not yet passed
    /// — which is derived from existing provider data rather than being a new selection mode.
    /// </para>
    ///
    /// <para>Rows rebuild on every show, so returning here after passing a module reflects the unlock.</para>
    /// </summary>
    public class MissionSelectScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.MissionSelect;

        [Header("Navigation")]
        [SerializeField]
        private Button backButton;

        [Header("List")]
        [SerializeField]
        [Tooltip("Parent for the instantiated module rows. Expects a VerticalLayoutGroup.")]
        private Transform moduleList;

        [SerializeField]
        [Tooltip("Prefab instantiated once per module in the catalog.")]
        private ModuleListItemView moduleRowPrefab;

        [Header("Progress Strip")]
        [SerializeField]
        private Text rankLabel;

        [SerializeField]
        private Text xpLabel;

        [SerializeField]
        private ProgressBarView rankBarView;

        [Header("Empty State")]
        [SerializeField]
        [Tooltip("Shown when the catalog is empty or the provider failed to resolve.")]
        private Text emptyStateLabel;

        private readonly List<ModuleListItemView> spawnedRows = new List<ModuleListItemView>();
        private bool isSubscribedToProgress;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackPressed);
            }
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            SubscribeToProgress();
            Refresh();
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

        /// <summary>Back button — returns to the Main Menu.</summary>
        public void OnBackPressed()
        {
            Debug.Log("[MissionSelectScreen] Back pressed.");
            Flow.GoTo(ScreenId.Dashboard);
        }

        private void Refresh()
        {
            RefreshRank();
            RebuildRows();
        }

        private void RebuildRows()
        {
            ClearRows();

            if (Missions == null || moduleList == null || moduleRowPrefab == null)
            {
                ShowEmptyState("Module data unavailable — check UiServices in the scene.");
                return;
            }

            IReadOnlyList<MissionInfo> catalog = Missions.GetAllMissions();
            if (catalog == null || catalog.Count == 0)
            {
                ShowEmptyState("No training modules in the catalog.");
                return;
            }

            ShowEmptyState(null);

            string highlightedId = ResolveNextModuleId(catalog);

            for (int i = 0; i < catalog.Count; i++)
            {
                MissionInfo mission = catalog[i];

                var row = Instantiate(moduleRowPrefab, moduleList);
                row.name = $"ModuleRow_{mission.MissionId}";

                MissionLockState lockState = Progress != null
                    ? Progress.GetLockState(mission.MissionId)
                    : MissionLockState.Unlocked;

                CompetencyRating? rating = Progress?.GetRating(mission.MissionId);
                bool highlighted = mission.MissionId == highlightedId;

                row.Bind(i + 1, mission, lockState, rating, highlighted, OnModuleSelected);
                spawnedRows.Add(row);
            }

            Debug.Log($"[MissionSelectScreen] Built {spawnedRows.Count} module row(s); highlighted '{highlightedId}'.");
        }

        /// <summary>
        /// The module the learner should play next: the first unlocked one they have not yet passed.
        /// Falls back to the first unlocked module, then to nothing.
        /// </summary>
        private string ResolveNextModuleId(IReadOnlyList<MissionInfo> catalog)
        {
            if (Progress == null)
            {
                return catalog.Count > 0 ? catalog[0].MissionId : null;
            }

            string firstUnlocked = null;

            foreach (var mission in catalog)
            {
                if (Progress.GetLockState(mission.MissionId) == MissionLockState.Locked)
                {
                    continue;
                }

                if (firstUnlocked == null)
                {
                    firstUnlocked = mission.MissionId;
                }

                if (Progress.GetLockState(mission.MissionId) != MissionLockState.Completed)
                {
                    return mission.MissionId;
                }
            }

            return firstUnlocked;
        }

        private void OnModuleSelected(string missionId)
        {
            Debug.Log($"[MissionSelectScreen] Module selected: '{missionId}'.");
            Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(missionId));
        }

        private void ClearRows()
        {
            foreach (var row in spawnedRows)
            {
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            spawnedRows.Clear();
        }

        private void ShowEmptyState(string message)
        {
            if (emptyStateLabel == null)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    Debug.LogWarning($"[MissionSelectScreen] {message}");
                }

                return;
            }

            emptyStateLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
            emptyStateLabel.text = message ?? string.Empty;
        }

        private void RefreshRank()
        {
            if (Progress == null)
            {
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

            Progress.OnProgressChanged += Refresh;
            isSubscribedToProgress = true;
        }

        private void UnsubscribeFromProgress()
        {
            if (!isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged -= Refresh;
            isSubscribedToProgress = false;
        }
    }
}
