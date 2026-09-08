using System;
using System.Collections;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CircuiTrain.UI
{
    /// <summary>
    /// Manages the in-VR HUD, menus, and feedback overlays (e.g. safety warnings, PEC violation
    /// callouts, mission progress) shown to the learner during training.
    ///
    /// Subscribes to <see cref="CircuitStateMachine.OnStateChanged"/> to keep the circuit state
    /// indicator and debug panel in sync automatically. Other HUD elements (tool, progress,
    /// competency unit, timer, score, violation alert, mission complete) are driven by explicit
    /// public method calls from whichever gameplay system owns that data (VRToolInteraction,
    /// MissionManager, PECRuleEngine, etc.) — matching this project's existing pattern of loosely
    /// coupled MonoBehaviours communicating via events/method calls rather than direct references.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("The FSM this HUD listens to for circuit state changes. Also used to read the live node count for the debug panel.")]
        private CircuitStateMachine circuitStateMachine;

        [Header("HUD - Circuit State Indicator")]
        [SerializeField]
        private Image circuitStateIndicator;

        [SerializeField]
        private Text circuitStateLabel;

        [SerializeField]
        private Color powerOffColor = Color.gray;

        [SerializeField]
        private Color liveSafeColor = Color.green;

        [SerializeField]
        private Color liveHazardousColor = Color.red;

        [Header("HUD - Current Tool")]
        [SerializeField]
        private Text currentToolLabel;

        [Header("HUD - Mission Progress")]
        [SerializeField]
        [Tooltip("Slider range is set to 0-100 at startup; UpdateProgress() drives its value directly.")]
        private Slider missionProgressBar;

        [SerializeField]
        private Text missionProgressLabel;

        [Header("HUD - Competency Unit")]
        [SerializeField]
        private Text competencyUnitLabel;

        [Header("HUD - Timer")]
        [SerializeField]
        private Text timerLabel;

        [Header("HUD - Score")]
        [SerializeField]
        private Text scoreLabel;

        [Header("Violation Alert Panel")]
        [SerializeField]
        private GameObject violationAlertPanel;

        [SerializeField]
        private Text violationTypeLabel;

        [SerializeField]
        private Text violationDescriptionLabel;

        [SerializeField]
        private Text violationRuleNumberLabel;

        [SerializeField]
        private Text violationSeverityLabel;

        [SerializeField]
        [Tooltip("Image whose alpha is animated to pulse red while a violation alert is shown.")]
        private Image violationBorder;

        [SerializeField]
        private Button violationDismissButton;

        [SerializeField]
        [Tooltip("Seconds a violation alert stays up before auto-dismissing if the learner doesn't dismiss it first.")]
        private float violationAutoDismissSeconds = 5f;

        [SerializeField]
        [Tooltip("Full pulse cycles per second for the violation border animation.")]
        private float violationPulseSpeed = 2f;

        [SerializeField]
        [Range(0f, 1f)]
        private float violationPulseMinAlpha = 0.3f;

        [SerializeField]
        [Range(0f, 1f)]
        private float violationPulseMaxAlpha = 1f;

        [SerializeField]
        private Color warningSeverityColor = new Color(1f, 0.85f, 0.2f);

        [SerializeField]
        private Color majorSeverityColor = new Color(1f, 0.55f, 0f);

        [SerializeField]
        private Color criticalSeverityColor = Color.red;

        [Header("Mission Complete Panel")]
        [SerializeField]
        private GameObject missionCompletePanel;

        [SerializeField]
        private Text missionCompleteScoreLabel;

        [SerializeField]
        private Text missionCompleteTimeLabel;

        [SerializeField]
        private Text missionCompleteViolationsLabel;

        [SerializeField]
        private Button continueButton;

        [SerializeField]
        private Button retryButton;

        [SerializeField]
        [Tooltip("Raised when the Continue button is pressed, for scene-specific navigation to the next mission.")]
        private UnityEvent onContinueRequested;

        [SerializeField]
        [Tooltip("Raised when the Retry button is pressed, for scene-specific mission reset/reload.")]
        private UnityEvent onRetryRequested;

        [Header("Debug Panel")]
        [SerializeField]
        [Tooltip("Mirrors VRToolInteraction.useDesktopFallback — set true when testing on a desktop/monitor without a VR headset. Safe to flip at runtime.")]
        private bool useDesktopFallback = true;

        [SerializeField]
        private GameObject debugPanel;

        [SerializeField]
        private Text debugCircuitStateLabel;

        [SerializeField]
        private Text debugLastViolationLabel;

        [SerializeField]
        private Text debugCurrentToolLabel;

        [SerializeField]
        private Text debugNodeCountLabel;

        private string currentToolName = "None";
        private PECViolation lastViolation;
        private Coroutine violationPulseCoroutine;
        private Coroutine violationAutoDismissCoroutine;
        private bool isSubscribedToFsm;
        private bool debugPanelVisible;

        private void Awake()
        {
            if (circuitStateMachine == null)
            {
                Debug.LogWarning("[UIManager] No CircuitStateMachine assigned — the circuit state indicator and debug panel will not update.");
            }
        }

        private void OnEnable()
        {
            SubscribeToFsm();
        }

        private void OnDisable()
        {
            UnsubscribeFromFsm();
        }

        private void Start()
        {
            InitializeHud();
        }

        private void Update()
        {
            if (debugPanel == null)
            {
                return;
            }

            if (useDesktopFallback != debugPanelVisible)
            {
                debugPanel.SetActive(useDesktopFallback);
                debugPanelVisible = useDesktopFallback;
            }

            if (useDesktopFallback)
            {
                RefreshDebugPanel();
            }
        }

        /// <summary>
        /// Shows the Violation Alert Panel for a specific PEC rule violation: type, description,
        /// rule number, and severity, with a pulsing red border. Auto-dismisses after
        /// <see cref="violationAutoDismissSeconds"/> unless dismissed earlier via the Dismiss
        /// button or <see cref="DismissViolationAlert"/>. Call this from whatever system detects
        /// the violation (e.g. PECRuleEngine.RunAllChecks() results) when the circuit goes
        /// LiveHazardous.
        /// </summary>
        public void ShowViolationAlert(PECViolation violation)
        {
            if (violation == null)
            {
                Debug.LogWarning("[UIManager] ShowViolationAlert called with a null violation. Ignoring.");
                return;
            }

            lastViolation = violation;

            if (violationTypeLabel != null)
            {
                violationTypeLabel.text = violation.ViolationType.ToString();
            }

            if (violationDescriptionLabel != null)
            {
                violationDescriptionLabel.text = string.IsNullOrEmpty(violation.Details)
                    ? violation.RuleDescription
                    : $"{violation.RuleDescription}\n{violation.Details}";
            }

            if (violationRuleNumberLabel != null)
            {
                violationRuleNumberLabel.text = $"PEC Rule {violation.RuleNumber:00}";
            }

            if (violationSeverityLabel != null)
            {
                violationSeverityLabel.text = violation.Severity.ToString();
                violationSeverityLabel.color = GetSeverityColor(violation.Severity);
            }

            if (violationAlertPanel != null)
            {
                violationAlertPanel.SetActive(true);
            }

            RestartViolationCoroutines();

            Debug.LogWarning($"[UIManager] Violation alert shown: {violation}");
        }

        /// <summary>Hides the Violation Alert Panel and stops its pulse/auto-dismiss coroutines. Wired to the panel's Dismiss button.</summary>
        public void DismissViolationAlert()
        {
            if (violationAlertPanel != null)
            {
                violationAlertPanel.SetActive(false);
            }

            StopViolationCoroutines();

            Debug.Log("[UIManager] Violation alert dismissed.");
        }

        /// <summary>
        /// Shows the Mission Complete Panel with the final score, time taken, and violations
        /// committed, and dismisses any lingering violation alert from the run.
        /// </summary>
        public void ShowMissionComplete(int score, float time, int violations)
        {
            if (missionCompleteScoreLabel != null)
            {
                missionCompleteScoreLabel.text = $"Score: {score}";
            }

            if (missionCompleteTimeLabel != null)
            {
                missionCompleteTimeLabel.text = $"Time: {FormatTime(time)}";
            }

            if (missionCompleteViolationsLabel != null)
            {
                missionCompleteViolationsLabel.text = $"Violations: {violations}";
            }

            if (missionCompletePanel != null)
            {
                missionCompletePanel.SetActive(true);
            }

            DismissViolationAlert();

            Debug.Log($"[UIManager] Mission complete panel shown — score {score}, time {FormatTime(time)}, violations {violations}.");
        }

        /// <summary>Updates the mission progress bar and label. <paramref name="percentage"/> is clamped to 0-100.</summary>
        public void UpdateProgress(float percentage)
        {
            float clamped = Mathf.Clamp(percentage, 0f, 100f);

            if (missionProgressBar != null)
            {
                missionProgressBar.value = clamped;
            }

            if (missionProgressLabel != null)
            {
                missionProgressLabel.text = $"{clamped:0}%";
            }

            Debug.Log($"[UIManager] Mission progress updated: {clamped:0}%.");
        }

        /// <summary>Updates the current tool name shown on the HUD and the debug panel.</summary>
        public void SetCurrentTool(string toolName)
        {
            currentToolName = string.IsNullOrEmpty(toolName) ? "None" : toolName;

            if (currentToolLabel != null)
            {
                currentToolLabel.text = currentToolName;
            }

            Debug.Log($"[UIManager] Current tool set to '{currentToolName}'.");
        }

        /// <summary>Updates the competency unit name shown on the HUD (e.g. the active TESDA EIM NC II unit of competency).</summary>
        public void SetCompetencyUnitName(string unitName)
        {
            if (competencyUnitLabel != null)
            {
                competencyUnitLabel.text = unitName;
            }

            Debug.Log($"[UIManager] Competency unit set to '{unitName}'.");
        }

        /// <summary>Updates the timer display for timed tasks, formatted as mm:ss.</summary>
        public void UpdateTimer(float secondsRemaining)
        {
            if (timerLabel != null)
            {
                timerLabel.text = FormatTime(secondsRemaining);
            }

            Debug.Log($"[UIManager] Timer updated: {FormatTime(secondsRemaining)}.");
        }

        /// <summary>Updates the score display on the HUD.</summary>
        public void UpdateScore(int score)
        {
            if (scoreLabel != null)
            {
                scoreLabel.text = $"Score: {score}";
            }

            Debug.Log($"[UIManager] Score updated: {score}.");
        }

        /// <summary>Continue button on the Mission Complete panel — hides the panel and raises <see cref="onContinueRequested"/> for scene-specific navigation to the next mission.</summary>
        public void OnContinuePressed()
        {
            if (missionCompletePanel != null)
            {
                missionCompletePanel.SetActive(false);
            }

            Debug.Log("[UIManager] Mission Complete: Continue pressed.");
            onContinueRequested?.Invoke();
        }

        /// <summary>Retry button on the Mission Complete panel — hides the panel and raises <see cref="onRetryRequested"/> for scene-specific mission reset.</summary>
        public void OnRetryPressed()
        {
            if (missionCompletePanel != null)
            {
                missionCompletePanel.SetActive(false);
            }

            Debug.Log("[UIManager] Mission Complete: Retry pressed.");
            onRetryRequested?.Invoke();
        }

        private void InitializeHud()
        {
            if (missionProgressBar != null)
            {
                missionProgressBar.minValue = 0f;
                missionProgressBar.maxValue = 100f;
            }

            UpdateCircuitStateIndicator(circuitStateMachine != null ? circuitStateMachine.CurrentState : CircuitState.PowerOff);
            SetCurrentTool(currentToolName);
            UpdateProgress(0f);
            UpdateScore(0);
            UpdateTimer(0f);

            if (violationAlertPanel != null)
            {
                violationAlertPanel.SetActive(false);
            }

            if (missionCompletePanel != null)
            {
                missionCompletePanel.SetActive(false);
            }

            if (debugPanel != null)
            {
                debugPanel.SetActive(useDesktopFallback);
                debugPanelVisible = useDesktopFallback;
            }

            if (violationDismissButton != null)
            {
                violationDismissButton.onClick.AddListener(DismissViolationAlert);
            }

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinuePressed);
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryPressed);
            }

            Debug.Log("[UIManager] HUD initialized.");
        }

        private void SubscribeToFsm()
        {
            if (isSubscribedToFsm || circuitStateMachine == null)
            {
                return;
            }

            circuitStateMachine.OnStateChanged += HandleCircuitStateChanged;
            isSubscribedToFsm = true;
        }

        private void UnsubscribeFromFsm()
        {
            if (!isSubscribedToFsm || circuitStateMachine == null)
            {
                return;
            }

            circuitStateMachine.OnStateChanged -= HandleCircuitStateChanged;
            isSubscribedToFsm = false;
        }

        private void HandleCircuitStateChanged(CircuitStateChangedEventArgs args)
        {
            UpdateCircuitStateIndicator(args.NewState);
            Debug.Log($"[UIManager] Circuit state indicator updated: {args.PreviousState} -> {args.NewState}.");
        }

        private void UpdateCircuitStateIndicator(CircuitState state)
        {
            Color color;
            switch (state)
            {
                case CircuitState.LiveSafe:
                    color = liveSafeColor;
                    break;
                case CircuitState.LiveHazardous:
                    color = liveHazardousColor;
                    break;
                case CircuitState.PowerOff:
                default:
                    color = powerOffColor;
                    break;
            }

            if (circuitStateIndicator != null)
            {
                circuitStateIndicator.color = color;
            }

            if (circuitStateLabel != null)
            {
                circuitStateLabel.text = state.ToString();
            }
        }

        private Color GetSeverityColor(ViolationSeverity severity)
        {
            switch (severity)
            {
                case ViolationSeverity.Warning:
                    return warningSeverityColor;
                case ViolationSeverity.Major:
                    return majorSeverityColor;
                case ViolationSeverity.Critical:
                default:
                    return criticalSeverityColor;
            }
        }

        private void RestartViolationCoroutines()
        {
            StopViolationCoroutines();

            violationPulseCoroutine = StartCoroutine(PulseViolationBorder());
            violationAutoDismissCoroutine = StartCoroutine(AutoDismissAfterDelay(violationAutoDismissSeconds));
        }

        private void StopViolationCoroutines()
        {
            if (violationPulseCoroutine != null)
            {
                StopCoroutine(violationPulseCoroutine);
                violationPulseCoroutine = null;
            }

            if (violationAutoDismissCoroutine != null)
            {
                StopCoroutine(violationAutoDismissCoroutine);
                violationAutoDismissCoroutine = null;
            }

            if (violationBorder != null)
            {
                Color c = violationBorder.color;
                c.a = violationPulseMaxAlpha;
                violationBorder.color = c;
            }
        }

        /// <summary>Oscillates the violation border's alpha between <see cref="violationPulseMinAlpha"/> and <see cref="violationPulseMaxAlpha"/> for as long as the alert is shown.</summary>
        private IEnumerator PulseViolationBorder()
        {
            if (violationBorder == null)
            {
                yield break;
            }

            while (true)
            {
                float t = (Mathf.Sin(Time.time * violationPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
                float alpha = Mathf.Lerp(violationPulseMinAlpha, violationPulseMaxAlpha, t);

                Color c = violationBorder.color;
                c.a = alpha;
                violationBorder.color = c;

                yield return null;
            }
        }

        private IEnumerator AutoDismissAfterDelay(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);

            Debug.Log("[UIManager] Violation alert auto-dismissed after timeout.");
            DismissViolationAlert();
        }

        private void RefreshDebugPanel()
        {
            if (debugCircuitStateLabel != null)
            {
                string state = circuitStateMachine != null ? circuitStateMachine.CurrentState.ToString() : "No CircuitStateMachine assigned";
                debugCircuitStateLabel.text = $"Circuit State: {state}";
            }

            if (debugLastViolationLabel != null)
            {
                debugLastViolationLabel.text = $"Last Violation: {(lastViolation != null ? lastViolation.ToString() : "None")}";
            }

            if (debugCurrentToolLabel != null)
            {
                debugCurrentToolLabel.text = $"Tool: {currentToolName}";
            }

            if (debugNodeCountLabel != null)
            {
                int nodeCount = circuitStateMachine != null && circuitStateMachine.Graph != null ? circuitStateMachine.Graph.Nodes.Count : 0;
                debugNodeCountLabel.text = $"Nodes: {nodeCount}";
            }
        }

        private static string FormatTime(float seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return $"{(int)span.TotalMinutes:00}:{span.Seconds:00}";
        }
    }
}
