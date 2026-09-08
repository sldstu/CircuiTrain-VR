using System;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One clickable location marker on the world map. Purely presentational — the screen resolves
    /// state from the providers and pushes it here.
    /// </summary>
    public class MapNodeView : MonoBehaviour
    {
        /// <summary>How a location reads on the map.</summary>
        public enum NodeState
        {
            /// <summary>No module here is available yet. Dimmed; tapping explains rather than navigates.</summary>
            Locked,

            /// <summary>At least one module here is playable.</summary>
            Available,

            /// <summary>Every module here has been passed.</summary>
            Completed
        }

        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [Header("Widgets")]
        [SerializeField]
        private Button button;

        [SerializeField]
        [Tooltip("Soft radial glow behind the pin. Also the graphic that pulses on the recommended node.")]
        private Image glow;

        [SerializeField]
        [Tooltip("The pin body itself.")]
        private Image pin;

        [SerializeField]
        [Tooltip("Icon drawn inside the pin — a star once the location is completed, a padlock while locked.")]
        private Image pinIcon;

        [SerializeField]
        private Text nameLabel;

        [SerializeField]
        private Image namePlate;

        [SerializeField]
        [Style.OptionalReference("locations with a single module leave this off")]
        [Tooltip("Small 'n / m' counter shown when a location holds more than one module.")]
        private Text moduleCountLabel;

        [Header("Pulse")]
        [SerializeField]
        [Tooltip("Full pulse cycles per second on the recommended node.")]
        private float pulseSpeed = 0.9f;

        [SerializeField]
        [Range(0f, 1f)]
        private float pulseMinAlpha = 0.35f;

        [SerializeField]
        [Range(0f, 1f)]
        private float pulseMaxAlpha = 1f;

        [SerializeField]
        [Tooltip("How much the glow grows at the top of a pulse, as a fraction of its base size.")]
        private float pulseScale = 0.18f;

        private NodeState state = NodeState.Locked;
        private bool isRecommended;
        private Vector3 glowBaseScale = Vector3.one;
        private Action<string> clicked;

        /// <summary>Identifier of the location this node represents.</summary>
        public string LocationId { get; private set; }

        /// <summary>Whether this node is currently locked.</summary>
        public bool IsLocked => state == NodeState.Locked;

        private void Awake()
        {
            if (glow != null)
            {
                glowBaseScale = glow.rectTransform.localScale;
            }

            if (button != null)
            {
                button.onClick.AddListener(HandleClicked);
            }
        }

        private void Update()
        {
            if (glow == null)
            {
                return;
            }

            if (!isRecommended)
            {
                glow.rectTransform.localScale = glowBaseScale;
                return;
            }

            float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;

            Color c = glow.color;
            c.a = Mathf.Lerp(pulseMinAlpha, pulseMaxAlpha, t);
            glow.color = c;

            glow.rectTransform.localScale = glowBaseScale * (1f + (pulseScale * t));
        }

        /// <summary>
        /// Populates the node.
        /// </summary>
        /// <param name="locationId">Identifier passed back on click.</param>
        /// <param name="displayName">Location name shown under the pin.</param>
        /// <param name="nodeState">Locked, available, or completed.</param>
        /// <param name="recommended">True for the location holding the learner's next module.</param>
        /// <param name="completedModules">How many modules here have been passed.</param>
        /// <param name="totalModules">How many modules this location holds.</param>
        /// <param name="onClicked">Raised with <paramref name="locationId"/>. Fires even when locked, so the screen can explain why.</param>
        public void Bind(
            string locationId,
            string displayName,
            NodeState nodeState,
            bool recommended,
            int completedModules,
            int totalModules,
            Action<string> onClicked)
        {
            LocationId = locationId;
            state = nodeState;
            isRecommended = recommended && nodeState != NodeState.Locked;
            clicked = onClicked;

            if (nameLabel != null)
            {
                nameLabel.text = displayName;
            }

            if (moduleCountLabel != null)
            {
                bool showCount = totalModules > 1;
                moduleCountLabel.gameObject.SetActive(showCount);

                if (showCount)
                {
                    moduleCountLabel.text = $"{completedModules}/{totalModules}";
                }
            }

            ApplyState();
        }

        private void ApplyState()
        {
            if (style == null)
            {
                return;
            }

            Color accent;
            Sprite icon;

            switch (state)
            {
                case NodeState.Completed:
                    accent = style.Success;
                    icon = style.StarFilled;
                    break;

                case NodeState.Available:
                    accent = style.Amber;
                    icon = null;
                    break;

                case NodeState.Locked:
                default:
                    accent = style.Muted;
                    icon = style.LockClosed;
                    break;
            }

            if (pin != null)
            {
                pin.color = accent;
            }

            if (glow != null)
            {
                Color g = accent;
                // Locked nodes keep a faint halo so the pin still reads against the dark map,
                // but nowhere near enough to draw the eye.
                g.a = state == NodeState.Locked ? 0.18f : pulseMaxAlpha;
                glow.color = g;
                glow.rectTransform.localScale = glowBaseScale;
            }

            if (pinIcon != null)
            {
                pinIcon.gameObject.SetActive(icon != null);
                pinIcon.sprite = icon;
                pinIcon.color = state == NodeState.Completed ? style.TextOnAmber : style.PanelFill;
            }

            if (nameLabel != null)
            {
                nameLabel.color = state == NodeState.Locked ? style.TextDim : style.TextPrimary;
            }

            if (namePlate != null)
            {
                namePlate.color = state == NodeState.Locked
                    ? new Color(style.PanelFill.r, style.PanelFill.g, style.PanelFill.b, 0.55f)
                    : new Color(style.PanelFill.r, style.PanelFill.g, style.PanelFill.b, 0.85f);
            }

            if (moduleCountLabel != null)
            {
                moduleCountLabel.color = state == NodeState.Locked ? style.TextDim : style.Amber;
            }
        }

        /// <summary>
        /// Always raises the click. A locked node stays clickable on purpose — the brief asks it to
        /// explain itself rather than silently ignore the tap, which a non-interactable Button
        /// could not do.
        /// </summary>
        private void HandleClicked()
        {
            clicked?.Invoke(LocationId);
        }
    }
}
