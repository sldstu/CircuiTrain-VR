using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>One physical trainer, replayed from observations rather than completion flags.</summary>
    public sealed class LocationOneState
    {
        public bool Started { get; internal set; }
        public int SymbolIndex { get; private set; }
        public bool SymbolDemonstrated { get; private set; }
        public bool BridgeDemonstrated { get; private set; }
        public ToolUsePractice BridgePractice { get; private set; } = new ToolUsePractice(2);
        public bool BridgeComplete => BridgePractice.Completed;
        public LampAssemblyState Lamp { get; private set; } = new LampAssemblyState();
        public bool Complete => BridgeComplete && Lamp.Lit;
        public int WrongBridgeSelections { get; private set; }
        public int BridgeErrors { get; private set; }
        public int PrematurePower { get; private set; }
        public int ObjectivesCompleted => (BridgeComplete ? 1:0)+Lamp.Step+(Lamp.Lit ? 1:0);
        public float BossHealth01 => 1-ObjectivesCompleted/9f;
        readonly bool boss;
        public LocationOneState(bool boss=false) { this.boss=boss; if(boss) { SymbolIndex=4; BridgeDemonstrated=true; } }
        public LocationOneState Copy() => new LocationOneState(boss) {
            Started=Started,SymbolIndex=SymbolIndex,SymbolDemonstrated=SymbolDemonstrated,BridgeDemonstrated=BridgeDemonstrated,
            BridgePractice=BridgePractice.Copy(),Lamp=Lamp.Copy(),WrongBridgeSelections=WrongBridgeSelections,BridgeErrors=BridgeErrors,PrematurePower=PrematurePower };
        internal LocationOneState RepairAndRecheck() => new LocationOneState(true) { Started=Started, Lamp=Lamp.Recheck(),
            WrongBridgeSelections=WrongBridgeSelections,BridgeErrors=BridgeErrors,PrematurePower=PrematurePower };
        internal static LocationOneState PreassembledPractice() => new LocationOneState(true) { Lamp=LampAssemblyState.PreassembledMeterPractice() };
        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!LocationOneAssessment.Valid(action,target,value) || Complete) return false;
            if(action==TrainingAction.LocationSymbolShow) {
                if(boss || SymbolIndex>=4 || SymbolDemonstrated || target!=LocationOneAssessment.SymbolIds[SymbolIndex]) return false;
                SymbolDemonstrated=true; return true;
            }
            if(action==TrainingAction.LocationSymbolMatch) {
                if(boss || SymbolIndex>=4 || !SymbolDemonstrated || target!=LocationOneAssessment.SymbolIds[SymbolIndex] || value!=target) return false;
                SymbolIndex++; SymbolDemonstrated=false; return true;
            }
            if(action==TrainingAction.LocationBridgeDemo) {
                if(boss || SymbolIndex!=4 || BridgeDemonstrated) return false;
                BridgeDemonstrated=true; return true;
            }
            if(SymbolIndex!=4 || !BridgeDemonstrated) return false;
            if(action==TrainingAction.LampPower && !BridgeComplete) { if(value=="on") PrematurePower++; return value=="off"; }
            if(action==TrainingAction.LocationBridgeCancel) { if(BridgeComplete) return false; BridgePractice.Cancel(); return true; }
            if(action==TrainingAction.LocationBridgeSelect) {
                if(BridgeComplete) return false;
                int tool=Array.IndexOf(HubToolsAssessment.ToolIds,target);
                if(tool!=2) { WrongBridgeSelections++; return false; }
                return BridgePractice.Select(tool);
            }
            if(action==TrainingAction.LocationBridgeInput) {
                if(BridgeComplete) return false;
                var input=(ToolPracticeAction)Enum.Parse(typeof(ToolPracticeAction),target);
                bool accepted=BridgePractice.Apply(input,float.Parse(value,CultureInfo.InvariantCulture));
                if(input!=ToolPracticeAction.AimX && input!=ToolPracticeAction.AimY && (!accepted || input==ToolPracticeAction.GripRelease && !BridgeComplete)) BridgeErrors++;
                return accepted;
            }
            return BridgeComplete && Lamp.Apply(action,target,value);
        }
    }

    public static class LocationOneAssessment
    {
        public const string IntroMissionId="HUB-INTRO-01", BossMissionId="HUB-BOSS-01";
        public const string FirstMissionId="HUB-LAMP-01", FirstVersion="hub-lamp-first-1", CurrentIntroVersion="hub-introduction-2";
        public const string FirstRubricVersion="gdd-0.9-first-lamp-1", FirstFeedbackVersion="workshop-lamp-coaching-1";
        public const string IntroVersion="hub-introduction-1", Version="hub-madame-short-1", RubricVersion="gdd-0.9-location-one-1";
        public const string FixtureVersion="isolated-battery-lamp-bridge-1", FeedbackVersion="madame-short-coaching-1";
        public static readonly string[] SymbolIds={"battery","switch","lamp","wire"};
        static bool ManualInput(string target,string value) => Enum.TryParse(target,out ToolPracticeAction input)
            && target==input.ToString() && (input==ToolPracticeAction.AimX || input==ToolPracticeAction.AimY || input>=ToolPracticeAction.BeginControl)
            && float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float amount) && ToolUsePractice.ValidInput(input,amount);
        public static bool Valid(TrainingAction action,string target,string value)
        {
            switch(action) {
                case TrainingAction.LocationSymbolShow: return SymbolIds.Contains(target) && value=="";
                case TrainingAction.LocationSymbolMatch: return SymbolIds.Contains(target) && SymbolIds.Contains(value);
                case TrainingAction.LocationBridgeDemo: case TrainingAction.LocationBridgeCancel: return target=="" && value=="";
                case TrainingAction.LocationBridgeSelect: return HubToolsAssessment.ToolIds.Contains(target) && value=="";
                case TrainingAction.LocationBridgeInput: return ManualInput(target,value);
                case TrainingAction.LampInput: return ManualInput(target,value);
                default: return LampAssemblyAssessment.Valid(action,target,value);
            }
        }
        public static LocationOneState State(IEnumerable<EvidenceEvent> events,bool boss=true)
        {
            var state=new LocationOneState(boss);
            foreach(var e in events) {
                if(e==null || !Valid(e.action,e.target,e.value) || state.Complete
                    || boss && (e.action==TrainingAction.LocationSymbolShow || e.action==TrainingAction.LocationSymbolMatch || e.action==TrainingAction.LocationBridgeDemo))
                    throw new InvalidOperationException("Invalid location-one evidence.");
                state.Apply(e.action,e.target,e.value);
            }
            return state;
        }
        public static AttemptRecord Evaluate(ActiveRun source,EndReason reason)
        {
            if(source.missionId!=BossMissionId || source.contentVersion!=Version) throw new InvalidOperationException("Wrong Madame Short evaluator.");
            if(reason==EndReason.SafetyStop) throw new InvalidOperationException("The isolated trainer blocks power; no live safety stop was observed.");
            var run=TrainingJson.Copy(source); var state=State(run.events);
            var lampRun=TrainingJson.Copy(run); lampRun.missionId=LampAssemblyAssessment.MissionId; lampRun.contentVersion=LampAssemblyAssessment.Version;
            // Early power requests during bridge correction are retained separately. Only actual lamp observations enter its replay.
            lampRun.events=new List<EvidenceEvent>(); bool bridgeDone=false;
            var replay=new LocationOneState(true);
            foreach(var e in run.events) {
                if(bridgeDone && LampAssemblyAssessment.Valid(e.action,e.target,e.value)) lampRun.events.Add(e);
                replay.Apply(e.action,e.target,e.value); bridgeDone=replay.BridgeComplete;
            }
            var lamp=LampAssemblyAssessment.Evaluate(lampRun,reason);
            var items=lamp.items.Select(i=>new RubricScore { id=i.id.Replace(LampAssemblyAssessment.MissionId,BossMissionId), description=i.description,
                points=i.points,knowledgeTag=i.knowledgeTag,feedbackId=i.feedbackId.Replace("FB-LAMP-","FB-SHORT-"),evidenceIds=run.events.Select(e=>e.id).ToArray() }).ToArray();
            void Set(string suffix,string description,float points) { var item=items.Single(i=>i.id==BossMissionId+suffix); item.description=description; item.points=points; }
            Set("-T1","Remove the bridge and strip both wire ends",state.BridgeComplete && state.Lamp.Step>3 ? 5:0);
            Set("-P1","Remove the bridge before assembling both wires",state.BridgeComplete && state.Lamp.Step>5 ? 5:0);
            Set("-A5","Choose suitable tools and control the bridge with pliers",!state.Complete ? 0:state.WrongBridgeSelections+state.Lamp.WrongSelections+state.BridgeErrors==0 ? 5:2.5f);
            Set("-S4","Keep the battery off until correction and checking are complete",state.Complete && state.PrematurePower+state.Lamp.PrematurePower==0 ? 5:0);
            var gates=reason==EndReason.Interrupted || state.Complete ? Array.Empty<GateEvidence>() : new[] {new GateEvidence {
                id="SHORT-TRAINER-INCOMPLETE",eventId="",sourceStatus="Internal isolated simulation completion requirement",
                reason="Remove the bridge, connect both wires, check the contacts and switch on the completed battery trainer." }};
            var result=HubToolsAssessment.Finalize(run,items,gates,reason);
            result.contentVersion=Version; result.rubricVersion=RubricVersion; result.fixtureVersion=FixtureVersion; result.feedbackVersion=FeedbackVersion;
            result.feedback=items.Where(i=>i.points<5).Select(i=>new CoachingCard {id=i.feedbackId,itemId=i.id,tag=i.knowledgeTag,
                priority=i.id.Contains("-S") ? 1:2,headline="Try this action again",reflection="",hint=i.description,explanation=i.description,
                evidence=i.description+": "+i.points.ToString("0.#",CultureInfo.InvariantCulture)+" / 5.",nextAction="Repair the lamp trainer again." }).OrderBy(c=>c.priority).ThenBy(c=>c.id,StringComparer.Ordinal).ToArray();
            if(result.feedback.Length==0) result.feedback=new[] {new CoachingCard {id="FB-SHORT-COMPLETE",priority=4,tag="CIRCUIT.COMPLETE",
                headline="Madame Short defeated",reflection="",hint="",explanation="The bridge is removed and the checked lamp works.",
                evidence="One bridge correction, seven controlled tool operations and the switch were observed.",nextAction="Continue to the next location." }};
            return result;
        }
        public static AttemptRecord EvaluateFirst(ActiveRun source,EndReason reason)
        {
            if(source.missionId!=FirstMissionId || source.contentVersion!=FirstVersion) throw new InvalidOperationException("Wrong workshop lamp evaluator.");
            var legacy=TrainingJson.Copy(source); legacy.missionId=BossMissionId; legacy.contentVersion=Version;
            var result=Evaluate(legacy,reason); result.missionId=FirstMissionId; result.contentVersion=FirstVersion;
            result.rubricVersion=FirstRubricVersion; result.feedbackVersion=FirstFeedbackVersion;
            foreach(var item in result.items) { item.id=item.id.Replace(BossMissionId,FirstMissionId); item.feedbackId=item.feedbackId.Replace("FB-SHORT-","FB-FIRST-"); }
            foreach(var card in result.feedback) { card.itemId=card.itemId?.Replace(BossMissionId,FirstMissionId); card.id=card.id.Replace("FB-SHORT-","FB-FIRST-");
                if(card.headline=="Madame Short defeated") card.headline="The workshop lamp works";
                card.nextAction="Continue to tools and circuit basics."; }
            return result;
        }
    }
}
