using System;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Mission 1, Tool basics, on Location 1's wiring board: one tool per lesson, in the order a wire
    /// end is connected and checked (strip, hook, tighten, test). In each lesson Ohmar first works the
    /// lamp holder's N end, then the learner does the same to the L end with the board's own gestures.
    /// The breaker stays off and the board starts proven dead. Recorded and replayed, never scored.
    /// </summary>
    public sealed class BoardBasicsProgress
    {
        public const BoardPoint LearnerEnd=BoardPoint.LampL, OhmarEnd=BoardPoint.LampN;
        public const int LessonCount=4;
        public static readonly BoardTool[] Tools={BoardTool.Stripper,BoardTool.Pliers,BoardTool.Screwdriver,BoardTool.Meter};
        public static readonly string[] Names={"Wire stripper","Lineman's pliers","Insulated screwdriver","Multimeter"};

        public bool Started { get; internal set; }
        /// <summary>The current lesson, 0 to 3; 4 once every tool has been used.</summary>
        public int Lesson { get; private set; }
        /// <summary>Ohmar has shown the current lesson on his own end.</summary>
        public bool Demonstrated { get; private set; }
        public BoardMissionState Board { get; private set; } = new BoardMissionState(BoardScenario.ToolBasics);
        public bool Complete => Started && Lesson>=LessonCount;
        public BoardTool Tool => Tools[Math.Min(Lesson,LessonCount-1)];
        public BoardBasicsProgress Copy() => new BoardBasicsProgress {Started=Started,Lesson=Lesson,Demonstrated=Demonstrated,Board=Board.Copy()};
        /// <summary>A fresh, unrecorded run of the same lessons, for practising again.</summary>
        public static BoardBasicsProgress Practice() => new BoardBasicsProgress {Started=true};

        /// <summary>What Ohmar does in each demonstration. The meter lesson only reads, so it changes nothing.</summary>
        public static (TrainingAction action,string target,string value)[] DemonstrationActions(int lesson)
        {
            string end=OhmarEnd.ToString();
            switch(lesson) {
                case 0: return new[]{(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Stripper,OhmarEnd),""),(TrainingAction.BoardStrip,end,"0.50")};
                case 1: return new[]{(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Pliers,OhmarEnd),""),(TrainingAction.BoardSeat,end,"cw")};
                case 2: return new[]{(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Screwdriver,OhmarEnd),""),(TrainingAction.BoardTurn,end,"tighten")};
                default: return Array.Empty<(TrainingAction,string,string)>();
            }
        }

        /// <summary>Ohmar's demonstration of the current lesson, applied to his own end.</summary>
        internal bool Demonstrate()
        {
            if(!Started || Complete || Demonstrated) return false;
            foreach(var (action,target,value) in DemonstrationActions(Lesson))
                if(!Board.Apply(action,target,value,Board.Events)) return false;
            Demonstrated=true; return true;
        }

        /// <summary>
        /// A learner observation after the demonstration. Only the lesson's tool works, and only on
        /// the learner's own end, so a stray action cannot undo Ohmar's end or skip a lesson.
        /// </summary>
        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !Demonstrated || !BoardAssessment.Valid(action,target,value) || !Allows(action,target)) return false;
            if(!Board.Apply(action,target,value,Board.Events)) return false;
            if(LessonDone) { Lesson++; Demonstrated=false; }
            return true;
        }
        public bool Allows(TrainingAction action,string target)
        {
            if(action==TrainingAction.BoardInspect) return true;
            if(action==TrainingAction.BoardWork) return BoardAssessment.TryWork(target,out var tool,out _) && tool==Tool;
            if(action==TrainingAction.BoardMeasure) return Tool==BoardTool.Meter;
            bool own=target==LearnerEnd.ToString();
            switch(action) {
                case TrainingAction.BoardStrip: return own && Tool==BoardTool.Stripper;
                case TrainingAction.BoardSeat: case TrainingAction.BoardRemove: return own && Tool==BoardTool.Pliers;
                case TrainingAction.BoardTurn: return own && Tool==BoardTool.Screwdriver;
                default: return false;
            }
        }

        /// <summary>The current lesson's goal, read from the learner's end and the meter test.</summary>
        public bool LessonDone {
            get {
                if(!Started || Complete) return false;
                var board=Board.Board; var end=board.End(LearnerEnd);
                switch(Lesson) {
                    case 0: return !end.Seated && end.Strip==StripLength.Good && !end.StrayStrands;
                    case 1: return end.Seated && end.Wrap==WireWrap.Clockwise && end.Strip==StripLength.Good;
                    case 2: return board.Contact(LearnerEnd) && !board.BridgesNeighbour(LearnerEnd);
                    default: return Board.HasTest && Board.TestedSinceChange && Board.LastTestSwitchOn && Board.LastTest.IsLamp;
                }
            }
        }

        /// <summary>Ohmar's advice for the current lesson.</summary>
        public BoardStep Step {
            get {
                if(Complete) return new BoardStep(BoardStepKind.Done);
                switch(Lesson) {
                    case 0: return new BoardStep(BoardStepKind.Strip,LearnerEnd);
                    // A hook that went the wrong way comes off before it is hooked again.
                    case 1: return new BoardStep(Board.Board.End(LearnerEnd).Seated ? BoardStepKind.Unhook:BoardStepKind.Hook,LearnerEnd);
                    case 2: return new BoardStep(BoardStepKind.Tighten,LearnerEnd);
                    default: return new BoardStep(BoardStepKind.TestCircuit);
                }
            }
        }
    }
}
