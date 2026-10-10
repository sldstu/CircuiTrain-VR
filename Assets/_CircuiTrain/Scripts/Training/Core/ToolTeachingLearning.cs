using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,ToolTeachingProgress> toolTeaching = new Dictionary<string,ToolTeachingProgress>();
        public ToolTeachingProgress CurrentToolTeaching(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!toolTeaching.TryGetValue(learnerId,out var progress)) {
                progress=ReplayToolTeaching(LearningHistory(learnerId)); toolTeaching.Add(learnerId,progress);
            }
            return progress.Copy();
        }
        public bool HasCurrentToolTeaching(string learnerId) => CurrentToolTeaching(learnerId).Complete;
        void RequireManualLocationTools(string learnerId)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(!progress.Complete || progress.ManualPrepared) return;
            db.RunInTransaction(()=>AppendLearning(RequiredProfile(learnerId),"hands-on-reset"));
            toolTeaching[learnerId]=new ToolTeachingProgress();
        }
        public void LogHandsOnDemonstration(string learnerId)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(progress.Complete) throw new InvalidOperationException("No teaching lesson is active.");
            var p=RequiredProfile(learnerId);
            if(!p.orientationComplete || Active(learnerId)!=null) throw new InvalidOperationException("Complete orientation before tool practice.");
            db.RunInTransaction(()=>AppendLearning(p,"hands-on-demonstration",HubToolsAssessment.ToolIds[progress.Lesson]));
            progress.Demonstrated=true; toolTeaching[learnerId]=progress;
        }
        public bool SelectPracticeTool(string learnerId,int tool)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(progress.Complete || !progress.Demonstrated || tool<0 || tool>3 || Active(learnerId)!=null) return false;
            bool accepted=progress.Practice.Select(tool);
            db.RunInTransaction(()=>AppendLearning(RequiredProfile(learnerId),"hands-on-selection",HubToolsAssessment.ToolIds[progress.Lesson],accepted ? "correct":"retry",actionTarget:HubToolsAssessment.ToolIds[tool]));
            toolTeaching[learnerId]=progress; return accepted;
        }
        public bool PracticeToolInput(string learnerId,ToolPracticeAction action,float amount=0)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(progress.Complete || !progress.Demonstrated || !ToolUsePractice.ValidInput(action,amount) || Active(learnerId)!=null) return false;
            bool accepted=progress.Practice.Apply(action,amount);
            if(accepted && action==ToolPracticeAction.Use) progress.SimpleUse=true;
            if(accepted && action==ToolPracticeAction.BeginControl) progress.ManualUse=true;
            db.RunInTransaction(()=>AppendLearning(RequiredProfile(learnerId),"hands-on-input",HubToolsAssessment.ToolIds[progress.Lesson],accepted ? "correct":"retry",actionTarget:action.ToString(),actionValue:amount.ToString("R",CultureInfo.InvariantCulture)));
            toolTeaching[learnerId]=progress; return accepted;
        }
        public bool AdvanceToolLesson(string learnerId)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(progress.Complete || !progress.Demonstrated || !progress.Practice.Completed || Active(learnerId)!=null) return false;
            var p=RequiredProfile(learnerId);
            db.RunInTransaction(()=> {
                AppendLearning(p,"hands-on-next",HubToolsAssessment.ToolIds[progress.Lesson]);
                p.teachingIndex=Math.Max(p.teachingIndex,progress.Lesson+1);
                if(progress.Lesson==3) {
                    AppendLearning(p,"hands-on-completed");
                    if(!p.teachingComplete) { p.teachingComplete=true; AppendLearning(p,"teaching-completed"); }
                }
                SaveProfile(p);
            });
            progress.ManualLessons[progress.Lesson]=progress.Practice.Controlled;
            progress.Lesson++; progress.Demonstrated=false;
            progress.Practice=progress.Complete ? null : new ToolUsePractice(progress.Lesson,true);
            toolTeaching[learnerId]=progress; return true;
        }
        static bool IsHandsOn(LearningRecord record) => record.kind!=null && record.kind.StartsWith("hands-on-",StringComparison.Ordinal);
        static ToolTeachingProgress ReplayToolTeaching(IEnumerable<LearningRecord> records)
        {
            var progress=new ToolTeachingProgress(); bool completionSeen=false;
            foreach(var r in records.Where(IsHandsOn).OrderBy(r=>r.sequence)) {
                if(!ToolUsePractice.SupportedVersion(r.contentVersion)) throw new InvalidDataException("Unsupported hands-on lesson version.");
                if(r.kind=="hands-on-reset") {
                    if(!progress.Complete || !completionSeen || progress.ManualPrepared || r.contentVersion!=ToolUsePractice.Version)
                        throw new InvalidDataException("Manual tool upgrade requires a completed older course.");
                    progress=new ToolTeachingProgress(); completionSeen=false; continue;
                }
                if(r.kind=="hands-on-completed") {
                    if(!progress.Complete || completionSeen) throw new InvalidDataException("Hands-on completion lacks four completed tools.");
                    completionSeen=true; continue;
                }
                if(progress.Complete || r.target!=HubToolsAssessment.ToolIds[progress.Lesson]) throw new InvalidDataException("Hands-on lesson is out of order.");
                if(r.kind=="hands-on-demonstration") { progress.Demonstrated=true; continue; }
                if(!progress.Demonstrated) throw new InvalidDataException("Hands-on practice lacks its demonstration.");
                if(r.kind=="hands-on-next") {
                    if(!progress.Practice.Completed) throw new InvalidDataException("Hands-on lesson advanced before tool use and release.");
                    progress.ManualLessons[progress.Lesson]=r.contentVersion==ToolUsePractice.Version && progress.Practice.Controlled;
                    progress.Lesson++; progress.Demonstrated=false; progress.Practice=progress.Complete ? null:new ToolUsePractice(progress.Lesson,true); continue;
                }
                bool accepted;
                if(r.kind=="hands-on-selection") accepted=progress.Practice.Select(Array.IndexOf(HubToolsAssessment.ToolIds,r.actionTarget));
                else {
                    if(!Enum.TryParse(r.actionTarget,out ToolPracticeAction action) || !ToolUsePractice.ActionInVersion(r.contentVersion,action) || !float.TryParse(r.actionValue,NumberStyles.Float,CultureInfo.InvariantCulture,out var amount)) throw new InvalidDataException("Invalid hands-on input.");
                    accepted=progress.Practice.Apply(action,amount);
                    if(accepted && action==ToolPracticeAction.Use) progress.SimpleUse=true;
                    if(accepted && action==ToolPracticeAction.BeginControl) progress.ManualUse=true;
                }
                if(r.outcome!=(accepted ? "correct":"retry")) throw new InvalidDataException("Hands-on outcome does not match recorded input.");
            }
            if(progress.Complete && !completionSeen) throw new InvalidDataException("Hands-on completion is incomplete.");
            return progress;
        }
        static void ValidateHandsOnRecord(LearningRecord r)
        {
            if(!ToolUsePractice.SupportedVersion(r.contentVersion) || !string.IsNullOrEmpty(r.attemptId) || r.action!=default) throw new InvalidDataException("Invalid hands-on version or assessment reference.");
            bool milestone=r.kind=="hands-on-demonstration" || r.kind=="hands-on-next" || r.kind=="hands-on-completed" || r.kind=="hands-on-reset";
            if(r.kind=="hands-on-completed" || r.kind=="hands-on-reset" ? !string.IsNullOrEmpty(r.target) : !HubToolsAssessment.ToolIds.Contains(r.target)) throw new InvalidDataException("Invalid hands-on tool.");
            if(milestone) {
                if(!string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)) throw new InvalidDataException("Invalid hands-on milestone.");
            } else {
                if(r.outcome!="correct" && r.outcome!="retry") throw new InvalidDataException("Invalid hands-on outcome.");
                if(r.kind=="hands-on-selection") {
                    if(!HubToolsAssessment.ToolIds.Contains(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)) throw new InvalidDataException("Invalid hands-on selection.");
                } else if(r.kind!="hands-on-input" || !Enum.TryParse(r.actionTarget,out ToolPracticeAction action) || !ToolUsePractice.ActionInVersion(r.contentVersion,action) || !float.TryParse(r.actionValue,NumberStyles.Float,CultureInfo.InvariantCulture,out var amount) || !ToolUsePractice.ValidInput(action,amount)) throw new InvalidDataException("Invalid hands-on action.");
            }
        }
    }
}
