using System;

namespace CircuiTrain.Training
{
    /// <summary>World-target commands share the same durable session as the flat controls.
    /// Focus is a preview. Reading, choosing, placing and returning are separate deliberate actions.</summary>
    public sealed class HubWorkstationCommands
    {
        public const int TargetCount = 10;
        readonly IHubTrainingSession session;
        public int FocusedTarget { get; private set; }
        public int SelectedJob => session.SelectedJob;
        public HubWorkstationCommands(IHubTrainingSession session) => this.session = session ?? throw new ArgumentNullException(nameof(session));
        public bool CanInteract => session.MissionId==HubToolsAssessment.MissionId && !session.Paused && !session.SavePending &&
            (session.Stage == TrainingStage.Practice || session.Stage == TrainingStage.WorkstationRehearsal || session.Stage == TrainingStage.Assessment);
        public void Focus(int target)
        {
            if(target < 0 || target >= TargetCount) throw new ArgumentOutOfRangeException(nameof(target));
            FocusedTarget = target;
        }
        public void Reset() { FocusedTarget = 0; }
        public string FocusLabel => FocusedTarget < 4 ? HubToolsAssessment.ToolNames[FocusedTarget] :
            FocusedTarget < 8 ? "Job " + (FocusedTarget - 3) : FocusedTarget == 8 ? "Disconnected practice board" : "Review tool tray";
        public bool Activate()
        {
            if(!CanInteract) return false;
            if(session.Stage == TrainingStage.Practice) {
                if(FocusedTarget >= 4) return false;
                session.PracticeChoice(FocusedTarget); return true;
            }
            if(FocusedTarget < 4) return session.Act(TrainingAction.PickUp, value:HubToolsAssessment.ToolIds[FocusedTarget]);
            return Inspect();
        }
        public bool Inspect()
        {
            if(!CanInteract || session.Stage == TrainingStage.Practice) return false;
            if(FocusedTarget < 4) return session.Act(TrainingAction.InspectTool, value:HubToolsAssessment.ToolIds[FocusedTarget]);
            if(FocusedTarget < 8) {
                int job = FocusedTarget - 4;
                if(!session.Act(TrainingAction.ReadJob, job.ToString())) return false;
                return true;
            }
            return session.Act(FocusedTarget == 8 ? TrainingAction.InspectBoard : TrainingAction.ReviewTray);
        }
        public bool Place()
        {
            if(!CanInteract || session.Stage == TrainingStage.Practice || SelectedJob < 0 || session.SelectedTool < 0) return false;
            return session.Act(TrainingAction.Place, SelectedJob.ToString(), HubToolsAssessment.ToolIds[session.SelectedTool]);
        }
        public bool Return()
        {
            if(!CanInteract || session.Stage == TrainingStage.Practice || SelectedJob < 0) return false;
            return session.Act(TrainingAction.ReturnTool, SelectedJob.ToString());
        }
    }
}
