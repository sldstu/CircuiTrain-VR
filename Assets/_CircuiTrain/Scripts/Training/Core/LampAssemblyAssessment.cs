using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>Replayable isolated battery trainer. Validated tool actions and an explicit switch action advance it.</summary>
    public sealed class LampAssemblyState
    {
        public int Step { get; private set; }
        public int Tool => ReadyToPower ? 1 : LampAssemblyAssessment.Tools[Step];
        public ToolUsePractice Practice { get; private set; } = new ToolUsePractice(3);
        public bool ReadyToPower => Step==LampAssemblyAssessment.Tools.Length;
        public bool Lit { get; private set; }
        public bool Started { get; internal set; }
        public int WrongSelections { get; private set; }
        public int PrematurePower { get; private set; }
        readonly int[] operationErrors=new int[LampAssemblyAssessment.Tools.Length];
        readonly bool[] controlledOperations=new bool[LampAssemblyAssessment.Tools.Length];
        internal int Errors(int step) => operationErrors[step];
        internal bool ControlledOperation(int step) => controlledOperations[step];
        internal bool HasControlledOperations => controlledOperations.Any(c=>c);
        public string Cue => Lit ? "The bulb works." : ReadyToPower ? "Switch the battery trainer on." : LampAssemblyAssessment.Instructions[Step];
        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!LampAssemblyAssessment.Valid(action,target,value) || Lit) return false;
            if(action==TrainingAction.LampPower) {
                if(value=="off") return true;
                if(!ReadyToPower) { PrematurePower++; return false; }
                Lit=true; return true;
            }
            if(ReadyToPower) return false;
            if(action==TrainingAction.LampCancel) { Practice.Cancel(); return true; }
            if(action==TrainingAction.LampSelectTool) {
                int chosen=Array.IndexOf(HubToolsAssessment.ToolIds,target);
                if(chosen!=Tool) { WrongSelections++; return false; }
                return Practice.Select(chosen);
            }
            var input=(ToolPracticeAction)Enum.Parse(typeof(ToolPracticeAction),target);
            int operation=Step,phase=Practice.Phase;
            bool accepted=Practice.Apply(input,float.Parse(value,CultureInfo.InvariantCulture));
            if(accepted && input==ToolPracticeAction.BeginControl) controlledOperations[operation]=true;
            // Pointer movement is preview; deliberate engage/use/release attempts retain corrections.
            if(input!=ToolPracticeAction.AimX && input!=ToolPracticeAction.AimY
                && (!accepted || (input==ToolPracticeAction.Release || input==ToolPracticeAction.GripRelease) && !Practice.Completed && !(Tool==1 && Practice.Phase>phase))) operationErrors[operation]++;
            if(Practice.Completed) { Step++; Practice=ReadyToPower ? null : new ToolUsePractice(Tool); }
            return accepted;
        }
        public LampAssemblyState Copy()
        {
            var copy=new LampAssemblyState {Step=Step,Practice=Practice?.Copy(),Lit=Lit,Started=Started,WrongSelections=WrongSelections,PrematurePower=PrematurePower};
            Array.Copy(operationErrors,copy.operationErrors,operationErrors.Length);
            Array.Copy(controlledOperations,copy.controlledOperations,controlledOperations.Length); return copy;
        }
        internal LampAssemblyState Recheck()
        {
            var copy=Copy(); copy.Step=Math.Min(copy.Step,6); copy.Lit=false;
            copy.Practice=new ToolUsePractice(LampAssemblyAssessment.Tools[copy.Step]); return copy;
        }
        // The lesson fixture is already assembled; only new meter input is observed, never scored as assembly work.
        internal static LampAssemblyState PreassembledMeterPractice() => new LampAssemblyState { Step=6,Practice=new ToolUsePractice(1) };
    }

    public static class LampAssemblyAssessment
    {
        public const string MissionId="HUB-TOOLS-02", Version="hub-lamp-02.1", RubricVersion="gdd-0.8.3";
        public const string SimpleRubricVersion="gdd-0.8.4";
        public const string ControlledRubricVersion="gdd-0.8.5";
        public const string FixtureVersion="isolated-battery-lamp-1", FeedbackVersion="lamp-coaching-1";
        public static readonly int[] Tools={3,2,0,3,2,0,1};
        public static readonly string[] Instructions={
            "Strip the first wire end.", "Use the pliers to seat the first wire.", "Tighten the first terminal.",
            "Strip the second wire end.", "Use the pliers to seat the second wire.", "Tighten the second terminal.",
            "Check both marked contacts with the meter."};
        public static readonly string[][] Descriptions={
            new[]{"Strip both wire ends", "Position both wires with pliers", "Tighten both terminals", "Check both meter contacts", "Light the completed trainer bulb"},
            new[]{"Complete the first wire before the second", "Select the required tools before using them", "Release each completed operation", "Check the circuit before switching on", "Switch on only after assembly"},
            new[]{"Align, grip and pull the stripper", "Grip and position the wires accurately", "Align and turn the screwdriver", "Hold each meter contact separately", "Choose tools appropriate to each operation"},
            new[]{"Work on the first wire with battery output off", "Work on the second wire with battery output off", "Check the circuit with battery output off", "Avoid premature power requests", "Complete and verify the circuit before power"}};
        static readonly string[][] SimpleDescriptions={
            Descriptions[0],
            new[]{"Complete the first wire before the second", "Select the required tools before using them", "Finish each targeted tool action", "Check the circuit before switching on", "Switch on only after assembly"},
            new[]{"Use the stripper at the marked bands", "Use the pliers at the terminal guides", "Use the screwdriver at the screws", "Use the meter at both contacts separately", "Choose tools appropriate to each operation"},
            Descriptions[3]};
        static readonly string[][] ControlledDescriptions={
            Descriptions[0],
            new[]{"Complete the first wire before the second", "Select the required tools before using them", "Finish each tool's observed control sequence", "Check the circuit before switching on", "Switch on only after assembly"},
            new[]{"Grip, pull, lock and release the stripper", "Hold the pliers while moving, lock the wire, then release", "Lock the screwdriver and turn clockwise", "Attach both meter clips and activate the meter", "Choose tools appropriate to each operation"},
            Descriptions[3]};
        public static bool Valid(TrainingAction action,string target,string value)
        {
            switch(action) {
                case TrainingAction.LampSelectTool: return HubToolsAssessment.ToolIds.Contains(target) && value=="";
                case TrainingAction.LampInput:
                    return Enum.TryParse(target,out ToolPracticeAction input) && Enum.IsDefined(typeof(ToolPracticeAction),input)
                        && target==input.ToString() && float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float amount)
                        && ToolUsePractice.ValidInput(input,amount);
                case TrainingAction.LampPower: return target=="switch" && (value=="on" || value=="off");
                case TrainingAction.LampCancel: return target=="" && value=="";
                default: return false;
            }
        }
        public static LampAssemblyState State(IEnumerable<EvidenceEvent> events)
        {
            var state=new LampAssemblyState();
            foreach(var e in events) {
                if(e==null || !Valid(e.action,e.target,e.value) || state.Lit) throw new InvalidOperationException("Invalid or post-completion lamp trainer evidence.");
                state.Apply(e.action,e.target,e.value);
            }
            return state;
        }
        public static AttemptRecord Evaluate(ActiveRun source,EndReason reason)
        {
            if(source.missionId!=MissionId || source.contentVersion!=Version) throw new InvalidOperationException("Wrong lamp trainer evaluator.");
            if(reason==EndReason.SafetyStop) throw new InvalidOperationException("The isolated trainer blocks incomplete power requests; no safety stop was observed.");
            var run=TrainingJson.Copy(source); var s=State(run.events); var items=new List<RubricScore>();
            bool simple=run.events.Any(e=>e.action==TrainingAction.LampInput && e.target==ToolPracticeAction.Use.ToString());
            bool controlled=s.HasControlledOperations;
            var descriptions=controlled ? ControlledDescriptions.Select(row=>row.ToArray()).ToArray() : simple ? SimpleDescriptions:Descriptions;
            // A resumed attempt may contain historical actions. Its rubric describes only what was observed.
            if(controlled) {
                int[][] operations={new[]{0,3},new[]{1,4},new[]{2,5},new[]{6}};
                for(int i=0;i<operations.Length;i++) if(!operations[i].All(s.ControlledOperation)) descriptions[2][i]=Descriptions[0][i];
            }
            bool Done(int step)=>s.Step>step;
            float Accuracy(int first,int second)=>!Done(second) ? 0:s.Errors(first)+s.Errors(second)==0 ? 5:2.5f;
            void Add(int category,int item,float points,string tag) => items.Add(new RubricScore {
                id=MissionId+"-"+"TPAS"[category]+(item+1), description=descriptions[category][item], points=points,
                knowledgeTag=tag, feedbackId="FB-LAMP-"+"TPAS"[category]+(item+1), evidenceIds=run.events.Select(e=>e.id).ToArray() });
            Add(0,0,Done(3) ? 5:0,"TOOL.USE"); Add(0,1,Done(4) ? 5:0,"TOOL.USE"); Add(0,2,Done(5) ? 5:0,"TOOL.USE");
            Add(0,3,Done(6) ? 5:0,"TEST.CONTINUITY"); Add(0,4,s.Lit ? 5:0,"CIRCUIT.COMPLETE");
            Add(1,0,Done(5) ? 5:0,"TOOL.USE");
            Add(1,1,s.ReadyToPower ? 5:0,"TOOL.SELECT");
            Add(1,2,s.ReadyToPower ? 5:0,"TOOL.USE");
            Add(1,3,s.Lit ? 5:0,"TEST.CONTINUITY"); Add(1,4,!s.Lit ? 0:s.PrematurePower==0 ? 5:2.5f,"SAFE.ISOLATION");
            Add(2,0,Accuracy(0,3),"TOOL.USE"); Add(2,1,Accuracy(1,4),"TOOL.USE"); Add(2,2,Accuracy(2,5),"TOOL.USE");
            Add(2,3,!Done(6) ? 0:s.Errors(6)==0 ? 5:2.5f,"TEST.CONTINUITY"); Add(2,4,!s.ReadyToPower ? 0:s.WrongSelections==0 ? 5:2.5f,"TOOL.SELECT");
            Add(3,0,Done(2) ? 5:0,"SAFE.ISOLATION"); Add(3,1,Done(5) ? 5:0,"SAFE.ISOLATION");
            Add(3,2,Done(6) ? 5:0,"SAFE.ISOLATION"); Add(3,3,s.Lit && s.PrematurePower==0 ? 5:0,"SAFE.ISOLATION");
            Add(3,4,s.Lit ? 5:0,"SAFE.ISOLATION");
            var gates=s.Lit || reason==EndReason.Interrupted ? Array.Empty<GateEvidence>() : new[]{new GateEvidence {
                id="TRAINER-INCOMPLETE",eventId="",sourceStatus="Internal simulation completion requirement",
                reason="Complete both wire connections, check both contacts and explicitly switch on the isolated trainer." }};
            var result=HubToolsAssessment.Finalize(run,items.OrderBy(i=>i.id).ToArray(),gates,reason);
            result.contentVersion=Version; result.rubricVersion=controlled ? ControlledRubricVersion : simple ? SimpleRubricVersion:RubricVersion; result.fixtureVersion=FixtureVersion; result.feedbackVersion=FeedbackVersion;
            result.feedback=result.items.Where(i=>i.points<5).Select(i=>new CoachingCard {
                id=i.feedbackId,itemId=i.id,tag=i.knowledgeTag,priority=i.id.Contains("-S") ? 1:2,
                headline="Try this action again",reflection="",hint=i.description,explanation=i.description,
                evidence=i.description+": "+i.points.ToString("0.#",CultureInfo.InvariantCulture)+" / 5.",nextAction="Build the bulb circuit again." }).OrderBy(c=>c.priority).ThenBy(c=>c.id,StringComparer.Ordinal).ToArray();
            if(result.feedback.Length==0) result.feedback=new[]{new CoachingCard { id="FB-LAMP-COMPLETE",priority=4,tag="CIRCUIT.COMPLETE",
                headline="The bulb works.",reflection="",hint="",explanation="Both connections and the meter check are complete.",
                evidence="Seven tool operations and the power switch were observed.",nextAction="Continue training." }};
            return result;
        }
    }
}
