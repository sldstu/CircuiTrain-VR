using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3 progress: the recorded bonding introduction and the school's unlocks. Location 3
    /// opens once Revvy is passed; the solo job opens after the introduction, and The Floater after
    /// the solo job is passed (60 HP or more).
    /// </summary>
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,BondLessonProgress> bondLessons=new Dictionary<string,BondLessonProgress>();

        public bool LocationTwoCleared(string learnerId) => HasPassed(learnerId,BoardAssessment.RevvyMissionId);
        public BondLessonProgress BondLesson(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!bondLessons.TryGetValue(learnerId,out var state)) bondLessons[learnerId]=state=ReplayBondLesson(LearningHistory(learnerId));
            return state.Copy();
        }
        public bool BondLessonComplete(string learnerId) => BondLesson(learnerId).Complete
            || LearningHistory(learnerId).Any(r=>r.missionId==BoardAssessment.SchIntroMissionId && r.kind=="sch-lesson-completed");
        public void StartBondLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if (Active(learnerId) != null) throw new InvalidOperationException("End the active attempt first.");
            RequireBoardAccess(learnerId, BoardAssessment.SchIntroMissionId);
            var state=BondLesson(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"sch-lesson-started",missionId:BoardAssessment.SchIntroMissionId,contentVersion:BoardAssessment.SchIntroVersion));
            state.Started=true; bondLessons[learnerId]=state;
        }
        /// <summary>
        /// Starts the unfinished bonding introduction again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartBondLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=BondLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"sch-lesson-restarted",missionId:BoardAssessment.SchIntroMissionId,contentVersion:BoardAssessment.SchIntroVersion));
            bondLessons[learnerId]=new BondLessonProgress {Started=true}; return true;
        }
        public bool PracticeBondLesson(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=BondLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.SchoolBond)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"sch-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.SchIntroMissionId,contentVersion:BoardAssessment.SchIntroVersion);
                if(state.Complete) AppendLearning(p,"sch-lesson-completed",missionId:BoardAssessment.SchIntroMissionId,contentVersion:BoardAssessment.SchIntroVersion);
            });
            bondLessons[learnerId]=state; return accepted;
        }
        /// <summary>The next school part opens only after this one is passed (60+) or, for the introduction, completed.</summary>
        public bool SchoolCleared(string learnerId,string missionId) =>
            missionId==BoardAssessment.SchIntroMissionId ? BondLessonComplete(learnerId) : HasPassed(learnerId,missionId);

        static void ValidateBondLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.SchIntroMissionId || r.contentVersion!=BoardAssessment.SchIntroVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid school introduction version.");
            if(r.kind=="sch-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue,BoardLayout.SchoolBond) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid school introduction observation.");
            } else if((r.kind!="sch-lesson-started" && r.kind!="sch-lesson-completed" && r.kind!="sch-lesson-restarted") || r.action!=default || !string.IsNullOrEmpty(r.outcome)
                || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid school introduction milestone.");
        }
        static BondLessonProgress ReplayBondLesson(IEnumerable<LearningRecord> records)
        {
            var state=new BondLessonProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.SchIntroMissionId && r.contentVersion==BoardAssessment.SchIntroVersion).OrderBy(r=>r.sequence)) {
                ValidateBondLearning(r);
                if(r.kind=="sch-lesson-started") { if(state.Started) throw new InvalidDataException("School introduction was replaced."); state.Started=true; }
                else if(r.kind=="sch-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("School introduction was restarted out of order."); state=new BondLessonProgress {Started=true}; }
                else if(r.kind=="sch-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("School introduction does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("School introduction completion requires the full observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("School introduction lacks its completion observation.");
            return state;
        }

        /// <summary>Imported school evidence must follow the same unlock order the game enforces.</summary>
        void PreviewSchoolLearning(ImportPreview preview,LearningRecord[] learning)
        {
            var lesson=ReplayBondLesson(learning);
            var attempts=preview.attempts.Values.ToArray();
            bool PassedBefore(string missionId,string utc) => attempts.Any(a=>a.missionId==missionId && a.IsValid && a.outcome==AttemptOutcome.Passed
                && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(utc));
            var started=learning.Where(r=>r.kind=="sch-lesson-started").OrderBy(r=>r.sequence).FirstOrDefault();
            if(started!=null && !PassedBefore(BoardAssessment.RevvyMissionId,started.utc))
                throw new InvalidDataException("The school requires an earlier passed Revvy.");
            var school=attempts.Where(a=>BoardAssessment.IsSchoolScored(a.missionId)).ToArray();
            if(school.Length>0 && !lesson.Complete && !learning.Any(r=>r.kind=="sch-lesson-completed")) throw new InvalidDataException("School missions require the bonding introduction.");
            var completion=learning.Where(r=>r.kind=="sch-lesson-completed").OrderBy(r=>r.sequence).FirstOrDefault();
            if(completion!=null && school.Any(a=>DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(completion.utc)))
                throw new InvalidDataException("The solo bonding job cannot start before the introduction is completed.");
            foreach(var floater in school.Where(a=>a.missionId==BoardAssessment.FloaterMissionId))
                if(!PassedBefore(BoardAssessment.SchSoloMissionId,floater.startedUtc))
                    throw new InvalidDataException("The Floater requires an earlier passed solo bonding job.");
        }
    }
}
