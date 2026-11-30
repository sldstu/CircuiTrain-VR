using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4 progress: the recorded lighting introduction and the factory's unlocks. Location 4
    /// opens once The Floater is passed; the solo job opens after the introduction, and Lord Overload
    /// after the solo job is passed (60 HP or more).
    /// </summary>
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,LightLessonProgress> lightLessons=new Dictionary<string,LightLessonProgress>();

        public bool LocationThreeCleared(string learnerId) => HasPassed(learnerId,BoardAssessment.FloaterMissionId);
        public LightLessonProgress LightLesson(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!lightLessons.TryGetValue(learnerId,out var state)) lightLessons[learnerId]=state=ReplayLightLesson(LearningHistory(learnerId));
            return state.Copy();
        }
        public bool LightLessonComplete(string learnerId) => LightLesson(learnerId).Complete
            || LearningHistory(learnerId).Any(r=>r.missionId==BoardAssessment.FacIntroMissionId && r.kind=="fac-lesson-completed");
        public void StartLightLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if (Active(learnerId) != null) throw new InvalidOperationException("End the active attempt first.");
            RequireBoardAccess(learnerId, BoardAssessment.FacIntroMissionId);
            var state=LightLesson(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"fac-lesson-started",missionId:BoardAssessment.FacIntroMissionId,contentVersion:BoardAssessment.FacIntroVersion));
            state.Started=true; lightLessons[learnerId]=state;
        }
        /// <summary>
        /// Starts the unfinished lighting introduction again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartLightLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=LightLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"fac-lesson-restarted",missionId:BoardAssessment.FacIntroMissionId,contentVersion:BoardAssessment.FacIntroVersion));
            lightLessons[learnerId]=new LightLessonProgress {Started=true}; return true;
        }
        public bool PracticeLightLesson(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=LightLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.FactoryLighting)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"fac-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.FacIntroMissionId,contentVersion:BoardAssessment.FacIntroVersion);
                if(state.Complete) AppendLearning(p,"fac-lesson-completed",missionId:BoardAssessment.FacIntroMissionId,contentVersion:BoardAssessment.FacIntroVersion);
            });
            lightLessons[learnerId]=state; return accepted;
        }
        /// <summary>The next factory part opens only after this one is passed (60+) or, for the introduction, completed.</summary>
        public bool FactoryCleared(string learnerId,string missionId) =>
            missionId==BoardAssessment.FacIntroMissionId ? LightLessonComplete(learnerId) : HasPassed(learnerId,missionId);

        static void ValidateLightLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.FacIntroMissionId || r.contentVersion!=BoardAssessment.FacIntroVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid factory introduction version.");
            if(r.kind=="fac-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue,BoardLayout.FactoryLighting) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid factory introduction observation.");
            } else if((r.kind!="fac-lesson-started" && r.kind!="fac-lesson-completed" && r.kind!="fac-lesson-restarted") || r.action!=default || !string.IsNullOrEmpty(r.outcome)
                || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid factory introduction milestone.");
        }
        static LightLessonProgress ReplayLightLesson(IEnumerable<LearningRecord> records)
        {
            var state=new LightLessonProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.FacIntroMissionId && r.contentVersion==BoardAssessment.FacIntroVersion).OrderBy(r=>r.sequence)) {
                ValidateLightLearning(r);
                if(r.kind=="fac-lesson-started") { if(state.Started) throw new InvalidDataException("Factory introduction was replaced."); state.Started=true; }
                else if(r.kind=="fac-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("Factory introduction was restarted out of order."); state=new LightLessonProgress {Started=true}; }
                else if(r.kind=="fac-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Factory introduction does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("Factory introduction completion requires the full observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Factory introduction lacks its completion observation.");
            return state;
        }

        /// <summary>Imported factory evidence must follow the same unlock order the game enforces.</summary>
        void PreviewFactoryLearning(ImportPreview preview,LearningRecord[] learning)
        {
            var lesson=ReplayLightLesson(learning);
            var attempts=preview.attempts.Values.ToArray();
            bool PassedBefore(string missionId,string utc) => attempts.Any(a=>a.missionId==missionId && a.IsValid && a.outcome==AttemptOutcome.Passed
                && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(utc));
            var started=learning.Where(r=>r.kind=="fac-lesson-started").OrderBy(r=>r.sequence).FirstOrDefault();
            if(started!=null && !PassedBefore(BoardAssessment.FloaterMissionId,started.utc))
                throw new InvalidDataException("The factory requires an earlier passed Floater.");
            var factory=attempts.Where(a=>BoardAssessment.IsFactoryScored(a.missionId)).ToArray();
            if(factory.Length>0 && !lesson.Complete && !learning.Any(r=>r.kind=="fac-lesson-completed")) throw new InvalidDataException("Factory missions require the lighting introduction.");
            var completion=learning.Where(r=>r.kind=="fac-lesson-completed").OrderBy(r=>r.sequence).FirstOrDefault();
            if(completion!=null && factory.Any(a=>DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(completion.utc)))
                throw new InvalidDataException("The solo lighting job cannot start before the introduction is completed.");
            foreach(var boss in factory.Where(a=>a.missionId==BoardAssessment.OverloadMissionId))
                if(!PassedBefore(BoardAssessment.FacSoloMissionId,boss.startedUtc))
                    throw new InvalidDataException("Lord Overload requires an earlier passed solo lighting job.");
        }
    }
}
