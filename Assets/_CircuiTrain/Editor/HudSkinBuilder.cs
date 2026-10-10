using System;
using System.IO;
using System.Linq;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds <c>Resources/UI/HudSkin.asset</c>: references to the Dashboard and Login plates,
    /// the HUD kit's bars and icons and the style kit, so interface built in code at runtime
    /// (mission HUD, pause menu, results, history, map markers) uses the menus' own art.
    /// Run from the menu or with <c>Temp/circuitrain-hud-skin.request</c>.
    /// </summary>
    [InitializeOnLoad]
    public static class HudSkinBuilder
    {
        const string Request = "Temp/circuitrain-hud-skin.request";
        const string AssetPath = "Assets/_CircuiTrain/Resources/UI/HudSkin.asset";
        const string Dashboard = "Assets/_CircuiTrain/Art/UI/Dashboard/";
        const string Access = "Assets/_CircuiTrain/Art/UI/Access/";
        const string HudKit = "Assets/Art/UI/HUD/ui-kit_hud/elements/";

        static HudSkinBuilder()
        {
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try
            {
                File.WriteAllText("Temp/circuitrain-hud-skin.txt", Build());
            }
            catch (Exception ex)
            {
                File.WriteAllText("Temp/circuitrain-hud-skin.txt", "FAILED: " + ex);
                Debug.LogException(ex);
            }
        }

        [MenuItem("CircuiTrain/Setup/Build HUD Skin")]
        public static string Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            var skin = AssetDatabase.LoadAssetAtPath<HudSkin>(AssetPath);
            bool created = skin == null;
            if (created) skin = ScriptableObject.CreateInstance<HudSkin>();
            var style = AssetDatabase.LoadAssetAtPath<UIStyleKit>("Assets/_CircuiTrain/UI/UIStyleKit.asset");
            skin.style = style;
            skin.panelFill = Sprite(Dashboard + "panel_chamfer_fill.png");
            skin.panelBorder = Sprite(Dashboard + "panel_chamfer_border.png");
            skin.panelCornerAccent = Sprite(Dashboard + "panel_corner_accent.png");
            skin.panelGrid = Sprite(Dashboard + "panel_grid_wash.png");
            skin.pillFill = Sprite(Dashboard + "pill_chamfer_fill.png");
            skin.pillBorder = Sprite(Dashboard + "pill_chamfer_border.png");
            skin.buttonFill = Sprite(Dashboard + "cta_chamfer_fill.png");
            skin.squareFill = Sprite(Dashboard + "gear_chamfer_fill.png");
            skin.squareBorder = Sprite(Dashboard + "gear_chamfer_border.png");
            skin.rectBorder = Sprite(Dashboard + "rect_border_1px.png");
            skin.glow = Sprite(Access + "glow_falloff_60.png");
            skin.barTrack = Sprite(HudKit + "bar_track_empty_small.png");
            skin.barFill = SubSprite(HudKit + "bar_fill_gradient_small.png", "bar_fill_gradient_small_fill");
            skin.iconBolt = Sprite(Access + "icon_bolt.png");
            skin.iconCheck = Sprite(Dashboard + "icon_check_bold.png");
            skin.iconChevron = Sprite(Dashboard + "icon_chevron.png");
            skin.iconPlay = Sprite(Dashboard + "icon_play.png");
            skin.iconGear = Sprite(Dashboard + "icon_gear.png");
            skin.iconExit = Sprite(Dashboard + "icon_exit.png");
            skin.iconShield = Sprite(Dashboard + "icon_shield.png");
            skin.iconPulse = Sprite(Dashboard + "icon_pulse.png");
            skin.iconLock = Sprite(Access + "icon_lock.png");
            skin.iconBook = Sprite(Dashboard + "icon_book.png");
            skin.iconPause = Sprite(HudKit + "pause_button.png");
            skin.iconWarning = Sprite(HudKit + "warning_triangle_yellow.png");
            if (style != null)
            {
                skin.circle = style.Circle;
                skin.circleRing = style.CircleRing;
                skin.mapPin = style.MapPin;
                skin.nodeGlow = style.NodeGlow;
                skin.lockClosed = style.LockClosed;
                skin.lockOpen = style.LockOpen;
            }

            skin.backdropGrid = AssetDatabase.LoadAssetAtPath<Texture2D>(Access + "backdrop_grid_46.png");
            skin.backdropTraces = AssetDatabase.LoadAssetAtPath<Texture2D>(Access + "backdrop_traces_230.png");
            if (created) AssetDatabase.CreateAsset(skin, AssetPath);
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            var missing = typeof(HudSkin).GetFields().Where(f => typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType) && (UnityEngine.Object)f.GetValue(skin) == null)
                .Select(f => f.Name).ToArray();
            string report = "Built " + AssetPath + (missing.Length == 0 ? " with every reference." : " missing: " + string.Join(", ", missing));
            Debug.Log("[HudSkinBuilder] " + report);
            return report;
        }

        static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static Sprite SubSprite(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name) ?? Sprite(path);
    }
}
