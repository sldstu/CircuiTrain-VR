using System.Globalization;

namespace CircuiTrain.Training
{
    public sealed partial class HubTrainingSession
    {
        LampAssemblyState lampRefresher;
        LampAssemblyState lampCache;
        object lampSource;
        public bool IsLampMission => IsLocationOne
            ? LocationState.BridgeComplete && (Stage==TrainingStage.GuidedLamp || Stage==TrainingStage.Assessment || Stage==TrainingStage.Refresher || Stage==TrainingStage.Result || Stage==TrainingStage.IntroductionComplete || Stage==TrainingStage.ShortCircuitPractice)
            : MissionId==LampAssemblyAssessment.MissionId
            && (run!=null ? run.contentVersion==LampAssemblyAssessment.Version
                : Stage!=TrainingStage.Result || result?.contentVersion==LampAssemblyAssessment.Version);
        public LampAssemblyState LampState {
            get {
                if(IsLocationOne) return LocationState.Lamp.Copy();
                if(Stage==TrainingStage.Refresher && IsLampMission) return lampRefresher?.Copy() ?? new LampAssemblyState();
                object source=run?.contentVersion==LampAssemblyAssessment.Version ? run
                    : Stage==TrainingStage.Result && result?.contentVersion==LampAssemblyAssessment.Version ? (object)result:null;
                if(lampCache==null || !ReferenceEquals(lampSource,source)) {
                    lampSource=source;
                    lampCache=source is ActiveRun active ? LampAssemblyAssessment.State(active.events)
                        : source is AttemptRecord saved ? LampAssemblyAssessment.State(saved.events):new LampAssemblyState();
                }
                return lampCache.Copy();
            }
        }
        public bool LampSelectTool(int tool) => tool>=0 && tool<4 && (IsLocationOne ? LocationAct(TrainingAction.LampSelectTool,HubToolsAssessment.ToolIds[tool],""):LampAct(TrainingAction.LampSelectTool,HubToolsAssessment.ToolIds[tool],""));
        public bool LampInput(ToolPracticeAction action,float amount=0) => IsLocationOne ? LocationAct(TrainingAction.LampInput,action.ToString(),amount.ToString("R",CultureInfo.InvariantCulture)):LampAct(TrainingAction.LampInput,action.ToString(),amount.ToString("R",CultureInfo.InvariantCulture));
        public bool LampPower(bool enabled) => IsLocationOne ? LocationAct(TrainingAction.LampPower,"switch",enabled ? "on":"off"):LampAct(TrainingAction.LampPower,"switch",enabled ? "on":"off");
        public bool LampCancel() => IsLocationOne ? LocationAct(IsBridgePractice ? TrainingAction.LocationBridgeCancel:TrainingAction.LampCancel,"",""):LampAct(TrainingAction.LampCancel,"","");
        bool LampAct(TrainingAction action,string target,string value)
        {
            if(!IsLampMission || Paused || SavePending || !LampAssemblyAssessment.Valid(action,target,value)) return false;
            if(Stage==TrainingStage.Refresher) {
                bool accepted=repository.PracticeLamp(LearnerId,action,target,value);
                lampRefresher=repository.LampRefresher(LearnerId);
                if(lampRefresher.Lit) Stage=TrainingStage.Ready;
                Notify(lampRefresher.Cue); return accepted;
            }
            if(Stage!=TrainingStage.Assessment) return false;
            var state=LampState;
            if(state.Lit || (action==TrainingAction.LampCancel && (state.Practice==null || (state.Practice.Controlled ? !state.Practice.Selected : !state.Practice.Engaged)))) return false;
            bool applied=state.Apply(action,target,value);
            var next=TrainingJson.Copy(run); next.Append(action,target,value);
            repository.SaveActive(next); run=next; lampSource=run; lampCache=state;
            if(state.Lit) Submit(); else Notify(state.Cue);
            return applied;
        }
        void BeginLampRefresher()
        {
            repository.StartLampRefresher(LearnerId); lampRefresher=repository.LampRefresher(LearnerId);
            result=null; Stage=TrainingStage.Refresher; Paused=false; Notify(lampRefresher.Cue);
        }
    }
}
