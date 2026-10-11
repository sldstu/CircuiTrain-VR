using System;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2, Aling Kuryenta's house, on the same board gameplay: the guided introduction
    /// (unscored, recorded), the solo outlet job and Revvy (both HP scored).
    /// </summary>
    public sealed partial class HubTrainingSession
    {
        OutletLessonProgress outletLesson, outletReplay;
        public bool IsResidentialMission => boardCampaign && BoardAssessment.IsResidential(MissionId);
        public bool IsResidentialIntro => boardCampaign && MissionId==BoardAssessment.ResIntroMissionId;
        /// <summary>Any scored board mission: Madame Short's two, the solo outlet job or Revvy.</summary>
        public bool IsScoredBoard => boardCampaign && BoardAssessment.IsScored(MissionId);
        /// <summary>The introduction being played: the recorded one, or an unrecorded run to practise again.</summary>
        public OutletLessonProgress OutletLesson => (outletReplay ?? outletLesson)?.Copy() ?? new OutletLessonProgress();
        public bool ReplayingOutlet => outletReplay!=null;

        bool SelectResidentialMission(string missionId)
        {
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(!repository.LocationOneCleared(LearnerId)) throw new InvalidOperationException("Clear Location 1 first.");
            if(missionId==BoardAssessment.ResSoloMissionId && !repository.OutletLessonComplete(LearnerId)) throw new InvalidOperationException("Finish the outlet introduction first.");
            if(missionId==BoardAssessment.RevvyMissionId && !repository.HasPassed(LearnerId,BoardAssessment.ResSoloMissionId)) throw new InvalidOperationException("Pass the solo outlet job first.");
            outletReplay=null;
            if(missionId==BoardAssessment.ResIntroMissionId) {
                outletLesson=repository.OutletLesson(LearnerId);
                Stage=outletLesson.Started ? OutletStage():TrainingStage.Orientation;
            } else Stage=TrainingStage.Ready;
            return true;
        }
        void StartOutlet()
        {
            repository.StartOutletLesson(LearnerId); outletLesson=repository.OutletLesson(LearnerId);
            Stage=OutletStage();
        }
        /// <summary>Isolate, watch her land the ground, wire and check the outlet, then watch the polarity lesson.</summary>
        TrainingStage OutletStage()
        {
            var lesson=outletReplay ?? outletLesson ?? new OutletLessonProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            if(!lesson.GroundShown) return lesson.ReadyForGround ? TrainingStage.BoardDemonstration:TrainingStage.BoardGuided;
            return lesson.Build.Complete ? TrainingStage.BoardDemonstration:TrainingStage.BoardGuided;
        }
        /// <summary>Plays the introduction again from the start, unrecorded, once it is finished.</summary>
        public bool ReplayOutlet()
        {
            if(!IsResidentialIntro || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            outletReplay=OutletLessonProgress.Practice(); Paused=false;
            Stage=OutletStage(); Notify(); return true;
        }
        bool OutletAct(TrainingAction action,string target,string value)
        {
            bool allowed=Stage==TrainingStage.BoardDemonstration ? action==TrainingAction.BoardDemonstration
                : Stage==TrainingStage.BoardGuided && action!=TrainingAction.BoardDemonstration;
            if(!allowed) return false;
            if(outletReplay!=null) {
                // A replay is practice: nothing is written, and finishing returns to the done screen.
                bool practised=outletReplay.Apply(action,target,value);
                Stage=OutletStage();
                if(outletReplay.Complete) { outletReplay=null; Stage=TrainingStage.IntroductionComplete; }
                Notify(); return practised;
            }
            bool correct=repository.PracticeOutletLesson(LearnerId,action,target,value);
            outletLesson=repository.OutletLesson(LearnerId);
            Stage=OutletStage(); Notify(); return correct;
        }
    }
}
