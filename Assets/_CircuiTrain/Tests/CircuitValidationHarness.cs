// Validation test harness for the CircuiTrain circuit-validation stack
// (CircuitGraph BFS/DFS traversal -> PECRuleEngine -> CircuitStateMachine).
//
// Deliberately dependency-free: no Unity Test Framework, no NUnit, no assemblies to set up.
// Every case builds a small circuit in code, pushes it through all three layers, and compares
// the resulting FSM state and PEC violation against a declared expectation. Run it from
// CircuiTrain > Run Validation Tests; results print to the Console and are written to
// Assets/_CircuiTrain/Tests/validation_results.txt for the manuscript.
//
// Editor-only (it uses UnityEditor for the menu item and asset refresh), so the whole file is
// fenced with UNITY_EDITOR to keep player builds compiling even though it lives outside an
// Editor/ folder.

#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>
    /// Runs a fixed suite of hand-built circuits through the full validation stack and reports
    /// expected-vs-actual results as a table.
    ///
    /// State vocabulary note (important when reading the table): the FSM models three states, not
    /// four. A topology hazard (short circuit / ground fault, found by <see cref="CircuitGraph"/>'s
    /// BFS) and a PEC rule fault (found by <see cref="PECRuleEngine"/> and applied by
    /// <see cref="CircuitStateMachine"/> as a downgrade of an otherwise-safe circuit) both land on
    /// <see cref="CircuitState.LiveHazardous"/>. The two are told apart by the VIOLATION columns:
    /// a "Topology:" prefix means the BFS caught it before the rule engine was consulted.
    /// </summary>
    public static class CircuitValidationHarness
    {
        private const string ResultsAssetPath = "Assets/_CircuiTrain/Tests/validation_results.txt";

        // Column widths for the fixed-width results table.
        private const int NameWidth = 34;
        private const int StateWidth = 13;
        private const int ViolationWidth = 24;

        /// <summary>One declared scenario: how to build it, and what the stack should say about it.</summary>
        private sealed class ValidationCase
        {
            public string Name;
            /// <summary>Instructor-facing description of the wiring being modelled.</summary>
            public string Scenario;
            /// <summary>SAFE / HAZARD / FAULT — the training vocabulary the state maps onto.</summary>
            public string ExpectedClass;
            public CircuitState ExpectedState;
            /// <summary>Expected violation descriptor: a PecViolationType name, "Topology:...", or "none".</summary>
            public string ExpectedViolation;
            /// <summary>Set when this case documents a rule the engine does not implement yet; such a case is expected to fail.</summary>
            public string KnownGap;
            public Action<CircuitGraph> Build;
        }

        /// <summary>What actually happened when a <see cref="ValidationCase"/> was executed.</summary>
        private sealed class ValidationResult
        {
            public ValidationCase Case;
            public string ActualState;
            public string ActualViolation;
            public bool Passed;
            /// <summary>Traversal + fault detail lines shown under the table.</summary>
            public string Detail;
        }

        [MenuItem("CircuiTrain/Run Validation Tests")]
        public static void RunValidationTests()
        {
            var cases = BuildCases();
            var results = new List<ValidationResult>(cases.Count);

            // CircuitGraph, PECRuleEngine and CircuitStateMachine all log verbosely on every
            // operation. Silence the logger for the duration of the run so the results table
            // isn't buried under a few hundred construction/validation lines, then restore it.
            bool loggingWasEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                foreach (var validationCase in cases)
                {
                    results.Add(RunCase(validationCase));
                }
            }
            finally
            {
                Debug.unityLogger.logEnabled = loggingWasEnabled;
            }

            int passed = results.Count(r => r.Passed);
            var gapFailures = results.Where(r => !r.Passed && r.Case.KnownGap != null).ToList();
            var realFailures = results.Where(r => !r.Passed && r.Case.KnownGap == null).ToList();

            // Logged as separate entries: Unity's console truncates very long single messages.
            string table = BuildHeaderAndTable(results);
            string detail = BuildDetailSection(results);
            string notes = BuildNotesSection(gapFailures);

            Debug.Log(table);
            Debug.Log(detail);
            if (notes.Length > 0)
            {
                Debug.Log(notes);
            }

            if (realFailures.Count > 0)
            {
                Debug.LogError($"[CircuitValidationHarness] {realFailures.Count} undocumented failure(s): " +
                               string.Join(", ", realFailures.Select(r => r.Case.Name)));
            }
            else if (gapFailures.Count > 0)
            {
                Debug.LogWarning($"[CircuitValidationHarness] {passed}/{results.Count} passed. " +
                                 $"The {gapFailures.Count} failing case(s) are documented coverage gaps in PECRuleEngine, not regressions — see the NOTES section of the report.");
            }

            WriteReportFile(table + detail + notes);
        }

        // -- Test execution --------------------------------------------------------------------

        /// <summary>
        /// Builds the scenario on a throwaway GameObject carrying all three components, runs the
        /// BFS/DFS traversals, the rule engine and the FSM over it, and scores the outcome.
        /// </summary>
        private static ValidationResult RunCase(ValidationCase validationCase)
        {
            var result = new ValidationResult { Case = validationCase };
            var host = new GameObject($"__ValidationHarness_{validationCase.Name}")
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                var graph = host.AddComponent<CircuitGraph>();
                var ruleEngine = host.AddComponent<PECRuleEngine>();
                var stateMachine = host.AddComponent<CircuitStateMachine>();

                // circuitGraph / pecComplianceCheckerSource are [SerializeField] private, so wire
                // them the same way the Inspector would.
                var serializedFsm = new SerializedObject(stateMachine);
                serializedFsm.FindProperty("circuitGraph").objectReferenceValue = graph;
                serializedFsm.FindProperty("pecComplianceCheckerSource").objectReferenceValue = ruleEngine;
                serializedFsm.ApplyModifiedPropertiesWithoutUndo();

                // Unity doesn't send Awake to a plain MonoBehaviour in edit mode, and the FSM
                // populates its state-handler table there. Calling it directly is idempotent.
                InvokeAwake(stateMachine);

                validationCase.Build(graph);

                // -- Layer 1: graph traversal (BFS connectivity, DFS path enumeration, BFS validate)
                var source = graph.Nodes.FirstOrDefault(n => n.IsPowerSource);
                var destination = graph.Nodes.FirstOrDefault(
                    n => n.Type == NodeType.PanelBusbar && n.ExpectedPolarity == TerminalPolarity.Neutral);

                int reachableCount = source != null ? graph.GetConnectedNodes(source.Id).Count : 0;
                int pathCount = source != null && destination != null
                    ? graph.FindAllPaths(source.Id, destination.Id).Count
                    : 0;

                CircuitState topologyState = graph.ValidateCircuit();
                string topologyMessage = graph.LastFaultMessage;

                // -- Layer 2: PEC rule engine (copied — RunAllChecks returns its internal list,
                // which the FSM's own compliance check below will clear and refill).
                var violations = new List<PECViolation>(ruleEngine.RunAllChecks(graph));

                // -- Layer 3: FSM transition, which re-validates and applies the PEC gate.
                stateMachine.TriggerConnectionEvent();

                result.ActualState = stateMachine.CurrentState.ToString();
                result.ActualViolation = DescribeViolations(violations, topologyState, topologyMessage);
                result.Passed = result.ActualState == validationCase.ExpectedState.ToString()
                                && result.ActualViolation == validationCase.ExpectedViolation;

                var detail = new StringBuilder();
                detail.AppendLine($"  scenario     : {validationCase.Scenario}");
                detail.AppendLine($"  expected     : {validationCase.ExpectedClass} ({validationCase.ExpectedState}) / {validationCase.ExpectedViolation}");
                detail.AppendLine($"  graph        : {graph.Nodes.Count} nodes, {graph.Edges.Count} wires; " +
                                  $"BFS reached {reachableCount} node(s) from source; DFS found {pathCount} path(s) to the neutral busbar");
                detail.AppendLine($"  topology BFS : {topologyState}{(string.IsNullOrEmpty(topologyMessage) ? string.Empty : $" — {topologyMessage}")}");
                detail.AppendLine($"  PEC engine   : {(violations.Count == 0 ? "no violations" : string.Join("; ", violations.Select(v => v.ToString())))}");
                detail.AppendLine($"  FSM state    : {stateMachine.CurrentState}" +
                                  $"{(string.IsNullOrEmpty(stateMachine.LastFaultMessage) ? string.Empty : $" — {stateMachine.LastFaultMessage.TrimEnd()}")}");
                if (validationCase.KnownGap != null)
                {
                    detail.AppendLine($"  KNOWN GAP    : {validationCase.KnownGap}");
                }

                result.Detail = detail.ToString();
            }
            catch (Exception exception)
            {
                result.ActualState = "EXCEPTION";
                result.ActualViolation = exception.GetType().Name;
                result.Passed = false;
                result.Detail = $"  EXCEPTION    : {exception}\n";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }

            return result;
        }

        private static void InvokeAwake(MonoBehaviour behaviour)
        {
            var awake = behaviour.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            awake?.Invoke(behaviour, null);
        }

        /// <summary>
        /// Collapses a run into a single comparable descriptor: the PEC violation type(s) if the
        /// rule engine found any, otherwise the topology fault that the BFS caught before the rule
        /// engine was ever consulted, otherwise "none".
        /// </summary>
        private static string DescribeViolations(IReadOnlyList<PECViolation> violations, CircuitState topologyState, string topologyMessage)
        {
            if (violations.Count > 0)
            {
                return string.Join("+", violations.Select(v => v.ViolationType.ToString()).OrderBy(t => t, StringComparer.Ordinal));
            }

            if (topologyState != CircuitState.LiveHazardous)
            {
                return "none";
            }

            string message = topologyMessage ?? string.Empty;
            if (message.IndexOf("Short circuit", StringComparison.Ordinal) >= 0)
            {
                return "Topology:ShortCircuit";
            }

            return message.IndexOf("Ground fault", StringComparison.Ordinal) >= 0
                ? "Topology:GroundFault"
                : "Topology:Unknown";
        }

        // -- Reporting -------------------------------------------------------------------------

        private static string BuildHeaderAndTable(List<ValidationResult> results)
        {
            int passed = results.Count(r => r.Passed);
            var report = new StringBuilder();

            report.AppendLine("================================================================================");
            report.AppendLine("CircuiTrain-VR — Circuit Validation Test Harness");
            report.AppendLine($"Run: {DateTime.Now:yyyy-MM-dd HH:mm:ss}   Unity {Application.unityVersion}");
            report.AppendLine("Stack under test: CircuitGraph (BFS/DFS) -> PECRuleEngine (6 rules) -> CircuitStateMachine");
            report.AppendLine("================================================================================");
            report.AppendLine();
            report.AppendLine("State vocabulary: the FSM has three states. SAFE = LiveSafe. Both HAZARD and FAULT");
            report.AppendLine("map to LiveHazardous; a \"Topology:\" violation means the graph BFS caught the fault");
            report.AppendLine("(HAZARD) before the rule engine ran, otherwise a PEC rule produced it (FAULT).");
            report.AppendLine("OpenNeutral is severity Major, which by design does not block a LiveSafe transition.");
            report.AppendLine();

            report.AppendLine(FormatRow("TEST NAME", "EXPECTED STATE", "ACTUAL STATE", "EXPECTED VIOLATION", "ACTUAL VIOLATION", "RESULT"));
            report.AppendLine(new string('-', NameWidth + StateWidth * 2 + ViolationWidth * 2 + 5 * 3 + 6));

            foreach (var result in results)
            {
                report.AppendLine(FormatRow(
                    result.Case.Name,
                    result.Case.ExpectedState.ToString(),
                    result.ActualState,
                    result.Case.ExpectedViolation,
                    result.ActualViolation,
                    result.Passed ? "PASS" : "FAIL"));
            }

            report.AppendLine();
            report.AppendLine($"{passed}/{results.Count} passed");

            var gapFailures = results.Where(r => !r.Passed && r.Case.KnownGap != null).ToList();
            if (gapFailures.Count > 0)
            {
                report.AppendLine($"({gapFailures.Count} of the failure(s) are documented coverage gaps in PECRuleEngine — see NOTES.)");
            }

            return report.ToString();
        }

        private static string BuildDetailSection(List<ValidationResult> results)
        {
            var section = new StringBuilder();
            section.AppendLine();
            section.AppendLine("--------------------------------------------------------------------------------");
            section.AppendLine("PER-CASE DETAIL");
            section.AppendLine("--------------------------------------------------------------------------------");

            foreach (var result in results)
            {
                section.AppendLine($"{result.Case.Name} — {(result.Passed ? "PASS" : "FAIL")}");
                section.Append(result.Detail);
                section.AppendLine();
            }

            return section.ToString();
        }

        private static string BuildNotesSection(List<ValidationResult> gapFailures)
        {
            if (gapFailures.Count == 0)
            {
                return string.Empty;
            }

            var section = new StringBuilder();
            section.AppendLine("--------------------------------------------------------------------------------");
            section.AppendLine("NOTES — RULES NOT YET IMPLEMENTED BY PECRuleEngine");
            section.AppendLine("--------------------------------------------------------------------------------");
            section.AppendLine("These cases encode the electrically correct expectation, so they fail against the");
            section.AppendLine("current engine. They are scope findings for the next iteration, not regressions:");
            section.AppendLine();

            foreach (var failure in gapFailures)
            {
                section.AppendLine($"* {failure.Case.Name}");
                section.AppendLine($"    expected {failure.Case.ExpectedState} / {failure.Case.ExpectedViolation}, " +
                                   $"got {failure.ActualState} / {failure.ActualViolation}");
                section.AppendLine($"    {failure.Case.KnownGap}");
                section.AppendLine();
            }

            return section.ToString();
        }

        private static string FormatRow(string name, string expectedState, string actualState, string expectedViolation, string actualViolation, string outcome)
        {
            return $"{Fit(name, NameWidth)} | {Fit(expectedState, StateWidth)} | {Fit(actualState, StateWidth)} | " +
                   $"{Fit(expectedViolation, ViolationWidth)} | {Fit(actualViolation, ViolationWidth)} | {outcome}";
        }

        private static string Fit(string value, int width)
        {
            value ??= string.Empty;
            if (value.Length > width)
            {
                return value.Substring(0, width - 1) + ".";
            }

            return value.PadRight(width);
        }

        private static void WriteReportFile(string report)
        {
            try
            {
                string absolutePath = Path.Combine(Directory.GetCurrentDirectory(), ResultsAssetPath);
                string directory = Path.GetDirectoryName(absolutePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(absolutePath, report);
                AssetDatabase.ImportAsset(ResultsAssetPath);
                Debug.Log($"[CircuitValidationHarness] Results written to {ResultsAssetPath}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[CircuitValidationHarness] Could not write '{ResultsAssetPath}': {exception.Message}");
            }
        }

        // -- Scenarios -------------------------------------------------------------------------

        private static List<ValidationCase> BuildCases()
        {
            return new List<ValidationCase>
            {
                new ValidationCase
                {
                    Name = "T01 Correct outlet wiring",
                    Scenario = "20A breaker, Awg12 branch, 10A load, hot/neutral on their own terminals, ground run + enclosure bond",
                    ExpectedClass = "SAFE",
                    ExpectedState = CircuitState.LiveSafe,
                    ExpectedViolation = "none",
                    Build = g => BuildOutletCircuit(g)
                },
                new ValidationCase
                {
                    Name = "T02 Hot to neutral, no load",
                    Scenario = "Correct outlet plus a bolted phase-to-neutral connection at the breaker — dead short",
                    ExpectedClass = "HAZARD",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "Topology:ShortCircuit",
                    Build = g =>
                    {
                        BuildOutletCircuit(g);
                        Wire(g, "BRK", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);
                    }
                },
                new ValidationCase
                {
                    Name = "T03 Live/neutral swapped at outlet",
                    Scenario = "Hot landed on the silver (neutral) screw and neutral on the brass (hot) screw",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "ReversePolarity",
                    Build = BuildReversedPolarityOutlet
                },
                new ValidationCase
                {
                    Name = "T04 Ground conductor missing",
                    Scenario = "Correct outlet with the equipment grounding conductor omitted entirely",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "MissingGround",
                    Build = g =>
                    {
                        BuildOutletCircuit(g);
                        g.RemoveEdge("OUT_GND", "BUS_G");
                        g.RemoveEdge("ENCL", "OUT_GND");
                    }
                },
                new ValidationCase
                {
                    Name = "T05 Ground not bonded to enclosure",
                    Scenario = "Ground run present back to the panel, but the enclosure bonding jumper is missing",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "MissingGround",
                    KnownGap = "CheckRule3_MissingGround only tests whether ANY Ground-conductor edge exists in the graph. " +
                               "It does not verify that the grounding conductor is bonded to the enclosure/box, so an " +
                               "unbonded metal enclosure reads as compliant. Detecting this needs a bonding check " +
                               "(e.g. every enclosure node must have a Ground path to the ground busbar).",
                    Build = g =>
                    {
                        BuildOutletCircuit(g);
                        g.RemoveEdge("ENCL", "OUT_GND");
                    }
                },
                new ValidationCase
                {
                    Name = "T06 Conductor too small for load",
                    Scenario = "24A appliance fed by an Awg14 branch conductor rated 15A",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "OverloadedConductor",
                    Build = g =>
                    {
                        BuildOutletCircuit(g, loadAmps: 24f);
                        g.RemoveEdge("OUT_HOT", "LOAD");
                        Wire(g, "OUT_HOT", "LOAD", ConductorType.Phase, WireGauge.Awg14);
                    }
                },
                new ValidationCase
                {
                    Name = "T07 Total load exceeds breaker",
                    Scenario = "Two outlets drawing 14A + 12A = 26A on one 20A breaker, all conductors Awg12",
                    ExpectedClass = "HAZARD",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "OverloadedConductor",
                    KnownGap = "PECRuleEngine has no aggregate-demand rule. CheckRule1_WireGaugeVsLoad compares each " +
                               "device's LoadAmps against its own conductor individually (14A and 12A each clear Awg12's " +
                               "20A), and CheckRule5_ImproperBreakerSizing compares the breaker rating against conductor " +
                               "ampacity, never against connected load. Detecting this needs a new rule summing " +
                               "LoadAmps per protected branch and comparing to BreakerRatingAmps.",
                    Build = g => BuildMultiOutletBranch(g, firstLoadAmps: 14f, secondLoadAmps: 12f)
                },
                new ValidationCase
                {
                    Name = "T08 Lighting, switch in live leg",
                    Scenario = "15A lighting circuit, Awg14, switch inserted in the ungrounded conductor ahead of the lamp",
                    ExpectedClass = "SAFE",
                    ExpectedState = CircuitState.LiveSafe,
                    ExpectedViolation = "none",
                    Build = BuildSwitchedLightingCircuit
                },
                new ValidationCase
                {
                    Name = "T09 Switch in the neutral leg",
                    Scenario = "Same lighting circuit with the switch moved into the grounded conductor — switched neutral",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    // The engine surfaces switched-neutral through Rule 2: the switch terminals are
                    // declared Phase-polarity, so landing a Neutral conductor on them is a mismatch.
                    ExpectedViolation = "ReversePolarity",
                    Build = BuildSwitchedNeutralLightingCircuit
                },
                new ValidationCase
                {
                    Name = "T10 Multi-outlet branch in rating",
                    Scenario = "Two daisy-chained outlets drawing 6A + 5A on a 20A Awg12 branch circuit",
                    ExpectedClass = "SAFE",
                    ExpectedState = CircuitState.LiveSafe,
                    ExpectedViolation = "none",
                    Build = g => BuildMultiOutletBranch(g, firstLoadAmps: 6f, secondLoadAmps: 5f)
                },
                new ValidationCase
                {
                    Name = "T11 No overcurrent protection",
                    Scenario = "Outlet fed straight off the line busbar with no breaker or fuse in the branch",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "UnprotectedCircuit",
                    Build = BuildUnprotectedOutletCircuit
                },
                new ValidationCase
                {
                    Name = "T12 Breaker oversized for wire",
                    Scenario = "30A breaker protecting Awg14 conductors rated 15A",
                    ExpectedClass = "FAULT",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "OversizedBreaker",
                    Build = g =>
                    {
                        BuildOutletCircuit(g, breakerAmps: 30f);
                        g.RemoveEdge("BUS_L", "BRK");
                        g.RemoveEdge("BRK", "OUT_HOT");
                        Wire(g, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg14);
                        Wire(g, "BRK", "OUT_HOT", ConductorType.Phase, WireGauge.Awg14);
                    }
                },
                new ValidationCase
                {
                    Name = "T13 Neutral open at the panel",
                    Scenario = "Outlet neutral never lands on the neutral busbar — Major severity, so LiveSafe stands",
                    ExpectedClass = "SAFE (with Major violation)",
                    ExpectedState = CircuitState.LiveSafe,
                    ExpectedViolation = "OpenNeutral",
                    Build = g =>
                    {
                        BuildOutletCircuit(g);
                        g.RemoveEdge("OUT_NEU", "BUS_N");
                    }
                },
                new ValidationCase
                {
                    Name = "T14 Incomplete circuit, no return",
                    Scenario = "Breaker and hot terminal wired, nothing connected onward — open circuit",
                    ExpectedClass = "POWER OFF",
                    ExpectedState = CircuitState.PowerOff,
                    ExpectedViolation = "none",
                    Build = BuildOpenCircuit
                },
                new ValidationCase
                {
                    Name = "T15 Energized appliance enclosure",
                    Scenario = "Correct outlet plus a fault bonding the live appliance frame onto the grounding conductor",
                    ExpectedClass = "HAZARD",
                    ExpectedState = CircuitState.LiveHazardous,
                    ExpectedViolation = "Topology:GroundFault",
                    Build = g =>
                    {
                        BuildOutletCircuit(g);
                        Wire(g, "LOAD", "ENCL", ConductorType.Ground, WireGauge.Awg12);
                    }
                }
            };
        }

        /// <summary>
        /// The canonical correct branch circuit every outlet scenario starts from: panel busbars,
        /// a breaker, a three-terminal outlet, an appliance, and a grounding conductor bonded to
        /// the enclosure. Variants mutate it via RemoveEdge/Wire.
        /// </summary>
        private static void BuildOutletCircuit(CircuitGraph graph, float loadAmps = 10f, float breakerAmps = 20f)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: breakerAmps);
            Node(graph, "OUT_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "OUT_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "OUT_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);
            Node(graph, "LOAD", NodeType.Device, loadAmps: loadAmps);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "BRK", "OUT_HOT", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "OUT_HOT", "LOAD", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "LOAD", "OUT_NEU", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_NEU", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg12);
            Wire(graph, "ENCL", "OUT_GND", ConductorType.Ground, WireGauge.Awg12);
        }

        private static void BuildReversedPolarityOutlet(CircuitGraph graph)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: 20f);
            Node(graph, "OUT_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "OUT_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "OUT_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);
            Node(graph, "LOAD", NodeType.Device, loadAmps: 10f);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "BRK", "OUT_NEU", ConductorType.Phase, WireGauge.Awg12);   // hot on the neutral screw
            Wire(graph, "OUT_NEU", "LOAD", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "LOAD", "OUT_HOT", ConductorType.Neutral, WireGauge.Awg12); // neutral on the hot screw
            Wire(graph, "OUT_HOT", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg12);
            Wire(graph, "ENCL", "OUT_GND", ConductorType.Ground, WireGauge.Awg12);
        }

        private static void BuildUnprotectedOutletCircuit(CircuitGraph graph)
        {
            AddPanel(graph);
            Node(graph, "OUT_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "OUT_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "OUT_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);
            Node(graph, "LOAD", NodeType.Device, loadAmps: 10f);

            Wire(graph, "BUS_L", "OUT_HOT", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "OUT_HOT", "LOAD", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "LOAD", "OUT_NEU", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_NEU", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg12);
            Wire(graph, "ENCL", "OUT_GND", ConductorType.Ground, WireGauge.Awg12);
        }

        private static void BuildOpenCircuit(CircuitGraph graph)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: 20f);
            Node(graph, "OUT_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "OUT_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "OUT_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "BRK", "OUT_HOT", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "OUT_NEU", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "OUT_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg12);
            Wire(graph, "ENCL", "OUT_GND", ConductorType.Ground, WireGauge.Awg12);
        }

        private static void BuildMultiOutletBranch(CircuitGraph graph, float firstLoadAmps, float secondLoadAmps)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: 20f);
            Node(graph, "O1_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "O1_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "O1_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "O2_HOT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "O2_NEU", NodeType.Terminal, polarity: TerminalPolarity.Neutral);
            Node(graph, "O2_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "LOAD_1", NodeType.Device, loadAmps: firstLoadAmps);
            Node(graph, "LOAD_2", NodeType.Device, loadAmps: secondLoadAmps);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "BRK", "O1_HOT", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "O1_HOT", "LOAD_1", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "LOAD_1", "O1_NEU", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "O1_NEU", "BUS_N", ConductorType.Neutral, WireGauge.Awg12);

            // Second outlet daisy-chained off the first.
            Wire(graph, "O1_HOT", "O2_HOT", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "O2_HOT", "LOAD_2", ConductorType.Phase, WireGauge.Awg12);
            Wire(graph, "LOAD_2", "O2_NEU", ConductorType.Neutral, WireGauge.Awg12);
            Wire(graph, "O2_NEU", "O1_NEU", ConductorType.Neutral, WireGauge.Awg12);

            Wire(graph, "O1_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg12);
            Wire(graph, "O2_GND", "O1_GND", ConductorType.Ground, WireGauge.Awg12);
        }

        private static void BuildSwitchedLightingCircuit(CircuitGraph graph)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: 15f);
            // Switch terminals are declared Phase-polarity: a switch belongs in the ungrounded leg.
            Node(graph, "SW_IN", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "SW_OUT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "FIX_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);
            Node(graph, "LAMP", NodeType.Device, loadAmps: 2f);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg14);
            Wire(graph, "BRK", "SW_IN", ConductorType.Phase, WireGauge.Awg14);
            Wire(graph, "SW_IN", "SW_OUT", ConductorType.Phase, WireGauge.Awg14);
            Wire(graph, "SW_OUT", "LAMP", ConductorType.Phase, WireGauge.Awg14, InsulationColor.Red);
            Wire(graph, "LAMP", "BUS_N", ConductorType.Neutral, WireGauge.Awg14);
            Wire(graph, "FIX_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg14);
            Wire(graph, "ENCL", "FIX_GND", ConductorType.Ground, WireGauge.Awg14);
        }

        private static void BuildSwitchedNeutralLightingCircuit(CircuitGraph graph)
        {
            AddPanel(graph);
            Node(graph, "BRK", NodeType.Protection, breakerAmps: 15f);
            Node(graph, "SW_IN", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "SW_OUT", NodeType.Terminal, polarity: TerminalPolarity.Phase);
            Node(graph, "FIX_GND", NodeType.Terminal, polarity: TerminalPolarity.Ground);
            Node(graph, "ENCL", NodeType.Terminal);
            Node(graph, "LAMP", NodeType.Device, loadAmps: 2f);

            Wire(graph, "BUS_L", "BRK", ConductorType.Phase, WireGauge.Awg14);
            Wire(graph, "BRK", "LAMP", ConductorType.Phase, WireGauge.Awg14);        // lamp permanently live
            Wire(graph, "LAMP", "SW_IN", ConductorType.Neutral, WireGauge.Awg14);    // switch in the grounded leg
            Wire(graph, "SW_IN", "SW_OUT", ConductorType.Neutral, WireGauge.Awg14);
            Wire(graph, "SW_OUT", "BUS_N", ConductorType.Neutral, WireGauge.Awg14);
            Wire(graph, "FIX_GND", "BUS_G", ConductorType.Ground, WireGauge.Awg14);
            Wire(graph, "ENCL", "FIX_GND", ConductorType.Ground, WireGauge.Awg14);
        }

        // -- Graph construction helpers ---------------------------------------------------------

        /// <summary>Line (power source), neutral and ground busbars — the panel every scenario feeds from.</summary>
        private static void AddPanel(CircuitGraph graph)
        {
            Node(graph, "BUS_L", NodeType.PanelBusbar, isPowerSource: true, polarity: TerminalPolarity.Phase);
            Node(graph, "BUS_N", NodeType.PanelBusbar, polarity: TerminalPolarity.Neutral);
            Node(graph, "BUS_G", NodeType.PanelBusbar, polarity: TerminalPolarity.Ground);
        }

        private static CircuitNode Node(
            CircuitGraph graph,
            string id,
            NodeType type,
            bool isPowerSource = false,
            float loadAmps = 0f,
            float breakerAmps = 0f,
            TerminalPolarity polarity = TerminalPolarity.Unspecified)
        {
            var node = graph.AddNode(id, type, isPowerSource);
            if (node == null)
            {
                throw new InvalidOperationException($"Duplicate node id '{id}' in a validation scenario.");
            }

            node.LoadAmps = loadAmps;
            node.BreakerRatingAmps = breakerAmps;
            node.ExpectedPolarity = polarity;
            return node;
        }

        private static void Wire(
            CircuitGraph graph,
            string nodeAId,
            string nodeBId,
            ConductorType conductor,
            WireGauge gauge,
            InsulationColor? insulation = null)
        {
            InsulationColor color = insulation ?? DefaultInsulation(conductor);
            if (graph.AddEdge(nodeAId, nodeBId, gauge, color, conductor) == null)
            {
                throw new InvalidOperationException($"Could not wire '{nodeAId}' to '{nodeBId}' — one of the nodes is missing.");
            }
        }

        private static InsulationColor DefaultInsulation(ConductorType conductor)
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
    }
}

#endif
