using System.Collections.Generic;
using CircuiTrain.Demo;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>One conductor run in the installation, as the circuit engine sees it.</summary>
    public struct MissionEdge
    {
        public string NodeAId;
        public string NodeBId;
        public ConductorType Conductor;
        public WireGauge Gauge;

        public MissionEdge(string a, string b, ConductorType conductor, WireGauge gauge)
        {
            NodeAId = a;
            NodeBId = b;
            Conductor = conductor;
            Gauge = gauge;
        }
    }

    /// <summary>
    /// The only thing in the tutorial that talks to the circuit engine. Given the fixed hardware
    /// (every <see cref="MissionTarget"/> that declares a node id) and whatever conductor runs
    /// currently exist, it rebuilds the <see cref="CircuitGraph"/> and pushes it through the stack
    /// in exactly the order <c>CircuitValidationHarness.RunCase</c> uses:
    /// <see cref="CircuitGraph.GetConnectedNodes"/> / <see cref="CircuitGraph.FindAllPaths"/> for
    /// the traversal readout, <see cref="CircuitGraph.ValidateCircuit"/> for the raw BFS verdict,
    /// <see cref="PECRuleEngine.RunAllChecks"/> (copied, because the compliance call the FSM makes
    /// clears and refills that list), then
    /// <see cref="CircuitStateMachine.TriggerConnectionEvent"/>, which re-validates and applies the
    /// PEC gate.
    ///
    /// <para>The engine is untouched. Nothing in here is ever shown to the learner — the mission
    /// translates the result into plain language first.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionCircuit : MonoBehaviour
    {
        [SerializeField] private CircuitGraph circuitGraph;
        [SerializeField] private PECRuleEngine ruleEngine;
        [SerializeField] private CircuitStateMachine stateMachine;

        /// <summary>Node ids the BFS could reach from the source on the most recent evaluation.</summary>
        public readonly List<string> ReachableNodeIds = new List<string>();

        /// <summary>The full causal record of the last pass, for Explain Mode and the decision log.</summary>
        public ValidationTrace LastTrace { get; private set; } = new ValidationTrace();

        /// <summary>Raised once per validation, after the trace is complete.</summary>
        public event System.Action<ValidationTrace> Traced;

        private CircuitStateChangedEventArgs lastTransition;
        private bool sawTransition;

        private void OnEnable()
        {
            if (stateMachine != null)
            {
                stateMachine.OnStateChanged += OnFsmChanged;
            }
        }

        private void OnDisable()
        {
            if (stateMachine != null)
            {
                stateMachine.OnStateChanged -= OnFsmChanged;
            }
        }

        private void OnFsmChanged(CircuitStateChangedEventArgs args)
        {
            lastTransition = args;
            sawTransition = true;
        }

        /// <summary>True when all three engine components are present.</summary>
        public bool IsReady => circuitGraph != null && ruleEngine != null && stateMachine != null;

        /// <summary>Rebuilds the graph from the current hardware and wiring, and runs the full stack.</summary>
        public ValidationReport Evaluate(IReadOnlyList<MissionTarget> hardware, IReadOnlyList<MissionEdge> edges)
        {
            return Evaluate(hardware, edges, "VALIDATE");
        }

        /// <summary>
        /// As above, recording what the learner did to cause it. The whole chain is timed, because
        /// how long validation takes is one of the numbers the write-up needs.
        /// </summary>
        public ValidationReport Evaluate(IReadOnlyList<MissionTarget> hardware, IReadOnlyList<MissionEdge> edges, string cause)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            sawTransition = false;
            ReachableNodeIds.Clear();

            if (!IsReady)
            {
                Debug.LogWarning("[MissionCircuit] Evaluate: the validation stack is not fully assigned.");
                return default;
            }

            circuitGraph.ClearAll();

            // The garage hardware is fixed: every busbar, breaker, screw, box and lamp exists
            // whether or not the learner has wired it yet. Only the conductor runs change.
            foreach (var target in hardware)
            {
                if (target == null || !target.IsCircuitNode)
                {
                    continue;
                }

                var node = circuitGraph.AddNode(target.NodeId, target.NodeType, target.IsPowerSource);
                if (node == null)
                {
                    continue;
                }

                node.LoadAmps = target.LoadAmps;
                node.BreakerRatingAmps = target.BreakerRatingAmps;
                node.ExpectedPolarity = target.ExpectedPolarity;
            }

            foreach (var edge in edges)
            {
                circuitGraph.AddEdge(edge.NodeAId, edge.NodeBId, edge.Gauge, InsulationFor(edge.Conductor), edge.Conductor);
            }

            // -- Layer 1: graph traversal.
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

            int reachableCount = 0;
            if (source != null)
            {
                foreach (var node in circuitGraph.GetConnectedNodes(source.Id))
                {
                    ReachableNodeIds.Add(node.Id);
                }

                reachableCount = ReachableNodeIds.Count;
            }

            int pathCount = source != null && neutralBusbar != null
                ? circuitGraph.FindAllPaths(source.Id, neutralBusbar.Id).Count
                : 0;

            CircuitState topologyState = circuitGraph.ValidateCircuit();
            string topologyMessage = circuitGraph.LastFaultMessage;
            CircuitNode topologyFaultNode = circuitGraph.LastFaultNode;

            // -- Layer 2: PEC rule engine (copied before the FSM's own check overwrites the list).
            var violations = new List<PECViolation>(ruleEngine.RunAllChecks(circuitGraph));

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

            clock.Stop();
            RecordTrace(cause, report, violations, edges, clock.Elapsed.TotalMilliseconds);
            return report;
        }

        /// <summary>Turns one pass into the causal record Explain Mode animates.</summary>
        private void RecordTrace(string cause, ValidationReport report, List<PECViolation> violations, IReadOnlyList<MissionEdge> edges, double milliseconds)
        {
            var trace = new ValidationTrace
            {
                Timestamp = System.DateTime.Now,
                Cause = cause,
                NodeCount = report.NodeCount,
                EdgeCount = report.WireCount,
                ReachableCount = report.ReachableCount,
                PathCount = report.PathCount,
                ViolationCount = violations.Count,
                ViolationSummary = report.ViolationDescriptor,
                Milliseconds = milliseconds,
                PreviousState = sawTransition ? lastTransition.PreviousState : report.State,
                NewState = report.State,
                TransitionReason = sawTransition ? lastTransition.Message : null
            };

            trace.BfsOrder.AddRange(ReachableNodeIds);
            trace.Edges.AddRange(edges);

            // A rule passed unless RunAllChecks came back with a violation carrying its number.
            for (int i = 0; i < 6; i++)
            {
                var result = new RuleResult
                {
                    Number = i + 1,
                    Name = ValidationTrace.RuleNames[i],
                    Passed = true
                };

                foreach (var violation in violations)
                {
                    if (violation.RuleNumber != result.Number)
                    {
                        continue;
                    }

                    result.Passed = false;
                    result.FaultNodeId = violation.FaultyNode != null ? violation.FaultyNode.Id : null;
                    result.Details = violation.Details;
                    break;
                }

                trace.Rules[i] = result;
            }

            LastTrace = trace;
            Traced?.Invoke(trace);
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

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(CircuitGraph graph, PECRuleEngine rules, CircuitStateMachine fsm)
        {
            circuitGraph = graph;
            ruleEngine = rules;
            stateMachine = fsm;
        }
    }
}
