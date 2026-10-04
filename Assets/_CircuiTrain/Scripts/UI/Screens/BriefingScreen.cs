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
                // Enter preparation first. Only the workflow's Ready action starts scoring.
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
            if (Services.Training != null)
                SetText(hazardAllowanceText, "Disconnected selection trainer. Quiz errors affect rubric items; no quiz safety auto-fail.");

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
