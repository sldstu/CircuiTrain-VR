// PEC article references in this file follow the commonly used numbering of PEC 2017 Part 1
// (Philippine Electrical Code, Rules 2.0/2.20/2.30/2.50/3.0 for wiring/branch circuits,
// overcurrent protection, grounding, and wiring methods respectively — the PH analogue of
// NEC 200/210/240/250/300). Verify against the specific PEC edition your institution has
// adopted before treating these as authoritative citations in graded feedback.

using System.Collections.Generic;
using System.Linq;
using CircuiTrain.Graph;

namespace CircuiTrain.Validation
{
    /// <summary>Category of a <see cref="PECViolation"/>, one per rule implemented below.</summary>
    public enum PecViolationType
    {
        OverloadedConductor,
        ReversePolarity,
        MissingGround,
        UnprotectedCircuit,
        OversizedBreaker,
        OpenNeutral
    }

    /// <summary>How serious a <see cref="PECViolation"/> is. Only Critical blocks compliance.</summary>
    public enum ViolationSeverity
    {
        Warning,
        Major,
        Critical
    }

    /// <summary>A single PEC rule violation found by <see cref="PecRules"/>.</summary>
    [System.Serializable]
    public class PECViolation
    {
        public int RuleNumber;
        public string RuleDescription;
        public PecViolationType ViolationType;
        public CircuitNode FaultyNode;
        public ViolationSeverity Severity;

        /// <summary>Instance-specific details (exact values involved), for HUD/log display.</summary>
        public string Details;

        public PECViolation(int ruleNumber, string ruleDescription, PecViolationType violationType, CircuitNode faultyNode, ViolationSeverity severity, string details = null)
        {
            RuleNumber = ruleNumber;
            RuleDescription = ruleDescription;
            ViolationType = violationType;
            FaultyNode = faultyNode;
            Severity = severity;
            Details = details;
        }

        public override string ToString()
        {
            string nodePart = FaultyNode != null ? $" [node: {FaultyNode.Id}]" : string.Empty;
            string detailsPart = string.IsNullOrEmpty(Details) ? string.Empty : $" — {Details}";
            return $"PEC-{RuleNumber:00} ({Severity}): {RuleDescription}{nodePart}{detailsPart}";
        }
    }

    /// <summary>
    /// The six scoped PEC checks as pure functions over any <see cref="ICircuitTopology"/>.
    /// <c>PECRuleEngine</c> wraps these for the scene; training fixtures call them directly so
    /// replayed evidence and the live scene share one rule implementation.
    /// </summary>
    public static class PecRules
    {
        public static readonly int[] AllRules = { 1, 2, 3, 4, 5, 6 };

        /// <summary>
        /// Max continuous ampacity per AWG conductor size (PEC Art. 2.20). For Awg14/Awg12/Awg10
        /// this is also the max standard OCPD rating for that conductor under the small
        /// conductor rule (Art. 2.30), so Rule 1 and Rule 5 both read this table.
        /// </summary>
        static readonly Dictionary<WireGauge, float> WireAmpacityTable = new Dictionary<WireGauge, float>
        {
            { WireGauge.Awg14, 15f },
            { WireGauge.Awg12, 20f },
            { WireGauge.Awg10, 30f },
            { WireGauge.Awg8, 40f },
            { WireGauge.Awg6, 55f },
        };

        /// <summary>
        /// Runs the requested rules in number order and returns every violation found.
        /// <paramref name="deviceTerminals"/> lets Rule 6 start from the terminals a device is
        /// mounted on (a lamp holder's two screws) instead of requiring a neutral edge on the
        /// device node itself; the scene's PECRuleEngine keeps the original behaviour.
        /// </summary>
        public static List<PECViolation> Run(ICircuitTopology graph, IEnumerable<int> rules = null, bool deviceTerminals = false)
        {
            var result = new List<PECViolation>();
            if (graph == null) return result;
            foreach (int rule in (rules ?? AllRules).Distinct().OrderBy(r => r))
            {
                PECViolation violation = null;
                switch (rule)
                {
                    case 1: violation = Rule1_WireGaugeVsLoad(graph); break;
                    case 2: violation = Rule2_ReversePolarity(graph); break;
                    case 3: violation = Rule3_MissingGround(graph); break;
                    case 4: violation = Rule4_UnprotectedBranchCircuit(graph); break;
                    case 5: violation = Rule5_ImproperBreakerSizing(graph); break;
                    case 6: violation = Rule6_OpenNeutral(graph, deviceTerminals); break;
                }
                if (violation != null) result.Add(violation);
            }
            return result;
        }

        public static bool HasCritical(IEnumerable<PECViolation> violations) => violations.Any(v => v.Severity == ViolationSeverity.Critical);

        /// <summary>PEC Rule 1 - Wire Gauge vs Load (PEC Art. 2.20, branch-circuit conductor ampacity).</summary>
        public static PECViolation Rule1_WireGaugeVsLoad(ICircuitTopology graph)
        {
            if (graph == null) return null;
            foreach (var node in graph.Nodes)
            {
                if (node == null || node.Type != NodeType.Device || node.LoadAmps <= 0f) continue;
                foreach (var edge in graph.Edges)
                {
                    if (edge == null || edge.Conductor != ConductorType.Phase || !EdgeTouches(edge, node.Id)) continue;
                    if (!WireAmpacityTable.TryGetValue(edge.Gauge, out float maxAmps) || node.LoadAmps <= maxAmps) continue;
                    return new PECViolation(1, "Wire Gauge vs Load (PEC Art. 2.20 — branch-circuit conductor ampacity)",
                        PecViolationType.OverloadedConductor, node, ViolationSeverity.Critical,
                        $"Device '{node.Id}' draws {node.LoadAmps}A over a {edge.Gauge} conductor rated for {maxAmps}A.");
                }
            }
            return null;
        }

        /// <summary>PEC Rule 2 - Reverse Polarity (PEC Art. 2.00 — conductors land on their correspondingly marked terminals).</summary>
        public static PECViolation Rule2_ReversePolarity(ICircuitTopology graph)
        {
            foreach (var (node, edge) in PolarityMismatches(graph))
                return new PECViolation(2, "Reverse Polarity (PEC Art. 2.00 — polarity of connections)",
                    PecViolationType.ReversePolarity, node, ViolationSeverity.Critical,
                    $"Terminal '{node.Id}' expects {node.ExpectedPolarity} but is wired with a {edge.Conductor} conductor.");
            return null;
        }

        /// <summary>
        /// Every terminal wired with a conductor other than the one it is marked for, in edge
        /// order: Rule 2 reports the first. A grounding terminal accepts only the grounding
        /// conductor, so a line landed on the green screw is caught here too.
        /// </summary>
        public static IEnumerable<(CircuitNode node, CircuitEdge edge)> PolarityMismatches(ICircuitTopology graph)
        {
            if (graph == null) yield break;
            foreach (var edge in graph.Edges)
            {
                if (edge == null) continue;
                var mismatch = FindPolarityMismatch(FindNode(graph, edge.NodeAId), edge) ?? FindPolarityMismatch(FindNode(graph, edge.NodeBId), edge);
                if (mismatch != null) yield return (mismatch, edge);
            }
        }

        static CircuitNode FindPolarityMismatch(CircuitNode node, CircuitEdge edge)
        {
            if (node == null || node.ExpectedPolarity == TerminalPolarity.Unspecified) return null;
            bool phaseMismatch = node.ExpectedPolarity == TerminalPolarity.Phase && edge.Conductor != ConductorType.Phase;
            bool neutralMismatch = node.ExpectedPolarity == TerminalPolarity.Neutral && edge.Conductor != ConductorType.Neutral;
            // Only terminals check the grounding conductor: a ground busbar also carries the service bond.
            bool groundMismatch = node.Type == NodeType.Terminal && node.ExpectedPolarity == TerminalPolarity.Ground && edge.Conductor != ConductorType.Ground;
            return (phaseMismatch || neutralMismatch || groundMismatch) ? node : null;
        }

        /// <summary>PEC Rule 3 - Missing Ground (PEC Art. 2.50 — equipment grounding conductor required).</summary>
        public static PECViolation Rule3_MissingGround(ICircuitTopology graph)
        {
            if (graph == null) return null;
            foreach (var edge in graph.Edges) if (edge != null && edge.Conductor == ConductorType.Ground) return null;
            return new PECViolation(3, "Missing Ground (PEC Art. 2.50 — equipment grounding conductor required)",
                PecViolationType.MissingGround, FindPowerSource(graph), ViolationSeverity.Critical,
                "No equipment grounding conductor (Ground edge) found anywhere in the circuit.");
        }

        /// <summary>PEC Rule 4 - Unprotected Branch Circuit (PEC Art. 2.30 — overcurrent protection required).</summary>
        public static PECViolation Rule4_UnprotectedBranchCircuit(ICircuitTopology graph)
        {
            if (graph == null) return null;
            foreach (var node in graph.Nodes) if (node != null && node.Type == NodeType.Protection) return null;
            return new PECViolation(4, "Unprotected Branch Circuit (PEC Art. 2.30 — overcurrent protection required)",
                PecViolationType.UnprotectedCircuit, FindPowerSource(graph), ViolationSeverity.Critical,
                "No circuit breaker or fuse (Protection node) found in the circuit.");
        }

        /// <summary>PEC Rule 5 - Improper Breaker Sizing (PEC Art. 2.30 — OCPD rating vs conductor ampacity).</summary>
        public static PECViolation Rule5_ImproperBreakerSizing(ICircuitTopology graph)
        {
            if (graph == null) return null;
            foreach (var node in graph.Nodes)
            {
                if (node == null || node.Type != NodeType.Protection || node.BreakerRatingAmps <= 0f) continue;
                foreach (var edge in graph.Edges)
                {
                    if (edge == null || !EdgeTouches(edge, node.Id)) continue;
                    if (!WireAmpacityTable.TryGetValue(edge.Gauge, out float maxAmps) || node.BreakerRatingAmps <= maxAmps) continue;
                    return new PECViolation(5, "Improper Breaker Sizing (PEC Art. 2.30 — OCPD rating vs conductor ampacity)",
                        PecViolationType.OversizedBreaker, node, ViolationSeverity.Critical,
                        $"Breaker '{node.Id}' is rated {node.BreakerRatingAmps}A, exceeding the {maxAmps}A ampacity of the {edge.Gauge} conductor it protects.");
                }
            }
            return null;
        }

        /// <summary>
        /// PEC Rule 6 - Open Neutral (PEC Art. 3.0 — continuity of the grounded conductor). Skipped
        /// when no neutral busbar is modelled, rather than flagging every device.
        /// </summary>
        public static PECViolation Rule6_OpenNeutral(ICircuitTopology graph, bool deviceTerminals = false)
        {
            if (graph == null) return null;
            bool hasNeutralBusbar = graph.Nodes.Any(n => n != null && n.Type == NodeType.PanelBusbar && n.ExpectedPolarity == TerminalPolarity.Neutral);
            if (!hasNeutralBusbar) return null;
            foreach (var node in graph.Nodes)
            {
                if (node == null || node.Type != NodeType.Device) continue;
                if (HasNeutralReturnPath(graph, node.Id)) continue;
                if (deviceTerminals && MountedTerminals(graph, node.Id).Any(t => HasNeutralReturnPath(graph, t))) continue;
                return new PECViolation(6, "Open Neutral (PEC Art. 3.0 — continuity of the grounded conductor)",
                    PecViolationType.OpenNeutral, node, ViolationSeverity.Major,
                    $"Device '{node.Id}' has no continuous Neutral-conductor path back to the neutral busbar.");
            }
            return null;
        }

        static bool HasNeutralReturnPath(ICircuitTopology graph, string startNodeId)
        {
            var visited = new HashSet<string> { startNodeId };
            var queue = new Queue<string>();
            queue.Enqueue(startNodeId);
            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                var currentNode = FindNode(graph, currentId);
                if (currentNode != null && currentNode.Type == NodeType.PanelBusbar && currentNode.ExpectedPolarity == TerminalPolarity.Neutral) return true;
                foreach (var edge in graph.Edges)
                {
                    if (edge == null || edge.Conductor != ConductorType.Neutral || !EdgeTouches(edge, currentId)) continue;
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (visited.Add(neighborId)) queue.Enqueue(neighborId);
                }
            }
            return false;
        }

        /// <summary>Terminal nodes joined directly to a device (its own screws), one hop away.</summary>
        static IEnumerable<string> MountedTerminals(ICircuitTopology graph, string deviceId)
        {
            foreach (var edge in graph.Edges)
            {
                if (edge == null || !EdgeTouches(edge, deviceId)) continue;
                var other = FindNode(graph, edge.NodeAId == deviceId ? edge.NodeBId : edge.NodeAId);
                if (other != null && other.Type == NodeType.Terminal) yield return other.Id;
            }
        }

        static bool EdgeTouches(CircuitEdge edge, string nodeId) => edge.NodeAId == nodeId || edge.NodeBId == nodeId;

        static CircuitNode FindNode(ICircuitTopology graph, string nodeId)
        {
            foreach (var node in graph.Nodes) if (node != null && node.Id == nodeId) return node;
            return null;
        }

        static CircuitNode FindPowerSource(ICircuitTopology graph)
        {
            foreach (var node in graph.Nodes) if (node != null && node.IsPowerSource) return node;
            return null;
        }
    }
}
