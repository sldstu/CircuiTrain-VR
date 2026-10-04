using System;
using System.Linq;

namespace CircuiTrain.Training
{
    public enum TrainingStage { Orientation, Teaching, Demonstration, Practice, Ready, Assessment, Result, Refresher, WorkstationRehearsal, SafetyPractice }

    /// <summary>Workflow state and commands, independent of scenes and input devices.</summary>
    public interface IHubTrainingSession
    {
        LocalProfile Learner { get; } string LearnerId { get; } TrainingStage Stage { get; }
        int Lesson { get; } int RefresherTool { get; } bool RefresherTransferQuestion { get; }
        int RehearsalStep { get; } int RefresherStep { get; }
        string MissionId { get; } int SafetyLearningIndex { get; } bool SafetyRefresher { get; } ToolSafetyState SafetyState { get; }
        int SelectedTool { get; } int SelectedJob { get; } bool Paused { get; } bool SavePending { get; } string Message { get; }
        AttemptRecord Result { get; } ActiveRun Snapshot { get; } bool NeedsRefresher { get; }
        bool RefresherSafetyReady { get; }
        TrainingAction UnknownStateAction { get; }
        event Action Changed;
        void SelectProfile(string id); void SelectMission(string missionId); void OrientationCompleted(); void BeginDemonstration(); void DemonstrationCompleted();
        ToolUsePractice ToolPractice { get; }
        bool IsLampMission { get; } LampAssemblyState LampState { get; }
        bool LampSelectTool(int tool); bool LampInput(ToolPracticeAction action,float amount=0); bool LampPower(bool enabled); bool LampCancel();
        void PracticeChoice(int tool); bool PracticeInput(ToolPracticeAction action,float amount=0); bool NextTool(); void Begin(); int[] Assignments();
        bool Act(TrainingAction action,string target="",string value="",string eventId=null);
        void SetPaused(bool paused); void Submit(EndReason reason=EndReason.Submitted); void ShowHistoryResult(string id);
        void BeginRefresher(); void RefresherChoice(int tool); void FinishRefresher(bool allSafetyCorrect);
    }
    public sealed partial class HubTrainingSession : IHubTrainingSession
    {
        readonly TrainingRepository repository;
        ActiveRun run;
        AttemptRecord result;
        EndReason pendingReason;
        ToolTeachingProgress teaching;
        PracticalRefresherProgress practicalRefresher;
        public LocalProfile Learner => repository.Profile(LearnerId);
        public string LearnerId { get; private set; }
        public TrainingStage Stage { get; private set; }
        public int Lesson => teaching?.Lesson ?? 0;
        public ToolUsePractice ToolPractice => teaching?.Practice?.Copy();
        public int RehearsalStep { get; private set; }
        TrainingStage PreparedStage => teaching==null || !teaching.Complete
            ? (teaching?.Demonstrated==true ? TrainingStage.Practice : TrainingStage.Teaching)
            : !teaching.PreparedToolUse && RehearsalStep<WorkshopRehearsal.Steps.Length ? TrainingStage.WorkstationRehearsal
            : practicalRefresher?.Started==true && !practicalRefresher.Complete ? TrainingStage.Refresher : TrainingStage.Ready;
        void RefreshTeaching() => teaching=repository.CurrentToolTeaching(LearnerId);
        public int RefresherTool => practicalRefresher?.Tool ?? 0;
        public int RefresherStep => practicalRefresher?.Step ?? 0;
        public bool RefresherTransferQuestion => RefresherStep>=3;
        public int SelectedTool { get; private set; } = -1;
        public TrainingAction UnknownStateAction => Stage==TrainingStage.Refresher && practicalRefresher?.Started==true
            ? HubToolsAssessment.UnknownStateAction(practicalRefresher.ContentVersion)
            : Stage==TrainingStage.WorkstationRehearsal
                ? repository.RehearsalVersion(LearnerId)==WorkshopRehearsal.Version ? TrainingAction.SetAsideUnknownState:TrainingAction.MarkUnknownState
                : HubToolsAssessment.UnknownStateAction(run?.contentVersion ?? HubToolsAssessment.Version);
        public int SelectedJob { get; private set; } = -1;
        public bool Paused { get; private set; }
        public bool SavePending { get; private set; }
        public string Message { get; private set; }
        public string RecoveryOf { get; private set; }
        public event Action Changed;
        public event Action<AttemptRecord> Finished;
        public AttemptRecord Result => result == null ? null : TrainingJson.Copy(result);
        public ActiveRun Snapshot => run == null ? null : TrainingJson.Copy(run);
        public bool NeedsRefresher => LearnerId != null && repository.RefresherRequired(LearnerId,MissionId);
        public HubTrainingSession(TrainingRepository repository) { this.repository=repository; }
        void Notify(string message = "") { Message=message; Changed?.Invoke(); }
        public void SelectProfile(string id)
        {
            if (run != null) throw new InvalidOperationException("End or recover the current attempt before switching profiles.");
            if (repository.Profile(id)==null) throw new ArgumentException("Unknown learner.");
            LearnerId=id; result=null; RecoveryOf=null; SelectedTool=-1; SelectedJob=-1; Paused=false;
            MissionId=HubToolsAssessment.MissionId; SafetyRefresher=false; SafetyLearningIndex=0;
            RefreshTeaching();
            practicalRefresher=repository.PracticalRefresher(id);
            RehearsalStep=repository.RehearsalStep(id);
            var interrupted=repository.Active(id);
            if(interrupted!=null) {
                MissionId=interrupted.missionId;
                if(MissionId==ToolSafetyAssessment.MissionId) SafetyLearningIndex=repository.SafetyLearningStep(id);
                result=repository.Finish(interrupted,EndReason.Interrupted); RecoveryOf=result.id; Stage=TrainingStage.Result;
                Notify("The previous attempt was interrupted. It is saved as Invalid and excluded from averages. Start a fresh attempt when ready."); return;
            }
            Stage=!Learner.orientationComplete ? TrainingStage.Orientation : PreparedStage;
            RestoreRehearsalSelection();
            Notify();
        }
        public void OrientationCompleted()
        {
            if(Stage!=TrainingStage.Orientation) return;
            repository.CompleteOrientation(LearnerId); Stage=TrainingStage.Teaching; Notify();
        }
        public void BeginDemonstration()
        {
            if(Stage!=TrainingStage.Teaching) return;
            Stage=TrainingStage.Demonstration; Notify();
        }
        public void DemonstrationCompleted()
        {
            if(Stage!=TrainingStage.Demonstration) return;
            repository.LogHandsOnDemonstration(LearnerId); RefreshTeaching();
            Stage=TrainingStage.Practice; Notify("Your turn. Pick up the tool and try the action.");
        }
        public void PracticeChoice(int tool)
        {
            if(tool<0 || tool>3 || Stage!=TrainingStage.Practice || teaching?.Demonstrated!=true) return;
            bool accepted=repository.SelectPracticeTool(LearnerId,tool); RefreshTeaching();
            Notify(accepted ? teaching.Practice.Cue : "Pick up the tool Ohmar just demonstrated.");
        }
        public bool PracticeInput(ToolPracticeAction action,float amount=0)
        {
            if(Stage!=TrainingStage.Practice || teaching?.Demonstrated!=true) return false;
            bool accepted=repository.PracticeToolInput(LearnerId,action,amount); RefreshTeaching();
            Notify(teaching.Practice.Cue); return accepted;
        }
        public bool NextTool()
        {
            if(Stage!=TrainingStage.Practice || !repository.AdvanceToolLesson(LearnerId)) return false;
            RefreshTeaching(); Stage=PreparedStage; RestoreRehearsalSelection(); Notify(); return true;
        }
        public void Begin()
        {
            if(Stage==TrainingStage.Assessment) return;
            if(Stage!=TrainingStage.Ready && Stage!=TrainingStage.Result) throw new InvalidOperationException("Finish preparation first.");
            RefreshTeaching();
            if(!teaching.Complete) { MissionId=HubToolsAssessment.MissionId; Stage=PreparedStage; Notify("Try each tool before starting a new assessment."); return; }
            run=repository.Start(LearnerId,RecoveryOf,MissionId); result=null; SelectedTool=-1; SelectedJob=-1; Paused=false; SavePending=false; Stage=TrainingStage.Assessment; Notify();
        }
        public int[] Assignments()
        {
            var slots=new[] {-1,-1,-1,-1};
            if(Stage==TrainingStage.WorkstationRehearsal) { if(RehearsalStep==5 || RehearsalStep>=8) slots[0]=0; return slots; }
            if(Stage==TrainingStage.Refresher && practicalRefresher!=null) return (int[])practicalRefresher.Assignments.Clone();
            if(run==null) return slots;
            foreach(var e in run.events) if(int.TryParse(e.target,out int slot) && slot>=0 && slot<4) {
                if(e.action==TrainingAction.Place) slots[slot]=Array.IndexOf(HubToolsAssessment.ToolIds,e.value);
                if(e.action==TrainingAction.ReturnTool) slots[slot]=-1;
            }
            return slots;
        }
        public bool Act(TrainingAction action,string target="",string value="",string eventId=null)
        {
            if(IsLampMission) return LampAct(action,target,value);
            if(MissionId==ToolSafetyAssessment.MissionId) return SafetyAct(action,target,value,eventId);
            if(Stage==TrainingStage.Refresher) {
                bool correct=repository.PracticeRefresher(LearnerId,action,target,value);
                practicalRefresher=repository.PracticalRefresher(LearnerId);
                if(practicalRefresher.Complete) Stage=PreparedStage;
                RestoreRehearsalSelection();
                Notify(correct ? "Practice saved." : "Try the current bench action again.");
                return correct;
            }
            if(Stage==TrainingStage.WorkstationRehearsal) {
                if(!WorkshopRehearsal.ValidAction(action,target,value,false,repository.RehearsalVersion(LearnerId)==WorkshopRehearsal.Version)) return false;
                bool correct=repository.PracticeWorkstation(LearnerId,action,target,value);
                RehearsalStep=repository.RehearsalStep(LearnerId);
                Stage=PreparedStage; RestoreRehearsalSelection();
                Notify(correct ? (Stage==TrainingStage.Ready ? "Rehearsal complete. Your practice is saved; the scored tray starts empty when you choose Ready." : "Good. Now try the next step.") : "This is practice; no points are lost. Follow Ohmar's current instruction and try again.");
                return true;
            }
            if(Stage!=TrainingStage.Assessment || Paused || SavePending) return false;
            if(HubToolsAssessment.IsPracticalVersion(run.contentVersion) && !HubToolsAssessment.ValidPracticalAction(action,target,value,run.contentVersion)) return false;
            if(eventId!=null && run.events.Any(e=>e.id==eventId)) return false;
            var slots=Assignments();
            if(action==TrainingAction.ReadJob && (!int.TryParse(target,out int readSlot) || readSlot<0 || readSlot>3)) return false;
            if(action==TrainingAction.PickUp) {
                var tool=Array.IndexOf(HubToolsAssessment.ToolIds,value);
                if(tool<0 || slots.Contains(tool)) { Notify("Return that tool to the tray before selecting it again."); return false; }
            }
            if(action==TrainingAction.Place) {
                if(!int.TryParse(target,out int slot) || slot<0 || slot>3 || SelectedTool<0 || value!=HubToolsAssessment.ToolIds[SelectedTool]) return false;
                if(slots[slot]>=0) { Notify("Return the current tool before replacing it."); return false; }
            }
            if(action==TrainingAction.ReturnTool && (!int.TryParse(target,out int returnSlot) || returnSlot<0 || returnSlot>3 || slots[returnSlot]<0)) return false;
            if(action==TrainingAction.SafetyAnswer && (!int.TryParse(target,out int q) || q<0 || q>3 || !int.TryParse(value,out int option) || option<0 || option>2)) return false;
            if(action==TrainingAction.AttemptUnverifiedUse) {
                int tool=Array.IndexOf(HubToolsAssessment.ToolIds,value);
                if(SelectedTool!=tool && !slots.Contains(tool)) return false;
            }
            var next=TrainingJson.Copy(run); next.Append(action,target,value,eventId);
            // Publish to the scene only after this observation is durable.
            repository.SaveActive(next); run=next;
            if(action==TrainingAction.ReadJob) SelectedJob=int.Parse(target);
            if(action==TrainingAction.PickUp) SelectedTool=Array.IndexOf(HubToolsAssessment.ToolIds,value);
            if(action==TrainingAction.Place) SelectedTool=-1;
            if(action==TrainingAction.SafetyStop) { Submit(EndReason.Interrupted); return true; }
            Notify(action==TrainingAction.Hint ? "Think about the task's purpose and the checks from your lesson." : "Recorded."); return true;
        }
        void RestoreRehearsalSelection()
        {
            if(Stage==TrainingStage.Refresher) {
                SelectedJob=RefresherTool;
                SelectedTool=RefresherStep==1 || RefresherStep==4 ? RefresherTool : -1;
                return;
            }
            if(Stage!=TrainingStage.WorkstationRehearsal) { SelectedTool=-1; SelectedJob=-1; return; }
            SelectedJob=RehearsalStep>=2 ? 0 : -1;
            SelectedTool=RehearsalStep==4 || RehearsalStep==7 ? 0 : -1;
        }
        public void Tick(float seconds) { if(Stage==TrainingStage.Assessment && !Paused && !SavePending && seconds>0 && seconds<1) run.activeSeconds+=seconds; }
        public void SetPaused(bool paused)
        {
            if(Stage!=TrainingStage.Assessment) return;
            if(SavePending && !paused) { Notify("Retry saving the frozen result before leaving this attempt."); return; }
            if(paused && !Paused && !SavePending && IsLampMission) LampCancel();
            repository.SaveActive(run); Paused=paused; Notify(paused ? "Paused. Your active time has stopped." : "Ready to continue.");
        }
        public void SaveCheckpoint() { if(run!=null) repository.SaveActive(run); }
        public void Submit(EndReason reason=EndReason.Submitted)
        {
            if(Stage!=TrainingStage.Assessment) return;
            if(!SavePending) pendingReason=reason;
            SavePending=true; Paused=true;
            try {
                var frozen=repository.Finish(run,pendingReason); result=frozen; run=null; SelectedTool=-1; SavePending=false;
                Stage=frozen==null ? TrainingStage.Ready : TrainingStage.Result;
                Notify(); if(frozen!=null) Finished?.Invoke(TrainingJson.Copy(frozen));
            } catch { Notify("Could not save. The result is frozen; retry saving before leaving."); throw; }
        }
        public void ShowHistoryResult(string id)
        {
            if(run!=null) throw new InvalidOperationException("Pause/end the active attempt first.");
            result=repository.History(LearnerId).FirstOrDefault(r=>r.id==id) ?? throw new ArgumentException("Result not found."); MissionId=result.missionId; Stage=TrainingStage.Result; Notify();
        }
        public void BeginRefresher()
        {
            if(run!=null) throw new InvalidOperationException("Finish this attempt first.");
            if(MissionId==ToolSafetyAssessment.MissionId) { BeginLampRefresher(); return; }
            repository.StartPracticalRefresher(LearnerId);
            practicalRefresher=repository.PracticalRefresher(LearnerId);
            Stage=TrainingStage.Refresher; Paused=false;
            RestoreRehearsalSelection(); Notify("Try the bench task again.");
        }
        public void RefresherChoice(int tool)
        {
            // Retained for older presentation code. A choice cannot satisfy physical retry practice.
            if(Stage==TrainingStage.Refresher) Notify("Pick up, place and return the tool on the bench.");
        }
        public bool RefresherSafetyReady => Stage==TrainingStage.Refresher && RefresherStep>=5;
        public void FinishRefresher(bool allSafetyCorrect)
        {
            if(Stage==TrainingStage.Refresher) Notify(UnknownStateAction==TrainingAction.SetAsideUnknownState ? "Leave the unverified item aside and report to Ohmar." : "Mark the mock fixture and hand the job sheet to Ohmar.");
        }
    }
}
