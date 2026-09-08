using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// A placeholder screen with a title, body copy, and a Back button. Used for Options and
    /// Credits, which the Main Menu has to navigate to but which are not part of this pass's six
    /// screens — a stub beats leaving two dead buttons on the entry screen.
    ///
    /// <para>
    /// Its <see cref="Id"/> is serialized rather than hard-coded so one class covers both screens.
    /// Replace it with a real implementation when either gets actual content.
    /// </para>
    /// </summary>
    public class StubScreen : UiScreen
    {
        [Header("Identity")]
        [SerializeField]
        [Tooltip("Which screen this stub stands in for.")]
        private ScreenId screenId = ScreenId.Options;

        [SerializeField]
        [Tooltip("Where the Back button returns to.")]
        private ScreenId backTarget = ScreenId.Dashboard;

        [Header("Widgets")]
        [SerializeField]
        private Button backButton;

        /// <inheritdoc />
        public override ScreenId Id => screenId;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            if (backButton == null)
            {
                Debug.LogWarning($"[StubScreen] '{screenId}' has no Back button assigned — it will be a dead end.");
                return;
            }

            backButton.onClick.AddListener(OnBackPressed);
        }

        /// <summary>Back button — returns to <see cref="backTarget"/>.</summary>
        public void OnBackPressed()
        {
            Debug.Log($"[StubScreen] Back pressed on '{screenId}'.");
            Flow.GoTo(backTarget);
        }
    }
}
