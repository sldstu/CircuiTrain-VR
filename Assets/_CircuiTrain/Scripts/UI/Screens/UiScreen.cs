using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Base class for every screen in the UI shell. Handles visibility through a
    /// <see cref="CanvasGroup"/> so a hidden screen is fully transparent, non-interactive, and
    /// cannot intercept clicks meant for the visible one.
    ///
    /// <para>
    /// Subclasses read their data from <see cref="Services"/> — never from a mock class directly —
    /// and navigate through <see cref="Flow"/> rather than showing or hiding other screens.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UiScreen : MonoBehaviour
    {
        /// <summary>Which screen this is. Used by <see cref="ScreenFlowController"/> to route to it.</summary>
        public abstract ScreenId Id { get; }

        /// <summary>The shell's data providers. Assigned before <see cref="OnShow"/> is first called.</summary>
        protected UiServices Services { get; private set; }

        /// <summary>The controller that owns screen transitions. Call <c>Flow.GoTo(...)</c> to navigate.</summary>
        protected ScreenFlowController Flow { get; private set; }

        /// <summary>True while this screen is the visible one.</summary>
        public bool IsShown { get; private set; }

        private CanvasGroup canvasGroup;
        private bool isInitialized;

        /// <summary>
        /// Wires the screen to the shell. Called once by <see cref="ScreenFlowController"/> during
        /// its Awake, before any screen is shown.
        /// </summary>
        internal void Initialize(UiServices services, ScreenFlowController flow)
        {
            if (isInitialized)
            {
                return;
            }

            Services = services;
            Flow = flow;
            EnsureCanvasGroup();
            // A screen's centred panel (briefing, results) stays inside the screen when the text size makes it bigger.
            if (transform.Find("Panel") is RectTransform panel && panel.anchorMin == panel.anchorMax)
            {
                Style.FitToCanvas.On(panel, 12);
            }

            OnInitialize();
            isInitialized = true;
        }

        /// <summary>Makes the screen visible and interactive, then hands <paramref name="context"/> to <see cref="OnShow"/>.</summary>
        internal void Show(ScreenContext context)
        {
            EnsureCanvasGroup();

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            IsShown = true;

            OnShow(context);
        }

        /// <summary>Hides the screen and stops it receiving input.</summary>
        internal void Hide()
        {
            EnsureCanvasGroup();

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            if (IsShown)
            {
                IsShown = false;
                OnHide();
            }
        }

        /// <summary>
        /// One-time setup: cache child references and add button listeners here. Runs before the
        /// first <see cref="OnShow"/>, and only once.
        /// </summary>
        protected virtual void OnInitialize() { }

        /// <summary>
        /// Called each time the screen becomes visible. Refresh all displayed data here rather
        /// than in <see cref="OnInitialize"/> — provider data changes between visits.
        /// </summary>
        protected virtual void OnShow(ScreenContext context) { }

        /// <summary>Called each time the screen is hidden. Unsubscribe from provider events here.</summary>
        protected virtual void OnHide() { }

        /// <summary>
        /// The button a controller lands on when it starts steering this screen. The first usable
        /// one by default; screens with an obvious next step return that instead.
        /// </summary>
        public virtual UnityEngine.UI.Selectable DefaultSelection
        {
            get
            {
                foreach (var selectable in GetComponentsInChildren<UnityEngine.UI.Selectable>())
                {
                    if (selectable.IsInteractable() && selectable.gameObject.activeInHierarchy && !(selectable is UnityEngine.UI.InputField))
                    {
                        return selectable;
                    }
                }

                return null;
            }
        }

        /// <summary>B on a controller: go back one screen. Screens without a way back ignore it.</summary>
        public virtual void OnPadBack() { }

        /// <summary>Convenience accessor for the mission catalog. Null if the provider failed to resolve.</summary>
        protected IMissionDataProvider Missions => Services != null ? Services.Missions : null;

        /// <summary>Convenience accessor for learner progress. Null if the provider failed to resolve.</summary>
        protected IPlayerProgressProvider Progress => Services != null ? Services.Progress : null;

        /// <summary>Convenience accessor for live session state. Null if the provider failed to resolve.</summary>
        protected ISessionStateProvider Session => Services != null ? Services.Session : null;

        private void EnsureCanvasGroup()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }
        }
    }
}
