using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// Pill-shaped horizontal bar with an optional caption and percentage label. Colour comes from
    /// <see cref="UIStyleKit"/> according to <see cref="Mode"/>, so no screen hardcodes a bar colour.
    /// </summary>
    public class ProgressBarView : MonoBehaviour
    {
        /// <summary>How the fill colour is chosen.</summary>
        public enum BarMode
        {
            /// <summary>Runs the reference's lime → amber → red gradient as the value falls.</summary>
            Integrity,

            /// <summary>Flat boss colour from the style kit.</summary>
            Boss,

            /// <summary>Flat accent, for rank and generic progress.</summary>
            Accent,

            /// <summary>Uses <see cref="flatColor"/> verbatim.</summary>
            Custom
        }

        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [SerializeField]
        private BarMode mode = BarMode.Accent;

        [SerializeField]
        [Tooltip("Only used when Mode is Custom.")]
        private Color flatColor = Color.white;

        [Header("Widgets")]
        [SerializeField]
        private Image track;

        [SerializeField]
        [Tooltip("Fill graphic. Its anchorMax.x is driven to represent the value.")]
        private RectTransform fill;

        [SerializeField]
        private Image fillImage;

        [SerializeField]
        [Style.OptionalReference("bars built without a caption leave this null")]
        [Tooltip("Optional caption above the bar, e.g. 'Electrical Integrity'.")]
        private Text captionLabel;

        [SerializeField]
        [Style.OptionalReference("bars with showPercentage off leave this null")]
        [Tooltip("Optional value readout, e.g. '78%'.")]
        private Text valueLabel;

        [Header("Behaviour")]
        [SerializeField]
        [Tooltip("Render the value as a percentage. Turn off for bars that should show no number.")]
        private bool showPercentage = true;

        [SerializeField]
        [Tooltip("Tint the caption to match the fill. Used by the integrity readout in the reference.")]
        private bool tintCaptionWithFill;

        private float current;

        /// <summary>The value currently displayed, 0-1.</summary>
        public float Value => current;

        private void Awake()
        {
            ApplyStaticStyle();
            SetValue(current);
        }

        /// <summary>Sets the bar to a 0-1 value and refreshes its colour and label.</summary>
        public void SetValue(float value01)
        {
            current = Mathf.Clamp01(value01);

            if (fill != null)
            {
                Vector2 max = fill.anchorMax;
                max.x = current;
                fill.anchorMax = max;
                fill.offsetMax = new Vector2(0f, fill.offsetMax.y);
                fill.offsetMin = new Vector2(0f, fill.offsetMin.y);
            }

            Color color = ResolveColor(current);

            if (fillImage != null)
            {
                fillImage.color = color;
            }

            if (valueLabel != null)
            {
                valueLabel.gameObject.SetActive(showPercentage);
                valueLabel.text = $"{Mathf.RoundToInt(current * 100f)}%";
            }

            if (tintCaptionWithFill && captionLabel != null)
            {
                captionLabel.color = color;
            }
        }

        /// <summary>Sets the caption shown beside the bar.</summary>
        public void SetCaption(string caption)
        {
            if (captionLabel != null)
            {
                captionLabel.text = style != null ? style.HeaderCase(caption) : caption;
            }
        }

        /// <summary>Overrides the bar colour, switching it to <see cref="BarMode.Custom"/>.</summary>
        public void SetCustomColor(Color color)
        {
            mode = BarMode.Custom;
            flatColor = color;
            SetValue(current);
        }

        private Color ResolveColor(float value01)
        {
            if (style == null)
            {
                return flatColor;
            }

            switch (mode)
            {
                case BarMode.Integrity:
                    return style.IntegrityColor(value01);
                case BarMode.Boss:
                    return style.BossHealth;
                case BarMode.Accent:
                    return style.Amber;
                case BarMode.Custom:
                default:
                    return flatColor;
            }
        }

        private void ApplyStaticStyle()
        {
            if (style == null)
            {
                return;
            }

            if (track != null)
            {
                track.color = style.PanelFillRaised;
            }
        }
    }
}
