using System;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed partial class HubTrainingSession
    {
        public string MissionId { get; private set; }=HubToolsAssessment.MissionId;
        public int SafetyLearningIndex { get; private set; }
        public bool SafetyRefresher { get; private set; }
        public ToolSafetyState SafetyState {
            get {
                if(run!=null && run.missionId==ToolSafetyAssessment.MissionId) return ToolSafetyAssessment.State(run.events);
                if(Stage==TrainingStage.Result && result?.missionId==ToolSafetyAssessment.MissionId) return ToolSafetyAssessment.State(result.events);
                return ToolSafetyAssessment.State(ToolSafetyLearning.Steps.Take(Stage==TrainingStage.SafetyPractice ? SafetyLearningIndex:0).Select((s,i)=>new EvidenceEvent {action=s.Action,target=s.Target,value=s.Value,sequence=i+1}));
            }
        }
        public void SelectMission(string missionId)
        {
            if(SelectBoardMission(missionId)) return;
            if(SelectLocationMission(missionId)) return;
            if(missionId!=HubToolsAssessment.MissionId && missionId!=ToolSafetyAssessment.MissionId) throw new InvalidOperationException("Mission is not implemented.");
            EndToolReview();
            if(missionId==MissionId) return;
            if(run!=null || SavePending) throw new InvalidOperationException("Finish or abandon the active attempt before changing missions.");
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(missionId==ToolSafetyAssessment.MissionId && !repository.HasPassed(LearnerId,HubToolsAssessment.MissionId)) throw new InvalidOperationException("Pass Tool Identification and Selection first.");
            MissionId=missionId; result=null; RecoveryOf=null; Paused=false; SelectedTool=-1; SelectedJob=-1;
            if(missionId==HubToolsAssessment.MissionId) {
                RefreshTeaching();
                Stage=!Learner.orientationComplete ? TrainingStage.Orientation:PreparedStage;
                RestoreRehearsalSelection();
            } else {
                SafetyRefresher=false; SafetyLearningIndex=0;
                lampRefresher=repository.LampRefresher(LearnerId);
                Stage=lampRefresher.Started && !lampRefresher.Lit ? TrainingStage.Refresher:TrainingStage.Ready;
            }
            Notify();
        }
        void BeginSafetyRefresher()
        {
            if(!repository.SafetyRefresherInProgress(LearnerId)) repository.StartSafetyRefresher(LearnerId);
            SafetyRefresher=true; SafetyLearningIndex=repository.SafetyLearningStep(LearnerId,true);
            Stage=TrainingStage.SafetyPractice; Paused=false; Notify("Unscored TOOL.INSPECT / SAFE.PPE practice. Correct each step; prior assessment evidence is unchanged.");
        }
        bool SafetyAct(TrainingAction action,string target,string value,string eventId)
        {
            if(Stage==TrainingStage.SafetyPractice) {
                if(!ToolSafetyAssessment.Valid(action,target,value)) return false;
                bool correct=repository.SafetyPractice(LearnerId,action,target,value,SafetyRefresher);
                SafetyLearningIndex=repository.SafetyLearningStep(LearnerId,SafetyRefresher);
                if(SafetyLearningIndex>=ToolSafetyLearning.Steps.Length) Stage=TrainingStage.Ready;
                Notify(correct ? "Practice step saved. Continue when ready.":"No points lost. Review the condition and Ohmar's instruction, then try again."); return true;
            }
            if(Stage!=TrainingStage.Assessment || Paused || SavePending) return false;
            if(eventId!=null && run.events.Any(e=>e.id==eventId)) return false;
            var state=SafetyState;
            if(!ToolSafetyAssessment.Allowed(state,action,target,value)) { Notify("Inspect the item first, and select a replacement before confirming its use."); return false; }
            var next=TrainingJson.Copy(run); next.Append(action,target,value,eventId);
            repository.SaveActive(next); run=next;
            if(ToolSafetyAssessment.UnsafeUse(state,next.events.Last())) { Submit(EndReason.SafetyStop); return true; }
            Notify(action==TrainingAction.Hint ? "Use the condition and task cards. Tag, segregate and replace rejected equipment before the final check.":"Recorded."); return true;
        }
    }
}
