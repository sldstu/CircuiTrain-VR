using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One labelled input on the Login / Register screen, owning the three looks the reference
    /// design gives a field:
    ///
    /// <list type="bullet">
    ///   <item><description><b>rest</b> — <c>--border</c> outline, <c>--text-faint</c> icon.</description></item>
    ///   <item><description>
    ///     <b>:focus-within</b> — <c>--accent</c> outline, accent icon, and the 3px
    ///     <c>--focus-ring</c> glow. uGUI has no focus-within selector, so the field polls its own
    ///     input rather than each screen tracking which field is active.
    ///   </description></item>
    ///   <item><description>
    ///     <b>.has-error</b> — <c>--danger</c> outline with the message revealed underneath.
    ///     Revealing it activates a real layout child, so the panel grows exactly as the CSS one
    ///     does instead of the message overlapping whatever sits below.
    ///   </description></item>
    /// </list>
    /// </summary>
    public class AccessFieldView : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField]
        [Tooltip("The input itself.")]
        private InputField input;

        [SerializeField]
        [Tooltip("The 1px outline around the input well.")]
        private Image border;

        [SerializeField]
        [Tooltip("The soft ring drawn outside the well while it holds focus.")]
        private Image focusRing;

        [SerializeField]
        [Tooltip("Optional glyph in the well's left gutter. Register's name fields have none.")]
        private Image icon;

        [SerializeField]
        [Tooltip("The message row under the well, shown only while this field is rejected.")]
        private GameObject errorRow;

        [Header("Colours")]
        [SerializeField]
        private Color restColor = new Color32(0x2A, 0x35, 0x50, 0xFF);

        [SerializeField]
        private Color accentColor = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        [SerializeField]
        private Color dangerColor = new Color32(0xE6, 0x39, 0x46, 0xFF);

        [SerializeField]
        private Color iconRestColor = new Color32(0x54, 0x5C, 0x74, 0xFF);

        private bool hasError;
        private bool wasFocused;

        /// <summary>What the learner has typed, trimmed of surrounding whitespace.</summary>
        public string Value => input != null ? input.text.Trim() : string.Empty;

        /// <summary>What the learner has typed, exactly. Passwords are compared untrimmed.</summary>
        public string RawValue => input != null ? input.text : string.Empty;

        /// <summary>The input, for the screen to prefill or clear.</summary>
        public InputField Input => input;

        private void Awake()
        {
            Apply();
        }

        private void Update()
        {
            bool focused = input != null && input.isFocused;
            if (focused == wasFocused)
            {
                return;
            }

            wasFocused = focused;
            Apply();
        }

        /// <summary>Marks the field rejected, or clears the rejection.</summary>
        public void SetError(bool on)
        {
            if (hasError == on)
            {
                return;
            }

            hasError = on;
            Apply();
        }

        /// <summary>Empties the field and clears any rejection — the reference's <c>form.reset()</c>.</summary>
        public void ResetField()
        {
            if (input != null)
            {
                input.text = string.Empty;
            }

            SetError(false);
        }

        /// <summary>Fills the field without marking it as user input.</summary>
        public void SetValue(string value)
        {
            if (input != null)
            {
                input.text = value ?? string.Empty;
            }
        }

        private void Apply()
        {
            // Error wins over focus: a rejected field stays red while the learner fixes it.
            Color outline = hasError ? dangerColor : wasFocused ? accentColor : restColor;

            if (border != null)
            {
                border.color = outline;
            }

            if (icon != null)
            {
                icon.color = wasFocused && !hasError ? accentColor : iconRestColor;
            }

            if (focusRing != null)
            {
                focusRing.enabled = wasFocused && !hasError;
            }

            if (errorRow != null && errorRow.activeSelf != hasError)
            {
                errorRow.SetActive(hasError);
            }
        }
    }
}
