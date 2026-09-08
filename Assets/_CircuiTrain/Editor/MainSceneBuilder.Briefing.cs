using System.Collections.Generic;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Mission Briefing screen plus the objective-row and checklist-row prefabs it
    /// instantiates. The objective row prefab is also used by the HUD, so it is built here and
    /// reused rather than duplicated.
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string ObjectiveRowPrefabPath = UiPrefabFolder + "/ObjectiveRow.prefab";
        private const string ChecklistRowPrefabPath = UiPrefabFolder + "/ChecklistRow.prefab";

        private const float PanelWidth = 1400f;
        private const float PanelHeight = 830f;

        private static UiScreen BuildBriefingScreen(Transform canvas)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Briefing");
            var screen = root.AddComponent<BriefingScreen>();
            var t = root.transform;

            // Modal over a dimmed Mission Select.
            UiBuildKit.CreateStretchedImage(t, "DimBackdrop",
                new Color(UiBuildKit.Background.r, UiBuildKit.Background.g, UiBuildKit.Background.b, 0.86f));

            var panel = UiBuildKit.CreatePanel(t, "Panel", UiBuildKit.Panel,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PanelWidth, PanelHeight));
            var p = panel.transform;

            UiBuildKit.CreateImage(p, "PanelTopRule", UiBuildKit.Accent,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 5));

            // -- Header (left column) ------------------------------------------------------------
            var titleText = TopLeftText(p, "TitleText", "Module Title", 34, UiBuildKit.Title, FontStyle.Bold,
                new Vector2(32, -28), new Vector2(820, 44));

            var competencyText = TopLeftText(p, "CompetencyText", "Competency Unit", 16, UiBuildKit.Subtitle, FontStyle.Normal,
                new Vector2(32, -78), new Vector2(820, 24));

            var briefingBody = TopLeftText(p, "BriefingBodyText", "Briefing copy.", 16, UiBuildKit.Subtitle, FontStyle.Normal,
                new Vector2(32, -112), new Vector2(820, 88));

            // Difficulty, top-right of the panel header.
            TopLeftText(p, "DifficultyLabel", "DIFFICULTY", 12, UiBuildKit.Subtitle, FontStyle.Bold,
                new Vector2(884, -34), new Vector2(100, 20));

            var difficultyStars = new List<Image>();
            for (int i = 0; i < DifficultyStarCount; i++)
            {
                difficultyStars.Add(UiBuildKit.CreateImage(p, $"DifficultyStar_{i}", UiBuildKit.Track,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(992 + (i * 26), -28), new Vector2(20, 20)));
            }

            // -- Objectives ----------------------------------------------------------------------
            TopLeftText(p, "ObjectivesLabel", "OBJECTIVES", 13, UiBuildKit.Subtitle, FontStyle.Bold,
                new Vector2(32, -212), new Vector2(300, 20));

            UiBuildKit.CreateScrollView(p, "ObjectiveScroll", 8f,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32, -238), new Vector2(820, 286),
                out RectTransform objectiveContent);

            // -- Checklists ----------------------------------------------------------------------
            TopLeftText(p, "PpeLabel", "REQUIRED PPE", 13, UiBuildKit.Subtitle, FontStyle.Bold,
                new Vector2(32, -540), new Vector2(300, 20));

            var ppeList = UiBuildKit.CreateVerticalList(p, "PpeList", 6f,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32, -566), new Vector2(400, 180));

            TopLeftText(p, "ToolsLabel", "REQUIRED TOOLS", 13, UiBuildKit.Subtitle, FontStyle.Bold,
                new Vector2(452, -540), new Vector2(300, 20));

            var toolList = UiBuildKit.CreateVerticalList(p, "ToolList", 6f,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(452, -566), new Vector2(400, 180));

            // -- Boss preview (right column) -----------------------------------------------------
            UiBuildKit.CreatePlaceholderRect(p, "BossPreviewFrame", "BOSS PREVIEW\n(no art yet)",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(884, -70), new Vector2(484, 300));

            var bossNameText = TopLeftText(p, "BossNameText", "—", 22, UiBuildKit.Title, FontStyle.Bold,
                new Vector2(884, -380), new Vector2(484, 30));

            // -- Assessment rules ----------------------------------------------------------------
            TopLeftText(p, "RulesLabel", "ASSESSMENT RULES", 13, UiBuildKit.Subtitle, FontStyle.Bold,
                new Vector2(884, -424), new Vector2(300, 20));

            var timeLimitText = TopLeftText(p, "TimeLimitText", "Time limit: —", 16, UiBuildKit.Subtitle, FontStyle.Normal,
                new Vector2(884, -450), new Vector2(484, 26));

            var hazardText = TopLeftText(p, "HazardAllowanceText", "Safety: —", 16, UiBuildKit.Subtitle, FontStyle.Normal,
                new Vector2(884, -480), new Vector2(484, 48));

            // -- Buttons -------------------------------------------------------------------------
            var backButton = UiBuildKit.CreateButton(p, "BackButton", "< Back",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32, 28), new Vector2(220, 60));

            var startButton = UiBuildKit.CreateButton(p, "StartMissionButton", "Start Mission",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32, 28), new Vector2(340, 60));

            // -- Row prefabs ---------------------------------------------------------------------
            var objectiveRowPrefab = BuildObjectiveRowPrefab();
            var checklistRowPrefab = BuildChecklistRowPrefab();

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "titleText", titleText);
                UiBuildKit.SetRef(so, "competencyText", competencyText);
                UiBuildKit.SetRef(so, "briefingBodyText", briefingBody);
                UiBuildKit.SetObjectList(so, "difficultyStars", difficultyStars);
                UiBuildKit.SetRef(so, "objectiveList", objectiveContent);
                UiBuildKit.SetRef(so, "objectiveRowPrefab", objectiveRowPrefab);
                UiBuildKit.SetRef(so, "ppeList", ppeList);
                UiBuildKit.SetRef(so, "toolList", toolList);
                UiBuildKit.SetRef(so, "checklistRowPrefab", checklistRowPrefab);
                UiBuildKit.SetRef(so, "bossNameText", bossNameText);
                UiBuildKit.SetRef(so, "timeLimitText", timeLimitText);
                UiBuildKit.SetRef(so, "hazardAllowanceText", hazardText);
                UiBuildKit.SetRef(so, "backButton", backButton);
                UiBuildKit.SetRef(so, "startMissionButton", startButton);
            });

            return screen;
        }

        /// <summary>Text anchored to its parent's top-left corner — the layout idiom used throughout the briefing panel.</summary>
        private static Text TopLeftText(Transform parent, string name, string content, int fontSize, Color color, FontStyle style,
            Vector2 anchoredPosition, Vector2 size)
        {
            return UiBuildKit.CreateText(parent, name, content, fontSize, color, style, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPosition, size);
        }

        /// <summary>
        /// Builds the objective row prefab. Used by both the Briefing and the HUD — the HUD passes
        /// showProgress: true so the checkbox and current-marker appear.
        /// </summary>
        private static ObjectiveRowView BuildObjectiveRowPrefab()
        {
            var go = new GameObject("ObjectiveRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ObjectiveRowView));
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 52));

            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            go.GetComponent<LayoutElement>().preferredHeight = 52f;

            var t = go.transform;

            var currentMarker = UiBuildKit.CreateImage(t, "CurrentMarker", UiBuildKit.Accent,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(4, 0));

            var checkbox = UiBuildKit.CreateImage(t, "Checkbox", UiBuildKit.Track,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16, 0), new Vector2(20, 20));

            var indexText = UiBuildKit.CreateText(t, "IndexText", "01", 14, UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46, 0), new Vector2(28, 20));

            var descriptionText = UiBuildKit.CreateText(t, "DescriptionText", "Objective description", 15,
                UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(80, 0), new Vector2(-320, -8));

            var stateChip = UiBuildKit.CreateImage(t, "StateChip", UiBuildKit.Muted,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(180, 24));
            var stateChipLabel = UiBuildKit.CreateFilledText(stateChip.transform, "StateChipLabel", "POWER OFF", 12, UiBuildKit.Title, FontStyle.Bold);

            var view = go.GetComponent<ObjectiveRowView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "indexText", indexText);
                UiBuildKit.SetRef(so, "descriptionText", descriptionText);
                UiBuildKit.SetRef(so, "checkbox", checkbox);
                UiBuildKit.SetRef(so, "stateChip", stateChip);
                UiBuildKit.SetRef(so, "stateChipLabel", stateChipLabel);
                UiBuildKit.SetRef(so, "currentMarker", currentMarker);
            });

            return SavePrefab(go, ObjectiveRowPrefabPath)?.GetComponent<ObjectiveRowView>();
        }

        private static ChecklistRowView BuildChecklistRowPrefab()
        {
            var go = new GameObject("ChecklistRow", typeof(RectTransform), typeof(LayoutElement), typeof(ChecklistRowView));
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 30));

            go.GetComponent<LayoutElement>().preferredHeight = 30f;

            var t = go.transform;

            var icon = UiBuildKit.CreateImage(t, "Icon", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(22, 22));
            icon.gameObject.SetActive(false);

            var placeholder = UiBuildKit.CreatePlaceholderRect(t, "IconPlaceholder", string.Empty,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(22, 22));

            var label = UiBuildKit.CreateText(t, "Label", "Item", 15, UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(36, 0), new Vector2(-40, 0));

            var view = go.GetComponent<ChecklistRowView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "icon", icon);
                UiBuildKit.SetRef(so, "iconPlaceholder", placeholder.gameObject);
                UiBuildKit.SetRef(so, "label", label);
            });

            return SavePrefab(go, ChecklistRowPrefabPath)?.GetComponent<ChecklistRowView>();
        }

        /// <summary>
        /// Loads the objective row prefab built by <see cref="BuildObjectiveRowPrefab"/>. The HUD
        /// uses the same prefab as the Briefing, so it loads the saved asset rather than building a
        /// second copy. Requires the Briefing to have been built first in the same run — it is
        /// ordered ahead of the HUD in the screen list for exactly this reason.
        /// </summary>
        private static ObjectiveRowView LoadObjectiveRowPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectiveRowPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[MainSceneBuilder] Objective row prefab missing at '{ObjectiveRowPrefabPath}'. " +
                               "The Briefing screen must be built before the HUD.");
                return null;
            }

            return prefab.GetComponent<ObjectiveRowView>();
        }

        /// <summary>Saves a built GameObject as a prefab asset and destroys the temporary instance.</summary>
        private static GameObject SavePrefab(GameObject go, string path)
        {
            UiBuildKit.EnsureFolder(UiPrefabFolder);

            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);

            if (saved == null)
            {
                Debug.LogError($"[MainSceneBuilder] Failed to save prefab '{path}'.");
            }
            else
            {
                Debug.Log($"[MainSceneBuilder] Saved prefab '{path}'.");
            }

            return saved;
        }
    }
}
