// PEC article references in this file follow the commonly used numbering of PEC 2017 Part 1
// (Philippine Electrical Code, Rules 2.0/2.20/2.30/2.50/3.0 for wiring/branch circuits,
// overcurrent protection, grounding, and wiring methods respectively — the PH analogue of
// NEC 200/210/240/250/300). Verify against the specific PEC edition your institution has
// adopted before treating these as authoritative citations in graded feedback.

using System.Collections.Generic;
using System.Text;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using UnityEngine;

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

    /// <summary>How serious a <see cref="PECViolation"/> is. Only Critical blocks compliance (see <see cref="PECRuleEngine.IsCompliant"/>).</summary>
    public enum ViolationSeverity
    {
        Warning,
        Major,
        Critical
    }

    /// <summary>A single PEC rule violation found by <see cref="PECRuleEngine"/>.</summary>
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
    /// Checks a learner's wiring against six Philippine Electrical Code rules and reports
    /// violations for scoring, HUD feedback, and gating <see cref="CircuiTrain.FSM.CircuitStateMachine"/>'s
    /// LiveSafe transition (via <see cref="IPecComplianceChecker"/>).
    /// </summary>
    public class PECRuleEngine : MonoBehaviour, IPecComplianceChecker
    {
        /// <summary>
        /// Max continuous ampacity per AWG conductor size (PEC Art. 2.20 branch-circuit conductor
        /// ampacity). For Awg14/Awg12/Awg10 this is also the max standard overcurrent-protective-
        /// device rating for that conductor under the PEC/NEC "small conductor rule" (Art. 2.30),
        /// so Rule 1 and Rule 5 both read from this same table.
        /// </summary>
        private static readonly Dictionary<WireGauge, float> WireAmpacityTable = new Dictionary<WireGauge, float>
        {
            { WireGauge.Awg14, 15f },
            { WireGauge.Awg12, 20f },
            { WireGauge.Awg10, 30f },
            { WireGauge.Awg8, 40f },
            { WireGauge.Awg6, 55f },
        };

        private readonly List<PECViolation> lastViolations = new List<PECViolation>();

        /// <summary>
        /// Runs all six PEC rule checks against <paramref name="graph"/> and returns every
        /// violation found. Also caches the result for <see cref="GetViolationSummary"/>.
        /// </summary>
        public List<PECViolation> RunAllChecks(CircuitGraph graph)
        {
            lastViolations.Clear();

            if (graph == null)
            {
                Debug.LogWarning("[PECRuleEngine] RunAllChecks: no CircuitGraph provided.");
                return lastViolations;
            }

            AddIfViolation(CheckRule1_WireGaugeVsLoad(graph));
            AddIfViolation(CheckRule2_ReversePolarity(graph));
            AddIfViolation(CheckRule3_MissingGround(graph));
            AddIfViolation(CheckRule4_UnprotectedBranchCircuit(graph));
            AddIfViolation(CheckRule5_ImproperBreakerSizing(graph));
            AddIfViolation(CheckRule6_OpenNeutral(graph));

            Debug.Log($"[PECRuleEngine] RunAllChecks complete: {lastViolations.Count} violation(s) found.");
            return lastViolations;
        }

        private void AddIfViolation(PECViolation violation)
        {
            if (violation != null)
            {
                lastViolations.Add(violation);
            }
        }

        /// <summary>
        /// PEC Rule 1 - Wire Gauge vs Load (PEC Art. 2.20, branch-circuit conductor ampacity).
        /// Flags the first device whose declared load (<see cref="CircuitNode.LoadAmps"/>)
        /// exceeds the ampacity of a Phase conductor feeding it.
        /// </summary>
        public PECViolation CheckRule1_WireGaugeVsLoad(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            foreach (var node in graph.Nodes)
            {
                if (node.Type != NodeType.Device || node.LoadAmps <= 0f)
                {
                    continue;
                }

                foreach (var edge in graph.Edges)
                {
                    if (edge.Conductor != ConductorType.Phase || !EdgeTouches(edge, node.Id))
                    {
                        continue;
                    }

                    if (!WireAmpacityTable.TryGetValue(edge.Gauge, out float maxAmps) || node.LoadAmps <= maxAmps)
                    {
                        continue;
                    }

                    var violation = new PECViolation(
                        1,
                        "Wire Gauge vs Load (PEC Art. 2.20 — branch-circuit conductor ampacity)",
                        PecViolationType.OverloadedConductor,
                        node,
                        ViolationSeverity.Critical,
                        $"Device '{node.Id}' draws {node.LoadAmps}A over a {edge.Gauge} conductor rated for {maxAmps}A.");

                    Debug.LogWarning($"[PECRuleEngine] {violation}");
                    return violation;
                }
            }

            return null;
        }

        /// <summary>
        /// PEC Rule 2 - Reverse Polarity (PEC Art. 2.00, general wiring/identification —
        /// grounded/neutral and ungrounded/phase conductors must land on their correspondingly
        /// marked terminals). Flags the first Terminal whose <see cref="CircuitNode.ExpectedPolarity"/>
        /// doesn't match the conductor type of a wire landed on it.
        /// </summary>
        public PECViolation CheckRule2_ReversePolarity(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            foreach (var edge in graph.Edges)
            {
                var mismatch = FindPolarityMismatch(FindNode(graph, edge.NodeAId), edge)
                               ?? FindPolarityMismatch(FindNode(graph, edge.NodeBId), edge);

                if (mismatch == null)
                {
                    continue;
                }

                var violation = new PECViolation(
                    2,
                    "Reverse Polarity (PEC Art. 2.00 — polarity of connections)",
                    PecViolationType.ReversePolarity,
                    mismatch,
                    ViolationSeverity.Critical,
                    $"Terminal '{mismatch.Id}' expects {mismatch.ExpectedPolarity} but is wired with a {edge.Conductor} conductor.");

                Debug.LogWarning($"[PECRuleEngine] {violation}");
                return violation;
            }

            return null;
        }

        private static CircuitNode FindPolarityMismatch(CircuitNode node, CircuitEdge edge)
        {
            if (node == null || node.ExpectedPolarity == TerminalPolarity.Unspecified)
            {
                return null;
            }

            bool phaseMismatch = node.ExpectedPolarity == TerminalPolarity.Phase && edge.Conductor != ConductorType.Phase;
            bool neutralMismatch = node.ExpectedPolarity == TerminalPolarity.Neutral && edge.Conductor != ConductorType.Neutral;

            return (phaseMismatch || neutralMismatch) ? node : null;
        }

        /// <summary>
        /// PEC Rule 3 - Missing Ground (PEC Art. 2.50, Grounding — every branch circuit must
        /// include an equipment grounding conductor). Flags the whole circuit (anchored at its
        /// power source, if any) when no Ground-conductor edge exists at all.
        /// </summary>
        public PECViolation CheckRule3_MissingGround(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            foreach (var edge in graph.Edges)
            {
                if (edge.Conductor == ConductorType.Ground)
                {
                    return null;
                }
            }

            var violation = new PECViolation(
                3,
                "Missing Ground (PEC Art. 2.50 — equipment grounding conductor required)",
                PecViolationType.MissingGround,
                FindPowerSource(graph),
                ViolationSeverity.Critical,
                "No equipment grounding conductor (Ground edge) found anywhere in the circuit.");

            Debug.LogWarning($"[PECRuleEngine] {violation}");
            return violation;
        }

        /// <summary>
        /// PEC Rule 4 - Unprotected Branch Circuit (PEC Art. 2.30, Overcurrent Protection —
        /// every branch circuit must be protected by a breaker or fuse). Flags the circuit
        /// (anchored at its power source, if any) when no Protection node exists.
        /// </summary>
        public PECViolation CheckRule4_UnprotectedBranchCircuit(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            foreach (var node in graph.Nodes)
            {
                if (node.Type == NodeType.Protection)
                {
                    return null;
                }
            }

            var violation = new PECViolation(
                4,
                "Unprotected Branch Circuit (PEC Art. 2.30 — overcurrent protection required)",
                PecViolationType.UnprotectedCircuit,
                FindPowerSource(graph),
                ViolationSeverity.Critical,
                "No circuit breaker or fuse (Protection node) found in the circuit.");

            Debug.LogWarning($"[PECRuleEngine] {violation}");
            return violation;
        }

        /// <summary>
        /// PEC Rule 5 - Improper Breaker Sizing (PEC Art. 2.30 — an OCPD's rating must not
        /// exceed the ampacity of the conductor it protects). Flags the first Protection node
        /// whose <see cref="CircuitNode.BreakerRatingAmps"/> exceeds the ampacity of a conductor
        /// wired to it.
        /// </summary>
        public PECViolation CheckRule5_ImproperBreakerSizing(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            foreach (var node in graph.Nodes)
            {
                if (node.Type != NodeType.Protection || node.BreakerRatingAmps <= 0f)
                {
                    continue;
                }

                foreach (var edge in graph.Edges)
                {
                    if (!EdgeTouches(edge, node.Id))
                    {
                        continue;
                    }

                    if (!WireAmpacityTable.TryGetValue(edge.Gauge, out float maxAmps) || node.BreakerRatingAmps <= maxAmps)
                    {
                        continue;
                    }

                    var violation = new PECViolation(
                        5,
                        "Improper Breaker Sizing (PEC Art. 2.30 — OCPD rating vs conductor ampacity)",
                        PecViolationType.OversizedBreaker,
                        node,
                        ViolationSeverity.Critical,
                        $"Breaker '{node.Id}' is rated {node.BreakerRatingAmps}A, exceeding the {maxAmps}A ampacity of the {edge.Gauge} conductor it protects.");

                    Debug.LogWarning($"[PECRuleEngine] {violation}");
                    return violation;
                }
            }

            return null;
        }

        /// <summary>
        /// PEC Rule 6 - Open Neutral (PEC Art. 3.0, wiring methods — the grounded/neutral
        /// conductor must form a continuous return path back to the source). Walks Neutral-
        /// conductor edges outward from every Device node and flags the first one that never
        /// reaches a PanelBusbar node tagged <see cref="TerminalPolarity.Neutral"/>. If no such
        /// busbar is tagged anywhere in the graph, neutral topology isn't modeled for this
        /// scenario and the rule is skipped rather than flagging every device.
        /// </summary>
        public PECViolation CheckRule6_OpenNeutral(CircuitGraph graph)
        {
            if (graph == null)
            {
                return null;
            }

            bool hasNeutralBusbar = false;
            foreach (var node in graph.Nodes)
            {
                if (node.Type == NodeType.PanelBusbar && node.ExpectedPolarity == TerminalPolarity.Neutral)
                {
                    hasNeutralBusbar = true;
                    break;
                }
            }

            if (!hasNeutralBusbar)
            {
                return null;
            }

            foreach (var node in graph.Nodes)
            {
                if (node.Type != NodeType.Device || HasNeutralReturnPath(graph, node.Id))
                {
                    continue;
                }

                var violation = new PECViolation(
                    6,
                    "Open Neutral (PEC Art. 3.0 — continuity of the grounded conductor)",
                    PecViolationType.OpenNeutral,
                    node,
                    ViolationSeverity.Major,
                    $"Device '{node.Id}' has no continuous Neutral-conductor path back to the neutral busbar.");

                Debug.LogWarning($"[PECRuleEngine] {violation}");
                return violation;
            }

            return null;
        }

        private static bool HasNeutralReturnPath(CircuitGraph graph, string startNodeId)
        {
            var visited = new HashSet<string> { startNodeId };
            var queue = new Queue<string>();
            queue.Enqueue(startNodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                var currentNode = FindNode(graph, currentId);
                if (currentNode != null && currentNode.Type == NodeType.PanelBusbar && currentNode.ExpectedPolarity == TerminalPolarity.Neutral)
                {
                    return true;
                }

                foreach (var edge in graph.Edges)
                {
                    if (edge.Conductor != ConductorType.Neutral || !EdgeTouches(edge, currentId))
                    {
                        continue;
                    }

                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (visited.Add(neighborId))
                    {
                        queue.Enqueue(neighborId);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// <see cref="IPecComplianceChecker"/> implementation. Runs all six rules and reports
        /// compliant only if none of them are Critical, filling <paramref name="violationSummary"/>
        /// with <see cref="GetViolationSummary"/> when not.
        /// </summary>
        public bool CheckCompliance(CircuitGraph graph, out string violationSummary)
        {
            bool compliant = IsCompliant(graph);
            violationSummary = compliant ? string.Empty : GetViolationSummary();
            return compliant;
        }

        /// <summary>
        /// Returns true only if <paramref name="graph"/> has no Critical-severity PEC
        /// violations. Major/Warning violations are still recorded by <see cref="RunAllChecks"/>
        /// but don't block compliance.
        /// </summary>
        public bool IsCompliant(CircuitGraph graph)
        {
            foreach (var violation in RunAllChecks(graph))
            {
                if (violation.Severity == ViolationSeverity.Critical)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Formats the violations found by the most recent <see cref="RunAllChecks"/> call into
        /// a multi-line string suitable for HUD display.
        /// </summary>
        public string GetViolationSummary()
        {
            if (lastViolations.Count == 0)
            {
                return "No PEC violations detected.";
            }

            var summary = new StringBuilder();
            summary.AppendLine($"{lastViolations.Count} PEC violation(s) found:");

            foreach (var violation in lastViolations)
            {
                summary.AppendLine(violation.ToString());
            }

            return summary.ToString();
        }

        private static bool EdgeTouches(CircuitEdge edge, string nodeId)
        {
            return edge.NodeAId == nodeId || edge.NodeBId == nodeId;
        }

        private static CircuitNode FindNode(CircuitGraph graph, string nodeId)
        {
            foreach (var node in graph.Nodes)
            {
                if (node.Id == nodeId)
                {
                    return node;
                }
            }

            return null;
        }

        private static CircuitNode FindPowerSource(CircuitGraph graph)
        {
            foreach (var node in graph.Nodes)
            {
                if (node.IsPowerSource)
                {
                    return node;
                }
            }

            return null;
        }
    }
}
