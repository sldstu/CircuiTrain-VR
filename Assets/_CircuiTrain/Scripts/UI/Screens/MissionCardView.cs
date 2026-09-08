using System;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// One training-module card on the Mission Select grid. Instantiated from a prefab once per
    /// module and bound to data — it holds no catalog knowledge of its own and never reads a
    /// provider directly, so the same prefab serves mock and real data unchanged.
    /// </summary>
    public class MissionCardView : MonoBehaviour
    {
        [Header("Widgets")]
        [SerializeField]
        private Button selectButton;

        [SerializeField]
        private Image cardBackground;

        [SerializeField]
        private Text titleText;

        [SerializeField]
        private Text competencyText;

        [SerializeField]
        [Tooltip("Five icons showing the module's authored difficulty rating.")]
        private Image[] difficultyStars;

        [SerializeField]
        [Tooltip("Three icons showing the learner's best star rating on this module.")]
        private Image[] earnedStars;

        [Header("Status Pill")]
        [SerializeField]
        private Image statusPill;

        [SerializeField]
        private Text statusLabel;

        [Header("Lock Overlay")]
        [SerializeField]
        private GameObject lockOverlay;

        [SerializeField]
        private Text lockRequirementText;

        [Header("Colors")]
        [SerializeField]
        private Color unlockedCardColor = new Color32(0x15, 0x17, 0x2B, 0xFF);

        [SerializeField]
        private Color lockedCardColor = new Color32(0x0D, 0x0E, 0x1C, 0xFF);

        [SerializeField]
        private Color starFilledColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [SerializeField]
        private Color starEmptyColor = new Color32(0x2A, 0x2C, 0x48, 0xFF);

        [SerializeField]
        private Color newStatusColor = new Color32(0x7B, 0x2F, 0xBE, 0xFF);

        [SerializeField]
        private Color competentStatusColor = new Color32(0x1B, 0x8A, 0x4B, 0xFF);

        [SerializeField]
        private Color notYetCompetentStatusColor = new Color32(0x9A, 0x6B, 0x00, 0xFF);

        [SerializeField]
        private Color lockedStatusColor = new Color32(0x33, 0x35, 0x4E, 0xFF);

        /// <summary>The module this card is currently showing, or null before the first bind.</summary>
        public string MissionId { get; private set; }

        /// <summary>
        /// Populates the card from catalog and progress data. Safe to call repeatedly on a reused
        /// card — the click listener is rebuilt each time rather than accumulating.
        /// </summary>
        /// <param name="mission">The module to display.</param>
        /// <param name="lockState">Whether it is locked, available, or already passed.</param>
        /// <param name="earnedStarCount">Best star rating the learner has earned, 0-3.</param>
        /// <param name="rating">Best recorded rating, or null if never attempted.</param>
        /// <param name="unlockRequirement">Text explaining why it is locked, or null.</param>
        /// <param name="onSelected">Raised with the mission id when an unlocked card is clicked.</param>
        public void Bind(
            MissionInfo mission,
            MissionLockState lockState,
            int earnedStarCount,
            CompetencyRating? rating,
            string unlockRequirement,
            Action<string> onSelected)
        {
            if (mission == null)
            {
                Debug.LogWarning("[MissionCardView] Bind called with a null mission. Ignoring.");
                return;
            }

            MissionId = mission.MissionId;

            if (titleText != null)
            {
                titleText.text = mission.Title;
            }

            if (competencyText != null)
            {
                competencyText.text = mission.CompetencyUnit;
            }

            TintStars(difficultyStars, mission.DifficultyStars);
            TintStars(earnedStars, earnedStarCount);

            bool isLocked = lockState == MissionLockState.Locked;

            if (cardBackground != null)
            {
                cardBackground.color = isLocked ? lockedCardColor : unlockedCardColor;
            }

            if (lockOverlay != null)
            {
                lockOverlay.SetActive(isLocked);
            }

            if (lockRequirementText != null)
            {
                lockRequirementText.text = unlockRequirement ?? string.Empty;
            }

            ApplyStatusPill(lockState, rating);

            if (selectButton != null)
            {
                selectButton.interactable = !isLocked;
                selectButton.onClick.RemoveAllListeners();

                if (!isLocked)
                {
                    string id = mission.MissionId;
                    selectButton.onClick.AddListener(() => onSelected?.Invoke(id));
                }
            }
        }

        private void ApplyStatusPill(MissionLockState lockState, CompetencyRating? rating)
        {
            string label;
            Color color;

            if (lockState == MissionLockState.Locked)
            {
                label = "LOCKED";
                color = lockedStatusColor;
            }
            else if (lockState == MissionLockState.Completed || rating == CompetencyRating.Competent)
            {
                label = "COMPETENT";
                color = competentStatusColor;
            }
            else if (rating == CompetencyRating.NotYetCompetent)
            {
                label = "NOT YET COMPETENT";
                color = notYetCompetentStatusColor;
            }
            else
            {
                label = "NEW";
                color = newStatusColor;
            }

            if (statusLabel != null)
            {
                statusLabel.text = label;
            }

            if (statusPill != null)
            {
                statusPill.color = color;
            }
        }

        private void TintStars(Image[] stars, int filledCount)
        {
            if (stars == null)
            {
                return;
            }

            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null)
                {
                    continue;
                }

                stars[i].color = i < filledCount ? starFilledColor : starEmptyColor;
            }
        }
    }
}
