using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Imports the two SpriteCook kits under <c>Assets/Art/UI/</c> as UI sprites and hands them to
    /// the scene builders by name.
    ///
    /// <para>
    /// <b>Why an importer exists at all.</b> Both kits arrive as plain textures
    /// (<c>textureType: 0</c>), which a uGUI <see cref="UnityEngine.UI.Image"/> cannot use, and
    /// their <c>ui-kit.json</c> declares <c>nine_slice {0,0,0,0}</c> for every element — the kits
    /// carry no border data at all. Panels, tracks, and buttons that stretch therefore need borders
    /// authored here. The table below is hand-measured from the art, not derived: an automated
    /// "find the repeating centre" pass was tried and gave nonsense on the gradient bars and the
    /// decorated corners, and a wrong border is worse than none.
    /// </para>
    ///
    /// <para>
    /// <b>Fill bars are sub-sprites.</b> <c>bar_fill_gradient</c> and <c>bar_fill_purple</c> are
    /// composites — each PNG contains a partly-filled bar drawn <i>inside</i> its own empty track.
    /// Used whole, a progress bar cropped to 100% would show the source art's leftover empty tail.
    /// Those four files are imported in Multiple mode with a single named rect covering just the
    /// coloured fill, so the source PNGs stay untouched and the bar gets a clean fill graphic.
    /// </para>
    ///
    /// <para>
    /// <b>Excluded art.</b> The train-specific menu elements are listed in
    /// <see cref="ExcludedMenuElements"/> and are skipped: not imported, not available by name. The
    /// files stay on disk — deleting someone's art is not this script's call — but nothing built
    /// from this class can reference them.
    /// </para>
    /// </summary>
    public static class UiKitSprites
    {
        /// <summary>Folder holding the HUD kit's individual elements.</summary>
        public const string HudElements = "Assets/Art/UI/HUD/ui-kit_hud/elements";

        /// <summary>Folder holding the menu/dashboard kit's individual elements.</summary>
        public const string MenuElements = "Assets/Art/UI/Menus/ui-kit_menu-dashboard/elements";

        /// <summary>
        /// Menu-kit elements that are train-specific and must not appear anywhere in this project.
        /// Skipped by the importer and refused by <see cref="Menu"/>.
        /// </summary>
        public static readonly HashSet<string> ExcludedMenuElements = new HashSet<string>
        {
            "train_card",
            "train_icon_btn",
            "rail_icon_tile",
            "routing_icon_tile",
            "route_line_a",
            "route_line_b",
            "route_line_c",
            "route_line_d",
            "node_line_a",
            "line_node_a"
        };

        /// <summary>
        /// 9-slice borders in Unity's order (x=left, y=bottom, z=right, w=top), keyed by element
        /// name. Anything absent is imported with no border and used as a Simple image — that is
        /// the right answer for icons, toggles, and the pause/play/stop glyphs, which must never
        /// stretch.
        /// </summary>
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            // -- HUD kit: bars -------------------------------------------------------------------
            { "hud/bar_track_empty", new Vector4(32, 26, 32, 26) },
            { "hud/bar_track_empty_small", new Vector4(24, 19, 24, 19) },
            { "hud/bar_track_empty_small_alt", new Vector4(24, 19, 24, 19) },
            { "hud/slider_track_empty_gray", new Vector4(20, 14, 20, 14) },
            { "hud/slider_track_fill_orange", new Vector4(20, 14, 20, 14) },
            { "hud/slider_fill_green", new Vector4(16, 12, 16, 12) },
            { "hud/slider_fill_red", new Vector4(16, 12, 16, 12) },

            // -- HUD kit: panels -----------------------------------------------------------------
            // alert_panel carries a baked warning triangle and divider in its left ~200px. A left
            // border that clears them keeps the icon crisp while the message area stretches.
            { "hud/alert_panel", new Vector4(205, 26, 30, 26) },
            { "hud/large_panel_default", new Vector4(30, 30, 30, 30) },
            { "hud/large_panel_warning", new Vector4(30, 30, 30, 30) },
            { "hud/large_content_panel", new Vector4(34, 34, 34, 34) },
            { "hud/large_frame_panel", new Vector4(34, 34, 34, 34) },
            { "hud/wide_panel", new Vector4(30, 30, 30, 30) },
            { "hud/wide_strip_panel", new Vector4(28, 24, 28, 24) },
            { "hud/wide_strip_panel_b", new Vector4(28, 24, 28, 24) },
            { "hud/mid_panel_a", new Vector4(30, 30, 30, 30) },
            { "hud/mid_panel_b", new Vector4(30, 30, 30, 30) },
            { "hud/mid_panel_c", new Vector4(30, 30, 30, 30) },
            { "hud/sidebar_panel", new Vector4(30, 30, 30, 30) },
            { "hud/small_panel_default", new Vector4(26, 26, 26, 26) },
            { "hud/small_panel_active", new Vector4(26, 26, 26, 26) },
            { "hud/small_panel_alert", new Vector4(26, 26, 26, 26) },
            { "hud/small_panel_disabled", new Vector4(26, 26, 26, 26) },
            { "hud/small_card_a", new Vector4(26, 26, 26, 26) },
            { "hud/small_card_b", new Vector4(26, 26, 26, 26) },
            { "hud/small_card_c", new Vector4(26, 26, 26, 26) },
            { "hud/small_card_d", new Vector4(26, 26, 26, 26) },
            { "hud/empty_slot_panel", new Vector4(26, 26, 26, 26) },
            { "hud/highlight_panel", new Vector4(26, 26, 26, 26) },
            { "hud/progress_card", new Vector4(30, 30, 30, 30) },
            { "hud/process_frame", new Vector4(30, 30, 30, 30) },
            { "hud/rounded_square_frame_a", new Vector4(26, 26, 26, 26) },
            { "hud/rounded_square_frame_b", new Vector4(26, 26, 26, 26) },
            { "hud/rounded_square_frame_c", new Vector4(26, 26, 26, 26) },
            { "hud/rounded_square_frame_d", new Vector4(26, 26, 26, 26) },
            { "hud/tab_option_a", new Vector4(24, 20, 24, 20) },
            { "hud/tab_option_b", new Vector4(24, 20, 24, 20) },

            // -- Menu kit: panels ----------------------------------------------------------------
            { "menu/large_panel_a", new Vector4(34, 34, 34, 34) },
            { "menu/large_panel_b", new Vector4(34, 34, 34, 34) },
            { "menu/wide_panel_a", new Vector4(30, 28, 30, 28) },
            { "menu/segmented_panel_a", new Vector4(30, 28, 30, 28) },
            { "menu/segmented_panel_b", new Vector4(30, 28, 30, 28) },
            { "menu/segmented_panel_c", new Vector4(30, 28, 30, 28) },
            { "menu/bracket_card", new Vector4(28, 28, 28, 28) },
            { "menu/power_card", new Vector4(28, 28, 28, 28) },
            { "menu/cycle_card", new Vector4(28, 28, 28, 28) },
            { "menu/play_tile", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_a", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_b", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_c", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_d", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_e", new Vector4(28, 28, 28, 28) },
            { "menu/tile_slot_f", new Vector4(28, 28, 28, 28) },
            { "menu/small_frame_a", new Vector4(24, 24, 24, 24) },
            { "menu/small_frame_b", new Vector4(24, 24, 24, 24) },
            { "menu/small_frame_c", new Vector4(24, 24, 24, 24) },
            { "menu/placeholder_slot", new Vector4(22, 22, 22, 22) },
            { "menu/dashed_placeholder", new Vector4(22, 22, 22, 22) },

            // -- Menu kit: bars ------------------------------------------------------------------
            { "menu/grey_outline_track", new Vector4(18, 14, 18, 14) },
            { "menu/gold_outline_track", new Vector4(18, 14, 18, 14) },
            { "menu/blue_fill_bar", new Vector4(16, 12, 16, 12) },
            { "menu/gold_fill_bar", new Vector4(16, 12, 16, 12) },
            { "menu/grey_fill_bar", new Vector4(16, 12, 16, 12) },
            { "menu/segmented_track", new Vector4(12, 10, 12, 10) },
            { "menu/segmented_fill_bar", new Vector4(12, 10, 12, 10) },
            { "menu/dashed_slider_track", new Vector4(14, 10, 14, 10) },
            { "menu/node_slider_track", new Vector4(14, 10, 14, 10) }
        };

        /// <summary>
        /// The composite fill bars, and the rect inside each that holds only the coloured fill.
        /// Rects are in Unity texture space (origin bottom-left) and were measured from the pixels.
        /// </summary>
        private static readonly Dictionary<string, Rect> FillSubRects = new Dictionary<string, Rect>
        {
            { "bar_fill_gradient", new Rect(12f, 4f, 661f, 55f) },
            { "bar_fill_purple", new Rect(12f, 4f, 478f, 54f) },
            { "bar_fill_gradient_small", new Rect(9f, 4f, 442f, 40f) },
            { "bar_fill_purple_small", new Rect(9f, 4f, 314f, 41f) }
        };

        /// <summary>Suffix given to the fill rect carved out of a composite bar sprite.</summary>
        public const string FillSuffix = "_fill";

        // -- Menu items ------------------------------------------------------------------------

        [MenuItem("CircuiTrain/Setup/Import UI Kits")]
        public static void ImportAll()
        {
            int hud = ImportFolder(HudElements, "hud", null);
            int menu = ImportFolder(MenuElements, "menu", ExcludedMenuElements);

            AssetDatabase.Refresh();
            Debug.Log($"[UiKitSprites] Imported {hud} HUD elements and {menu} menu elements. " +
                      $"{ExcludedMenuElements.Count} train-specific menu elements were skipped.");
        }

        // -- Lookup ----------------------------------------------------------------------------

        /// <summary>A sprite from the HUD kit by element name, e.g. <c>"bar_track_empty"</c>.</summary>
        public static Sprite Hud(string elementName)
        {
            return Load(HudElements, "hud", elementName);
        }

        /// <summary>
        /// A sprite from the menu kit by element name. Returns null and logs for anything in
        /// <see cref="ExcludedMenuElements"/>, so an excluded asset cannot slip into a build by a
        /// typo in a builder.
        /// </summary>
        public static Sprite Menu(string elementName)
        {
            if (ExcludedMenuElements.Contains(elementName))
            {
                Debug.LogError($"[UiKitSprites] '{elementName}' is train-specific and is excluded from this project. Nothing was returned.");
                return null;
            }

            return Load(MenuElements, "menu", elementName);
        }

        /// <summary>The coloured-fill portion of one of the composite bar sprites.</summary>
        public static Sprite HudFill(string barElementName)
        {
            return Load(HudElements, "hud", barElementName + FillSuffix);
        }

        /// <summary>
        /// True when <paramref name="elementName"/> is imported with a 9-slice border, and so should
        /// be drawn as <see cref="UnityEngine.UI.Image.Type.Sliced"/> rather than stretched.
        /// <paramref name="kit"/> is "hud" or "menu".
        /// </summary>
        public static bool IsSliced(string kit, string elementName)
        {
            return Borders.ContainsKey($"{kit}/{elementName}");
        }

        // -- Implementation --------------------------------------------------------------------

        private static Sprite Load(string folder, string kit, string elementName)
        {
            // A fill sub-sprite lives inside its parent PNG, so strip the suffix to find the file.
            string fileName = elementName.EndsWith(FillSuffix)
                ? elementName.Substring(0, elementName.Length - FillSuffix.Length)
                : elementName;

            string path = $"{folder}/{fileName}.png";

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                Debug.LogWarning($"[UiKitSprites] '{path}' does not exist — the caller will get null.");
                return null;
            }

            ImportOne(path, kit, fileName);

            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sprite && sprite.name == elementName)
                {
                    return sprite;
                }
            }

            Debug.LogWarning($"[UiKitSprites] '{elementName}' was not found inside '{path}' after import.");
            return null;
        }

        private static int ImportFolder(string folder, string kit, HashSet<string> skip)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogWarning($"[UiKitSprites] Kit folder '{folder}' is missing — nothing imported from it.");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            int count = 0;

            try
            {
                AssetDatabase.StartAssetEditing();

                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    string name = Path.GetFileNameWithoutExtension(path);

                    if (skip != null && skip.Contains(name))
                    {
                        continue;
                    }

                    if (ImportOne(path, kit, name))
                    {
                        count++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return count;
        }

        /// <summary>
        /// Applies this project's UI import settings to one element, reimporting only when
        /// something actually changed — a blanket SaveAndReimport over 190 textures on every
        /// builder run costs minutes.
        /// </summary>
        private static bool ImportOne(string path, string kit, string elementName)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return false;
            }

            bool hasFillRect = FillSubRects.TryGetValue(elementName, out Rect fillRect);
            SpriteImportMode wantedMode = hasFillRect ? SpriteImportMode.Multiple : SpriteImportMode.Single;

            Borders.TryGetValue($"{kit}/{elementName}", out Vector4 border);

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != wantedMode)
            {
                importer.spriteImportMode = wantedMode;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                // UI is drawn at or near 1:1; mips only cost memory and soften the art.
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (!hasFillRect && importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                changed = true;
            }

            if (hasFillRect && ApplyFillSubRect(importer, elementName, fillRect))
            {
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return changed;
        }

        /// <summary>
        /// Gives a composite bar sprite two rects: the whole image under its own name, and the
        /// coloured fill under <c>name_fill</c>. Returns true if the sheet had to be rewritten.
        /// </summary>
        private static bool ApplyFillSubRect(TextureImporter importer, string elementName, Rect fillRect)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();

            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            SpriteRect[] existing = provider.GetSpriteRects();

            // Source dimensions, not the imported Texture2D's. The imported texture is padded to a
            // power of two (1010x63 arrives as 1024x64), and a full rect built from that size hangs
            // off the real sheet — Unity then refuses to generate the sprite with "the rect lies
            // (partially) outside of texture". Sprite rects are always in source pixels.
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            var fullRect = new Rect(0f, 0f, sourceWidth, sourceHeight);

            bool fillPresent = false;
            bool fullPresent = false;

            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].name == elementName + FillSuffix && existing[i].rect == fillRect)
                {
                    fillPresent = true;
                }

                if (existing[i].name == elementName && existing[i].rect == fullRect)
                {
                    fullPresent = true;
                }
            }

            if (fillPresent && fullPresent && existing.Length == 2)
            {
                return false;
            }

            var full = new SpriteRect
            {
                name = elementName,
                rect = fullRect,
                pivot = new Vector2(0.5f, 0.5f),
                alignment = SpriteAlignment.Center,
                border = Vector4.zero,
                spriteID = GUID.Generate()
            };

            var fill = new SpriteRect
            {
                name = elementName + FillSuffix,
                rect = fillRect,
                pivot = new Vector2(0.5f, 0.5f),
                alignment = SpriteAlignment.Center,
                // The fill is a rounded pill: the caps must not stretch, the middle must.
                border = new Vector4(24f, 0f, 24f, 0f),
                spriteID = GUID.Generate()
            };

            provider.SetSpriteRects(new[] { full, fill });
            provider.Apply();

            return true;
        }
    }
}
