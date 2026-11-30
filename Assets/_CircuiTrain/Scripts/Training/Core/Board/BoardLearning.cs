using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>Location 1 wiring-board progress: the unscored guided lesson and boss unlocks.</summary>
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,BoardGuidedProgress> boardLessons=new Dictionary<string,BoardGuidedProgress>();
        readonly Dictionary<string,BoardBasicsProgress> basicsBoards=new Dictionary<string,BoardBasicsProgress>();
        readonly Dictionary<string,bool> toolBasicsRecorded=new Dictionary<string,bool>();

        /// <summary>
        /// Mission 1 is complete when Tool basics was finished: on the wiring board, or earlier with the
        /// four hands-on lessons and their recorded completion. Lessons alone never skip it.
        /// </summary>
        public bool BasicsComplete(string learnerId) => BasicsBoard(learnerId).Complete || CurrentToolTeaching(learnerId).ManualPrepared && ToolBasicsRecorded(learnerId);

        // ---------------------------------------------------------------- Tool basics on the board
        public BoardBasicsProgress BasicsBoard(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!basicsBoards.TryGetValue(learnerId,out var state)) basicsBoards[learnerId]=state=ReplayBasicsBoard(LearningHistory(learnerId));
            return state.Copy();
        }
        public void StartBasicsBoard(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null) throw new InvalidOperationException("End the active attempt first.");
            var state=BasicsBoard(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"basics-lesson-started",missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsBoardVersion));
            state.Started=true; basicsBoards[learnerId]=state;
        }
        /// <summary>Ohmar has shown the current tool on his end of the lamp holder.</summary>
        public bool DemonstrateBasicsBoard(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=BasicsBoard(learnerId);
            if(Active(learnerId)!=null || !state.Demonstrate()) return false;
            db.RunInTransaction(()=>AppendLearning(p,"basics-lesson-demonstrated",missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsBoardVersion));
            basicsBoards[learnerId]=state; return true;
        }
        /// <summary>
        /// Starts the unfinished Tool basics lesson again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartBasicsBoard(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=BasicsBoard(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"basics-lesson-restarted",missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsBoardVersion));
            basicsBoards[learnerId]=BoardBasicsProgress.Practice(); return true;
        }
        public bool PracticeBasicsBoard(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=BasicsBoard(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || !state.Demonstrated || !BoardAssessment.Valid(action,target,value)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"basics-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsBoardVersion);
                if(state.Complete) AppendLearning(p,"basics-lesson-completed",missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsBoardVersion);
            });
            basicsBoards[learnerId]=state; return accepted;
        }
        static bool BasicsBoardRecord(LearningRecord r) => r.kind!=null && r.kind.StartsWith("basics-lesson-",StringComparison.Ordinal);
        static void ValidateBasicsBoardLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.BasicsMissionId || r.contentVersion!=BoardAssessment.BasicsBoardVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid Tool basics lesson version.");
            if(r.kind=="basics-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid Tool basics observation.");
            } else if((r.kind!="basics-lesson-started" && r.kind!="basics-lesson-demonstrated" && r.kind!="basics-lesson-completed" && r.kind!="basics-lesson-restarted") || r.action!=default
                || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid Tool basics milestone.");
        }
        static BoardBasicsProgress ReplayBasicsBoard(IEnumerable<LearningRecord> records)
        {
            var state=new BoardBasicsProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.BasicsMissionId && BasicsBoardRecord(r)).OrderBy(r=>r.sequence)) {
                ValidateBasicsBoardLearning(r);
                if(r.kind=="basics-lesson-started") { if(state.Started) throw new InvalidDataException("Tool basics lesson was replaced."); state.Started=true; }
                else if(r.kind=="basics-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("Tool basics lesson was restarted out of order."); state=BoardBasicsProgress.Practice(); }
                else if(r.kind=="basics-lesson-demonstrated") { if(!state.Demonstrate()) throw new InvalidDataException("Tool basics demonstration is out of order."); }
                else if(r.kind=="basics-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Tool basics lesson does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("Tool basics completion requires every observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Tool basics lesson lacks its completion observation.");
            return state;
        }
        bool ToolBasicsRecorded(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!toolBasicsRecorded.TryGetValue(learnerId,out bool recorded))
                toolBasicsRecorded[learnerId]=recorded=LearningHistory(learnerId).Any(r=>r.kind=="tool-basics-completed");
            return recorded;
        }
        public void CompleteToolBasics(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(!CurrentToolTeaching(learnerId).ManualPrepared) throw new InvalidOperationException("Finish the four hands-on tool lessons first.");
            if(ToolBasicsRecorded(learnerId)) return;
            db.RunInTransaction(()=>AppendLearning(p,"tool-basics-completed",missionId:BoardAssessment.BasicsMissionId,contentVersion:BoardAssessment.BasicsVersion));
            toolBasicsRecorded[learnerId]=true;
        }
        static void ValidateToolBasicsLearning(LearningRecord r)
        {
            if(r.kind!="tool-basics-completed" || r.contentVersion!=BoardAssessment.BasicsVersion || r.action!=default || !string.IsNullOrEmpty(r.target)
                || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid Tool basics milestone.");
        }
        /// <summary>Older simple-use completions are upgraded to the observed manual lessons.</summary>
        public void PrepareManualToolLessons(string learnerId) { if(Active(learnerId)==null) RequireManualLocationTools(learnerId); }
        public BoardGuidedProgress BoardLesson(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!boardLessons.TryGetValue(learnerId,out var state)) boardLessons[learnerId]=state=ReplayBoardLesson(LearningHistory(learnerId));
            return state.Copy();
        }
        public bool BoardLessonComplete(string learnerId) => BoardLesson(learnerId).Complete;
        public void StartBoardLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if (Active(learnerId) != null) throw new InvalidOperationException("End the active attempt first.");
            RequireBoardAccess(learnerId, BoardAssessment.ConnectMissionId);
            var state=BoardLesson(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"board-lesson-started",missionId:BoardAssessment.ConnectMissionId,contentVersion:BoardAssessment.ConnectVersion));
            state.Started=true; boardLessons[learnerId]=state;
        }
        /// <summary>
        /// Starts the unfinished first connection lesson again from its beginning. The steps already done stay in the
        /// record, followed by the restart, so a teacher still sees them.
        /// </summary>
        public bool RestartBoardLesson(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=BoardLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete) return false;
            db.RunInTransaction(()=>AppendLearning(p,"board-lesson-restarted",missionId:BoardAssessment.ConnectMissionId,contentVersion:BoardAssessment.ConnectVersion));
            boardLessons[learnerId]=new BoardGuidedProgress {Started=true}; return true;
        }
        public bool PracticeBoardLesson(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=BoardLesson(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Complete || MissingBoardPrerequisite(learnerId, BoardAssessment.ConnectMissionId) != null || !BoardAssessment.Valid(action,target,value)) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"board-lesson-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                    missionId:BoardAssessment.ConnectMissionId,contentVersion:BoardAssessment.ConnectVersion);
                if(state.Complete) AppendLearning(p,"board-lesson-completed",missionId:BoardAssessment.ConnectMissionId,contentVersion:BoardAssessment.ConnectVersion);
            });
            boardLessons[learnerId]=state; return accepted;
        }
        /// <summary>The next mission opens only after this one is passed (60+) or, for lessons, completed.</summary>
        public bool BoardMissionCleared(string learnerId,string missionId) =>
            CloudValue("completed:"+learnerId+":"+missionId) == "1" || (missionId==BoardAssessment.BasicsMissionId ? BasicsComplete(learnerId)
            : missionId==BoardAssessment.ConnectMissionId ? BoardLessonComplete(learnerId)
            : BoardAssessment.IsResidential(missionId) ? ResidentialCleared(learnerId,missionId)
            : BoardAssessment.IsSchool(missionId) ? SchoolCleared(learnerId,missionId)
            : BoardAssessment.IsFactory(missionId) ? FactoryCleared(learnerId,missionId)
            : BoardAssessment.IsPower(missionId) ? PowerCleared(learnerId,missionId)
            : HasPassed(learnerId,missionId));

        static readonly string[] CampaignOrder = {
            BoardAssessment.BasicsMissionId, BoardAssessment.ConnectMissionId, BoardAssessment.MadameMissionId, BoardAssessment.RevengeMissionId,
            BoardAssessment.ResIntroMissionId, BoardAssessment.ResSoloMissionId, BoardAssessment.RevvyMissionId, BoardAssessment.SchIntroMissionId,
            BoardAssessment.SchSoloMissionId, BoardAssessment.FloaterMissionId, BoardAssessment.FacIntroMissionId, BoardAssessment.FacSoloMissionId,
            BoardAssessment.OverloadMissionId, BoardAssessment.PwrIntroMissionId, BoardAssessment.PwrSoloMissionId, BoardAssessment.ArchibaldMissionId,
        };

        internal string FirstIncompleteBoardMission(string learner)
        {
            return CampaignOrder.FirstOrDefault(id => !BoardMissionCleared(learner, id)) ?? BoardAssessment.ArchibaldMissionId;
        }

        public string MissingBoardPrerequisite(string learnerId, string missionId)
        {
            int index = Array.IndexOf(CampaignOrder, missionId);
            if (index <= 0 || TeacherUnlocked(learnerId, missionId) || BoardMissionCleared(learnerId, missionId))
                return null;
            string previous = CampaignOrder[index - 1];
            return BoardMissionCleared(learnerId, previous) ? null : previous;
        }

        internal void RequireBoardAccess(string learnerId, string missionId)
        {
            string missing = MissingBoardPrerequisite(learnerId, missionId);
            if (missing != null) throw new InvalidOperationException("Complete " + missing + " first.");
        }

        static void ValidateBoardLearning(LearningRecord r)
        {
            if(r.missionId!=BoardAssessment.ConnectMissionId || r.contentVersion!=BoardAssessment.ConnectVersion || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.attemptId))
                throw new InvalidDataException("Invalid first-connection lesson version.");
            if(r.kind=="board-lesson-action") {
                if(!BoardAssessment.Valid(r.action,r.actionTarget,r.actionValue) || r.outcome!="correct" && r.outcome!="retry")
                    throw new InvalidDataException("Invalid first-connection observation.");
            } else if((r.kind!="board-lesson-started" && r.kind!="board-lesson-completed" && r.kind!="board-lesson-restarted") || r.action!=default || !string.IsNullOrEmpty(r.outcome)
                || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                throw new InvalidDataException("Invalid first-connection milestone.");
        }
        static BoardGuidedProgress ReplayBoardLesson(IEnumerable<LearningRecord> records)
        {
            var state=new BoardGuidedProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==BoardAssessment.ConnectMissionId).OrderBy(r=>r.sequence)) {
                ValidateBoardLearning(r);
                if(r.kind=="board-lesson-started") { if(state.Started) throw new InvalidDataException("First connection lesson was replaced."); state.Started=true; }
                else if(r.kind=="board-lesson-restarted") { if(!state.Started || state.Complete) throw new InvalidDataException("First connection lesson was restarted out of order."); state=new BoardGuidedProgress {Started=true}; }
                else if(r.kind=="board-lesson-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("First connection lesson does not match its observations.");
                } else {
                    if(!state.Complete || completed) throw new InvalidDataException("First connection completion requires the full observed lesson."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("First connection lesson lacks its completion observation.");
            return state;
        }
        void PreviewBoardLearning(ImportPreview preview,LearningRecord[] learning)
        {
            var basics=learning.Where(r=>r.kind=="tool-basics-completed").OrderBy(r=>r.sequence).ToArray();
            if(basics.Length>1) throw new InvalidDataException("Tool basics was completed more than once.");
            if(basics.Length==1 && !ReplayToolTeaching(learning.Where(r=>r.sequence<basics[0].sequence)).ManualPrepared)
                throw new InvalidDataException("Tool basics completion requires the observed hands-on lessons.");
            var basicsBoard=ReplayBasicsBoard(learning);
            var lesson=ReplayBoardLesson(learning);
            // Tool basics, as recorded before a given point: the board lessons, or the earlier hands-on lessons.
            bool BasicsBefore(int sequence) => learning.Any(r=>r.sequence<sequence && r.kind=="basics-lesson-completed")
                || ReplayToolTeaching(learning.Where(r=>r.sequence<sequence)).ManualPrepared;
            var firstAction=learning.Where(r=>r.kind=="board-lesson-action").OrderBy(r=>r.sequence).FirstOrDefault();
            if(firstAction!=null && !BasicsBefore(firstAction.sequence))
                throw new InvalidDataException("The first connection requires Tool basics first.");
            var bosses=preview.attempts.Values.Where(a=>BoardAssessment.IsBoss(a.missionId)).ToArray();
            if(bosses.Length>0 && (!lesson.Complete || !basicsBoard.Complete && !ReplayToolTeaching(learning).ManualPrepared))
                throw new InvalidDataException("Madame Short evidence requires Tool basics and the first connection.");
            var completion=learning.SingleOrDefault(r=>r.kind=="board-lesson-completed");
            if(completion!=null && bosses.Any(a=>DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(completion.utc)))
                throw new InvalidDataException("Madame Short cannot start before the first connection is completed.");
            foreach(var revenge in bosses.Where(a=>a.missionId==BoardAssessment.RevengeMissionId))
                if(!bosses.Any(a=>a.missionId==BoardAssessment.MadameMissionId && a.IsValid && a.outcome==AttemptOutcome.Passed
                    && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(revenge.startedUtc)))
                    throw new InvalidDataException("Madame Short's revenge requires an earlier passed Madame Short attempt.");
        }
    }
}
