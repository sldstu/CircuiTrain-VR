using System.Collections;
using System.Collections.Generic;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CircuiTrain.UI
{
    /// <summary>Identifies one screen in the UI shell.</summary>
    public enum ScreenId
    {
        MainMenu,
        MissionSelect,
        Briefing,
        Hud,
        Complete,
        Failed,
        Options,
        Credits,

        // Appended rather than inserted next to MainMenu on purpose: ScreenId is serialized as an
        // int (StubScreen.screenId, ScreenFlowController.initialScreen), so renumbering the
        // existing members would silently repoint every screen already saved in Main.unity.
        Hub,

        // The Hub sidebar's HANDBOOK entry needs somewhere to go. It is a StubScreen for now, the
        // same as Options and Credits — a stub is honest ("not built yet"), a button that does
        // nothing is not.
        Handbook,

        // The entry screen in front of the Main Menu: register a local profile, or continue as
        // the one already on the device. Appended for the same reason as Hub above — ScreenId is
        // serialized as an int, so inserting it next to MainMenu would repoint every screen
        // already saved in Main.unity.
        Login,

        // The Main Menu rebuilt as a dashboard, to main_menu_reference.html. It replaces what
        // MainMenu does rather than sitting next to it, but the two exist side by side until the
        // new one has been compared against the old, so this is a new id and not a reuse of
        // MainMenu's.
        Dashboard,

        // Append to preserve all existing serialized screen identifiers.
        Training
    }

    /// <summary>
    /// Data carried into a screen when it is shown. Deliberately small: the mission result is read
    /// from <see cref="ISessionStateProvider.Result"/> rather than passed through here, so a
    /// re-shown result screen cannot render stale data.
    /// </summary>
    public readonly struct ScreenContext
    {
        /// <summary>The mission the target screen should display, or null when it needs none.</summary>
        public readonly string MissionId;

        /// <summary>
        /// The map location the target screen should return to, or null when it needs none.
        /// Set when navigating back from Briefing so Mission Select can reopen the module popup
        /// the player picked this mission from, instead of dropping them back on the bare map.
        /// </summary>
        public readonly string LocationId;

        private ScreenContext(string missionId, string locationId)
        {
            MissionId = missionId;
            LocationId = locationId;
        }

        /// <summary>Context for a screen that needs no mission.</summary>
        public static ScreenContext None => new ScreenContext(null, null);

        /// <summary>
        /// Context targeting a specific mission. <paramref name="locationId"/> is optional — pass
        /// it when the mission was reached from a map location's popup, so Briefing can hand it
        /// back to Mission Select on Back.
        /// </summary>
        public static ScreenContext ForMission(string missionId, string locationId = null) =>
            new ScreenContext(missionId, locationId);

        /// <summary>Context telling Mission Select to reopen a specific location's module popup.</summary>
        public static ScreenContext ForLocation(string locationId) => new ScreenContext(null, locationId);
    }

    /// <summary>
    /// Owns every screen transition in the UI shell. Screens never show or hide each other — they
    /// call <see cref="GoTo"/>, and this controller handles the cross-fade, the hide/show pair, and
    /// the <see cref="ScreenContext"/> handover.
    ///
    /// It also listens to <see cref="ISessionStateProvider.OnSessionEnded"/> and routes to the
    /// Results or Failed screen automatically, so no screen has to know how a session terminates.
    /// </summary>
    public class ScreenFlowController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Provides the three data providers to every screen. Required.")]
        private UiServices services;

        [Header("Screens")]
        [SerializeField]
        [Tooltip("Every screen in the shell. Leave empty to auto-discover UiScreen components in children at Awake.")]
        private List<UiScreen> screens = new List<UiScreen>();

        [SerializeField]
        [Tooltip("Screen shown when the shell starts.")]
        private ScreenId initialScreen = ScreenId.Login;

        [Header("Transition")]
        [SerializeField]
        [Tooltip("Optional full-screen black overlay used to cross-fade between screens. Transitions are instant if unassigned.")]
        private CanvasGroup fadeOverlay;

        [SerializeField]
        [Tooltip("Seconds for each half of the cross-fade (out, then in).")]
        private float fadeSeconds = 0.15f;

        /// <summary>The screen currently shown, or null before the first transition.</summary>
        public UiScreen CurrentScreen { get; private set; }

        /// <summary>Id of the screen currently shown.</summary>
        public ScreenId CurrentScreenId => CurrentScreen != null ? CurrentScreen.Id : initialScreen;
        public bool IsTransitioning => activeTransition != null;

        private readonly Dictionary<ScreenId, UiScreen> screensById = new Dictionary<ScreenId, UiScreen>();
        private ISessionStateProvider session;
        private Coroutine activeTransition;
        private bool isSubscribed;

        private void Awake()
        {
            if (services == null)
            {
                Debug.LogError("[ScreenFlowController] No UiServices assigned — the shell cannot start.");
                return;
            }

            if (screens.Count == 0)
            {
                screens.AddRange(GetComponentsInChildren<UiScreen>(true));
                Debug.Log($"[ScreenFlowController] Auto-discovered {screens.Count} screen(s) in children.");
            }

            BuildScreenLookup();
        }

        private void OnEnable()
        {
            SubscribeToSession();
        }

        private void OnDisable()
        {
            UnsubscribeFromSession();
        }

        private void Start()
        {
            // The pause menu's settings, now that the sound director exists.
            CircuiTrain.Training.GameSettings.Apply();

            // Retry here as well as in OnEnable: UiServices resolves its providers in Awake, and
            // Unity does not guarantee that ran before this component's OnEnable. SubscribeToSession
            // is idempotent, so the second call is a no-op when the first succeeded.
            SubscribeToSession();

            // Hide everything first so a screen left visible in the saved scene can't linger.
            foreach (var screen in screens)
            {
                if (screen != null)
                {
                    screen.Hide();
                }
            }

            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
            }

            if (CircuiTrain.Flow.GameFlow.HasResult)
            {
                string returnLoc = CircuiTrain.Flow.GameFlow.ReturnLocationId;
                CircuiTrain.Flow.GameFlow.ClearResult();
                if (!string.IsNullOrEmpty(returnLoc))
                {
                    GoToImmediate(ScreenId.MissionSelect, ScreenContext.ForLocation(returnLoc));
                    return;
                }
            }

            GoToImmediate(initialScreen, ScreenContext.None);
        }

        /// <summary>
        /// Transitions to <paramref name="target"/>, cross-fading if a fade overlay is assigned.
        /// Ignored if a transition is already running, so double-clicking a button cannot queue
        /// two navigations.
        /// </summary>
        public void GoTo(ScreenId target, ScreenContext context)
        {
            if (activeTransition != null)
            {
                Debug.Log($"[ScreenFlowController] Ignoring GoTo({target}) — a transition is already running.");
                return;
            }

            if (!screensById.ContainsKey(target))
            {
                Debug.LogWarning($"[ScreenFlowController] No screen registered for '{target}'. Staying on '{CurrentScreenId}'.");
                return;
            }

            if (fadeOverlay == null || fadeSeconds <= 0f)
            {
                GoToImmediate(target, context);
                return;
            }

            activeTransition = StartCoroutine(TransitionTo(target, context));
        }

        /// <summary>Transitions to <paramref name="target"/> with no mission context.</summary>
        public void GoTo(ScreenId target)
        {
            GoTo(target, ScreenContext.None);
        }

        /// <summary>
        /// Controller play in the menus: as soon as the stick or a button is used, the screen's
        /// main button is selected so the stick and A work, and B goes back. The map and the
        /// workshop steer themselves; the login is typed on the phone's keyboard.
        /// </summary>
        private void Update()
        {
            PadInput.Poll();
            // The VR setup card steers itself and sits over whichever screen opened it.
            if (CurrentScreen == null || activeTransition != null || EventSystem.current == null || VrSetupPanel.IsOpen)
            {
                return;
            }

            var id = CurrentScreen.Id;
            if (id == ScreenId.MissionSelect || id == ScreenId.Training || id == ScreenId.Login)
            {
                return;
            }

            if (PadInput.Back())
            {
                CurrentScreen.OnPadBack();
                return;
            }

            if (!PadInput.Active)
            {
                return;
            }

            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(CurrentScreen.transform))
            {
                return;
            }

            var target = CurrentScreen.DefaultSelection;
            if (target != null)
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }
        }

        private void GoToImmediate(ScreenId target, ScreenContext context)
        {
            if (!screensById.TryGetValue(target, out UiScreen next) || next == null)
            {
                Debug.LogWarning($"[ScreenFlowController] No screen registered for '{target}'.");
                return;
            }

            if (CurrentScreen != null)
            {
                CurrentScreen.Hide();
            }

            CurrentScreen = next;
            next.Show(context);

            Debug.Log($"[ScreenFlowController] Now showing '{target}'" +
                      (string.IsNullOrEmpty(context.MissionId) ? "." : $" for mission '{context.MissionId}'."));
        }

        private IEnumerator TransitionTo(ScreenId target, ScreenContext context)
        {
            fadeOverlay.blocksRaycasts = true;

            yield return FadeOverlay(0f, 1f);

            GoToImmediate(target, context);

            yield return FadeOverlay(1f, 0f);

            fadeOverlay.blocksRaycasts = false;
            activeTransition = null;
        }

        private IEnumerator FadeOverlay(float from, float to)
        {
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }

            fadeOverlay.alpha = to;
        }

        private void BuildScreenLookup()
        {
            screensById.Clear();

            foreach (var screen in screens)
            {
                if (screen == null)
                {
                    continue;
                }

                if (screensById.ContainsKey(screen.Id))
                {
                    Debug.LogWarning($"[ScreenFlowController] Duplicate screen registered for '{screen.Id}' on '{screen.name}'. Keeping the first.");
                    continue;
                }

                screensById.Add(screen.Id, screen);
                screen.Initialize(services, this);
            }

            Debug.Log($"[ScreenFlowController] Registered {screensById.Count} screen(s).");
        }

        private void SubscribeToSession()
        {
            if (isSubscribed || services == null)
            {
                return;
            }

            session = services.Session;
            if (session == null)
            {
                return;
            }

            session.OnSessionEnded += HandleSessionEnded;
            isSubscribed = true;
        }

        private void UnsubscribeFromSession()
        {
            if (!isSubscribed || session == null)
            {
                return;
            }

            session.OnSessionEnded -= HandleSessionEnded;
            isSubscribed = false;
        }

        /// <summary>
        /// Routes to the Results or Failed screen when a session terminates. Keeping this here
        /// rather than on the HUD means the HUD does not have to know what ends a mission.
        /// </summary>
        private void HandleSessionEnded(MissionResultInfo result)
        {
            // The durable workflow owns pending saves and reflective result disclosure.
            // Legacy result screens must not replace that saved-evidence view.
            if (services != null && services.Training != null)
                return;
            if (result == null)
            {
                Debug.LogWarning("[ScreenFlowController] Session ended with a null result. Returning to Mission Select.");
                GoTo(ScreenId.MissionSelect);
                return;
            }

            ScreenId target = result.Rating == CompetencyRating.Competent ? ScreenId.Complete : ScreenId.Failed;

            Debug.Log($"[ScreenFlowController] Session ended — rating {result.Rating}. Routing to '{target}'.");
            GoTo(target, ScreenContext.ForMission(result.MissionId));
        }
    }
}
