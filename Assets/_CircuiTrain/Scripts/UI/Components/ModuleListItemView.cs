using System;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One row in the Mission Select module list: index, title, difficulty stars, and a lock badge.
    /// Replaces the grid card from the previous pass — the reference lays modules out as a numbered
    /// vertical list, with the selected row carrying an amber highlight border.
    ///
    /// <para>
    /// Every colour and sprite comes from <see cref="UIStyleKit"/>. The row reads no provider
    /// directly; the screen binds it.
    /// </para>
    /// </summary>
    public class ModuleListItemView : MonoBehaviour
    {
        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [Header("Widgets")]
        [SerializeField]
        private Button selectButton;

        [SerializeField]
        private Image rowFill;

        [SerializeField]
        [Tooltip("Border ring drawn over the row, tinted amber when selected.")]
        private Image rowBorder;

        [SerializeField]
        private Text indexLabel;

        [SerializeField]
        private Text titleLabel;

        [SerializeField]
        private StarRatingView difficultyStars;

        [SerializeField]
        [Tooltip("Padlock badge on the right of the row.")]
        private Image lockIcon;

        [SerializeField]
        [Style.OptionalReference("rows without a lock pill leave this null")]
        [Tooltip("Small pill behind the lock icon.")]
        private Image lockBadge;

        /// <summary>The module this row currently shows.</summary>
        public string MissionId { get; private set; }

        /// <summary>True when this row is the highlighted one.</summary>
        public bool IsSelected { get; private set; }

        /// <summary>
        /// Populates the row. Safe to call repeatedly — the click listener is rebuilt rather than
        /// accumulated.
        /// </summary>
        public void Bind(
            int displayIndex,
            MissionInfo mission,
            MissionLockState lockState,
            CompetencyRating? rating,
            bool isSelected,
            Action<string> onSelected)
        {
            if (mission == null)
            {
                Debug.LogWarning("[ModuleListItemView] Bind called with a null mission. Ignoring.");
                return;
            }

            MissionId = mission.MissionId;
            IsSelected = isSelected;

            bool locked = lockState == MissionLockState.Locked;

            if (indexLabel != null)
            {
                indexLabel.text = $"{displayIndex}.";
            }

            if (titleLabel != null)
            {
                titleLabel.text = mission.Title;
            }

            if (difficultyStars != null)
            {
                difficultyStars.SetRating(mission.DifficultyStars);
            }

            ApplyState(locked, isSelected, rating);

            if (selectButton != null)
            {
                selectButton.interactable = !locked;
                selectButton.onClick.RemoveAllListeners();

                if (!locked)
                {
                    string id = mission.MissionId;
                    selectButton.onClick.AddListener(() => onSelected?.Invoke(id));
                }
            }
        }

        /// <summary>
        /// Populates the row from a <see cref="ModuleInfo"/> (the module level of the popup). Mirrors
        /// the mission overload but shows no difficulty stars, since a module is a group, not a graded
        /// unit. Selecting the row invokes <paramref name="onSelected"/> with the module id.
        /// </summary>
        public void Bind(
            int displayIndex,
            ModuleInfo module,
            MissionLockState lockState,
            CompetencyRating? rating,
            bool isSelected,
            Action<string> onSelected)
        {
            if (module == null)
            {
                Debug.LogWarning("[ModuleListItemView] Bind called with a null module. Ignoring.");
                return;
            }

            MissionId = module.ModuleId;
            IsSelected = isSelected;

            bool locked = lockState == MissionLockState.Locked;

            if (indexLabel != null)
            {
                indexLabel.text = $"{displayIndex}.";
            }

            if (titleLabel != null)
            {
                titleLabel.text = module.Title;
            }

            if (difficultyStars != null)
            {
                difficultyStars.SetRating(0);
            }

            ApplyState(locked, isSelected, rating);

            if (selectButton != null)
            {
                selectButton.interactable = !locked;
                selectButton.onClick.RemoveAllListeners();

                if (!locked)
                {
                    string id = module.ModuleId;
                    selectButton.onClick.AddListener(() => onSelected?.Invoke(id));
                }
            }
        }

        private void ApplyState(bool locked, bool isSelected, CompetencyRating? rating)
        {
            if (style == null)
            {
                return;
            }

            // Row fill: selected rows carry the reference's dim amber wash.
            if (rowFill != null)
            {
                rowFill.color = isSelected ? style.AmberDim : style.PanelFill;
            }

            if (rowBorder != null)
            {
                rowBorder.color = isSelected ? style.Amber : style.PanelBorder;
            }

            Color textColor = locked
                ? style.TextDim
                : isSelected
                    ? style.TextPrimary
                    : style.TextPrimary;

            if (titleLabel != null)
            {
                titleLabel.color = textColor;
            }

            if (indexLabel != null)
            {
                indexLabel.color = locked ? style.TextDim : style.Amber;
            }

            // Lock badge: closed padlock when locked, open when available, amber once passed.
            if (lockIcon != null)
            {
                lockIcon.sprite = locked ? style.LockClosed : style.LockOpen;
                lockIcon.color = locked
                    ? style.TextDim
                    : rating == CompetencyRating.Competent
                        ? style.Success
                        : style.Amber;
            }

            if (lockBadge != null)
            {
                lockBadge.color = isSelected ? style.Amber : style.PanelFillRaised;
            }
        }
    }
}
