using System;
using System.Collections.Generic;
using CircuiTrain.Demo;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>Where the learner is in the job. Steps 3a–3d all present as "Step 3 of 5".</summary>
    public enum MissionStep
    {
        Safety,
        Strip,
        ConnectHot,
        ConnectLampWire,
        ConnectNeutral,
        ConnectGround,
        Tighten,
        PowerUp,
        Complete
    }

    /// <summary>Something worth hearing. The audio layer subscribes; nothing else cares.</summary>
    public enum MissionCue
    {
        BreakerThrow,
        SwitchClick,
        ScrewTighten,
        WireStrip,
        SparkArc,
        ErrorBuzz,
        SuccessChime,
        LampOn,
        MultimeterBeep,
        UiConfirm
    }

    /// <summary>
    /// The electrical state, in the only three words a learner needs. Maps onto — but is not the
    /// same as — the engine's PowerOff / LiveSafe / LiveHazardous.
    /// </summary>
    public enum LearnerState
    {
        PowerOffSafe,
        EnergizedSafe,
        EnergizedDanger
    }

    /// <summary>
    /// "Ohmar's Garage — One Switch, One Light". Owns the step order, the safety rules, the
    /// wiring the learner has done, and the translation of everything the engine says into plain
    /// language.
    ///
    /// <para>
    /// The hardware is fixed and always present in the graph — busbars, breaker, the four terminal
    /// screws, the box and the lamp all exist whether or not they are wired yet, because they
    /// physically do. Only conductor runs change, which is exactly what the learner controls.
    /// </para>
    ///
    /// <para>
    /// Nothing in here reaches the screen with engine vocabulary in it: node ids, rule numbers and
    /// FSM state names go to the console and to the F1 developer overlay only.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialMission : MonoBehaviour
    {
        // -- Node ids. These mirror CircuitValidationHarness.BuildSwitchedLightingCircuit exactly. --
        private const string NodeLineBusbar = "BUS_L";
        private const string NodeNeutralBusbar = "BUS_N";
        private const string NodeGroundBusbar = "BUS_G";
        private const string NodeBreaker = "BRK";
        private const string NodeSwitchIn = "SW_IN";
        private const string NodeSwitchOut = "SW_OUT";
        private const string NodeEnclosure = "ENCL";
        private const string NodeFixtureGround = "FIX_GND";
        private const string NodeLamp = "LAMP";

        // -- Target ids used by the scene and by the rehearsal script. -----------------------------
        public const string WireBlack = "WIRE_BLACK";
        public const string WireLamp = "WIRE_LAMP";
        public const string WireWhite = "WIRE_WHITE";
        public const string WireGround = "WIRE_GROUND";
        public const string ScrewLine = "SCREW_LINE";
        public const string ScrewLoad = "SCREW_LOAD";
        public const string ScrewNeutral = "SCREW_NEUTRAL";
        public const string ScrewGround = "SCREW_GROUND";
        public const string TargetLamp = "LAMP";
        public const string TargetBreaker = "BREAKER";
        public const string TargetRocker = "ROCKER";

        /// <summary>Mission 1 is a 15 A lighting branch on 14 AWG, same as the harness fixture.</summary>
        private const WireGauge MissionGauge = WireGauge.Awg14;

        [SerializeField] private MissionCircuit circuit;
        [SerializeField] private MissionTarget[] hardware;
        [SerializeField] private MissionWire[] wires;
        [SerializeField] private Transform breakerHandle;
        [SerializeField] private Transform switchRocker;
        [SerializeField] private Material sparkMaterial;

        /// <summary>One conductor the learner has landed somewhere.</summary>
        private class Landing
        {
            public string WireId;
            public string TargetId;
            public string TargetNodeId;
            public bool Tight;
        }

        /// <summary>Static facts about each conductor in the box.</summary>
        private class WireDef
        {
            public string Id;
            public string Label;
            public string FixedNodeId;
            public ConductorType Conductor;
            public string ExpectedTargetId;
        }

        private static readonly WireDef[] WireDefs =
        {
            new WireDef { Id = WireBlack,  Label = "black",  FixedNodeId = NodeBreaker,        Conductor = ConductorType.Phase,   ExpectedTargetId = ScrewLine },
            new WireDef { Id = WireLamp,   Label = "red",    FixedNodeId = NodeLamp,           Conductor = ConductorType.Phase,   ExpectedTargetId = ScrewLoad },
            new WireDef { Id = WireWhite,  Label = "white",  FixedNodeId = NodeNeutralBusbar,  Conductor = ConductorType.Neutral, ExpectedTargetId = TargetLamp },
            new WireDef { Id = WireGround, Label = "ground", FixedNodeId = NodeGroundBusbar,   Conductor = ConductorType.Ground,  ExpectedTargetId = ScrewGround }
        };

        private readonly Dictionary<string, Landing> landings = new Dictionary<string, Landing>();
        private readonly HashSet<string> stripped = new HashSet<string>();
        private readonly List<MissionEdge> edges = new List<MissionEdge>();

        private bool breakerOn = true;
        private bool rockerOn;
        private bool provedDead;
        private bool safetyCleared;
        private string wireInHand;
        private MissionTarget pendingScrew;
        private string pendingWireId;

        /// <summary>Raised after any change the HUD needs to repaint for.</summary>
        public event Action Changed;

        /// <summary>Raised when the learner has earned a coaching card.</summary>
        public event Action<CoachingCard> Coached;

        /// <summary>Raised for small transient nudges that are not worth a full card.</summary>
        public event Action<string> Hinted;

        /// <summary>Raised when something happened that should make a noise.</summary>
        public event Action<MissionCue> Cued;

        private string pendingCause = "MISSION START";
        private bool wasComplete;
        private bool wasLit;

        /// <summary>Fires an audio cue. Public so the input and HUD layers can share the channel.</summary>
        public void RaiseCue(MissionCue cue)
        {
            Cued?.Invoke(cue);
        }

        public MissionStep CurrentStep { get; private set; } = MissionStep.Safety;
        public ToolKind CurrentTool { get; private set; } = ToolKind.Hands;
        public ValidationReport LastReport { get; private set; }
        public bool BreakerOn => breakerOn;
        public bool SwitchOn => rockerOn;
        public bool ProvedDead => provedDead;
        public string WireInHand => wireInHand;

        /// <summary>True while the learner is being asked which way they wrapped the hook.</summary>
        public bool IsAwaitingWrap => pendingScrew != null;

        /// <summary>The screw the wrap question is about, for the HUD.</summary>
        public MissionTarget PendingScrew => pendingScrew;

        /// <summary>Every clickable/wired thing in the garage.</summary>
        public IReadOnlyList<MissionTarget> Hardware => hardware;

        /// <summary>True when current is actually flowing through the lamp, however unsafe the wiring is.</summary>
        public bool LampLit => LastReport.TopologyState == CircuitState.LiveSafe;

        /// <summary>The last multimeter reading, or empty.</summary>
        public string MeterReading { get; private set; } = string.Empty;

        private void Awake()
        {
            if (hardware == null || hardware.Length == 0)
            {
                hardware = GetComponentsInChildren<MissionTarget>(true);
            }
        }

        private void Start()
        {
            ResetMission();
        }

        // -- Public surface the input layer and the rehearsal script both use ----------------------

        /// <summary>Finds a target by its internal id.</summary>
        public MissionTarget Find(string targetId)
        {
            foreach (var target in hardware)
            {
                if (target != null && target.Id == targetId)
                {
                    return target;
                }
            }

            return null;
        }

        /// <summary>Clicks a target by id — the same path the mouse takes.</summary>
        public bool Click(string targetId)
        {
            var target = Find(targetId);
            if (target == null)
            {
                Debug.LogWarning($"[TutorialMission] Click: no target '{targetId}'.");
                return false;
            }

            HandleClick(target);
            return true;
        }

        /// <summary>Handles a click on a target with whatever tool is currently in hand.</summary>
        public void HandleClick(MissionTarget target)
        {
            if (target == null || IsAwaitingWrap)
            {
                return;
            }

            switch (target.Kind)
            {
                case TargetKind.Tool:
                    SelectTool(target.ToolKind);
                    return;
                case TargetKind.Breaker:
                    ToggleBreaker();
                    return;
                case TargetKind.Rocker:
                    ToggleRocker();
                    return;
                case TargetKind.Hidden:
                    return;
            }

            // Everything below is a conductive part: a screw, a conductor, or the light fitting.
            if (CurrentTool == ToolKind.Multimeter)
            {
                MeterTest(target);
                return;
            }

            if (breakerOn || !provedDead)
            {
                target.SetAlarm(true);
                SparkFlash.Play(target.AttachPosition, transform, sparkMaterial);
                Coach(CoachingLibrary.SafetyLiveWork(breakerOn));
                return;
            }

            switch (CurrentTool)
            {
                case ToolKind.WireCutter:
                    TryStrip(target);
                    return;
                case ToolKind.Screwdriver:
                    TryTighten(target);
                    return;
                default:
                    TryBareHands(target);
                    return;
            }
        }

        /// <summary>Answers the "which way did you wrap it?" question.</summary>
        public void ChooseWrap(bool clockwise)
        {
            if (pendingScrew == null)
            {
                return;
            }

            var screw = pendingScrew;
            string wireId = pendingWireId;
            pendingScrew = null;
            pendingWireId = null;

            if (!clockwise)
            {
                screw.SetAlarm(true);
                Coach(CoachingLibrary.CounterClockwiseWrap());
                return;
            }

            Land(wireId, screw);
        }

        /// <summary>
        /// Backs out of the wrap question without landing anything. The conductor stays in hand,
        /// so ESC on that card costs the learner nothing but the placement.
        /// </summary>
        public void CancelWrap()
        {
            if (pendingScrew == null)
            {
                return;
            }

            pendingScrew = null;
            pendingWireId = null;
            Hint("Placement cancelled — you are still holding the wire.");
            RaiseChanged();
        }

        // -- Read-only state the key-hint strip needs to name the right action ---------------------

        /// <summary>Routes a transient nudge to the HUD from the input layer.</summary>
        public void SendHint(string text)
        {
            Hint(text);
        }

        /// <summary>True once the insulation is off this conductor.</summary>
        public bool IsWireStripped(string wireId) => stripped.Contains(wireId);

        /// <summary>True when this conductor is landed somewhere.</summary>
        public bool IsWireLanded(string wireId) => landings.ContainsKey(wireId);

        /// <summary>The conductor landed on a target, or null.</summary>
        public string WireOn(string targetId)
        {
            var landing = LandingOnTarget(targetId);
            return landing != null ? landing.WireId : null;
        }

        /// <summary>True when the conductor on this screw has been tightened.</summary>
        public bool IsTargetTight(string targetId)
        {
            var landing = LandingOnTarget(targetId);
            return landing != null && landing.Tight;
        }

        /// <summary>Puts the whole mission back to the moment the learner walked into the garage.</summary>
        public void ResetMission()
        {
            landings.Clear();
            stripped.Clear();
            wireInHand = null;
            pendingScrew = null;
            pendingWireId = null;
            breakerOn = true;
            rockerOn = false;
            provedDead = false;
            safetyCleared = false;
            CurrentTool = ToolKind.Hands;
            MeterReading = string.Empty;
            CurrentStep = MissionStep.Safety;

            foreach (var wire in wires)
            {
                if (wire == null)
                {
                    continue;
                }

                wire.SetStripped(false);
                wire.LandOn(null);
            }

            foreach (var target in hardware)
            {
                if (target != null)
                {
                    target.SetAlarm(false);
                    target.SetGuide(false);
                }
            }

            Debug.Log("[TutorialMission] Mission reset — garage back to its starting state.");
            pendingCause = "MISSION RESET";
            wasComplete = false;
            wasLit = false;
            Evaluate();
            RefreshStep();
        }

        // -- Actions --------------------------------------------------------------------------------

        /// <summary>Takes a tool off the belt, or puts one away with <see cref="ToolKind.Hands"/>.</summary>
        public void SelectTool(ToolKind tool)
        {
            if (CurrentTool == tool)
            {
                return;
            }

            CurrentTool = tool;

            // A conductor and a tool cannot be in the same hand.
            if (tool != ToolKind.Hands)
            {
                wireInHand = null;
            }

            MeterReading = string.Empty;
            Debug.Log($"[TutorialMission] Tool in hand: {CurrentTool}.");
            RefreshStep();
        }

        private void ToggleBreaker()
        {
            breakerOn = !breakerOn;
            MeterReading = string.Empty;
            Debug.Log($"[TutorialMission] Breaker switched {(breakerOn ? "ON" : "OFF")}.");
            RaiseCue(MissionCue.BreakerThrow);
            pendingCause = breakerOn ? "BREAKER ON" : "BREAKER OFF";
            Evaluate();

            if (breakerOn && StateForLearner == LearnerState.EnergizedDanger)
            {
                // The teaching moment: the fault was invisible until the circuit was energized.
                var card = TopCoaching();
                if (!card.IsEmpty)
                {
                    var faulty = FindByNodeId(LastReport.FaultNodeId);
                    if (faulty != null)
                    {
                        faulty.SetAlarm(true, 6f);
                        SparkFlash.Play(faulty.AttachPosition, transform, sparkMaterial);
                    }

                    Coach(card);
                }
            }

            RefreshStep();
        }

        private void ToggleRocker()
        {
            rockerOn = !rockerOn;
            Debug.Log($"[TutorialMission] Wall switch flipped {(rockerOn ? "ON" : "OFF")}.");
            RaiseCue(MissionCue.SwitchClick);
            pendingCause = rockerOn ? "SWITCH ON" : "SWITCH OFF";
            Evaluate();
            RefreshStep();
        }

        private void MeterTest(MissionTarget target)
        {
            if (target.Kind != TargetKind.Conductor && target.Kind != TargetKind.Screw && target.Kind != TargetKind.Lamp)
            {
                Hint("Touch the probes onto a wire or a screw.");
                return;
            }

            if (breakerOn)
            {
                MeterReading = "230 V";
                Debug.Log("[TutorialMission] Multimeter: 230 V — circuit still energized.");
                Coach(CoachingLibrary.MeterReadsLive());
                RefreshStep();
                return;
            }

            MeterReading = "0 V";
            provedDead = true;
            RaiseCue(MissionCue.MultimeterBeep);
            Debug.Log("[TutorialMission] Multimeter: 0 V — circuit proven dead.");
            Hint("0 V. The circuit is dead — now it is safe to work.");
            RefreshStep();
        }

        private void TryStrip(MissionTarget target)
        {
            if (target.Kind != TargetKind.Conductor)
            {
                Hint("The wire cutter is for stripping wires.");
                return;
            }

            if (!stripped.Add(target.Id))
            {
                Hint($"The {LabelOf(target.Id)} wire is already stripped.");
                return;
            }

            WireFor(target.Id)?.SetStripped(true);
            RaiseCue(MissionCue.WireStrip);
            Debug.Log($"[TutorialMission] Stripped {target.Id}.");
            Hint($"Stripped the {LabelOf(target.Id)} wire.");
            RefreshStep();
        }

        private void TryTighten(MissionTarget target)
        {
            if (target.Kind != TargetKind.Screw)
            {
                Hint("The screwdriver is for the terminal screws.");
                return;
            }

            var landing = LandingOnTarget(target.Id);
            if (landing == null)
            {
                Hint("There is no wire on that screw yet.");
                return;
            }

            if (landing.Tight)
            {
                Hint("That one is already tight.");
                return;
            }

            landing.Tight = true;
            RaiseCue(MissionCue.ScrewTighten);
            Debug.Log($"[TutorialMission] Tightened {target.Id}.");
            Hint("Tight. Give every screw the same treatment.");
            RefreshStep();
        }

        private void TryBareHands(MissionTarget target)
        {
            if (target.Kind == TargetKind.Conductor)
            {
                if (landings.ContainsKey(target.Id))
                {
                    // Taking a wire back off a screw so it can be redone.
                    landings.Remove(target.Id);
                    WireFor(target.Id)?.LandOn(null);
                    wireInHand = target.Id;
                    pendingCause = $"WIRE REMOVED  {LabelOf(target.Id)}";
                    Debug.Log($"[TutorialMission] Took {target.Id} back off its terminal.");
                    Evaluate();
                    RefreshStep();
                    return;
                }

                if (!stripped.Contains(target.Id))
                {
                    Coach(CoachingLibrary.NotStripped(LabelOf(target.Id)));
                    return;
                }

                wireInHand = target.Id;
                Hint($"Holding the {LabelOf(target.Id)} wire. Now click where it goes.");
                RefreshStep();
                return;
            }

            if (target.Kind != TargetKind.Screw && target.Kind != TargetKind.Lamp)
            {
                return;
            }

            if (string.IsNullOrEmpty(wireInHand))
            {
                Hint("Pick up a wire first, then click where it goes.");
                return;
            }

            if (!IsWiringStep)
            {
                Hint(NotYetHint());
                return;
            }

            if (LandingOnTarget(target.Id) != null)
            {
                Hint("There is already a wire on that one.");
                return;
            }

            if (target.Kind == TargetKind.Lamp)
            {
                // A splice at the fitting — no screw, so nothing to wrap.
                Land(wireInHand, target);
                return;
            }

            pendingWireId = wireInHand;
            pendingScrew = target;
            RaiseChanged();
        }

        /// <summary>Commits a conductor onto a target and judges the result.</summary>
        private void Land(string wireId, MissionTarget target)
        {
            var def = DefOf(wireId);
            landings[wireId] = new Landing
            {
                WireId = wireId,
                TargetId = target.Id,
                TargetNodeId = target.NodeId
            };

            WireFor(wireId)?.LandOn(target.transform.Find("Attach") ?? target.transform);
            wireInHand = null;

            Debug.Log($"[TutorialMission] Landed {wireId} on {target.Id} (graph edge {def.FixedNodeId} <-> {target.NodeId}, {def.Conductor}).");
            pendingCause = $"WIRE ADDED  {def.Label} -> {target.NodeId}" +
                           (def.ExpectedTargetId == target.Id ? string.Empty : $"  ({target.DisplayName} is not where it belongs)");
            Evaluate();

            if (def.ExpectedTargetId == target.Id)
            {
                Hint(PraiseFor(wireId));
            }
            else
            {
                target.SetAlarm(true, 5f);
                Coach(CoachingForWrongLanding(def, target));
            }

            RefreshStep();
        }

        /// <summary>
        /// Picks the right coaching for a conductor landed in the wrong place: the engine's own
        /// verdict first (so the rule engine really is what is teaching), falling back to a
        /// hand-written card where the rules have nothing to say about the mistake.
        /// </summary>
        private CoachingCard CoachingForWrongLanding(WireDef def, MissionTarget target)
        {
            foreach (var violation in LastReport.Violations ?? (IReadOnlyList<PECViolation>)Array.Empty<PECViolation>())
            {
                if (violation.FaultyNode != null && violation.FaultyNode.Id == target.NodeId)
                {
                    return CoachingLibrary.ForViolation(violation, def.Conductor, def.Label);
                }
            }

            if (target.Id == ScrewGround)
            {
                return CoachingLibrary.OnlyGroundOnGreen(def.Label);
            }

            if (def.Id == WireWhite)
            {
                return CoachingLibrary.NeutralOnSwitch();
            }

            if (def.Id == WireBlack && target.Id == ScrewLoad)
            {
                return CoachingLibrary.WrongBrassScrew(true);
            }

            if (def.Id == WireLamp && target.Id == ScrewLine)
            {
                return CoachingLibrary.WrongBrassScrew(false);
            }

            return new CoachingCard
            {
                Title = "Not the right place for that wire",
                Body = $"The {def.Label} wire does not belong on {target.DisplayName}. Take it back off and read the step again.",
                Why = "No code rule is broken by this connection on its own — it simply is not the circuit you were asked to build.",
                LogLine = $"[Technique] {def.Id} landed on {target.Id}."
            };
        }

        // -- The circuit ------------------------------------------------------------------------

        /// <summary>Rebuilds the conductor list and pushes it through the engine.</summary>
        private void Evaluate()
        {
            edges.Clear();

            foreach (var landing in landings.Values)
            {
                var def = DefOf(landing.WireId);
                if (def == null || string.IsNullOrEmpty(landing.TargetNodeId))
                {
                    continue;
                }

                edges.Add(new MissionEdge(def.FixedNodeId, landing.TargetNodeId, def.Conductor, MissionGauge));
            }

            if (breakerOn)
            {
                // Closed breaker contacts: the panel feed reaches the branch.
                edges.Add(new MissionEdge(NodeLineBusbar, NodeBreaker, ConductorType.Phase, MissionGauge));
            }

            if (rockerOn)
            {
                // The switch mechanism itself, bridging its two brass terminals.
                edges.Add(new MissionEdge(NodeSwitchIn, NodeSwitchOut, ConductorType.Phase, MissionGauge));
            }

            var groundLanding = LandingOnTarget(ScrewGround);
            if (groundLanding != null)
            {
                // Landing the ground also bonds the metal box it is screwed into.
                edges.Add(new MissionEdge(NodeEnclosure, NodeFixtureGround, ConductorType.Ground, MissionGauge));
            }

            LastReport = circuit != null ? circuit.Evaluate(hardware, edges, pendingCause) : default;
            pendingCause = "VALIDATE";
            UpdateVisuals();

            // Sounds that follow from the circuit itself rather than from a keypress.
            if (LastReport.HasTopologyFault)
            {
                RaiseCue(MissionCue.SparkArc);
            }
            else if (HasCriticalViolation && breakerOn)
            {
                RaiseCue(MissionCue.ErrorBuzz);
            }

            if (LampLit && !wasLit)
            {
                RaiseCue(MissionCue.LampOn);
            }

            wasLit = LampLit;
            RaiseChanged();
        }

        /// <summary>The three words the learner sees, derived from the engine plus the breaker position.</summary>
        public LearnerState StateForLearner
        {
            get
            {
                if (!breakerOn)
                {
                    return LearnerState.PowerOffSafe;
                }

                if (LastReport.State == CircuitState.LiveHazardous || HasCriticalViolation)
                {
                    return LearnerState.EnergizedDanger;
                }

                return LearnerState.EnergizedSafe;
            }
        }

        private bool HasCriticalViolation
        {
            get
            {
                if (LastReport.Violations == null)
                {
                    return false;
                }

                foreach (var violation in LastReport.Violations)
                {
                    if (violation.Severity == ViolationSeverity.Critical)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>A short clause naming what is wrong, shown under the state pill. No rule codes.</summary>
        public string DangerReason
        {
            get
            {
                if (StateForLearner != LearnerState.EnergizedDanger)
                {
                    return string.Empty;
                }

                if (LastReport.Violations != null)
                {
                    foreach (var violation in LastReport.Violations)
                    {
                        if (violation.Severity != ViolationSeverity.Critical)
                        {
                            continue;
                        }

                        switch (violation.ViolationType)
                        {
                            case PecViolationType.ReversePolarity: return "a live wire is on the wrong screw";
                            case PecViolationType.MissingGround: return "nothing is grounded";
                            case PecViolationType.UnprotectedCircuit: return "no breaker is protecting this circuit";
                            case PecViolationType.OversizedBreaker: return "the breaker is too big for this wire";
                            case PecViolationType.OverloadedConductor: return "the wire is too thin for the load";
                            default: return "the wiring is unsafe";
                        }
                    }
                }

                if (LastReport.HasTopologyFault)
                {
                    return LastReport.TopologyMessage != null && LastReport.TopologyMessage.Contains("Short circuit")
                        ? "hot is shorted straight to neutral"
                        : "current is flowing on the ground wire";
                }

                return "the wiring is unsafe";
            }
        }

        /// <summary>The coaching card for whatever is currently most wrong, or empty.</summary>
        public CoachingCard TopCoaching()
        {
            if (LastReport.Violations != null)
            {
                foreach (var violation in LastReport.Violations)
                {
                    if (violation.Severity != ViolationSeverity.Critical)
                    {
                        continue;
                    }

                    var conductor = ConductorForNode(violation.FaultyNode != null ? violation.FaultyNode.Id : null);
                    return CoachingLibrary.ForViolation(violation, conductor.Item1, conductor.Item2);
                }
            }

            if (LastReport.HasTopologyFault)
            {
                return CoachingLibrary.ForTopologyFault(LastReport.TopologyMessage);
            }

            return default;
        }

        private Tuple<ConductorType, string> ConductorForNode(string nodeId)
        {
            foreach (var landing in landings.Values)
            {
                if (landing.TargetNodeId == nodeId)
                {
                    var def = DefOf(landing.WireId);
                    return Tuple.Create(def.Conductor, def.Label);
                }
            }

            return Tuple.Create(ConductorType.Phase, "black");
        }

        // -- Step machine ---------------------------------------------------------------------------

        private bool IsWiringStep =>
            CurrentStep == MissionStep.ConnectHot ||
            CurrentStep == MissionStep.ConnectLampWire ||
            CurrentStep == MissionStep.ConnectNeutral ||
            CurrentStep == MissionStep.ConnectGround;

        private void RefreshStep()
        {
            if (!safetyCleared)
            {
                safetyCleared = !breakerOn && provedDead;
            }

            MissionStep next;
            if (!safetyCleared)
            {
                next = MissionStep.Safety;
            }
            else if (!AllStripped())
            {
                next = MissionStep.Strip;
            }
            else if (!IsLandedCorrectly(WireBlack))
            {
                next = MissionStep.ConnectHot;
            }
            else if (!IsLandedCorrectly(WireLamp))
            {
                next = MissionStep.ConnectLampWire;
            }
            else if (!IsLandedCorrectly(WireWhite))
            {
                next = MissionStep.ConnectNeutral;
            }
            else if (!IsLandedCorrectly(WireGround))
            {
                next = MissionStep.ConnectGround;
            }
            else if (!AllScrewsTight())
            {
                next = MissionStep.Tighten;
            }
            else if (!(breakerOn && rockerOn && LampLit))
            {
                next = MissionStep.PowerUp;
            }
            else
            {
                next = MissionStep.Complete;
            }

            if (next != CurrentStep)
            {
                Debug.Log($"[TutorialMission] Step: {CurrentStep} -> {next}.");
                CurrentStep = next;
                RaiseCue(MissionCue.UiConfirm);
            }

            if (next == MissionStep.Complete && !wasComplete)
            {
                wasComplete = true;
                RaiseCue(MissionCue.SuccessChime);
            }
            else if (next != MissionStep.Complete)
            {
                wasComplete = false;
            }

            UpdateGuide();
            RaiseChanged();
        }

        private bool AllStripped()
        {
            foreach (var def in WireDefs)
            {
                if (!stripped.Contains(def.Id))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsLandedCorrectly(string wireId)
        {
            return landings.TryGetValue(wireId, out var landing) && landing.TargetId == DefOf(wireId).ExpectedTargetId;
        }

        private bool AllScrewsTight()
        {
            foreach (var landing in landings.Values)
            {
                if (landing.TargetId != TargetLamp && !landing.Tight)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The one thing the learner should click next. Everything else stays quiet.</summary>
        public string GuideTargetId
        {
            get
            {
                switch (CurrentStep)
                {
                    case MissionStep.Safety:
                        if (breakerOn) return TargetBreaker;
                        if (CurrentTool != ToolKind.Multimeter) return null;
                        return WireBlack;

                    case MissionStep.Strip:
                        if (CurrentTool != ToolKind.WireCutter) return null;
                        foreach (var def in WireDefs)
                        {
                            if (!stripped.Contains(def.Id)) return def.Id;
                        }
                        return null;

                    case MissionStep.ConnectHot:
                        return NextWiringTarget(WireBlack);
                    case MissionStep.ConnectLampWire:
                        return NextWiringTarget(WireLamp);
                    case MissionStep.ConnectNeutral:
                        return NextWiringTarget(WireWhite);
                    case MissionStep.ConnectGround:
                        return NextWiringTarget(WireGround);

                    case MissionStep.Tighten:
                        if (CurrentTool != ToolKind.Screwdriver) return null;
                        foreach (var landing in landings.Values)
                        {
                            if (landing.TargetId != TargetLamp && !landing.Tight) return landing.TargetId;
                        }
                        return null;

                    case MissionStep.PowerUp:
                        return breakerOn ? TargetRocker : TargetBreaker;

                    default:
                        return null;
                }
            }
        }

        /// <summary>
        /// The tool this step needs, so the belt can highlight the right slot. Null when the step
        /// is about something in the house rather than something on the belt.
        /// </summary>
        public ToolKind? GuideTool
        {
            get
            {
                switch (CurrentStep)
                {
                    case MissionStep.Safety:
                        return breakerOn || CurrentTool == ToolKind.Multimeter ? (ToolKind?)null : ToolKind.Multimeter;
                    case MissionStep.Strip:
                        return CurrentTool == ToolKind.WireCutter ? (ToolKind?)null : ToolKind.WireCutter;
                    case MissionStep.Tighten:
                        return CurrentTool == ToolKind.Screwdriver ? (ToolKind?)null : ToolKind.Screwdriver;
                    case MissionStep.ConnectHot:
                    case MissionStep.ConnectLampWire:
                    case MissionStep.ConnectNeutral:
                    case MissionStep.ConnectGround:
                        return CurrentTool == ToolKind.Hands ? (ToolKind?)null : ToolKind.Hands;
                    default:
                        return null;
                }
            }
        }

        private string NextWiringTarget(string wireId)
        {
            if (CurrentTool != ToolKind.Hands)
            {
                return null;
            }

            if (landings.ContainsKey(wireId))
            {
                // It is landed somewhere wrong — point back at the wire so they take it off again.
                return wireId;
            }

            return wireInHand == wireId ? DefOf(wireId).ExpectedTargetId : wireId;
        }

        private void UpdateGuide()
        {
            string guideId = GuideTargetId;
            foreach (var target in hardware)
            {
                if (target != null)
                {
                    target.SetGuide(target.Id == guideId);
                }
            }
        }

        private void UpdateVisuals()
        {
            if (breakerHandle != null)
            {
                breakerHandle.localRotation = Quaternion.Euler(breakerOn ? -16f : 16f, 0f, 0f);
            }

            if (switchRocker != null)
            {
                switchRocker.localRotation = Quaternion.Euler(rockerOn ? -9f : 9f, 0f, 0f);
            }
        }

        // -- Objective text ---------------------------------------------------------------------

        /// <summary>"Step 3 of 5" — the four wiring connections all read as step 3.</summary>
        public int StepNumber
        {
            get
            {
                switch (CurrentStep)
                {
                    case MissionStep.Safety: return 1;
                    case MissionStep.Strip: return 2;
                    case MissionStep.Tighten: return 4;
                    case MissionStep.PowerUp: return 5;
                    case MissionStep.Complete: return 5;
                    default: return 3;
                }
            }
        }

        /// <summary>The current instruction, in one plain sentence.</summary>
        public string ObjectiveText
        {
            get
            {
                switch (CurrentStep)
                {
                    case MissionStep.Safety:
                        if (breakerOn) return "Safety first. Switch the breaker OFF in the distribution box.";
                        return "Now prove it is dead: take out the multimeter (5) and test a wire.";
                    case MissionStep.Strip:
                        return "Take the wire cutter (3) and strip the end of each of the four wires.";
                    case MissionStep.ConnectHot:
                        return "Connect the black wire to the brass LINE screw on the switch.";
                    case MissionStep.ConnectLampWire:
                        return "Connect the red wire — the one that runs on to the light — to the other brass screw.";
                    case MissionStep.ConnectNeutral:
                        return "The white wire does not go on the switch. Run it straight to the light.";
                    case MissionStep.ConnectGround:
                        return "Connect the ground wire to the green screw.";
                    case MissionStep.Tighten:
                        return "Take the flat-head screwdriver (1) and tighten every screw.";
                    case MissionStep.PowerUp:
                        if (!breakerOn) return "Switch the breaker back on.";
                        return "Flip the wall switch and check the light.";
                    default:
                        return "The garage light works. Nice job.";
                }
            }
        }

        /// <summary>Sub-tasks for the current step, with a tick where they are done.</summary>
        public List<KeyValuePair<string, bool>> Checklist()
        {
            var list = new List<KeyValuePair<string, bool>>();
            switch (CurrentStep)
            {
                case MissionStep.Safety:
                    list.Add(new KeyValuePair<string, bool>("Breaker switched off", !breakerOn));
                    list.Add(new KeyValuePair<string, bool>("Wires tested dead", provedDead));
                    break;
                case MissionStep.Strip:
                    foreach (var def in WireDefs)
                    {
                        list.Add(new KeyValuePair<string, bool>($"{Capitalise(def.Label)} wire stripped", stripped.Contains(def.Id)));
                    }
                    break;
                case MissionStep.Tighten:
                    foreach (var landing in landings.Values)
                    {
                        if (landing.TargetId == TargetLamp) continue;
                        var screw = Find(landing.TargetId);
                        list.Add(new KeyValuePair<string, bool>($"{Capitalise(screw != null ? screw.DisplayName : landing.TargetId)} tight", landing.Tight));
                    }
                    break;
                case MissionStep.PowerUp:
                    list.Add(new KeyValuePair<string, bool>("Breaker back on", breakerOn));
                    list.Add(new KeyValuePair<string, bool>("Light switched on", rockerOn && LampLit));
                    break;
                default:
                    if (IsWiringStep)
                    {
                        list.Add(new KeyValuePair<string, bool>("Black wire on the brass LINE screw", IsLandedCorrectly(WireBlack)));
                        list.Add(new KeyValuePair<string, bool>("Red wire on the other brass screw", IsLandedCorrectly(WireLamp)));
                        list.Add(new KeyValuePair<string, bool>("White wire run through to the light", IsLandedCorrectly(WireWhite)));
                        list.Add(new KeyValuePair<string, bool>("Ground wire on the green screw", IsLandedCorrectly(WireGround)));
                    }
                    break;
            }

            return list;
        }

        private string NotYetHint()
        {
            return "Not yet — " + ObjectiveText;
        }

        private static string PraiseFor(string wireId)
        {
            switch (wireId)
            {
                case WireBlack: return "That is the hot conductor on its brass terminal. Correct.";
                case WireLamp: return "Good — the switch can now feed the light.";
                case WireWhite: return "Right. The neutral bypasses the switch completely.";
                default: return "Ground connected. That is the wire that protects whoever touches the box.";
            }
        }

        // -- Small helpers ---------------------------------------------------------------------

        private static string Capitalise(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static WireDef DefOf(string wireId)
        {
            foreach (var def in WireDefs)
            {
                if (def.Id == wireId)
                {
                    return def;
                }
            }

            return null;
        }

        private static string LabelOf(string wireId)
        {
            var def = DefOf(wireId);
            return def != null ? def.Label : wireId;
        }

        private MissionWire WireFor(string wireId)
        {
            foreach (var wire in wires)
            {
                if (wire != null && wire.name == wireId)
                {
                    return wire;
                }
            }

            return null;
        }

        private Landing LandingOnTarget(string targetId)
        {
            foreach (var landing in landings.Values)
            {
                if (landing.TargetId == targetId)
                {
                    return landing;
                }
            }

            return null;
        }

        private MissionTarget FindByNodeId(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                return null;
            }

            foreach (var target in hardware)
            {
                if (target != null && target.NodeId == nodeId)
                {
                    return target;
                }
            }

            return null;
        }

        private void Coach(CoachingCard card)
        {
            if (!string.IsNullOrEmpty(card.LogLine))
            {
                Debug.LogWarning($"[TutorialMission] {card.LogLine}");
            }

            Coached?.Invoke(card);
            RaiseChanged();
        }

        private void Hint(string text)
        {
            Hinted?.Invoke(text);
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(
            MissionCircuit missionCircuit,
            MissionTarget[] targets,
            MissionWire[] missionWires,
            Transform handle,
            Transform rocker,
            Material spark)
        {
            circuit = missionCircuit;
            hardware = targets;
            wires = missionWires;
            breakerHandle = handle;
            switchRocker = rocker;
            sparkMaterial = spark;
        }
    }
}
