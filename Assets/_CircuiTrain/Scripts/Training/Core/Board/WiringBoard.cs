using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Screw terminals and wire ends on the wiring boards. Location 1's lamp trainer uses the first
    /// six; each is both a screw and the wire end that lands on it. Location 2's outlets add three
    /// screws per outlet (L brass, N silver, G green) and the three wire tails in its box, which can
    /// be landed on any screw of that outlet. Append only: recorded evidence names these values.
    /// </summary>
    public enum BoardPoint { OutL, OutN, SwIn, SwOut, LampL, LampN,
        AL, AN, AG, BL, BN, BG,
        ALine, ANeutral, AGround, BLine, BNeutral, BGround }
    /// <summary>Conductor colours: line (red), switch leg (yellow), return (white) and ground (green).</summary>
    public enum BoardWire { Red, Yellow, White, Green }
    public enum BreakerState { Off, On, Tripped }
    public enum MeterMode { Off, AcVolts, Ohms }
    public enum StripLength { None, Good, Long }
    public enum WireWrap { None, Clockwise, CounterClockwise }
    public enum BoardTool { Screwdriver=0, Meter=1, Pliers=2, Stripper=3 }
    /// <summary>Which fixture a board models: Location 1's lamp trainer, or one or two Location 2 outlets.</summary>
    public enum BoardLayout { LampTrainer, Outlet, TwoOutlets }
    /// <summary>What a conductor is for, or which conductor a screw is marked for.</summary>
    public enum BoardRole { None, Line, Neutral, Ground }

    /// <summary>One wire end and how it was prepared and landed on its terminal.</summary>
    public sealed class BoardWireEnd
    {
        public BoardWire Wire;
        /// <summary>The screw it is landed on. Fixed on the lamp trainer; an outlet tail may land on any screw of its outlet.</summary>
        public BoardPoint Terminal;
        public StripLength Strip;
        public WireWrap Wrap;
        public bool Seated;
        public bool StrayStrands;
        /// <summary>
        /// Old copper, blackened and brittle from years of heat under its screw: it still conducts,
        /// but the job is not done until it has been taken off, stripped fresh and landed again.
        /// </summary>
        public bool Old;
        public BoardWireEnd Copy() => (BoardWireEnd)MemberwiseClone();
    }

    /// <summary>A meter display, derived from the board graph rather than authored per mission.</summary>
    public readonly struct MeterReading
    {
        public readonly MeterMode Mode;
        public readonly string Display;
        public readonly bool Beep;
        public readonly bool Misuse;
        public readonly float Value;
        public MeterReading(MeterMode mode,string display,bool beep=false,bool misuse=false,float value=float.NaN)
        { Mode=mode; Display=display; Beep=beep; Misuse=misuse; Value=value; }
        public bool IsOpen => Mode==MeterMode.Ohms && Display==WiringBoard.OpenDisplay;
        public bool IsShort => Mode==MeterMode.Ohms && !float.IsNaN(Value) && Value<WiringBoard.ShortThresholdOhms;
        public bool IsLamp => Mode==MeterMode.Ohms && !float.IsNaN(Value) && Value>=WiringBoard.ShortThresholdOhms;
        public bool IsZeroVolts => Mode==MeterMode.AcVolts && !float.IsNaN(Value) && Value<1f;
    }

    /// <summary>Electrical verdict for one board state, computed by the shared BFS and PEC rules.</summary>
    public sealed class BoardAnalysis
    {
        public CircuitResolution Live;
        public bool Lit;
        /// <summary>As wired, with breaker and switch closed, a short exists somewhere.</summary>
        public bool ShortAsWired;
        /// <summary>As wired, with breaker and switch closed, no complete path through the lamp.</summary>
        public bool OpenAsWired;
        /// <summary>The lamp would light even with the switch open: something bridges the switch.</summary>
        public bool SwitchBypassed;
        public string FaultNodeId;
        /// <summary>The terminal whose bare copper carries the short: where the flash happens.</summary>
        public BoardPoint? ShortSite;
        public readonly List<BoardPoint> ExposedCopper=new List<BoardPoint>();
        public readonly List<BoardPoint> StrayStrands=new List<BoardPoint>();
        public readonly List<BoardPoint> LooseTerminations=new List<BoardPoint>();
        public readonly List<BoardPoint> Unconnected=new List<BoardPoint>();
        /// <summary>Outlet screws holding a conductor other than the one they are marked for (PEC Rule 2).</summary>
        public readonly List<BoardPoint> WrongTerminals=new List<BoardPoint>();
        /// <summary>Outlets whose line and neutral are swapped: a plugged-in lamp still lights.</summary>
        public readonly List<char> ReversedPolarity=new List<char>();
        /// <summary>Outlets with the line on the green screw: a plugged-in metal case would be live.</summary>
        public readonly List<char> LiveGround=new List<char>();
        public List<PECViolation> Violations=new List<PECViolation>();
        /// <summary>Every termination makes good contact and no bare copper bridges a neighbour.</summary>
        public bool WorkmanshipClean => ExposedCopper.Count==0 && StrayStrands.Count==0 && LooseTerminations.Count==0 && Unconnected.Count==0;
        public bool ReadyToEnergize => WorkmanshipClean && !ShortAsWired && !OpenAsWired && !SwitchBypassed && WrongTerminals.Count==0;
    }

    /// <summary>
    /// Replayable state of a wiring board. Location 1: a 230 V AC trainer supply with a two-pole
    /// breaker, a single-pole switch and one lamp holder joined by red, yellow and white runs.
    /// Location 2: one or two duplex outlets fed from a house panel's two-pole breaker, each with a
    /// line, a neutral and a ground tail in its box. Electrical consequences are never authored per
    /// mission: every verdict and meter reading comes from rebuilding a <see cref="CircuitTopology"/>
    /// and running its BFS and PEC rules. This is a simulated trainer, not a real installation.
    /// </summary>
    public sealed class WiringBoard
    {
        public const string SupplyLine="SUP-L", SupplyNeutral="SUP-N", Breaker="CB", Lamp="LAMP";
        /// <summary>The house side of the panel's breaker, and its ground bar (bonded to the supply neutral).</summary>
        public const string HouseLine="HOUSE-L", HouseNeutral="HOUSE-N", Earth="PE";
        public const float LampColdOhms=176f, WireOhms=.2f, ShortThresholdOhms=5f, SupplyVolts=230f;
        public const string OpenDisplay="OL";
        public const float LampAmps=.11f, BreakerAmps=15f, LongStripPull=.70f, MinimumStripPull=.40f;
        /// <summary>Bare copper per unit of strip pull: a full 1.0 pull exposes 4 cm, so the good range is 1.6 to 2.8 cm.</summary>
        public const float StripCentimetresPerPull=4f;
        public static readonly int[] PecRuleSet={1,2,4,5,6};
        /// <summary>Outlets carry no load of their own, so only polarity and protection rules apply.</summary>
        public static readonly int[] OutletRuleSet={2,4,5};
        /// <summary>Location 1's lamp trainer terminals.</summary>
        public static readonly BoardPoint[] Points={BoardPoint.OutL,BoardPoint.OutN,BoardPoint.SwIn,BoardPoint.SwOut,BoardPoint.LampL,BoardPoint.LampN};
        static readonly BoardPoint[] ScrewsA={BoardPoint.AL,BoardPoint.AN,BoardPoint.AG}, ScrewsB={BoardPoint.BL,BoardPoint.BN,BoardPoint.BG};
        static readonly BoardPoint[] TailsA={BoardPoint.ALine,BoardPoint.ANeutral,BoardPoint.AGround}, TailsB={BoardPoint.BLine,BoardPoint.BNeutral,BoardPoint.BGround};
        static readonly int PointCount=Enum.GetValues(typeof(BoardPoint)).Length;

        public BoardLayout Layout { get; }
        public BreakerState BreakerState { get; internal set; }
        public bool SwitchOn { get; internal set; }
        readonly bool[] tight=new bool[PointCount];
        readonly BoardWireEnd[] ends=new BoardWireEnd[PointCount];
        readonly bool[] fitted=new bool[2];

        public WiringBoard() : this(BoardLayout.LampTrainer) { }
        public WiringBoard(BoardLayout layout)
        {
            Layout=layout;
            for(int i=0;i<PointCount;i++) {
                var point=(BoardPoint)i;
                ends[i]=new BoardWireEnd {Terminal=IsTail(point) ? HomeScrew(point):point,Wire=WireAt(point)};
            }
        }
        public WiringBoard Copy()
        {
            var copy=new WiringBoard(Layout) {BreakerState=BreakerState,SwitchOn=SwitchOn};
            for(int i=0;i<PointCount;i++) { copy.tight[i]=tight[i]; copy.ends[i]=ends[i].Copy(); }
            fitted.CopyTo(copy.fitted,0);
            return copy;
        }

        // ---------- Fixture layout ----------
        public static BoardPoint[] ScrewsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Points : layout==BoardLayout.Outlet ? ScrewsA : ScrewsA.Concat(ScrewsB).ToArray();
        /// <summary>The wire ends a learner prepares and lands: the lamp trainer's six, or the outlets' tails.</summary>
        public static BoardPoint[] EndsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Points : layout==BoardLayout.Outlet ? TailsA : TailsA.Concat(TailsB).ToArray();
        public static char[] OutletsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Array.Empty<char>() : layout==BoardLayout.Outlet ? new[]{'A'} : new[]{'A','B'};
        public static BoardPoint[] ScrewsOf(char outlet) => outlet=='B' ? ScrewsB : ScrewsA;
        public static BoardPoint[] TailsOf(char outlet) => outlet=='B' ? TailsB : TailsA;
        public BoardPoint[] Screws => ScrewsOf(Layout);
        public BoardPoint[] Ends => EndsOf(Layout);
        public char[] Outlets => OutletsOf(Layout);
        /// <summary>The point belongs to this board's fixture, as a screw or a wire end.</summary>
        public bool Has(BoardPoint point) => Screws.Contains(point) || Ends.Contains(point);
        public static bool IsTail(BoardPoint point) => point>=BoardPoint.ALine;
        public static bool IsOutletScrew(BoardPoint point) => point>=BoardPoint.AL && point<=BoardPoint.BG;
        /// <summary>'A' or 'B' for an outlet screw or tail; '\0' on the lamp trainer.</summary>
        public static char OutletOf(BoardPoint point) => IsTail(point) ? (point<=BoardPoint.AGround ? 'A':'B') : IsOutletScrew(point) ? (point<=BoardPoint.AG ? 'A':'B') : '\0';
        public static BoardRole RoleOf(BoardPoint point) => point switch {
            BoardPoint.AL or BoardPoint.BL or BoardPoint.ALine or BoardPoint.BLine => BoardRole.Line,
            BoardPoint.AN or BoardPoint.BN or BoardPoint.ANeutral or BoardPoint.BNeutral => BoardRole.Neutral,
            BoardPoint.AG or BoardPoint.BG or BoardPoint.AGround or BoardPoint.BGround => BoardRole.Ground,
            _ => BoardRole.None };
        public static BoardPoint Screw(char outlet,BoardRole role) => ScrewsOf(outlet)[(int)role-1];
        public static BoardPoint Tail(char outlet,BoardRole role) => TailsOf(outlet)[(int)role-1];
        /// <summary>The screw a tail belongs on: line to brass, neutral to silver, ground to green.</summary>
        public static BoardPoint HomeScrew(BoardPoint tail) => Screw(OutletOf(tail),RoleOf(tail));

        public static BoardWire WireAt(BoardPoint point) => RoleOf(point) switch {
            BoardRole.Line => BoardWire.Red, BoardRole.Neutral => BoardWire.White, BoardRole.Ground => BoardWire.Green,
            _ => point==BoardPoint.OutL || point==BoardPoint.SwIn ? BoardWire.Red
                : point==BoardPoint.SwOut || point==BoardPoint.LampL ? BoardWire.Yellow : BoardWire.White };
        public static BoardPoint OtherEnd(BoardPoint point) => point switch {
            BoardPoint.OutL=>BoardPoint.SwIn, BoardPoint.SwIn=>BoardPoint.OutL,
            BoardPoint.SwOut=>BoardPoint.LampL, BoardPoint.LampL=>BoardPoint.SwOut,
            BoardPoint.LampN=>BoardPoint.OutN, _=>BoardPoint.LampN };
        /// <summary>
        /// The adjacent screw on the same device: bare copper here can touch it. On a duplex outlet
        /// the green screw sits between the brass and silver sides, at the bottom of the yoke.
        /// </summary>
        public static BoardPoint Neighbour(BoardPoint point) => point switch {
            BoardPoint.OutL=>BoardPoint.OutN, BoardPoint.OutN=>BoardPoint.OutL,
            BoardPoint.SwIn=>BoardPoint.SwOut, BoardPoint.SwOut=>BoardPoint.SwIn,
            BoardPoint.LampL=>BoardPoint.LampN, BoardPoint.LampN=>BoardPoint.LampL,
            BoardPoint.AL or BoardPoint.AN=>BoardPoint.AG, BoardPoint.AG=>BoardPoint.AL,
            BoardPoint.BL or BoardPoint.BN=>BoardPoint.BG, _=>BoardPoint.BL };
        public static string NodeId(BoardPoint point) => point switch {
            BoardPoint.OutL=>"OUT-L", BoardPoint.OutN=>"OUT-N", BoardPoint.SwIn=>"SW-IN",
            BoardPoint.SwOut=>"SW-OUT", BoardPoint.LampL=>"LAMP-L", BoardPoint.LampN=>"LAMP-N",
            _ when IsTail(point) => "TAIL-"+OutletOf(point)+"-"+RoleOf(point).ToString().ToUpperInvariant(),
            _ => OutletOf(point)+"-"+RoleOf(point).ToString()[0] };
        /// <summary>The terminal or wire end a graph node stands for.</summary>
        public static bool TryPointOfNode(string node,out BoardPoint point)
        {
            foreach(BoardPoint p in Enum.GetValues(typeof(BoardPoint))) if(NodeId(p)==node) { point=p; return true; }
            point=default; return false;
        }
        public static string Name(BoardPoint point) => point switch {
            BoardPoint.OutL=>"supply L terminal", BoardPoint.OutN=>"supply N terminal", BoardPoint.SwIn=>"switch line terminal",
            BoardPoint.SwOut=>"switch load terminal", BoardPoint.LampL=>"lamp holder L terminal", BoardPoint.LampN=>"lamp holder N terminal",
            _ when IsTail(point) => RoleOf(point) switch { BoardRole.Line=>"line wire (red)", BoardRole.Neutral=>"neutral wire (white)", _=>"ground wire (green)" },
            _ => RoleOf(point) switch { BoardRole.Line=>"L screw (brass)", BoardRole.Neutral=>"N screw (silver)", _=>"ground screw (green)" } };
        public static bool TryParsePoint(string value,out BoardPoint point) => Enum.TryParse(value,out point) && Enum.IsDefined(typeof(BoardPoint),point) && value==point.ToString();
        public static bool TryParseOutlet(string value,out char outlet) { outlet=value=="A" ? 'A':value=="B" ? 'B':'\0'; return outlet!='\0'; }

        // ---------- Fixture setup (scenario starting states and previews) ----------
        /// <summary>Sets one termination exactly; an outlet tail lands on its own screw. Used only to author a fixture.</summary>
        public WiringBoard Termination(BoardPoint point,StripLength strip,WireWrap wrap,bool seated,bool screwTight,bool strayStrands=false) =>
            Landed(point,IsTail(point) ? HomeScrew(point):point,strip,wrap,seated,screwTight,strayStrands);
        /// <summary>Lands an outlet tail on any screw of its outlet (a fixture fault), or sets a lamp trainer end.</summary>
        public WiringBoard Landed(BoardPoint end,BoardPoint screw,StripLength strip,WireWrap wrap,bool seated,bool screwTight,bool strayStrands=false)
        {
            var e=ends[(int)end];
            e.Strip=strip; e.Wrap=seated ? wrap:WireWrap.None; e.Seated=seated; e.StrayStrands=strayStrands; e.Terminal=screw;
            tight[(int)screw]=screwTight; return this;
        }
        /// <summary>A neat, correct termination: right strip length, clockwise hook, screw tight.</summary>
        public WiringBoard Terminated(BoardPoint point) => Termination(point,StripLength.Good,WireWrap.Clockwise,true,true);
        /// <summary>An insulated end lying beside its backed-out screw.</summary>
        public WiringBoard Unprepared(BoardPoint point) => Termination(point,StripLength.None,WireWrap.None,false,false);
        /// <summary>An old, frayed end hanging out of the box: bare copper with loose strands, not landed.</summary>
        public WiringBoard Frayed(BoardPoint tail) => Termination(tail,StripLength.Good,WireWrap.None,false,false,true);
        /// <summary>Marks an end as old copper that must be redone (see <see cref="BoardWireEnd.Old"/>).</summary>
        public WiringBoard Aged(BoardPoint end) { ends[(int)end].Old=true; return this; }
        public bool HasOldEnds => Ends.Any(e=>ends[(int)e].Old);
        public WiringBoard Power(BreakerState breaker,bool switchOn) { BreakerState=breaker; SwitchOn=switchOn; return this; }
        /// <summary>The outlet screwed into its box (fitted) or pulled out on its wires.</summary>
        public WiringBoard Fit(char outlet,bool value) { fitted[outlet=='B' ? 1:0]=value; return this; }
        public static WiringBoard Completed()
        {
            var board=new WiringBoard();
            foreach(var point in Points) board.Terminated(point);
            return board;
        }
        /// <summary>Every end landed right and tight, every outlet fitted; the breaker as authored.</summary>
        public static WiringBoard Completed(BoardLayout layout)
        {
            if(layout==BoardLayout.LampTrainer) return Completed();
            var board=new WiringBoard(layout);
            foreach(var tail in EndsOf(layout)) board.Terminated(tail);
            foreach(var outlet in OutletsOf(layout)) board.Fit(outlet,true);
            return board;
        }

        // ---------- State access ----------
        public BoardWireEnd End(BoardPoint point) => ends[(int)point].Copy();
        public bool Tight(BoardPoint point) => tight[(int)point];
        internal BoardWireEnd EndRef(BoardPoint point) => ends[(int)point];
        internal void SetTight(BoardPoint point,bool value) => tight[(int)point]=value;
        internal void SetFitted(char outlet,bool value) => fitted[outlet=='B' ? 1:0]=value;
        public bool Fitted(char outlet) => fitted[outlet=='B' ? 1:0];
        /// <summary>The wire end a learner works with at this point: the trainer's own end, or a tail.</summary>
        public bool HasEnd(BoardPoint point) => Ends.Contains(point);
        /// <summary>The outlet tail seated under this screw, if any.</summary>
        public BoardPoint? TailAt(BoardPoint screw)
        {
            if(!IsOutletScrew(screw)) return null;
            foreach(var tail in TailsOf(OutletOf(screw))) { var e=ends[(int)tail]; if(e.Seated && e.Terminal==screw) return tail; }
            return null;
        }
        /// <summary>The conductor that actually makes contact at this outlet screw.</summary>
        public BoardRole RoleAt(BoardPoint screw) { var tail=TailAt(screw); return tail!=null && Contact(tail.Value) ? RoleOf(tail.Value):BoardRole.None; }

        /// <summary>The landed end conducts to its screw (for an outlet screw: the tail under it does).</summary>
        public bool Contact(BoardPoint point)
        {
            if(IsOutletScrew(point)) { var tail=TailAt(point); return tail!=null && Contact(tail.Value); }
            var end=ends[(int)point];
            return end.Seated && tight[(int)end.Terminal] && end.Strip!=StripLength.None && end.Wrap==WireWrap.Clockwise;
        }
        /// <summary>Bare copper at this end (or under this outlet screw) reaches the neighbouring screw.</summary>
        public bool BridgesNeighbour(BoardPoint point)
        {
            if(IsOutletScrew(point)) { var tail=TailAt(point); return tail!=null && BridgesNeighbour(tail.Value); }
            var end=ends[(int)point];
            return end.Seated && (end.Strip==StripLength.Long || end.StrayStrands);
        }
        public bool Energized => BreakerState==BreakerState.On;

        // ---------- Graph ----------
        /// <summary>Topology with the actual breaker and switch positions.</summary>
        public CircuitTopology LiveTopology() => Build(BreakerState==BreakerState.On,SwitchOn);
        /// <summary>The installation as wired: breaker and switch closed. PEC rules judge this.</summary>
        public CircuitTopology WiringTopology(bool switchClosed=true) => Build(true,switchClosed);
        /// <summary>De-energized topology used by the ohmmeter: supply edges removed.</summary>
        public CircuitTopology DeadTopology() => Build(false,SwitchOn);

        CircuitTopology Build(bool breakerClosed,bool switchClosed,BoardPoint? withoutBridgeAt=null,bool noBridges=false) =>
            Layout==BoardLayout.LampTrainer ? BuildLamp(breakerClosed,switchClosed,withoutBridgeAt) : BuildOutlets(breakerClosed,withoutBridgeAt,noBridges);

        CircuitTopology BuildLamp(bool breakerClosed,bool switchClosed,BoardPoint? withoutBridgeAt)
        {
            var g=new CircuitTopology();
            g.AddNode(SupplyLine,NodeType.PanelBusbar,true,TerminalPolarity.Phase);
            g.AddNode(SupplyNeutral,NodeType.PanelBusbar,false,TerminalPolarity.Neutral);
            g.AddNode(Breaker,NodeType.Protection).BreakerRatingAmps=BreakerAmps;
            // Terminal polarity is left unspecified on this two-wire trainer: the lamp's own
            // filament joins both holder screws, and polarity is taught in Location 2.
            foreach(var point in Points) g.AddNode(NodeId(point),NodeType.Terminal);
            g.AddNode(Lamp,NodeType.Device).LoadAmps=LampAmps;
            if(breakerClosed) {
                g.AddEdge("cb-line",SupplyLine,Breaker,WireGauge.Awg14,InsulationColor.Red,ConductorType.Phase);
                // Two-pole trainer breaker: OFF also opens the neutral side.
                g.AddEdge("cb-neutral",SupplyNeutral,NodeId(BoardPoint.OutN),WireGauge.Awg14,InsulationColor.White,ConductorType.Neutral);
            }
            g.AddEdge("cb-out",Breaker,NodeId(BoardPoint.OutL),WireGauge.Awg14,InsulationColor.Red,ConductorType.Phase);
            if(switchClosed) g.AddEdge("switch-contacts",NodeId(BoardPoint.SwIn),NodeId(BoardPoint.SwOut),WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            g.AddEdge("lamp-centre",NodeId(BoardPoint.LampL),Lamp,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            g.AddEdge("lamp-shell",Lamp,NodeId(BoardPoint.LampN),WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            AddRun(g,BoardWire.Red,BoardPoint.OutL,BoardPoint.SwIn,InsulationColor.Red,ConductorType.Phase);
            AddRun(g,BoardWire.Yellow,BoardPoint.SwOut,BoardPoint.LampL,InsulationColor.Yellow,ConductorType.Phase);
            AddRun(g,BoardWire.White,BoardPoint.LampN,BoardPoint.OutN,InsulationColor.White,ConductorType.Neutral);
            AddBridges(g,Points,withoutBridgeAt);
            return g;
        }
        void AddRun(CircuitTopology g,BoardWire wire,BoardPoint a,BoardPoint b,InsulationColor color,ConductorType conductor)
        {
            if(Contact(a) && Contact(b)) g.AddEdge("wire-"+wire,NodeId(a),NodeId(b),WireGauge.Awg14,color,conductor);
        }
        void AddBridges(CircuitTopology g,IEnumerable<BoardPoint> endPoints,BoardPoint? withoutBridgeAt)
        {
            var bridged=new HashSet<string>();
            foreach(var point in endPoints) {
                if(!BridgesNeighbour(point) || point==withoutBridgeAt) continue;
                var here=ends[(int)point].Terminal; var other=Neighbour(here);
                string key=(int)here<(int)other ? here+"|"+other : other+"|"+here;
                // Bare copper is a phase-typed bridge: it only becomes a short when the BFS can
                // continue from the neighbour to a real neutral return (or onto the ground).
                if(bridged.Add(key)) g.AddEdge("bare-copper-"+key,NodeId(here),NodeId(other),WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            }
        }

        /// <summary>
        /// House branch: a two-pole breaker opens line and neutral; the ground bar stays bonded to
        /// the supply neutral upstream (the service bond), so neutral and ground read the same.
        /// Each tail runs from its bar to its free end, then to whichever screw it is landed on.
        /// </summary>
        CircuitTopology BuildOutlets(bool breakerClosed,BoardPoint? withoutBridgeAt,bool noBridges)
        {
            var g=new CircuitTopology();
            g.AddNode(SupplyLine,NodeType.PanelBusbar,true,TerminalPolarity.Phase);
            g.AddNode(SupplyNeutral,NodeType.PanelBusbar,false,TerminalPolarity.Neutral);
            g.AddNode(Breaker,NodeType.Protection).BreakerRatingAmps=BreakerAmps;
            g.AddNode(HouseLine,NodeType.Terminal); g.AddNode(HouseNeutral,NodeType.Terminal);
            g.AddNode(Earth,NodeType.PanelBusbar,false,TerminalPolarity.Ground);
            foreach(var screw in Screws)
                g.AddNode(NodeId(screw),NodeType.Terminal,false,RoleOf(screw)==BoardRole.Line ? TerminalPolarity.Phase:RoleOf(screw)==BoardRole.Neutral ? TerminalPolarity.Neutral:TerminalPolarity.Ground);
            foreach(var tail in Ends) g.AddNode(NodeId(tail),NodeType.Terminal);
            if(breakerClosed) {
                g.AddEdge("cb-line",SupplyLine,Breaker,WireGauge.Awg14,InsulationColor.Red,ConductorType.Phase);
                g.AddEdge("cb-neutral",SupplyNeutral,HouseNeutral,WireGauge.Awg14,InsulationColor.White,ConductorType.Neutral);
            }
            g.AddEdge("cb-out",Breaker,HouseLine,WireGauge.Awg14,InsulationColor.Red,ConductorType.Phase);
            g.AddEdge("service-bond",SupplyNeutral,Earth,WireGauge.Awg14,InsulationColor.Other,ConductorType.Neutral);
            foreach(var tail in Ends) {
                var role=RoleOf(tail);
                var conductor=Conductor(role);
                var color=role==BoardRole.Line ? InsulationColor.Red:role==BoardRole.Neutral ? InsulationColor.White:InsulationColor.Green;
                g.AddEdge("run-"+tail,role==BoardRole.Line ? HouseLine:role==BoardRole.Neutral ? HouseNeutral:Earth,NodeId(tail),WireGauge.Awg14,color,conductor);
                if(Contact(tail)) g.AddEdge("landed-"+tail,NodeId(tail),NodeId(ends[(int)tail].Terminal),WireGauge.Awg14,color,conductor);
            }
            if(!noBridges) AddBridges(g,Ends,withoutBridgeAt);
            return g;
        }
        static ConductorType Conductor(BoardRole role) => role==BoardRole.Line ? ConductorType.Phase:role==BoardRole.Neutral ? ConductorType.Neutral:ConductorType.Ground;

        public BoardAnalysis Analyze()
        {
            var live=LiveTopology(); var wiring=WiringTopology();
            bool lamp=Layout==BoardLayout.LampTrainer;
            var a=new BoardAnalysis { Live=CircuitStateRules.Resolve(live,wiring,lamp ? PecRuleSet:OutletRuleSet,lamp) };
            a.Lit=lamp && a.Live.State==CircuitState.LiveSafe && BreakerState==BreakerState.On;
            var asWired=CircuitTopology.Validate(wiring);
            a.ShortAsWired=asWired.State==CircuitState.LiveHazardous;
            // An outlet has no load of its own: an empty outlet is not an open circuit.
            a.OpenAsWired=lamp && asWired.State==CircuitState.PowerOff;
            a.FaultNodeId=a.Live.FaultNode?.Id ?? asWired.FaultNode?.Id;
            a.SwitchBypassed=lamp && !a.ShortAsWired && CircuitTopology.Validate(WiringTopology(false)).State==CircuitState.LiveSafe;
            a.Violations=a.Live.Violations;
            if(a.ShortAsWired || a.Live.State==CircuitState.LiveHazardous) a.ShortSite=ShortSite();
            foreach(var point in Ends) {
                var end=ends[(int)point];
                if(!end.Seated) { a.Unconnected.Add(point); continue; }
                if(end.Strip==StripLength.Long) a.ExposedCopper.Add(point);
                if(end.StrayStrands) a.StrayStrands.Add(point);
                if(!Contact(point)) a.LooseTerminations.Add(point);
            }
            if(!lamp) {
                // Which screws hold the wrong conductor is a PEC polarity question, asked of the wiring
                // without its bare-copper bridges so a short is not also reported as a wrong terminal.
                var landed=Build(true,true,null,true);
                foreach(var (node,_) in PecRules.PolarityMismatches(landed)) {
                    var screw=Screws.FirstOrDefault(s=>NodeId(s)==node.Id);
                    if(NodeId(screw)==node.Id && !a.WrongTerminals.Contains(screw)) a.WrongTerminals.Add(screw);
                }
                foreach(var outlet in Outlets) {
                    if(RoleAt(Screw(outlet,BoardRole.Line))==BoardRole.Neutral && RoleAt(Screw(outlet,BoardRole.Neutral))==BoardRole.Line) a.ReversedPolarity.Add(outlet);
                    if(RoleAt(Screw(outlet,BoardRole.Ground))==BoardRole.Line) a.LiveGround.Add(outlet);
                }
            }
            return a;
        }

        BoardPoint? ShortSite()
        {
            // The bridge whose removal clears the short; the first bare copper if no single one does.
            foreach(var point in Ends)
                if(BridgesNeighbour(point) && CircuitTopology.Validate(Build(true,true,point)).State!=CircuitState.LiveHazardous) return point;
            foreach(var point in Ends) if(BridgesNeighbour(point)) return point;
            return null;
        }

        /// <summary>Electrical potential of a terminal while energized: 'L', 'N' or '-' (dead/floating).</summary>
        public char Potential(BoardPoint point) => PotentialIn(LiveTopology(),NodeId(point),BreakerState==BreakerState.On);
        static char PotentialIn(CircuitTopology g,string node,bool energized)
        {
            if(!energized) return '-';
            var line=CircuitTopology.Reachable(g,SupplyLine,false);
            var neutral=CircuitTopology.Reachable(g,SupplyNeutral,false);
            if(line.Contains(node)) return 'L';
            if(neutral.Contains(node)) return 'N';
            // A node joined to only one side through a lamp filament floats at that side's potential.
            bool viaLine=CircuitTopology.Reachable(g,SupplyLine,true).Contains(node);
            bool viaNeutral=CircuitTopology.Reachable(g,SupplyNeutral,true).Contains(node);
            return viaLine && !viaNeutral ? 'L' : viaNeutral && !viaLine ? 'N' : '-';
        }
        /// <summary>A probe touches metal: a screw, or a wire end with its insulation stripped back.</summary>
        bool Probeable(BoardPoint point) => !IsTail(point) || ends[(int)point].Strip!=StripLength.None;

        /// <summary>What the meter shows with its black probe on one terminal and red on another.</summary>
        public MeterReading Measure(MeterMode mode,BoardPoint? black,BoardPoint? red)
        {
            if(mode==MeterMode.Off) return new MeterReading(mode,"");
            if(black==null || red==null || !Probeable(black.Value) || !Probeable(red.Value)) return new MeterReading(mode,mode==MeterMode.Ohms ? OpenDisplay:"0.0");
            if(mode==MeterMode.AcVolts) {
                var g=LiveTopology(); bool energized=BreakerState==BreakerState.On;
                char a=PotentialIn(g,NodeId(black.Value),energized), b=PotentialIn(g,NodeId(red.Value),energized);
                bool across=a!='-' && b!='-' && a!=b;
                return across ? new MeterReading(mode,"230",value:SupplyVolts) : new MeterReading(mode,"0.0",value:0);
            }
            // An ohmmeter on a live circuit reads nonsense and can blow its fuse.
            if(BreakerState==BreakerState.On) return new MeterReading(mode,"Err",misuse:true);
            if(black.Value==red.Value) return new MeterReading(mode,WireOhms.ToString("0.0",CultureInfo.InvariantCulture),true,value:WireOhms);
            int devices=CircuitTopology.DevicesBetween(DeadTopology(),NodeId(black.Value),NodeId(red.Value));
            if(devices<0) return new MeterReading(mode,OpenDisplay);
            if(devices==0) return new MeterReading(mode,WireOhms.ToString("0.0",CultureInfo.InvariantCulture),true,value:WireOhms);
            float ohms=LampColdOhms*devices;
            return new MeterReading(mode,ohms.ToString("0",CultureInfo.InvariantCulture),value:ohms);
        }

        /// <summary>
        /// The two probes span the supply's line and neutral sides as wired, so a reading here
        /// says something about the whole circuit (isolation check or circuit test).
        /// </summary>
        public bool SpansSupply(BoardPoint a,BoardPoint b)
        {
            if(!Probeable(a) || !Probeable(b)) return false;
            var g=WiringTopology();
            char pa=PotentialIn(g,NodeId(a),true), pb=PotentialIn(g,NodeId(b),true);
            // Isolation is always checkable at the supply terminals themselves.
            if((a==BoardPoint.OutL && b==BoardPoint.OutN) || (a==BoardPoint.OutN && b==BoardPoint.OutL)) return true;
            return pa!='-' && pb!='-' && pa!=pb;
        }
        /// <summary>A probe pair that spans the supply at this outlet as it is wired now (for proving it dead).</summary>
        public (BoardPoint black,BoardPoint red)? SpanningPair(char outlet)
        {
            // Black (COM) on the neutral side and red on the line, as the lessons teach.
            int Rank(BoardPoint p,bool red) { var r=RoleOf(p); return red ? (r==BoardRole.Line ? 0:1) : r==BoardRole.Neutral ? 0:r==BoardRole.Ground ? 1:2; }
            var candidates=ScrewsOf(outlet).Concat(TailsOf(outlet)).ToArray();
            foreach(var black in candidates.OrderBy(p=>Rank(p,false))) foreach(var red in candidates.OrderBy(p=>Rank(p,true)))
                if(black!=red && SpansSupply(black,red)) return (black,red);
            return null;
        }
    }
}
