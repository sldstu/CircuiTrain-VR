using CircuiTrain.Graph;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// One objective line. Shared by the Briefing (which lists objectives before the attempt
    /// starts) and the HUD (which ticks them off during it), so the two cannot drift apart in
    /// wording or ordering.
    /// </summary>
    public class ObjectiveRowView : MonoBehaviour
    {
        [Header("Widgets")]
        [SerializeField]
        private Text indexText;

        [SerializeField]
        private Text descriptionText;

        [SerializeField]
        [Tooltip("Filled when the objective is complete. Hidden entirely when progress is not being shown.")]
        private Image checkbox;

        [SerializeField]
        [Tooltip("Shows the circuit state this objective requires.")]
        private Image stateChip;

        [SerializeField]
        private Text stateChipLabel;

        [SerializeField]
        [Tooltip("Accent bar marking the objective currently being evaluated.")]
        private Image currentMarker;

        [Header("Colors")]
        [SerializeField]
        private Color pendingTextColor = new Color32(0xA3, 0xA6, 0xC2, 0xFF);

        [SerializeField]
        private Color completeTextColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        [SerializeField]
        private Color currentTextColor = Color.white;

        [SerializeField]
        private Color checkboxEmptyColor = new Color32(0x23, 0x25, 0x3F, 0xFF);

        [SerializeField]
        private Color checkboxFilledColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        [SerializeField]
        private Color powerOffChipColor = new Color32(0x4A, 0x4C, 0x66, 0xFF);

        [SerializeField]
        private Color liveSafeChipColor = new Color32(0x1B, 0x8A, 0x4B, 0xFF);

        [SerializeField]
        private Color liveHazardousChipColor = new Color32(0xC0, 0x24, 0x34, 0xFF);

        /// <summary>
        /// Populates the row.
        /// </summary>
        /// <param name="displayIndex">1-based position shown to the learner.</param>
        /// <param name="info">The objective definition.</param>
        /// <param name="isComplete">Whether it has been met. Ignored when <paramref name="showProgress"/> is false.</param>
        /// <param name="isCurrent">Whether it is the objective being evaluated right now.</param>
        /// <param name="showProgress">
        /// False on the Briefing, where no attempt is underway — the checkbox and current-marker
        /// are hidden rather than shown in a misleading empty state.
        /// </param>
        public void Bind(int displayIndex, ObjectiveInfo info, bool isComplete, bool isCurrent, bool showProgress)
        {
            if (info == null)
            {
                Debug.LogWarning("[ObjectiveRowView] Bind called with a null objective. Ignoring.");
                return;
            }

            if (indexText != null)
            {
                indexText.text = displayIndex.ToString("00");
            }

            if (descriptionText != null)
            {
                descriptionText.text = info.Description;
                descriptionText.color = !showProgress
                    ? pendingTextColor
                    : isComplete
                        ? completeTextColor
                        : isCurrent
                            ? currentTextColor
                            : pendingTextColor;
            }

            if (checkbox != null)
            {
                checkbox.gameObject.SetActive(showProgress);
                checkbox.color = isComplete ? checkboxFilledColor : checkboxEmptyColor;
            }

            if (currentMarker != null)
            {
                currentMarker.gameObject.SetActive(showProgress && isCurrent && !isComplete);
            }

            ApplyStateChip(info);
        }

        private void ApplyStateChip(ObjectiveInfo info)
        {
            if (stateChip == null && stateChipLabel == null)
            {
                return;
            }

            string label;
            Color color;

            switch (info.RequiredState)
            {
                case CircuitState.LiveSafe:
                    label = "LIVE SAFE";
                    color = liveSafeChipColor;
                    break;
                case CircuitState.LiveHazardous:
                    label = "LIVE HAZARD";
                    color = liveHazardousChipColor;
                    break;
                case CircuitState.PowerOff:
                default:
                    label = "POWER OFF";
                    color = powerOffChipColor;
                    break;
            }

            if (info.RequirePecCompliance)
            {
                label += " + PEC";
            }

            if (stateChipLabel != null)
            {
                stateChipLabel.text = label;
            }

            if (stateChip != null)
            {
                stateChip.color = color;
            }
        }
    }
}
