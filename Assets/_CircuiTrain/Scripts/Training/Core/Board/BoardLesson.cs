using System;
using System.Linq;

namespace CircuiTrain.Training
{
    public enum BoardStepKind { None, BreakerOff, ProveDead, Strip, Hook, Tighten, Loosen, Unhook, SwitchOn, TestCircuit, BreakerOn, Done }

    /// <summary>One recommended next action on the board, with the tool and terminal it needs.</summary>
    public readonly struct BoardStep
    {
        public readonly BoardStepKind Kind;
        public readonly BoardPoint Point;
        public BoardStep(BoardStepKind kind,BoardPoint point=default) { Kind=kind; Point=point; }
        public BoardTool? Tool => Kind switch {
            BoardStepKind.Strip => BoardTool.Stripper,
            BoardStepKind.Hook or BoardStepKind.Unhook => BoardTool.Pliers,
            BoardStepKind.Tighten or BoardStepKind.Loosen => BoardTool.Screwdriver,
            BoardStepKind.ProveDead or BoardStepKind.TestCircuit => BoardTool.Meter,
            _ => (BoardTool?)null };
        public bool UsesPoint => Kind==BoardStepKind.Strip || Kind==BoardStepKind.Hook || Kind==BoardStepKind.Tighten || Kind==BoardStepKind.Loosen || Kind==BoardStepKind.Unhook;
        public override string ToString() => UsesPoint ? Kind+":"+Point:Kind.ToString();
    }

    /// <summary>
    /// Ohmar's next-step advice, derived only from the replayed board and its graph analysis.
    /// The guided lesson shows it; the bosses never do. Any order the learner chooses still works:
    /// the advice is recomputed from whatever state their actions produced.
    /// </summary>
    public static class BoardCoach
    {
        static readonly BoardPoint[] WorkOrder={BoardPoint.OutL,BoardPoint.OutN,BoardPoint.SwIn,BoardPoint.SwOut,BoardPoint.LampL,BoardPoint.LampN};

        /// <summary>An end that conducts to its own screw and nowhere else.</summary>
        public static bool GoodEnd(WiringBoard board,BoardPoint point) => board.Contact(point) && !board.BridgesNeighbour(point);

        public static BoardStep Next(BoardMissionState state)
        {
            var board=state.Board;
            if(state.Complete) return new BoardStep(BoardStepKind.Done);
            bool wiringDone=WorkOrder.All(p=>GoodEnd(board,p));
            if(board.BreakerState==BreakerState.Tripped) return new BoardStep(BoardStepKind.BreakerOff);
            if(!wiringDone) {
                if(board.BreakerState==BreakerState.On) return new BoardStep(BoardStepKind.BreakerOff);
                if(!state.IsolationVerified) return new BoardStep(BoardStepKind.ProveDead);
                foreach(var point in WorkOrder) {
                    if(GoodEnd(board,point)) continue;
                    var end=board.End(point);
                    if(end.Seated) {
                        bool faulty=end.Wrap!=WireWrap.Clockwise || end.Strip!=StripLength.Good || end.StrayStrands;
                        if(!faulty) return new BoardStep(BoardStepKind.Tighten,point);
                        return new BoardStep(board.Tight(point) ? BoardStepKind.Loosen:BoardStepKind.Unhook,point);
                    }
                    if(end.Strip!=StripLength.Good || end.StrayStrands) return new BoardStep(BoardStepKind.Strip,point);
                    // A tight screw has no room for the hook: back it out with the screwdriver first.
                    if(board.Tight(point)) return new BoardStep(BoardStepKind.Loosen,point);
                    return new BoardStep(BoardStepKind.Hook,point);
                }
            }
            if(board.BreakerState==BreakerState.Off) {
                if(!board.SwitchOn) return new BoardStep(BoardStepKind.SwitchOn);
                if(!state.TestedSinceChange || !state.LastTestSwitchOn || !state.LastTest.IsLamp) return new BoardStep(BoardStepKind.TestCircuit);
                return new BoardStep(BoardStepKind.BreakerOn);
            }
            if(!board.SwitchOn) return new BoardStep(BoardStepKind.SwitchOn);
            return new BoardStep(BoardStepKind.Done);
        }

        public static string Say(BoardStep step) => step.Kind switch {
            BoardStepKind.BreakerOff => "Breaker OFF first. Never work on a live board.",
            BoardStepKind.ProveDead => "Prove it dead. Meter on V~, probe N and L. 0 V means safe.",
            BoardStepKind.Strip => "Strip about 2 cm of insulation off this end.",
            BoardStepKind.Hook => "Hook the copper clockwise around the screw.",
            BoardStepKind.Tighten => "Tighten the screw clockwise.",
            BoardStepKind.Loosen => "Loosen this screw.",
            BoardStepKind.Unhook => "Pull the bad hook off the screw.",
            BoardStepKind.SwitchOn => "Switch the lamp ON.",
            BoardStepKind.TestCircuit => "Test before power. Meter on Ω, probe N and L.",
            BoardStepKind.BreakerOn => "Tested. Breaker ON.",
            BoardStepKind.Done => "The lamp works.",
            _ => "" };

        /// <summary>The same advice, worded for what is wrong with this end right now.</summary>
        public static string Say(BoardStep step,BoardMissionState state)
        {
            if(state==null || !step.UsesPoint) return Say(step);
            var board=state.Board; var end=board.End(step.Point);
            switch(step.Kind) {
                case BoardStepKind.Strip:
                    if(end.Strip==StripLength.Long) return "Too much bare copper. Strip it again, shorter: about 2 cm.";
                    if(end.StrayStrands) return "Loose strands on this end. Strip it again for a clean end.";
                    break;
                case BoardStepKind.Unhook:
                    if(end.Wrap==WireWrap.CounterClockwise) return "This hook goes the wrong way. Pull it off the screw.";
                    if(end.Strip==StripLength.Long) return "Too much bare copper here. Pull the hook off the screw.";
                    if(end.StrayStrands) return "Loose strands here. Pull the hook off the screw.";
                    break;
                case BoardStepKind.Loosen:
                    if(end.Seated) return "This connection is bad. Loosen the screw first.";
                    return "Loosen this screw so the hook fits under it.";
            }
            return Say(step);
        }
    }

    /// <summary>
    /// Mission 2, "First connection": symbols, a guided build, Ohmar's short-circuit
    /// demonstration and a guided fix. Recorded as unscored learning evidence and replayed.
    /// </summary>
    public sealed class BoardGuidedProgress
    {
        public bool Started { get; internal set; }
        public int SymbolIndex { get; private set; }
        public bool SymbolDemonstrated { get; private set; }
        public BoardMissionState Build { get; private set; } = new BoardMissionState(BoardScenario.GuidedBuild);
        public bool Demonstrated { get; private set; }
        public BoardMissionState Fix { get; private set; } = new BoardMissionState(BoardScenario.GuidedFix);
        public bool SymbolsDone => SymbolIndex>=BoardAssessment.SymbolIds.Length;
        public bool Complete => Started && SymbolsDone && Build.Complete && Demonstrated && Fix.Complete;
        public BoardMissionState Current => Build.Complete && Demonstrated ? Fix:Build;
        public BoardGuidedProgress Copy() => new BoardGuidedProgress {Started=Started,SymbolIndex=SymbolIndex,SymbolDemonstrated=SymbolDemonstrated,
            Build=Build.Copy(),Demonstrated=Demonstrated,Fix=Fix.Copy()};

        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !BoardAssessment.Valid(action,target,value)) return false;
            if(action==TrainingAction.BoardSymbolShow) {
                if(SymbolsDone || SymbolDemonstrated || target!=BoardAssessment.SymbolIds[SymbolIndex]) return false;
                SymbolDemonstrated=true; return true;
            }
            if(action==TrainingAction.BoardSymbolMatch) {
                if(SymbolsDone || !SymbolDemonstrated || target!=BoardAssessment.SymbolIds[SymbolIndex]) return false;
                if(value!=target) return false;
                SymbolIndex++; SymbolDemonstrated=false; return true;
            }
            if(!SymbolsDone) return false;
            if(action==TrainingAction.BoardDemonstration) {
                if(!Build.Complete || Demonstrated) return false;
                Demonstrated=true; return true;
            }
            if(!Build.Complete) return Build.Apply(action,target,value,Build.Events);
            if(!Demonstrated) return false;
            return Fix.Apply(action,target,value,Fix.Events);
        }
    }
}
