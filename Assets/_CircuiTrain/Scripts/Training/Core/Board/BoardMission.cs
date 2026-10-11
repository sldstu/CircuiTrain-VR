using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>Starting fixtures. Append only: replayed evidence depends on these values.</summary>
    public enum BoardScenario { GuidedBuild, GuidedFix, MadameShort, MadameRevenge, ToolBasics,
        // Location 2, the residential house.
        ResidentialIntro, ResidentialSolo, Revvy }
    public enum MistakeSeverity { Small, Workmanship, Dangerous }
    public enum BoardMistakeKind { LiveWork, EnergizedShort, NotIsolated, UnverifiedWork, UntestedEnergize, OhmsOnLive, ExposedCopper, WrongWrap,
        // Location 2 outlets (appended).
        EnergizedLiveGround, EnergizedReversedPolarity, EnergizedWrongTerminal }
    /// <summary>What the scene should show for the latest observation.</summary>
    public enum BoardEffect { None, Trip, Shock, Lit, Beep }

    public sealed class BoardMistake
    {
        public BoardMistakeKind Kind;
        public MistakeSeverity Severity;
        public int Cost;
        public string Where;
        public int EventIndex;
        public static MistakeSeverity SeverityOf(BoardMistakeKind kind) => kind switch {
            BoardMistakeKind.LiveWork => MistakeSeverity.Dangerous,
            BoardMistakeKind.EnergizedShort => MistakeSeverity.Dangerous,
            BoardMistakeKind.EnergizedLiveGround => MistakeSeverity.Dangerous,
            BoardMistakeKind.ExposedCopper => MistakeSeverity.Workmanship,
            BoardMistakeKind.WrongWrap => MistakeSeverity.Workmanship,
            BoardMistakeKind.EnergizedReversedPolarity => MistakeSeverity.Workmanship,
            BoardMistakeKind.EnergizedWrongTerminal => MistakeSeverity.Workmanship,
            _ => MistakeSeverity.Small };
        public static int CostOf(MistakeSeverity severity) => severity==MistakeSeverity.Dangerous ? 40 : severity==MistakeSeverity.Workmanship ? 15 : 5;
        public static string Describe(BoardMistakeKind kind) => kind switch {
            BoardMistakeKind.LiveWork => "Worked on the wiring while the breaker was ON",
            BoardMistakeKind.EnergizedShort => "Switched power into a short circuit",
            BoardMistakeKind.NotIsolated => "Worked with the breaker tripped instead of switched OFF",
            BoardMistakeKind.UnverifiedWork => "Touched the wiring before proving it dead with the meter",
            BoardMistakeKind.UntestedEnergize => "Switched on without testing the circuit first",
            BoardMistakeKind.OhmsOnLive => "Used the ohms setting on a live circuit",
            BoardMistakeKind.ExposedCopper => "Left bare copper sticking out past the terminal",
            BoardMistakeKind.EnergizedLiveGround => "Powered an outlet with the line on its ground screw",
            BoardMistakeKind.EnergizedReversedPolarity => "Powered an outlet with line and neutral swapped",
            BoardMistakeKind.EnergizedWrongTerminal => "Powered an outlet with a wire on the wrong screw",
            _ => "Wrapped the wire counter-clockwise, so it squeezed out loose" };
        public BoardMistake Copy() => (BoardMistake)MemberwiseClone();
    }

    /// <summary>
    /// Replayable work on a wiring board for one mission or practice. Every consequence —
    /// trips, live work, tests, HP — is derived from the recorded actions and the board graph.
    /// </summary>
    public sealed class BoardMissionState
    {
        public BoardScenario Scenario { get; private set; }
        public WiringBoard Board { get; private set; }
        public BoardLayout Layout => Board.Layout;
        readonly List<BoardMistake> mistakes=new List<BoardMistake>();
        public IReadOnlyList<BoardMistake> Mistakes => mistakes;
        public bool IsolationVerified { get; private set; }
        public bool EverIsolated { get; private set; }
        public bool TestedSinceChange { get; private set; }
        public bool HasTest { get; private set; }
        public MeterReading LastTest { get; private set; }
        public bool LastTestSwitchOn { get; private set; }
        public bool HasReading { get; private set; }
        public MeterReading LastReading { get; private set; }
        public BoardPoint? LastBlack { get; private set; }
        public BoardPoint? LastRed { get; private set; }
        public BoardEffect LastEffect { get; private set; }
        public string LastEffectAt { get; private set; }
        public int EffectSequence { get; private set; }
        public int Events { get; private set; }
        public bool Demonstrated { get; internal set; }
        readonly HashSet<string> inspected=new HashSet<string>();
        public bool Inspected(string target) => inspected.Contains(target);
        /// <summary>Outlet checks done on the live, finished outlets since power last came on: "A:LN", "A:GL", "A:GN".</summary>
        readonly HashSet<string> checks=new HashSet<string>();
        bool untestedCharged, notIsolatedCharged, unverifiedCharged, ohmsCharged;
        BoardAnalysis cachedAnalysis; int cachedAt=-1;

        public BoardMissionState(BoardScenario scenario)
        {
            Scenario=scenario; Board=BoardScenarios.Start(scenario);
            // Tool basics starts on a board Ohmar has already switched off and proven dead.
            if(scenario==BoardScenario.ToolBasics) { IsolationVerified=true; EverIsolated=true; }
        }
        public BoardMissionState Copy()
        {
            var c=new BoardMissionState(Scenario) {
                Board=Board.Copy(), IsolationVerified=IsolationVerified, EverIsolated=EverIsolated, TestedSinceChange=TestedSinceChange,
                HasTest=HasTest, LastTest=LastTest, LastTestSwitchOn=LastTestSwitchOn, HasReading=HasReading, LastReading=LastReading,
                LastBlack=LastBlack, LastRed=LastRed, LastEffect=LastEffect, LastEffectAt=LastEffectAt, EffectSequence=EffectSequence,
                Events=Events, Demonstrated=Demonstrated, untestedCharged=untestedCharged, notIsolatedCharged=notIsolatedCharged,
                unverifiedCharged=unverifiedCharged, ohmsCharged=ohmsCharged };
            c.mistakes.AddRange(mistakes.Select(m=>m.Copy()));
            foreach(var i in inspected) c.inspected.Add(i);
            foreach(var k in checks) c.checks.Add(k);
            return c;
        }

        public BoardAnalysis Analysis { get { if(cachedAt!=Events) { cachedAnalysis=Board.Analyze(); cachedAt=Events; } return cachedAnalysis; } }
        public int HP => Math.Max(0,100-mistakes.Sum(m=>m.Cost));
        public float HP01 => HP/100f;
        public bool Scored => Scenario==BoardScenario.MadameShort || Scenario==BoardScenario.MadameRevenge || Scenario==BoardScenario.ResidentialSolo || Scenario==BoardScenario.Revvy;
        public bool GameOver => Scored && HP<60;
        public bool IsOutletJob => Layout!=BoardLayout.LampTrainer;
        public bool Complete => IsOutletJob
            ? Board.BreakerState==BreakerState.On && Analysis.ReadyToEnergize && !Board.HasOldEnds && Board.Outlets.All(o=>Board.Fitted(o) && OutletChecked(o))
            : Board.BreakerState==BreakerState.On && Analysis.Lit && Analysis.ReadyToEnergize;
        public int MistakeCount(MistakeSeverity severity) => mistakes.Count(m=>m.Severity==severity);

        // ---------- Outlet checks: line–neutral, line–ground and neutral–ground on the live outlet ----------
        public static readonly string[] CheckPairs={"LN","GL","GN"};
        public static string CheckKey(BoardRole a,BoardRole b)
        {
            char x=a.ToString()[0], y=b.ToString()[0];
            return x<y ? x+""+y : y+""+x;
        }
        public bool Checked(char outlet,string pair) => checks.Contains(outlet+":"+pair);
        public bool OutletChecked(char outlet) => CheckPairs.All(p=>Checked(outlet,p));

        // ---------- The boss's health: verified progress, never time or clicks ----------
        /// <summary>This outlet screw holds its own conductor, cleanly and tight.</summary>
        public bool ScrewRight(BoardPoint screw) => Board.RoleAt(screw)==WiringBoard.RoleOf(screw) && !Board.BridgesNeighbour(screw)
            && !(Board.TailAt(screw) is BoardPoint tail && Board.End(tail).Old);
        public bool[] Milestones {
            get {
                var a=Analysis; var b=Board;
                bool clean=a.ExposedCopper.Count==0 && a.StrayStrands.Count==0 && !a.ShortAsWired;
                switch(Scenario) {
                    case BoardScenario.MadameShort:
                        return new[]{ EverIsolated, b.Contact(BoardPoint.SwIn) && !b.BridgesNeighbour(BoardPoint.SwIn), clean, Complete };
                    case BoardScenario.MadameRevenge:
                        return new[]{ EverIsolated, b.Contact(BoardPoint.OutL), clean,
                            new[]{BoardPoint.SwIn,BoardPoint.SwOut,BoardPoint.LampL,BoardPoint.OutN}.All(p=>b.Contact(p) && !b.BridgesNeighbour(p)), Complete };
                    case BoardScenario.ResidentialSolo:
                        return new[]{ EverIsolated, ScrewRight(BoardPoint.AL), ScrewRight(BoardPoint.AN), ScrewRight(BoardPoint.AG), Complete };
                    case BoardScenario.Revvy:
                        return new[]{ EverIsolated,
                            b.RoleAt(BoardPoint.AL)==BoardRole.Line && b.RoleAt(BoardPoint.AN)==BoardRole.Neutral,
                            b.RoleAt(BoardPoint.BL)==BoardRole.Line && b.RoleAt(BoardPoint.BG)==BoardRole.Ground,
                            b.Screws.All(ScrewRight) && clean, Complete };
                    default: return Array.Empty<bool>();
                }
            }
        }
        public int MilestonesReached => Milestones.Count(m=>m);
        public float BossHealth01 { get { var m=Milestones; return m.Length==0 ? 0:1-m.Count(x=>x)/(float)m.Length; } }

        // ---------- Observations ----------
        internal bool Apply(TrainingAction action,string target,string value,int eventIndex)
        {
            if(!BoardAssessment.Valid(action,target,value,Layout)) return false;
            Events++; LastEffect=BoardEffect.None;
            switch(action) {
                case TrainingAction.BoardDemonstration: Demonstrated=true; return true;
                case TrainingAction.BoardInspect: inspected.Add(target); return true;
                case TrainingAction.BoardWork: {
                    var point=BoardAssessment.WorkPoint(target);
                    return TouchWiring(point.ToString(),WiringBoard.NodeId(point),eventIndex);
                }
                case TrainingAction.BoardMount: {
                    WiringBoard.TryParseOutlet(target,out char outlet);
                    // Unscrewing an outlet from its box handles it by its live terminals.
                    if(!TouchWiring("outlet-"+outlet,WiringBoard.NodeId(WiringBoard.Screw(outlet,BoardRole.Line)),eventIndex)) return false;
                    bool fit=value=="fit";
                    if(fit==Board.Fitted(outlet)) return false;
                    Board.SetFitted(outlet,fit); return true;
                }
                case TrainingAction.BoardStrip: {
                    WiringBoard.TryParsePoint(target,out var point);
                    if(!Board.HasEnd(point) || Board.Energized || OutletClosed(point)) return false;
                    var end=Board.EndRef(point);
                    if(end.Seated) return false;
                    float pull=float.Parse(value,CultureInfo.InvariantCulture);
                    end.Strip=pull>WiringBoard.LongStripPull ? StripLength.Long:StripLength.Good;
                    end.StrayStrands=false; end.Wrap=WireWrap.None;
                    WiringChanged(); return true;
                }
                case TrainingAction.BoardSeat: {
                    WiringBoard.TryParsePoint(target,out var point);
                    if(!Board.HasEnd(point) || Board.Energized || OutletClosed(point)) return false;
                    var end=Board.EndRef(point);
                    BoardAssessment.TrySeat(value,out var screw,out bool clockwise);
                    var onto=WiringBoard.IsTail(point) ? screw ?? WiringBoard.HomeScrew(point):point;
                    if(end.Seated || end.Strip==StripLength.None || Board.Tight(onto)) return false;
                    if(WiringBoard.IsTail(point) && (WiringBoard.OutletOf(onto)!=WiringBoard.OutletOf(point) || Board.TailAt(onto)!=null)) return false;
                    end.Seated=true; end.Terminal=onto; end.Wrap=clockwise ? WireWrap.Clockwise:WireWrap.CounterClockwise;
                    WiringChanged(); return true;
                }
                case TrainingAction.BoardTurn: {
                    WiringBoard.TryParsePoint(target,out var point);
                    if(!Board.Screws.Contains(point) || Board.Energized || OutletClosed(point)) return false;
                    bool tighten=value=="tighten";
                    if(tighten==Board.Tight(point)) return false;
                    Board.SetTight(point,tighten);
                    if(tighten) {
                        var under=WiringBoard.IsOutletScrew(point) ? Board.TailAt(point):point;
                        var end=under!=null ? Board.EndRef(under.Value):null;
                        if(end!=null && end.Seated && end.Wrap==WireWrap.CounterClockwise) Mistake(BoardMistakeKind.WrongWrap,point.ToString(),eventIndex);
                        if(end!=null && end.Seated && end.Strip==StripLength.Long) Mistake(BoardMistakeKind.ExposedCopper,point.ToString(),eventIndex);
                    }
                    WiringChanged(); return true;
                }
                case TrainingAction.BoardRemove: {
                    WiringBoard.TryParsePoint(target,out var point);
                    if(!Board.HasEnd(point) || Board.Energized || OutletClosed(point)) return false;
                    var end=Board.EndRef(point);
                    if(!end.Seated || Board.Tight(end.Terminal)) return false;
                    end.Seated=false; end.Wrap=WireWrap.None;
                    if(WiringBoard.IsTail(point)) end.Terminal=WiringBoard.HomeScrew(point);
                    // Old copper off a screw is cut back and stripped fresh before it goes on again.
                    if(end.Old) { end.Old=false; end.StrayStrands=true; }
                    WiringChanged(); return true;
                }
                case TrainingAction.BoardBreaker: {
                    if(value=="off") {
                        if(Board.BreakerState==BreakerState.Off) return false;
                        Board.BreakerState=BreakerState.Off; StartIsolation(); return true;
                    }
                    if(Board.BreakerState!=BreakerState.Off) return false;
                    Board.BreakerState=BreakerState.On;
                    ohmsCharged=false;
                    return Energized(eventIndex);
                }
                case TrainingAction.BoardSwitch: {
                    if(IsOutletJob) return false;
                    bool on=value=="on";
                    if(on==Board.SwitchOn) return false;
                    Board.SwitchOn=on;
                    if(on && Board.Energized) return Energized(eventIndex);
                    return true;
                }
                case TrainingAction.BoardMeasure: {
                    var (black,red)=BoardAssessment.ProbePair(target);
                    if(!Board.Has(black) || !Board.Has(red)) return false;
                    var mode=(MeterMode)Enum.Parse(typeof(MeterMode),value);
                    var reading=Board.Measure(mode,black,red);
                    LastReading=reading; HasReading=true; LastBlack=black; LastRed=red;
                    if(reading.Misuse) { if(!ohmsCharged) { ohmsCharged=true; Mistake(BoardMistakeKind.OhmsOnLive,target,eventIndex); } return true; }
                    if(reading.Beep) Effect(BoardEffect.Beep,target);
                    bool spans=Board.SpansSupply(black,red);
                    if(mode==MeterMode.AcVolts && Board.BreakerState==BreakerState.Off && reading.IsZeroVolts && spans) { IsolationVerified=true; EverIsolated=true; }
                    if(mode==MeterMode.Ohms && !Board.Energized && spans) {
                        TestedSinceChange=true; HasTest=true; LastTest=reading; LastTestSwitchOn=Board.SwitchOn; untestedCharged=false;
                    }
                    // A check counts on a fitted, live outlet: probes in its slots, one pair of roles at a time.
                    char outlet=WiringBoard.OutletOf(black);
                    if(mode==MeterMode.AcVolts && Board.Energized && WiringBoard.IsOutletScrew(black) && WiringBoard.IsOutletScrew(red)
                        && WiringBoard.OutletOf(red)==outlet && black!=red && Board.Fitted(outlet))
                        checks.Add(outlet+":"+CheckKey(WiringBoard.RoleOf(black),WiringBoard.RoleOf(red)));
                    return true;
                }
            }
            return false;
        }

        /// <summary>A tool or a hand touches the wiring: the isolation rules decide whether that is safe.</summary>
        bool TouchWiring(string where,string at,int eventIndex)
        {
            if(Board.BreakerState==BreakerState.On) {
                Mistake(BoardMistakeKind.LiveWork,where,eventIndex);
                Effect(BoardEffect.Shock,at);
                return false;
            }
            if(Board.BreakerState==BreakerState.Tripped && !notIsolatedCharged) { notIsolatedCharged=true; Mistake(BoardMistakeKind.NotIsolated,where,eventIndex); }
            else if(Board.BreakerState==BreakerState.Off && !IsolationVerified && !unverifiedCharged) { unverifiedCharged=true; Mistake(BoardMistakeKind.UnverifiedWork,where,eventIndex); }
            return true;
        }
        /// <summary>An outlet screwed into its box hides its screws and tails: pull it out first.</summary>
        bool OutletClosed(BoardPoint point)
        {
            char outlet=WiringBoard.OutletOf(point);
            return outlet!='\0' && Board.Fitted(outlet);
        }

        bool Energized(int eventIndex)
        {
            var live=Board.Analyze();
            cachedAt=-1; checks.Clear();
            if(live.Live.State==CircuiTrain.Graph.CircuitState.LiveHazardous) {
                // Protection trips; the trip is not isolation and the incident stays recorded.
                Board.BreakerState=BreakerState.Tripped;
                string site=live.ShortSite!=null ? WiringBoard.NodeId(live.ShortSite.Value):live.FaultNodeId ?? "";
                Mistake(BoardMistakeKind.EnergizedShort,site,eventIndex);
                Effect(BoardEffect.Trip,site);
                StartIsolation();
                return false;
            }
            if(IsOutletJob) {
                // Nothing trips: the danger waits in the outlet for whoever plugs something in.
                foreach(var outlet in live.LiveGround) {
                    var screw=WiringBoard.Screw(outlet,BoardRole.Ground);
                    Mistake(BoardMistakeKind.EnergizedLiveGround,screw.ToString(),eventIndex); Effect(BoardEffect.Shock,WiringBoard.NodeId(screw));
                }
                foreach(var outlet in live.ReversedPolarity) Mistake(BoardMistakeKind.EnergizedReversedPolarity,"outlet-"+outlet,eventIndex);
                bool explained(BoardPoint s) => live.LiveGround.Contains(WiringBoard.OutletOf(s)) || live.ReversedPolarity.Contains(WiringBoard.OutletOf(s));
                var other=live.WrongTerminals.FirstOrDefault(s=>!explained(s));
                if(live.WrongTerminals.Any(s=>!explained(s))) Mistake(BoardMistakeKind.EnergizedWrongTerminal,other.ToString(),eventIndex);
                if(!TestedSinceChange && !untestedCharged) { untestedCharged=true; Mistake(BoardMistakeKind.UntestedEnergize,"",eventIndex); }
                return true;
            }
            if(Board.SwitchOn && !TestedSinceChange && !untestedCharged) { untestedCharged=true; Mistake(BoardMistakeKind.UntestedEnergize,"",eventIndex); }
            if(live.Lit) Effect(BoardEffect.Lit,WiringBoard.Lamp);
            return true;
        }
        void StartIsolation() { IsolationVerified=false; unverifiedCharged=false; notIsolatedCharged=false; checks.Clear(); }
        void WiringChanged() { TestedSinceChange=false; untestedCharged=false; checks.Clear(); }
        void Effect(BoardEffect effect,string at) { LastEffect=effect; LastEffectAt=at; EffectSequence++; }
        void Mistake(BoardMistakeKind kind,string where,int eventIndex)
        {
            var severity=BoardMistake.SeverityOf(kind);
            mistakes.Add(new BoardMistake {Kind=kind,Severity=severity,Cost=BoardMistake.CostOf(severity),Where=where,EventIndex=eventIndex});
        }
    }

    /// <summary>Starting boards. Faults are physical terminations, never flags.</summary>
    public static class BoardScenarios
    {
        public static BoardLayout LayoutOf(BoardScenario scenario) => scenario==BoardScenario.Revvy ? BoardLayout.TwoOutlets
            : scenario==BoardScenario.ResidentialIntro || scenario==BoardScenario.ResidentialSolo ? BoardLayout.Outlet : BoardLayout.LampTrainer;

        public static WiringBoard Start(BoardScenario scenario)
        {
            switch(scenario) {
                case BoardScenario.GuidedBuild:
                    // Supply side pre-wired; the learner lands red at the switch, yellow and white at the lamp.
                    return WiringBoard.Completed().Unprepared(BoardPoint.SwIn).Unprepared(BoardPoint.LampL).Unprepared(BoardPoint.LampN).Power(BreakerState.On,false);
                case BoardScenario.GuidedFix:
                    // The over-stripped yellow end from Ohmar's demonstration has just tripped the breaker.
                    return WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true).Power(BreakerState.Tripped,true);
                case BoardScenario.ToolBasics:
                    // Breaker off, switch on: both lamp-holder ends unprepared, Ohmar's N and the learner's L.
                    return WiringBoard.Completed().Unprepared(BoardPoint.LampL).Unprepared(BoardPoint.LampN).Power(BreakerState.Off,true);
                case BoardScenario.MadameShort:
                    // Energized board. Stray strands at the lamp holder hide behind the open switch,
                    // and the red line is not yet landed at the switch.
                    return WiringBoard.Completed().Unprepared(BoardPoint.SwIn)
                        .Termination(BoardPoint.LampL,StripLength.Good,WireWrap.Clockwise,true,true,true).Power(BreakerState.On,false);
                case BoardScenario.MadameRevenge:
                    // Revenge: an open line (counter-clockwise hook pushed out at L) hides a short
                    // (over-stripped return at the lamp holder); four device-side ends to prepare.
                    return WiringBoard.Completed()
                        .Termination(BoardPoint.OutL,StripLength.Good,WireWrap.CounterClockwise,true,true)
                        .Termination(BoardPoint.LampN,StripLength.Long,WireWrap.Clockwise,true,true)
                        .Unprepared(BoardPoint.SwIn).Unprepared(BoardPoint.SwOut).Unprepared(BoardPoint.LampL).Unprepared(BoardPoint.OutN)
                        .Power(BreakerState.On,false);
                case BoardScenario.ResidentialIntro:
                case BoardScenario.ResidentialSolo:
                    // The old outlet is still in its box on a live branch. It works, but its copper is
                    // blackened and brittle from years of heat (it sparks): every connection is redone.
                    return WiringBoard.Completed(BoardLayout.Outlet)
                        .Aged(BoardPoint.ALine).Aged(BoardPoint.ANeutral).Aged(BoardPoint.AGround)
                        .Power(BreakerState.On,false);
                default:
                    // Revvy reverses things. Outlet A: line and neutral swapped (a lamp still lights).
                    // Outlet B: line and ground swapped (a metal case would be live). Madame Short's
                    // leftover: outlet A's ground hooked the wrong way, pushed out loose under its screw.
                    return WiringBoard.Completed(BoardLayout.TwoOutlets)
                        .Landed(BoardPoint.ALine,BoardPoint.AN,StripLength.Good,WireWrap.Clockwise,true,true)
                        .Landed(BoardPoint.ANeutral,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true)
                        .Landed(BoardPoint.AGround,BoardPoint.AG,StripLength.Good,WireWrap.CounterClockwise,true,true)
                        .Landed(BoardPoint.BLine,BoardPoint.BG,StripLength.Good,WireWrap.Clockwise,true,true)
                        .Landed(BoardPoint.BGround,BoardPoint.BL,StripLength.Good,WireWrap.Clockwise,true,true)
                        .Power(BreakerState.On,false);
            }
        }
    }
}
