using System.Collections.Generic;
using System.IO;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Creates and refreshes the <see cref="UIStyleKit"/> asset: configures the generated shape
    /// sprites (import type, 9-slice borders, no compression) and wires them plus the display and
    /// body fonts into the kit.
    ///
    /// <para>Safe to re-run — it updates the existing asset in place rather than replacing it.</para>
    /// </summary>
    public static class UiStyleKitBuilder
    {
        private const string SpriteFolder = "Assets/Art/UI/Generated";
        private const string FontFolder = "Assets/Art/Fonts";
        private const string StyleFolder = "Assets/_CircuiTrain/UI";
        private const string StyleKitPath = StyleFolder + "/UIStyleKit.asset";

        /// <summary>
        /// Nine-slice borders per sprite, in pixels (left, bottom, right, top). A rounded rect must
        /// keep its whole corner arc plus the border stroke in the fixed region, or the corners
        /// smear when the panel is stretched.
        /// </summary>
        private static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
        {
            { "ui_panel_r12",        new Vector4(15, 15, 15, 15) },
            { "ui_panel_r12_border", new Vector4(15, 15, 15, 15) },
            { "ui_panel_r8",         new Vector4(11, 11, 11, 11) },
            { "ui_panel_r8_border",  new Vector4(11, 11, 11, 11) },
            { "ui_pill",             new Vector4(24, 24, 24, 24) },
            { "ui_pill_border",      new Vector4(24, 24, 24, 24) }
        };

        [MenuItem("CircuiTrain/Setup/Build UI Style Kit")]
        public static void BuildStyleKit()
        {
            if (!AssetDatabase.IsValidFolder(SpriteFolder))
            {
                Debug.LogError($"[UiStyleKitBuilder] Sprite folder '{SpriteFolder}' is missing. The generated UI shapes must be present before the kit can be built.");
                return;
            }

            ConfigureSprites();

            UiBuildKit.EnsureFolder(StyleFolder);

            var kit = AssetDatabase.LoadAssetAtPath<UIStyleKit>(StyleKitPath);
            bool created = false;

            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<UIStyleKit>();
                AssetDatabase.CreateAsset(kit, StyleKitPath);
                created = true;
            }

            kit.PanelR12 = LoadSprite("ui_panel_r12");
            kit.PanelR12Border = LoadSprite("ui_panel_r12_border");
            kit.PanelR8 = LoadSprite("ui_panel_r8");
            kit.PanelR8Border = LoadSprite("ui_panel_r8_border");
            kit.Pill = LoadSprite("ui_pill");
            kit.PillBorder = LoadSprite("ui_pill_border");
            kit.Circle = LoadSprite("ui_circle");
            kit.CircleRing = LoadSprite("ui_circle_ring");
            kit.StarFilled = LoadSprite("ui_star_filled");
            kit.StarOutline = LoadSprite("ui_star_outline");
            kit.CheckEmpty = LoadSprite("ui_check_empty");
            kit.CheckDone = LoadSprite("ui_check_done");
            kit.LockClosed = LoadSprite("ui_lock_closed");
            kit.LockOpen = LoadSprite("ui_lock_open");
            kit.NodeGlow = LoadSprite("ui_node_glow");
            kit.MapPin = LoadSprite("ui_map_pin");

            AssignFonts(kit);

            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[UiStyleKitBuilder] {(created ? "Created" : "Updated")} '{StyleKitPath}'.");
        }

        /// <summary>Loads one generated shape sprite by file name, warning if it is missing.</summary>
        private static Sprite LoadSprite(string fileName)
        {
            string path = $"{SpriteFolder}/{fileName}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            if (sprite == null)
            {
                Debug.LogWarning($"[UiStyleKitBuilder] Shape sprite '{path}' could not be loaded — components using it will fall back to a plain rect.");
            }

            return sprite;
        }

        /// <summary>
        /// Sets each generated shape to a Sprite with the right nine-slice border, full alpha
        /// handling, and no compression — these are UI masks, and block compression on a 2px
        /// stroke produces visible mush.
        /// </summary>
        private static void ConfigureSprites()
        {
            int configured = 0;

            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    continue;
                }

                string key = Path.GetFileNameWithoutExtension(path);

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                settings.textureType = TextureImporterType.Sprite;
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.alphaIsTransparency = true;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = SliceBorders.TryGetValue(key, out Vector4 border) ? border : Vector4.zero;

                importer.SetTextureSettings(settings);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();

                configured++;
            }

            Debug.Log($"[UiStyleKitBuilder] Configured {configured} shape sprite(s) in '{SpriteFolder}'.");
        }

        /// <summary>
        /// Wires the display and body faces. Prefers a TTF/OTF the user has dropped into
        /// <see cref="FontFolder"/>; otherwise leaves them null so the kit falls back to Unity's
        /// built-in font, and says exactly what to add.
        /// </summary>
        private static void AssignFonts(UIStyleKit kit)
        {
            var fonts = new List<Font>();

            if (AssetDatabase.IsValidFolder(FontFolder))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { FontFolder }))
                {
                    var font = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                    if (font != null)
                    {
                        fonts.Add(font);
                    }
                }
            }

            if (fonts.Count == 0)
            {
                kit.DisplayFont = null;
                kit.BodyFont = null;

                Debug.LogWarning(
                    "[UiStyleKitBuilder] No font assets found in 'Assets/Art/Fonts'. The kit will fall back to Unity's " +
                    "built-in LegacyRuntime font, which is neither condensed nor bold — headers will not match the " +
                    "reference's tall condensed caps. To fix: download Anton, Bebas Neue, or Rajdhani from Google Fonts " +
                    "(all SIL OFL, redistributable), drop the .ttf files into Assets/Art/Fonts, and re-run this builder.");
                return;
            }

            kit.DisplayFont = PickFont(fonts, "anton", "bebas", "rajdhani", "oswald", "condensed", "bold");
            kit.BodyFont = PickFont(fonts, "inter", "rajdhani", "regular") ?? kit.DisplayFont;

            Debug.Log($"[UiStyleKitBuilder] Display font '{kit.DisplayFont?.name}', body font '{kit.BodyFont?.name}'.");
        }

        /// <summary>Returns the first font whose name contains one of the preferred keywords, else the first available.</summary>
        private static Font PickFont(List<Font> fonts, params string[] keywords)
        {
            foreach (var keyword in keywords)
            {
                foreach (var font in fonts)
                {
                    if (font.name.ToLowerInvariant().Contains(keyword))
                    {
                        return font;
                    }
                }
            }

            return fonts.Count > 0 ? fonts[0] : null;
        }

        /// <summary>Loads the style kit asset, or null with an error if it has not been built yet.</summary>
        public static UIStyleKit LoadStyleKit()
        {
            var kit = AssetDatabase.LoadAssetAtPath<UIStyleKit>(StyleKitPath);
            if (kit == null)
            {
                Debug.LogError($"[UiStyleKitBuilder] No style kit at '{StyleKitPath}'. Run CircuiTrain > Setup > Build UI Style Kit first.");
            }

            return kit;
        }
    }
}
