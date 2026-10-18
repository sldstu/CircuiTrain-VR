using System;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 1 on the 230 V wiring board: Tool basics and First connection (guided, unscored),
    /// then Madame Short and Madame Short's revenge (unguided, HP scored).
    /// </summary>
    public sealed partial class HubTrainingSession
    {
        bool boardCampaign;
        BoardGuidedProgress boardLesson, connectReplay;
        BoardBasicsProgress basicsLesson, basicsReplay;
        bool basicsWatching;
        BoardMissionState boardCache;
        object boardSource;
        public bool IsBoardCampaign => boardCampaign;
        public bool IsBasicsMission => boardCampaign && MissionId==BoardAssessment.BasicsMissionId;
        public bool IsConnectMission => boardCampaign && MissionId==BoardAssessment.ConnectMissionId;
        public bool IsBoardBoss => boardCampaign && BoardAssessment.IsBoss(MissionId);
        /// <summary>Every Location 1 to 5 mission happens on a wiring board, Tool basics included.</summary>
        public bool IsBoardMission => IsBasicsMission || IsConnectMission || IsBoardBoss || IsResidentialMission || IsSchoolMission || IsFactoryMission || IsPowerMission;
        public bool BasicsComplete => LearnerId!=null && repository.BasicsComplete(LearnerId);
        public BoardGuidedProgress BoardLesson => (connectReplay ?? boardLesson)?.Copy() ?? new BoardGuidedProgress();
        public bool ReplayingConnect => connectReplay!=null;
        /// <summary>The Tool basics lesson being played: the recorded one, or an unrecorded run to practise again.</summary>
        public BoardBasicsProgress BasicsLesson => (basicsReplay ?? basicsLesson)?.Copy() ?? new BoardBasicsProgress();
        public bool ReplayingBasics => basicsReplay!=null;
        public bool BoardMissionCleared(string missionId) => LearnerId!=null && repository.BoardMissionCleared(LearnerId,missionId);
        public BoardMissionState BoardState {
            get {
                if(IsBasicsMission) return (basicsReplay ?? basicsLesson ?? new BoardBasicsProgress()).Board.Copy();
                if(IsConnectMission) return (connectReplay ?? boardLesson ?? new BoardGuidedProgress()).Current.Copy();
                if(IsResidentialIntro) return (outletReplay ?? outletLesson ?? new OutletLessonProgress()).Build.Copy();
                if(IsSchoolIntro) return (bondReplay ?? bondLesson ?? new BondLessonProgress()).Build.Copy();
                if(IsFactoryIntro) return (lightReplay ?? lightLesson ?? new LightLessonProgress()).Build.Copy();
                if(IsPowerIntro) return (panelReplay ?? panelLesson ?? new PanelLessonProgress()).Build.Copy();
                if(!IsScoredBoard) return null;
                object source=(object)run ?? (Stage==TrainingStage.Result ? result:null);
                if(source==null) return new BoardMissionState(BoardAssessment.Scenario(MissionId));
                if(boardCache==null || !ReferenceEquals(source,boardSource)) {
                    boardCache=BoardAssessment.State(MissionId,run!=null ? run.events:result.events.AsEnumerable()); boardSource=source;
                }
                return boardCache.Copy();
            }
        }

        public void EnableBoardCampaign()
        {
            if(run!=null) throw new InvalidOperationException("End the active attempt before changing campaign.");
            boardCampaign=true; shortCampaign=false; locationCampaign=false;
            if(LearnerId!=null) SelectMission(FirstOpenBoardMission());
        }
        string FirstOpenBoardMission()
        {
            if(LearnerId==null || !repository.BasicsComplete(LearnerId)) return BoardAssessment.BasicsMissionId;
            if(!repository.BoardLessonComplete(LearnerId)) return BoardAssessment.ConnectMissionId;
            return repository.HasPassed(LearnerId,BoardAssessment.MadameMissionId) ? BoardAssessment.RevengeMissionId:BoardAssessment.MadameMissionId;
        }
        bool SelectBoardMission(string missionId)
        {
            if(!boardCampaign || !BoardAssessment.IsBoardCampaign(missionId)) return false;
            if(run!=null || SavePending) throw new InvalidOperationException("End this attempt before changing missions.");
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(BoardAssessment.IsResidential(missionId) || BoardAssessment.IsSchool(missionId) || BoardAssessment.IsFactory(missionId) || BoardAssessment.IsPower(missionId)) {
                EndToolReview();
                // Check the unlocks before anything changes, so a refused choice keeps the current mission.
                var previous=MissionId; MissionId=missionId;
                try {
                    if(BoardAssessment.IsPower(missionId)) SelectPowerMission(missionId);
                    else if(BoardAssessment.IsFactory(missionId)) SelectFactoryMission(missionId);
                    else if(BoardAssessment.IsSchool(missionId)) SelectSchoolMission(missionId); else SelectResidentialMission(missionId);
                }
                catch { MissionId=previous; throw; }
                result=null; RecoveryOf=null; Paused=false; SelectedTool=-1; SelectedJob=-1; boardCache=null; boardSource=null;
                basicsReplay=null; basicsWatching=false; connectReplay=null;
                Notify(); return true;
            }
            if(missionId==BoardAssessment.ConnectMissionId && !repository.BasicsComplete(LearnerId)) throw new InvalidOperationException("Finish Tool basics first.");
            if(missionId==BoardAssessment.MadameMissionId && !repository.BoardLessonComplete(LearnerId)) throw new InvalidOperationException("Finish First connection first.");
            if(missionId==BoardAssessment.RevengeMissionId && !repository.HasPassed(LearnerId,BoardAssessment.MadameMissionId)) throw new InvalidOperationException("Defeat Madame Short first.");
            EndToolReview();
            MissionId=missionId; result=null; RecoveryOf=null; Paused=false; SelectedTool=-1; SelectedJob=-1; boardCache=null; boardSource=null;
            basicsReplay=null; basicsWatching=false; connectReplay=null;
            if(missionId==BoardAssessment.BasicsMissionId) {
                basicsLesson=repository.BasicsBoard(LearnerId);
                Stage=repository.BasicsComplete(LearnerId) ? TrainingStage.IntroductionComplete:basicsLesson.Started ? BasicsStage():TrainingStage.Orientation;
            } else if(missionId==BoardAssessment.ConnectMissionId) {
                boardLesson=repository.BoardLesson(LearnerId);
                Stage=boardLesson.Started ? ConnectStage():TrainingStage.Orientation;
            } else Stage=TrainingStage.Ready;
            Notify(); return true;
        }
        void SelectBoardStart()
        {
            MissionId=FirstOpenBoardMission(); boardCache=null; boardSource=null; basicsReplay=null; basicsWatching=false; connectReplay=null;
            if(MissionId==BoardAssessment.BasicsMissionId) { basicsLesson=repository.BasicsBoard(LearnerId); Stage=basicsLesson.Started ? BasicsStage():TrainingStage.Orientation; }
            else if(MissionId==BoardAssessment.ConnectMissionId) { boardLesson=repository.BoardLesson(LearnerId); Stage=boardLesson.Started ? ConnectStage():TrainingStage.Orientation; }
            else Stage=TrainingStage.Ready;
        }

        // ---------------------------------------------------------------- Tool basics on the board
        void StartBasics()
        {
            repository.StartBasicsBoard(LearnerId); basicsLesson=repository.BasicsBoard(LearnerId); basicsWatching=false;
            Stage=BasicsStage();
        }
        /// <summary>Each lesson: meet the tool, watch Ohmar use it on his end, then use it on yours.</summary>
        TrainingStage BasicsStage()
        {
            var lesson=basicsReplay ?? basicsLesson ?? new BoardBasicsProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            if(lesson.Demonstrated) return TrainingStage.BasicsPractice;
            return basicsWatching ? TrainingStage.BasicsDemonstration:TrainingStage.BasicsTeaching;
        }
        public void BeginBasicsDemonstration()
        {
            if(!IsBasicsMission || Stage!=TrainingStage.BasicsTeaching || Paused) return;
            basicsWatching=true; Stage=BasicsStage(); Notify();
        }
        public void BasicsDemonstrationCompleted()
        {
            if(!IsBasicsMission || Stage!=TrainingStage.BasicsDemonstration) return;
            if(basicsReplay!=null) basicsReplay.Demonstrate();
            else { repository.DemonstrateBasicsBoard(LearnerId); basicsLesson=repository.BasicsBoard(LearnerId); }
            basicsWatching=false; Stage=BasicsStage(); Notify();
        }
        /// <summary>Plays the four tool lessons again from the start, unrecorded.</summary>
        public bool ReplayBasics()
        {
            if(!IsBasicsMission || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            basicsReplay=BoardBasicsProgress.Practice(); basicsWatching=false; Paused=false;
            Stage=BasicsStage(); Notify(); return true;
        }
        bool BasicsAct(TrainingAction action,string target,string value)
        {
            if(Stage!=TrainingStage.BasicsPractice || SymbolAction(action) || action==TrainingAction.BoardDemonstration) return false;
            bool accepted;
            if(basicsReplay!=null) accepted=basicsReplay.Apply(action,target,value);
            else { accepted=repository.PracticeBasicsBoard(LearnerId,action,target,value); basicsLesson=repository.BasicsBoard(LearnerId); }
            Stage=BasicsStage();
            // A finished replay returns to the completed mission; nothing was recorded.
            if(basicsReplay!=null && basicsReplay.Complete) { basicsReplay=null; Stage=TrainingStage.IntroductionComplete; }
            Notify(); return accepted;
        }

        // ---------------------------------------------------------------- First connection
        void StartConnect()
        {
            repository.StartBoardLesson(LearnerId); boardLesson=repository.BoardLesson(LearnerId);
            Stage=ConnectStage();
        }
        TrainingStage ConnectStage()
        {
            var lesson=connectReplay ?? boardLesson ?? new BoardGuidedProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            if(!lesson.SymbolsDone) return lesson.SymbolDemonstrated ? TrainingStage.BoardSymbolPractice:TrainingStage.BoardSymbolTeaching;
            if(!lesson.Build.Complete) return TrainingStage.BoardGuided;
            return lesson.Demonstrated ? TrainingStage.BoardGuidedFix:TrainingStage.BoardDemonstration;
        }
        public int BoardSymbolIndex => (connectReplay ?? boardLesson ?? new BoardGuidedProgress()).SymbolIndex;
        /// <summary>Plays First connection again from the symbols, unrecorded, once it is finished.</summary>
        public bool ReplayConnect()
        {
            if(!IsConnectMission || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            connectReplay=new BoardGuidedProgress {Started=true}; Paused=false;
            Stage=ConnectStage(); Notify(); return true;
        }
        public void BoardSymbolDemonstrated()
        {
            if(IsConnectMission && Stage==TrainingStage.BoardSymbolTeaching && BoardSymbolIndex<BoardAssessment.SymbolIds.Length)
                BoardAct(TrainingAction.BoardSymbolShow,BoardAssessment.SymbolIds[BoardSymbolIndex],"");
        }
        public bool ConfirmBoardSymbol(int part) => IsConnectMission && Stage==TrainingStage.BoardSymbolPractice && part>=0 && part<BoardAssessment.SymbolIds.Length
            && BoardSymbolIndex<BoardAssessment.SymbolIds.Length
            && BoardAct(TrainingAction.BoardSymbolMatch,BoardAssessment.SymbolIds[BoardSymbolIndex],BoardAssessment.SymbolIds[part]);
        public void BoardDemonstrationCompleted()
        {
            if((IsConnectMission || IsResidentialIntro || IsSchoolIntro || IsFactoryIntro || IsPowerIntro) && Stage==TrainingStage.BoardDemonstration) BoardAct(TrainingAction.BoardDemonstration,"","");
        }
        static bool SymbolAction(TrainingAction action) => action==TrainingAction.BoardSymbolShow || action==TrainingAction.BoardSymbolMatch;

        public bool BoardAct(TrainingAction action,string target="",string value="") => BoardAct(action,target,value,null);
        bool BoardAct(TrainingAction action,string target,string value,string eventId)
        {
            target??=""; value??="";
            if(!IsBoardMission || Paused || SavePending) return false;
            if(IsResidentialIntro) return OutletAct(action,target,value);
            if(IsSchoolIntro) return BondAct(action,target,value);
            if(IsFactoryIntro) return LightAct(action,target,value);
            if(IsPowerIntro) return PanelAct(action,target,value);
            if(!BoardAssessment.Valid(action,target,value,BoardScenarios.LayoutOf(BoardAssessment.Scenario(MissionId)))) return false;
            if(IsBasicsMission) return BasicsAct(action,target,value);
            if(IsScoredBoard) {
                if(Stage!=TrainingStage.Assessment || SymbolAction(action) || action==TrainingAction.BoardDemonstration) return false;
                if(eventId!=null && run.events.Any(e=>e.id==eventId)) return false;
                var state=BoardState; if(state.Complete || state.GameOver) return false;
                bool accepted=state.Apply(action,target,value,state.Events);
                var next=TrainingJson.Copy(run); next.Append(action,target,value,eventId);
                // Publish to the scene only after this observation is durable.
                repository.SaveActive(next); run=next; boardCache=state; boardSource=run;
                if(state.GameOver) Submit(EndReason.SafetyStop);
                else if(state.Complete) Submit();
                else Notify();
                return accepted;
            }
            bool allowed=Stage==TrainingStage.BoardSymbolTeaching ? action==TrainingAction.BoardSymbolShow
                : Stage==TrainingStage.BoardSymbolPractice ? action==TrainingAction.BoardSymbolMatch
                : Stage==TrainingStage.BoardDemonstration ? action==TrainingAction.BoardDemonstration
                : (Stage==TrainingStage.BoardGuided || Stage==TrainingStage.BoardGuidedFix) && !SymbolAction(action) && action!=TrainingAction.BoardDemonstration;
            if(!allowed) return false;
            if(connectReplay!=null) {
                // A replay is practice: nothing is written, and finishing returns to the done screen.
                bool practised=connectReplay.Apply(action,target,value);
                Stage=ConnectStage();
                if(connectReplay.Complete) { connectReplay=null; Stage=TrainingStage.IntroductionComplete; }
                Notify(); return practised;
            }
            bool correct=repository.PracticeBoardLesson(LearnerId,action,target,value);
            boardLesson=repository.BoardLesson(LearnerId);
            Stage=ConnectStage(); Notify(); return correct;
        }
        void BeginBoardBoss()
        {
            if(!IsScoredBoard || Stage!=TrainingStage.Ready && Stage!=TrainingStage.Result) return;
            run=repository.Start(LearnerId,RecoveryOf,MissionId); result=null; SelectedTool=-1; SelectedJob=-1;
            boardCache=null; boardSource=null; Paused=false; SavePending=false; Stage=TrainingStage.Assessment; Notify();
        }
    }
}
