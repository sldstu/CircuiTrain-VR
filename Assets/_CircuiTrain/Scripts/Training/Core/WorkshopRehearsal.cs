using System;

namespace CircuiTrain.Training
{
    /// <summary>Unscored rehearsal of the existing mission controls, before independent evidence.</summary>
    public static class WorkshopRehearsal
    {
        public const string LegacyVersion = "hub-tools-01.rehearsal-1";
        public const string TagVersion = "hub-tools-01.rehearsal-2";
        public const string Version = "hub-tools-01.rehearsal-3";
        public sealed class Step
        {
            public readonly string Id, Instruction, Target, Value;
            public readonly TrainingAction Action;
            public Step(string id, string instruction, TrainingAction action, string target = "", string value = "")
            { Id=id; Instruction=instruction; Action=action; Target=target; Value=value; }
            public bool Matches(TrainingAction action, string target, string value) => Action==action && Target==target && Value==value;
        }
        public static readonly Step[] LegacySteps = {
            new Step("inspect-board", "Tingnan muna ang practice board. It is disconnected. Choose Inspect board before selecting a tool; this is a simulation label, not a real-world verification procedure.", TrainingAction.InspectBoard),
            new Step("read-job", "Basahin muna ang task. Read Job 1: turn the practice fastener. Reading chooses the destination slot; it does not place a tool.", TrainingAction.ReadJob, "0"),
            new Step("inspect-label", "Inspect the Insulated screwdriver label. Match the tool to the job before confirming a choice.", TrainingAction.InspectTool, "", "screwdriver"),
            new Step("choose-tool", "Choose the Insulated screwdriver. Selection lifts it from the tray; you still need to confirm placement.", TrainingAction.PickUp, "", "screwdriver"),
            new Step("place-tool", "Place the selected tool in Job 1. Use Place selected tool, or P / right trigger while controlling the workstation. Keep actions inside the simulated targets.", TrainingAction.Place, "0", "screwdriver"),
            new Step("return-tool", "Practice changing a choice: return the tool from Job 1 to the tray. Use Return placed tool, or Delete / left trigger. A filled slot must be cleared before replacement.", TrainingAction.ReturnTool, "0"),
            new Step("choose-again", "Choose the Insulated screwdriver again. Returning a tool makes it available in the tray.", TrainingAction.PickUp, "", "screwdriver"),
            new Step("place-again", "Confirm placement in Job 1 again. In the independent check, corrections remain in the attempt history. This rehearsal has no score.", TrainingAction.Place, "0", "screwdriver"),
            new Step("safety-board", "This fixture is a disconnected training board. Its label describes this simulation only; never assume an unknown real board is safe. Answer the practice card.", TrainingAction.SafetyAnswer, "0", "0"),
            new Step("safety-touch", "Kapag hindi tiyak, huminto at magtanong. Do not touch an unknown electrical point to discover its state. Answer the practice card.", TrainingAction.SafetyAnswer, "1", "0"),
            new Step("safety-insulation", "Insulation does not give permission for live work. Follow the reviewed safe procedure. A single beep or silence from a tester is not proof of safety. Answer the practice card.", TrainingAction.SafetyAnswer, "2", "0"),
            new Step("safety-report", "Ask the instructor or an authorized qualified person when the equipment state is unknown. Do not guess from appearance. Answer the practice card.", TrainingAction.SafetyAnswer, "3", "0"),
            new Step("review-tray", "Review your tray after the final placement and safety response. This confirms that you checked your work; it does not submit or correct it. Choose Review tray.", TrainingAction.ReviewTray)
        };
        public static readonly Step[] TagSteps = {
            new Step("inspect-board", "Select the practice board, then Confirm.", TrainingAction.InspectBoard),
            new Step("read-job", "Select Job 1, then Confirm to read it.", TrainingAction.ReadJob, "0"),
            new Step("inspect-label", "Select the screwdriver and inspect it: right click or Y.", TrainingAction.InspectTool, "", "screwdriver"),
            new Step("choose-tool", "The gold outline shows your choice. Confirm the screwdriver.", TrainingAction.PickUp, "", "screwdriver"),
            new Step("place-tool", "Confirm the screwdriver for Job 1.", TrainingAction.Place, "0", "screwdriver"),
            new Step("return-tool", "Select the assigned screwdriver and Confirm to return it.", TrainingAction.ReturnTool, "0"),
            new Step("choose-again", "Select the screwdriver again, then Confirm.", TrainingAction.PickUp, "", "screwdriver"),
            new Step("place-again", "Confirm the screwdriver for Job 1 again.", TrainingAction.Place, "0", "screwdriver"),
            new Step("mark-unknown", "Select STOP, then Confirm to mark the unknown-state mock.", TrainingAction.MarkUnknownState, "unknown-fixture"),
            new Step("review-tray", "Check your choices. Select the job sheet and Confirm to finish.", TrainingAction.ReviewTray),
            new Step("report-unknown", "Confirm the job sheet to hand it to Ohmar.", TrainingAction.ReportUnknownState, "ohmar")
        };
        public static readonly Step[] Steps = CurrentSteps();
        static Step[] CurrentSteps()
        {
            var steps=(Step[])TagSteps.Clone();
            steps[0]=new Step("inspect-board", "Check the disconnected trainer, then Confirm.", TrainingAction.InspectBoard);
            steps[8]=new Step("set-aside-unknown", "Leave this unverified item aside, then report to Ohmar.", TrainingAction.SetAsideUnknownState, "unknown-fixture");
            return steps;
        }
        public static Step[] ForVersion(string version) => version==Version ? Steps : version==TagVersion ? TagSteps : version==LegacyVersion ? LegacySteps : null;
        public static bool ValidAction(TrainingAction action, string target, string value, bool legacy = false, bool setAside = true)
        {
            if(target==null || value==null) return false;
            switch(action) {
                case TrainingAction.InspectBoard: case TrainingAction.ReviewTray: return target=="" && value=="";
                case TrainingAction.ReadJob: case TrainingAction.ReturnTool: return Slot(target) && value=="";
                case TrainingAction.InspectTool: case TrainingAction.PickUp: return target=="" && Array.IndexOf(HubToolsAssessment.ToolIds,value)>=0;
                case TrainingAction.Place: return Slot(target) && Array.IndexOf(HubToolsAssessment.ToolIds,value)>=0;
                case TrainingAction.SafetyAnswer: return legacy && Slot(target) && (value=="0" || value=="1" || value=="2");
                case TrainingAction.MarkUnknownState: return !legacy && !setAside && target=="unknown-fixture" && value=="";
                case TrainingAction.SetAsideUnknownState: return !legacy && setAside && target=="unknown-fixture" && value=="";
                case TrainingAction.ReportUnknownState: return !legacy && target=="ohmar" && value=="";
                case TrainingAction.AttemptUnverifiedUse: return !legacy && target=="unknown-fixture" && Array.IndexOf(HubToolsAssessment.ToolIds,value)>=0;
                default: return false;
            }
        }
        static bool Slot(string value) => value=="0" || value=="1" || value=="2" || value=="3";
    }
}
