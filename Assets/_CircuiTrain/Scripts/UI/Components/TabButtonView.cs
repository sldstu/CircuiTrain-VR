using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One tab in a tab strip. Owns its own selected/unselected look — border, label colour, the
    /// amber underline, and the button's resting fill — so a screen switches tabs by calling
    /// <see cref="SetSelected"/> on each one instead of reaching into four graphics per tab.
    ///
    /// <para>
    /// Hover and press are deliberately <i>not</i> handled here: the tab is built from the style
    /// kit's secondary button, so its <see cref="Selectable"/> colour block already tints the
    /// background on hover and press. This view only overrides the resting colour, which leaves
    /// those transitions intact on both the selected and unselected tab.
    /// </para>
    /// </summary>
    public class TabButtonView : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField]
        [Tooltip("The clickable button. Its colour block supplies hover and press.")]
        private Button button;

        [SerializeField]
        [Tooltip("The tab's outline ring.")]
        private Image border;

        [SerializeField]
        [Tooltip("The accent bar along the tab's bottom edge, shown only while selected.")]
        private Image underline;

        [SerializeField]
        [Tooltip("The tab's caption.")]
        private Text label;

        [Header("Colours")]
        [SerializeField]
        [Tooltip("Border, label, and underline colour while selected.")]
        private Color selectedColor = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        [SerializeField]
        [Tooltip("Border colour while unselected.")]
        private Color unselectedBorderColor = new Color32(0x2C, 0x36, 0x48, 0xFF);

        [SerializeField]
        [Tooltip("Label colour while unselected.")]
        private Color unselectedLabelColor = new Color32(0x8A, 0x8F, 0xA3, 0xFF);

        [SerializeField]
        [Tooltip("Resting background tint while selected.")]
        private Color selectedFill = new Color32(0x11, 0x1C, 0x2C, 0xFF);

        [SerializeField]
        [Tooltip("Resting background tint while unselected.")]
        private Color unselectedFill = new Color32(0x0A, 0x14, 0x20, 0xFF);

        /// <summary>The tab's button, for the screen to add its click listener to.</summary>
        public Button Button => button;

        /// <summary>True while this is the open tab.</summary>
        public bool IsSelected { get; private set; }

        private void Awake()
        {
            // Whatever the scene was saved with, both tabs start from a known look; the screen
            // selects one during its first Show.
            Apply();
        }

        /// <summary>Switches the tab between its selected and unselected look.</summary>
        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            Apply();
        }

        private void Apply()
        {
            if (border != null)
            {
                border.color = IsSelected ? selectedColor : unselectedBorderColor;
            }

            if (label != null)
            {
                label.color = IsSelected ? selectedColor : unselectedLabelColor;
            }

            if (underline != null)
            {
                underline.enabled = IsSelected;
                underline.color = selectedColor;
            }

            if (button == null)
            {
                return;
            }

            // ColorBlock is a struct, so it has to be read, changed, and written back whole.
            ColorBlock colors = button.colors;
            colors.normalColor = IsSelected ? selectedFill : unselectedFill;
            button.colors = colors;
        }
    }
}
