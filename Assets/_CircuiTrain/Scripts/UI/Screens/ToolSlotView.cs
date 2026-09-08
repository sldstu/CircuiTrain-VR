using System;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>One slot on the HUD's tool quick-access row.</summary>
    public class ToolSlotView : MonoBehaviour
    {
        [Header("Widgets")]
        [SerializeField]
        private Button selectButton;

        [SerializeField]
        private Image background;

        [SerializeField]
        [Tooltip("Shown when the tool has real icon art.")]
        private Image icon;

        [SerializeField]
        [Tooltip("Shown instead of the icon when no art exists yet.")]
        private GameObject iconPlaceholder;

        [SerializeField]
        private Text label;

        [SerializeField]
        [Tooltip("The 1-9 key hint drawn in the slot corner.")]
        private Text hotkeyText;

        [SerializeField]
        [Tooltip("Accent frame marking the selected slot.")]
        private Image selectedOutline;

        [Header("Colors")]
        [SerializeField]
        private Color availableColor = new Color32(0x15, 0x17, 0x2B, 0xFF);

        [SerializeField]
        private Color unavailableColor = new Color32(0x0C, 0x0D, 0x1D, 0xFF);

        [SerializeField]
        private Color availableTextColor = new Color32(0xA3, 0xA6, 0xC2, 0xFF);

        [SerializeField]
        private Color unavailableTextColor = new Color32(0x4A, 0x4C, 0x66, 0xFF);

        /// <summary>Populates the slot and wires its click to <paramref name="onSelected"/>.</summary>
        public void Bind(int index, ToolSlotInfo info, bool isSelected, Action<int> onSelected)
        {
            if (info == null)
            {
                Debug.LogWarning("[ToolSlotView] Bind called with a null tool slot. Ignoring.");
                return;
            }

            if (hotkeyText != null)
            {
                hotkeyText.text = (index + 1).ToString();
            }

            if (label != null)
            {
                label.text = info.DisplayName;
                label.color = info.IsAvailable ? availableTextColor : unavailableTextColor;
            }

            if (background != null)
            {
                background.color = info.IsAvailable ? availableColor : unavailableColor;
            }

            bool hasIcon = info.Icon != null;

            if (icon != null)
            {
                icon.gameObject.SetActive(hasIcon);
                icon.sprite = info.Icon;
            }

            if (iconPlaceholder != null)
            {
                iconPlaceholder.SetActive(!hasIcon && info.IsAvailable);
            }

            if (selectedOutline != null)
            {
                selectedOutline.gameObject.SetActive(isSelected);
            }

            if (selectButton != null)
            {
                selectButton.interactable = info.IsAvailable;
                selectButton.onClick.RemoveAllListeners();

                if (info.IsAvailable)
                {
                    int slotIndex = index;
                    selectButton.onClick.AddListener(() => onSelected?.Invoke(slotIndex));
                }
            }
        }
    }
}
