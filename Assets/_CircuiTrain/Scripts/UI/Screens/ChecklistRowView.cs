using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// One PPE or tool line on the Briefing checklist. Display only this pass — the learner is not
    /// asked to tick anything before starting. Making these interactive later means adding a
    /// checked flag to <see cref="ChecklistItemInfo"/> and a toggle here.
    /// </summary>
    public class ChecklistRowView : MonoBehaviour
    {
        [Header("Widgets")]
        [SerializeField]
        [Tooltip("Shown when the item has real icon art.")]
        private Image icon;

        [SerializeField]
        [Tooltip("Shown instead of the icon when no art exists yet.")]
        private GameObject iconPlaceholder;

        [SerializeField]
        private Text label;

        /// <summary>Populates the row, falling back to a marked placeholder when the item has no icon art.</summary>
        public void Bind(ChecklistItemInfo item)
        {
            if (item == null)
            {
                Debug.LogWarning("[ChecklistRowView] Bind called with a null item. Ignoring.");
                return;
            }

            if (label != null)
            {
                label.text = item.DisplayName;
            }

            bool hasIcon = item.Icon != null;

            if (icon != null)
            {
                icon.gameObject.SetActive(hasIcon);
                icon.sprite = item.Icon;
            }

            if (iconPlaceholder != null)
            {
                iconPlaceholder.SetActive(!hasIcon);
            }
        }
    }
}
