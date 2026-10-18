using System;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5, the power plant's distribution room, on the same board gameplay: the guided panel
    /// introduction (unscored, recorded), the solo panel job and Archibald the Arc (both HP scored).
    /// </summary>
    public sealed partial class HubTrainingSession
    {
        PanelLessonProgress panelLesson, panelReplay;
        public bool IsPowerMission => boardCampaign && BoardAssessment.IsPower(MissionId);
        public bool IsPowerIntro => boardCampaign && MissionId==BoardAssessment.PwrIntroMissionId;
        public bool IsArchibald => boardCampaign && MissionId==BoardAssessment.ArchibaldMissionId;
        /// <summary>The introduction being played: the recorded one, or an unrecorded run to practise again.</summary>
        public PanelLessonProgress PanelLesson => (panelReplay ?? panelLesson)?.Copy() ?? new PanelLessonProgress();
        public bool ReplayingPanel => panelReplay!=null;
        /// <summary>Archibald the Arc is passed: the whole campaign is done.</summary>
        public bool CampaignComplete => LearnerId!=null && repository.CampaignCleared(LearnerId);

        bool SelectPowerMission(string missionId)
        {
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(!repository.LocationFourCleared(LearnerId)) throw new InvalidOperationException("Clear Location 4 first.");
            if(missionId==BoardAssessment.PwrSoloMissionId && !repository.PanelLessonComplete(LearnerId)) throw new InvalidOperationException("Finish the panel introduction first.");
            if(missionId==BoardAssessment.ArchibaldMissionId && !repository.HasPassed(LearnerId,BoardAssessment.PwrSoloMissionId)) throw new InvalidOperationException("Pass the solo panel job first.");
            panelReplay=null;
            if(missionId==BoardAssessment.PwrIntroMissionId) {
                panelLesson=repository.PanelLesson(LearnerId);
                Stage=panelLesson.Started ? PanelStage():TrainingStage.Orientation;
            } else Stage=TrainingStage.Ready;
            return true;
        }
        void StartPanel()
        {
            repository.StartPanelLesson(LearnerId); panelLesson=repository.PanelLesson(LearnerId);
            Stage=PanelStage();
        }
        /// <summary>Watch the clamp read circuit 3 at its breaker, then isolate, open, mount, wire, test, power and prove it.</summary>
        TrainingStage PanelStage()
        {
            var lesson=panelReplay ?? panelLesson ?? new PanelLessonProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            return lesson.ClampShown ? TrainingStage.BoardGuided:TrainingStage.BoardDemonstration;
        }
        /// <summary>Plays the introduction again from the start, unrecorded, once it is finished.</summary>
        public bool ReplayPanel()
        {
            if(!IsPowerIntro || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            panelReplay=PanelLessonProgress.Practice(); Paused=false;
            Stage=PanelStage(); Notify(); return true;
        }
        bool PanelAct(TrainingAction action,string target,string value)
        {
            bool allowed=Stage==TrainingStage.BoardDemonstration ? action==TrainingAction.BoardDemonstration
                : Stage==TrainingStage.BoardGuided && action!=TrainingAction.BoardDemonstration;
            if(!allowed) return false;
            if(panelReplay!=null) {
                // A replay is practice: nothing is written, and finishing returns to the done screen.
                bool practised=panelReplay.Apply(action,target,value);
                Stage=PanelStage();
                if(panelReplay.Complete) { panelReplay=null; Stage=TrainingStage.IntroductionComplete; }
                Notify(); return practised;
            }
            bool correct=repository.PracticePanelLesson(LearnerId,action,target,value);
            panelLesson=repository.PanelLesson(LearnerId);
            Stage=PanelStage(); Notify(); return correct;
        }
    }
}
