using System.Collections.Generic;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// Drives the live wiring board: owns the list of drawn <see cref="WireView"/>s, re-derives the
    /// <see cref="CircuitGraph"/> from them on every change, and pushes the result through the
    /// existing validation stack.
    ///
    /// <para>
    /// The chain is exactly the one <c>CircuitValidationHarness.RunCase</c> uses, in the same
    /// order: <see cref="CircuitGraph.GetConnectedNodes"/> / <see cref="CircuitGraph.FindAllPaths"/>
    /// for the visible traversal readout, <see cref="CircuitGraph.ValidateCircuit"/> for the raw
    /// BFS topology verdict, <see cref="PECRuleEngine.RunAllChecks"/> (copied, because the
    /// compliance call inside the FSM clears and refills that list), then
    /// <see cref="CircuitStateMachine.TriggerConnectionEvent"/>, which re-validates and applies the
    /// PEC gate to produce the state shown on screen.
    /// </para>
    ///
    /// <para>
    /// Only terminals that carry at least one wire become graph nodes. That mirrors the harness,
    /// where a scenario simply never creates the components it does not use — and it is what makes
    /// T11 reproducible by hand: leave the breaker unwired and the branch genuinely has no
    /// Protection node, so PEC Rule 4 fires.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class CircuitBoardDemo : MonoBehaviour
    {
        [Header("Validation stack (all three live on this GameObject)")]
        [SerializeField] private CircuitGraph circuitGraph;
        [SerializeField] private PECRuleEngine ruleEngine;
        [SerializeField] private CircuitStateMachine stateMachine;

        [Header("Scene wiring")]
        [SerializeField]
        [Tooltip("Parent of every TerminalView on the board.")]
        private Transform terminalRoot;

        [SerializeField]
        [Tooltip("Parent the drawn wires are spawned under.")]
        private Transform wireRoot;

        [SerializeField] private CircuitDemoHud hud;

        [Header("Wire appearance")]
        [SerializeField] private Material wireMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private float wireWidth = 0.05f;
        [SerializeField] private float wireBowDepth = 0.16f;

        [Header("Conductor properties used for every wire drawn in this demo")]
        [SerializeField]
        [Tooltip("Mission 1 is a 20A branch circuit, so every conductor is Awg12 — same as the harness fixtures.")]
        private WireGauge demoGauge = WireGauge.Awg12;

        /// <summary>Phase conductor colour (UIStyleKit Danger).</summary>
        public static readonly Color PhaseColor = new Color32(0xE6, 0x39, 0x46, 0xFF);

        /// <summary>Neutral conductor colour.</summary>
        public static readonly Color NeutralColor = new Color32(0xF2, 0xF4, 0xF8, 0xFF);

        /// <summary>Ground conductor colour.</summary>
        public static readonly Color GroundColor = new Color32(0x2F, 0xA8, 0x4F, 0xFF);

        private readonly List<WireView> wires = new List<WireView>();
        private readonly List<TerminalView> terminals = new List<TerminalView>();

        private TerminalView faultedTerminal;

        /// <summary>Every terminal on the board, in hierarchy order.</summary>
        public IReadOnlyList<TerminalView> Terminals => terminals;

        /// <summary>Every wire currently drawn.</summary>
        public IReadOnlyList<WireView> Wires => wires;

        /// <summary>The most recent validation pass.</summary>
        public ValidationReport LastReport { get; private set; }

        /// <summary>The material wires (and the drag preview) are drawn with.</summary>
        public Material WireMaterial => wireMaterial;

        private void Awake()
        {
            terminals.Clear();
            if (terminalRoot != null)
            {
                terminals.AddRange(terminalRoot.GetComponentsInChildren<TerminalView>(true));
            }
        }

        private void Start()
        {
            Revalidate();
        }

        /// <summary>Finds a terminal by its graph node id (e.g. "OUT_NEU"), or null.</summary>
        public TerminalView GetTerminal(string nodeId)
        {
            foreach (var terminal in terminals)
            {
                if (terminal != null && terminal.NodeId == nodeId)
                {
                    return terminal;
                }
            }

            return null;
        }

        /// <summary>The drawn colour for a conductor type.</summary>
        public static Color ColorFor(ConductorType conductor)
        {
            switch (conductor)
            {
                case ConductorType.Neutral:
                    return NeutralColor;
                case ConductorType.Ground:
                    return GroundColor;
                default:
                    return PhaseColor;
            }
        }

        /// <summary>Insulation colour convention, matching <c>CircuitValidationHarness.DefaultInsulation</c>.</summary>
        public static InsulationColor InsulationFor(ConductorType conductor)
        {
            switch (conductor)
            {
                case ConductorType.Neutral:
                    return InsulationColor.White;
                case ConductorType.Ground:
                    return InsulationColor.GreenYellowStripe;
                default:
                    return InsulationColor.Black;
            }
        }

        /// <summary>
        /// Commits a wire between two terminals and immediately re-validates. Returns false (and
        /// leaves the board untouched) if the pair is invalid or already wired.
        /// </summary>
        public bool TryAddWire(TerminalView a, TerminalView b, ConductorType conductor)
        {
            if (a == null || b == null)
            {
                return false;
            }

            if (a == b)
            {
                hud?.Toast("A wire needs two different terminals.");
                return false;
            }

            foreach (var existing in wires)
            {
                if (existing.Connects(a, b))
                {
                    hud?.Toast($"{a.NodeId} and {b.NodeId} are already wired.");
                    return false;
                }
            }

            var wire = WireView.Create(
                wireRoot != null ? wireRoot : transform,
                a,
                b,
                conductor,
                wireMaterial,
                ColorFor(conductor),
                wireWidth,
                wireBowDepth);

            wires.Add(wire);
            Debug.Log($"[CircuitBoardDemo] Wire added: {a.NodeId} -> {b.NodeId} ({conductor}).");
            Revalidate();
            return true;
        }

        /// <summary>Deletes a drawn wire and immediately re-validates.</summary>
        public void RemoveWire(WireView wire)
        {
            if (wire == null || !wires.Remove(wire))
            {
                return;
            }

            Debug.Log($"[CircuitBoardDemo] Wire removed: {wire.TerminalA.NodeId} -> {wire.TerminalB.NodeId} ({wire.Conductor}).");
            Destroy(wire.gameObject);
            Revalidate();
        }

        /// <summary>Clears every wire back to an empty board (the R key), then re-validates.</summary>
        public void ResetBoard()
        {
            for (int i = wires.Count - 1; i >= 0; i--)
            {
                if (wires[i] != null)
                {
                    Destroy(wires[i].gameObject);
                }
            }

            wires.Clear();
            Debug.Log("[CircuitBoardDemo] Board reset — all wires cleared.");
            Revalidate();
        }

        /// <summary>Routes a short transient message to the HUD (e.g. rejected drags).</summary>
        public void Toast(string message)
        {
            hud?.Toast(message);
        }

        /// <summary>
        /// Re-derives the graph from the drawn wires and runs the full stack. Called on every wire
        /// add/remove and on reset — there is no Validate button.
        /// </summary>
        public void Revalidate()
        {
            if (circuitGraph == null || ruleEngine == null || stateMachine == null)
            {
                Debug.LogWarning("[CircuitBoardDemo] Revalidate: validation stack is not fully assigned.");
                return;
            }

            RebuildGraph();

            // -- Layer 1: graph traversal (BFS connectivity, DFS path enumeration, BFS validate).
            CircuitNode source = null;
            CircuitNode neutralBusbar = null;
            foreach (var node in circuitGraph.Nodes)
            {
                if (source == null && node.IsPowerSource)
                {
                    source = node;
                }

                if (neutralBusbar == null && node.Type == NodeType.PanelBusbar && node.ExpectedPolarity == TerminalPolarity.Neutral)
                {
                    neutralBusbar = node;
                }
            }

            int reachableCount = source != null ? circuitGraph.GetConnectedNodes(source.Id).Count : 0;
            int pathCount = source != null && neutralBusbar != null
                ? circuitGraph.FindAllPaths(source.Id, neutralBusbar.Id).Count
                : 0;

            CircuitState topologyState = circuitGraph.ValidateCircuit();
            string topologyMessage = circuitGraph.LastFaultMessage;
            CircuitNode topologyFaultNode = circuitGraph.LastFaultNode;

            // -- Layer 2: PEC rule engine. Copied, because the compliance call the FSM makes below
            // clears and refills the internal list (the same reason the harness copies it).
            //
            // An empty board is skipped: with no wires at all, Rules 3 and 4 trivially fire ("no
            // Ground edge anywhere", "no Protection node anywhere") on a circuit that does not yet
            // exist. The harness never evaluates an empty graph; a cleared board should read
            // POWER OFF with nothing flagged, which is also the T14 baseline.
            var violations = circuitGraph.Edges.Count > 0
                ? new List<PECViolation>(ruleEngine.RunAllChecks(circuitGraph))
                : new List<PECViolation>();

            // -- Layer 3: FSM transition, which re-validates and applies the PEC gate.
            stateMachine.TriggerConnectionEvent();

            string faultNodeId = null;
            foreach (var violation in violations)
            {
                if (violation.FaultyNode != null)
                {
                    faultNodeId = violation.FaultyNode.Id;
                    break;
                }
            }

            if (faultNodeId == null && topologyFaultNode != null && topologyState == CircuitState.LiveHazardous)
            {
                faultNodeId = topologyFaultNode.Id;
            }

            var report = new ValidationReport(
                stateMachine.CurrentState,
                topologyState,
                topologyMessage,
                violations,
                faultNodeId,
                circuitGraph.Nodes.Count,
                circuitGraph.Edges.Count,
                reachableCount,
                pathCount);

            LastReport = report;
            ApplyFeedback(report);
            hud?.Present(report);

            Debug.Log($"[CircuitBoardDemo] Revalidated -> {report}");
        }

        /// <summary>
        /// Clears the graph and rebuilds it from the drawn wires: every terminal that carries at
        /// least one wire becomes a node (carrying its TerminalView metadata), and every wire
        /// becomes an Awg12 edge with the standard insulation colour for its conductor.
        /// </summary>
        private void RebuildGraph()
        {
            circuitGraph.ClearAll();

            var wired = new HashSet<TerminalView>();
            foreach (var wire in wires)
            {
                wired.Add(wire.TerminalA);
                wired.Add(wire.TerminalB);
            }

            foreach (var terminal in terminals)
            {
                if (terminal == null || !wired.Contains(terminal))
                {
                    continue;
                }

                var node = circuitGraph.AddNode(terminal.NodeId, terminal.NodeType, terminal.IsPowerSource);
                if (node == null)
                {
                    continue;
                }

                node.LoadAmps = terminal.LoadAmps;
                node.BreakerRatingAmps = terminal.BreakerRatingAmps;
                node.ExpectedPolarity = terminal.ExpectedPolarity;
            }

            foreach (var wire in wires)
            {
                circuitGraph.AddEdge(
                    wire.TerminalA.NodeId,
                    wire.TerminalB.NodeId,
                    demoGauge,
                    InsulationFor(wire.Conductor),
                    wire.Conductor);
            }
        }

        /// <summary>Pulses the offending terminal, and sparks when the BFS itself caught the hazard.</summary>
        private void ApplyFeedback(in ValidationReport report)
        {
            var next = report.FaultNodeId != null ? GetTerminal(report.FaultNodeId) : null;
            if (faultedTerminal != null && faultedTerminal != next)
            {
                faultedTerminal.SetFaulted(false);
            }

            faultedTerminal = next;
            if (faultedTerminal != null)
            {
                faultedTerminal.SetFaulted(true);
            }

            if (report.HasTopologyFault)
            {
                Vector3 position = faultedTerminal != null
                    ? faultedTerminal.WireAttachPosition
                    : transform.position;
                SparkFlash.Play(position, wireRoot != null ? wireRoot : transform, sparkMaterial);
            }
        }

        /// <summary>
        /// Builder-facing setup, called once by <c>CircuitDemoSceneBuilder</c> while the scene is
        /// being authored. Not used at runtime.
        /// </summary>
        public void Configure(
            CircuitGraph graph,
            PECRuleEngine engine,
            CircuitStateMachine fsm,
            Transform terminalsParent,
            Transform wireParent,
            CircuitDemoHud demoHud,
            Material wireMat,
            Material sparkMat)
        {
            circuitGraph = graph;
            ruleEngine = engine;
            stateMachine = fsm;
            terminalRoot = terminalsParent;
            wireRoot = wireParent;
            hud = demoHud;
            wireMaterial = wireMat;
            sparkMaterial = sparkMat;
        }
    }
}
