using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// Small circular numbered badge, matching the step markers running down the reference's
    /// detailed game-flow column. Used for ordered lists and objective indices.
    /// </summary>
    public class StepBadgeView : MonoBehaviour
    {
        /// <summary>How a step reads at a glance.</summary>
        public enum BadgeState
        {
            /// <summary>Not reached yet — outlined, muted.</summary>
            Pending,

            /// <summary>Currently in progress — outlined in the accent colour.</summary>
            Active,

            /// <summary>Finished — solid fill.</summary>
            Done
        }

        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [SerializeField]
        [Tooltip("Use the purple accent instead of amber, matching the reference's flow-step badges.")]
        private bool usePurpleAccent = true;

        [Header("Widgets")]
        [SerializeField]
        [Tooltip("The ring or filled disc behind the number.")]
        private Image badge;

        [SerializeField]
        private Text numberLabel;

        private BadgeState state = BadgeState.Pending;

        /// <summary>Sets the badge number and its state.</summary>
        public void SetStep(int number, BadgeState badgeState)
        {
            state = badgeState;

            if (numberLabel != null)
            {
                numberLabel.text = number.ToString();
            }

            Refresh();
        }

        private void Awake()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (style == null || badge == null)
            {
                return;
            }

            Color accent = usePurpleAccent ? style.Purple : style.Amber;

            switch (state)
            {
                case BadgeState.Done:
                    badge.sprite = style.Circle;
                    badge.color = accent;
                    SetLabelColor(style.TextOnAmber);
                    break;

                case BadgeState.Active:
                    badge.sprite = style.CircleRing;
                    badge.color = accent;
                    SetLabelColor(style.TextPrimary);
                    break;

                case BadgeState.Pending:
                default:
                    badge.sprite = style.CircleRing;
                    badge.color = style.Muted;
                    SetLabelColor(style.TextMuted);
                    break;
            }
        }

        private void SetLabelColor(Color color)
        {
            if (numberLabel != null)
            {
                numberLabel.color = color;
            }
        }
    }
}
