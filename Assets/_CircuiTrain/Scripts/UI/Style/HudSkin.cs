using UnityEngine;

namespace CircuiTrain.UI.Style
{
    /// <summary>
    /// The menu screens' plates and icons for interface that is built in code: the mission HUD,
    /// the pause menu, results, history and the map's location markers. The Login, Dashboard and
    /// map screens were built by editor builders with these same sprites, so code-built panels
    /// match them. Loaded from Resources; missing sprites fall back to flat colours.
    /// </summary>
    [CreateAssetMenu(fileName = "HudSkin", menuName = "CircuiTrain/HUD Skin")]
    public sealed class HudSkin : ScriptableObject
    {
        public const string ResourcePath = "UI/HudSkin";

        public UIStyleKit style;

        [Header("Chamfered plates (white masks, tinted at runtime)")]
        [Tooltip("Panel with its top-right corner cut, 9-sliced.")]
        public Sprite panelFill;
        public Sprite panelBorder;
        [Tooltip("The diagonal tick pinned in a panel's cut corner.")]
        public Sprite panelCornerAccent;
        [Tooltip("Faint grid pinned to a panel's top-right corner.")]
        public Sprite panelGrid;
        public Sprite pillFill;
        public Sprite pillBorder;
        [Tooltip("Primary button: top-left and bottom-right corners cut.")]
        public Sprite buttonFill;
        public Sprite squareFill;
        public Sprite squareBorder;
        public Sprite rectBorder;
        public Sprite glow;

        [Header("Bars")]
        public Sprite barTrack;
        public Sprite barFill;

        [Header("Icons")]
        public Sprite iconBolt;
        public Sprite iconCheck;
        public Sprite iconChevron;
        public Sprite iconPlay;
        public Sprite iconGear;
        public Sprite iconExit;
        public Sprite iconShield;
        public Sprite iconPulse;
        public Sprite iconLock;
        public Sprite iconBook;
        public Sprite iconPause;
        public Sprite iconWarning;
        public Sprite circle;
        public Sprite circleRing;
        public Sprite mapPin;
        public Sprite nodeGlow;
        public Sprite lockClosed;
        public Sprite lockOpen;

        [Header("Backdrops (tiled)")]
        public Texture2D backdropGrid;
        public Texture2D backdropTraces;

        static HudSkin current;

        /// <summary>The skin under Resources, or an empty one when it has not been built yet.</summary>
        public static HudSkin Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<HudSkin>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<HudSkin>();
                        current.hideFlags = HideFlags.HideAndDontSave;
                    }
                }

                return current;
            }
        }
    }
}
