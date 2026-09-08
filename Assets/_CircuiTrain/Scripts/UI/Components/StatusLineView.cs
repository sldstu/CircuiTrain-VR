using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// The bar under a form that reports what the last submit did — the reference's
    /// <c>.status-line</c>. Hidden until something has been submitted, then tinted
    /// <c>--success</c> or <c>--danger</c> with a matching border.
    ///
    /// <para>
    /// The whole row is switched off rather than made transparent, so the panel is exactly as tall
    /// as it is in the reference before the first submit.
    /// </para>
    /// </summary>
    public class StatusLineView : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField]
        [Tooltip("The row that takes up layout space. Switched off while there is nothing to report.")]
        private GameObject row;

        [SerializeField]
        [Tooltip("The bar's 1px outline.")]
        private Image border;

        [SerializeField]
        [Tooltip("The small dot, which takes the message's colour.")]
        private Image dot;

        [SerializeField]
        [Tooltip("The message.")]
        private Text label;

        [Header("Colours")]
        [SerializeField]
        private Color successColor = new Color32(0x4C, 0xAF, 0x50, 0xFF);

        [SerializeField]
        private Color dangerColor = new Color32(0xE6, 0x39, 0x46, 0xFF);

        [SerializeField]
        [Tooltip("Border alpha for both states — the reference softens it to 0.35.")]
        private float borderAlpha = 0.35f;

        /// <summary>Shows a message, tinted by whether the submit succeeded.</summary>
        public void Show(bool ok, string message)
        {
            Color tone = ok ? successColor : dangerColor;

            if (label != null)
            {
                label.text = message;
                label.color = tone;
            }

            if (dot != null)
            {
                dot.color = tone;
            }

            if (border != null)
            {
                border.color = new Color(tone.r, tone.g, tone.b, borderAlpha);
            }

            if (row != null)
            {
                row.SetActive(true);
            }
        }

        /// <summary>Takes the bar back out of the layout.</summary>
        public void Clear()
        {
            if (row != null)
            {
                row.SetActive(false);
            }
        }
    }
}
