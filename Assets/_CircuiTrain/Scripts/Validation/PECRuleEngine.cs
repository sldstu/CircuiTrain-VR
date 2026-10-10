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
    // PECViolation, PecViolationType and ViolationSeverity live in CircuiTrain.Circuits
    // (PecRules.cs) with the pure rule implementations this component logs and caches.

    /// <summary>
    /// Checks a learner's wiring against six Philippine Electrical Code rules and reports
    /// violations for scoring, HUD feedback, and gating <see cref="CircuiTrain.FSM.CircuitStateMachine"/>'s
    /// LiveSafe transition (via <see cref="IPecComplianceChecker"/>).
    /// </summary>
    public class PECRuleEngine : MonoBehaviour, IPecComplianceChecker
    {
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
            var violation = PecRules.Rule1_WireGaugeVsLoad(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

            return violation;
        }

        /// <summary>
        /// PEC Rule 2 - Reverse Polarity (PEC Art. 2.00, general wiring/identification —
        /// grounded/neutral and ungrounded/phase conductors must land on their correspondingly
        /// marked terminals). Flags the first Terminal whose <see cref="CircuitNode.ExpectedPolarity"/>
        /// doesn't match the conductor type of a wire landed on it.
        /// </summary>
        public PECViolation CheckRule2_ReversePolarity(CircuitGraph graph)
        {
            var violation = PecRules.Rule2_ReversePolarity(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

            return violation;
        }

        /// <summary>
        /// PEC Rule 3 - Missing Ground (PEC Art. 2.50, Grounding — every branch circuit must
        /// include an equipment grounding conductor). Flags the whole circuit (anchored at its
        /// power source, if any) when no Ground-conductor edge exists at all.
        /// </summary>
        public PECViolation CheckRule3_MissingGround(CircuitGraph graph)
        {
            var violation = PecRules.Rule3_MissingGround(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

            return violation;
        }

        /// <summary>
        /// PEC Rule 4 - Unprotected Branch Circuit (PEC Art. 2.30, Overcurrent Protection —
        /// every branch circuit must be protected by a breaker or fuse). Flags the circuit
        /// (anchored at its power source, if any) when no Protection node exists.
        /// </summary>
        public PECViolation CheckRule4_UnprotectedBranchCircuit(CircuitGraph graph)
        {
            var violation = PecRules.Rule4_UnprotectedBranchCircuit(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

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
            var violation = PecRules.Rule5_ImproperBreakerSizing(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

            return violation;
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
            var violation = PecRules.Rule6_OpenNeutral(graph);
            if (violation != null)
            {
                Debug.LogWarning($"[PECRuleEngine] {violation}");
            }

            return violation;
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
    }
}
