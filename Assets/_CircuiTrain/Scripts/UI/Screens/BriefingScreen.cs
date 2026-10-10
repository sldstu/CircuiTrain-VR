using System;
using System.Collections.Generic;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Pre-mission briefing for a single module: objectives, required PPE and tools, the boss
    /// preview, and the assessment rules that will end the attempt.
    ///
    /// <para>
    /// The objective list is built from the same <see cref="MissionInfo.Objectives"/> the HUD will
    /// tick off, using the same row prefab, so the two screens cannot disagree about what the
    /// learner was asked to do.
    /// </para>
    /// </summary>
    public class BriefingScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Briefing;

        [Header("Header")]
        [SerializeField]
        private Text titleText;

        [SerializeField]
        private Text competencyText;

        [SerializeField]
        private Text briefingBodyText;

        [SerializeField]
        [Tooltip("Five icons showing the module's authored difficulty rating.")]
        private Image[] difficultyStars;

        [Header("Objectives")]
        [SerializeField]
        [Tooltip("Content transform of the objectives scroll view.")]
        private Transform objectiveList;

        [SerializeField]
        private ObjectiveRowView objectiveRowPrefab;

        [Header("Checklists")]
        [SerializeField]
        private Transform ppeList;

        [SerializeField]
        private Transform toolList;

        [SerializeField]
        private ChecklistRowView checklistRowPrefab;

        [Header("Boss")]
        [SerializeField]
        private Text bossNameText;

        [Tooltip("Whole boss-preview panel. Hidden for tutorial modules that have no boss.")]
        [SerializeField]
        private GameObject bossSection;

        [Header("Assessment Rules")]
        [SerializeField]
        private Text timeLimitText;

        [SerializeField]
        private Text hazardAllowanceText;

        [Header("Navigation")]
        [SerializeField]
        private Button backButton;

        [SerializeField]
        private Button startMissionButton;

        [Header("Colors")]
        [SerializeField]
        private Color starFilledColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [SerializeField]
        private Color starEmptyColor = new Color32(0x2A, 0x2C, 0x48, 0xFF);

        private readonly List<GameObject> spawnedRows = new List<GameObject>();
        private string activeMissionId;
        private string activeLocationId;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackPressed);
            }

            if (startMissionButton != null)
            {
                startMissionButton.onClick.AddListener(OnStartMissionPressed);
            }
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            activeMissionId = context.MissionId;
            activeLocationId = context.LocationId;
            Populate(activeMissionId);
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            ClearRows();
        }

        /// <inheritdoc />
        public override Selectable DefaultSelection =>
            startMissionButton != null && startMissionButton.IsInteractable() ? startMissionButton : backButton;

        /// <inheritdoc />
        public override void OnPadBack() => OnBackPressed();

        /// <summary>Back button — returns to Mission Select without starting anything, reopening the
        /// location popup this mission was picked from when one is known.</summary>
        public void OnBackPressed()
        {
            Debug.Log("[BriefingScreen] Back pressed.");
            Flow.GoTo(ScreenId.MissionSelect, ScreenContext.ForLocation(activeLocationId));
        }

        /// <summary>Start Mission — begins the session, then hands off to the HUD.</summary>
        public void OnStartMissionPressed()
        {
            if (string.IsNullOrEmpty(activeMissionId))
            {
                Debug.LogWarning("[BriefingScreen] Start pressed with no active mission. Ignoring.");
                return;
            }

            if (Session == null)
            {
                Debug.LogError("[BriefingScreen] No session provider — cannot start the mission.");
                return;
            }

            if (Services.Training != null)
            {
                if (Progress.GetLockState(activeMissionId) == MissionLockState.Locked) return;
                try { Services.Training.Training.SelectMission(activeMissionId); }
                catch(InvalidOperationException ex) { if(briefingBodyText!=null) briefingBodyText.text=ex.Message; return; }
                // Enter the workshop opening first. Its Ready action creates the attempt.
                Flow.GoTo(ScreenId.Training, ScreenContext.ForMission(activeMissionId, activeLocationId));
                return;
            }

            Debug.Log($"[BriefingScreen] Starting mission '{activeMissionId}'.");
            Session.BeginSession(activeMissionId);
            if (CircuiTrain.Flow.GameFlow.HasSceneFor(activeMissionId))
            {
                // Single-scene swap: leave the hub and load the mission's own scene.
                CircuiTrain.Flow.GameFlow.StartMission(activeMissionId, activeLocationId);
                return;
            }
            Flow.GoTo(ScreenId.Hud, ScreenContext.ForMission(activeMissionId));
        }

        private void Populate(string missionId)
        {
            ClearRows();

            if (Missions == null)
            {
                Debug.LogError("[BriefingScreen] No mission data provider — the briefing cannot populate.");
                SetInteractable(false);
                return;
            }

            MissionInfo mission = Missions.GetMission(missionId);
            if (mission == null)
            {
                Debug.LogWarning($"[BriefingScreen] Unknown mission '{missionId}'. Showing an empty briefing.");
                SetInteractable(false);
                return;
            }

            SetInteractable(Progress == null || Progress.GetLockState(missionId) != MissionLockState.Locked);

            SetText(titleText, mission.Title);
            SetText(competencyText, mission.CompetencyUnit);
            SetText(briefingBodyText, mission.BriefingText);
            SetText(bossNameText, mission.BossDisplayName);
            if (bossSection != null)
            {
                bossSection.SetActive(!string.IsNullOrEmpty(mission.BossDisplayName));
            }

            SetText(timeLimitText, mission.TimeLimitSeconds > 0f
                ? $"Time limit: {FormatTime(mission.TimeLimitSeconds)}"
                : "Time limit: untimed");

            SetText(hazardAllowanceText, mission.MaxAllowedHazardIncidents == 0
                ? "Safety: zero live-hazard incidents permitted"
                : $"Safety: up to {mission.MaxAllowedHazardIncidents} live-hazard incident(s) permitted");
            if (Services.Training != null) {
                bool introduction=missionId.EndsWith("-INTRO-01",StringComparison.Ordinal);
                bool shortChallenge=missionId=="HUB-SHORT-01";
                bool guided=missionId=="HUB-BASICS-01" || missionId=="HUB-CONNECT-01";
                bool boss=missionId=="HUB-MADAME-01" || missionId=="HUB-MADAME-02";
                SetText(timeLimitText, guided ? "Guided lesson · not scored":boss ? "Boss mission · HP is your score · pass at 60":introduction ? "Guided practice · unscored":shortChallenge ? "Final workshop challenge · untimed":"Workshop mission · untimed");
                SetText(hazardAllowanceText, missionId=="HUB-BASICS-01" ? "Ohmar shows each tool on the 230 V trainer board, then you use it."
                    : missionId=="HUB-CONNECT-01" ? "Wire the lamp with Ohmar, then see what one bad connection does."
                    : missionId=="HUB-MADAME-01" ? "No help. Every mistake costs HP; below 60 is Game Over."
                    : missionId=="HUB-MADAME-02" ? "More than one fault, and only the meter tells them apart."
                    : introduction ? "Watch Ohmar, then try each action.":shortChallenge ? "Disconnect, repair and check before restoring the simulated supply.":"Check the completed circuit before switching on.");
                if(startMissionButton!=null) SetText(startMissionButton.GetComponentInChildren<Text>(),guided ? "Start lesson":introduction ? "Start introduction":"Start mission");
                // Missions carry no difficulty rating any more; the boss panel shows the boss or nothing.
                ShowDifficulty(false);
                ShowBossPreview(boss ? mission.BossDisplayName : null, missionId);
            }

            TintStars(difficultyStars, mission.DifficultyStars);

            BuildObjectives(mission.Objectives);
            BuildChecklist(ppeList, mission.RequiredPpe);
            BuildChecklist(toolList, mission.RequiredTools);
        }

        private void BuildObjectives(IReadOnlyList<ObjectiveInfo> objectives)
        {
            if (objectiveList == null || objectiveRowPrefab == null || objectives == null)
            {
                return;
            }

            UseRectMask(objectiveList);

            for (int i = 0; i < objectives.Count; i++)
            {
                var row = Instantiate(objectiveRowPrefab, objectiveList);
                row.name = $"ObjectiveRow_{i:00}";

                // showProgress is false here: no attempt is underway, so an empty checkbox would
                // read as "not done yet" rather than "not started".
                row.Bind(i + 1, objectives[i], false, false, false);
                spawnedRows.Add(row.gameObject);
            }
        }

        private void BuildChecklist(Transform parent, IReadOnlyList<ChecklistItemInfo> items)
        {
            if (parent == null || checklistRowPrefab == null || items == null)
            {
                return;
            }

            foreach (var item in items)
            {
                var row = Instantiate(checklistRowPrefab, parent);
                row.name = $"ChecklistRow_{item.Id}";
                row.Bind(item);
                spawnedRows.Add(row.gameObject);
            }
        }

        private void ClearRows()
        {
            foreach (var row in spawnedRows)
            {
                if (row != null)
                {
                    Destroy(row);
                }
            }

            spawnedRows.Clear();
        }

        private void SetInteractable(bool interactable)
        {
            if (startMissionButton != null)
            {
                startMissionButton.interactable = interactable;
            }
        }

        /// <summary>
        /// The objective list's scroll viewport clips with a stencil Mask whose image is almost
        /// fully transparent; Unity culls that image, so the mask writes nothing and hides every
        /// row. A RectMask2D clips the same rectangle without depending on the image.
        /// </summary>
        private void UseRectMask(Transform list)
        {
            for (var node = list; node != null && node != transform; node = node.parent)
            {
                var mask = node.GetComponent<Mask>();
                if (mask == null || !mask.enabled)
                {
                    continue;
                }

                if (node.GetComponent<RectMask2D>() == null)
                {
                    node.gameObject.AddComponent<RectMask2D>();
                }

                mask.enabled = false;
            }
        }

        private void ShowDifficulty(bool visible)
        {
            if (difficultyStars != null)
            {
                foreach (var star in difficultyStars)
                {
                    if (star != null) star.gameObject.SetActive(visible);
                }
            }

            foreach (var text in GetComponentsInChildren<Text>(true))
            {
                if (text.name == "DifficultyLabel") text.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// The boss panel: the boss's picture when one has been rendered into Resources/MissionArt,
        /// otherwise the boss's name. Missions without a boss hide it.
        /// </summary>
        private void ShowBossPreview(string bossName, string missionId)
        {
            Transform frame = null;
            foreach (var rect in GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "BossPreviewFrame") { frame = rect; break; }
            }

            if (frame == null)
            {
                return;
            }

            frame.gameObject.SetActive(!string.IsNullOrEmpty(bossName));
            if (string.IsNullOrEmpty(bossName))
            {
                return;
            }

            var art = Resources.Load<Sprite>("MissionArt/" + missionId);
            var picture = frame.Find("Boss art")?.GetComponent<Image>();
            if (picture == null && art != null)
            {
                var go = new GameObject("Boss art", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(frame, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                picture = go.GetComponent<Image>();
                picture.raycastTarget = false;
                picture.preserveAspect = true;
            }

            if (picture != null)
            {
                picture.sprite = art;
                picture.enabled = art != null;
            }

            foreach (var caption in frame.GetComponentsInChildren<Text>(true))
            {
                caption.text = bossName.ToUpperInvariant();
                caption.gameObject.SetActive(art == null);
            }
        }

        private void TintStars(Image[] stars, int filledCount)
        {
            if (stars == null)
            {
                return;
            }

            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] != null)
                {
                    stars[i].color = i < filledCount ? starFilledColor : starEmptyColor;
                }
            }
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value ?? string.Empty;
            }
        }

        private static string FormatTime(float seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return $"{(int)span.TotalMinutes:00}:{span.Seconds:00}";
        }
    }
}
