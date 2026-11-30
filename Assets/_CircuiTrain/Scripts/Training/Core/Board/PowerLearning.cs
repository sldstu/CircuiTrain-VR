using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5 progress: the recorded panel introduction and the power plant's unlocks. Location 5
    /// opens once Lord Overload is passed; the solo job opens after the introduction, and Archibald the Arc
    /// after the solo job is passed (60 HP or more).
    /// </summary>
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,PanelLessonProgress> panelLessons=new Dictionary<string,PanelLessonProgress>();

        public bool LocationFourCleared(string learnerId) => HasPassed(learnerId,BoardAssessment.OverloadMissionId);
        /// <summary>The whole campaign: Archibald the Arc, the last boss, is passed.</summary>
        public bool CampaignCleared(string learnerId) => HasPassed(learnerId,BoardAssessment.ArchibaldMissionId);
        public PanelLessonProgress PanelLesson(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!panelLessons.TryGetValue(learnerId,out var state)) panelLessons[learnerId]=state=ReplayPanelLesson(LearningHistory(learnerId));
            return state.Copy();
        }
        public bool PanelLessonComplete(string learnerId) => PanelLesson(learnerId).Complete
            || LearningHistory(learnerId).Any(r=>r.missionId==BoardAssessment.PwrIntroMissionId && r.kind=="pwr-lesson-completed");
        public void StartPanelLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if (Active(learnerId) != null) throw new InvalidOperationException("End the active attempt first.");
            RequireBoardAccess(learnerId, BoardAssessment.PwrIntroMissionId);
            var state=PanelLesson(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"pwr-lesson-started",missionId:BoardAssessment.PwrIntroMissionId,contentVersion:BoardAssessment.PwrIntroVersion));
            state.Started=true; panelLessons[learnerId]=state;
        }
        /// <summary>
        /// Starts the unfinished panel introduction again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartPanelLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=PanelLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"pwr-lesson-restarted",missionId:BoardAssessment.PwrIntroMissionId,contentVersion:BoardAssessment.PwrIntroVersion));
            panelLessons[learnerId]=new PanelLessonProgress {Started=true}; return true;
        }
        public bool PracticePanelLesson(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=PanelLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.PowerPanel)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"pwr-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.PwrIntroMissionId,contentVersion:BoardAssessment.PwrIntroVersion);
                if(state.Complete) AppendLearning(p,"pwr-lesson-completed",missionId:BoardAssessment.PwrIntroMissionId,contentVersion:BoardAssessment.PwrIntroVersion);
            });
            panelLessons[learnerId]=state; return accepted;
        }
        /// <summary>The next power plant part opens only after this one is passed (60+) or, for the introduction, completed.</summary>
        public bool PowerCleared(string learnerId,string missionId) =>
            missionId==BoardAssessment.PwrIntroMissionId ? PanelLessonComplete(learnerId) : HasPassed(learnerId,missionId);

        static void ValidatePanelLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.PwrIntroMissionId || r.contentVersion!=BoardAssessment.PwrIntroVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid power plant introduction version.");
            if(r.kind=="pwr-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue,BoardLayout.PowerPanel) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid power plant introduction observation.");
            } else if((r.kind!="pwr-lesson-started" && r.kind!="pwr-lesson-completed" && r.kind!="pwr-lesson-restarted") || r.action!=default || !string.IsNullOrEmpty(r.outcome)
                || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid power plant introduction milestone.");
        }
        static PanelLessonProgress ReplayPanelLesson(IEnumerable<LearningRecord> records)
        {
            var state=new PanelLessonProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.PwrIntroMissionId && r.contentVersion==BoardAssessment.PwrIntroVersion).OrderBy(r=>r.sequence)) {
                ValidatePanelLearning(r);
                if(r.kind=="pwr-lesson-started") { if(state.Started) throw new InvalidDataException("Power plant introduction was replaced."); state.Started=true; }
                else if(r.kind=="pwr-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("Power plant introduction was restarted out of order."); state=new PanelLessonProgress {Started=true}; }
                else if(r.kind=="pwr-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Power plant introduction does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("Power plant introduction completion requires the full observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Power plant introduction lacks its completion observation.");
            return state;
        }

        /// <summary>Imported power plant evidence must follow the same unlock order the game enforces.</summary>
        void PreviewPowerLearning(ImportPreview preview,LearningRecord[] learning)
        {
            var lesson=ReplayPanelLesson(learning);
            var attempts=preview.attempts.Values.ToArray();
            bool PassedBefore(string missionId,string utc) => attempts.Any(a=>a.missionId==missionId && a.IsValid && a.outcome==AttemptOutcome.Passed
                && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(utc));
            var started=learning.Where(r=>r.kind=="pwr-lesson-started").OrderBy(r=>r.sequence).FirstOrDefault();
            if(started!=null && !PassedBefore(BoardAssessment.OverloadMissionId,started.utc))
                throw new InvalidDataException("The power plant requires an earlier passed Lord Overload.");
            var power=attempts.Where(a=>BoardAssessment.IsPowerScored(a.missionId)).ToArray();
            if(power.Length>0 && !lesson.Complete && !learning.Any(r=>r.kind=="pwr-lesson-completed")) throw new InvalidDataException("Power plant missions require the panel introduction.");
            var completion=learning.Where(r=>r.kind=="pwr-lesson-completed").OrderBy(r=>r.sequence).FirstOrDefault();
            if(completion!=null && power.Any(a=>DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(completion.utc)))
                throw new InvalidDataException("The solo panel job cannot start before the introduction is completed.");
            foreach(var boss in power.Where(a=>a.missionId==BoardAssessment.ArchibaldMissionId))
                if(!PassedBefore(BoardAssessment.PwrSoloMissionId,boss.startedUtc))
                    throw new InvalidDataException("Archibald the Arc requires an earlier passed solo panel job.");
        }
    }
}
