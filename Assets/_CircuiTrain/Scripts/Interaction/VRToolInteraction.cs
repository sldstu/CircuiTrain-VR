using System;
using CircuiTrain.FSM;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace CircuiTrain.Interaction
{
    /// <summary>Which training tool the learner currently has selected. Cycled via the NextTool action (R key / XR secondary button).</summary>
    public enum ToolType
    {
        WireTool,
        Screwdriver,
        Multimeter
    }

    /// <summary>UnityEvent carrying a rotation delta in degrees (wrist twist or a stepped Q/E rotation).</summary>
    [Serializable]
    public class ToolRotationEvent : UnityEvent<float> { }

    /// <summary>UnityEvent carrying the newly selected tool after a NextTool action.</summary>
    [Serializable]
    public class ToolChangedEvent : UnityEvent<ToolType> { }

    /// <summary>UnityEvent carrying the new grab state (true = grabbed/holding) after a GrabToggle action.</summary>
    [Serializable]
    public class ToolGrabEvent : UnityEvent<bool> { }

    /// <summary>
    /// Handles controller interactions with electrical tools and components (grabbing, connecting
    /// wires, operating a multimeter or screwdriver). Reads from either a real XR controller or a
    /// <see cref="useDesktopFallback">desktop Mouse/Keyboard fallback mode</see> for testing
    /// without a headset, both built on Unity's Input System so downstream gameplay code (the
    /// events below, and whatever eventually touches CircuitGraph/CircuitStateMachine/PECRuleEngine)
    /// never has to know which input source fired them.
    ///
    /// Note: no XR Interaction Toolkit / OpenXR package is installed yet (see Packages/manifest.json), so the
    /// "XR controller" side below binds generic Input System XR device paths
    /// (<c>&lt;XRController&gt;{LeftHand|RightHand}/...</c>). These resolve to nothing until an XR
    /// provider is added later — that's expected at this stage of the project, not a bug.
    /// </summary>
    public class VRToolInteraction : MonoBehaviour
    {
        [Header("Input Mode")]
        [SerializeField]
        [Tooltip("Enable to test on a desktop/monitor without a VR headset: reads Mouse + Keyboard instead of XR controllers. Safe to flip at runtime.")]
        private bool useDesktopFallback = true;

        [Header("Dependencies (optional — for the desktop debug panel only)")]
        [SerializeField]
        [Tooltip("If assigned, its CurrentState/LastFaultMessage are shown on the desktop debug panel.")]
        private CircuitStateMachine circuitStateMachine;

        [Header("Tuning")]
        [SerializeField]
        [Tooltip("Degrees applied per Q/E press (desktop) — a discrete precision alternative to continuous wrist rotation.")]
        private float rotateStepDegrees = 15f;

        [SerializeField]
        [Tooltip("Degrees of simulated wrist rotation per unit of scroll wheel / XR thumbstick input.")]
        private float wristRotateSensitivity = 4f;

        [Header("Feedback Hooks (fire identically regardless of input source)")]
        [SerializeField]
        [Tooltip("Left Click / XR trigger: activate tool, grip wire, screw.")]
        private UnityEvent onTriggerPress;

        [SerializeField]
        [Tooltip("Right Click / XR grip: grab object.")]
        private UnityEvent onGripPress;

        [SerializeField]
        [Tooltip("Scroll wheel / XR thumbstick: simulated wrist rotation (screwdriver). Degrees delta.")]
        private ToolRotationEvent onWristRotate;

        [SerializeField]
        [Tooltip("Q/E: discrete stepped rotation. Degrees delta (negative = left/CCW, positive = right/CW).")]
        private ToolRotationEvent onRotateStep;

        [SerializeField]
        [Tooltip("F: snap to nearest terminal/snap point. Actual proximity search is implemented by whatever component owns the held object.")]
        private UnityEvent onSnapRequested;

        [SerializeField]
        [Tooltip("R / XR secondary button: switched to the next tool.")]
        private ToolChangedEvent onToolChanged;

        [SerializeField]
        [Tooltip("G: toggled grab/release of a wire. True = now holding.")]
        private ToolGrabEvent onGrabToggle;

        [SerializeField]
        [Tooltip("Space: confirm current action (seat breaker, lock rotation).")]
        private UnityEvent onConfirm;

        [SerializeField]
        [Tooltip("Escape: cancel current action.")]
        private UnityEvent onCancel;

        /// <summary>The tool currently selected. Changed by the NextTool action (R / XR secondary button).</summary>
        public ToolType CurrentTool { get; private set; } = ToolType.WireTool;

        /// <summary>True for as long as the trigger (Left Click / XR trigger) is held down.</summary>
        public bool IsTriggerHeld { get; private set; }

        /// <summary>True for as long as the grip (Right Click / XR grip) is held down.</summary>
        public bool IsGripHeld { get; private set; }

        /// <summary>True after a GrabToggle (G) while still holding; false after the matching release toggle.</summary>
        public bool IsHoldingWire { get; private set; }

        // Two parallel action maps, built entirely in code (no .inputactions asset) so the
        // Left Click/Right Click/Scroll/Q/E/F/R/G/Space/Escape <-> Trigger/Grip/... mapping lives
        // in one place. Only one map is ever enabled at a time, controlled by useDesktopFallback.
        private InputActionMap desktopMap;
        private InputActionMap xrMap;
        private bool activeModeIsDesktop;

        // Cached GUIStyle for the desktop debug panel header (built lazily inside OnGUI).
        private GUIStyle debugPanelHeaderStyle;

        private void Awake()
        {
            BuildDesktopFallbackMap();
            BuildXrControllerMap();
        }

        private void OnEnable()
        {
            ApplyInputMode();
        }

        private void OnDisable()
        {
            desktopMap?.Disable();
            xrMap?.Disable();
        }

        private void OnDestroy()
        {
            desktopMap?.Disable();
            xrMap?.Disable();
            desktopMap?.Dispose();
            xrMap?.Dispose();
        }

        private void Update()
        {
            // Let useDesktopFallback be flipped live in the Inspector (or by test code) without
            // needing to re-enable the component.
            if (useDesktopFallback != activeModeIsDesktop)
            {
                ApplyInputMode();
            }
        }

        /// <summary>Maps Left Click (desktop) / trigger (XR) — activate tool, grip wire, screw.</summary>
        private const string TriggerActionName = "Trigger";

        /// <summary>Maps Right Click (desktop) / grip (XR) — grab object.</summary>
        private const string GripActionName = "Grip";

        /// <summary>Maps Scroll Wheel (desktop) / thumbstick (XR) — simulated wrist rotation.</summary>
        private const string WristRotateActionName = "WristRotate";

        private const string RotateLeftActionName = "RotateLeft";
        private const string RotateRightActionName = "RotateRight";
        private const string SnapActionName = "Snap";
        private const string NextToolActionName = "NextTool";
        private const string GrabToggleActionName = "GrabToggle";
        private const string ConfirmActionName = "Confirm";
        private const string CancelActionName = "Cancel";

        /// <summary>
        /// Desktop fallback mode: Left Click = Trigger, Right Click = Grip, Scroll = wrist
        /// rotation, Q/E = stepped rotation, F = snap, R = next tool, G = grab toggle,
        /// Space = confirm, Escape = cancel.
        /// </summary>
        private void BuildDesktopFallbackMap()
        {
            desktopMap = new InputActionMap("DesktopInputFallback");

            var trigger = desktopMap.AddAction(TriggerActionName, InputActionType.Button, "<Mouse>/leftButton");
            trigger.performed += _ => HandleTriggerPress();
            trigger.canceled += _ => IsTriggerHeld = false;

            var grip = desktopMap.AddAction(GripActionName, InputActionType.Button, "<Mouse>/rightButton");
            grip.performed += _ => HandleGripPress();
            grip.canceled += _ => IsGripHeld = false;

            var wristRotate = desktopMap.AddAction(WristRotateActionName, InputActionType.Value, "<Mouse>/scroll/y");
            wristRotate.performed += ctx => HandleWristRotate(ctx.ReadValue<float>());

            var rotateLeft = desktopMap.AddAction(RotateLeftActionName, InputActionType.Button, "<Keyboard>/q");
            rotateLeft.performed += _ => HandleRotateStep(-rotateStepDegrees);

            var rotateRight = desktopMap.AddAction(RotateRightActionName, InputActionType.Button, "<Keyboard>/e");
            rotateRight.performed += _ => HandleRotateStep(rotateStepDegrees);

            var snap = desktopMap.AddAction(SnapActionName, InputActionType.Button, "<Keyboard>/f");
            snap.performed += _ => HandleSnapRequested();

            var nextTool = desktopMap.AddAction(NextToolActionName, InputActionType.Button, "<Keyboard>/r");
            nextTool.performed += _ => HandleNextTool();

            var grabToggle = desktopMap.AddAction(GrabToggleActionName, InputActionType.Button, "<Keyboard>/g");
            grabToggle.performed += _ => HandleGrabToggle();

            var confirm = desktopMap.AddAction(ConfirmActionName, InputActionType.Button, "<Keyboard>/space");
            confirm.performed += _ => HandleConfirm();

            var cancel = desktopMap.AddAction(CancelActionName, InputActionType.Button, "<Keyboard>/escape");
            cancel.performed += _ => HandleCancel();
        }

        /// <summary>
        /// XR controller mode: dominant (right) hand trigger/grip/thumbstick drive the same
        /// Trigger/Grip/WristRotate actions as the mouse; off-hand (left) buttons cover
        /// GrabToggle/Confirm/Cancel. Discrete Q/E stepped rotation has no XR equivalent — in VR
        /// the learner rotates objects by physically rotating the controller, which is exactly
        /// what WristRotate already carries, so RotateLeft/RotateRight are desktop-only.
        /// </summary>
        private void BuildXrControllerMap()
        {
            xrMap = new InputActionMap("XRController");

            var trigger = xrMap.AddAction(TriggerActionName, InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            trigger.performed += _ => HandleTriggerPress();
            trigger.canceled += _ => IsTriggerHeld = false;

            var grip = xrMap.AddAction(GripActionName, InputActionType.Button, "<XRController>{RightHand}/gripPressed");
            grip.performed += _ => HandleGripPress();
            grip.canceled += _ => IsGripHeld = false;

            var wristRotate = xrMap.AddAction(WristRotateActionName, InputActionType.Value, "<XRController>{RightHand}/primary2DAxis/y");
            wristRotate.performed += ctx => HandleWristRotate(ctx.ReadValue<float>());

            var snap = xrMap.AddAction(SnapActionName, InputActionType.Button, "<XRController>{RightHand}/primary2DAxisClick");
            snap.performed += _ => HandleSnapRequested();

            var nextTool = xrMap.AddAction(NextToolActionName, InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
            nextTool.performed += _ => HandleNextTool();

            var grabToggle = xrMap.AddAction(GrabToggleActionName, InputActionType.Button, "<XRController>{LeftHand}/gripPressed");
            grabToggle.performed += _ => HandleGrabToggle();

            var confirm = xrMap.AddAction(ConfirmActionName, InputActionType.Button, "<XRController>{LeftHand}/primaryButton");
            confirm.performed += _ => HandleConfirm();

            var cancel = xrMap.AddAction(CancelActionName, InputActionType.Button, "<XRController>{LeftHand}/menu");
            cancel.performed += _ => HandleCancel();
        }

        /// <summary>Enables the map matching <see cref="useDesktopFallback"/> and disables the other one.</summary>
        private void ApplyInputMode()
        {
            if (useDesktopFallback)
            {
                xrMap.Disable();
                desktopMap.Enable();
            }
            else
            {
                desktopMap.Disable();
                xrMap.Enable();
            }

            activeModeIsDesktop = useDesktopFallback;
            Debug.Log($"[VRToolInteraction] Input mode: {(useDesktopFallback ? "Desktop Fallback (Mouse/Keyboard)" : "XR Controller")}.");
        }

        // -- Shared handlers -------------------------------------------------------------------
        // Every handler below runs identically no matter which InputActionMap triggered it, so
        // the game logic they drive (CircuitGraph/CircuitStateMachine/PECRuleEngine, once wired
        // up by whichever component ends up owning the grabbed object) is input-source-agnostic.

        private void HandleTriggerPress()
        {
            IsTriggerHeld = true;
            Debug.Log("[VRToolInteraction] Trigger press.");
            onTriggerPress?.Invoke();
        }

        private void HandleGripPress()
        {
            IsGripHeld = true;
            Debug.Log("[VRToolInteraction] Grip press.");
            onGripPress?.Invoke();
        }

        private void HandleWristRotate(float rawAxisValue)
        {
            if (Mathf.Approximately(rawAxisValue, 0f))
            {
                return;
            }

            float degrees = rawAxisValue * wristRotateSensitivity;
            onWristRotate?.Invoke(degrees);
        }

        private void HandleRotateStep(float degrees)
        {
            Debug.Log($"[VRToolInteraction] Rotate step: {degrees}deg.");
            onRotateStep?.Invoke(degrees);
        }

        private void HandleSnapRequested()
        {
            Debug.Log("[VRToolInteraction] Snap requested.");
            onSnapRequested?.Invoke();
        }

        private void HandleNextTool()
        {
            int nextIndex = ((int)CurrentTool + 1) % Enum.GetValues(typeof(ToolType)).Length;
            CurrentTool = (ToolType)nextIndex;

            Debug.Log($"[VRToolInteraction] Tool switched to {CurrentTool}.");
            onToolChanged?.Invoke(CurrentTool);
        }

        private void HandleGrabToggle()
        {
            IsHoldingWire = !IsHoldingWire;

            Debug.Log($"[VRToolInteraction] Grab toggle: {(IsHoldingWire ? "holding" : "released")}.");
            onGrabToggle?.Invoke(IsHoldingWire);
        }

        private void HandleConfirm()
        {
            Debug.Log("[VRToolInteraction] Confirm.");
            onConfirm?.Invoke();
        }

        private void HandleCancel()
        {
            Debug.Log("[VRToolInteraction] Cancel.");
            onCancel?.Invoke();
        }

        // -- Desktop debug panel ----------------------------------------------------------------
        // Visible only in desktop fallback mode, so it never draws over the VR HUD (UIManager's
        // job) in-headset. Read-only — a quick way to confirm the FSM/PEC state while testing
        // without a headset.

        private void OnGUI()
        {
            if (!useDesktopFallback)
            {
                return;
            }

            debugPanelHeaderStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

            GUILayout.BeginArea(new Rect(10f, 10f, 340f, 110f), GUI.skin.box);
            GUILayout.Label("Desktop Fallback Debug", debugPanelHeaderStyle);
            GUILayout.Label($"Tool: {CurrentTool}");

            string circuitState = circuitStateMachine != null
                ? circuitStateMachine.CurrentState.ToString()
                : "No CircuitStateMachine assigned";
            GUILayout.Label($"Circuit State: {circuitState}");

            string lastViolation = circuitStateMachine != null && !string.IsNullOrEmpty(circuitStateMachine.LastFaultMessage)
                ? circuitStateMachine.LastFaultMessage
                : "None";
            GUILayout.Label($"Last Violation: {lastViolation}");
            GUILayout.EndArea();
        }
    }
}
