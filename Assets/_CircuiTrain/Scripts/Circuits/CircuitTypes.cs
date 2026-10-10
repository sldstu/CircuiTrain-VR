using System;

namespace CircuiTrain.Graph
{
    /// <summary>
    /// Identifies what a <see cref="CircuitNode"/> physically represents on the training rig:
    /// a wire terminal/junction, a load device (lamp, outlet, appliance), or a panel busbar
    /// (the line/neutral/ground bar inside a distribution panel).
    /// </summary>
    public enum NodeType
    {
        Terminal,
        Device,
        PanelBusbar,
        /// <summary>A circuit breaker or fuse providing overcurrent protection for a branch circuit.</summary>
        Protection
    }

    /// <summary>
    /// For a <see cref="NodeType.Terminal"/> (or busbar) node, which conductor it is designed to
    /// accept. Used by PEC reverse-polarity and open-neutral checks. Leave
    /// <see cref="Unspecified"/> on nodes that aren't polarity-checked.
    /// </summary>
    public enum TerminalPolarity
    {
        Unspecified,
        Phase,
        Neutral,
        Ground
    }

    /// <summary>
    /// Identifies which leg of the electrical system a <see cref="CircuitEdge"/> (wire) belongs
    /// to, per Philippine Electrical Code conductor conventions.
    /// </summary>
    public enum ConductorType
    {
        Phase,
        Neutral,
        Ground
    }

    /// <summary>
    /// Common AWG conductor sizes used in TESDA EIM NC II residential/commercial wiring
    /// exercises, from smallest (Awg14) to largest (Awg4_0, i.e. "4/0").
    /// </summary>
    public enum WireGauge
    {
        Awg14,
        Awg12,
        Awg10,
        Awg8,
        Awg6,
        Awg4,
        Awg2,
        Awg1,
        Awg1_0,
        Awg2_0,
        Awg3_0,
        Awg4_0
    }

    /// <summary>
    /// Standard insulation color coding referenced during training: black/red/blue for
    /// ungrounded (hot) conductors, white/gray for the grounded (neutral) conductor, and
    /// green / green-with-yellow-stripe for the equipment grounding conductor.
    /// </summary>
    public enum InsulationColor
    {
        Black,
        Red,
        Blue,
        Yellow,
        Brown,
        Gray,
        White,
        Green,
        GreenYellowStripe,
        Other
    }

    /// <summary>
    /// Overall electrical state of a circuit as determined by <see cref="CircuitTopology.Validate"/>.
    /// Shared with <c>CircuiTrain.FSM.CircuitStateMachine</c> (which drives transitions/side effects
    /// off of it) and <c>CircuiTrain.Validation.PECRuleEngine</c> (which layers PEC compliance
    /// checks on top of a topology that is already electrically live).
    /// </summary>
    public enum CircuitState
    {
        /// <summary>No power source, or the circuit is open (no complete return path) — safe but not delivering power.</summary>
        PowerOff,
        /// <summary>Source is connected through at least one device to a neutral return with no shorts or ground faults.</summary>
        LiveSafe,
        /// <summary>Source is energized into a short circuit (phase to neutral/ground with no device) or a live ground fault.</summary>
        LiveHazardous
    }

    /// <summary>
    /// A single connection point in the circuit: a terminal, a device, or a panel busbar.
    /// Mark <see cref="IsPowerSource"/> on the busbar(s) that originate live power so
    /// <see cref="CircuitTopology.Validate"/> knows where to start its BFS.
    /// </summary>
    [Serializable]
    public class CircuitNode
    {
        public string Id;
        public NodeType Type;
        public bool IsPowerSource;

        /// <summary>Current draw in amps when Type == Device. Used by PEC wire-gauge-vs-load checks.</summary>
        public float LoadAmps;

        /// <summary>Rated trip current in amps when Type == Protection (breaker/fuse). Used by PEC breaker-sizing checks.</summary>
        public float BreakerRatingAmps;

        /// <summary>Which conductor this node (typically a Terminal or busbar) is designed to accept. Used by PEC polarity/open-neutral checks.</summary>
        public TerminalPolarity ExpectedPolarity = TerminalPolarity.Unspecified;

        public CircuitNode() { }

        public CircuitNode(string id, NodeType type, bool isPowerSource = false)
        {
            Id = id;
            Type = type;
            IsPowerSource = isPowerSource;
        }
    }

    /// <summary>
    /// A wire connecting two <see cref="CircuitNode"/>s, carrying the physical properties an
    /// instructor/learner would care about: gauge, insulation color, and which conductor
    /// (phase/neutral/ground) it represents.
    /// </summary>
    [Serializable]
    public class CircuitEdge
    {
        public string Id;
        public string NodeAId;
        public string NodeBId;
        public WireGauge Gauge;
        public InsulationColor Insulation;
        public ConductorType Conductor;

        public CircuitEdge() { }

        public CircuitEdge(string id, string nodeAId, string nodeBId, WireGauge gauge, InsulationColor insulation, ConductorType conductor)
        {
            Id = id;
            NodeAId = nodeAId;
            NodeBId = nodeBId;
            Gauge = gauge;
            Insulation = insulation;
            Conductor = conductor;
        }
    }
}
