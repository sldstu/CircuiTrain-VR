using System;
using System.Collections.Generic;
using System.Text;
using CircuiTrain.Graph;

namespace CircuiTrain.Tutorial
{
    /// <summary>One PEC rule, as it came out of a single validation pass.</summary>
    public struct RuleResult
    {
        public int Number;
        public string Name;
        public bool Passed;
        public string FaultNodeId;
        public string Details;
    }

    /// <summary>
    /// Everything one validation cycle did, in causal order: what the learner changed, what the
    /// graph became, where the traversal reached, how each rule voted, and which way the state
    /// machine moved. Explain Mode animates this; the decision log writes it out as data.
    /// </summary>
    public class ValidationTrace
    {
        /// <summary>The six rules, in the order <see cref="CircuiTrain.Validation.PECRuleEngine"/> runs them.</summary>
        public static readonly string[] RuleNames =
        {
            "Wire Gauge vs Load",
            "Reverse Polarity",
            "Missing Ground",
            "Unprotected Circuit",
            "Improper Breaker Sizing",
            "Open Neutral"
        };

        public DateTime Timestamp;

        /// <summary>What the learner did to trigger this pass, e.g. "WIRE ADDED  hot -> OUT_NEU".</summary>
        public string Cause = "VALIDATE";

        public int NodeCount;
        public int EdgeCount;
        public int ReachableCount;
        public int PathCount;

        /// <summary>Node ids in the order the breadth-first search discovered them.</summary>
        public readonly List<string> BfsOrder = new List<string>();

        /// <summary>The graph as it stood, for drawing over the house.</summary>
        public readonly List<MissionEdge> Edges = new List<MissionEdge>();

        public RuleResult[] Rules = new RuleResult[6];

        public CircuitState PreviousState;
        public CircuitState NewState;

        /// <summary>What the state machine said caused the transition, or null.</summary>
        public string TransitionReason;

        public int ViolationCount;

        /// <summary>Harness-style descriptor, e.g. "ReversePolarity" or "none".</summary>
        public string ViolationSummary = "none";

        /// <summary>Wall-clock cost of the whole chain, for the Results chapter.</summary>
        public double Milliseconds;

        /// <summary>The log line for this cycle, in the format the Results chapter expects.</summary>
        public string ToLogEntry()
        {
            var text = new StringBuilder();
            text.Append(Timestamp.ToString("HH:mm:ss")).Append("  ").AppendLine(Cause);
            text.Append("          graph: ").Append(NodeCount).Append(" nodes, ").Append(EdgeCount)
                .Append(" edges | BFS reached ").Append(ReachableCount)
                .Append(" | DFS paths to neutral: ").Append(PathCount).AppendLine();

            var failed = new List<string>();
            foreach (var rule in Rules)
            {
                if (!rule.Passed)
                {
                    failed.Add($"PEC-{rule.Number:00} {rule.Name.Replace(" ", string.Empty)}");
                }
            }

            text.Append("          rules evaluated: ").Append(Rules.Length)
                .Append(" | violations: ").Append(ViolationCount);
            if (failed.Count > 0)
            {
                text.Append(" (").Append(string.Join(", ", failed.ToArray())).Append(')');
            }

            text.AppendLine();
            text.Append("          state: ").Append(PreviousState).Append(" -> ").Append(NewState)
                .Append("  [").Append(Milliseconds.ToString("F1")).Append("ms]");
            return text.ToString();
        }
    }
}
