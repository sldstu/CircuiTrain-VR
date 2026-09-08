using System.Collections.Generic;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Main Menu (Dashboard) screen from the approved
    /// <c>main_menu_reference.html</c>: a top bar over a
    /// <c>grid-template-columns: 236px 1fr 300px</c> row, inside a 1240px column.
    ///
    /// <para>
    /// Every measurement below is that file's own value put through <see cref="DashPx"/>; nothing
    /// is re-proportioned by eye. The reference's palette is identical to the Login screen's — both
    /// declare the same fourteen <c>:root</c> custom properties — so the colours are aliased from
    /// <see cref="MainSceneBuilder"/>'s <c>Access</c> set rather than declared a second time and
    /// left to drift.
    /// </para>
    ///
    /// <para>
    /// Nothing here uses a fixed canvas position. The screen is a stack of layout groups with a
    /// content size fitter at each level, and every RectTransform states its own anchors and pivot,
    /// so the design holds its proportions when the canvas scaler resolves a different resolution.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        // -- Palette -------------------------------------------------------------------------------
        // main_menu_reference.html and login_register_reference.html share a :root block verbatim.
        // Aliased rather than re-declared so the two screens cannot end up with different #141B2E.
        //
        // These are properties, not fields. The Access* fields they read live in a different file of
        // this same partial class, and C# only orders static field initialisers within one file --
        // across files the order is whatever the compiler happened to pick. As fields these read
        // default(Color) and every panel, pill and label came out transparent black; as properties
        // they are not read until a build actually asks for them.
        private static Color DashBg { get { return AccessBg; } }
        private static Color DashPanel { get { return AccessPanel; } }
        private static Color DashBorder { get { return AccessBorder; } }
        private static Color DashBorderSoft { get { return AccessBorderSoft; } }
        private static Color DashInputBg { get { return AccessInputBg; } }
        private static Color DashAccent { get { return AccessAccent; } }
        private static Color DashAccentHover { get { return AccessAccentHover; } }
        private static Color DashText { get { return AccessText; } }
        private static Color DashTextDim { get { return AccessTextDim; } }
        private static Color DashTextFaint { get { return AccessTextFaint; } }
        private static Color DashCornerAccent { get { return AccessCornerAccent; } }
        private static Color DashBackdropGrid { get { return AccessBackdropGrid; } }
        private static Color DashPanelRaised { get { return AccessPanelRaised; } }
        private static Color DashAccentInk { get { return AccessAccentInk; } }
        private static Color DashDanger { get { return AccessDanger; } }

        /// <summary>.btn .sub { opacity: 0.75 } over --accent-ink.</summary>
        private static Color DashAccentInkSub
        {
            get { return new Color(DashAccentInk.r, DashAccentInk.g, DashAccentInk.b, 0.75f); }
        }
        private static Color DashSuccess { get { return AccessSuccess; } }

        /// <summary>.nav-item.is-primary .nsub { color: rgba(242,169,0,0.65); }</summary>
        private static Color DashAccentSub
        {
            get { return new Color(DashAccent.r, DashAccent.g, DashAccent.b, 0.65f); }
        }

        // -- Shell metrics -------------------------------------------------------------------------
        // .app  { max-width: 1240px; gap: 16px; }
        // .grid { grid-template-columns: 236px 1fr 300px; gap: 16px; align-items: start; }
        private static readonly float DashAppWidth = DashPx(1240f);
        private static readonly float DashAppGap = DashPx(16f);
        private static readonly float DashSidebarWidth = DashPx(236f);
        private static readonly float DashRightWidth = DashPx(300f);

        /// <summary>
        /// The <c>1fr</c> centre column, taken as what the row has left rather than as
        /// <c>DashPx(672)</c>. Rounding each of the three widths independently can leave the row a
        /// pixel wider or narrower than the app; measuring the flexible one from the remainder is
        /// what the browser does, and it makes the three always add up.
        /// </summary>
        private static readonly float DashCenterWidth =
            DashAppWidth - DashSidebarWidth - DashRightWidth - DashAppGap * 2f;

        // .panel { padding: 20px; }  .hero-panel { padding: 24px 24px 20px; }
        private static readonly float DashPanelPad = DashPx(20f);
        private static readonly float DashHeroPadTop = DashPx(24f);
        private static readonly float DashHeroPadSide = DashPx(24f);

        // .right-col { gap: 14px; }
        private static readonly float DashRightGap = DashPx(14f);

        // .topbar — its height is the tallest thing in it, the 38px gear button.
        private static readonly float DashTopBarHeight = DashPx(38f);
        private static readonly float DashTopBarInset = DashPx(2f);   // .topbar padding: 0 2px
        private static readonly float DashStatStripGap = DashPx(10f); // .stat-strip gap
        private static readonly float DashPillHeight = DashPx(35f);   // 8px padding + a 15px line + 8px
        private static readonly float DashPillPadSide = DashPx(14f);
        private static readonly float DashPillGap = DashPx(8f);
        private static readonly float DashPillIcon = DashPx(15f);
        private static readonly float DashGearSize = DashPx(38f);
        private static readonly float DashGearIcon = DashPx(16f);

        // .sys-status { padding: 16px 18px 14px; border-bottom: 1px solid var(--border-soft); }
        private static readonly float DashSysPadTop = DashPx(16f);
        private static readonly float DashSysPadSide = DashPx(18f);
        private static readonly float DashSysPadBottom = DashPx(14f);
        private static readonly float DashSysBlockGap = DashPx(4f);  // .lbl-block gap
        private static readonly float DashStatusGap = DashPx(6f);    // .status gap
        private static readonly float DashStatusDot = DashPx(6f);    // .status .dot
        private static readonly float DashPulseWidth = DashPx(30f);  // the .pulse svg viewBox
        private static readonly float DashPulseHeight = DashPx(16f);

        // .nav-list { gap: 6px; padding: 14px 14px 10px; }
        private static readonly float DashNavListGap = DashPx(6f);
        private static readonly float DashNavListPadTop = DashPx(14f);
        private static readonly float DashNavListPadSide = DashPx(14f);
        private static readonly float DashNavListPadBottom = DashPx(10f);

        // .nav-item { gap: 12px; padding: 11px 12px; }
        private static readonly float DashNavItemGap = DashPx(12f);
        private static readonly float DashNavItemPadY = DashPx(11f);
        private static readonly float DashNavItemPadX = DashPx(12f);
        private static readonly float DashNavIcon = DashPx(16f);      // .nic, 16px on four of the five
        private static readonly float DashNavIconPlay = DashPx(17f);  // Missions' play glyph is 17px
        private static readonly float DashNavItemWidth =
            DashSidebarWidth - DashNavListPadSide * 2f;

        // .sidebar-foot { padding: 12px 18px 16px; border-top: 1px solid var(--border-soft); }
        private static readonly float DashFootPadTop = DashPx(12f);
        private static readonly float DashFootPadSide = DashPx(18f);
        private static readonly float DashFootPadBottom = DashPx(16f);

        // -- Hero metrics --------------------------------------------------------------------------
        // .hero-panel has no gap of its own; these are the margins its children carry.
        private static readonly float DashWordmarkHeight = DashPx(68f);       // .wordmark-img height
        private static readonly float DashTaglineGap = DashPx(4f);            // .tagline margin-top
        private static readonly float DashTaglineBottom = DashPx(16f);        // .tagline margin-bottom
        private static readonly float DashTaglineMarkGap = DashPx(12f);       // .tagline::before margin
        private static readonly float DashTaglineMark = DashPx(5f);           // the mark's own box
        private static readonly float DashHeroGraphicBottom = DashPx(14f);    // .hero-graphic margin-bottom
        private static readonly float DashStatRowBottom = DashPx(4f);         // .stat-row margin-bottom
        private static readonly float DashCtaGap = DashPx(14f);               // .cta-panel margin-top

        /// <summary>The hero panel's content box, inside its 24px of side padding.</summary>
        private static readonly float DashHeroContentWidth = DashCenterWidth - DashHeroPadSide * 2f;

        // .hero-graphic { width: 100%; max-width: 460px } over a viewBox of 460x130. The content
        // box is wider than the cap at this scale, so the cap is what the graphic is drawn at.
        private static readonly float DashHeroGraphicWidth = DashPx(460f);
        private static readonly float DashHeroGraphicHeight = Mathf.Round(DashPx(460f) * (130f / 460f));

        // .stat-row { gap: 10px }  .stat-box { padding: 10px 6px }  .stat-box .k { margin-bottom: 4px }
        private static readonly float DashStatRowGap = DashPx(10f);
        private static readonly float DashStatBoxPadX = DashPx(6f);
        private static readonly float DashStatBoxPadY = DashPx(10f);
        private static readonly float DashStatKeyGap = DashPx(4f);

        // .state-box { gap: 4px; padding: 10px 14px; min-width: 92px }  .lamp { width: 9px }
        private static readonly float DashStateBoxGap = DashPx(4f);
        private static readonly float DashStateBoxPadX = DashPx(14f);
        private static readonly float DashStateBoxPadY = DashPx(10f);
        private static readonly float DashStateBoxMinWidth = DashPx(92f);
        private static readonly float DashStateLamp = DashPx(9f);

        // .btn { gap: 10px; padding: 16px 20px }  its glyph is 16px  .sub { margin-top: 2px }
        private static readonly float DashCtaIconGap = DashPx(10f);
        private static readonly float DashCtaPadX = DashPx(20f);
        private static readonly float DashCtaPadY = DashPx(16f);
        private static readonly float DashCtaIcon = DashPx(16f);
        private static readonly float DashCtaSubGap = DashPx(2f);

        /// <summary>
        /// Every word <c>.state-box .st</c> can read, so the <c>auto</c> track can be sized once
        /// against the widest of them instead of resizing under the four boxes beside it, and
        /// matched by <see cref="DashboardScreen"/> when it writes one of them in.
        ///
        /// <para>
        /// The first is what the box is built showing. That is Safe, which is what the reference
        /// shows, rather than Off, which is what an unstarted session would report — the screen
        /// overwrites it from the session on the way in either way.
        /// </para>
        /// </summary>
        private static readonly string[] DashCircuitStateWords = { "SAFE", "HAZARDOUS", "OFF" };

        /// <summary>Every <c>1px solid</c> rule in the reference, in this screen's pixels.</summary>
        private static readonly float DashHairline = Mathf.Max(1f, DashboardScreenArt.Scale);

        // -- Type scale ----------------------------------------------------------------------------
        // The reference sets Rajdhani for display and numerics and Inter for body text. Neither is
        // in the project — every existing screen, the approved Login one included, draws with
        // LegacyRuntime.ttf — so weight and size carry the distinction and the letter-spacing the
        // reference asks for cannot be expressed by uGUI's Text at all.
        private static readonly int DashVersionSize = DashPx(12f);    // .versionTag
        private static readonly int DashPillValueSize = DashPx(15f);  // .stat-pill .val
        private static readonly int DashPillLabelSize = DashPx(10.5f); // .stat-pill .lbl
        private static readonly int DashEyebrowSize = DashPx(12f);     // .eyebrow
        private static readonly int DashStatusSize = DashPx(12f);      // .sys-status .status
        private static readonly int DashNavTitleSize = DashPx(13.5f);  // .nav-item .ntitle
        private static readonly int DashNavSubSize = DashPx(10f);      // .nav-item .nsub
        private static readonly int DashFootSize = DashPx(10.5f);      // .sidebar-foot
        private static readonly int DashTaglineSize = DashPx(11f);     // .tagline
        private static readonly int DashStatKeySize = DashPx(9.5f);    // .stat-box .k
        private static readonly int DashStatValueSize = DashPx(15f);   // .stat-box .v
        private static readonly int DashStateLabelSize = DashPx(11f);  // .state-box .st
        private static readonly int DashStateCaptionSize = DashPx(9f); // .state-box .sk
        private static readonly int DashCtaTitleSize = DashPx(16f);    // .btn
        private static readonly int DashCtaSubSize = DashPx(10f);      // .btn .sub

        /// <summary>.nav-item .nlbl { line-height: 1.25; }</summary>
        private const float DashNavLineHeight = 1.25f;

        private const string DashWordmarkPath = "Assets/_CircuiTrain/Art/UI/Brand/CircuiTrain_wordmark.png";

        /// <summary>
        /// Adds the Main Menu (Dashboard) screen to the scene that is <b>currently open</b>,
        /// without rebuilding anything else and without touching what is already in it.
        ///
        /// <para>
        /// "Build Main Scene" starts from an empty scene and would discard the hand-placed work in
        /// Main.unity, so this follows the same additive approach as the Login builder: construct
        /// the screen against the live scene and register it with the flow controller. Re-running
        /// replaces the previous Dashboard rather than adding a second one.
        /// </para>
        ///
        /// <para>
        /// Unlike the Login builder this deliberately does <b>not</b> set
        /// <c>ScreenFlowController.initialScreen</c>. The old Main Menu stays the entry point until
        /// the two have been compared side by side.
        /// </para>
        /// </summary>
        [MenuItem("CircuiTrain/Setup/Add Dashboard Screen To Open Scene", priority = 42)]
        public static void AddDashboardScreenToOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[MainSceneBuilder] No saved scene is open. Open Main.unity first.");
                return;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            var flow = Object.FindAnyObjectByType<ScreenFlowController>();

            if (canvas == null || flow == null)
            {
                Debug.LogError("[MainSceneBuilder] The open scene has no Canvas or ScreenFlowController. " +
                               "This tool adds a screen to the built UI shell; it does not create it.");
                return;
            }

            DashboardScreenArt.EnsureGenerated();

            foreach (var stale in Object.FindObjectsByType<DashboardScreen>(FindObjectsInactive.Include))
            {
                Object.DestroyImmediate(stale.gameObject);
            }

            UiScreen screen = BuildDashboardScreen(canvas.transform);
            PlaceBeforeOverlays(canvas.transform, screen.transform);
            AddScreenToFlow(flow, screen);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[MainSceneBuilder] Built the Dashboard screen in '{scene.name}' at {DashboardScreenArt.Scale:0.##}x " +
                      $"({DashAppWidth:0} x {DashSidebarWidth:0}/{DashCenterWidth:0}/{DashRightWidth:0}). " +
                      "The starting screen was left alone. Saved.");
        }

        /// <summary>
        /// The handles the built hierarchy passes back up to <see cref="DashboardScreen"/>. Collected
        /// in one bag rather than threaded through as out-parameters, because each column adds a few
        /// more and the builders would otherwise grow a longer signature at every step.
        /// </summary>
        private sealed class DashRefs
        {
            public Text VersionTag;
            public Text XpValue;
            public Text SafetyValue;
            public Button OptionsButton;

            public Text BuildFooter;
            public Button MissionsButton;
            public Button HandbookButton;
            public Button OptionsNavButton;
            public Button CreditsButton;
            public Button ExitButton;

            public Text LineVoltageValue;
            public Text LoadValue;
            public Text EfficiencyValue;
            public Text ObjectivesValue;
            public Image StateLamp;
            public Image StateLampGlow;
            public Text StateLabel;
            public Button ResumeButton;
            public Text ResumeSubtitle;
        }

        /// <summary>Builds the screen and wires the references <see cref="DashboardScreen"/> needs.</summary>
        private static UiScreen BuildDashboardScreen(Transform canvas)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Dashboard");
            var screen = root.AddComponent<DashboardScreen>();
            Transform t = root.transform;

            BuildDashBackdrop(t);

            // .app — a centred column of two rows, sized to its own content and pinned to the middle
            // of the canvas rather than to the reference's 24px of body padding, so the growth room
            // is shared between the top and the bottom.
            RectTransform app = AccessColumn(t, "App", DashAppWidth, DashAppGap, TextAnchor.UpperCenter);
            UiBuildKit.SetRect(app, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(DashAppWidth, 0f));

            var refs = new DashRefs();
            BuildDashTopBar(app, refs);
            BuildDashGrid(app, refs);

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "appColumn", app);
                UiBuildKit.SetRef(so, "versionTag", refs.VersionTag);
                UiBuildKit.SetRef(so, "xpValue", refs.XpValue);
                UiBuildKit.SetRef(so, "safetyComplianceValue", refs.SafetyValue);
                UiBuildKit.SetRef(so, "optionsButton", refs.OptionsButton);

                UiBuildKit.SetRef(so, "buildFooter", refs.BuildFooter);
                UiBuildKit.SetRef(so, "missionsButton", refs.MissionsButton);
                UiBuildKit.SetRef(so, "handbookButton", refs.HandbookButton);
                UiBuildKit.SetRef(so, "optionsNavButton", refs.OptionsNavButton);
                UiBuildKit.SetRef(so, "creditsButton", refs.CreditsButton);
                UiBuildKit.SetRef(so, "exitButton", refs.ExitButton);

                UiBuildKit.SetRef(so, "lineVoltageValue", refs.LineVoltageValue);
                UiBuildKit.SetRef(so, "loadValue", refs.LoadValue);
                UiBuildKit.SetRef(so, "efficiencyValue", refs.EfficiencyValue);
                UiBuildKit.SetRef(so, "objectivesValue", refs.ObjectivesValue);
                UiBuildKit.SetRef(so, "circuitStateLamp", refs.StateLamp);
                UiBuildKit.SetRef(so, "circuitStateGlow", refs.StateLampGlow);
                UiBuildKit.SetRef(so, "circuitStateLabel", refs.StateLabel);
                UiBuildKit.SetRef(so, "resumeButton", refs.ResumeButton);
                UiBuildKit.SetRef(so, "resumeSubtitle", refs.ResumeSubtitle);
            });

            return screen;
        }

        // -- Backdrop ------------------------------------------------------------------------------

        /// <summary>
        /// .backdrop — flat <c>--bg</c>, the 46px grid and 230px trace patterns over it, then the two
        /// radial washes from <c>.backdrop::after</c>. Identical to the Login screen's except for
        /// where the two washes sit, so it reuses those tiles rather than baking them again.
        /// </summary>
        private static void BuildDashBackdrop(Transform screen)
        {
            var backdrop = new GameObject("Backdrop", typeof(RectTransform));
            backdrop.transform.SetParent(screen, false);
            UiBuildKit.StretchFull(backdrop.GetComponent<RectTransform>());

            UiBuildKit.CreateStretchedImage(backdrop.transform, "Base", DashBg);

            AccessTiledLayer(backdrop.transform, "Grid", AccessScreenArt.BackdropGridPath, 46f, DashBackdropGrid);
            AccessTiledLayer(backdrop.transform, "Traces", AccessScreenArt.BackdropTracesPath, 230f, Color.white);

            // radial-gradient(ellipse 900px 600px at 55% 8%, rgba(242,169,0,0.05), transparent 65%)
            AccessGlow(backdrop.transform, "GlowAmber", AccessScreenArt.Glow65Path,
                DashViewportPoint(0.55f, 0.08f), new Vector2(1800f, 1200f),
                new Color(DashAccent.r, DashAccent.g, DashAccent.b, 0.05f));

            // radial-gradient(ellipse 700px 500px at 15% 100%, rgba(139,63,217,0.04), transparent 60%)
            AccessGlow(backdrop.transform, "GlowViolet", AccessScreenArt.Glow60Path,
                DashViewportPoint(0.15f, 1f), new Vector2(1400f, 1000f),
                new Color(0x8B / 255f, 0x3F / 255f, 0xD9 / 255f, 0.04f));
        }

        /// <summary>A CSS background-position percentage as an offset from the canvas centre.</summary>
        private static Vector2 DashViewportPoint(float xFraction, float yFraction)
        {
            return new Vector2(xFraction * 1920f - 960f, 540f - yFraction * 1080f);
        }

        // -- Top bar -------------------------------------------------------------------------------

        /// <summary>
        /// .topbar — the version on the left, the two stat pills and the gear button on the right.
        ///
        /// <para>
        /// <c>justify-content: space-between</c> has no equivalent in a uGUI layout group, so the
        /// bar is a plain fixed-height box with its two ends anchored to opposite edges. That is
        /// what space-between resolves to for two items, and it keeps working at any width.
        /// </para>
        /// </summary>
        private static void BuildDashTopBar(Transform app, DashRefs refs)
        {
            RectTransform bar = AccessBox(app, "TopBar", DashAppWidth, DashTopBarHeight);

            // .versionTag — Rajdhani 12px, letter-spacing 0.12em, --text-faint. The text is replaced
            // at runtime from Application.version; this is what that reads today.
            refs.VersionTag = UiBuildKit.CreateText(bar, "VersionTag", $"VER. {PlayerSettings.bundleVersion}",
                DashVersionSize, DashTextFaint, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(DashTopBarInset, 0f), new Vector2(DashPx(300f), DashTopBarHeight));

            // The right-hand cluster: .stat-strip then .gearBtn, hugging the bar's right edge.
            var stripGo = new GameObject("RightCluster", typeof(RectTransform));
            stripGo.transform.SetParent(bar, false);

            var strip = stripGo.GetComponent<RectTransform>();
            UiBuildKit.SetRect(strip, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-DashTopBarInset, 0f), new Vector2(0f, DashTopBarHeight));

            AccessConfigureGroup(stripGo.AddComponent<HorizontalLayoutGroup>(), DashStatStripGap, TextAnchor.MiddleLeft);
            AccessFitHorizontal(stripGo);

            // <span class="ic">bolt</span> 620 XP — the bolt is the same 24-viewBox path the Login
            // screen already generated, so it is reused rather than drawn a second time.
            refs.XpValue = BuildDashStatPill(strip, "PillXp", AccessScreenArt.IconBoltPath, "620", "XP");

            refs.SafetyValue = BuildDashStatPill(strip, "PillSafety", DashboardScreenArt.IconCheckPath, "94%", "SAFETY COMPLIANCE");

            refs.OptionsButton = BuildDashGearButton(strip);
        }

        /// <summary>
        /// .stat-pill — a chamfered <c>--panel</c> plate with a 1px <c>--border</c> outline holding
        /// an accent icon, a value and a label. The value and the label size themselves to their
        /// text so the pill hugs whatever number the provider hands it.
        /// </summary>
        private static Text BuildDashStatPill(Transform parent, string name, string iconPath, string value, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(0f, DashPillHeight));

            var fill = go.GetComponent<Image>();
            fill.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.PillFillPath);
            fill.type = Image.Type.Sliced;
            fill.color = DashPanel;
            fill.raycastTarget = false;

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.PillBorderPath);
            border.color = DashBorder;

            var group = go.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(group, DashPillGap, TextAnchor.MiddleLeft);
            group.padding = new RectOffset((int)DashPillPadSide, (int)DashPillPadSide, 0, 0);
            AccessFitHorizontal(go);

            Image icon = UiBuildKit.CreateImage(go.transform, "Icon", DashAccent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(DashPillIcon, DashPillIcon));
            icon.sprite = UiBuildKit.LoadSprite(iconPath);
            icon.raycastTarget = false;

            // .val — Rajdhani 700 15px, on --text.
            Text valueText = DashHugText(go.transform, "Value", value, DashPillValueSize, DashText, FontStyle.Bold);

            // .lbl — Inter 10.5px, --text-faint, uppercase.
            DashHugText(go.transform, "Label", label, DashPillLabelSize, DashTextFaint, FontStyle.Normal);

            return valueText;
        }

        /// <summary>.gearBtn — a 38px chamfered square holding the cog outline.</summary>
        private static Button BuildDashGearButton(Transform parent)
        {
            var go = new GameObject("GearButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(DashGearSize, DashGearSize));

            var fill = go.GetComponent<Image>();
            fill.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.GearFillPath);
            fill.type = Image.Type.Sliced;
            fill.color = DashPanel;

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.GearBorderPath);
            border.color = DashBorder;

            // .gearBtn:hover { border-color: var(--accent); color: var(--accent); }. A Button tints
            // one graphic, so it drives the glyph — the colour a learner actually reads the state
            // from — and the outline keeps --border. The glyph is left white so the two reference
            // colours can sit in the colour block unmultiplied.
            Image glyph = UiBuildKit.CreateImage(go.transform, "Icon", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(DashGearIcon, DashGearIcon));
            glyph.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.IconGearPath);
            glyph.raycastTarget = false;
            AccessIgnoreLayout(glyph.gameObject);

            var button = go.GetComponent<Button>();
            button.targetGraphic = glyph;

            ColorBlock colors = button.colors;
            colors.normalColor = DashTextDim;
            colors.highlightedColor = DashAccent;
            colors.pressedColor = DashAccentHover;
            colors.selectedColor = DashTextDim;
            colors.disabledColor = DashTextFaint;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            return button;
        }

        // -- Grid ----------------------------------------------------------------------------------

        /// <summary>
        /// .grid — the three columns, top-aligned. <c>align-items: start</c> is a horizontal group
        /// that neither controls nor expands its children's heights, so each column keeps whatever
        /// its own fitter measured and the row is as tall as the tallest of the three.
        /// </summary>
        private static void BuildDashGrid(Transform app, DashRefs refs)
        {
            RectTransform grid = AccessRow(app, "Grid", DashAppWidth, DashAppGap);
            UiBuildKit.SetRect(grid, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashAppWidth, 0f));

            // nav.panel.sidebar — padding is zeroed on the panel itself; its own rows carry it.
            BuildDashSidebar(grid, refs);

            // section.panel.hero-panel — padding: 24px 24px 20px, centred.
            BuildDashHero(grid, refs);

            // .right-col is not itself a panel — it is a plain 14px-gap column of two panels.
            RectTransform rightCol = AccessColumn(grid, "RightCol", DashRightWidth, DashRightGap, TextAnchor.UpperCenter);
            UiBuildKit.SetRect(rightCol, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashRightWidth, 0f));
        }

        /// <summary>
        /// .panel — a chamfered <c>--panel</c> plate, the masked 26px grid wash from
        /// <c>::before</c>, a 1px <c>--border</c> outline, and the diagonal corner tick from
        /// <c>::after</c>, wrapping a vertical flow box with the CSS padding.
        ///
        /// <para>
        /// The wash is baked at a fixed size and pinned to the top-right corner so its grid keeps
        /// the reference's period instead of being stretched to each panel. On a panel narrower or
        /// shorter than the plate that would overhang, so the panel clips to its own rect — which
        /// is exactly what <c>overflow</c> does to a background in CSS.
        /// </para>
        /// </summary>
        private static RectTransform BuildDashPanel(Transform parent, string name, float width,
            float padTop, float padSide, float padBottom, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, 0f));

            var fill = go.GetComponent<Image>();
            fill.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.PanelFillPath);
            fill.type = Image.Type.Sliced;
            fill.color = DashPanel;
            fill.raycastTarget = false;

            go.AddComponent<RectMask2D>();

            // .panel::before — 26px grid in --border-soft at opacity 0.5, masked outwards from the
            // top-right corner, offset by background-position: -1px -1px.
            float washSize = DashboardScreenArt.PanelGridSize;
            Image wash = AccessDecoration(go.transform, "GridWash", DashboardScreenArt.PanelGridPath,
                new Vector2(1f, 1f), Vector2.zero, new Vector2(washSize, washSize));
            wash.color = new Color(DashBorderSoft.r, DashBorderSoft.g, DashBorderSoft.b, 0.5f);

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.PanelBorderPath);
            border.color = DashBorder;

            // .panel::after — a 16x16 diagonal tick over the chamfer, #B87F0C at 0.7.
            float tick = DashPx(16f);
            Image accent = AccessDecoration(go.transform, "CornerAccent", DashboardScreenArt.PanelCornerAccentPath,
                new Vector2(1f, 1f), Vector2.zero, new Vector2(tick, tick));
            accent.color = DashCornerAccent;

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, spacing, TextAnchor.UpperLeft);
            group.padding = new RectOffset((int)padSide, (int)padSide, (int)padTop, (int)padBottom);
            AccessFitVertical(go);

            return rect;
        }

        // -- Sidebar -------------------------------------------------------------------------------

        /// <summary>
        /// nav.panel.sidebar — the status row, the five nav items and the build footer, stacked in a
        /// panel whose own padding is zero because each of the three rows carries its own.
        ///
        /// <para>
        /// The reference gives <c>.sidebar-foot</c> a <c>margin-top: auto</c>, which only does
        /// anything when the sidebar is taller than its content. <c>.grid</c> sets
        /// <c>align-items: start</c>, so the sidebar is exactly as tall as what is in it and the
        /// auto margin resolves to nothing — the footer simply follows the nav list, which is what
        /// stacking these three in order already gives.
        /// </para>
        /// </summary>
        private static void BuildDashSidebar(Transform grid, DashRefs refs)
        {
            RectTransform sidebar = BuildDashPanel(grid, "Sidebar", DashSidebarWidth, 0f, 0f, 0f, 0f);

            BuildDashSystemStatus(sidebar);
            BuildDashNavList(sidebar, refs);
            refs.BuildFooter = BuildDashSidebarFoot(sidebar);
        }

        /// <summary>
        /// .sys-status — the "System Status / Online" block on the left and the pulse trace on the
        /// right, over a 1px <c>--border-soft</c> rule.
        ///
        /// <para>
        /// Like the top bar this is <c>justify-content: space-between</c> over two items, so the
        /// pulse is pinned to the right edge and taken out of the flow instead of being laid out.
        /// That leaves the row's height to the label block alone, which is the taller of the two and
        /// therefore what decides it in CSS as well.
        /// </para>
        /// </summary>
        private static void BuildDashSystemStatus(Transform sidebar)
        {
            var go = new GameObject("SysStatus", typeof(RectTransform));
            go.transform.SetParent(sidebar, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashSidebarWidth, 0f));

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, DashSysBlockGap, TextAnchor.UpperLeft);
            group.padding = new RectOffset((int)DashSysPadSide, (int)DashSysPadSide,
                (int)DashSysPadTop, (int)DashSysPadBottom);
            AccessFitVertical(go);

            // .eyebrow — Rajdhani 700 12px, letter-spacing 0.13em, --text-dim, uppercase.
            DashHugText(go.transform, "Eyebrow", "SYSTEM STATUS", DashEyebrowSize, DashTextDim, FontStyle.Bold);

            // .status — a 6px --success dot with a 6px glow, then "Online" in --success.
            var statusGo = new GameObject("Status", typeof(RectTransform));
            statusGo.transform.SetParent(go.transform, false);

            var statusRect = statusGo.GetComponent<RectTransform>();
            UiBuildKit.SetRect(statusRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(0f, DashStatusSize * 1.4f));

            AccessConfigureGroup(statusGo.AddComponent<HorizontalLayoutGroup>(), DashStatusGap, TextAnchor.MiddleLeft);
            AccessFitHorizontal(statusGo);

            BuildDashStatusDot(statusGo.transform);
            DashHugText(statusGo.transform, "Label", "ONLINE", DashStatusSize, DashSuccess, FontStyle.Bold);

            // The pulse trace, right-aligned and vertically centred on the whole row.
            Image pulse = AccessDecoration(go.transform, "Pulse", DashboardScreenArt.IconPulsePath,
                new Vector2(1f, 0.5f), new Vector2(-DashSysPadSide, 0f),
                new Vector2(DashPulseWidth, DashPulseHeight));
            pulse.color = DashTextFaint;

            // border-bottom: 1px solid var(--border-soft)
            DashRule(go.transform, "RuleBottom", new Vector2(0.5f, 0f));
        }

        /// <summary>
        /// .status .dot — a 6px round <c>--success</c> lamp under its own
        /// <c>box-shadow: 0 0 6px var(--success)</c>, which is the hero's <c>.state-box .lamp</c>
        /// at a smaller size and a fixed colour.
        /// </summary>
        private static void BuildDashStatusDot(Transform parent)
        {
            BuildDashLamp(parent, "Dot", DashStatusDot, DashPx(6f), DashSuccess, out _);
        }

        /// <summary>.nav-list — the five items, in the reference's order.</summary>
        private static void BuildDashNavList(Transform sidebar, DashRefs refs)
        {
            var go = new GameObject("NavList", typeof(RectTransform));
            go.transform.SetParent(sidebar, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashSidebarWidth, 0f));

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, DashNavListGap, TextAnchor.UpperLeft);
            group.padding = new RectOffset((int)DashNavListPadSide, (int)DashNavListPadSide,
                (int)DashNavListPadTop, (int)DashNavListPadBottom);
            AccessFitVertical(go);

            refs.MissionsButton = BuildDashNavItem(go.transform, "NavMissions",
                DashboardScreenArt.IconPlayPath, DashNavIconPlay, "MISSIONS", "Start Training", true);

            refs.HandbookButton = BuildDashNavItem(go.transform, "NavHandbook",
                DashboardScreenArt.IconBookPath, DashNavIcon, "HANDBOOK", "Reference & Procedures", false);

            refs.OptionsNavButton = BuildDashNavItem(go.transform, "NavOptions",
                DashboardScreenArt.IconGearPath, DashNavIcon, "OPTIONS", "Settings", false);

            refs.CreditsButton = BuildDashNavItem(go.transform, "NavCredits",
                DashboardScreenArt.IconStarPath, DashNavIcon, "CREDITS", "Team & Thanks", false);

            refs.ExitButton = BuildDashNavItem(go.transform, "NavExit",
                DashboardScreenArt.IconExitPath, DashNavIcon, "EXIT", "Quit to Desktop", false);
        }

        /// <summary>
        /// .nav-item — a flat <c>--input-bg</c> rect with a 1px <c>--border-soft</c> outline, an
        /// icon, and a title over a subtitle. <c>.is-primary</c> swaps the fill for
        /// <c>--panel-raised</c> and turns the outline, the glyph and the title accent.
        ///
        /// <para>
        /// The reference's hover moves <c>border-color</c> and <c>color</c> together. A Selectable
        /// tints exactly one graphic, so this drives the outline — the part that reads as the row
        /// highlighting — and the glyph and text keep their resting colour. Same trade-off the gear
        /// button makes, and for the same reason.
        /// </para>
        /// </summary>
        private static Button BuildDashNavItem(Transform parent, string name, string iconPath,
            float iconSize, string title, string subtitle, bool isPrimary)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashNavItemWidth, 0f));

            var fill = go.GetComponent<Image>();
            fill.color = isPrimary ? DashPanelRaised : DashInputBg;

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.RectBorderPath);
            border.color = isPrimary ? DashAccent : DashBorderSoft;

            var group = go.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(group, DashNavItemGap, TextAnchor.MiddleLeft);
            group.padding = new RectOffset((int)DashNavItemPadX, (int)DashNavItemPadX,
                (int)DashNavItemPadY, (int)DashNavItemPadY);
            AccessFitVertical(go);

            // .nic { color: inherit } — the glyph takes the item's colour, accent when primary.
            Image icon = UiBuildKit.CreateImage(go.transform, "Icon",
                isPrimary ? DashAccent : DashTextDim,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(iconSize, iconSize));
            icon.sprite = UiBuildKit.LoadSprite(iconPath);
            icon.raycastTarget = false;

            BuildDashNavLabel(go.transform, title, subtitle, isPrimary);

            var button = go.GetComponent<Button>();
            button.targetGraphic = border;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = isPrimary ? DashAccentHover : DashBorder;
            colors.pressedColor = isPrimary ? DashAccentHover : DashBorder;
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            return button;
        }

        /// <summary>.nlbl — the title over the subtitle, both on a 1.25 line box.</summary>
        private static void BuildDashNavLabel(Transform parent, string title, string subtitle, bool isPrimary)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(0f, 0f));

            AccessConfigureGroup(go.AddComponent<VerticalLayoutGroup>(), 0f, TextAnchor.MiddleLeft);
            AccessFitVertical(go);
            AccessFitHorizontal(go);

            // .ntitle — Rajdhani 700 13.5px, uppercase, on the item's own colour.
            DashLine(go.transform, "Title", title, DashNavTitleSize,
                isPrimary ? DashAccent : DashTextDim, FontStyle.Bold);

            // .nsub — Inter 10px, --text-faint, or the accent at 0.65 on the primary item.
            DashLine(go.transform, "Sub", subtitle, DashNavSubSize,
                isPrimary ? DashAccentSub : DashTextFaint, FontStyle.Normal);
        }

        /// <summary>
        /// .sidebar-foot — the build string over a 1px <c>--border-soft</c> rule.
        ///
        /// <para>
        /// The reference reads "Build CT-VR-1.0.0". This takes the number from the project's real
        /// <c>bundleVersion</c> instead, so the footer and the version tag above it cannot drift
        /// apart or advertise a build that was never cut.
        /// </para>
        /// </summary>
        private static Text BuildDashSidebarFoot(Transform sidebar)
        {
            var go = new GameObject("SidebarFoot", typeof(RectTransform));
            go.transform.SetParent(sidebar, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashSidebarWidth, 0f));

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, 0f, TextAnchor.UpperLeft);
            group.padding = new RectOffset((int)DashFootPadSide, (int)DashFootPadSide,
                (int)DashFootPadTop, (int)DashFootPadBottom);
            AccessFitVertical(go);

            Text text = DashHugText(go.transform, "Build",
                $"BUILD CT-VR-{PlayerSettings.bundleVersion}", DashFootSize, DashTextFaint, FontStyle.Bold);

            // border-top: 1px solid var(--border-soft)
            DashRule(go.transform, "RuleTop", new Vector2(0.5f, 1f));

            return text;
        }

        /// <summary>
        /// One of the reference's <c>border-top</c> / <c>border-bottom</c> rules: a hairline of
        /// <c>--border-soft</c> stretched across its parent and pinned to one edge, outside the flow.
        /// </summary>
        private static void DashRule(Transform parent, string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0f, anchor.y), new Vector2(1f, anchor.y), anchor,
                Vector2.zero, new Vector2(0f, DashHairline));

            var image = go.GetComponent<Image>();
            image.color = DashBorderSoft;
            image.raycastTarget = false;
            AccessIgnoreLayout(go);
        }

        /// <summary>
        /// A single line in a vertical flow: it sizes itself to its own text in both directions, on
        /// the reference's 1.25 line box, so a stack of them keeps the leading CSS would give it.
        /// </summary>
        private static Text DashLine(Transform parent, string name, string content, int size,
            Color color, FontStyle style)
        {
            Text text = UiBuildKit.CreateText(parent, name, content, size, color, style, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(0f, size * DashNavLineHeight));

            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var element = text.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = Mathf.Round(size * DashNavLineHeight);

            var fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            return text;
        }

        /// <summary>
        /// A centred line in a fixed-width box — the stat boxes' key and value, which are block
        /// children of a <c>text-align: center</c> box rather than items sized to their own text.
        /// </summary>
        private static Text DashCentredLine(Transform parent, string name, string content, int size,
            Color color, FontStyle style, float width)
        {
            Text text = UiBuildKit.CreateText(parent, name, content, size, color, style, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, Mathf.Round(size * DashNavLineHeight)));

            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            return text;
        }

        /// <summary>
        /// .tagline { letter-spacing: 0.32em } — uGUI's Text has no letter-spacing at all, so the
        /// tracking goes in as a space between every character.
        ///
        /// <para>
        /// A LegacyRuntime space is about 0.28em, which lands within a hair of the 0.32em asked
        /// for. This is the only rule on the screen tracked far enough for the substitution to be
        /// worth it — the eyebrows and labels sit at 0.03-0.13em, where a whole space would be far
        /// too much, and they are left plain.
        /// </para>
        /// </summary>
        private static string DashTracked(string content)
        {
            var builder = new System.Text.StringBuilder(content.Length * 2);

            foreach (char c in content)
            {
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(c);
            }

            return builder.ToString();
        }

        /// <summary>
        /// A line's own width, in canvas units. <c>Text.preferredWidth</c> generates at the
        /// canvas's scale factor and divides it back out, so the answer is the same whatever
        /// resolution the scaler resolved — but at build time the canvas may not have resolved one
        /// yet, and a zero scale factor makes the division infinite. A measurement that is not a
        /// real number reads as zero and leaves the caller's own minimum standing.
        /// </summary>
        private static float DashMeasure(Text text)
        {
            float width = text.preferredWidth;
            return float.IsNaN(width) || float.IsInfinity(width) ? 0f : width;
        }

        // -- Hero panel ----------------------------------------------------------------------------

        /// <summary>
        /// section.panel.hero-panel — the wordmark, the tagline, the circuit diagram, the five-box
        /// read-out and the CTA, centred in the 24/24/20 padded middle panel.
        ///
        /// <para>
        /// .hero-panel declares no <c>gap</c>, so every space between these is a margin on one of
        /// them. The panel's layout group is therefore left at zero spacing and each margin goes in
        /// as its own strut, which keeps it traceable to the rule it came from instead of averaging
        /// four different margins into one spacing value.
        /// </para>
        /// </summary>
        private static void BuildDashHero(Transform grid, DashRefs refs)
        {
            RectTransform hero = BuildDashPanel(grid, "Center", DashCenterWidth,
                DashHeroPadTop, DashHeroPadSide, DashPanelPad, 0f);

            hero.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            BuildDashWordmark(hero);

            DashStrut(hero, "TaglineGap", DashTaglineGap);            // .tagline margin-top: 4px
            BuildDashTagline(hero);
            DashStrut(hero, "TaglineBottom", DashTaglineBottom);      // .tagline margin-bottom: 16px

            BuildDashHeroGraphic(hero);
            DashStrut(hero, "GraphicBottom", DashHeroGraphicBottom);  // .hero-graphic margin-bottom: 14px

            BuildDashStatRow(hero, refs);

            // .stat-row margin-bottom: 4px, then .cta-panel margin-top: 14px. Flex item margins do
            // not collapse, so the space between the two is the sum rather than the larger.
            DashStrut(hero, "StatRowToCta", DashStatRowBottom + DashCtaGap);

            BuildDashCta(hero, refs);
        }

        /// <summary>
        /// One of the hero column's CSS margins, as an empty box in the flow. The panel's group
        /// neither controls nor expands its children's heights, so an empty rect of the right height
        /// is exactly the space the margin would have taken.
        /// </summary>
        private static void DashStrut(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, height));
        }

        /// <summary>
        /// .wordmark-img — the brand mark at <c>height: 68px; width: auto</c>.
        ///
        /// <para>
        /// The width comes off the sprite's own aspect rather than being written down here, so a
        /// re-exported wordmark cannot end up stretched. The file is the same PNG the reference
        /// embeds as its data URI, byte for byte.
        /// </para>
        /// </summary>
        private static void BuildDashWordmark(Transform hero)
        {
            Sprite sprite = UiBuildKit.LoadSprite(DashWordmarkPath);
            if (sprite == null)
            {
                return;
            }

            float width = Mathf.Round(DashWordmarkHeight * (sprite.rect.width / sprite.rect.height));

            Image mark = UiBuildKit.CreateImage(hero, "Wordmark", Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, DashWordmarkHeight));

            mark.sprite = sprite;
            mark.preserveAspect = true;
            mark.raycastTarget = false;
        }

        /// <summary>
        /// .tagline — "Wire It Right." between the two marks its <c>::before</c> and <c>::after</c>
        /// add, each held 12px off the words and drawn in <c>--border</c> rather than in the text's
        /// own <c>--text-dim</c>.
        /// </summary>
        private static void BuildDashTagline(Transform hero)
        {
            var go = new GameObject("Tagline", typeof(RectTransform));
            go.transform.SetParent(hero, false);

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, Mathf.Round(DashTaglineSize * DashNavLineHeight)));

            var group = go.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(group, DashTaglineMarkGap, TextAnchor.MiddleCenter);

            // The two marks' outer 12px margins. Invisible on a row this panel centres anyway, but
            // they are part of the block's width, so they go in as padding rather than being lost.
            group.padding = new RectOffset((int)DashTaglineMarkGap, (int)DashTaglineMarkGap, 0, 0);
            AccessFitHorizontal(go);

            BuildDashTaglineMark(go.transform, "MarkBefore");

            DashHugText(go.transform, "Label", DashTracked("WIRE IT RIGHT."),
                DashTaglineSize, DashTextDim, FontStyle.Bold);

            BuildDashTaglineMark(go.transform, "MarkAfter");
        }

        /// <summary>One of the tagline's two marks.</summary>
        private static void BuildDashTaglineMark(Transform parent, string name)
        {
            Image mark = UiBuildKit.CreateImage(parent, name, DashBorder,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(DashTaglineMark, DashTaglineMark));

            mark.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.IconBulletPath);
            mark.raycastTarget = false;
        }

        /// <summary>
        /// .hero-graphic — the single-line circuit diagram at <c>width: 100%</c>, capped by its
        /// <c>max-width: 460px</c>. The hero's content box is wider than that cap, so the cap is
        /// what applies and the graphic sits centred inside it.
        /// </summary>
        private static void BuildDashHeroGraphic(Transform hero)
        {
            Image graphic = UiBuildKit.CreateImage(hero, "HeroGraphic", Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashHeroGraphicWidth, DashHeroGraphicHeight));

            graphic.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.HeroDiagramPath);
            graphic.raycastTarget = false;
        }

        /// <summary>
        /// .stat-row — <c>grid-template-columns: repeat(4, 1fr) auto</c>.
        ///
        /// <para>
        /// The <c>auto</c> track is the state box, and its width is a font measurement rather than a
        /// number in the stylesheet, so it is built and measured first and the four <c>1fr</c>
        /// tracks then split what is left. That is the order the browser resolves the track sizes
        /// in; the box is moved back to the end of the row once the four exist.
        /// </para>
        /// </summary>
        private static void BuildDashStatRow(Transform hero, DashRefs refs)
        {
            var go = new GameObject("StatRow", typeof(RectTransform));
            go.transform.SetParent(hero, false);

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashHeroContentWidth, 0f));

            AccessConfigureGroup(go.AddComponent<HorizontalLayoutGroup>(), DashStatRowGap, TextAnchor.UpperLeft);
            AccessFitVertical(go);

            var boxes = new RectTransform[5];
            boxes[0] = BuildDashStateBox(go.transform, refs);

            float boxWidth = Mathf.Floor(
                (DashHeroContentWidth - boxes[0].sizeDelta.x - DashStatRowGap * 4f) / 4f);

            boxes[1] = BuildDashStatBox(go.transform, "StatLineVoltage", "LINE VOLTAGE", "230V",
                boxWidth, out refs.LineVoltageValue);
            boxes[2] = BuildDashStatBox(go.transform, "StatLoad", "LOAD", "42%",
                boxWidth, out refs.LoadValue);
            boxes[3] = BuildDashStatBox(go.transform, "StatEfficiency", "EFFICIENCY", "97%",
                boxWidth, out refs.EfficiencyValue);
            boxes[4] = BuildDashStatBox(go.transform, "StatObjectives", "OBJECTIVES", "2/3",
                boxWidth, out refs.ObjectivesValue);

            // A grid row stretches every item to the tallest of them, which is the state box and
            // its three lines. Left to their own fitters the four beside it would each sit two
            // lines short and the row would come out ragged along the bottom.
            float rowHeight = 0f;
            foreach (RectTransform box in boxes)
            {
                rowHeight = Mathf.Max(rowHeight, DashBoxHeight(box));
            }

            foreach (RectTransform box in boxes)
            {
                box.sizeDelta = new Vector2(box.sizeDelta.x, rowHeight);
            }

            boxes[0].SetAsLastSibling();
        }

        /// <summary>
        /// .stat-box — a flat <c>--input-bg</c> rect with a 1px <c>--border-soft</c> outline, a
        /// <c>--text-faint</c> key over an <c>--accent</c> value, both centred. Hands back its own
        /// rect, for the row to stretch, and <paramref name="valueText"/>, the half the screen
        /// updates.
        /// </summary>
        private static RectTransform BuildDashStatBox(Transform parent, string name, string key,
            string value, float width, out Text valueText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, 0f));

            var fill = go.GetComponent<Image>();
            fill.color = DashInputBg;
            fill.raycastTarget = false;

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.RectBorderPath);
            border.color = DashBorderSoft;

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, DashStatKeyGap, TextAnchor.UpperCenter);
            group.padding = new RectOffset((int)DashStatBoxPadX, (int)DashStatBoxPadX,
                (int)DashStatBoxPadY, (int)DashStatBoxPadY);

            float inner = width - DashStatBoxPadX * 2f;

            // .k — 9.5px --text-faint, uppercase, over the 4px the group's spacing carries.
            DashCentredLine(go.transform, "Key", key, DashStatKeySize, DashTextFaint, FontStyle.Normal, inner);

            // .v — 15px bold on --accent.
            valueText = DashCentredLine(go.transform, "Value", value, DashStatValueSize, DashAccent, FontStyle.Bold, inner);

            return rect;
        }

        /// <summary>
        /// What a stat box's own flow comes to: its lines' boxes, the gaps between them and its
        /// padding.
        ///
        /// <para>
        /// Measured here rather than left to a content size fitter because the row has to stretch
        /// all five to the tallest before any of them has been laid out, and a fitter would only
        /// overwrite the height afterwards. Every line in these boxes states its own height, so
        /// there is nothing to wait for.
        /// </para>
        /// </summary>
        private static float DashBoxHeight(RectTransform box)
        {
            var group = box.GetComponent<VerticalLayoutGroup>();
            float height = group.padding.top + group.padding.bottom;
            int lines = 0;

            for (int i = 0; i < box.childCount; i++)
            {
                var child = box.GetChild(i) as RectTransform;
                if (child == null)
                {
                    continue;
                }

                var element = child.GetComponent<LayoutElement>();
                if (element != null && element.ignoreLayout)
                {
                    continue;
                }

                height += child.rect.height;
                lines++;
            }

            return height + group.spacing * Mathf.Max(0, lines - 1);
        }

        /// <summary>
        /// .state-box — the <c>auto</c> track: the lamp over the circuit state and its caption, on
        /// the same <c>--input-bg</c> plate as the four beside it.
        ///
        /// <para>
        /// Its width is measured against the widest word the state can ever read rather than the one
        /// it happens to start on. CSS would re-run the track sizing every time the circuit is
        /// switched and shove the four <c>1fr</c> boxes sideways with it; measuring the worst case
        /// once costs a few pixels of padding and keeps the row still under the learner.
        /// </para>
        /// </summary>
        private static RectTransform BuildDashStateBox(Transform parent, DashRefs refs)
        {
            var go = new GameObject("StateBox", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashStateBoxMinWidth, 0f));

            var fill = go.GetComponent<Image>();
            fill.color = DashInputBg;
            fill.raycastTarget = false;

            Image border = AccessStretchedDecoration(go.transform, "Border", DashboardScreenArt.RectBorderPath);
            border.color = DashBorderSoft;

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, DashStateBoxGap, TextAnchor.MiddleCenter);
            group.padding = new RectOffset((int)DashStateBoxPadX, (int)DashStateBoxPadX,
                (int)DashStateBoxPadY, (int)DashStateBoxPadY);

            // .lamp — 9px of --success under its own 7px glow.
            refs.StateLamp = BuildDashLamp(go.transform, "Lamp", DashStateLamp, DashPx(7f),
                DashSuccess, out refs.StateLampGlow);

            // .st — 11px bold, uppercase, in whatever colour the state itself is.
            refs.StateLabel = DashHugText(go.transform, "State", DashCircuitStateWords[0],
                DashStateLabelSize, DashSuccess, FontStyle.Bold);

            // .sk — 9px --text-faint, uppercase.
            Text caption = DashHugText(go.transform, "Caption", "CIRCUIT STATE",
                DashStateCaptionSize, DashTextFaint, FontStyle.Normal);

            float widest = DashMeasure(caption);
            foreach (string word in DashCircuitStateWords)
            {
                refs.StateLabel.text = word;
                widest = Mathf.Max(widest, DashMeasure(refs.StateLabel));
            }

            refs.StateLabel.text = DashCircuitStateWords[0];

            // min-width: 92px is the floor under that measurement.
            rect.sizeDelta = new Vector2(
                Mathf.Max(DashStateBoxMinWidth, Mathf.Ceil(widest + DashStateBoxPadX * 2f)),
                rect.sizeDelta.y);

            return rect;
        }

        /// <summary>
        /// .cta-panel > .btn — the full-width amber CTA: a play glyph, then "Resume Mission" over
        /// the mission it resumes, on the plate chamfered top-left and bottom-right.
        ///
        /// <para>
        /// The reference's <c>:hover</c> both lightens the fill and adds a 3px focus ring. A
        /// Selectable tints one graphic, so this takes the fill — the change a learner actually
        /// reads the state off — and leaves the ring out, the same trade the nav items and the gear
        /// button already make.
        /// </para>
        /// </summary>
        private static void BuildDashCta(Transform hero, DashRefs refs)
        {
            var go = new GameObject("ResumeButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(hero, false);

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(DashHeroContentWidth, 0f));

            var fill = go.GetComponent<Image>();
            fill.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.ButtonFillPath);
            fill.type = Image.Type.Sliced;
            fill.color = Color.white;

            var group = go.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(group, DashCtaIconGap, TextAnchor.MiddleCenter);
            group.padding = new RectOffset((int)DashCtaPadX, (int)DashCtaPadX,
                (int)DashCtaPadY, (int)DashCtaPadY);
            AccessFitVertical(go);

            Image icon = UiBuildKit.CreateImage(go.transform, "Icon", DashAccentInk,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(DashCtaIcon, DashCtaIcon));

            icon.sprite = UiBuildKit.LoadSprite(DashboardScreenArt.IconPlayPath);
            icon.raycastTarget = false;

            // <span>Resume Mission<span class="sub">...</span></span> — the label and its subtitle
            // are one flex item between them, so they centre as a block against the glyph.
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);

            UiBuildKit.SetRect(labelGo.GetComponent<RectTransform>(),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);

            AccessConfigureGroup(labelGo.AddComponent<VerticalLayoutGroup>(), 0f, TextAnchor.MiddleLeft);
            AccessFitVertical(labelGo);
            AccessFitHorizontal(labelGo);

            DashLine(labelGo.transform, "Title", "RESUME MISSION", DashCtaTitleSize, DashAccentInk, FontStyle.Bold);
            DashStrut(labelGo.transform, "SubGap", DashCtaSubGap);   // .btn .sub margin-top: 2px

            refs.ResumeSubtitle = DashLine(labelGo.transform, "Sub", "Lighting Circuit — Living Room",
                DashCtaSubSize, DashAccentInkSub, FontStyle.Normal);

            var button = go.GetComponent<Button>();
            button.targetGraphic = fill;

            ColorBlock colors = button.colors;
            colors.normalColor = DashAccent;
            colors.highlightedColor = DashAccentHover;   // .btn:hover { background: #FFBC1F; }
            colors.pressedColor = DashAccentHover;
            colors.selectedColor = DashAccent;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            refs.ResumeButton = button;
        }

        /// <summary>
        /// A round lamp under its own <c>box-shadow</c>, which is the same radial falloff the
        /// backdrop washes use, sized to the blur radius the rule asks for. Shared by
        /// <c>.sys-status .dot</c> at 6px and <c>.state-box .lamp</c> at 9px.
        /// </summary>
        private static Image BuildDashLamp(Transform parent, string name, float size, float glowRadius,
            Color color, out Image glow)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(size, size));

            float halo = size + glowRadius * 2f;
            glow = AccessDecoration(go.transform, "Glow", AccessScreenArt.Glow60Path,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(halo, halo));
            glow.color = new Color(color.r, color.g, color.b, 0.55f);

            var lampGo = new GameObject("Lamp", typeof(RectTransform), typeof(Image));
            lampGo.transform.SetParent(go.transform, false);
            UiBuildKit.StretchFull(lampGo.GetComponent<RectTransform>());

            var lamp = lampGo.GetComponent<Image>();
            lamp.sprite = AccessCircleSprite();
            lamp.color = color;
            lamp.raycastTarget = false;
            AccessIgnoreLayout(lampGo);

            return lamp;
        }

        // -- Helpers -------------------------------------------------------------------------------

        /// <summary>One of the reference's measurements, in this screen's pixels.</summary>
        private static int DashPx(float reference)
        {
            return Mathf.RoundToInt(reference * DashboardScreenArt.Scale);
        }

        /// <summary>
        /// A single line of text whose box tracks its own content width, so a horizontal group that
        /// reads its children's rects rather than stretching them still lays it out correctly.
        /// </summary>
        private static Text DashHugText(Transform parent, string name, string content, int size, Color color, FontStyle style)
        {
            Text text = UiBuildKit.CreateText(parent, name, content, size, color, style, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(0f, size * 1.4f));

            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            return text;
        }

        /// <summary>
        /// Adds <paramref name="screen"/> to the flow controller's list <b>without</b> making it the
        /// screen the shell starts on. The old Main Menu keeps that job until the two have been
        /// compared. Entries destroyed by an earlier re-run are dropped on the way through.
        /// </summary>
        private static void AddScreenToFlow(ScreenFlowController flow, UiScreen screen)
        {
            var so = new SerializedObject(flow);
            var list = so.FindProperty("screens");

            var screens = new List<UiScreen>();
            if (list != null)
            {
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue is UiScreen existing && existing != null)
                    {
                        screens.Add(existing);
                    }
                }
            }

            screens.Add(screen);

            UiBuildKit.SetObjectList(so, "screens", screens);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(flow);
        }
    }
}
