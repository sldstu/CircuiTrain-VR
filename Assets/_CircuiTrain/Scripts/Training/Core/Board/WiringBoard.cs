using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;

namespace CircuiTrain.Training
{
    /// <summary>The six screw terminals on Location 1's TESDA-style wiring board.</summary>
    public enum BoardPoint { OutL, OutN, SwIn, SwOut, LampL, LampN }
    /// <summary>The three conductor runs: line (red), switch leg (yellow) and return (white).</summary>
    public enum BoardWire { Red, Yellow, White }
    public enum BreakerState { Off, On, Tripped }
    public enum MeterMode { Off, AcVolts, Ohms }
    public enum StripLength { None, Good, Long }
    public enum WireWrap { None, Clockwise, CounterClockwise }
    public enum BoardTool { Screwdriver=0, Meter=1, Pliers=2, Stripper=3 }

    /// <summary>One wire end and how it was prepared and landed on its terminal.</summary>
    public sealed class BoardWireEnd
    {
        public BoardWire Wire;
        public BoardPoint Terminal;
        public StripLength Strip;
        public WireWrap Wrap;
        public bool Seated;
        public bool StrayStrands;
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
        public List<PECViolation> Violations=new List<PECViolation>();
        /// <summary>Every termination makes good contact and no bare copper bridges a neighbour.</summary>
        public bool WorkmanshipClean => ExposedCopper.Count==0 && StrayStrands.Count==0 && LooseTerminations.Count==0 && Unconnected.Count==0;
        public bool ReadyToEnergize => WorkmanshipClean && !ShortAsWired && !OpenAsWired && !SwitchBypassed;
    }

    /// <summary>
    /// Replayable state of the wiring board: a 230 V AC trainer supply with a two-pole
    /// breaker, a single-pole switch and one lamp holder joined by red, yellow and white runs.
    /// Electrical consequences are never authored per mission: every verdict and meter reading
    /// comes from rebuilding a <see cref="CircuitTopology"/> and running its BFS and PEC rules.
    /// This is a simulated trainer, not a measurement of a real installation.
    /// </summary>
    public sealed class WiringBoard
    {
        public const string SupplyLine="SUP-L", SupplyNeutral="SUP-N", Breaker="CB", Lamp="LAMP";
        public const float LampColdOhms=176f, WireOhms=.2f, ShortThresholdOhms=5f, SupplyVolts=230f;
        public const string OpenDisplay="OL";
        public const float LampAmps=.11f, BreakerAmps=15f, LongStripPull=.70f, MinimumStripPull=.40f;
        /// <summary>Bare copper per unit of strip pull: a full 1.0 pull exposes 4 cm, so the good range is 1.6 to 2.8 cm.</summary>
        public const float StripCentimetresPerPull=4f;
        public static readonly int[] PecRuleSet={1,2,4,5,6};
        public static readonly BoardPoint[] Points={BoardPoint.OutL,BoardPoint.OutN,BoardPoint.SwIn,BoardPoint.SwOut,BoardPoint.LampL,BoardPoint.LampN};

        public BreakerState BreakerState { get; internal set; }
        public bool SwitchOn { get; internal set; }
        readonly bool[] tight=new bool[6];
        readonly BoardWireEnd[] ends=new BoardWireEnd[6];

        public WiringBoard()
        {
            for(int i=0;i<6;i++) ends[i]=new BoardWireEnd {Terminal=(BoardPoint)i,Wire=WireAt((BoardPoint)i)};
        }
        public WiringBoard Copy()
        {
            var copy=new WiringBoard {BreakerState=BreakerState,SwitchOn=SwitchOn};
            for(int i=0;i<6;i++) { copy.tight[i]=tight[i]; copy.ends[i]=ends[i].Copy(); }
            return copy;
        }

        // ---------- Fixture layout ----------
        public static BoardWire WireAt(BoardPoint point) => point==BoardPoint.OutL || point==BoardPoint.SwIn ? BoardWire.Red
            : point==BoardPoint.SwOut || point==BoardPoint.LampL ? BoardWire.Yellow : BoardWire.White;
        public static BoardPoint OtherEnd(BoardPoint point) => point switch {
            BoardPoint.OutL=>BoardPoint.SwIn, BoardPoint.SwIn=>BoardPoint.OutL,
            BoardPoint.SwOut=>BoardPoint.LampL, BoardPoint.LampL=>BoardPoint.SwOut,
            BoardPoint.LampN=>BoardPoint.OutN, _=>BoardPoint.LampN };
        /// <summary>The adjacent screw on the same device: bare copper here can touch it.</summary>
        public static BoardPoint Neighbour(BoardPoint point) => point switch {
            BoardPoint.OutL=>BoardPoint.OutN, BoardPoint.OutN=>BoardPoint.OutL,
            BoardPoint.SwIn=>BoardPoint.SwOut, BoardPoint.SwOut=>BoardPoint.SwIn,
            BoardPoint.LampL=>BoardPoint.LampN, _=>BoardPoint.LampL };
        public static string NodeId(BoardPoint point) => point switch {
            BoardPoint.OutL=>"OUT-L", BoardPoint.OutN=>"OUT-N", BoardPoint.SwIn=>"SW-IN",
            BoardPoint.SwOut=>"SW-OUT", BoardPoint.LampL=>"LAMP-L", _=>"LAMP-N" };
        public static string Name(BoardPoint point) => point switch {
            BoardPoint.OutL=>"supply L terminal", BoardPoint.OutN=>"supply N terminal", BoardPoint.SwIn=>"switch line terminal",
            BoardPoint.SwOut=>"switch load terminal", BoardPoint.LampL=>"lamp holder L terminal", _=>"lamp holder N terminal" };
        public static bool TryParsePoint(string value,out BoardPoint point) => Enum.TryParse(value,out point) && Enum.IsDefined(typeof(BoardPoint),point) && value==point.ToString();

        // ---------- Fixture setup (scenario starting states and previews) ----------
        /// <summary>Sets one termination exactly. Used only to author a fixture's starting state.</summary>
        public WiringBoard Termination(BoardPoint point,StripLength strip,WireWrap wrap,bool seated,bool screwTight,bool strayStrands=false)
        {
            var end=ends[(int)point];
            end.Strip=strip; end.Wrap=seated ? wrap:WireWrap.None; end.Seated=seated; end.StrayStrands=strayStrands;
            tight[(int)point]=screwTight; return this;
        }
        /// <summary>A neat, correct termination: right strip length, clockwise hook, screw tight.</summary>
        public WiringBoard Terminated(BoardPoint point) => Termination(point,StripLength.Good,WireWrap.Clockwise,true,true);
        /// <summary>An insulated end lying beside its backed-out screw.</summary>
        public WiringBoard Unprepared(BoardPoint point) => Termination(point,StripLength.None,WireWrap.None,false,false);
        public WiringBoard Power(BreakerState breaker,bool switchOn) { BreakerState=breaker; SwitchOn=switchOn; return this; }
        public static WiringBoard Completed()
        {
            var board=new WiringBoard();
            foreach(var point in Points) board.Terminated(point);
            return board;
        }

        // ---------- State access ----------
        public BoardWireEnd End(BoardPoint point) => ends[(int)point].Copy();
        public bool Tight(BoardPoint point) => tight[(int)point];
        internal BoardWireEnd EndRef(BoardPoint point) => ends[(int)point];
        internal void SetTight(BoardPoint point,bool value) => tight[(int)point]=value;

        /// <summary>The landed end conducts to its own screw.</summary>
        public bool Contact(BoardPoint point)
        {
            var end=ends[(int)point];
            return end.Seated && tight[(int)point] && end.Strip!=StripLength.None && end.Wrap==WireWrap.Clockwise;
        }
        /// <summary>Bare copper at this terminal reaches the neighbouring screw.</summary>
        public bool BridgesNeighbour(BoardPoint point)
        {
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

        CircuitTopology Build(bool breakerClosed,bool switchClosed,BoardPoint? withoutBridgeAt=null)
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
            var bridged=new HashSet<string>();
            foreach(var point in Points) {
                if(!BridgesNeighbour(point) || point==withoutBridgeAt) continue;
                var other=Neighbour(point);
                string key=(int)point<(int)other ? point+"|"+other : other+"|"+point;
                // Bare copper is a phase-typed bridge: it only becomes a short when the BFS can
                // continue from the neighbour to a real neutral return.
                if(bridged.Add(key)) g.AddEdge("bare-copper-"+key,NodeId(point),NodeId(other),WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            }
            return g;
        }
        void AddRun(CircuitTopology g,BoardWire wire,BoardPoint a,BoardPoint b,InsulationColor color,ConductorType conductor)
        {
            if(Contact(a) && Contact(b)) g.AddEdge("wire-"+wire,NodeId(a),NodeId(b),WireGauge.Awg14,color,conductor);
        }

        public BoardAnalysis Analyze()
        {
            var live=LiveTopology(); var wiring=WiringTopology();
            var a=new BoardAnalysis { Live=CircuitStateRules.Resolve(live,wiring,PecRuleSet,true) };
            a.Lit=a.Live.State==CircuitState.LiveSafe && BreakerState==BreakerState.On;
            var asWired=CircuitTopology.Validate(wiring);
            a.ShortAsWired=asWired.State==CircuitState.LiveHazardous;
            a.OpenAsWired=asWired.State==CircuitState.PowerOff;
            a.FaultNodeId=a.Live.FaultNode?.Id ?? asWired.FaultNode?.Id;
            a.SwitchBypassed=!a.ShortAsWired && CircuitTopology.Validate(WiringTopology(false)).State==CircuitState.LiveSafe;
            a.Violations=a.Live.Violations;
            if(a.ShortAsWired || a.Live.State==CircuitState.LiveHazardous) a.ShortSite=ShortSite();
            foreach(var point in Points) {
                var end=ends[(int)point];
                if(!end.Seated) { a.Unconnected.Add(point); continue; }
                if(end.Strip==StripLength.Long) a.ExposedCopper.Add(point);
                if(end.StrayStrands) a.StrayStrands.Add(point);
                if(!Contact(point)) a.LooseTerminations.Add(point);
            }
            return a;
        }

        BoardPoint? ShortSite()
        {
            // The bridge whose removal clears the short; the first bare copper if no single one does.
            foreach(var point in Points)
                if(BridgesNeighbour(point) && CircuitTopology.Validate(Build(true,true,point)).State!=CircuitState.LiveHazardous) return point;
            foreach(var point in Points) if(BridgesNeighbour(point)) return point;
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

        /// <summary>What the meter shows with its black probe on one terminal and red on another.</summary>
        public MeterReading Measure(MeterMode mode,BoardPoint? black,BoardPoint? red)
        {
            if(mode==MeterMode.Off) return new MeterReading(mode,"");
            if(black==null || red==null) return new MeterReading(mode,mode==MeterMode.Ohms ? OpenDisplay:"0.0");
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
            var g=WiringTopology();
            char pa=PotentialIn(g,NodeId(a),true), pb=PotentialIn(g,NodeId(b),true);
            // Isolation is always checkable at the supply terminals themselves.
            if((a==BoardPoint.OutL && b==BoardPoint.OutN) || (a==BoardPoint.OutN && b==BoardPoint.OutL)) return true;
            return pa!='-' && pb!='-' && pa!=pb;
        }
    }
}
