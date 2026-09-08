using CircuiTrain.UI;
using CircuiTrain.UI.Mock;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the in-level HUD, its tool-slot prefab, and the shell-only debug panel that drives
    /// the mock session so the flow can be walked without gameplay.
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string ToolSlotPrefabPath = UiPrefabFolder + "/ToolSlot.prefab";
        private const string ViolationIconPath = "Assets/Art/UI/HUD/HUD_ViolationAlert_Icon.png";

        private const int ToolSlotCount = 6;

        private static UiScreen BuildHudScreen(Transform canvas, MockSessionStateProvider mockSession)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Hud");
            var screen = root.AddComponent<HudScreen>();
            var t = root.transform;

            // Stand-in for the 3D training rig this HUD will eventually overlay.
            var backdrop = UiBuildKit.CreateStretchedImage(t, "SimBackdrop", new Color32(0x0C, 0x0D, 0x1D, 0xFF));
            UiBuildKit.CreateText(backdrop.transform, "SimBackdropLabel", "SIMULATION VIEW\n(no gameplay behind this HUD)", 28,
                UiBuildKit.Placeholder, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(900, 90));

            // -- Top bar -------------------------------------------------------------------------
            var topBar = UiBuildKit.CreateImage(t, "TopBar", new Color(0f, 0f, 0f, 0.55f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 96));
            var tb = topBar.transform;

            UiBuildKit.CreateText(tb, "IntegrityCaption", "ELECTRICAL INTEGRITY", 13,
                UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32, -16), new Vector2(300, 20));

            var integrityBar = UiBuildKit.CreateProgressBar(tb, "IntegrityBar", UiBuildKit.Safe,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32, -44), new Vector2(420, 22));
            var integrityFill = integrityBar.fillRect.GetComponent<Image>();

            var integrityValue = UiBuildKit.CreateText(tb, "IntegrityValueText", "100%", 22,
                UiBuildKit.Title, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(464, -44), new Vector2(90, 26));

            var statePill = UiBuildKit.CreateImage(tb, "CircuitStatePill", UiBuildKit.Muted,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(260, 38));
            var stateLabel = UiBuildKit.CreateFilledText(statePill.transform, "CircuitStateLabel", "POWER OFF", 16, UiBuildKit.Title, FontStyle.Bold);

            var timerText = UiBuildKit.CreateText(tb, "TimerText", "00:00", 34,
                UiBuildKit.Title, FontStyle.Bold, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32, -14), new Vector2(220, 40));

            var timerCaption = UiBuildKit.CreateText(tb, "TimerCaption", "REMAINING", 12,
                UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32, -58), new Vector2(220, 18));

            // -- Boss panel ----------------------------------------------------------------------
            var bossPanel = UiBuildKit.CreatePanel(t, "BossPanel", new Color(0f, 0f, 0f, 0.45f),
                new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(720, 72));
            bossPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

            var bossName = UiBuildKit.CreateText(bossPanel.transform, "BossNameText", "—", 20,
                UiBuildKit.Title, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(-24, 26));

            var bossHealth = UiBuildKit.CreateProgressBar(bossPanel.transform, "BossHealthBar", UiBuildKit.Critical,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(-24, 18));

            // -- Objectives ----------------------------------------------------------------------
            var objectivePanel = UiBuildKit.CreatePanel(t, "ObjectivePanel", new Color(0f, 0f, 0f, 0.45f),
                new Vector2(0f, 1f), new Vector2(32, -220), new Vector2(560, 440));
            objectivePanel.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            UiBuildKit.CreateText(objectivePanel.transform, "ObjectivesCaption", "OBJECTIVES", 13,
                UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16, -14), new Vector2(300, 20));

            UiBuildKit.CreateScrollView(objectivePanel.transform, "ObjectiveScroll", 6f,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12, -40), new Vector2(536, 388),
                out RectTransform objectiveContent);

            // -- Tool quick bar ------------------------------------------------------------------
            var toolBarGo = new GameObject("ToolQuickBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            toolBarGo.transform.SetParent(t, false);
            UiBuildKit.SetRect(toolBarGo.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 32),
                new Vector2((ToolSlotCount * 104) + ((ToolSlotCount - 1) * 12), 104));

            var toolLayout = toolBarGo.GetComponent<HorizontalLayoutGroup>();
            toolLayout.spacing = 12f;
            toolLayout.childAlignment = TextAnchor.MiddleCenter;
            toolLayout.childControlWidth = true;
            toolLayout.childControlHeight = true;
            toolLayout.childForceExpandWidth = false;
            toolLayout.childForceExpandHeight = false;

            // -- Violation alert -----------------------------------------------------------------
            var alertPanel = UiBuildKit.CreatePanel(t, "ViolationAlert", new Color32(0x1A, 0x0C, 0x10, 0xF2),
                new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(940, 210));

            var alertBorder = UiBuildKit.CreateStretchedImage(alertPanel.transform, "ViolationBorder", UiBuildKit.Critical);
            alertBorder.transform.SetAsFirstSibling();
            alertBorder.GetComponent<RectTransform>().offsetMin = new Vector2(-4, -4);
            alertBorder.GetComponent<RectTransform>().offsetMax = new Vector2(4, 4);

            var alertIcon = UiBuildKit.CreateSpriteAt(alertPanel.transform, "AlertIcon", ViolationIconPath,
                new Vector2(0f, 0.5f), new Vector2(28, 0), new Vector2(96, 96));
            if (alertIcon != null)
            {
                alertIcon.preserveAspect = true;
            }

            var violationRule = UiBuildKit.CreateText(alertPanel.transform, "ViolationRuleText", "PEC RULE 00", 16,
                UiBuildKit.Critical, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(148, -22), new Vector2(500, 22));

            var violationSeverity = UiBuildKit.CreateText(alertPanel.transform, "ViolationSeverityText", "CRITICAL", 16,
                UiBuildKit.Critical, FontStyle.Bold, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28, -22), new Vector2(220, 22));

            var violationDescription = UiBuildKit.CreateText(alertPanel.transform, "ViolationDescriptionText",
                "Rule description", 20, UiBuildKit.Title, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(148, -54), new Vector2(760, 56));

            var violationDetails = UiBuildKit.CreateText(alertPanel.transform, "ViolationDetailsText",
                "Instance details", 16, UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(148, -118), new Vector2(760, 70));

            alertPanel.gameObject.SetActive(false);

            // -- Shell debug controls ------------------------------------------------------------
            BuildShellDebugControls(t, mockSession);

            // -- Prefab --------------------------------------------------------------------------
            var toolSlotPrefab = BuildToolSlotPrefab();

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "integrityBar", integrityBar);
                UiBuildKit.SetRef(so, "integrityFill", integrityFill);
                UiBuildKit.SetRef(so, "integrityValueText", integrityValue);
                UiBuildKit.SetRef(so, "circuitStatePill", statePill);
                UiBuildKit.SetRef(so, "circuitStateLabel", stateLabel);
                UiBuildKit.SetRef(so, "timerText", timerText);
                UiBuildKit.SetRef(so, "timerCaption", timerCaption);
                UiBuildKit.SetRef(so, "bossNameText", bossName);
                UiBuildKit.SetRef(so, "bossHealthBar", bossHealth);
                UiBuildKit.SetRef(so, "objectiveList", objectiveContent);
                UiBuildKit.SetRef(so, "objectiveRowPrefab", LoadObjectiveRowPrefab());
                UiBuildKit.SetRef(so, "toolBar", toolBarGo.transform);
                UiBuildKit.SetRef(so, "toolSlotPrefab", toolSlotPrefab);
                UiBuildKit.SetRef(so, "violationAlertPanel", alertPanel.gameObject);
                UiBuildKit.SetRef(so, "violationBorder", alertBorder);
                UiBuildKit.SetRef(so, "violationRuleText", violationRule);
                UiBuildKit.SetRef(so, "violationDescriptionText", violationDescription);
                UiBuildKit.SetRef(so, "violationDetailsText", violationDetails);
                UiBuildKit.SetRef(so, "violationSeverityText", violationSeverity);
            });

            return screen;
        }

        /// <summary>
        /// SHELL ONLY. Five buttons driving the mock session so the HUD changes, and so the results
        /// and failure screens are reachable by clicking. Removed with the real backend.
        /// </summary>
        private static void BuildShellDebugControls(Transform parent, MockSessionStateProvider mockSession)
        {
            var panel = UiBuildKit.CreatePanel(parent, "DebugControls_SHELL_ONLY", new Color32(0x1A, 0x16, 0x08, 0xE6),
                new Vector2(1f, 0f), new Vector2(-32, 32), new Vector2(320, 330));
            panel.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            UiBuildKit.AddPlaceholderOutline(panel);

            var controls = panel.gameObject.AddComponent<ShellDebugControls>();

            UiBuildKit.CreateText(panel.transform, "DebugCaption", "SHELL DEBUG — no real gameplay", 13,
                UiBuildKit.Placeholder, FontStyle.Bold, TextAnchor.UpperCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(-16, 20));

            var column = new GameObject("ButtonColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            column.transform.SetParent(panel.transform, false);
            UiBuildKit.SetRect(column.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(-24, 274));

            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var complete = DebugButton(column.transform, "CompleteObjectiveButton", "Complete Objective");
            var violation = DebugButton(column.transform, "RaiseViolationButton", "Raise Violation");
            var damage = DebugButton(column.transform, "DamageIntegrityButton", "Damage Integrity −15%");
            var forceWin = DebugButton(column.transform, "ForceCompleteButton", "Force Complete");
            var forceFail = DebugButton(column.transform, "ForceFailButton", "Force Fail");

            UiBuildKit.Configure(controls, so =>
            {
                UiBuildKit.SetRef(so, "mockSession", mockSession);
                UiBuildKit.SetRef(so, "completeObjectiveButton", complete);
                UiBuildKit.SetRef(so, "raiseViolationButton", violation);
                UiBuildKit.SetRef(so, "damageIntegrityButton", damage);
                UiBuildKit.SetRef(so, "forceCompleteButton", forceWin);
                UiBuildKit.SetRef(so, "forceFailButton", forceFail);
            });
        }

        private static Button DebugButton(Transform parent, string name, string label)
        {
            var button = UiBuildKit.CreateLayoutButton(parent, name, label, 280, 44);

            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.fontSize = 15;
            }

            return button;
        }

        private static ToolSlotView BuildToolSlotPrefab()
        {
            var go = new GameObject("ToolSlot", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ToolSlotView));
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));

            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = 104f;
            element.preferredHeight = 104f;

            var background = go.GetComponent<Image>();
            background.color = UiBuildKit.ButtonFill;

            var t = go.transform;

            var selectedOutline = UiBuildKit.CreateStretchedImage(t, "SelectedOutline", UiBuildKit.Accent);
            selectedOutline.GetComponent<RectTransform>().offsetMin = new Vector2(-3, -3);
            selectedOutline.GetComponent<RectTransform>().offsetMax = new Vector2(3, 3);
            selectedOutline.transform.SetAsFirstSibling();

            var icon = UiBuildKit.CreateImage(t, "Icon", Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(48, 48));
            icon.gameObject.SetActive(false);

            var placeholder = UiBuildKit.CreatePlaceholderRect(t, "IconPlaceholder", "TOOL",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(48, 48));

            var hotkey = UiBuildKit.CreateText(t, "HotkeyText", "1", 13,
                UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6, -4), new Vector2(20, 18));

            var label = UiBuildKit.CreateText(t, "Label", "Tool", 11,
                UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.UpperCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(-8, 32));

            var button = go.GetComponent<Button>();
            button.targetGraphic = background;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, UiBuildKit.Accent, 0.5f);
            colors.pressedColor = UiBuildKit.Accent;
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            button.colors = colors;

            var view = go.GetComponent<ToolSlotView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "selectButton", button);
                UiBuildKit.SetRef(so, "background", background);
                UiBuildKit.SetRef(so, "icon", icon);
                UiBuildKit.SetRef(so, "iconPlaceholder", placeholder.gameObject);
                UiBuildKit.SetRef(so, "label", label);
                UiBuildKit.SetRef(so, "hotkeyText", hotkey);
                UiBuildKit.SetRef(so, "selectedOutline", selectedOutline);
            });

            return SavePrefab(go, ToolSlotPrefabPath)?.GetComponent<ToolSlotView>();
        }
    }
}
