using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Re-skins the already-built HUD with the SpriteCook HUD kit.
    ///
    /// <para>
    /// This is a pass over an existing <c>Screen_Hud</c>, addressed by child name, not a rebuild.
    /// That matters: <c>Main.unity</c> has been hand-edited since it was generated, so anything that
    /// tears the scene down and re-creates it would take the hand work with it. Every step here is
    /// also idempotent — running the skin twice leaves the same result as running it once.
    /// </para>
    ///
    /// <para>
    /// Only <c>elements/</c> sprites are used. The kits' <c>concept.png</c> mockups contain train
    /// artwork and are never imported or referenced.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        /// <summary>
        /// Applies the HUD kit to <paramref name="hudRoot"/> (the <c>Screen_Hud</c> transform) and
        /// re-points the <see cref="HudScreen"/> references the skin adds. Returns false if the
        /// screen does not look like the HUD this expects.
        /// </summary>
        public static bool ApplyHudKitSkin(Transform hudRoot, UIStyleKit kit)
        {
            if (hudRoot == null)
            {
                Debug.LogError("[HudSkin] No HUD root supplied.");
                return false;
            }

            var screen = hudRoot.GetComponent<HudScreen>();
            if (screen == null)
            {
                Debug.LogError($"[HudSkin] '{hudRoot.name}' has no HudScreen component.");
                return false;
            }

            SkinTopBar(hudRoot);
            SkinBossPanel(hudRoot);
            SkinObjectivePanel(hudRoot, kit);
            Image severityIcon = SkinViolationAlert(hudRoot, kit);
            SkinToolSlots(hudRoot);

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "violationSeverityIcon", severityIcon);
                UiBuildKit.SetRef(so, "warningSeveritySprite", UiKitSprites.Hud("warning_triangle_yellow"));
                UiBuildKit.SetRef(so, "criticalSeveritySprite", UiKitSprites.Hud("warning_triangle_red"));
            });

            return true;
        }

        // -- Top bar ---------------------------------------------------------------------------------

        private static void SkinTopBar(Transform hudRoot)
        {
            var topBar = hudRoot.Find("TopBar") as RectTransform;
            if (topBar == null)
            {
                Debug.LogWarning("[HudSkin] No 'TopBar' under the HUD — skipping the top bar.");
                return;
            }

            UiKitDressing.DressHud(topBar.GetComponent<Image>(), "wide_strip_panel", Color.white);

            // Electrical Integrity: the kit's gradient fill runs green at full to red at empty, which
            // is the same reading ProgressBarView's IntegrityColor gives. The sprite's own gradient is
            // the art; the tint stays because the HUD's integrity colour is data-driven.
            SkinSliderBar(topBar.Find("IntegrityBar"), "bar_track_empty", "bar_fill_gradient");

            UiKitDressing.DressHud(topBar.Find("CircuitStatePill")?.GetComponent<Image>(), "small_panel_default");
        }

        // -- Boss ------------------------------------------------------------------------------------

        private static void SkinBossPanel(Transform hudRoot)
        {
            var bossPanel = hudRoot.Find("BossPanel") as RectTransform;
            if (bossPanel == null)
            {
                return;
            }

            UiKitDressing.DressHud(bossPanel.GetComponent<Image>(), "mid_panel_a", Color.white);

            // Purple fill: the kit's own boss-health convention, and the one already assumed by
            // UIStyleKit.BossHealth. The small variants fit this panel's 18px bar.
            SkinSliderBar(bossPanel.Find("BossHealthBar"), "bar_track_empty_small", "bar_fill_purple_small");
        }

        // -- Objectives ------------------------------------------------------------------------------

        private static void SkinObjectivePanel(Transform hudRoot, UIStyleKit kit)
        {
            var panel = hudRoot.Find("ObjectivePanel") as RectTransform;
            if (panel == null)
            {
                return;
            }

            UiKitDressing.DressHud(panel.GetComponent<Image>(), "large_content_panel", Color.white);
            EnsureCornerFrame(panel, kit);
        }

        // -- Violation alert -------------------------------------------------------------------------

        /// <summary>
        /// Dresses the PEC violation banner and returns the severity triangle to bind to
        /// <see cref="HudScreen"/>.
        /// </summary>
        private static Image SkinViolationAlert(Transform hudRoot, UIStyleKit kit)
        {
            var panel = hudRoot.Find("ViolationAlert") as RectTransform;
            if (panel == null)
            {
                Debug.LogWarning("[HudSkin] No 'ViolationAlert' under the HUD — skipping the alert banner.");
                return null;
            }

            UiKitDressing.DressHud(panel.GetComponent<Image>(), "alert_panel", Color.white);

            // alert_panel bakes its own warning triangle and divider into its left edge, so the old
            // placeholder icon would be a second triangle beside it. Deactivated rather than deleted:
            // the HudScreen has no reference to it, and destroying scene objects in a skin pass is a
            // surprise nobody wants.
            var oldIcon = panel.Find("AlertIcon");
            if (oldIcon != null && oldIcon.gameObject.activeSelf)
            {
                oldIcon.gameObject.SetActive(false);
            }

            // The severity badge sits with the severity word at the top right, where it can change
            // between the yellow and red triangles without fighting the panel's baked artwork.
            var existing = panel.Find("ViolationSeverityIcon");
            if (existing != null)
            {
                return existing.GetComponent<Image>();
            }

            var icon = UiBuildKit.CreateImage(panel, "ViolationSeverityIcon", Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-256f, -14f), new Vector2(38f, 34f));

            icon.sprite = UiKitSprites.Hud("warning_triangle_red");
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            return icon;
        }

        // -- Tool quick bar --------------------------------------------------------------------------

        /// <summary>
        /// Skins the tool slots the HUD spawns at runtime. The slots come from
        /// <c>ToolSlot.prefab</c>, so the prefab is what gets dressed — every spawned slot then
        /// inherits it, and no per-instance patching is needed.
        /// </summary>
        private static void SkinToolSlots(Transform hudRoot)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ToolSlotPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[HudSkin] No tool slot prefab at '{ToolSlotPrefabPath}' — skipping the quick bar.");
                return;
            }

            var contents = UnityEditor.PrefabUtility.LoadPrefabContents(ToolSlotPrefabPath);

            try
            {
                UiKitDressing.DressHud(contents.GetComponent<Image>(), "empty_slot_panel", Color.white);
                UiKitDressing.DressHud(contents.transform.Find("SelectedOutline")?.GetComponent<Image>(),
                    "highlight_panel", Color.white);

                // Default icon so an unbound slot still reads as a tool socket rather than a blank
                // square. HudScreen replaces it per slot from the material icons below.
                var icon = contents.transform.Find("Icon")?.GetComponent<Image>();
                if (icon != null && icon.sprite == null)
                {
                    icon.sprite = UiKitSprites.Hud("tool_item");
                    icon.preserveAspect = true;
                }

                UnityEditor.PrefabUtility.SaveAsPrefabAsset(contents, ToolSlotPrefabPath);
            }
            finally
            {
                UnityEditor.PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>
        /// The kit's material icons, in quick-bar order. Exposed so the session provider's tool
        /// definitions can be given real icons without every caller hard-coding element names.
        ///
        /// <para>
        /// The kit ships five; a sixth slot falls back to <c>tool_item</c> rather than repeating an
        /// unrelated material.
        /// </para>
        /// </summary>
        public static Sprite ToolSlotIcon(int slotIndex)
        {
            switch (slotIndex)
            {
                case 0: return UiKitSprites.Hud("tool_item");
                case 1: return UiKitSprites.Hud("pipe_item");
                case 2: return UiKitSprites.Hud("spool_item");
                case 3: return UiKitSprites.Hud("block_item");
                case 4: return UiKitSprites.Hud("assembly_item");
                default: return UiKitSprites.Hud("tool_item");
            }
        }

        // -- Shared helpers --------------------------------------------------------------------------

        /// <summary>
        /// Dresses a <see cref="Slider"/>-backed bar built by <c>UiBuildKit.CreateProgressBar</c>,
        /// whose graphics live at <c>Background</c> and <c>Fill Area/Fill</c>.
        ///
        /// <para>
        /// The fill uses the <c>_fill</c> sub-sprite rather than the whole element. Each source PNG
        /// draws a partly-filled bar inside its own empty track, so stretching the whole image as a
        /// fill would carry the source art's leftover empty tail with it and read as "not full" at
        /// 100%.
        /// </para>
        /// </summary>
        private static void SkinSliderBar(Transform bar, string trackElement, string fillElement)
        {
            if (bar == null)
            {
                return;
            }

            UiKitDressing.DressHud(bar.Find("Background")?.GetComponent<Image>(), trackElement, Color.white);

            var fill = bar.Find("Fill Area/Fill")?.GetComponent<Image>();
            Sprite fillSprite = UiKitSprites.HudFill(fillElement);

            if (fill != null && fillSprite != null)
            {
                fill.sprite = fillSprite;
                fill.type = Image.Type.Sliced;
                fill.preserveAspect = false;
            }
        }

        /// <summary>Adds the kit corner frames to a panel once, and only once.</summary>
        private static void EnsureCornerFrame(RectTransform panel, UIStyleKit kit)
        {
            if (panel == null || panel.Find("Corner_TL") != null)
            {
                return;
            }

            UiKitDressing.AddCornerFrame(panel, 34f, kit != null ? kit.Amber : (Color?)null);
        }
    }
}
