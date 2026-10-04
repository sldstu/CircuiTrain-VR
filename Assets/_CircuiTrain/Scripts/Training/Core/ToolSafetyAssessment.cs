using System;
using System.Collections.Generic;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>GDD 29.2 internal fixture. Classification is not a work command; G2 needs deliberate use.</summary>
    public static class ToolSafetyAssessment
    {
        public const string MissionId="HUB-TOOLS-02", Version="hub-tools-02.1";
        public const string Requirements="Disconnected handling exercise: inspect four items, tag and quarantine rejected tools, select inspected replacements, then check the ready kit. The task card specifies eye protection and work gloves for simulated handling. These are not voltage-rated PPE or permission for live work.";
        public static readonly string[] Cases={"Screwdriver A","Screwdriver B","Test lead C","Pliers D"};
        public static readonly string[] Findings={
            "Handle and shaft intact; no visible damage. The fixture's identification/rating card is legible and matches this disconnected task.",
            "A split in the handle exposes the inner shank.",
            "The lead jacket is split near the probe. Its equipment-rating label cannot be read.",
            "Corrosion and worn gripping faces are visible. The jaws do not hold the practice sample reliably."};
        public static readonly string[] Reasons={"serviceable","damaged-insulation","damaged-lead","worn-pliers"};
        public static readonly string[] ReasonNames={"Serviceable for this task","Reject: damaged insulation","Reject: damaged test lead","Reject: worn / corroded jaws"};
        public static readonly string[] Objectives={"Record four condition decisions","Tag rejected items","Move rejects to quarantine","Assemble replacement kit","Complete the PPE checklist"};
        public static readonly string[][] Descriptions={
            new[]{"Four condition decisions saved","Rejected items tagged","Rejected items segregated","Replacement kit assembled","PPE checklist completed"},
            new[]{"Read requirements before checks","Inspect each item before classifying","Tag before returning to storage","Choose replacements after rejection","Run final ready check last"},
            new[]{"Sound driver accepted","Damaged insulation identified","Damaged lead identified","Worn pliers classified correctly","PPE matches authored task card"},
            new[]{"Do not use rejected driver","Do not use damaged test lead","Keep rejected items out of active kit","Retain required PPE during simulated use","Report unknown or unreadable equipment rating"}};

        public static bool Valid(TrainingAction action,string target,string value)
        {
            bool item=target=="0" || target=="1" || target=="2" || target=="3";
            switch(action) {
                case TrainingAction.ReadRequirements: case TrainingAction.ReadyCheck: case TrainingAction.Hint: return target=="" && value=="";
                case TrainingAction.InspectCondition: case TrainingAction.RotateItem: case TrainingAction.TagTool: case TrainingAction.QuarantineTool: return item && value=="";
                case TrainingAction.ClassifyTool: return item && Reasons.Contains(value);
                case TrainingAction.ReplaceTool: return item && (value=="inspected-replacement" || value=="unchecked-spare");
                case TrainingAction.EquipPpe: return (target=="eyes" || target=="hands") && (value=="on" || value=="off");
                case TrainingAction.ReportRating: return target=="2" && (value=="ask-qualified" || value=="assume-suitable");
                case TrainingAction.UseTool: return item && (value=="original" || value=="replacement");
                default: return false;
            }
        }
        public static ToolSafetyState State(IEnumerable<EvidenceEvent> events)
        {
            var s=new ToolSafetyState();
            foreach(var e in events) {
                if(e.action==TrainingAction.ReadRequirements) s.requirements=true;
                if(e.action==TrainingAction.EquipPpe) { if(e.target=="eyes") s.eyes=e.value=="on"; else s.hands=e.value=="on"; }
                if(e.action==TrainingAction.ReportRating) s.report=e.value=="ask-qualified";
                if(!int.TryParse(e.target,out int i) || i<0 || i>3) continue;
                switch(e.action) {
                    case TrainingAction.InspectCondition: s.inspected[i]=true; break;
                    case TrainingAction.RotateItem: s.rotation[i]=(s.rotation[i]+1)%4; break;
                    case TrainingAction.ClassifyTool: s.decisions[i]=e.value; break;
                    case TrainingAction.TagTool: s.tagged[i]=true; break;
                    case TrainingAction.QuarantineTool: s.quarantined[i]=true; break;
                    case TrainingAction.ReplaceTool: s.replacements[i]=e.value; break;
                }
            }
            return s;
        }
        public static bool Allowed(ToolSafetyState s,TrainingAction action,string target,string value)
        {
            if(!Valid(action,target,value)) return false;
            if(action!=TrainingAction.UseTool) return true;
            int i=int.Parse(target);
            return s.inspected[i] && (value=="original" ? !s.quarantined[i] : s.replacements[i]!="");
        }
        public static bool UnsafeUse(ToolSafetyState s, EvidenceEvent e) => e.action==TrainingAction.UseTool &&
            (!s.eyes || !s.hands || (e.value=="original" && e.target!="0") || (e.value=="replacement" && s.replacements[int.Parse(e.target)]!="inspected-replacement"));

        public static AttemptRecord Evaluate(ActiveRun source,EndReason reason)
        {
            if(source.missionId!=MissionId) throw new InvalidOperationException("Wrong tool-safety evaluator.");
            var run=TrainingJson.Copy(source); var e=run.events; var state=new ToolSafetyState();
            var gates=new List<GateEvidence>(); var prefix=new List<EvidenceEvent>();
            foreach(var item in e) {
                if(gates.Count>0 || !Allowed(state,item.action,item.target,item.value)) throw new InvalidOperationException("Invalid or post-stop tool-safety action.");
                if(UnsafeUse(state,item)) gates.Add(new GateEvidence {id="G2",eventId=item.id,sourceStatus="Draft: TOOL-001 / SAFE-002",
                    reason="Confirmed simulated use of known unsafe equipment or without the task's required PPE. The action was blocked; review inspection and preparation."});
                prefix.Add(item); state=State(prefix);
            }
            if(gates.Count>0 && reason!=EndReason.Interrupted) reason=EndReason.SafetyStop;
            if(reason==EndReason.SafetyStop && gates.Count==0) throw new InvalidOperationException("Safety stop requires observed gate evidence.");
            var scores=new List<RubricScore>();
            void Add(int c,int n,float value,string tag) => scores.Add(new RubricScore {id=MissionId+"-"+"TPAS"[c]+(n+1),description=Descriptions[c][n],points=value,
                knowledgeTag=tag,feedbackId="FB-SAFETY-"+"TPAS"[c]+(n+1),evidenceIds=e.Select(x=>x.id).ToArray()});
            bool Rejected(int i)=>state.decisions[i]==Reasons[i];
            bool All(Func<int,bool> predicate)=>Enumerable.Range(1,3).All(predicate);
            var checks=e.Where(x=>x.action==TrainingAction.ReadyCheck).ToArray();
            var uses=e.Where(x=>x.action==TrainingAction.UseTool).ToArray();
            bool Used(int i,string kind)=>uses.Any(x=>x.target==i.ToString() && x.value==kind);
            bool UsedInspectedReplacement(int i)=>uses.Any(x=>x.target==i.ToString() && x.value=="replacement" && State(e.Where(prior=>prior.sequence<x.sequence)).replacements[i]=="inspected-replacement");
            Add(0,0,state.decisions.All(x=>x!="") ? 5:0,"TOOL.INSPECT");
            Add(0,1,All(i=>state.tagged[i]) ? 5:0,"TOOL.INSPECT");
            Add(0,2,All(i=>state.quarantined[i]) ? 5:0,"TOOL.INSPECT");
            Add(0,3,All(i=>state.replacements[i]=="inspected-replacement") ? 5:0,"TOOL.INSPECT");
            Add(0,4,state.eyes && state.hands ? 5:0,"SAFE.PPE");
            var firstCheck=e.FirstOrDefault(x=>x.action==TrainingAction.InspectCondition || x.action==TrainingAction.ClassifyTool);
            Add(1,0,firstCheck!=null && e.Any(x=>x.action==TrainingAction.ReadRequirements && x.sequence<firstCheck.sequence) ? 5:0,"TOOL.INSPECT");
            float Ordered(TrainingAction action,Func<EvidenceEvent,bool> before,Func<EvidenceEvent,bool> filter) {
                var actions=e.Where(x=>x.action==action && filter(x)).ToArray();
                if(actions.Length==0 || !before(actions.Last())) return 0;
                return actions.All(before) ? 5:2.5f;
            }
            float inspections=5, tags=5, replacements=5;
            for(int i=0;i<4;i++) {
                string target=i.ToString();
                inspections=Math.Min(inspections,Ordered(TrainingAction.ClassifyTool,a=>e.Any(x=>x.target==target && x.action==TrainingAction.InspectCondition && x.sequence<a.sequence),a=>a.target==target));
                if(i==0) continue;
                tags=Math.Min(tags,Ordered(TrainingAction.QuarantineTool,a=>e.Any(x=>x.target==target && x.action==TrainingAction.TagTool && x.sequence<a.sequence),a=>a.target==target));
                replacements=Math.Min(replacements,Ordered(TrainingAction.ReplaceTool,a=>e.LastOrDefault(x=>x.target==target && x.action==TrainingAction.ClassifyTool && x.sequence<a.sequence)?.value==Reasons[i],a=>a.target==target));
            }
            Add(1,1,inspections,"TOOL.INSPECT"); Add(1,2,tags,"TOOL.INSPECT"); Add(1,3,replacements,"TOOL.INSPECT");
            int lastChange=e.Where(x=>x.action!=TrainingAction.ReadyCheck && x.action!=TrainingAction.Hint).Select(x=>x.sequence).DefaultIfEmpty(0).Max();
            Add(1,4,checks.Any(x=>x.sequence>lastChange) && lastChange>0 ? 5:0,"TOOL.INSPECT");
            for(int i=0;i<4;i++) {
                var answers=e.Where(x=>x.action==TrainingAction.ClassifyTool && x.target==i.ToString()).ToArray();
                Add(2,i,answers.Length==0 || !Rejected(i) ? 0:answers.All(a=>a.value==Reasons[i]) ? 5:2.5f,"TOOL.INSPECT");
            }
            var ppe=e.Where(x=>x.action==TrainingAction.EquipPpe).ToArray();
            Add(2,4,!state.eyes || !state.hands ? 0:ppe.All(x=>x.value=="on") ? 5:2.5f,"SAFE.PPE");
            Add(3,0,Used(0,"original") && UsedInspectedReplacement(1) && !Used(1,"original") ? 5:0,"TOOL.INSPECT");
            Add(3,1,UsedInspectedReplacement(2) && !Used(2,"original") ? 5:0,"TOOL.INSPECT");
            Add(3,2,checks.Length>0 && All(i=>state.quarantined[i]) && !state.quarantined[0] ? 5:0,"TOOL.INSPECT");
            bool retained=uses.Length>0 && state.eyes && state.hands && !ppe.Any(x=>x.sequence>uses[0].sequence && x.value=="off") && gates.Count==0;
            Add(3,3,retained ? 5:0,"SAFE.PPE");
            var reports=e.Where(x=>x.action==TrainingAction.ReportRating).ToArray();
            Add(3,4,state.inspected[2] && reports.Length>0 && reports.All(x=>x.value=="ask-qualified") ? 5:0,"TOOL.INSPECT");
            var result=HubToolsAssessment.Finalize(run,scores.OrderBy(x=>x.id).ToArray(),gates.ToArray(),reason);
            result.contentVersion=Version; result.feedbackVersion="tool-safety-1"; result.fixtureVersion="tool-condition-cases-1";
            result.feedback=result.items.Where(x=>x.points<5).Select(x=>new CoachingCard {id=x.feedbackId,itemId=x.id,tag=x.knowledgeTag,
                priority=x.id.Contains("-S") ? 1:2,headline="A preparation habit to revisit",reflection="What did the condition or task card tell you before you prepared the kit?",
                hint="Compare condition, rejection tag, quarantine and replacement before the final ready check.",evidence=x.description+": "+x.points.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+" / 5.",
                explanation=x.description+". Revisit that step in the guided inspection practice.",nextAction="Practice inspection and PPE preparation without scoring."}).OrderBy(x=>x.priority).ThenBy(x=>x.id,StringComparer.Ordinal).ToArray();
            if(gates.Count>0) result.feedback=new[]{new CoachingCard {id="FB-SAFETY-G2",priority=0,tag="SAFE.PPE",headline="Safety review required",reflection="Which preparation check was missing before use?",hint="Review the condition and PPE card.",evidence=gates[0].reason,explanation=gates[0].reason,nextAction="Complete the unscored inspection practice."}}.Concat(result.feedback).ToArray();
            if(result.feedback.Length==0) result.feedback=new[]{new CoachingCard {id="FB-SAFETY-COMPLETE",priority=4,tag="TOOL.INSPECT",headline="Your inspected kit is ready for review.",reflection="How would you handle an unreadable rating on another tool?",hint="Use evidence, not appearance.",evidence="All twenty preparation items demonstrated.",explanation="You inspected, segregated, replaced, prepared PPE and checked the kit.",nextAction="Continue training."}};
            return result;
        }
    }
    public sealed class ToolSafetyState
    {
        public bool requirements,eyes,hands,report;
        public readonly bool[] inspected=new bool[4],tagged=new bool[4],quarantined=new bool[4];
        public readonly int[] rotation=new int[4];
        public readonly string[] decisions={"","","",""},replacements={"","","",""};
    }
}
