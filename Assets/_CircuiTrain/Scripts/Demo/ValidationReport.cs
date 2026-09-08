using System;
using System.Collections.Generic;
using System.Text;
using CircuiTrain.Graph;
using CircuiTrain.Validation;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// One pass of the validation stack over the board, captured in the same order and with the
    /// same vocabulary as <c>CircuitValidationHarness</c>: the raw BFS topology verdict, the PEC
    /// violations found by the rule engine, and the FSM state that results once the PEC gate has
    /// been applied. Handed to <see cref="CircuitDemoHud"/> for display.
    /// </summary>
    public readonly struct ValidationReport
    {
        /// <summary>The FSM's state after the pass — what the state pill shows.</summary>
        public readonly CircuitState State;

        /// <summary>What <see cref="CircuitGraph.ValidateCircuit"/> alone concluded, before the PEC gate.</summary>
        public readonly CircuitState TopologyState;

        /// <summary>The BFS fault message (short circuit / ground fault), or null.</summary>
        public readonly string TopologyMessage;

        /// <summary>Every violation <see cref="PECRuleEngine.RunAllChecks"/> reported this pass.</summary>
        public readonly IReadOnlyList<PECViolation> Violations;

        /// <summary>Id of the node to highlight in 3D, or null.</summary>
        public readonly string FaultNodeId;

        public readonly int NodeCount;
        public readonly int WireCount;

        /// <summary>Nodes BFS reaches from the power source (excluding the source itself), per <see cref="CircuitGraph.GetConnectedNodes"/>.</summary>
        public readonly int ReachableCount;

        /// <summary>Simple paths DFS enumerates from the source to the neutral busbar, per <see cref="CircuitGraph.FindAllPaths"/>.</summary>
        public readonly int PathCount;

        public ValidationReport(
            CircuitState state,
            CircuitState topologyState,
            string topologyMessage,
            IReadOnlyList<PECViolation> violations,
            string faultNodeId,
            int nodeCount,
            int wireCount,
            int reachableCount,
            int pathCount)
        {
            State = state;
            TopologyState = topologyState;
            TopologyMessage = topologyMessage;
            Violations = violations;
            FaultNodeId = faultNodeId;
            NodeCount = nodeCount;
            WireCount = wireCount;
            ReachableCount = reachableCount;
            PathCount = pathCount;
        }

        /// <summary>True when the BFS itself caught the hazard (short circuit / ground fault) before the rule engine was consulted.</summary>
        public bool HasTopologyFault => TopologyState == CircuitState.LiveHazardous;

        /// <summary>
        /// Collapses the pass into the same single descriptor <c>CircuitValidationHarness</c>
        /// compares against ("none", "ReversePolarity", "Topology:ShortCircuit", ...), so a board
        /// wired by hand can be checked against the harness table directly.
        /// </summary>
        public string ViolationDescriptor
        {
            get
            {
                if (Violations != null && Violations.Count > 0)
                {
                    var types = new List<string>(Violations.Count);
                    foreach (var violation in Violations)
                    {
                        types.Add(violation.ViolationType.ToString());
                    }

                    types.Sort(StringComparer.Ordinal);
                    return string.Join("+", types);
                }

                if (!HasTopologyFault)
                {
                    return "none";
                }

                string message = TopologyMessage ?? string.Empty;
                if (message.IndexOf("Short circuit", StringComparison.Ordinal) >= 0)
                {
                    return "Topology:ShortCircuit";
                }

                return message.IndexOf("Ground fault", StringComparison.Ordinal) >= 0
                    ? "Topology:GroundFault"
                    : "Topology:Unknown";
            }
        }

        public override string ToString()
        {
            var text = new StringBuilder();
            text.Append(State).Append(" / ").Append(ViolationDescriptor);
            text.Append("  [nodes ").Append(NodeCount)
                .Append(", wires ").Append(WireCount)
                .Append(", BFS reachable ").Append(ReachableCount)
                .Append(", DFS paths ").Append(PathCount).Append(']');
            if (!string.IsNullOrEmpty(FaultNodeId))
            {
                text.Append(" fault@").Append(FaultNodeId);
            }

            return text.ToString();
        }
    }
}
