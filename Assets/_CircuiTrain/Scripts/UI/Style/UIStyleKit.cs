using UnityEngine;

namespace CircuiTrain.UI.Style
{
    /// <summary>
    /// The single source of truth for the UI's visual language: palette, typography, corner
    /// radii, and the shared sprite set. Every screen and prefab reads from this asset rather than
    /// declaring its own colours, so a change here propagates everywhere.
    ///
    /// <para>
    /// Colours were sampled from <c>Assets/Art/References/gameplay &amp; ui storyboard.png</c> and
    /// <c>game flow.png</c> rather than eyeballed. Where a sampled value differs materially from
    /// the written brief, the field comment records both.
    /// </para>
    ///
    /// <para>
    /// This is a visual layer only. It knows nothing about
    /// <see cref="CircuiTrain.UI.Data.IMissionDataProvider"/> and friends — the provider/mock
    /// architecture is untouched by the styling pass.
    /// </para>
    /// </summary>
    [CreateAssetMenu(fileName = "UIStyleKit", menuName = "CircuiTrain/UI Style Kit")]
    public class UIStyleKit : ScriptableObject
    {
        // -- Grounds & panels --------------------------------------------------------------------

        [Header("Grounds & Panels")]
        [Tooltip("Page background. Sampled #000004–#000408 from both references; lifted very slightly off pure black.")]
        public Color Ground = new Color32(0x05, 0x08, 0x0F, 0xFF);

        [Tooltip("Standard panel fill. Sampled #05101A / #06141F / #091319 across reference panels.")]
        public Color PanelFill = new Color32(0x0A, 0x14, 0x20, 0xFF);

        [Tooltip("Raised/inner panel fill, one step lighter than PanelFill.")]
        public Color PanelFillRaised = new Color32(0x11, 0x1C, 0x2C, 0xFF);

        [Tooltip("Panel border. Sampled #323A3E / #444648 on reference card edges, biased navy.")]
        public Color PanelBorder = new Color32(0x2C, 0x36, 0x48, 0xFF);

        [Tooltip("Backdrop scrim laid over background art behind modal panels.")]
        public Color Scrim = new Color32(0x03, 0x05, 0x0B, 0xD9);

        // -- Accents -----------------------------------------------------------------------------

        [Header("Accents")]
        [Tooltip("Primary accent: headers, selected states, primary buttons, stars. Sampled mid #D8A800–#E0A81A, peak #FFEA14.")]
        public Color Amber = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        [Tooltip("Amber highlight for hover states and gradient tops.")]
        public Color AmberBright = new Color32(0xFF, 0xC9, 0x3A, 0xFF);

        [Tooltip("Amber at low intensity, for the fill behind a selected row. Sampled #43300B.")]
        public Color AmberDim = new Color32(0x43, 0x30, 0x0B, 0xFF);

        [Tooltip("Boss / corruption accent. Sampled mid #7850A0, peak #C263E7.")]
        public Color Purple = new Color32(0x8B, 0x3F, 0xD9, 0xFF);

        [Tooltip("Deep purple for boss panel grounds. Sampled #481878.")]
        public Color PurpleDeep = new Color32(0x48, 0x18, 0x78, 0xFF);

        // -- Semantic ----------------------------------------------------------------------------

        [Header("Semantic States")]
        [Tooltip("Success / safe / competent.")]
        public Color Success = new Color32(0x4C, 0xAF, 0x50, 0xFF);

        [Tooltip("High end of the Electrical Integrity gradient. Sampled #8FD64A — the reference bar is limier than the semantic green.")]
        public Color IntegrityHigh = new Color32(0x8F, 0xD6, 0x4A, 0xFF);

        [Tooltip("Mid of the Electrical Integrity gradient.")]
        public Color IntegrityMid = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        [Tooltip("Danger / failure / hazard. Sampled peak #FF5F54.")]
        public Color Danger = new Color32(0xE6, 0x39, 0x46, 0xFF);

        [Tooltip("Caution / major severity.")]
        public Color Caution = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [Tooltip("Locked / disabled / inactive.")]
        public Color Muted = new Color32(0x4A, 0x4C, 0x66, 0xFF);

        [Tooltip("Boss HP bar fill. The brief specifies purple; both reference sheets draw this bar red. Purple is used here because the Fault Beast identity is purple throughout — flip to Danger for reference-exact.")]
        public Color BossHealth = new Color32(0x8B, 0x3F, 0xD9, 0xFF);

        // -- Text --------------------------------------------------------------------------------

        [Header("Text")]
        public Color TextPrimary = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        public Color TextMuted = new Color32(0x8A, 0x8F, 0xA3, 0xFF);
        public Color TextDim = new Color32(0x5A, 0x5F, 0x73, 0xFF);

        [Tooltip("Text drawn on top of an amber primary button.")]
        public Color TextOnAmber = new Color32(0x0A, 0x0A, 0x0A, 0xFF);

        // -- Typography --------------------------------------------------------------------------

        [Header("Typography")]
        [Tooltip("Condensed bold face for headers, buttons, and labels. Drop a TTF into Assets/Art/Fonts and re-run the style kit builder to replace the fallback.")]
        public Font DisplayFont;

        [Tooltip("Readable face for body and description text.")]
        public Font BodyFont;

        [Tooltip("Headers and buttons are drawn upper-case to match the reference.")]
        public bool UppercaseHeaders = true;

        [Header("Type Scale")]
        public int SizeDisplay = 120;
        public int SizeH1 = 44;
        public int SizeH2 = 30;
        public int SizeH3 = 22;
        public int SizeBody = 17;
        public int SizeSmall = 14;
        public int SizeMicro = 12;

        // -- Shape -------------------------------------------------------------------------------

        [Header("Shape Sprites (white masks, tinted at runtime)")]
        [Tooltip("9-sliced rounded rect, 12px radius — standard panels.")]
        public Sprite PanelR12;

        [Tooltip("9-sliced rounded rect outline, 12px radius, 2px stroke.")]
        public Sprite PanelR12Border;

        [Tooltip("9-sliced rounded rect, 8px radius — buttons and rows.")]
        public Sprite PanelR8;

        [Tooltip("9-sliced rounded rect outline, 8px radius, 2px stroke.")]
        public Sprite PanelR8Border;

        [Tooltip("Fully rounded 9-sliced pill — progress bars and status chips.")]
        public Sprite Pill;

        [Tooltip("Pill outline.")]
        public Sprite PillBorder;

        public Sprite Circle;
        public Sprite CircleRing;
        public Sprite StarFilled;
        public Sprite StarOutline;
        public Sprite CheckEmpty;
        public Sprite CheckDone;
        public Sprite LockClosed;
        public Sprite LockOpen;

        [Tooltip("Soft radial glow behind a world-map node.")]
        public Sprite NodeGlow;

        [Tooltip("Map pin silhouette for world-map nodes.")]
        public Sprite MapPin;

        // -- Metrics -----------------------------------------------------------------------------

        [Header("Metrics")]
        [Tooltip("Padding inside a panel edge.")]
        public float PanelPadding = 28f;

        [Tooltip("Gap between stacked elements in a group.")]
        public float StackGap = 16f;

        [Tooltip("Standard primary/secondary button height.")]
        public float ButtonHeight = 68f;

        [Tooltip("Standard progress bar height.")]
        public float BarHeight = 20f;

        [Tooltip("Module list row height on Mission Select.")]
        public float ListRowHeight = 68f;

        /// <summary>
        /// Returns the Electrical Integrity colour for a 0-1 value, running the reference's
        /// lime → amber → red gradient rather than switching between flat colours.
        /// </summary>
        public Color IntegrityColor(float value01)
        {
            float v = Mathf.Clamp01(value01);
            return v >= 0.5f
                ? Color.Lerp(IntegrityMid, IntegrityHigh, (v - 0.5f) * 2f)
                : Color.Lerp(Danger, IntegrityMid, v * 2f);
        }

        /// <summary>The display face, falling back to the body face and then to Unity's built-in font.</summary>
        public Font ResolveDisplayFont()
        {
            return DisplayFont != null ? DisplayFont : ResolveBodyFont();
        }

        /// <summary>The body face, falling back to Unity's built-in font.</summary>
        public Font ResolveBodyFont()
        {
            if (BodyFont != null)
            {
                return BodyFont;
            }

            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin != null ? builtin : Font.CreateDynamicFontFromOSFont("Arial", 16);
        }

        /// <summary>Applies <see cref="UppercaseHeaders"/> to a header or button label.</summary>
        public string HeaderCase(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return UppercaseHeaders ? value.ToUpperInvariant() : value;
        }
    }
}
