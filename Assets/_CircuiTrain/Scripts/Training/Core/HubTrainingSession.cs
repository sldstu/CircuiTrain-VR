using System;
using System.Linq;

namespace CircuiTrain.Training
{
    public enum TrainingStage { Orientation, Teaching, Demonstration, Practice, Ready, Assessment, Result, Refresher, WorkstationRehearsal, SafetyPractice,
        SymbolTeaching, SymbolPractice, BridgeDemonstration, BridgePractice, GuidedLamp, IntroductionComplete, ShortCircuitTeaching, ShortCircuitPractice,
        // Location 1 wiring board (appended; stages are derived, never stored).
        BoardSymbolTeaching, BoardSymbolPractice, BoardGuided, BoardDemonstration, BoardGuidedFix,
        // Tool basics on the wiring board: meet the tool, watch Ohmar, then use it.
        BasicsTeaching, BasicsDemonstration, BasicsPractice }

    /// <summary>Workflow state and commands, independent of scenes and input devices.</summary>
    public interface IHubTrainingSession
    {
        LocalProfile Learner { get; } string LearnerId { get; } TrainingStage Stage { get; }
        int Lesson { get; } int RefresherTool { get; } bool RefresherTransferQuestion { get; }
        int RehearsalStep { get; } int RefresherStep { get; }
        string MissionId { get; } int SafetyLearningIndex { get; } bool SafetyRefresher { get; } ToolSafetyState SafetyState { get; }
        int SelectedTool { get; } int SelectedJob { get; } bool Paused { get; } bool SavePending { get; } string Message { get; }
        AttemptRecord Result { get; } ActiveRun Snapshot { get; } bool NeedsRefresher { get; }
        /// <summary>The result is this learner's first pass of its mission: whatever it opens is new.</summary>
        bool ResultFirstPass { get; }
        bool ReviewingTools { get; }
        bool IsLocationOne { get; } bool IntroductionComplete { get; } int LocationSymbolIndex { get; }
        LocationOneState LocationState { get; } ToolUsePractice BridgeState { get; } bool IsBridgePractice { get; }
        void EnableLocationOneCampaign(); void LocationSymbolDemonstrated(); bool ConfirmLocationSymbol(int part);
        void BridgeDemonstrationCompleted(); bool BridgeSelectTool(int tool); bool BridgeInput(ToolPracticeAction action,float amount=0);
        bool IsFirstLampMission { get; } bool IsShortCircuitMission { get; } bool IsShortCircuitPractice { get; } bool FirstLampComplete { get; }
        ShortCircuitState ShortState { get; }
        void EnableShortCircuitCampaign(); void ShortDemonstrationCompleted(); bool ShortDisconnectSource(); bool ShortReconnectSource();
        bool ShortSelectIsolationMeter(); bool ShortIsolationInput(ToolPracticeAction action,float amount=0); bool ShortVerifyIsolation();
        bool ShortIdentifyFault(int target=0); bool ShortSetFault(ShortCircuitFault fault); bool ShortRepairFault();
        bool RefresherSafetyReady { get; }
        bool IsBoardCampaign { get; } bool IsBasicsMission { get; } bool IsConnectMission { get; } bool IsBoardBoss { get; } bool IsBoardMission { get; }
        /// <summary>Location 2: the residential house missions, its introduction, and any HP-scored board mission.</summary>
        bool IsResidentialMission { get; } bool IsResidentialIntro { get; } bool IsScoredBoard { get; }
        OutletLessonProgress OutletLesson { get; } bool ReplayingOutlet { get; } bool ReplayOutlet();
        /// <summary>Location 3: the school's missions and its bonding introduction.</summary>
        bool IsSchoolMission { get; } bool IsSchoolIntro { get; }
        BondLessonProgress BondLesson { get; } bool ReplayingBond { get; } bool ReplayBond();
        /// <summary>Location 4: the factory bay's missions and its lighting introduction.</summary>
        bool IsFactoryMission { get; } bool IsFactoryIntro { get; }
        LightLessonProgress LightLesson { get; } bool ReplayingLight { get; } bool ReplayLight();
        bool IsPowerMission { get; } bool IsPowerIntro { get; } bool IsArchibald { get; } bool CampaignComplete { get; }
        PanelLessonProgress PanelLesson { get; } bool ReplayingPanel { get; } bool ReplayPanel();
        bool BasicsComplete { get; } BoardGuidedProgress BoardLesson { get; } BoardMissionState BoardState { get; } int BoardSymbolIndex { get; }
        BoardBasicsProgress BasicsLesson { get; } bool ReplayingBasics { get; }
        void BeginBasicsDemonstration(); void BasicsDemonstrationCompleted(); bool ReplayBasics();
        /// <summary>True while First connection is being played again, unrecorded.</summary>
        bool ReplayingConnect { get; }
        bool ReplayConnect();
        /// <summary>Retry from the start in a guided introduction: a practice run starts over, an unfinished first run is recorded as restarted.</summary>
        bool CanRestartLesson { get; } bool RestartLesson();
        bool BoardMissionCleared(string missionId);
        void EnableBoardCampaign(); bool BoardAct(TrainingAction action,string target="",string value="");
        void BoardSymbolDemonstrated(); bool ConfirmBoardSymbol(int part); void BoardDemonstrationCompleted();
        TrainingAction UnknownStateAction { get; }
        event Action Changed;
        void SelectProfile(string id); void SelectMission(string missionId); void OrientationCompleted(); void BeginDemonstration(); void DemonstrationCompleted();
        ToolUsePractice ToolPractice { get; }
        bool IsLampMission { get; } LampAssemblyState LampState { get; }
        bool LampSelectTool(int tool); bool LampInput(ToolPracticeAction action,float amount=0); bool LampPower(bool enabled); bool LampCancel();
        void PracticeChoice(int tool); bool PracticeInput(ToolPracticeAction action,float amount=0); bool NextTool(); void Begin(); int[] Assignments();
        bool ReviewTools(); void EndToolReview();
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
        ToolTeachingProgress savedTeaching;
        TrainingStage reviewReturnStage;
        public bool ReviewingTools { get; private set; }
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
        public bool ResultFirstPass => result != null && result.IsValid && result.outcome == AttemptOutcome.Passed && LearnerId != null
            && !repository.History(LearnerId).TakeWhile(a => a.id != result.id).Any(a => a.missionId == result.missionId && a.IsValid && a.outcome == AttemptOutcome.Passed);
        public ActiveRun Snapshot => run == null ? null : TrainingJson.Copy(run);
        public bool NeedsRefresher => LearnerId != null && repository.RefresherRequired(LearnerId,MissionId);
        public HubTrainingSession(TrainingRepository repository) { this.repository=repository; }
        void Notify(string message = "") { Message=message; Changed?.Invoke(); }
        public void SelectProfile(string id)
        {
            if (run != null) throw new InvalidOperationException("End or recover the current attempt before switching profiles.");
            if (repository.Profile(id)==null) throw new ArgumentException("Unknown learner.");
            LearnerId=id; result=null; RecoveryOf=null; SelectedTool=-1; SelectedJob=-1; Paused=false;
            ReviewingTools=false; savedTeaching=null;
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
            if(boardCampaign) SelectBoardStart();
            else if(shortCampaign) { MissionId=LocationOneAssessment.FirstMissionId; Stage=TrainingStage.Ready; }
            else if(locationCampaign) { MissionId=LocationOneAssessment.IntroMissionId; LoadLocationIntroduction(); Stage=TrainingStage.Orientation; }
            RestoreRehearsalSelection();
            Notify();
        }
        public void OrientationCompleted()
        {
            if(Stage!=TrainingStage.Orientation) return;
            repository.CompleteOrientation(LearnerId); Stage=TrainingStage.Teaching;
            if(IsBasicsMission) StartBasics();
            else if(IsConnectMission) StartConnect();
            else if(IsResidentialIntro) StartOutlet();
            else if(IsSchoolIntro) StartBond();
            else if(IsFactoryIntro) StartLight();
            else if(IsPowerIntro) StartPanel();
            else if(IsLocationOne) ContinueLocationIntroduction();
            Notify();
        }
        public void BeginDemonstration()
        {
            if(Stage!=TrainingStage.Teaching) return;
            Stage=TrainingStage.Demonstration; Notify();
        }
        public void DemonstrationCompleted()
        {
            if(Stage!=TrainingStage.Demonstration) return;
            if(ReviewingTools) teaching.Demonstrated=true;
            else { repository.LogHandsOnDemonstration(LearnerId); RefreshTeaching(); }
            Stage=TrainingStage.Practice; Notify("Your turn. Pick up the tool and try the action.");
        }
        public void PracticeChoice(int tool)
        {
            if(tool<0 || tool>3 || Stage!=TrainingStage.Practice || teaching?.Demonstrated!=true) return;
            bool accepted=ReviewingTools ? teaching.Practice.Select(tool):repository.SelectPracticeTool(LearnerId,tool);
            if(!ReviewingTools) RefreshTeaching();
            Notify(accepted ? teaching.Practice.Cue : "Pick up the tool Ohmar just demonstrated.");
        }
        public bool PracticeInput(ToolPracticeAction action,float amount=0)
        {
            if(Stage!=TrainingStage.Practice || teaching?.Demonstrated!=true) return false;
            bool accepted=ReviewingTools ? teaching.Practice.Apply(action,amount):repository.PracticeToolInput(LearnerId,action,amount);
            if(!ReviewingTools) RefreshTeaching();
            Notify(teaching.Practice.Cue); return accepted;
        }
        public bool NextTool()
        {
            if(ReviewingTools) {
                if(Stage!=TrainingStage.Practice || !teaching.Practice.Completed) return false;
                teaching.Lesson++;
                if(teaching.Complete) EndToolReview();
                else { teaching.Demonstrated=false; teaching.Practice=new ToolUsePractice(teaching.Lesson,true); Stage=TrainingStage.Teaching; Notify(); }
                return true;
            }
            if(Stage!=TrainingStage.Practice || !repository.AdvanceToolLesson(LearnerId)) return false;
            RefreshTeaching(); Stage=PreparedStage;
            if(IsLocationOne) ContinueLocationIntroduction();
            RestoreRehearsalSelection(); Notify(); return true;
        }
        public bool ReviewTools()
        {
            if(ReviewingTools || MissionId!=HubToolsAssessment.MissionId || LearnerId==null || run!=null || SavePending ||
                (Stage!=TrainingStage.Ready && Stage!=TrainingStage.Result && Stage!=TrainingStage.IntroductionComplete) || !teaching.Complete) return false;
            savedTeaching=teaching; reviewReturnStage=Stage; ReviewingTools=true;
            teaching=new ToolTeachingProgress(); Stage=TrainingStage.Teaching; Paused=false;
            Notify("Tool review is unscored."); return true;
        }
        public void EndToolReview()
        {
            if(!ReviewingTools) return;
            teaching=savedTeaching; savedTeaching=null; ReviewingTools=false;
            Stage=reviewReturnStage; Notify();
        }
        public void Begin()
        {
            if(boardCampaign && BoardAssessment.IsBoardCampaign(MissionId)) { BeginBoardBoss(); return; }
            if(IsLocationOne) { BeginLocationBoss(); return; }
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
            if(IsBoardMission) return BoardAct(action,target,value,eventId);
            if(IsLocationOne) return LocationAct(action,target,value,eventId);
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
            if(paused && !Paused && !SavePending && (IsLampMission || IsBridgePractice || IsShortCircuitMission)) LampCancel();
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
            // Board missions are retried directly; their practice is the guided first connection.
            if(boardCampaign && BoardAssessment.IsBoardCampaign(MissionId)) return;
            if(IsLocationOne) { BeginLocationRefresher(); return; }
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
