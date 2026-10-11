using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The wiring-board missions of Locations 1 and 2. Scored missions (Madame Short's two
    /// encounters, the residential solo job and Revvy) are scored by the player's remaining HP:
    /// every mistake costs HP, the final score is the HP left, and HP below 60 ends the attempt.
    /// The four rubric categories record where those points went.
    /// </summary>
    public static class BoardAssessment
    {
        public const string BasicsMissionId="HUB-BASICS-01", ConnectMissionId="HUB-CONNECT-01";
        public const string MadameMissionId="HUB-MADAME-01", RevengeMissionId="HUB-MADAME-02";
        public const string BasicsVersion="hub-tool-basics-1", ConnectVersion="hub-first-connection-1";
        /// <summary>Tool basics on the wiring board (strip, hook, tighten, test), recorded as its own lesson.</summary>
        public const string BasicsBoardVersion="hub-tool-basics-2";
        public const string MadameVersion="hub-madame-board-1", RevengeVersion="hub-madame-revenge-1";
        public const string RubricVersion="gdd-0.10-board-hp-1", FixtureVersion="tesda-board-230v-1", FeedbackVersion="board-coaching-1";
        // Location 2, the residential house: Aling Kuryenta's introduction, the solo outlet job, Revvy.
        public const string ResIntroMissionId="RES-INTRO-01", ResSoloMissionId="RES-SOLO-01", RevvyMissionId="RES-BOSS-01";
        // -2: the introduction and the solo job start from the old outlet still in its box (owner, 2026-10-12).
        public const string ResIntroVersion="res-outlet-intro-2", ResSoloVersion="res-outlet-solo-2", RevvyVersion="res-revvy-1";
        public const string ResRubricVersion="gdd-0.11-res-hp-1", ResFixtureVersion="house-outlet-230v-1", ResFeedbackVersion="res-coaching-1";
        public const int PassHP=60;
        public static readonly string[] SymbolIds={"supply","switch","lamp","wire"};
        static readonly string[] InspectTargets={"switch","lamp","supply","panel"};
        static readonly string[] OutletInspectTargets={"panel","outlet-A","outlet-B"};

        public static bool IsBoss(string missionId) => missionId==MadameMissionId || missionId==RevengeMissionId;
        public static bool IsBoardMission(string missionId) => missionId==ConnectMissionId || IsBoss(missionId);
        public static bool IsLocationOne(string missionId) => missionId==BasicsMissionId || IsBoardMission(missionId);
        public static bool IsResidential(string missionId) => missionId==ResIntroMissionId || missionId==ResSoloMissionId || missionId==RevvyMissionId;
        public static bool IsResidentialScored(string missionId) => missionId==ResSoloMissionId || missionId==RevvyMissionId;
        /// <summary>A scored wiring-board mission: HP is the score and an attempt is saved.</summary>
        public static bool IsScored(string missionId) => IsBoss(missionId) || IsResidentialScored(missionId);
        /// <summary>Any mission played on a wiring board, Location 1 or 2.</summary>
        public static bool IsBoardCampaign(string missionId) => IsLocationOne(missionId) || IsResidential(missionId);
        public static BoardScenario Scenario(string missionId) => missionId switch {
            RevengeMissionId => BoardScenario.MadameRevenge, ResSoloMissionId => BoardScenario.ResidentialSolo,
            RevvyMissionId => BoardScenario.Revvy, ResIntroMissionId => BoardScenario.ResidentialIntro, _ => BoardScenario.MadameShort };
        public static string Version(string missionId) => missionId switch {
            MadameMissionId => MadameVersion, RevengeMissionId => RevengeVersion, ConnectMissionId => ConnectVersion, BasicsMissionId => BasicsVersion,
            ResIntroMissionId => ResIntroVersion, ResSoloMissionId => ResSoloVersion, RevvyMissionId => RevvyVersion, _ => null };
        public static string RubricOf(string missionId) => IsResidential(missionId) ? ResRubricVersion:RubricVersion;
        public static string FixtureOf(string missionId) => IsResidential(missionId) ? ResFixtureVersion:FixtureVersion;
        public static string FeedbackOf(string missionId) => IsResidential(missionId) ? ResFeedbackVersion:FeedbackVersion;
        /// <summary>Who wins when HP falls below 60, if anyone does.</summary>
        public static string BossName(string missionId) => IsBoss(missionId) ? "Madame Short":missionId==RevvyMissionId ? "Revvy":null;

        // ---------------------------------------------------------------- evidence vocabulary
        /// <summary>Location 1's vocabulary, exactly as recorded before Location 2 existed.</summary>
        public static bool Valid(TrainingAction action,string target,string value) => Valid(action,target,value,BoardLayout.LampTrainer);
        /// <summary>Is this observation well formed on a board of this layout? Targets must belong to its fixture.</summary>
        public static bool Valid(TrainingAction action,string target,string value,BoardLayout layout)
        {
            target??=""; value??="";
            bool lamp=layout==BoardLayout.LampTrainer;
            bool Point(string text,out BoardPoint point) => WiringBoard.TryParsePoint(text,out point) && On(point,layout);
            bool End(string text) => Point(text,out var p) && WiringBoard.EndsOf(layout).Contains(p);
            bool Screw(string text) => Point(text,out var p) && WiringBoard.ScrewsOf(layout).Contains(p);
            switch(action) {
                case TrainingAction.BoardWork: return TryWork(target,out _,out var at) && On(at,layout) && value=="";
                case TrainingAction.BoardStrip:
                    return End(target) && float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float pull)
                        && !float.IsNaN(pull) && pull>=WiringBoard.MinimumStripPull && pull<=1.0001f;
                case TrainingAction.BoardSeat:
                    if(lamp) return End(target) && (value=="cw" || value=="ccw");
                    return End(target) && TrySeat(value,out var onto,out _) && onto!=null && Screw(onto.Value.ToString());
                case TrainingAction.BoardTurn: return Screw(target) && (value=="tighten" || value=="loosen");
                case TrainingAction.BoardRemove: return End(target) && value=="";
                case TrainingAction.BoardBreaker: return target=="breaker" && (value=="on" || value=="off");
                case TrainingAction.BoardSwitch: return lamp && target=="switch" && (value=="on" || value=="off");
                case TrainingAction.BoardMount:
                    return !lamp && WiringBoard.TryParseOutlet(target,out char outlet) && WiringBoard.OutletsOf(layout).Contains(outlet) && (value=="fit" || value=="remove");
                case TrainingAction.BoardMeasure:
                    return TryPair(target,out var black,out var red) && On(black,layout) && On(red,layout)
                        && Enum.TryParse(value,out MeterMode mode) && value==mode.ToString() && mode!=MeterMode.Off;
                case TrainingAction.BoardInspect: return (Point(target,out _) || (lamp ? InspectTargets:OutletInspectTargets).Contains(target)) && value=="";
                case TrainingAction.BoardDemonstration: return target=="" && value=="";
                case TrainingAction.BoardSymbolShow: return lamp && SymbolIds.Contains(target) && value=="";
                case TrainingAction.BoardSymbolMatch: return lamp && SymbolIds.Contains(target) && SymbolIds.Contains(value);
                default: return false;
            }
        }
        static bool On(BoardPoint point,BoardLayout layout) => WiringBoard.ScrewsOf(layout).Contains(point) || WiringBoard.EndsOf(layout).Contains(point);
        public static string Work(BoardTool tool,BoardPoint point) => tool+":"+point;
        public static bool TryWork(string target,out BoardTool tool,out BoardPoint point)
        {
            tool=default; point=default;
            var parts=(target ?? "").Split(':');
            return parts.Length==2 && Enum.TryParse(parts[0],out tool) && Enum.IsDefined(typeof(BoardTool),tool) && parts[0]==tool.ToString()
                && tool!=BoardTool.Meter && WiringBoard.TryParsePoint(parts[1],out point);
        }
        public static BoardPoint WorkPoint(string target) { TryWork(target,out _,out var point); return point; }
        /// <summary>Hook value: "cw"/"ccw" on the lamp trainer; "AL:cw" names the outlet screw a tail is hooked onto.</summary>
        public static string Seat(BoardPoint screw,bool clockwise) => screw+":"+(clockwise ? "cw":"ccw");
        public static bool TrySeat(string value,out BoardPoint? screw,out bool clockwise)
        {
            screw=null; clockwise=false;
            var parts=(value ?? "").Split(':');
            string direction=parts[parts.Length-1];
            if(direction!="cw" && direction!="ccw" || parts.Length>2) return false;
            clockwise=direction=="cw";
            if(parts.Length==1) return true;
            if(!WiringBoard.TryParsePoint(parts[0],out var point) || !WiringBoard.IsOutletScrew(point)) return false;
            screw=point; return true;
        }
        public static string Pair(BoardPoint black,BoardPoint red) => black+":"+red;
        public static bool TryPair(string target,out BoardPoint black,out BoardPoint red)
        {
            black=default; red=default;
            var parts=(target ?? "").Split(':');
            return parts.Length==2 && WiringBoard.TryParsePoint(parts[0],out black) && WiringBoard.TryParsePoint(parts[1],out red);
        }
        public static (BoardPoint black,BoardPoint red) ProbePair(string target) { TryPair(target,out var b,out var r); return (b,r); }

        // ---------------------------------------------------------------- replay
        public static BoardMissionState State(string missionId,IEnumerable<EvidenceEvent> events)
        {
            if(!IsScored(missionId)) throw new InvalidOperationException("Not a scored board mission.");
            var state=new BoardMissionState(Scenario(missionId));
            int index=0;
            foreach(var e in events) {
                if(e==null || !Valid(e.action,e.target,e.value,state.Layout) || state.Complete || state.GameOver
                    || e.action==TrainingAction.BoardDemonstration || e.action==TrainingAction.BoardSymbolShow || e.action==TrainingAction.BoardSymbolMatch)
                    throw new InvalidOperationException("Invalid wiring-board evidence.");
                state.Apply(e.action,e.target,e.value,index++);
            }
            return state;
        }

        // ---------------------------------------------------------------- scoring
        /// <summary>Deducts each mistake from its category; anything beyond 25 spills over so the total always equals HP.</summary>
        public static float[] Ledger(BoardMissionState state)
        {
            // Order: T, P, A, S
            var remaining=new[]{25f,25f,25f,25f};
            void Deduct(int category,float amount)
            {
                float take=Math.Min(remaining[category],amount); remaining[category]-=take; amount-=take;
                foreach(int spill in new[]{1,2,0,3}) {
                    if(amount<=0) break;
                    take=Math.Min(remaining[spill],amount); remaining[spill]-=take; amount-=take;
                }
            }
            foreach(var m in state.Mistakes) {
                switch(m.Severity) {
                    case MistakeSeverity.Dangerous: Deduct(3,25); Deduct(1,15); break;
                    case MistakeSeverity.Workmanship: Deduct(2,15); break;
                    default: Deduct(m.Kind==BoardMistakeKind.OhmsOnLive ? 2:1,5); break;
                }
            }
            return remaining;
        }

        static readonly string[][] ItemNames={
            new[]{"Make every connection","Clear Madame Short's fault","Keep the wiring neat and tight","Restore the lamp","Finish the job"},
            new[]{"Switch the breaker OFF before work","Prove the board dead with the meter","Test the circuit before switching on","Find the fault before repairing","Follow the job sequence"},
            new[]{"Strip the right length","Hook clockwise under the screw","Tighten every terminal","Use the right meter setting","Leave no bare copper"},
            new[]{"Never work on a live board","Never switch on into a fault","Stay isolated while working","Power only a tested circuit","Finish with no hazard"}};
        static readonly string[][] OutletItemNames={
            new[]{"Land every wire on its own screw","Put line and neutral the right way round","Connect the ground to the green screw","Fit the outlet in its box","Pass every outlet check"},
            new[]{"Switch the house breaker OFF before work","Prove the outlet dead with the meter","Test before switching on","Find the fault before repairing","Follow the job sequence"},
            new[]{"Strip the right length","Hook clockwise under the screw","Tighten every terminal","Use the right meter setting","Leave no bare copper"},
            new[]{"Never work on a live outlet","Never power a live ground","Stay isolated while working","Power only a tested outlet","Finish with no hazard"}};
        static readonly string[] Tags={"CIRCUIT.COMPLETE","SAFE.ISOLATION","TOOL.USE","FAULT.SHORT"};
        static readonly string[] OutletTags={"OUTLET.POLARITY","SAFE.ISOLATION","TOOL.USE","FAULT.GROUND"};

        public static AttemptRecord Evaluate(ActiveRun source,EndReason reason)
        {
            if(!IsScored(source.missionId) || source.contentVersion!=Version(source.missionId)) throw new InvalidOperationException("Wrong wiring-board evaluator.");
            var run=TrainingJson.Copy(source);
            var state=State(run.missionId,run.events);
            var categories=Ledger(state);
            bool complete=state.Complete, outlets=state.IsOutletJob;
            if(!complete && !state.GameOver && reason!=EndReason.Interrupted) {
                // An unfinished job keeps only the share of the task it actually achieved.
                float share=state.Milestones.Length==0 ? 0:state.MilestonesReached/(float)state.Milestones.Length;
                categories[0]=(float)Math.Round(categories[0]*share*2,MidpointRounding.AwayFromZero)/2f;
            }
            var items=new List<RubricScore>();
            var evidence=run.events.Select(e=>e.id).ToArray();
            for(int c=0;c<4;c++) {
                float left=categories[c];
                for(int n=0;n<5;n++) {
                    float points=Math.Min(5,Math.Max(0,left)); left-=points;
                    items.Add(new RubricScore {id=run.missionId+"-"+"TPAS"[c]+(n+1),description=(outlets ? OutletItemNames:ItemNames)[c][n],points=points,
                        knowledgeTag=(outlets ? OutletTags:Tags)[c],feedbackId=(outlets ? "FB-RES-":"FB-BOARD-")+"TPAS"[c]+(n+1),evidenceIds=evidence});
                }
            }
            string rule=outlets ? "Internal Location 2 game rule":"Internal Location 1 game rule";
            string boss=BossName(run.missionId);
            var gates=new List<GateEvidence>();
            if(state.GameOver) gates.Add(new GateEvidence {id="BOARD-HP",sourceStatus=rule,
                eventId=run.events.Count==0 ? "":run.events[run.events.Count-1].id,
                reason="Your HP dropped below "+PassHP+"."+(boss!=null ? " "+boss+" won this round.":" Try the job again.")});
            else if(!complete && reason!=EndReason.Interrupted) gates.Add(new GateEvidence {id="BOARD-INCOMPLETE",sourceStatus=rule,
                reason=outlets ? "The outlets were not left wired right, fitted and checked live.":"The lamp was not restored with clean, tested wiring."});
            var result=HubToolsAssessment.Finalize(run,items.ToArray(),gates.ToArray(),reason);
            result.contentVersion=run.contentVersion; result.rubricVersion=RubricOf(run.missionId); result.fixtureVersion=FixtureOf(run.missionId); result.feedbackVersion=FeedbackOf(run.missionId);
            result.feedback=Feedback(state,complete,run.missionId);
            return result;
        }

        static CoachingCard[] Feedback(BoardMissionState state,bool complete,string missionId)
        {
            var cards=state.Mistakes.GroupBy(m=>m.Kind).Select(g=>new CoachingCard {
                id="FB-BOARD-"+g.Key, itemId="", tag=g.First().Severity==MistakeSeverity.Dangerous ? "SAFE.ISOLATION":g.First().Severity==MistakeSeverity.Workmanship ? "TOOL.USE":"SAFE.PROCEDURE",
                priority=g.First().Severity==MistakeSeverity.Dangerous ? 1:g.First().Severity==MistakeSeverity.Workmanship ? 2:3,
                headline=BoardMistake.Describe(g.Key), reflection="", hint=Hint(g.Key), explanation=Hint(g.Key),
                evidence=g.Count()+(g.Count()==1 ? " time":" times")+" · −"+g.Sum(m=>m.Cost)+" HP", nextAction=Hint(g.Key)})
                .OrderBy(c=>c.priority).ThenBy(c=>c.id,StringComparer.Ordinal).ToList();
            string boss=BossName(missionId);
            if(cards.Count==0) cards.Add(new CoachingCard {id="FB-BOARD-CLEAN",priority=4,tag="CIRCUIT.COMPLETE",
                headline=complete ? boss!=null ? boss+" defeated":"A clean job":"No mistakes recorded",reflection="",hint="",
                explanation=complete ? "Isolated, tested, repaired and restored without a single mistake.":"No mistakes were recorded before the attempt ended.",
                evidence="100 HP kept.",nextAction=complete ? "Continue.":"Finish the job next time."});
            return cards.ToArray();
        }
        public static string Hint(BoardMistakeKind kind) => kind switch {
            BoardMistakeKind.LiveWork => "Switch the breaker OFF and prove it dead before any tool touches the wiring.",
            BoardMistakeKind.EnergizedShort => "Test with the meter on Ω before switching on. A beep and almost 0 Ω means a short.",
            BoardMistakeKind.NotIsolated => "A tripped breaker is not isolation. Push it fully OFF first.",
            BoardMistakeKind.UnverifiedWork => "Check for 0 V across L and N before you touch the terminals.",
            BoardMistakeKind.UntestedEnergize => "After any wiring change, test L to N on Ω before power goes back on.",
            BoardMistakeKind.OhmsOnLive => "Ω is only for a dead circuit. Use V~ while the breaker is ON.",
            BoardMistakeKind.ExposedCopper => "Strip only enough copper to wrap the screw. Cut it back if it sticks out.",
            BoardMistakeKind.EnergizedLiveGround => "Green wire on the green screw, always. Line on the ground makes every metal case live.",
            BoardMistakeKind.EnergizedReversedPolarity => "Red line to the brass screw, white neutral to the silver one. Check L to ground reads 230 V.",
            BoardMistakeKind.EnergizedWrongTerminal => "Match each wire to its screw: red to brass, white to silver, green to green.",
            _ => "Hook the copper clockwise, the same way the screw tightens." };
    }
}
