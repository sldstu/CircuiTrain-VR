using System;
using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;
using UnityEngine.Events;

namespace CircuiTrain.FSM
{
    /// <summary>
    /// Implemented by <c>CircuiTrain.Validation.PECRuleEngine</c>. Before the FSM confirms a
    /// topologically-safe circuit as LiveSafe, it asks the assigned checker (if any) whether the
    /// wiring also complies with Philippine Electrical Code rules (conductor sizing, grounding,
    /// overcurrent protection, box fill, etc). A non-compliant result downgrades the transition
    /// to LiveHazardous instead.
    /// </summary>
    public interface IPecComplianceChecker
    {
        /// <summary>
        /// Checks the given circuit for PEC compliance. Returns true with an empty
        /// <paramref name="violationSummary"/> if compliant, or false with a human-readable
        /// description of the violation found.
        /// </summary>
        bool CheckCompliance(CircuitGraph graph, out string violationSummary);
    }

    /// <summary>
    /// A single state in the <see cref="CircuitStateMachine"/>. Concrete states receive the
    /// machine as context so they can drive its feedback hooks and read fault details.
    /// </summary>
    public interface ICircuitFsmState
    {
        /// <summary>Called once when the machine enters this state.</summary>
        void OnEnter(CircuitStateMachine context);

        /// <summary>Called once when the machine leaves this state for another.</summary>
        void OnExit(CircuitStateMachine context);

        /// <summary>Called every frame (via MonoBehaviour.Update) while this state is active.</summary>
        void OnUpdate(CircuitStateMachine context);
    }

    /// <summary>UnityEvent used for the LiveHazardous feedback hook, carrying the faulty node and a message for the HUD.</summary>
    [Serializable]
    public class CircuitHazardEvent : UnityEvent<CircuitNode, string> { }

    /// <summary>Payload delivered to <see cref="CircuitStateMachine.OnStateChanged"/> subscribers.</summary>
    public readonly struct CircuitStateChangedEventArgs
    {
        public readonly CircuitState PreviousState;
        public readonly CircuitState NewState;
        public readonly CircuitNode FaultNode;
        public readonly string Message;

        public CircuitStateChangedEventArgs(CircuitState previousState, CircuitState newState, CircuitNode faultNode, string message)
        {
            PreviousState = previousState;
            NewState = newState;
            FaultNode = faultNode;
            Message = message;
        }
    }

    /// <summary>
    /// Finite state machine governing the electrical state of a circuit or panel during a
    /// training scenario. Wraps a <see cref="CircuitGraph"/>: every time a wire is connected or
    /// disconnected, <see cref="TriggerConnectionEvent"/> re-runs
    /// <see cref="CircuitGraph.ValidateCircuit"/> and transitions into the resulting state
    /// (PowerOff, LiveSafe, or LiveHazardous), driving visual/haptic feedback hooks along the way.
    /// </summary>
    public class CircuitStateMachine : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("The circuit this state machine validates and reacts to.")]
        private CircuitGraph circuitGraph;

        [SerializeField]
        [Tooltip("Optional. Must implement IPecComplianceChecker (e.g. PECRuleEngine). Runs before a LiveSafe transition is confirmed.")]
        private MonoBehaviour pecComplianceCheckerSource;

        [Header("Visual / Haptic Feedback Hooks")]
        [SerializeField]
        [Tooltip("PowerOff: no glow, no warning. Use this to clear any glow/warning left over from a previous state.")]
        private UnityEvent onPowerOffFeedback;

        [SerializeField]
        [Tooltip("LiveSafe: green glow on connected wires.")]
        private UnityEvent onLiveSafeFeedback;

        [SerializeField]
        [Tooltip("LiveHazardous: red bounding box on the faulty component, controller vibration, HUD warning. Args: fault node, message.")]
        private CircuitHazardEvent onLiveHazardousFeedback;

        /// <summary>The circuit this state machine is driving. Exposed so listeners can query it directly.</summary>
        public CircuitGraph Graph => circuitGraph;

        /// <summary>The FSM's current electrical state.</summary>
        public CircuitState CurrentState { get; private set; } = CircuitState.PowerOff;

        /// <summary>The node responsible for the most recent LiveHazardous transition, or null.</summary>
        public CircuitNode LastFaultNode { get; private set; }

        /// <summary>Human-readable description of the most recent transition's cause (fault or PEC violation), or null.</summary>
        public string LastFaultMessage { get; private set; }

        /// <summary>
        /// Raised after every completed state transition. Subscribe from other systems
        /// (UIManager, InstructorDashboard, VRToolInteraction, etc.) to react to state changes
        /// in code, independent of the Inspector-wired feedback hooks above.
        /// </summary>
        public event Action<CircuitStateChangedEventArgs> OnStateChanged;

        private IPecComplianceChecker PecChecker => pecComplianceCheckerSource as IPecComplianceChecker;

        private readonly Dictionary<CircuitState, ICircuitFsmState> stateHandlers = new Dictionary<CircuitState, ICircuitFsmState>();
        private ICircuitFsmState currentHandler;

        private void Awake()
        {
            stateHandlers[CircuitState.PowerOff] = new PowerOffState();
            stateHandlers[CircuitState.LiveSafe] = new LiveSafeState();
            stateHandlers[CircuitState.LiveHazardous] = new LiveHazardousState();

            currentHandler = stateHandlers[CurrentState];

            if (circuitGraph == null)
            {
                Debug.LogWarning("[CircuitStateMachine] No CircuitGraph assigned — TriggerConnectionEvent() will be a no-op until one is set.");
            }

            if (pecComplianceCheckerSource != null && PecChecker == null)
            {
                Debug.LogWarning("[CircuitStateMachine] pecComplianceCheckerSource is assigned but does not implement IPecComplianceChecker. It will be ignored.");
            }
        }

        private void Start()
        {
            // Enter the initial state so feedback hooks run once at startup (e.g. ensure nothing is glowing/warning).
            currentHandler.OnEnter(this);
        }

        private void Update()
        {
            currentHandler?.OnUpdate(this);
        }

        /// <summary>
        /// Call every time a wire is connected or disconnected. Re-validates the assigned
        /// <see cref="CircuitGraph"/> via <see cref="CircuitGraph.ValidateCircuit"/>, runs the
        /// PEC compliance check (if one is assigned) before confirming a LiveSafe result, and
        /// transitions the FSM into the resulting state.
        /// </summary>
        public void TriggerConnectionEvent()
        {
            if (circuitGraph == null)
            {
                Debug.LogWarning("[CircuitStateMachine] TriggerConnectionEvent: no CircuitGraph assigned — cannot validate.");
                return;
            }

            Debug.Log("[CircuitStateMachine] Wire connection event received. Re-validating circuit...");

            CircuitState resultState = circuitGraph.ValidateCircuit();
            CircuitNode faultNode = circuitGraph.LastFaultNode;
            string message = circuitGraph.LastFaultMessage;

            if (resultState == CircuitState.LiveSafe)
            {
                var checker = PecChecker;
                if (checker != null)
                {
                    Debug.Log("[CircuitStateMachine] Circuit is topologically safe — running PEC compliance check before confirming LiveSafe.");

                    if (!checker.CheckCompliance(circuitGraph, out string violation))
                    {
                        Debug.LogWarning($"[CircuitStateMachine] PEC compliance check FAILED: {violation}");
                        resultState = CircuitState.LiveHazardous;
                        message = violation;
                    }
                    else
                    {
                        Debug.Log("[CircuitStateMachine] PEC compliance check passed.");
                    }
                }
            }

            TransitionTo(resultState, faultNode, message);
        }

        private void TransitionTo(CircuitState newState, CircuitNode faultNode, string message)
        {
            CircuitState previousState = CurrentState;
            currentHandler?.OnExit(this);

            CurrentState = newState;
            LastFaultNode = faultNode;
            LastFaultMessage = message;
            currentHandler = stateHandlers[newState];

            Debug.Log(previousState == newState
                ? $"[CircuitStateMachine] State re-confirmed: {newState}."
                : $"[CircuitStateMachine] State transition: {previousState} -> {newState}.");

            currentHandler.OnEnter(this);

            OnStateChanged?.Invoke(new CircuitStateChangedEventArgs(previousState, newState, faultNode, message));
        }

        private void HandlePowerOffEnter()
        {
            Debug.Log("[CircuitStateMachine] Feedback: PowerOff — clearing glow and warnings.");
            onPowerOffFeedback?.Invoke();
        }

        private void HandleLiveSafeEnter()
        {
            Debug.Log("[CircuitStateMachine] Feedback: LiveSafe — green glow on connected wires.");
            onLiveSafeFeedback?.Invoke();
        }

        private void HandleLiveHazardousEnter(CircuitNode faultNode, string message)
        {
            string faultId = faultNode != null ? faultNode.Id : "unknown";
            string hudMessage = string.IsNullOrEmpty(message) ? "Hazardous condition detected." : message;

            Debug.LogWarning($"[CircuitStateMachine] Feedback: LiveHazardous — fault at '{faultId}'. {hudMessage}");
            onLiveHazardousFeedback?.Invoke(faultNode, hudMessage);
        }

        // -- Concrete states -------------------------------------------------------------------
        // Each state's visual/haptic feedback fires once from OnEnter. OnUpdate is left as an
        // extension point (e.g. a pulsing hazard glow) — validation itself only runs on
        // TriggerConnectionEvent(), not every frame.

        private sealed class PowerOffState : ICircuitFsmState
        {
            public void OnEnter(CircuitStateMachine context) => context.HandlePowerOffEnter();
            public void OnExit(CircuitStateMachine context) { }
            public void OnUpdate(CircuitStateMachine context) { }
        }

        private sealed class LiveSafeState : ICircuitFsmState
        {
            public void OnEnter(CircuitStateMachine context) => context.HandleLiveSafeEnter();
            public void OnExit(CircuitStateMachine context) { }
            public void OnUpdate(CircuitStateMachine context) { }
        }

        private sealed class LiveHazardousState : ICircuitFsmState
        {
            public void OnEnter(CircuitStateMachine context) => context.HandleLiveHazardousEnter(context.LastFaultNode, context.LastFaultMessage);
            public void OnExit(CircuitStateMachine context) { }
            public void OnUpdate(CircuitStateMachine context) { }
        }
    }
}
