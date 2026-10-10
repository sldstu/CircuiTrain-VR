using System;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed partial class HubTrainingSession
    {
        bool shortCampaign;
        ShortCircuitState shortCache;
        object shortSource;
        public bool IsFirstLampMission => MissionId==LocationOneAssessment.FirstMissionId;
        public bool IsShortCircuitMission => MissionId==ShortCircuitAssessment.MissionId;
        public bool IsShortCircuitPractice => shortCampaign && MissionId==LocationOneAssessment.IntroMissionId
            && (Stage==TrainingStage.ShortCircuitTeaching || Stage==TrainingStage.ShortCircuitPractice);
        bool UsesShortCircuitState => IsShortCircuitMission || IsShortCircuitPractice
            || shortCampaign && MissionId==LocationOneAssessment.IntroMissionId && Stage==TrainingStage.IntroductionComplete;
        public bool FirstLampComplete => LearnerId!=null && repository.FirstLampComplete(LearnerId);
        public ShortCircuitState ShortState {
            get {
                if(LearnerId==null) return new ShortCircuitState();
                if(IsShortCircuitMission && Stage==TrainingStage.Refresher) return repository.ShortCircuitRefresher(LearnerId);
                if(shortCampaign && MissionId==LocationOneAssessment.IntroMissionId) return repository.CurrentLocationIntroduction(LearnerId).Short;
                object source=(object)run ?? (Stage==TrainingStage.Result ? result:null);
                if(source==null || !IsShortCircuitMission) return new ShortCircuitState();
                if(shortCache==null || !ReferenceEquals(source,shortSource)) {
                    shortCache=ShortCircuitAssessment.State(run!=null ? run.events:result.events.AsEnumerable()); shortCache.Started=true; shortSource=source;
                }
                return shortCache.Copy();
            }
        }
        public void EnableShortCircuitCampaign()
        {
            if(run!=null) throw new InvalidOperationException("End the active attempt before changing campaign.");
            shortCampaign=true; locationCampaign=true; boardCampaign=false;
            if(LearnerId!=null) SelectMission(LocationOneAssessment.FirstMissionId);
        }
        void ContinueCurrentLocationIntroduction()
        {
            if(!teaching.Complete) { Stage=teaching.Demonstrated ? TrainingStage.Practice:TrainingStage.Teaching; return; }
            var lesson=repository.CurrentLocationIntroduction(LearnerId); locationPractice=lesson.Location;
            Stage=!lesson.Location.Complete
                ? lesson.Location.SymbolIndex<4 ? lesson.Location.SymbolDemonstrated ? TrainingStage.SymbolPractice:TrainingStage.SymbolTeaching
                    : !lesson.Location.BridgeDemonstrated ? TrainingStage.BridgeDemonstration
                    : !lesson.Location.BridgeComplete ? TrainingStage.BridgePractice:TrainingStage.GuidedLamp
                : lesson.Complete ? TrainingStage.IntroductionComplete
                : lesson.Short.Demonstrated ? TrainingStage.ShortCircuitPractice:TrainingStage.ShortCircuitTeaching;
        }
        bool SelectCurrentLocationMission(string missionId)
        {
            if(run!=null || SavePending) throw new InvalidOperationException("End this attempt before changing missions.");
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(missionId==LocationOneAssessment.IntroMissionId && !FirstLampComplete) throw new InvalidOperationException("Finish the workshop lamp before tools and circuit basics.");
            if(missionId==ShortCircuitAssessment.MissionId && !repository.CurrentLocationIntroductionComplete(LearnerId)) throw new InvalidOperationException("Complete tools, symbols and fault repair practice before Madame Short.");
            EndToolReview(); shortCampaign=true; locationCampaign=true;
            MissionId=missionId; result=null; RecoveryOf=null; Paused=false; SelectedTool=-1; SelectedJob=-1; shortCache=null; shortSource=null;
            if(missionId==LocationOneAssessment.IntroMissionId) { LoadLocationIntroduction(); Stage=TrainingStage.Orientation; }
            else if(missionId==ShortCircuitAssessment.MissionId) {
                var refresher=repository.ShortCircuitRefresher(LearnerId); Stage=refresher.Started && !refresher.Complete ? TrainingStage.Refresher:TrainingStage.Ready;
            } else Stage=TrainingStage.Ready;
            Notify(); return true;
        }
        void BeginCurrentLocationMission()
        {
            if(Stage!=TrainingStage.Ready && Stage!=TrainingStage.Result) return;
            if(IsFirstLampMission) repository.CompleteOrientation(LearnerId);
            run=repository.Start(LearnerId,RecoveryOf,MissionId); result=null; SelectedTool=-1; SelectedJob=-1;
            shortCache=null; shortSource=null; Paused=false; SavePending=false; Stage=TrainingStage.Assessment; Notify();
        }
        public void ShortDemonstrationCompleted()
        {
            if(IsShortCircuitPractice && Stage==TrainingStage.ShortCircuitTeaching) ShortAct(TrainingAction.ShortDemonstration,"","");
        }
        public bool ShortDisconnectSource() => ShortAct(TrainingAction.ShortDisconnectSource,"","");
        public bool ShortReconnectSource() => ShortAct(TrainingAction.ShortReconnectSource,"","");
        public bool ShortSelectIsolationMeter() => ShortAct(TrainingAction.ShortSelectIsolationMeter,"","");
        public bool ShortIsolationInput(ToolPracticeAction action,float amount=0) => ShortAct(TrainingAction.ShortIsolationInput,action.ToString(),amount.ToString("R",CultureInfo.InvariantCulture));
        public bool ShortVerifyIsolation() => ShortAct(TrainingAction.ShortVerifyIsolation,"","");
        public bool ShortIdentifyFault(int target=0) => ShortAct(TrainingAction.ShortIdentifyFault,target.ToString(CultureInfo.InvariantCulture),"");
        public bool ShortSetFault(ShortCircuitFault fault) => ShortAct(TrainingAction.ShortSetFault,fault.ToString(),"");
        public bool ShortRepairFault() => ShortAct(TrainingAction.ShortRepairFault,"","");
        bool ShortAct(TrainingAction action,string target,string value,string eventId=null)
        {
            if(!UsesShortCircuitState || Paused || SavePending || !ShortCircuitAssessment.Valid(action,target,value)) return false;
            if(IsShortCircuitMission && Stage==TrainingStage.Assessment) {
                if(action==TrainingAction.ShortDemonstration || eventId!=null && run.events.Any(e=>e.id==eventId)) return false;
                var state=ShortState; if(state.Complete || state.PlayerHealth01<=0) return false;
                bool accepted=state.Apply(action,target,value);
                var next=TrainingJson.Copy(run); next.Append(action,target,value,eventId); repository.SaveActive(next); run=next; shortCache=state; shortSource=run;
                if(state.Complete || state.PlayerHealth01<=0) Submit(); else Notify(state.Cue); return accepted;
            }
            bool refresher=IsShortCircuitMission && Stage==TrainingStage.Refresher;
            if(!refresher && !IsShortCircuitPractice) return false;
            bool correct=repository.PracticeShortCircuit(LearnerId,action,target,value,refresher);
            if(refresher) { if(repository.ShortCircuitRefresher(LearnerId).Complete) Stage=TrainingStage.Ready; }
            else ContinueCurrentLocationIntroduction();
            Notify(correct ? "":ShortState.Cue); return correct;
        }
        void BeginShortRefresher()
        {
            repository.StartShortCircuitRefresher(LearnerId); result=null; Stage=TrainingStage.Refresher; Paused=false;
            shortCache=null; shortSource=null; Notify("Practise isolating and correcting the unwanted contact.");
        }
    }
}
