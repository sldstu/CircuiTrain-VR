using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2 progress: Aling Kuryenta's recorded introduction and the residential unlocks.
    /// Location 2 opens once Madame Short's revenge is passed; the solo job opens after the
    /// introduction, and Revvy after the solo job is passed (60 HP or more).
    /// </summary>
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,OutletLessonProgress> outletLessons=new Dictionary<string,OutletLessonProgress>();

        public bool LocationOneCleared(string learnerId) => HasPassed(learnerId,BoardAssessment.RevengeMissionId);
        public OutletLessonProgress OutletLesson(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!outletLessons.TryGetValue(learnerId,out var state)) outletLessons[learnerId]=state=ReplayOutletLesson(LearningHistory(learnerId));
            return state.Copy();
        }
        /// <summary>The introduction is finished, in this version or (before the old-outlet start) in an earlier one.</summary>
        public bool OutletLessonComplete(string learnerId) => OutletLesson(learnerId).Complete
            || LearningHistory(learnerId).Any(r=>r.missionId==BoardAssessment.ResIntroMissionId && r.kind=="res-lesson-completed");
        public void StartOutletLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if (Active(learnerId) != null) throw new InvalidOperationException("End the active attempt first.");
            RequireBoardAccess(learnerId, BoardAssessment.ResIntroMissionId);
            var state=OutletLesson(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"res-lesson-started",missionId:BoardAssessment.ResIntroMissionId,contentVersion:BoardAssessment.ResIntroVersion));
            state.Started=true; outletLessons[learnerId]=state;
        }
        /// <summary>
        /// Starts the unfinished outlet introduction again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartOutletLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=OutletLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"res-lesson-restarted",missionId:BoardAssessment.ResIntroMissionId,contentVersion:BoardAssessment.ResIntroVersion));
            outletLessons[learnerId]=new OutletLessonProgress {Started=true}; return true;
        }
        public bool PracticeOutletLesson(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=OutletLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.Outlet)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"res-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.ResIntroMissionId,contentVersion:BoardAssessment.ResIntroVersion);
                if(state.Complete) AppendLearning(p,"res-lesson-completed",missionId:BoardAssessment.ResIntroMissionId,contentVersion:BoardAssessment.ResIntroVersion);
            });
            outletLessons[learnerId]=state; return accepted;
        }
        /// <summary>The next residential part opens only after this one is passed (60+) or, for the introduction, completed.</summary>
        public bool ResidentialCleared(string learnerId,string missionId) =>
            missionId==BoardAssessment.ResIntroMissionId ? OutletLessonComplete(learnerId) : HasPassed(learnerId,missionId);

        static void ValidateOutletLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.ResIntroMissionId || r.contentVersion!=BoardAssessment.ResIntroVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid residential introduction version.");
            if(r.kind=="res-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue,BoardLayout.Outlet) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid residential introduction observation.");
            } else if((r.kind!="res-lesson-started" && r.kind!="res-lesson-completed" && r.kind!="res-lesson-restarted") || r.action!=default || !string.IsNullOrEmpty(r.outcome)
                || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid residential introduction milestone.");
        }
        static OutletLessonProgress ReplayOutletLesson(IEnumerable<LearningRecord> records)
        {
            var state=new OutletLessonProgress(); bool completed=false;
            // Only this version's records replay; an earlier version started from a different board.
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.ResIntroMissionId && r.contentVersion==BoardAssessment.ResIntroVersion).OrderBy(r=>r.sequence)) {
                ValidateOutletLearning(r);
                if(r.kind=="res-lesson-started") { if(state.Started) throw new InvalidDataException("Residential introduction was replaced."); state.Started=true; }
                else if(r.kind=="res-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("Residential introduction was restarted out of order."); state=new OutletLessonProgress {Started=true}; }
                else if(r.kind=="res-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Residential introduction does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("Residential introduction completion requires the full observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Residential introduction lacks its completion observation.");
            return state;
        }

        /// <summary>Imported residential evidence must follow the same unlock order the game enforces.</summary>
        void PreviewResidentialLearning(ImportPreview preview,LearningRecord[] learning)
        {
            var lesson=ReplayOutletLesson(learning);
            var attempts=preview.attempts.Values.ToArray();
            bool PassedBefore(string missionId,string utc) => attempts.Any(a=>a.missionId==missionId && a.IsValid && a.outcome==AttemptOutcome.Passed
                && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(utc));
            var started=learning.Where(r=>r.kind=="res-lesson-started").OrderBy(r=>r.sequence).FirstOrDefault();
            if(started!=null && !PassedBefore(BoardAssessment.RevengeMissionId,started.utc))
                throw new InvalidDataException("The residential house requires an earlier passed Madame Short's revenge.");
            var residential=attempts.Where(a=>BoardAssessment.IsResidentialScored(a.missionId)).ToArray();
            if(residential.Length>0 && !lesson.Complete && !learning.Any(r=>r.kind=="res-lesson-completed")) throw new InvalidDataException("Residential missions require the outlet introduction.");
            var completion=learning.Where(r=>r.kind=="res-lesson-completed").OrderBy(r=>r.sequence).FirstOrDefault();
            if(completion!=null && residential.Any(a=>DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(completion.utc)))
                throw new InvalidDataException("The solo outlet job cannot start before the introduction is completed.");
            foreach(var revvy in residential.Where(a=>a.missionId==BoardAssessment.RevvyMissionId))
                if(!PassedBefore(BoardAssessment.ResSoloMissionId,revvy.startedUtc))
                    throw new InvalidDataException("Revvy requires an earlier passed solo outlet job.");
        }
    }
}
