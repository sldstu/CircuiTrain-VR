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
    /// be landed on any screw of that outlet. Location 3's lab wall adds the metal around outlet A:
    /// the panel's ground bar, two conduit couplings and two straps (fittings turned with the
    /// screwdriver), the outlet box's green bonding screw, the green bonding jumper's box end, and
    /// the two metal boxes the meter probes. Location 4's factory bay reuses outlets A and B as two
    /// lights' terminal blocks and adds the machines' cable (three tails), circuit 9's terminal block
    /// for the machines, and the lighting circuit's home run, which only the clamp meter reads.
    /// Location 5's distribution panel reuses A and B as the panel ends of two branch circuits (the
    /// breaker's screw, a neutral bar screw and a ground bar screw each; the fan's cable and the
    /// outlet's cable in the panel), adds outlet C on the wall at the far end of the outlet's cable,
    /// and the panel's line bus, neutral bar, metal enclosure and the enclosure's bonding screw.
    /// Append only: recorded evidence names these values.
    /// </summary>
    public enum BoardPoint { OutL, OutN, SwIn, SwOut, LampL, LampN,
        AL, AN, AG, BL, BN, BG,
        ALine, ANeutral, AGround, BLine, BNeutral, BGround,
        GroundBar, Coupling1, Coupling2, Strap1, Strap2, BondScrew, BondJumper, Box1, Box2,
        TapLine, TapNeutral, TapGround, ML, MN, MG, HomeRun,
        CL, CN, CG, CLine, CNeutral, CGround, Bus, NeutralBar, PanelCan, PanelBond }
    /// <summary>Conductor colours: line (red), switch leg (yellow), return (white) and ground (green).</summary>
    public enum BoardWire { Red, Yellow, White, Green }
    public enum BreakerState { Off, On, Tripped }
    /// <summary>The meter's dial. Amps is Location 4's clamp: it reads the current in one conductor, live, without touching metal.</summary>
    public enum MeterMode { Off, AcVolts, Ohms, Amps }
    public enum StripLength { None, Good, Long }
    public enum WireWrap { None, Clockwise, CounterClockwise }
    public enum BoardTool { Screwdriver=0, Meter=1, Pliers=2, Stripper=3 }
    /// <summary>
    /// Which fixture a board models: Location 1's lamp trainer, one or two Location 2 outlets,
    /// Location 3's lab wall (outlet A in a metal box at the end of an EMT conduit run), or Location 4's
    /// factory bay (a row of LED battens on lighting circuit 7, with lights A and B open to work on,
    /// and the machines' cable that belongs on circuit 9), or Location 5's distribution panel DP-1
    /// (circuit 5 for the exhaust fan and circuit 3 for the utility outlet, each on its own breaker).
    /// </summary>
    public enum BoardLayout { LampTrainer, Outlet, TwoOutlets, SchoolBond, FactoryLighting, PowerPanel }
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
        /// <summary>
        /// Location 3: exposed metal (conduit, boxes) and the outlet's ground that no unbroken ground
        /// path ties to the panel's ground bar. Graph node ids; empty when everything is bonded.
        /// </summary>
        public readonly List<string> Unbonded=new List<string>();
        /// <summary>Location 3: couplings and straps whose screws are not tight.</summary>
        public readonly List<BoardPoint> LooseFittings=new List<BoardPoint>();
        /// <summary>Every metal part reaches the ground bar and every fitting is tight.</summary>
        public bool BondingClean => Unbonded.Count==0 && LooseFittings.Count==0;
        public List<PECViolation> Violations=new List<PECViolation>();
        /// <summary>Every termination makes good contact and no bare copper bridges a neighbour.</summary>
        public bool WorkmanshipClean => ExposedCopper.Count==0 && StrayStrands.Count==0 && LooseTerminations.Count==0 && Unconnected.Count==0;
        public bool ReadyToEnergize => WorkmanshipClean && !ShortAsWired && !OpenAsWired && !SwitchBypassed && WrongTerminals.Count==0;
        /// <summary>Location 4: the lighting circuit's current as wired with everything on, and circuit 9's.</summary>
        public float BranchAmps, MachineCircuitAmps;
        /// <summary>Location 4: more current on the lighting circuit than its 20 A breaker and 3.5 mm² wire carry: given time, it trips.</summary>
        public bool Overloaded => BranchAmps>WiringBoard.LightingBreakerAmps+.01f;
        /// <summary>Location 4: the lights (A, B) that would not light as wired.</summary>
        public readonly List<char> DarkLights=new List<char>();
        /// <summary>Location 4: the machines' cable is landed on a light's terminal block instead of circuit 9's.</summary>
        public bool MachinesOnLighting;
        /// <summary>Location 5: breaker slots holding a breaker bigger than the 3.5 mm² wire it feeds (PEC Rule 5): it never trips before the wire cooks.</summary>
        public readonly List<char> OversizedSlots=new List<char>();
        /// <summary>Location 5: breaker slots holding a breaker other than the panel schedule's, though not too big for the wire.</summary>
        public readonly List<char> WrongSlots=new List<char>();
        /// <summary>Location 5: the current through each branch breaker (slot A, slot B) as wired, everything on.</summary>
        public readonly float[] SlotAmps=new float[2];
        /// <summary>Location 5: a branch carries more than its 3.5 mm² wire may.</summary>
        public bool PanelOverloaded;
        /// <summary>Location 5: the loads (the fan, the outlet's load) that would not run as wired.</summary>
        public readonly List<string> DarkLoads=new List<string>();
        /// <summary>Location 5: screws with two wires under them (a breaker or a bar screw takes one).</summary>
        public readonly List<BoardPoint> DoubleTaps=new List<BoardPoint>();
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
        /// <summary>
        /// Location 3's EMT run: panel, conduit 1, coupling 1, conduit 2, junction box 1, conduit 3,
        /// coupling 2, conduit 4, outlet box 2. The conduit is the ground path between them.
        /// </summary>
        public const string Conduit1="CONDUIT-1", Conduit2="CONDUIT-2", Conduit3="CONDUIT-3", Conduit4="CONDUIT-4";
        public static readonly string[] ConduitNodes={Conduit1,Conduit2,Conduit3,Conduit4};
        /// <summary>Location 4: the lighting circuit's home run and switched line, circuit 9's own feed, the machines.</summary>
        public const string LightLine="LIGHT-L", LightNeutral="LIGHT-N", SwitchedLine="SWITCHED-L",
            MachineBreaker="CB-M", MachineLine="MACH-L", MachineNeutral="MACH-N", Machines="MACHINES";
        /// <summary>
        /// Location 4's ratings: lighting circuit 7 on 3.5 mm² wire with a 20 A breaker; circuit 9 for the
        /// machines on 5.5 mm² with 30 A; one 2 × 18 W LED batten draws about 0.16 A; the machines (air
        /// compressor, fan heater and bench grinder) about 21.6 A together.
        /// </summary>
        public const float LightingBreakerAmps=20f, MachineBreakerAmps=30f, BattenAmps=.16f, MachineAmps=21.6f, LitVolts=200f;
        /// <summary>The battens already working in the row besides lights A and B.</summary>
        public const int RowBattens=4;
        /// <summary>
        /// Location 5's panel DP-1: a 60 A two-pole main over the line bus; circuit 5 (the exhaust fan) and
        /// circuit 3 (the utility outlet) both on 3.5 mm² (AWG 12) wire, so the schedule gives each a 20 A
        /// breaker; circuit 1 feeds the room's lights. The fan draws about 7.2 A, the dehumidifier on the
        /// outlet about 13.8 A and the room's lights 1.2 A.
        /// </summary>
        public const float PanelMainAmps=60f, PanelWireAmps=20f, FanAmps=7.2f, OutletLoadAmps=13.8f, RoomLightsAmps=1.2f;
        public const int ScheduleAmps=20;
        /// <summary>The breakers in the parts tray, and the slots on the panel's rail (A: circuit 5, the fan; B: circuit 3, the outlet).</summary>
        public static readonly int[] BreakerSizes={15,20,40};
        public static readonly char[] Slots={'A','B'};
        public const string PanelBus="BUS", PanelNeutral="PANEL-N", Fan="FAN", FanFrame="FAN-FRAME", OutletLoad="OUTLET-LOAD", RoomLights="ROOM-LIGHTS", Can="CAN";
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
        /// <summary>Location 3: outlet A's screws, the box's green screw, then the couplings and straps.</summary>
        static readonly BoardPoint[] SchoolScrews={BoardPoint.AL,BoardPoint.AN,BoardPoint.AG,BoardPoint.BondScrew,BoardPoint.Coupling1,BoardPoint.Coupling2,BoardPoint.Strap1,BoardPoint.Strap2};
        static readonly BoardPoint[] SchoolEnds={BoardPoint.ALine,BoardPoint.ANeutral,BoardPoint.AGround,BoardPoint.BondJumper};
        static readonly BoardPoint[] SchoolFittings={BoardPoint.Strap1,BoardPoint.Coupling1,BoardPoint.Strap2,BoardPoint.Coupling2};
        static readonly BoardPoint[] SchoolMetal={BoardPoint.GroundBar,BoardPoint.Box1,BoardPoint.Box2};
        /// <summary>What must read about 0 Ω to the ground bar: both metal boxes and the outlet's ground.</summary>
        static readonly BoardPoint[] SchoolBondTargets={BoardPoint.Box1,BoardPoint.Box2,BoardPoint.AG};
        /// <summary>Location 4: circuit 9's terminal block, the machines' cable, and what the clamp can go round.</summary>
        static readonly BoardPoint[] ScrewsM={BoardPoint.ML,BoardPoint.MN,BoardPoint.MG}, TailsM={BoardPoint.TapLine,BoardPoint.TapNeutral,BoardPoint.TapGround};
        static readonly BoardPoint[] FactoryScrews=ScrewsA.Concat(ScrewsB).Concat(ScrewsM).ToArray(), FactoryEnds=TailsA.Concat(TailsB).Concat(TailsM).ToArray();
        static readonly BoardPoint[] FactoryClamp={BoardPoint.HomeRun,BoardPoint.ALine,BoardPoint.ANeutral,BoardPoint.BLine,BoardPoint.BNeutral,BoardPoint.TapLine,BoardPoint.TapNeutral};
        /// <summary>Location 5: outlet C's screws and tails, then the panel's screws, wire ends, bare metal and what the clamp reads.</summary>
        static readonly BoardPoint[] ScrewsC={BoardPoint.CL,BoardPoint.CN,BoardPoint.CG}, TailsC={BoardPoint.CLine,BoardPoint.CNeutral,BoardPoint.CGround};
        static readonly BoardPoint[] PanelScrews=ScrewsA.Concat(ScrewsB).Concat(ScrewsC).Append(BoardPoint.PanelBond).ToArray(), PanelEnds=TailsA.Concat(TailsB).Concat(TailsC).ToArray();
        static readonly BoardPoint[] PanelMetal={BoardPoint.Bus,BoardPoint.NeutralBar,BoardPoint.GroundBar,BoardPoint.PanelCan};
        static readonly BoardPoint[] PanelFittings={BoardPoint.PanelBond}, PanelBondTargets={BoardPoint.PanelCan};
        /// <summary>The clamp round the wires at a breaker's screw reads the whole branch; round one cable's red wire, that cable.</summary>
        static readonly BoardPoint[] PanelClamp={BoardPoint.AL,BoardPoint.BL,BoardPoint.ALine,BoardPoint.BLine};
        static readonly int PointCount=Enum.GetValues(typeof(BoardPoint)).Length;

        public BoardLayout Layout { get; }
        public BreakerState BreakerState { get; internal set; }
        public bool SwitchOn { get; internal set; }
        /// <summary>Location 4: the breaker carries the worker's lock and tag; it cannot be switched on until it is removed.</summary>
        public bool LockedOut { get; internal set; }
        /// <summary>Location 4: circuit 9's breaker, which feeds the machines' own terminal block.</summary>
        public bool MachineBreakerOn { get; internal set; }
        readonly bool[] tight=new bool[PointCount];
        readonly BoardWireEnd[] ends=new BoardWireEnd[PointCount];
        /// <summary>Outlets A and B fitted (or lights' covers closed); outlet C fitted. On the panel, A and B share the dead-front.</summary>
        readonly bool[] fitted=new bool[3];
        /// <summary>Location 5: the breaker in each slot (0 = empty, else its rating), and whether its handle is ON.</summary>
        readonly int[] rating=new int[2];
        readonly bool[] branchOn=new bool[2];

        public WiringBoard() : this(BoardLayout.LampTrainer) { }
        public WiringBoard(BoardLayout layout)
        {
            Layout=layout;
            for(int i=0;i<PointCount;i++) {
                var point=(BoardPoint)i;
                ends[i]=new BoardWireEnd {Terminal=Lands(point) ? HomeScrew(point):point,Wire=WireAt(point)};
            }
        }
        public WiringBoard Copy()
        {
            var copy=new WiringBoard(Layout) {BreakerState=BreakerState,SwitchOn=SwitchOn,LockedOut=LockedOut,MachineBreakerOn=MachineBreakerOn};
            for(int i=0;i<PointCount;i++) { copy.tight[i]=tight[i]; copy.ends[i]=ends[i].Copy(); }
            fitted.CopyTo(copy.fitted,0); rating.CopyTo(copy.rating,0); branchOn.CopyTo(copy.branchOn,0);
            return copy;
        }

        // ---------- Fixture layout ----------
        public static BoardPoint[] ScrewsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Points : layout==BoardLayout.Outlet ? ScrewsA
            : layout==BoardLayout.SchoolBond ? SchoolScrews : layout==BoardLayout.FactoryLighting ? FactoryScrews : layout==BoardLayout.PowerPanel ? PanelScrews
            : ScrewsA.Concat(ScrewsB).ToArray();
        /// <summary>The wire ends a learner prepares and lands: the lamp trainer's six, the outlets' tails, and on the lab wall the bonding jumper.</summary>
        public static BoardPoint[] EndsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Points : layout==BoardLayout.Outlet ? TailsA
            : layout==BoardLayout.SchoolBond ? SchoolEnds : layout==BoardLayout.FactoryLighting ? FactoryEnds : layout==BoardLayout.PowerPanel ? PanelEnds
            : TailsA.Concat(TailsB).ToArray();
        public static char[] OutletsOf(BoardLayout layout) => layout==BoardLayout.LampTrainer ? Array.Empty<char>() : layout==BoardLayout.Outlet || layout==BoardLayout.SchoolBond ? new[]{'A'}
            : layout==BoardLayout.PowerPanel ? new[]{'A','B','C'} : new[]{'A','B'};
        /// <summary>Location 3's couplings and straps, in the order a worker meets them from the panel; Location 5's enclosure bonding screw.</summary>
        public static BoardPoint[] FittingsOf(BoardLayout layout) => layout==BoardLayout.SchoolBond ? SchoolFittings : layout==BoardLayout.PowerPanel ? PanelFittings : Array.Empty<BoardPoint>();
        /// <summary>Bare metal the meter can probe that is neither a screw nor a wire end: the ground bar and the boxes; the panel's bus, bars and enclosure.</summary>
        public static BoardPoint[] MetalOf(BoardLayout layout) => layout==BoardLayout.SchoolBond ? SchoolMetal : layout==BoardLayout.PowerPanel ? PanelMetal : Array.Empty<BoardPoint>();
        /// <summary>The parts a continuity test from the ground bar must find bonded.</summary>
        public static BoardPoint[] BondTargetsOf(BoardLayout layout) => layout==BoardLayout.SchoolBond ? SchoolBondTargets : layout==BoardLayout.PowerPanel ? PanelBondTargets : Array.Empty<BoardPoint>();
        /// <summary>Where the meter's probes can go: screws, wire ends and bare metal, never a coupling or strap screw.</summary>
        public static BoardPoint[] ProbesOf(BoardLayout layout) => ScrewsOf(layout).Where(p=>!IsFitting(p)).Concat(EndsOf(layout)).Concat(MetalOf(layout)).ToArray();
        /// <summary>Location 4: the conductors the clamp meter can go round (the home run, the lights' feeds, the machines' cable).</summary>
        public static BoardPoint[] ClampTargetsOf(BoardLayout layout) => layout==BoardLayout.FactoryLighting ? FactoryClamp : layout==BoardLayout.PowerPanel ? PanelClamp : Array.Empty<BoardPoint>();
        /// <summary>An outlet's (or a light's) screws; 'M' is circuit 9's terminal block, 'C' Location 5's utility outlet.</summary>
        public static BoardPoint[] ScrewsOf(char outlet) => outlet=='B' ? ScrewsB : outlet=='M' ? ScrewsM : outlet=='C' ? ScrewsC : ScrewsA;
        public static BoardPoint[] TailsOf(char outlet) => outlet=='B' ? TailsB : outlet=='M' ? TailsM : outlet=='C' ? TailsC : TailsA;
        public BoardPoint[] Screws => ScrewsOf(Layout);
        public BoardPoint[] Ends => EndsOf(Layout);
        public char[] Outlets => OutletsOf(Layout);
        public BoardPoint[] Fittings => FittingsOf(Layout);
        public BoardPoint[] Metal => MetalOf(Layout);
        public BoardPoint[] BondTargets => BondTargetsOf(Layout);
        public BoardPoint[] ClampTargets => ClampTargetsOf(Layout);
        /// <summary>The point belongs to this board's fixture, as a screw, a wire end, bare metal or a conductor the clamp reads.</summary>
        public bool Has(BoardPoint point) => Screws.Contains(point) || Ends.Contains(point) || Metal.Contains(point) || ClampTargets.Contains(point);
        /// <summary>One of an outlet's three conductors in its box (red line, white neutral, green ground).</summary>
        public static bool IsTail(BoardPoint point) => point>=BoardPoint.ALine && point<=BoardPoint.BGround || point>=BoardPoint.CLine && point<=BoardPoint.CGround;
        public static bool IsOutletScrew(BoardPoint point) => point>=BoardPoint.AL && point<=BoardPoint.BG || point>=BoardPoint.CL && point<=BoardPoint.CG;
        /// <summary>The bonding jumper's box end: green wire from the outlet's green screw, meant for the box's green screw.</summary>
        public static bool IsJumper(BoardPoint point) => point==BoardPoint.BondJumper;
        /// <summary>Location 4: one of the machines' cable's three tails.</summary>
        public static bool IsTap(BoardPoint point) => point>=BoardPoint.TapLine && point<=BoardPoint.TapGround;
        /// <summary>Location 4: a screw of circuit 9's terminal block, where the machines belong.</summary>
        public static bool IsMachineScrew(BoardPoint point) => point>=BoardPoint.ML && point<=BoardPoint.MG;
        /// <summary>A wire end whose hook names the screw it goes on (an outlet tail, the bonding jumper or a machine tail).</summary>
        public static bool Lands(BoardPoint point) => IsTail(point) || IsJumper(point) || IsTap(point);
        /// <summary>A screw a landing wire end can go under: an outlet's screws, the outlet box's green screw, circuit 9's block.</summary>
        public static bool IsLandingScrew(BoardPoint point) => IsOutletScrew(point) || point==BoardPoint.BondScrew || IsMachineScrew(point);
        /// <summary>A conduit coupling's setscrew or a conduit strap's screw: fastened, never wired.</summary>
        public static bool IsFitting(BoardPoint point) => point>=BoardPoint.Coupling1 && point<=BoardPoint.Strap2;
        public static bool IsCoupling(BoardPoint point) => point==BoardPoint.Coupling1 || point==BoardPoint.Coupling2;
        /// <summary>'A' or 'B' for an outlet screw or tail, 'A' for outlet A's box screw and jumper; '\0' otherwise.</summary>
        public static char OutletOf(BoardPoint point) => IsTail(point) ? (point<=BoardPoint.AGround ? 'A':point<=BoardPoint.BGround ? 'B':'C')
            : IsOutletScrew(point) ? (point<=BoardPoint.AG ? 'A':point<=BoardPoint.BG ? 'B':'C')
            : point==BoardPoint.BondScrew || point==BoardPoint.BondJumper ? 'A' : IsTap(point) || IsMachineScrew(point) ? 'M' : '\0';
        public static BoardRole RoleOf(BoardPoint point) => point switch {
            BoardPoint.AL or BoardPoint.BL or BoardPoint.ALine or BoardPoint.BLine or BoardPoint.TapLine or BoardPoint.ML or BoardPoint.CL or BoardPoint.CLine => BoardRole.Line,
            BoardPoint.AN or BoardPoint.BN or BoardPoint.ANeutral or BoardPoint.BNeutral or BoardPoint.TapNeutral or BoardPoint.MN or BoardPoint.CN or BoardPoint.CNeutral => BoardRole.Neutral,
            BoardPoint.AG or BoardPoint.BG or BoardPoint.AGround or BoardPoint.BGround or BoardPoint.BondScrew or BoardPoint.BondJumper
                or BoardPoint.TapGround or BoardPoint.MG or BoardPoint.CG or BoardPoint.CGround => BoardRole.Ground,
            _ => BoardRole.None };
        public static BoardPoint Screw(char outlet,BoardRole role) => ScrewsOf(outlet)[(int)role-1];
        public static BoardPoint Tail(char outlet,BoardRole role) => TailsOf(outlet)[(int)role-1];
        /// <summary>The screw a tail belongs on: line to brass, neutral to silver, ground to green; the jumper to the box's green screw.</summary>
        public static BoardPoint HomeScrew(BoardPoint tail) => IsJumper(tail) ? BoardPoint.BondScrew : Screw(OutletOf(tail),RoleOf(tail));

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
            BoardPoint.BL or BoardPoint.BN=>BoardPoint.BG, BoardPoint.BG=>BoardPoint.BL,
            // Bare copper at the box's green screw touches the box itself.
            BoardPoint.BondScrew=>BoardPoint.Box2,
            BoardPoint.ML or BoardPoint.MN=>BoardPoint.MG, BoardPoint.MG=>BoardPoint.ML,
            BoardPoint.CL or BoardPoint.CN=>BoardPoint.CG, BoardPoint.CG=>BoardPoint.CL, _=>point };
        /// <summary>
        /// The neighbour on this board's fixture. In Location 5's panel a breaker's screw sits a finger's
        /// width from the enclosure's metal, and the bar screws sit on their bars.
        /// </summary>
        public BoardPoint NeighbourOf(BoardPoint point) => Layout!=BoardLayout.PowerPanel ? Neighbour(point) : point switch {
            BoardPoint.AL or BoardPoint.BL => BoardPoint.PanelCan,
            BoardPoint.AN or BoardPoint.BN => BoardPoint.NeutralBar,
            BoardPoint.AG or BoardPoint.BG => BoardPoint.GroundBar,
            _ => Neighbour(point) };
        public static string NodeId(BoardPoint point) => point switch {
            BoardPoint.OutL=>"OUT-L", BoardPoint.OutN=>"OUT-N", BoardPoint.SwIn=>"SW-IN",
            BoardPoint.SwOut=>"SW-OUT", BoardPoint.LampL=>"LAMP-L", BoardPoint.LampN=>"LAMP-N",
            BoardPoint.GroundBar=>Earth, BoardPoint.Coupling1=>"COUPLING-1", BoardPoint.Coupling2=>"COUPLING-2",
            BoardPoint.Strap1=>"STRAP-1", BoardPoint.Strap2=>"STRAP-2", BoardPoint.BondScrew=>"BOX-2-SCREW",
            BoardPoint.BondJumper=>"JUMPER", BoardPoint.Box1=>"BOX-1", BoardPoint.Box2=>"BOX-2", BoardPoint.HomeRun=>"HOME-RUN",
            BoardPoint.Bus=>PanelBus, BoardPoint.NeutralBar=>PanelNeutral, BoardPoint.PanelCan=>Can, BoardPoint.PanelBond=>"CAN-BOND",
            _ when IsTail(point) => "TAIL-"+OutletOf(point)+"-"+RoleOf(point).ToString().ToUpperInvariant(),
            _ when IsTap(point) => "TAP-"+RoleOf(point).ToString().ToUpperInvariant(),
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
            BoardPoint.GroundBar=>"ground bar", BoardPoint.Coupling1=>"coupling 1", BoardPoint.Coupling2=>"coupling 2",
            BoardPoint.Strap1=>"strap 1", BoardPoint.Strap2=>"strap 2", BoardPoint.BondScrew=>"box's green screw",
            BoardPoint.BondJumper=>"bonding jumper (green)", BoardPoint.Box1=>"junction box", BoardPoint.Box2=>"outlet box",
            BoardPoint.HomeRun=>"lighting home run", BoardPoint.Bus=>"line bus", BoardPoint.NeutralBar=>"neutral bar",
            BoardPoint.PanelCan=>"panel's metal enclosure", BoardPoint.PanelBond=>"enclosure's bonding screw",
            _ when IsTap(point) => RoleOf(point) switch { BoardRole.Line=>"red wire of the machines' cable", BoardRole.Neutral=>"white wire of the machines' cable", _=>"green wire of the machines' cable" },
            _ when IsMachineScrew(point) => RoleOf(point) switch { BoardRole.Line=>"L terminal of circuit 9", BoardRole.Neutral=>"N terminal of circuit 9", _=>"ground terminal of circuit 9" },
            _ when IsTail(point) => RoleOf(point) switch { BoardRole.Line=>"line wire (red)", BoardRole.Neutral=>"neutral wire (white)", _=>"ground wire (green)" },
            _ => RoleOf(point) switch { BoardRole.Line=>"L screw (brass)", BoardRole.Neutral=>"N screw (silver)", _=>"ground screw (green)" } };
        /// <summary>A point's name on this layout: on Location 5's panel, A and B are the panel ends of circuits 5 and 3.</summary>
        public static string NameIn(BoardLayout layout,BoardPoint point)
        {
            if(layout!=BoardLayout.PowerPanel || !(OutletOf(point)=='A' || OutletOf(point)=='B')) return Name(point);
            string circuit=OutletOf(point)=='A' ? "circuit 5 (the fan)":"circuit 3 (the outlet)";
            string cable=OutletOf(point)=='A' ? "fan's cable":"outlet's cable";
            if(IsTail(point)) return RoleOf(point) switch { BoardRole.Line=>"red wire of the "+cable, BoardRole.Neutral=>"white wire of the "+cable, _=>"green wire of the "+cable };
            return RoleOf(point) switch { BoardRole.Line=>"breaker screw of "+circuit, BoardRole.Neutral=>"neutral bar screw of "+circuit, _=>"ground bar screw of "+circuit };
        }
        public static bool TryParsePoint(string value,out BoardPoint point) => Enum.TryParse(value,out point) && Enum.IsDefined(typeof(BoardPoint),point) && value==point.ToString();
        public static bool TryParseOutlet(string value,out char outlet) { outlet=value=="A" ? 'A':value=="B" ? 'B':value=="C" ? 'C':'\0'; return outlet!='\0'; }

        // ---------- Fixture setup (scenario starting states and previews) ----------
        /// <summary>Sets one termination exactly; an outlet tail lands on its own screw. Used only to author a fixture.</summary>
        public WiringBoard Termination(BoardPoint point,StripLength strip,WireWrap wrap,bool seated,bool screwTight,bool strayStrands=false) =>
            Landed(point,Lands(point) ? HomeScrew(point):point,strip,wrap,seated,screwTight,strayStrands);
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
        public WiringBoard Fit(char outlet,bool value) { if(outlet=='A' || outlet=='B' || outlet=='C') fitted[FitIndex(outlet)]=value; return this; }
        /// <summary>On the panel, A and B are behind one dead-front; everywhere else each outlet (or light) has its own.</summary>
        int FitIndex(char outlet) => outlet=='C' ? 2 : Layout==BoardLayout.PowerPanel || outlet!='B' ? 0:1;
        /// <summary>Location 5: a breaker of this rating in the slot (0 leaves it empty), its handle ON or OFF. Used only to author a fixture.</summary>
        public WiringBoard Slot(char slot,int amps,bool on) { int i=SlotIndex(slot); rating[i]=amps; branchOn[i]=amps>0 && on; return this; }
        /// <summary>Location 4: the worker's lock on the breaker. Used only to author a fixture.</summary>
        public WiringBoard Locked(bool value) { LockedOut=value; return this; }
        /// <summary>Location 4: circuit 9's breaker for the machines. Used only to author a fixture.</summary>
        public WiringBoard MachinePower(bool on) { MachineBreakerOn=on; return this; }
        /// <summary>A coupling's setscrew or a strap's screw, tight or backed off. Used only to author a fixture.</summary>
        public WiringBoard Fastened(BoardPoint fitting,bool value) { tight[(int)fitting]=value; return this; }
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
            foreach(var fitting in FittingsOf(layout)) board.Fastened(fitting,true);
            foreach(var outlet in OutletsOf(layout)) board.Fit(outlet,true);
            // The bay as it should be: the lights' switch on, the machines on their own circuit, live.
            if(layout==BoardLayout.FactoryLighting) { board.SwitchOn=true; board.MachineBreakerOn=true; }
            // The panel as it should be: the schedule's 20 A breaker in each slot, both ON, the dead-front on.
            if(layout==BoardLayout.PowerPanel) board.Slot('A',ScheduleAmps,true).Slot('B',ScheduleAmps,true);
            return board;
        }

        // ---------- State access ----------
        public BoardWireEnd End(BoardPoint point) => ends[(int)point].Copy();
        public bool Tight(BoardPoint point) => tight[(int)point];
        internal BoardWireEnd EndRef(BoardPoint point) => ends[(int)point];
        internal void SetTight(BoardPoint point,bool value) => tight[(int)point]=value;
        internal void SetFitted(char outlet,bool value) { if(outlet=='A' || outlet=='B' || outlet=='C') fitted[FitIndex(outlet)]=value; }
        /// <summary>An outlet screwed into its box, or a light's cover closed over its terminal block (on the panel, its dead-front). Circuit 9's block has no cover.</summary>
        public bool Fitted(char outlet) => (outlet=='A' || outlet=='B' || outlet=='C') && fitted[FitIndex(outlet)];
        /// <summary>Location 5: the dead-front covers the panel's bars, bus and breaker screws (only the handles show).</summary>
        public bool DeadFrontOn => Layout==BoardLayout.PowerPanel && fitted[0];
        public static int SlotIndex(char slot) => slot=='B' ? 1:0;
        /// <summary>The screw of the breaker in this slot: where its circuit's red wire lands.</summary>
        public static BoardPoint SlotScrew(char slot) => slot=='B' ? BoardPoint.BL:BoardPoint.AL;
        /// <summary>The rating of the breaker in this slot; 0 when the slot is empty.</summary>
        public int SlotRating(char slot) => Layout==BoardLayout.PowerPanel ? rating[SlotIndex(slot)]:0;
        /// <summary>A breaker sits in this slot and its handle is ON.</summary>
        public bool BranchOn(char slot) => SlotRating(slot)>0 && branchOn[SlotIndex(slot)];
        internal void SetSlot(char slot,int amps) { int i=SlotIndex(slot); rating[i]=amps; branchOn[i]=false; }
        internal void SetBranch(char slot,bool on) { int i=SlotIndex(slot); branchOn[i]=on && rating[i]>0; }
        /// <summary>The wire end a learner works with at this point: the trainer's own end, or a tail.</summary>
        public bool HasEnd(BoardPoint point) => Ends.Contains(point);
        /// <summary>The landing wire ends this board has at an outlet: its tails, and on the lab wall the jumper.</summary>
        BoardPoint[] LandingEnds(char outlet) => Layout==BoardLayout.SchoolBond && outlet=='A' ? SchoolEnds
            // In the factory a machine tail may sit under a light's screw (the overload's illegal tap).
            : Layout==BoardLayout.FactoryLighting ? TailsOf(outlet).Concat(TailsM).Distinct().ToArray()
            // In the panel both circuits' wires share the bars, and one may sit under the other's breaker.
            : Layout==BoardLayout.PowerPanel && outlet!='C' ? TailsA.Concat(TailsB).ToArray() : TailsOf(outlet);
        /// <summary>A wire end may be landed on this screw: its own outlet's, or on the panel either circuit's.</summary>
        public bool SameBox(BoardPoint end,BoardPoint screw)
        {
            char a=OutletOf(end), b=OutletOf(screw);
            return a==b || Layout==BoardLayout.PowerPanel && a!='C' && b!='C' && a!='\0' && b!='\0';
        }
        /// <summary>The first wire end seated under this screw (an outlet tail before the jumper), if any.</summary>
        public BoardPoint? TailAt(BoardPoint screw)
        {
            if(!IsLandingScrew(screw)) return null;
            foreach(var tail in LandingEnds(OutletOf(screw))) { var e=ends[(int)tail]; if(e.Seated && e.Terminal==screw) return tail; }
            return null;
        }
        /// <summary>Every wire end seated under this screw: one, unless someone stacked two under it.</summary>
        public IEnumerable<BoardPoint> EndsAt(BoardPoint screw)
        {
            if(!IsLandingScrew(screw)) yield break;
            foreach(var tail in LandingEnds(OutletOf(screw))) { var e=ends[(int)tail]; if(e.Seated && e.Terminal==screw) yield return tail; }
        }
        /// <summary>The conductor that actually makes contact at this outlet screw.</summary>
        public BoardRole RoleAt(BoardPoint screw) { var tail=TailAt(screw); return tail!=null && Contact(tail.Value) ? RoleOf(tail.Value):BoardRole.None; }

        /// <summary>The landed end conducts to its screw (for an outlet screw: the tail under it does).</summary>
        public bool Contact(BoardPoint point)
        {
            if(IsLandingScrew(point)) { var tail=TailAt(point); return tail!=null && Contact(tail.Value); }
            var end=ends[(int)point];
            return end.Seated && tight[(int)end.Terminal] && end.Strip!=StripLength.None && end.Wrap==WireWrap.Clockwise;
        }
        /// <summary>Bare copper at this end (or under this outlet screw) reaches the neighbouring screw.</summary>
        public bool BridgesNeighbour(BoardPoint point)
        {
            if(IsLandingScrew(point)) { var tail=TailAt(point); return tail!=null && BridgesNeighbour(tail.Value); }
            var end=ends[(int)point];
            return end.Seated && (end.Strip==StripLength.Long || end.StrayStrands);
        }
        public bool Energized => BreakerState==BreakerState.On;
        /// <summary>
        /// Location 4: the circuit a point is on: 'M' for circuit 9 (its block, and a machine tail landed on it),
        /// 'L' for the lighting circuit. A loose machine tail goes with the others of its cable.
        /// </summary>
        public char CircuitOf(BoardPoint point)
        {
            if(Layout!=BoardLayout.FactoryLighting || point==BoardPoint.HomeRun) return 'L';
            if(IsMachineScrew(point)) return 'M';
            if(!IsTap(point)) return 'L';
            var end=ends[(int)point];
            if(end.Seated) return IsMachineScrew(end.Terminal) ? 'M':'L';
            return TailsM.Any(t=>ends[(int)t].Seated && !IsMachineScrew(ends[(int)t].Terminal)) ? 'L':'M';
        }
        /// <summary>The breaker feeding this point is on (on every other layout: the one breaker).</summary>
        public bool LiveAt(BoardPoint point) => Layout==BoardLayout.PowerPanel ? (OutletOf(point)=='C' ? Energized && BranchOn('B'):Energized)
            : CircuitOf(point)=='M' ? MachineBreakerOn : BreakerState==BreakerState.On;
        /// <summary>Location 4: a machine tail makes contact under a light's screw: the machines run on the lighting circuit.</summary>
        public bool MachinesOnLighting => Layout==BoardLayout.FactoryLighting && TailsM.Any(t=>Contact(t) && !IsMachineScrew(ends[(int)t].Terminal));

        // ---------- Graph ----------
        /// <summary>Topology with the actual breaker and switch positions.</summary>
        public CircuitTopology LiveTopology() => Build(BreakerState==BreakerState.On,SwitchOn,machineClosed:MachineBreakerOn);
        /// <summary>The installation as wired: breaker and switch closed (on the panel, every mounted breaker too). PEC rules judge this.</summary>
        public CircuitTopology WiringTopology(bool switchClosed=true) => Build(true,switchClosed,asWired:true);
        /// <summary>De-energized topology used by the ohmmeter: supply edges removed.</summary>
        public CircuitTopology DeadTopology() => Build(false,SwitchOn,machineClosed:false);

        CircuitTopology Build(bool breakerClosed,bool switchClosed,BoardPoint? withoutBridgeAt=null,bool noBridges=false,bool machineClosed=true,bool asWired=false) =>
            Layout==BoardLayout.LampTrainer ? BuildLamp(breakerClosed,switchClosed,withoutBridgeAt)
            : Layout==BoardLayout.FactoryLighting ? BuildFactory(breakerClosed,switchClosed,machineClosed,withoutBridgeAt,noBridges)
            : Layout==BoardLayout.PowerPanel ? BuildPanel(breakerClosed,asWired,withoutBridgeAt,noBridges)
            : BuildOutlets(breakerClosed,withoutBridgeAt,noBridges);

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
                var here=ends[(int)point].Terminal; var other=NeighbourOf(here);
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
            foreach(var screw in Screws.Where(IsLandingScrew))
                g.AddNode(NodeId(screw),NodeType.Terminal,false,RoleOf(screw)==BoardRole.Line ? TerminalPolarity.Phase:RoleOf(screw)==BoardRole.Neutral ? TerminalPolarity.Neutral:TerminalPolarity.Ground);
            foreach(var tail in Ends) g.AddNode(NodeId(tail),NodeType.Terminal);
            bool school=Layout==BoardLayout.SchoolBond;
            if(school) AddConduit(g);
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
                // On the lab wall no green wire comes from the panel: the conduit carries the ground to
                // the box, and one green jumper joins the outlet's green screw (its ground tail end) to it.
                if(school && role==BoardRole.Ground) {
                    if(tail==BoardPoint.AGround) g.AddEdge("jumper",NodeId(BoardPoint.AGround),NodeId(BoardPoint.BondJumper),WireGauge.Awg14,color,conductor);
                } else g.AddEdge("run-"+tail,role==BoardRole.Line ? HouseLine:role==BoardRole.Neutral ? HouseNeutral:Earth,NodeId(tail),WireGauge.Awg14,color,conductor);
                if(Contact(tail)) g.AddEdge("landed-"+tail,NodeId(tail),NodeId(ends[(int)tail].Terminal),WireGauge.Awg14,color,conductor);
            }
            if(!noBridges) AddBridges(g,Ends,withoutBridgeAt);
            // The polarity check keeps each wire's own role; the electrical graphs let unbonded metal float.
            if(school && !noBridges) Float(g);
            return g;
        }
        /// <summary>
        /// Metal and green wire that no ground path ties to the ground bar are not grounding conductors:
        /// they float. Fault current has nowhere to go through them, so the line touching one trips
        /// nothing; it only makes the metal live.
        /// </summary>
        static void Float(CircuitTopology g)
        {
            var reach=CircuitTopology.Reachable(g,Earth,true,e=>e.Conductor==ConductorType.Ground);
            foreach(var edge in g.Edges)
                if(edge.Conductor==ConductorType.Ground && !(reach.Contains(edge.NodeAId) && reach.Contains(edge.NodeBId))) edge.Conductor=ConductorType.Phase;
        }
        /// <summary>
        /// Location 3's metal, all ground conductors: the panel's connector ties conduit 1 to the
        /// ground bar; each coupling joins two lengths only while its setscrew bites; the box
        /// connectors join conduit and boxes; the green screw is threaded into the outlet box.
        /// </summary>
        void AddConduit(CircuitTopology g)
        {
            foreach(var id in ConduitNodes) g.AddNode(id,NodeType.Terminal);
            g.AddNode(NodeId(BoardPoint.Box1),NodeType.Terminal); g.AddNode(NodeId(BoardPoint.Box2),NodeType.Terminal);
            void Metal(string id,string a,string b) => g.AddEdge(id,a,b,WireGauge.Awg14,InsulationColor.Other,ConductorType.Ground);
            Metal("panel-connector",Earth,Conduit1);
            if(Tight(BoardPoint.Coupling1)) Metal("coupling-1",Conduit1,Conduit2);
            Metal("connector-1",Conduit2,NodeId(BoardPoint.Box1));
            Metal("connector-2",NodeId(BoardPoint.Box1),Conduit3);
            if(Tight(BoardPoint.Coupling2)) Metal("coupling-2",Conduit3,Conduit4);
            Metal("connector-3",Conduit4,NodeId(BoardPoint.Box2));
            Metal("box-screw",NodeId(BoardPoint.Box2),NodeId(BoardPoint.BondScrew));
        }
        /// <summary>The metal, and the outlet's ground, that must reach the ground bar.</summary>
        public static readonly string[] BondedParts={Conduit1,Conduit2,Conduit3,Conduit4,"BOX-1","BOX-2","A-G"};
        /// <summary>What must reach the ground bar on this layout: the lab's metal, or the panel's enclosure.</summary>
        static string[] BondedPartsOf(BoardLayout layout) => layout==BoardLayout.PowerPanel ? new[]{Can}:BondedParts;
        /// <summary>
        /// Parts no ground conductor ties to the ground bar. Only ground paths count: a neutral also
        /// reaches the bar through the service bond, but a box hung on the neutral is not grounded.
        /// </summary>
        static IEnumerable<string> UnbondedIn(CircuitTopology g,BoardLayout layout=BoardLayout.SchoolBond)
        {
            var reach=CircuitTopology.Reachable(g,Earth,true,e=>e.Conductor==ConductorType.Ground);
            return BondedPartsOf(layout).Where(p=>!reach.Contains(p));
        }
        /// <summary>This box, the outlet's ground (<see cref="BoardPoint.AG"/>), or the panel's enclosure is tied to the ground bar as wired.</summary>
        public bool Bonded(BoardPoint point) => (Layout==BoardLayout.SchoolBond || Layout==BoardLayout.PowerPanel) && !UnbondedIn(WiringTopology(),Layout).Contains(NodeId(point));
        /// <summary>
        /// The lab's ground conductors that really reach the ground bar as wired (edge ids): the ground
        /// path as far as it goes, for the guide's green line. Empty on any other layout.
        /// </summary>
        public HashSet<string> GroundReach()
        {
            var reach=new HashSet<string>();
            if(Layout!=BoardLayout.SchoolBond && Layout!=BoardLayout.PowerPanel) return reach;
            var g=WiringTopology();
            var nodes=CircuitTopology.Reachable(g,Earth,true,e=>e.Conductor==ConductorType.Ground);
            foreach(var edge in g.Edges)
                if(edge.Conductor==ConductorType.Ground && nodes.Contains(edge.NodeAId) && nodes.Contains(edge.NodeBId)) reach.Add(edge.Id);
            return reach;
        }
        static ConductorType Conductor(BoardRole role) => role==BoardRole.Line ? ConductorType.Phase:role==BoardRole.Neutral ? ConductorType.Neutral:ConductorType.Ground;
        static InsulationColor Insulation(BoardRole role) => role==BoardRole.Line ? InsulationColor.Red:role==BoardRole.Neutral ? InsulationColor.White:InsulationColor.Green;
        static TerminalPolarity Polarity(BoardRole role) => role==BoardRole.Line ? TerminalPolarity.Phase:role==BoardRole.Neutral ? TerminalPolarity.Neutral:TerminalPolarity.Ground;

        /// <summary>
        /// Location 4's bay. Lighting circuit 7: a two-pole 20 A breaker, its home run to the bay's switch,
        /// then the switched line along the row of battens (four already working, lights A and B with
        /// their tails from the run to their terminal blocks). Circuit 9: its own 30 A breaker and
        /// terminal block, where the machines' cable belongs. Each light's driver, and the machines,
        /// are loads between their L and N; the ground bar is bonded to the supply neutral upstream.
        /// </summary>
        CircuitTopology BuildFactory(bool breakerClosed,bool switchClosed,bool machineClosed,BoardPoint? withoutBridgeAt,bool noBridges)
        {
            var g=new CircuitTopology();
            g.AddNode(SupplyLine,NodeType.PanelBusbar,true,TerminalPolarity.Phase);
            g.AddNode(SupplyNeutral,NodeType.PanelBusbar,false,TerminalPolarity.Neutral);
            g.AddNode(Earth,NodeType.PanelBusbar,false,TerminalPolarity.Ground);
            g.AddNode(Breaker,NodeType.Protection).BreakerRatingAmps=LightingBreakerAmps;
            g.AddNode(MachineBreaker,NodeType.Protection).BreakerRatingAmps=MachineBreakerAmps;
            foreach(var id in new[]{LightLine,LightNeutral,SwitchedLine,MachineLine,MachineNeutral}) g.AddNode(id,NodeType.Terminal);
            // A light's driver takes its two leads either way round, so its terminals are not polarity-checked
            // by the graph (Analyze checks each wire's role on them); circuit 9's block is.
            foreach(var screw in Screws) g.AddNode(NodeId(screw),NodeType.Terminal,false,IsMachineScrew(screw) ? Polarity(RoleOf(screw)):TerminalPolarity.Unspecified);
            foreach(var end in Ends) g.AddNode(NodeId(end),NodeType.Terminal);
            // Lighting circuit 7 is 3.5 mm² (AWG 12, 20 A); circuit 9 and the machines' cable are 5.5 mm² (AWG 10, 30 A).
            const WireGauge Lights=WireGauge.Awg12, Heavy=WireGauge.Awg10;
            void Wire(string id,string a,string b,BoardRole role,WireGauge gauge=Lights) => g.AddEdge(id,a,b,gauge,Insulation(role),Conductor(role));
            void Part(string id,string a,string b,ConductorType conductor,WireGauge gauge=Lights) => g.AddEdge(id,a,b,gauge,InsulationColor.Other,conductor);
            if(breakerClosed) { Part("cb-line",SupplyLine,Breaker,ConductorType.Phase); Part("cb-neutral",SupplyNeutral,LightNeutral,ConductorType.Neutral); }
            Part("home-run",Breaker,LightLine,ConductorType.Phase);
            if(switchClosed) Part("light-switch",LightLine,SwitchedLine,ConductorType.Phase);
            if(machineClosed) { Part("cbm-line",SupplyLine,MachineBreaker,ConductorType.Phase,Heavy); Part("cbm-neutral",SupplyNeutral,MachineNeutral,ConductorType.Neutral,Heavy); }
            Part("machine-run",MachineBreaker,MachineLine,ConductorType.Phase,Heavy);
            Part("service-bond",SupplyNeutral,Earth,ConductorType.Neutral);
            // Circuit 9's terminal block: its own wires already sit under each screw.
            Wire("m-feed-l",MachineLine,NodeId(BoardPoint.ML),BoardRole.Line,Heavy);
            Wire("m-feed-n",NodeId(BoardPoint.MN),MachineNeutral,BoardRole.Neutral,Heavy);
            Wire("m-feed-g",NodeId(BoardPoint.MG),Earth,BoardRole.Ground,Heavy);
            // The battens already working in the row, on the switched line.
            for(int i=1;i<=RowBattens;i++) {
                string d="BATTEN-"+i; g.AddNode(d,NodeType.Device).LoadAmps=BattenAmps;
                Part(d+"-l",SwitchedLine,d,ConductorType.Phase); Part(d+"-n",d,LightNeutral,ConductorType.Neutral);
            }
            // Lights A and B: each driver between its block's L and N screws.
            foreach(var unit in Outlets) {
                string d="LUM-"+unit; g.AddNode(d,NodeType.Device).LoadAmps=BattenAmps;
                Part(d+"-l",NodeId(Screw(unit,BoardRole.Line)),d,ConductorType.Phase); Part(d+"-n",d,NodeId(Screw(unit,BoardRole.Neutral)),ConductorType.Phase);
            }
            // The machines, at the far end of their cable.
            g.AddNode(Machines,NodeType.Device).LoadAmps=MachineAmps;
            Part("machines-l",NodeId(BoardPoint.TapLine),Machines,ConductorType.Phase,Heavy); Part("machines-n",Machines,NodeId(BoardPoint.TapNeutral),ConductorType.Phase,Heavy);
            foreach(var tail in Ends) {
                var role=RoleOf(tail);
                // A light's tails come from the row's run: switched line, neutral, ground.
                if(!IsTap(tail)) Wire("run-"+tail,role==BoardRole.Line ? SwitchedLine:role==BoardRole.Neutral ? LightNeutral:Earth,NodeId(tail),role);
                if(Contact(tail)) Wire("landed-"+tail,NodeId(tail),NodeId(ends[(int)tail].Terminal),role,IsTap(tail) ? Heavy:Lights);
            }
            if(!noBridges) AddBridges(g,Ends,withoutBridgeAt);
            return g;
        }
        /// <summary>
        /// Location 5's distribution panel DP-1. The supply comes through a 60 A two-pole main to the line
        /// bus; the neutral bar and the ground bar are bonded at the service. Circuit 1 (the room's lights)
        /// is always there. Each slot's breaker, when one is mounted, joins the bus to its screw while its
        /// handle is ON. Circuit 5's cable runs from its three wires in the panel to the exhaust fan (its
        /// green wire to the fan's frame); circuit 3's cable runs to outlet C on the wall, where the room's
        /// dehumidifier is plugged in. The enclosure's metal reaches the ground bar only while its bonding
        /// screw is tight. Bus and bars are heavy (AWG 4) so only the branch wiring is held to its size.
        /// </summary>
        CircuitTopology BuildPanel(bool mainClosed,bool asWired,BoardPoint? withoutBridgeAt,bool noBridges)
        {
            var g=new CircuitTopology();
            g.AddNode(SupplyLine,NodeType.PanelBusbar,true,TerminalPolarity.Phase);
            g.AddNode(SupplyNeutral,NodeType.PanelBusbar,false,TerminalPolarity.Neutral);
            g.AddNode(Earth,NodeType.PanelBusbar,false,TerminalPolarity.Ground);
            g.AddNode(Breaker,NodeType.Protection).BreakerRatingAmps=PanelMainAmps;
            g.AddNode(PanelBus,NodeType.Terminal); g.AddNode(PanelNeutral,NodeType.Terminal); g.AddNode(Can,NodeType.Terminal); g.AddNode(FanFrame,NodeType.Terminal);
            foreach(var screw in Screws.Where(IsLandingScrew)) g.AddNode(NodeId(screw),NodeType.Terminal,false,Polarity(RoleOf(screw)));
            foreach(var end in Ends) g.AddNode(NodeId(end),NodeType.Terminal);
            const WireGauge Branch=WireGauge.Awg12, Heavy=WireGauge.Awg4;
            void Wire(string id,string a,string b,BoardRole role,WireGauge gauge=Branch) => g.AddEdge(id,a,b,gauge,Insulation(role),Conductor(role));
            void Part(string id,string a,string b,ConductorType conductor,WireGauge gauge=Heavy) => g.AddEdge(id,a,b,gauge,InsulationColor.Other,conductor);
            if(mainClosed) { Part("cb-line",SupplyLine,Breaker,ConductorType.Phase); Part("cb-neutral",SupplyNeutral,PanelNeutral,ConductorType.Neutral); }
            Part("main-out",Breaker,PanelBus,ConductorType.Phase);
            Part("service-bond",SupplyNeutral,Earth,ConductorType.Neutral);
            // Circuit 1, the room's lights: always there, always on.
            g.AddNode("CB-1",NodeType.Protection).BreakerRatingAmps=15;
            g.AddNode(RoomLights,NodeType.Device).LoadAmps=RoomLightsAmps;
            Part("cb1-in",PanelBus,"CB-1",ConductorType.Phase);
            Part("cb1-out","CB-1",RoomLights,ConductorType.Phase,WireGauge.Awg14); Part("cb1-n",RoomLights,PanelNeutral,ConductorType.Neutral,WireGauge.Awg14);
            // The two slots: a mounted breaker joins the bus to its screw while its handle is ON (as wired: always).
            foreach(var slot in Slots) {
                int amps=rating[SlotIndex(slot)]; if(amps<=0) continue;
                string id="CB-"+slot, lower=slot.ToString().ToLowerInvariant();
                g.AddNode(id,NodeType.Protection).BreakerRatingAmps=amps;
                if(asWired || branchOn[SlotIndex(slot)]) Part("cb"+lower+"-in",PanelBus,id,ConductorType.Phase);
                Wire("cb"+lower+"-out",id,NodeId(SlotScrew(slot)),BoardRole.Line);
            }
            // The bars: every screw on the neutral bar is the neutral, on the ground bar the ground.
            foreach(var slot in Slots) {
                Part("nbar-"+slot,PanelNeutral,NodeId(WiringBoard.Screw(slot,BoardRole.Neutral)),ConductorType.Neutral);
                Part("gbar-"+slot,Earth,NodeId(WiringBoard.Screw(slot,BoardRole.Ground)),ConductorType.Ground);
            }
            // Circuit 5: the fan at the far end of its cable, its frame on the green wire.
            g.AddNode(Fan,NodeType.Device).LoadAmps=FanAmps;
            Wire("run-ALine",NodeId(BoardPoint.ALine),Fan,BoardRole.Line); Wire("run-ANeutral",Fan,NodeId(BoardPoint.ANeutral),BoardRole.Neutral);
            Wire("run-AGround",NodeId(BoardPoint.AGround),FanFrame,BoardRole.Ground);
            // Circuit 3: its cable from the panel to outlet C, and the dehumidifier plugged into the outlet.
            foreach(var role in new[]{BoardRole.Line,BoardRole.Neutral,BoardRole.Ground})
                Wire("run-"+Tail('B',role),NodeId(Tail('B',role)),NodeId(Tail('C',role)),role);
            g.AddNode(OutletLoad,NodeType.Device).LoadAmps=OutletLoadAmps;
            Part("plug-l",NodeId(BoardPoint.CL),OutletLoad,ConductorType.Phase,WireGauge.Awg14); Part("plug-n",OutletLoad,NodeId(BoardPoint.CN),ConductorType.Neutral,WireGauge.Awg14);
            // Each wire end to whatever screw it is landed on.
            foreach(var end in Ends) if(Contact(end)) Wire("landed-"+end,NodeId(end),NodeId(ends[(int)end].Terminal),RoleOf(end));
            // The enclosure's metal: bonded to the ground bar only while its screw is tight.
            if(Tight(BoardPoint.PanelBond)) Part("can-bond",Earth,Can,ConductorType.Ground);
            if(!noBridges) { AddBridges(g,Ends,withoutBridgeAt); Float(g); }
            return g;
        }
        /// <summary>The graph edge a clamp round this conductor reads: on the panel, round the wires at a breaker's screw, that breaker's whole branch.</summary>
        public static string ClampEdge(BoardPoint point) => point==BoardPoint.HomeRun ? "home-run"
            : point==BoardPoint.TapLine ? "machines-l" : point==BoardPoint.TapNeutral ? "machines-n"
            : point==BoardPoint.AL ? "cba-out" : point==BoardPoint.BL ? "cbb-out" : "run-"+point;
        /// <summary>Location 4: the currents as wired, everything switched on (the lighting circuit's load is judged on this).</summary>
        public LoadFlow WiredFlow() => LoadFlow.Solve(Build(true,true,null,false,true,asWired:true),SupplyVolts);
        /// <summary>Location 4: the currents now, with the breakers and the switch as they are.</summary>
        public LoadFlow LiveFlow() => LoadFlow.Solve(LiveTopology(),SupplyVolts);
        public static string AmpsText(float amps) => amps<10 ? amps.ToString("0.00",CultureInfo.InvariantCulture):amps.ToString("0.0",CultureInfo.InvariantCulture);

        public BoardAnalysis Analyze()
        {
            var live=LiveTopology(); var wiring=WiringTopology();
            bool lamp=Layout==BoardLayout.LampTrainer;
            // The panel's loads make it "live and safe" whenever it runs, so its PEC checks are read one by one
            // below rather than letting any of them turn the whole verdict into a fault.
            var a=new BoardAnalysis { Live=CircuitStateRules.Resolve(live,wiring,lamp ? PecRuleSet:Layout==BoardLayout.PowerPanel ? PanelRuleSet:OutletRuleSet,lamp) };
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
                var landed=Build(true,true,null,true,asWired:true);
                foreach(var (node,_) in PecRules.PolarityMismatches(landed)) {
                    var screw=Screws.FirstOrDefault(s=>NodeId(s)==node.Id);
                    if(NodeId(screw)==node.Id && !a.WrongTerminals.Contains(screw)) a.WrongTerminals.Add(screw);
                }
                foreach(var outlet in Outlets) {
                    if(RoleAt(Screw(outlet,BoardRole.Line))==BoardRole.Neutral && RoleAt(Screw(outlet,BoardRole.Neutral))==BoardRole.Line) a.ReversedPolarity.Add(outlet);
                    if(RoleAt(Screw(outlet,BoardRole.Ground))==BoardRole.Line) a.LiveGround.Add(outlet);
                }
                if(Layout==BoardLayout.SchoolBond) {
                    a.Unbonded.AddRange(UnbondedIn(wiring));
                    foreach(var fitting in Fittings) if(!Tight(fitting)) a.LooseFittings.Add(fitting);
                }
                if(Layout==BoardLayout.PowerPanel) AnalyzePanel(a,wiring);
                if(Layout==BoardLayout.FactoryLighting) {
                    var flow=WiredFlow();
                    a.BranchAmps=flow.EdgeAmps("home-run"); a.MachineCircuitAmps=flow.EdgeAmps("machine-run");
                    foreach(var unit in Outlets) if(flow.DeviceVolts("LUM-"+unit)<LitVolts) a.DarkLights.Add(unit);
                    a.MachinesOnLighting=MachinesOnLighting;
                    foreach(var screw in Screws)
                        if(!IsMachineScrew(screw) && RoleAt(screw)!=BoardRole.None && RoleAt(screw)!=RoleOf(screw) && !a.WrongTerminals.Contains(screw)) a.WrongTerminals.Add(screw);
                }
            }
            return a;
        }

        /// <summary>Location 5: the enclosure's bond, each slot's breaker against its wire and the schedule, each branch's load, and double taps.</summary>
        void AnalyzePanel(BoardAnalysis a,CircuitTopology wiring)
        {
            a.Unbonded.AddRange(UnbondedIn(wiring,Layout));
            foreach(var fitting in Fittings) if(!Tight(fitting)) a.LooseFittings.Add(fitting);
            var flow=WiredFlow();
            foreach(var slot in Slots) {
                int amps=SlotRating(slot);
                a.SlotAmps[SlotIndex(slot)]=flow.EdgeAmps(ClampEdge(SlotScrew(slot)));
                if(amps>PanelWireAmps) a.OversizedSlots.Add(slot); else if(amps>0 && amps!=ScheduleAmps) a.WrongSlots.Add(slot);
                if(a.SlotAmps[SlotIndex(slot)]>PanelWireAmps+.01f) a.PanelOverloaded=true;
            }
            // PEC Rule 5 says the same of an oversized breaker, as the engine words it.
            var oversized=PecRules.Rule5_ImproperBreakerSizing(wiring); if(oversized!=null) a.Violations.Add(oversized);
            foreach(var load in new[]{Fan,OutletLoad}) if(flow.DeviceVolts(load)<LitVolts) a.DarkLoads.Add(load);
            foreach(var screw in Screws.Where(IsLandingScrew)) if(EndsAt(screw).Count()>1) a.DoubleTaps.Add(screw);
        }
        /// <summary>Location 5's PEC verdict: protection present; polarity, sizing and bonding are read one by one.</summary>
        static readonly int[] PanelRuleSet={4};

        BoardPoint? ShortSite()
        {
            // The bridge whose removal clears the short; the first bare copper if no single one does.
            foreach(var point in Ends)
                if(BridgesNeighbour(point) && CircuitTopology.Validate(Build(true,true,point,asWired:true)).State!=CircuitState.LiveHazardous) return point;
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
        /// <summary>A probe touches metal: a screw, bare metal, or a wire end with its insulation stripped back.</summary>
        bool Probeable(BoardPoint point) => !IsFitting(point) && (!Lands(point) || ends[(int)point].Strip!=StripLength.None);

        /// <summary>What the meter shows with its black probe on one terminal and red on another.</summary>
        public MeterReading Measure(MeterMode mode,BoardPoint? black,BoardPoint? red)
        {
            if(mode==MeterMode.Off) return new MeterReading(mode,"");
            if(mode==MeterMode.Amps) {
                // The clamp closes round one conductor: no metal is touched, so live is fine.
                if(black==null || !ClampTargets.Contains(black.Value)) return new MeterReading(mode,AmpsText(0),value:0);
                float amps=LiveFlow().EdgeAmps(ClampEdge(black.Value));
                return new MeterReading(mode,AmpsText(amps),value:amps);
            }
            if(black==null || red==null || !Probeable(black.Value) || !Probeable(red.Value)) return new MeterReading(mode,mode==MeterMode.Ohms ? OpenDisplay:"0.0");
            if(mode==MeterMode.AcVolts) {
                var g=LiveTopology(); bool energized=BreakerState==BreakerState.On;
                char a=PotentialIn(g,NodeId(black.Value),energized), b=PotentialIn(g,NodeId(red.Value),energized);
                bool across=a!='-' && b!='-' && a!=b;
                return across ? new MeterReading(mode,"230",value:SupplyVolts) : new MeterReading(mode,"0.0",value:0);
            }
            // An ohmmeter on a live circuit reads nonsense and can blow its fuse.
            if(Layout==BoardLayout.FactoryLighting || Layout==BoardLayout.PowerPanel ? LiveAt(black.Value) || LiveAt(red.Value) : BreakerState==BreakerState.On) return new MeterReading(mode,"Err",misuse:true);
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
