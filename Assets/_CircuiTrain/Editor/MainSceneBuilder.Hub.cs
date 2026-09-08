using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Hub — the screen between the Main Menu and Mission Select — from the
    /// menu/dashboard kit.
    ///
    /// <para>
    /// <b>What was left out, and why.</b> The reference dashboard this kit ships with has a much
    /// busier hub: Garage, Operations, Leaderboards down the side, and a bottom row of Messages,
    /// Inventory, Upgrades, Crew, Quick Job. None of those have a backing system in this project,
    /// so none of them are built. The sidebar is the four destinations that exist, and the bottom
    /// tile row is omitted entirely rather than shipped as five buttons that log and do nothing.
    /// </para>
    ///
    /// <para>
    /// <b>The hero graphic.</b> The reference art runs a wiring diagram into a train icon. Here the
    /// same treatment runs a schematic symbol (<c>bracket_card</c>) along dashed conductor runs
    /// into an energised panel (<c>power_card</c>) — the payoff of a correctly wired circuit, which
    /// is what this project is actually about. No train silhouette is used, and none of the kit's
    /// train, rail, or route elements are referenced.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string DailyDrillRowPrefabPath = UiPrefabFolder + "/DailyDrillRow.prefab";

        private const float SidebarWidth = 380f;
        private const float RightColumnWidth = 520f;

        /// <summary>
        /// Builds <c>Screen_Hub</c> under <paramref name="canvas"/> and returns it for registration
        /// with the flow controller.
        /// </summary>
        public static UiScreen BuildHubScreen(Transform canvas, UIStyleKit kit, UI.Audio.UiSoundBinder binder = null)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Hub");
            var screen = root.AddComponent<HubScreen>();
            var t = root.transform;

            UiBuildKit.CreateStretchedImage(t, "Background", kit.Ground);

            Button missions, handbook, options, exit;
            BuildHubSidebar(t, kit, out missions, out handbook, out options, out exit);

            Text heroCaption;
            Button heroContinue;
            BuildHubHero(t, kit, out heroCaption, out heroContinue);

            Text rankLabel, xpLabel, modulesLabel;
            ProgressBarView rankBar;
            BuildTraineeCard(t, kit, out rankLabel, out xpLabel, out rankBar, out modulesLabel);

            Text periodLabel, emptyLabel;
            RectTransform drillList;
            BuildDrillsPanel(t, kit, out periodLabel, out drillList, out emptyLabel);

            DailyDrillRowView rowPrefab = BuildDailyDrillRowPrefab(kit);

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "missionsButton", missions);
                UiBuildKit.SetRef(so, "handbookButton", handbook);
                UiBuildKit.SetRef(so, "optionsButton", options);
                UiBuildKit.SetRef(so, "exitButton", exit);

                UiBuildKit.SetRef(so, "heroCaptionLabel", heroCaption);
                UiBuildKit.SetRef(so, "heroContinueButton", heroContinue);

                UiBuildKit.SetRef(so, "rankLabel", rankLabel);
                UiBuildKit.SetRef(so, "xpLabel", xpLabel);
                UiBuildKit.SetRef(so, "rankBarView", rankBar);
                UiBuildKit.SetRef(so, "modulesCompletedLabel", modulesLabel);

                UiBuildKit.SetRef(so, "drillPeriodLabel", periodLabel);
                UiBuildKit.SetRef(so, "drillList", drillList);
                UiBuildKit.SetRef(so, "drillRowPrefab", rowPrefab);
                UiBuildKit.SetRef(so, "drillEmptyLabel", emptyLabel);

                UiBuildKit.SetRef(so, "soundBinder", binder);
            });

            return screen;
        }

        // -- Sidebar -------------------------------------------------------------------------------

        private static void BuildHubSidebar(Transform parent, UIStyleKit kit,
            out Button missions, out Button handbook, out Button options, out Button exit)
        {
            var panel = UiBuildKit.CreateImage(parent, "Sidebar", Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(SidebarWidth * 0.5f + 32f, 0f), new Vector2(SidebarWidth, -64f));

            UiKitDressing.DressHud(panel, "sidebar_panel");

            UiComponentFactory.Header(kit, panel.transform, "SidebarHeading", "Hub", kit.SizeH2, kit.Amber,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(-56f, 40f));

            var list = UiBuildKit.CreateVerticalList(panel.transform, "NavList", 14f,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -100f), new Vector2(-56f, 0f));

            missions = BuildNavButton(list, kit, "Nav_Missions", "Missions", "map_icon_btn", true);
            handbook = BuildNavButton(list, kit, "Nav_Handbook", "Handbook", "brackets_icon_btn", false);
            options = BuildNavButton(list, kit, "Nav_Options", "Options", "gear_icon_btn", false);

            // No icon on Exit: every glyph in the kit means something else, and a misleading icon on
            // the one destructive-looking action is worse than none.
            exit = BuildNavButton(list, kit, "Nav_Exit", "Exit", null, false);
        }

        private static Button BuildNavButton(RectTransform list, UIStyleKit kit, string name, string label,
            string iconElement, bool isPrimary)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(list, false);

            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = 78f;
            element.flexibleHeight = 0f;

            var image = go.GetComponent<Image>();
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            UiKitDressing.Dress(image, UiKitSprites.Menu(isPrimary ? "play_tile" : "wide_panel_a"), true, Color.white);

            // Sprite art already carries its state colours, so the tint block only lifts brightness.
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);
            button.colors = colors;

            float textInset = 28f;

            if (!string.IsNullOrEmpty(iconElement))
            {
                var icon = UiBuildKit.CreateImage(go.transform, "Icon", Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(22f, 0f), new Vector2(46f, 46f));

                UiKitDressing.DressMenu(icon, iconElement);
                icon.raycastTarget = false;
                textInset = 84f;
            }

            var text = UiComponentFactory.Header(kit, go.transform, "Label", label, kit.SizeH3,
                isPrimary ? kit.TextOnAmber : kit.TextPrimary, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(textInset * 0.5f, 0f), new Vector2(-textInset - 16f, 0f));
            text.raycastTarget = false;

            return button;
        }

        // -- Hero ----------------------------------------------------------------------------------

        private static void BuildHubHero(Transform parent, UIStyleKit kit, out Text caption, out Button continueButton)
        {
            var panel = UiBuildKit.CreateImage(parent, "Hero", Color.white,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2((SidebarWidth - RightColumnWidth) * 0.5f + 16f, 0f),
                new Vector2(-(SidebarWidth + RightColumnWidth + 128f), 620f));

            UiKitDressing.DressMenu(panel, "large_panel_a");
            UiKitDressing.AddCornerFrame(panel.rectTransform, 40f, kit.Amber);

            // The one locked piece of branding. Reused from the Main Menu at a smaller scale and
            // without its subtitle, so there is still only one definition of the mark.
            BuildWordmark(kit, panel.transform, 0.42f, -56f, false);

            BuildHeroDiagram(panel.transform, kit);

            caption = UiComponentFactory.Body(kit, panel.transform, "HeroCaption", string.Empty, kit.SizeBody,
                kit.TextMuted, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 130f), new Vector2(-80f, 32f));

            continueButton = BuildEnergyCta(kit, panel.transform, "HeroContinueButton", "Continue Training");
        }

        /// <summary>
        /// The hero call-to-action: the kit's square energy button with its label set below it.
        ///
        /// <para>
        /// <c>energy_button_primary/active/inactive/disabled</c> are square and bake a lightning bolt
        /// into the art, so they cannot be stretched behind a word — they are an icon button or
        /// nothing. Starting the next module is the one primary "energise" action in the shell, which
        /// is where they earn their place. See the note in <see cref="UiKitRetrofit"/> about the HUD
        /// having no equivalent control yet.
        /// </para>
        /// </summary>
        private static Button BuildEnergyCta(UIStyleKit kit, Transform parent, string name, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 62f), new Vector2(96f, 96f));

            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            UiKitDressing.DressEnergyButton(button);

            // Below the button, not inside it: the art has no room for type.
            var caption = UiComponentFactory.Header(kit, go.transform, "Label", label, kit.SizeSmall, kit.Amber,
                TextAnchor.UpperCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(320f, 24f));
            caption.raycastTarget = false;

            return button;
        }

        /// <summary>
        /// Schematic symbol → conductor run → energised panel. The kit's own elements, arranged to
        /// say "wire it correctly and the panel lights". Non-interactive throughout.
        /// </summary>
        private static void BuildHeroDiagram(Transform parent, UIStyleKit kit)
        {
            var row = new GameObject("HeroDiagram", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);

            var rect = row.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 10f), new Vector2(760f, 200f));

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.spacing = 14f;

            AddDiagramPiece(row.transform, "Diagram_Schematic", UiKitSprites.Menu("bracket_card"), new Vector2(190f, 165f));

            for (int i = 0; i < 4; i++)
            {
                AddDiagramPiece(row.transform, $"Diagram_Run_{i}",
                    UiKitSprites.Menu(i % 2 == 0 ? "dashed_line_a" : "dashed_line_b"), new Vector2(52f, 32f));
            }

            AddDiagramPiece(row.transform, "Diagram_LivePanel", UiKitSprites.Menu("power_card"), new Vector2(198f, 165f));
        }

        private static void AddDiagramPiece(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            if (sprite == null)
            {
                return;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = size;

            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = size.x;
            element.preferredHeight = size.y;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        // -- Trainee card --------------------------------------------------------------------------

        private static void BuildTraineeCard(Transform parent, UIStyleKit kit,
            out Text rankLabel, out Text xpLabel, out ProgressBarView rankBar, out Text modulesLabel)
        {
            var panel = UiBuildKit.CreateImage(parent, "TraineeCard", Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-32f, -32f), new Vector2(RightColumnWidth, 260f));

            UiKitDressing.DressMenu(panel, "large_panel_b");
            UiKitDressing.AddCornerMarkers(panel.rectTransform, "corner_marker_gold", 20f);

            // "Trainee", not "Engineer": the learner is a trainee until the assessment says
            // otherwise, and the rank underneath comes from ProgressRules, not a made-up level.
            UiComponentFactory.Header(kit, panel.transform, "Heading", "Trainee", kit.SizeH3, kit.Amber,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -36f), new Vector2(-64f, 30f));

            // Same chip the Main Menu and Mission Select use, re-anchored into this card.
            RectTransform chip = BuildRankChip(kit, panel.transform, out rankLabel, out xpLabel, out rankBar);
            chip.name = "RankChip";
            UiBuildKit.SetRect(chip, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(-56f, 104f));

            UiKitDressing.DressMenuPanel(chip, "wide_panel_a");
            DressKitProgressBar(rankBar, "grey_outline_track", "gold_fill_bar");

            modulesLabel = UiComponentFactory.Body(kit, panel.transform, "ModulesCompletedLabel", string.Empty,
                kit.SizeSmall, kit.TextMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(-64f, 24f));
        }

        // -- Daily Drills --------------------------------------------------------------------------

        private static void BuildDrillsPanel(Transform parent, UIStyleKit kit,
            out Text periodLabel, out RectTransform list, out Text emptyLabel)
        {
            var panel = UiBuildKit.CreateImage(parent, "DrillsPanel", Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-32f, 32f), new Vector2(RightColumnWidth, 660f));

            UiKitDressing.DressMenu(panel, "large_panel_b");
            UiKitDressing.AddCornerMarkers(panel.rectTransform, "corner_marker_gold", 20f);

            // "Daily Drills", not "Daily Challenges": a drill is a repeat of a real competency task,
            // which is what these are. No kW targets or delivery quotas — this trains wiring, not
            // logistics.
            UiComponentFactory.Header(kit, panel.transform, "Heading", "Daily Drills", kit.SizeH3, kit.Amber,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(-64f, 30f));

            periodLabel = UiComponentFactory.Body(kit, panel.transform, "PeriodLabel", string.Empty, kit.SizeSmall,
                kit.TextMuted, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -66f), new Vector2(-64f, 24f));

            list = UiBuildKit.CreateVerticalList(panel.transform, "DrillList", 12f,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(-64f, 0f));

            emptyLabel = UiComponentFactory.Body(kit, panel.transform, "EmptyLabel", "No drills available",
                kit.SizeBody, kit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -160f), new Vector2(-64f, 40f));

            emptyLabel.gameObject.SetActive(false);
        }

        private static DailyDrillRowView BuildDailyDrillRowPrefab(UIStyleKit kit)
        {
            var go = new GameObject("DailyDrillRow", typeof(RectTransform), typeof(Image), typeof(Button),
                typeof(LayoutElement), typeof(DailyDrillRowView));

            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = 96f;
            element.flexibleHeight = 0f;

            var background = go.GetComponent<Image>();
            UiKitDressing.Dress(background, UiKitSprites.Menu("wide_panel_a"), true, Color.white);

            var button = go.GetComponent<Button>();
            button.targetGraphic = background;

            var marker = UiBuildKit.CreateImage(go.transform, "CompletionMarker", kit.Muted,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(24f, 0f), new Vector2(20f, 20f));

            UiKitDressing.DressHud(marker, "indicator_dot_small");
            marker.raycastTarget = false;

            var moduleText = UiComponentFactory.Label(kit, go.transform, "ModuleText", "Module", kit.SizeSmall,
                kit.Amber, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(24f, -18f), new Vector2(-104f, 20f));

            var taskText = UiComponentFactory.Body(kit, go.transform, "TaskText", "Objective", kit.SizeBody,
                kit.TextMuted, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(24f, -42f), new Vector2(-104f, 44f));

            var view = go.GetComponent<DailyDrillRowView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "moduleText", moduleText);
                UiBuildKit.SetRef(so, "taskText", taskText);
                UiBuildKit.SetRef(so, "completionMarker", marker);
                UiBuildKit.SetRef(so, "launchButton", button);
                UiBuildKit.SetColor(so, "pendingTextColor", kit.TextMuted);
                UiBuildKit.SetColor(so, "completeTextColor", kit.Success);
                UiBuildKit.SetColor(so, "markerEmptyColor", kit.Muted);
                UiBuildKit.SetColor(so, "markerFilledColor", kit.Success);
            });

            return SavePrefab(go, DailyDrillRowPrefabPath)?.GetComponent<DailyDrillRowView>();
        }

        /// <summary>
        /// Swaps a <see cref="ProgressBarView"/>'s flat track and fill graphics for kit art, leaving
        /// its behaviour and colour parameterization alone.
        /// </summary>
        private static void DressKitProgressBar(ProgressBarView bar, string trackElement, string fillElement,
            bool fromHudKit = false)
        {
            if (bar == null)
            {
                return;
            }

            var track = bar.transform.Find("Track")?.GetComponent<Image>();
            var fill = bar.transform.Find("Track/Fill")?.GetComponent<Image>();

            if (fromHudKit)
            {
                UiKitDressing.DressHud(track, trackElement, Color.white);
                UiKitDressing.Dress(fill, UiKitSprites.HudFill(fillElement), true);
            }
            else
            {
                UiKitDressing.DressMenu(track, trackElement, Color.white);
                UiKitDressing.DressMenu(fill, fillElement);
            }
        }
    }
}
