using System;
using System.Collections.Generic;
using System.Linq;

namespace CircuiTrain.Training
{
    public static class ToolSafetyLearning
    {
        public static readonly WorkshopRehearsal.Step[] Steps=Build();
        static WorkshopRehearsal.Step[] Build()
        {
            var steps=new List<WorkshopRehearsal.Step>();
            void Add(string id,string text,TrainingAction action,string target="",string value="") => steps.Add(new WorkshopRehearsal.Step(id,text,action,target,value));
            Add("requirements","Basahin muna ang task at PPE card. This is a disconnected handling exercise, not installation or live testing.",TrainingAction.ReadRequirements);
            for(int i=0;i<4;i++) {
                string target=i.ToString(), name=ToolSafetyAssessment.Cases[i];
                Add("rotate-"+i,"SEE: Select "+name+" and rotate the inspection view. Inspect all sides; a familiar tool name does not establish its condition.",TrainingAction.RotateItem,target);
                Add("inspect-"+i,"LEARN: Inspect "+name+" and read its condition/rating card. "+ToolSafetyAssessment.Findings[i],TrainingAction.InspectCondition,target);
                Add("classify-"+i,"DO / PROVE: Record a decision for "+name+". "+ToolSafetyAssessment.Findings[i],TrainingAction.ClassifyTool,target,ToolSafetyAssessment.Reasons[i]);
                if(i==0) continue;
                Add("tag-"+i,"Mark "+name+" out of service. A rejection decision alone does not prevent somebody from using it.",TrainingAction.TagTool,target);
                Add("quarantine-"+i,"Move the tagged "+name+" into the quarantine tray. Keep it separate from the active kit.",TrainingAction.QuarantineTool,target);
                Add("replace-"+i,"Choose the supplied inspected replacement for "+name+". An unchecked spare is not a verified replacement.",TrainingAction.ReplaceTool,target,"inspected-replacement");
            }
            Add("rating","Test lead C has an unreadable equipment-rating label. Report the missing information to the instructor or authorized qualified person; do not guess suitability.",TrainingAction.ReportRating,"2","ask-qualified");
            Add("ppe-eyes","The internal task card specifies eye protection for this disconnected handling exercise. Equip it. This does not authorize live work.",TrainingAction.EquipPpe,"eyes","on");
            Add("ppe-hands","Equip the work gloves listed on the task card. These represent handling PPE, not electrically rated gloves.",TrainingAction.EquipPpe,"hands","on");
            for(int i=0;i<4;i++) Add("use-"+i,"Practice the two-step use confirmation for "+ToolSafetyAssessment.Cases[i]+". Use the sound original A or the inspected replacement for B/C/D, with task PPE retained. No electrical operation occurs.",TrainingAction.UseTool,i.ToString(),i==0 ? "original":"replacement");
            Add("ready","Review the final kit after replacements and PPE. Rejected originals stay quarantined. Submit only after this ready check; practice itself creates no score.",TrainingAction.ReadyCheck);
            return steps.ToArray();
        }
    }
    public sealed partial class TrainingRepository
    {
        public bool HasPassed(string learnerId,string missionId) => History(learnerId).Any(a=>a.missionId==missionId && a.IsValid && a.outcome==AttemptOutcome.Passed);
        public bool SafetyRefresherInProgress(string learnerId)
        {
            var last=LearningHistory(learnerId).LastOrDefault(r=>r.missionId==ToolSafetyAssessment.MissionId && (r.kind=="safety-refresher-start" || r.kind=="safety-refresher-completed"));
            return last?.kind=="safety-refresher-start";
        }
        public int SafetyLearningStep(string learnerId,bool refresher=false)
        {
            var records=LearningHistory(learnerId).Where(r=>r.missionId==ToolSafetyAssessment.MissionId && r.contentVersion==ToolSafetyAssessment.Version);
            int step=0;
            foreach(var r in records) {
                if(refresher && r.kind=="safety-refresher-start") step=0;
                if(r.kind==(refresher ? "safety-refresher-action":"safety-teaching-action") && r.outcome=="correct" && step<ToolSafetyLearning.Steps.Length && r.target==ToolSafetyLearning.Steps[step].Id) step++;
            }
            return step;
        }
        public void StartSafetyRefresher(string learnerId)
        {
            if(Active(learnerId)!=null || !HasPassed(learnerId,HubToolsAssessment.MissionId)) throw new InvalidOperationException("Finish the current attempt and prerequisite first.");
            db.RunInTransaction(()=>AppendLearning(RequiredProfile(learnerId),"safety-refresher-start",missionId:ToolSafetyAssessment.MissionId));
        }
        public bool SafetyPractice(string learnerId,TrainingAction action,string target,string value,bool refresher=false)
        {
            if(Active(learnerId)!=null || !HasPassed(learnerId,HubToolsAssessment.MissionId)) throw new InvalidOperationException("Complete the first mission before tool-safety practice.");
            if(refresher && !SafetyRefresherInProgress(learnerId)) throw new InvalidOperationException("Start the refresher before recording practice.");
            if(!ToolSafetyAssessment.Valid(action,target,value)) return false;
            int index=SafetyLearningStep(learnerId,refresher);
            if(index>=ToolSafetyLearning.Steps.Length) return false;
            var step=ToolSafetyLearning.Steps[index]; bool correct=step.Matches(action,target,value); var p=RequiredProfile(learnerId);
            db.RunInTransaction(()=> {
                AppendLearning(p,refresher ? "safety-refresher-action":"safety-teaching-action",step.Id,correct ? "correct":"retry",action:action,actionTarget:target,actionValue:value,missionId:ToolSafetyAssessment.MissionId);
                if(correct && index==ToolSafetyLearning.Steps.Length-1) {
                    AppendLearning(p,refresher ? "safety-refresher-completed":"safety-teaching-completed",missionId:ToolSafetyAssessment.MissionId);
                    if(refresher) {
                        // Historical menu practice cannot grant permission for the new lamp task.
                        db.Execute("INSERT OR REPLACE INTO RefresherGrants VALUES(?,?)",learnerId+":"+ToolSafetyAssessment.MissionId,DateTime.UtcNow.ToString("O"));
                        AppendLearning(p,"retry-granted",missionId:ToolSafetyAssessment.MissionId);
                    }
                }
            });
            return correct;
        }
    }
}
