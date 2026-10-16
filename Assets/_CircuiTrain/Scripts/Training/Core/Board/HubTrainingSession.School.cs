using System;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3, the school's computer lab, on the same board gameplay: the guided bonding
    /// introduction (unscored, recorded), the solo bonding job and The Floater (both HP scored).
    /// </summary>
    public sealed partial class HubTrainingSession
    {
        BondLessonProgress bondLesson, bondReplay;
        public bool IsSchoolMission => boardCampaign && BoardAssessment.IsSchool(MissionId);
        public bool IsSchoolIntro => boardCampaign && MissionId==BoardAssessment.SchIntroMissionId;
        /// <summary>The introduction being played: the recorded one, or an unrecorded run to practise again.</summary>
        public BondLessonProgress BondLesson => (bondReplay ?? bondLesson)?.Copy() ?? new BondLessonProgress();
        public bool ReplayingBond => bondReplay!=null;

        bool SelectSchoolMission(string missionId)
        {
            if(LearnerId==null) throw new InvalidOperationException("Select a learner first.");
            if(!repository.LocationTwoCleared(LearnerId)) throw new InvalidOperationException("Clear Location 2 first.");
            if(missionId==BoardAssessment.SchSoloMissionId && !repository.BondLessonComplete(LearnerId)) throw new InvalidOperationException("Finish the bonding introduction first.");
            if(missionId==BoardAssessment.FloaterMissionId && !repository.HasPassed(LearnerId,BoardAssessment.SchSoloMissionId)) throw new InvalidOperationException("Pass the solo bonding job first.");
            bondReplay=null;
            if(missionId==BoardAssessment.SchIntroMissionId) {
                bondLesson=repository.BondLesson(LearnerId);
                Stage=bondLesson.Started ? BondStage():TrainingStage.Orientation;
            } else Stage=TrainingStage.Ready;
            return true;
        }
        void StartBond()
        {
            repository.StartBondLesson(LearnerId); bondLesson=repository.BondLesson(LearnerId);
            Stage=BondStage();
        }
        /// <summary>Isolate, watch the meter find the floating box, then fasten, bond, test and power it.</summary>
        TrainingStage BondStage()
        {
            var lesson=bondReplay ?? bondLesson ?? new BondLessonProgress();
            if(lesson.Complete) return TrainingStage.IntroductionComplete;
            if(!lesson.BondShown) return lesson.ReadyForBond ? TrainingStage.BoardDemonstration:TrainingStage.BoardGuided;
            return TrainingStage.BoardGuided;
        }
        /// <summary>Plays the introduction again from the start, unrecorded, once it is finished.</summary>
        public bool ReplayBond()
        {
            if(!IsSchoolIntro || Stage!=TrainingStage.IntroductionComplete || run!=null || SavePending) return false;
            bondReplay=BondLessonProgress.Practice(); Paused=false;
            Stage=BondStage(); Notify(); return true;
        }
        bool BondAct(TrainingAction action,string target,string value)
        {
            bool allowed=Stage==TrainingStage.BoardDemonstration ? action==TrainingAction.BoardDemonstration
                : Stage==TrainingStage.BoardGuided && action!=TrainingAction.BoardDemonstration;
            if(!allowed) return false;
            if(bondReplay!=null) {
                // A replay is practice: nothing is written, and finishing returns to the done screen.
                bool practised=bondReplay.Apply(action,target,value);
                Stage=BondStage();
                if(bondReplay.Complete) { bondReplay=null; Stage=TrainingStage.IntroductionComplete; }
                Notify(); return practised;
            }
            bool correct=repository.PracticeBondLesson(LearnerId,action,target,value);
            bondLesson=repository.BondLesson(LearnerId);
            Stage=BondStage(); Notify(); return correct;
        }
    }
}
