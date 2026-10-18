namespace CircuiTrain.Training
{
    /// <summary>Retry from the start for the guided introductions of Locations 1 to 5.</summary>
    public sealed partial class HubTrainingSession
    {
        /// <summary>
        /// Starts the introduction being played again from its very beginning, the welcome and the
        /// explanation included. A practice run starts over unrecorded; an unfinished first run is
        /// recorded as restarted, so the steps done before stay in the teacher's record. A finished
        /// introduction is played again with Play again instead.
        /// </summary>
        public bool RestartLesson()
        {
            if(!CanRestartLesson) return false;
            if(IsBasicsMission) {
                if(basicsReplay!=null) basicsReplay=BoardBasicsProgress.Practice();
                else if(repository.RestartBasicsBoard(LearnerId)) basicsLesson=repository.BasicsBoard(LearnerId); else return false;
                basicsWatching=false;
            } else if(IsConnectMission) {
                if(connectReplay!=null) connectReplay=new BoardGuidedProgress {Started=true};
                else if(repository.RestartBoardLesson(LearnerId)) boardLesson=repository.BoardLesson(LearnerId); else return false;
            } else if(IsResidentialIntro) {
                if(outletReplay!=null) outletReplay=OutletLessonProgress.Practice();
                else if(repository.RestartOutletLesson(LearnerId)) outletLesson=repository.OutletLesson(LearnerId); else return false;
            } else if(IsSchoolIntro) {
                if(bondReplay!=null) bondReplay=BondLessonProgress.Practice();
                else if(repository.RestartBondLesson(LearnerId)) bondLesson=repository.BondLesson(LearnerId); else return false;
            } else if(IsFactoryIntro) {
                if(lightReplay!=null) lightReplay=LightLessonProgress.Practice();
                else if(repository.RestartLightLesson(LearnerId)) lightLesson=repository.LightLesson(LearnerId); else return false;
            } else if(IsPowerIntro) {
                if(panelReplay!=null) panelReplay=PanelLessonProgress.Practice();
                else if(repository.RestartPanelLesson(LearnerId)) panelLesson=repository.PanelLesson(LearnerId); else return false;
            } else return false;
            boardCache=null; boardSource=null; Paused=false;
            Stage=TrainingStage.Orientation; Notify(); return true;
        }
        /// <summary>An introduction is under way (first run or practice) and can start again from its beginning.</summary>
        public bool CanRestartLesson
        {
            get {
                if(run!=null || SavePending || LearnerId==null || Stage==TrainingStage.Orientation || Stage==TrainingStage.IntroductionComplete) return false;
                if(IsBasicsMission) return basicsReplay!=null || basicsLesson!=null && basicsLesson.Started && !basicsLesson.Complete;
                if(IsConnectMission) return connectReplay!=null || boardLesson!=null && boardLesson.Started && !boardLesson.Complete;
                if(IsResidentialIntro) return outletReplay!=null || outletLesson!=null && outletLesson.Started && !outletLesson.Complete;
                if(IsSchoolIntro) return bondReplay!=null || bondLesson!=null && bondLesson.Started && !bondLesson.Complete;
                if(IsFactoryIntro) return lightReplay!=null || lightLesson!=null && lightLesson.Started && !lightLesson.Complete;
                if(IsPowerIntro) return panelReplay!=null || panelLesson!=null && panelLesson.Started && !panelLesson.Complete;
                return false;
            }
        }
    }
}
