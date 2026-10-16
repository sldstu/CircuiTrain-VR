using System;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4, the factory bay, on the same board gameplay: the guided lighting introduction
    /// (unscored, recorded), the solo lighting job and Lord Overload (both HP scored).
    /// </summary>
    public sealed partial class HubTrainingSession
    {
        LightLessonProgress lightLesson, lightReplay;
        public bool IsFactoryMission => boardCampaign && BoardAssessment.IsFactory(MissionId);
        public bool IsFactoryIntro => boardCampaign && MissionId==BoardAssessment.FacIntroMissionId;
        /// <summary>The introduction being played: the recorded one, or an unrecorded run to practise again.</summary>
        public LightLessonProgress LightLesson => (lightReplay ?? lightLesson)?.Copy() ?? new LightLessonProgress();
        public bool ReplayingLight => lightReplay!=null;

        bool SelectFactoryMission(string missionId)
        {
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(!repository.LocationThreeCleared(LearnerId)) throw new InvalidOperationException("Clear Location 3 first.");
            if(missionId==BoardAssessment.FacSoloMissionId && !repository.LightLessonComplete(LearnerId)) throw new InvalidOperationException("Finish the lighting introduction first.");
            if(missionId==BoardAssessment.OverloadMissionId && !repository.HasPassed(LearnerId,BoardAssessment.FacSoloMissionId)) throw new InvalidOperationException("Pass the solo lighting job first.");
            lightReplay=null;
            if(missionId==BoardAssessment.FacIntroMissionId) {
                lightLesson=repository.LightLesson(LearnerId);
                Stage=lightLesson.Started ? LightStage():TrainingStage.Orientation;
            } else Stage=TrainingStage.Ready;
            return true;
        }
        void StartLight()
        {
            repository.StartLightLesson(LearnerId); lightLesson=repository.LightLesson(LearnerId);
            Stage=LightStage();
        }
        /// <summary>Watch the clamp read the live row, then isolate, lock, wire, test, power and prove it.</summary>
        TrainingStage LightStage()
        {
            var lesson=lightReplay ?? lightLesson ?? new LightLessonProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            return lesson.ClampShown ? TrainingStage.BoardGuided:TrainingStage.BoardDemonstration;
        }
        /// <summary>Plays the introduction again from the start, unrecorded, once it is finished.</summary>
        public bool ReplayLight()
        {
            if(!IsFactoryIntro || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            lightReplay=LightLessonProgress.Practice(); Paused=false;
            Stage=LightStage(); Notify(); return true;
        }
        bool LightAct(TrainingAction action,string target,string value)
        {
            bool allowed=Stage==TrainingStage.BoardDemonstration ? action==TrainingAction.BoardDemonstration
                : Stage==TrainingStage.BoardGuided && action!=TrainingAction.BoardDemonstration;
            if(!allowed) return false;
            if(lightReplay!=null) {
                // A replay is practice: nothing is written, and finishing returns to the done screen.
                bool practised=lightReplay.Apply(action,target,value);
                Stage=LightStage();
                if(lightReplay.Complete) { lightReplay=null; Stage=TrainingStage.IntroductionComplete; }
                Notify(); return practised;
            }
            bool correct=repository.PracticeLightLesson(LearnerId,action,target,value);
            lightLesson=repository.LightLesson(LearnerId);
            Stage=LightStage(); Notify(); return correct;
        }
    }
}
