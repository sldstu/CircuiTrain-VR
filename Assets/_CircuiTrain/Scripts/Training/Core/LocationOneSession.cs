using System;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed partial class HubTrainingSession
    {
        bool locationCampaign;
        LocationOneState locationPractice;
        LocationOneState locationBossCache;
        object locationBossSource;
        public bool IsLocationOne => MissionId==LocationOneAssessment.IntroMissionId || MissionId==LocationOneAssessment.BossMissionId || IsFirstLampMission || IsShortCircuitMission;
        public bool IntroductionComplete => LearnerId!=null && (shortCampaign ? repository.CurrentLocationIntroductionComplete(LearnerId):repository.LocationIntroductionComplete(LearnerId));
        public int LocationSymbolIndex => locationPractice?.SymbolIndex ?? 0;
        public LocationOneState LocationState {
            get {
                if(UsesShortCircuitState) return ShortState.Location.Copy();
                if(MissionId==LocationOneAssessment.IntroMissionId || Stage==TrainingStage.Refresher && IsLocationOne) return locationPractice?.Copy() ?? new LocationOneState();
                object source=(object)run ?? (Stage==TrainingStage.Result ? result:null);
                if(source==null) return new LocationOneState(true);
                if(!ReferenceEquals(source,locationBossSource)) {
                    locationBossCache=LocationOneAssessment.State(run!=null ? run.events:result.events.AsEnumerable());
                    locationBossCache.Started=true; locationBossSource=source;
                }
                return locationBossCache.Copy();
            }
        }
        public bool IsBridgePractice => UsesShortCircuitState ? ShortState.IsBridgePractice && (Stage==TrainingStage.Assessment || Stage==TrainingStage.ShortCircuitPractice || Stage==TrainingStage.Refresher) : IsLocationOne && !LocationState.BridgeComplete &&
            (Stage==TrainingStage.BridgePractice || Stage==TrainingStage.Assessment || Stage==TrainingStage.Refresher);
        public ToolUsePractice BridgeState => LocationState.BridgePractice.Copy();
        public void EnableLocationOneCampaign()
        {
            if(run!=null) throw new InvalidOperationException("End the active attempt before changing campaign.");
            shortCampaign=false; locationCampaign=true; boardCampaign=false;
            if(LearnerId!=null) SelectMission(LocationOneAssessment.IntroMissionId);
        }
        void LoadLocationIntroduction() {
            if(shortCampaign) { repository.StartCurrentLocationIntroduction(LearnerId); RefreshTeaching(); locationPractice=repository.CurrentLocationIntroduction(LearnerId).Location; }
            else { repository.StartLocationIntroduction(LearnerId); RefreshTeaching(); locationPractice=repository.LocationIntroduction(LearnerId); }
        }
        void ContinueLocationIntroduction()
        {
            if(shortCampaign) { ContinueCurrentLocationIntroduction(); return; }
            if(!teaching.Complete) { Stage=teaching.Demonstrated ? TrainingStage.Practice:TrainingStage.Teaching; return; }
            if(locationPractice==null) LoadLocationIntroduction();
            Stage=locationPractice.Complete ? TrainingStage.IntroductionComplete
                : locationPractice.SymbolIndex<4 ? locationPractice.SymbolDemonstrated ? TrainingStage.SymbolPractice:TrainingStage.SymbolTeaching
                : !locationPractice.BridgeDemonstrated ? TrainingStage.BridgeDemonstration
                : !locationPractice.BridgeComplete ? TrainingStage.BridgePractice:TrainingStage.GuidedLamp;
        }
        bool SelectLocationMission(string missionId)
        {
            if(missionId==LocationOneAssessment.FirstMissionId || missionId==ShortCircuitAssessment.MissionId || shortCampaign && missionId==LocationOneAssessment.IntroMissionId) return SelectCurrentLocationMission(missionId);
            if(missionId!=LocationOneAssessment.IntroMissionId && missionId!=LocationOneAssessment.BossMissionId) return false;
            if(run!=null || SavePending) throw new InvalidOperationException("End this attempt before changing missions.");
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(missionId==LocationOneAssessment.BossMissionId && !IntroductionComplete) throw new InvalidOperationException("Complete the introduction before Madame Short.");
            EndToolReview();
            MissionId=missionId; locationCampaign=true; result=null; RecoveryOf=null; Paused=false; SelectedTool=-1; SelectedJob=-1;
            if(missionId==LocationOneAssessment.IntroMissionId) { RefreshTeaching(); LoadLocationIntroduction(); Stage=TrainingStage.Orientation; }
            else {
                locationPractice=repository.LocationRefresher(LearnerId);
                Stage=locationPractice.Started && !locationPractice.Complete ? TrainingStage.Refresher:TrainingStage.Ready;
            }
            Notify(); return true;
        }
        public void LocationSymbolDemonstrated()
        {
            if(IsLocationOne && Stage==TrainingStage.SymbolTeaching)
                LocationAct(TrainingAction.LocationSymbolShow,LocationOneAssessment.SymbolIds[LocationSymbolIndex],"");
        }
        public bool ConfirmLocationSymbol(int part) => IsLocationOne && Stage==TrainingStage.SymbolPractice && part>=0 && part<4
            && LocationAct(TrainingAction.LocationSymbolMatch,LocationOneAssessment.SymbolIds[LocationSymbolIndex],LocationOneAssessment.SymbolIds[part]);
        public void BridgeDemonstrationCompleted()
        {
            if(IsLocationOne && Stage==TrainingStage.BridgeDemonstration) LocationAct(TrainingAction.LocationBridgeDemo,"","");
        }
        public bool BridgeSelectTool(int tool) => IsBridgePractice && tool>=0 && tool<4 && LocationAct(TrainingAction.LocationBridgeSelect,HubToolsAssessment.ToolIds[tool],"");
        public bool BridgeInput(ToolPracticeAction action,float amount=0) => IsBridgePractice && LocationAct(TrainingAction.LocationBridgeInput,action.ToString(),amount.ToString("R",CultureInfo.InvariantCulture));
        void BeginLocationBoss()
        {
            if(IsFirstLampMission || IsShortCircuitMission) { BeginCurrentLocationMission(); return; }
            if(MissionId!=LocationOneAssessment.BossMissionId || (Stage!=TrainingStage.Ready && Stage!=TrainingStage.Result)) return;
            run=repository.Start(LearnerId,RecoveryOf,MissionId); result=null; SelectedTool=-1; SelectedJob=-1; Paused=false; SavePending=false; Stage=TrainingStage.Assessment; Notify();
        }
        void BeginLocationRefresher()
        {
            if(IsShortCircuitMission) { BeginShortRefresher(); return; }
            if(MissionId!=LocationOneAssessment.BossMissionId) return;
            repository.StartLocationRefresher(LearnerId); locationPractice=repository.LocationRefresher(LearnerId);
            Stage=TrainingStage.Refresher; Paused=false; Notify("Practice the repair again.");
        }
        bool LocationAct(TrainingAction action,string target,string value,string eventId=null)
        {
            if(UsesShortCircuitState) return ShortAct(action,target,value,eventId);
            if(!IsLocationOne || Paused || SavePending || !LocationOneAssessment.Valid(action,target,value)) return false;
            if(Stage==TrainingStage.Assessment) {
                if(eventId!=null && run.events.Any(e=>e.id==eventId)) return false;
                var state=LocationState; if(state.Complete) return false;
                bool accepted=state.Apply(action,target,value);
                var next=TrainingJson.Copy(run); next.Append(action,target,value,eventId); repository.SaveActive(next); run=next;
                locationBossCache=state; locationBossSource=run;
                if(state.Complete) Submit(); else Notify(IsBridgePractice ? "Remove the bridge with the pliers.":state.Lamp.Cue);
                return accepted;
            }
            bool refresher=Stage==TrainingStage.Refresher && MissionId==LocationOneAssessment.BossMissionId;
            if(!refresher && MissionId!=LocationOneAssessment.IntroMissionId) return false;
            if(!refresher && (Stage==TrainingStage.Orientation || Stage==TrainingStage.Teaching || Stage==TrainingStage.Demonstration || Stage==TrainingStage.Practice || Stage==TrainingStage.IntroductionComplete)) return false;
            bool correct=shortCampaign && !refresher ? repository.PracticeCurrentLocation(LearnerId,action,target,value):repository.PracticeLocation(LearnerId,action,target,value,refresher);
            locationPractice=refresher ? repository.LocationRefresher(LearnerId):shortCampaign ? repository.CurrentLocationIntroduction(LearnerId).Location:repository.LocationIntroduction(LearnerId);
            if(refresher) { if(locationPractice.Complete) Stage=TrainingStage.Ready; }
            else ContinueLocationIntroduction();
            Notify(correct ? "": "Try that part again."); return correct;
        }
    }
}
