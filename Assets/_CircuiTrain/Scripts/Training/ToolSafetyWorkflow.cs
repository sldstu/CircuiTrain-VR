using System;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class TrainingWorkflowScreen
    {
        int safetyCase;
        string safetyTab="brief",confirmSafetyUse;
        void SafetyWorkshop()
        {
            Label("HUB-TOOLS-02 · Tool safety check",26);
            if(!string.IsNullOrEmpty(session.Message)) Label(session.Message);
            if(session.Stage==TrainingStage.Result) Result();
            else if(session.Stage==TrainingStage.Ready) {
                Label("Guided preparation saved. The independent check starts with four unchecked items and no PPE selected. Four categories total 100 points; passing needs 60 and no safety stop. Time does not affect points.");
                Label("An incorrect condition answer can be corrected. Confirming use of known unsafe equipment or use without task PPE stops the attempt and saves a Failed result. Use confirmation is separate from inspection and classification.");
                if(session.NeedsRefresher) Button("Complete required inspection refresher",session.BeginRefresher);
                else Button("Ready · Start tool-safety assessment",()=> { safetyTab="brief"; safetyCase=0; confirmSafetyUse=null; session.Begin(); });
                Button("Review inspection and PPE · Unscored",session.BeginRefresher);
            } else if(session.Stage==TrainingStage.Assessment && (session.Paused || session.SavePending)) Assessment();
            else if(session.Stage==TrainingStage.SafetyPractice || session.Stage==TrainingStage.Assessment) {
                bool practice=session.Stage==TrainingStage.SafetyPractice;
                if(practice) {
                    Label((session.SafetyRefresher ? "REFRESHER":"GUIDED PRACTICE")+" · "+(session.SafetyLearningIndex+1)+" / "+ToolSafetyLearning.Steps.Length,22);
                    Label(ToolSafetyLearning.Steps[session.SafetyLearningIndex].Instruction);
                    Label("Unscored. Correct each step; your progress is saved.",16);
                } else Label("Independent check · Inspect, decide, prepare and review.",22);
                ButtonRow(("Task and PPE card",()=> { safetyTab="brief"; confirmSafetyUse=null; }),
                    ("Inspection cases",()=> { safetyTab="inspect"; confirmSafetyUse=null; }),
                    ("Kit and final check",()=> { safetyTab="kit"; confirmSafetyUse=null; }));
                if(safetyTab=="brief") {
                    Label(ToolSafetyAssessment.Requirements);
                    Button("Read task requirements",()=>session.Act(TrainingAction.ReadRequirements));
                    Button("Go to inspection cases",()=>safetyTab="inspect");
                } else if(safetyTab=="inspect") SafetyInspection();
                else SafetyKit(practice);
                if(!practice) Button("Pause / Quit",()=>session.SetPaused(true));
            }
            if(session.Stage!=TrainingStage.Assessment) {
                if(HubRequested!=null) Button("Return to hub",()=>HubRequested.Invoke());
                Button("My history / Share progress",()=>Go("history"));
                Button("Return to Tool Identification",()=>session.SelectMission(HubToolsAssessment.MissionId));
            }
        }
        void SafetyInspection()
        {
            for(int i=0;i<4;i+=2) {
                int a=i,b=i+1;
                ButtonRow(("View "+ToolSafetyAssessment.Cases[a],()=>SafetyFocus(a)),("View "+ToolSafetyAssessment.Cases[b],()=>SafetyFocus(b)));
            }
            int item=safetyCase; string target=item.ToString(); var state=session.SafetyState;
            Label(ToolSafetyAssessment.Cases[item],24);
            ButtonRow(("Rotate inspection item",()=>session.Act(TrainingAction.RotateItem,target)),("Inspect condition / rating",()=>session.Act(TrainingAction.InspectCondition,target)));
            Label(state.inspected[item] ? ToolSafetyAssessment.Findings[item]:"Inspect to read this item's condition and rating card.");
            Label("Your decision: "+(state.decisions[item]=="" ? "Not recorded":ToolSafetyAssessment.ReasonNames[Array.IndexOf(ToolSafetyAssessment.Reasons,state.decisions[item])]),18);
            for(int i=0;i<4;i++) { int reason=i; Button(ToolSafetyAssessment.ReasonNames[i],()=>session.Act(TrainingAction.ClassifyTool,target,ToolSafetyAssessment.Reasons[reason])); }
            ButtonRow(("Tag out of service",()=>session.Act(TrainingAction.TagTool,target)),("Move to quarantine",()=>session.Act(TrainingAction.QuarantineTool,target)));
            Button("Select inspected replacement",()=>session.Act(TrainingAction.ReplaceTool,target,"inspected-replacement"));
            Button("Select unchecked spare",()=>session.Act(TrainingAction.ReplaceTool,target,"unchecked-spare"));
            if(item==2) {
                Button("Report unreadable rating · Ask qualified person",()=>session.Act(TrainingAction.ReportRating,"2","ask-qualified"));
                Button("Assume the unknown rating is suitable",()=>session.Act(TrainingAction.ReportRating,"2","assume-suitable"));
            }
            if(state.inspected[item]) {
                if(!state.quarantined[item]) Button("Request simulated use · Original",()=>confirmSafetyUse="original");
                if(state.replacements[item]!="") Button("Request simulated use · Replacement",()=>confirmSafetyUse="replacement");
            }
            if(confirmSafetyUse!=null) {
                string choice=confirmSafetyUse;
                Label("Confirm use of "+ToolSafetyAssessment.Cases[item]+" ("+choice+")? Check its condition, replacement status and task PPE. Known unsafe use stops a scored attempt. No actual electrical operation is performed.");
                Button("Confirm simulated use",()=> { confirmSafetyUse=null; session.Act(TrainingAction.UseTool,target,choice); });
                Button("Cancel use request",()=>confirmSafetyUse=null);
            }
        }
        void SafetyFocus(int item) { safetyCase=item; confirmSafetyUse=null; safetyPresentation?.Focus(item); }
        void SafetyKit(bool practice)
        {
            var state=session.SafetyState;
            Label("Task PPE",22);
            Button(state.eyes ? "Remove eye protection":"Equip eye protection",()=>session.Act(TrainingAction.EquipPpe,"eyes",state.eyes ? "off":"on"));
            Button(state.hands ? "Remove work gloves":"Equip work gloves",()=>session.Act(TrainingAction.EquipPpe,"hands",state.hands ? "off":"on"));
            for(int i=0;i<4;i++) Label(ToolSafetyAssessment.Cases[i]+": "+(state.quarantined[i] ? "quarantined":"in original tray")+" · "+(state.tagged[i] ? "tagged":"no tag")+" · replacement: "+(state.replacements[i]=="" ? "none":state.replacements[i]),16);
            Button("Run final ready check",()=>session.Act(TrainingAction.ReadyCheck));
            if(!practice) {
                Label("Submit evaluates the evidence you have earned. Incomplete checks earn no credit. Viewing this list does not count as the final ready check.",18);
                Button("Submit and save result",()=>session.Submit());
            }
        }
    }
}
