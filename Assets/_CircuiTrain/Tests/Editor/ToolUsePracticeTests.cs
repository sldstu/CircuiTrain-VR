using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class ToolPracticeTestDriver
    {
        public static void Complete(IHubTrainingSession session)
        {
            while(session.Lesson<4) {
                if(session.Stage==TrainingStage.Teaching) session.BeginDemonstration();
                if(session.Stage==TrainingStage.Demonstration) session.DemonstrationCompleted();
                session.PracticeChoice(session.Lesson); CompleteUse(session); Assert.IsTrue(session.NextTool());
            }
        }
        public static void Complete(TrainingRepository repository,string learner)
        {
            var session=new HubTrainingSession(repository); session.SelectProfile(learner); Complete(session);
        }
        public static void CompleteUse(IHubTrainingSession session) => CompleteUse(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n));
        public static void CompleteUse(ToolUsePractice practice) => CompleteUse(()=>practice,practice.Apply);
        static void CompleteUse(Func<ToolUsePractice> read,Func<ToolPracticeAction,float,bool> input)
        {
            var practice=read();
            if(practice.Completed) return;
            if(!practice.Engaged) { Aim(read,input,practice.TargetX,0); Assert.IsTrue(input(ToolPracticeAction.Engage,0)); }
            if(practice.Tool<2) Repeat(input,ToolPracticeAction.Operate,10);
            else {
                Repeat(input,ToolPracticeAction.Operate,10);
                if(practice.Tool==2) Aim(read,input,.65f,0);
                else Repeat(input,ToolPracticeAction.Pull,10);
            }
            Assert.IsTrue(input(ToolPracticeAction.Release,0));
            if(practice.Tool==1 && !read().Completed) CompleteUse(read,input);
            Assert.IsTrue(read().Completed);
        }
        public static void Aim(Func<ToolUsePractice> read,Func<ToolPracticeAction,float,bool> input,float x,float y)
        {
            for(int i=0;i<30 && Math.Abs(read().X-x)>.0001f;i++) Assert.IsTrue(input(ToolPracticeAction.AimX,Math.Clamp(x-read().X,-.1f,.1f)));
            for(int i=0;i<30 && Math.Abs(read().Y-y)>.0001f;i++) Assert.IsTrue(input(ToolPracticeAction.AimY,Math.Clamp(y-read().Y,-.1f,.1f)));
        }
        static void Repeat(Func<ToolPracticeAction,float,bool> input,ToolPracticeAction action,int count)
        {
            for(int i=0;i<count;i++) Assert.IsTrue(input(action,.1f));
        }
    }

    public sealed class ToolUsePracticeTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void SelectionAndPassiveHoldingCannotCompleteToolUse(int tool)
        {
            var practice=new ToolUsePractice(tool);
            Assert.IsFalse(practice.Apply(ToolPracticeAction.Operate,.1f));
            Assert.IsFalse(practice.Select((tool+1)%4)); Assert.IsTrue(practice.Select(tool));
            Assert.IsFalse(practice.Completed); Assert.IsFalse(practice.Apply(ToolPracticeAction.Engage));
            ToolPracticeTestDriver.Aim(()=>practice,practice.Apply,0,0);
            Assert.IsTrue(practice.Apply(ToolPracticeAction.Engage)); Assert.IsFalse(practice.Completed);
            Assert.IsTrue(practice.Apply(ToolPracticeAction.Release)); Assert.IsFalse(practice.Completed);
            ToolPracticeTestDriver.CompleteUse(practice); Assert.IsTrue(practice.Completed);
        }
        [Test] public void InvalidOrSingleLargeInputsCannotManufactureUse()
        {
            var p=new ToolUsePractice(0); p.Select(0);
            foreach(float amount in new[]{float.NaN,float.PositiveInfinity,1f,-1f,0})
                Assert.IsFalse(p.Apply(ToolPracticeAction.AimX,amount));
            Assert.IsFalse(p.Apply((ToolPracticeAction)99,.1f)); Assert.IsFalse(p.Apply(ToolPracticeAction.Engage,.1f));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            Assert.IsFalse(p.Apply(ToolPracticeAction.Operate,1)); Assert.AreEqual(0,p.Progress);
            p.Apply(ToolPracticeAction.Operate,.1f); p.Apply(ToolPracticeAction.Operate,-.1f); Assert.AreEqual(0,p.Progress);
        }
        [Test] public void MeterRequiresBothMarkedContactsAndLosesDwellOffTarget()
        {
            var p=new ToolUsePractice(1); p.Select(1); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            for(int i=0;i<5;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            p.Apply(ToolPracticeAction.AimY,.1f); p.Apply(ToolPracticeAction.AimY,.1f);
            Assert.IsFalse(p.Engaged); Assert.AreEqual(0,p.Progress);
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            for(int i=0;i<10;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            Assert.IsFalse(p.Completed); p.Apply(ToolPracticeAction.Release);
            Assert.AreEqual(1,p.Phase); Assert.AreEqual(.65f,p.TargetX); Assert.IsFalse(p.Completed);
            Assert.IsFalse(p.Apply(ToolPracticeAction.Engage)); ToolPracticeTestDriver.CompleteUse(p);
        }
        [Test] public void PliersRequirePlayerDisplacementAndReleaseAtTheGuide()
        {
            var p=new ToolUsePractice(2); p.Select(2); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            for(int i=0;i<20;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            p.Apply(ToolPracticeAction.Release); Assert.IsFalse(p.Completed);
            p.Apply(ToolPracticeAction.Engage); for(int i=0;i<10;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,.65f,.3f); p.Apply(ToolPracticeAction.Release); Assert.IsFalse(p.Completed);
            ToolPracticeTestDriver.CompleteUse(p);
        }
        [Test] public void StripperRequiresGripThenPullThenRelease()
        {
            var p=new ToolUsePractice(3); p.Select(3); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            Assert.IsFalse(p.Apply(ToolPracticeAction.Pull,.1f));
            for(int i=0;i<20;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            Assert.AreEqual(0,p.Progress); p.Apply(ToolPracticeAction.Release); Assert.IsFalse(p.Completed);
            ToolPracticeTestDriver.CompleteUse(p);
        }
    }

    public sealed partial class TrainingTests
    {
        [Test] public void HandsOnSelectionAndUseStayOnCurrentLessonUntilExplicitNext()
        {
            var p=db.CreateLearner("HANDS-ON"); var session=new HubTrainingSession(db); session.SelectProfile(p.id); session.OrientationCompleted();
            Assert.IsFalse(session.NextTool()); session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(0);
            Assert.AreEqual(0,session.Lesson); Assert.AreEqual(TrainingStage.Practice,session.Stage); Assert.IsFalse(session.NextTool());
            ToolPracticeTestDriver.CompleteUse(session); Assert.AreEqual(0,session.Lesson); Assert.IsTrue(session.ToolPractice.Completed);
            Assert.Throws<InvalidOperationException>(()=>db.Start(p.id)); Assert.IsEmpty(db.History(p.id));
            Assert.IsTrue(session.NextTool()); Assert.AreEqual(1,session.Lesson); Assert.AreEqual(TrainingStage.Teaching,session.Stage);
            Assert.IsFalse(session.NextTool()); Assert.IsFalse(session.PracticeInput(ToolPracticeAction.Operate,.1f));
        }
        [Test] public void HandsOnRestartsRetainPartialInputWithoutAliasingExposedState()
        {
            var p=db.CreateLearner("RESUME-USE"); db.CompleteOrientation(p.id);
            var session=new HubTrainingSession(db); session.SelectProfile(p.id); session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(0);
            ToolPracticeTestDriver.Aim(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n),0,0); session.PracticeInput(ToolPracticeAction.Engage); session.PracticeInput(ToolPracticeAction.Operate,.1f);
            session.ToolPractice.Apply(ToolPracticeAction.Operate,.1f); Assert.AreEqual(.1f,session.ToolPractice.Progress);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3")); session=new HubTrainingSession(db); session.SelectProfile(p.id);
            Assert.AreEqual(TrainingStage.Practice,session.Stage); Assert.IsTrue(session.ToolPractice.Engaged); Assert.AreEqual(.1f,session.ToolPractice.Progress);
            ToolPracticeTestDriver.CompleteUse(session); db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(p.id); Assert.IsTrue(session.ToolPractice.Completed); Assert.AreEqual(0,session.Lesson); Assert.IsTrue(session.NextTool());
        }
        [Test] public void LegacyFinalizedAttemptsRemainUnchangedWhileNewPreparationIsRequired()
        {
            var run=db.Start(learner.id); Perfect(run); var result=db.Finish(run,EndReason.Submitted);
            string frozen=JsonUtility.ToJson(result),path=db.DatabasePath;
            db.Dispose();
            using(var old=new SQLite.SQLiteConnection(path)) old.Execute("DELETE FROM LearningEvidence WHERE Json LIKE '%hands-on-%'");
            db=new TrainingRepository(path); var session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(TrainingStage.Teaching,session.Stage); Assert.AreEqual(0,session.Lesson);
            Assert.AreEqual(frozen,JsonUtility.ToJson(db.History(learner.id).Single()));
            session.ShowHistoryResult(result.id); Assert.AreEqual(100,session.Result.score); session.Begin();
            Assert.AreEqual(TrainingStage.Teaching,session.Stage); Assert.IsNull(session.Snapshot);
            ToolPracticeTestDriver.Complete(session); Assert.AreEqual(TrainingStage.Ready,session.Stage);
            Assert.AreEqual(frozen,JsonUtility.ToJson(db.History(learner.id).Single()));
        }
        [TestCase("hands-on-input")] [TestCase("hands-on-next")] [TestCase("hands-on-completed")] [TestCase("teaching-completed")]
        public void HandsOnFailedWriteKeepsCachedAndRestartedProgressUnchanged(string rejectedKind)
        {
            var p=db.CreateLearner("ATOMIC-USE"); db.CompleteOrientation(p.id);
            var session=new HubTrainingSession(db); session.SelectProfile(p.id);
            int last=rejectedKind=="hands-on-completed" || rejectedKind=="teaching-completed" ? 3:0;
            for(int i=0;i<last;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); session.NextTool(); }
            session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(last);
            if(rejectedKind!="hands-on-input") ToolPracticeTestDriver.CompleteUse(session);
            int count=db.LearningHistory(p.id).Length; float x=session.ToolPractice.X;
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectHandsOn BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%"+rejectedKind+"%' BEGIN SELECT RAISE(ABORT,'simulated hands-on write failure'); END");
            if(rejectedKind=="hands-on-input") Assert.Throws<SQLite.SQLiteException>(()=>session.PracticeInput(ToolPracticeAction.AimX,.1f));
            else Assert.Throws<SQLite.SQLiteException>(()=>session.NextTool());
            Assert.AreEqual(last,session.Lesson); Assert.AreEqual(x,session.ToolPractice.X); Assert.AreEqual(count,db.LearningHistory(p.id).Length);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3")); session=new HubTrainingSession(db); session.SelectProfile(p.id);
            Assert.AreEqual(last,session.Lesson); Assert.AreEqual(x,session.ToolPractice.X); Assert.IsFalse(db.Profile(p.id).teachingComplete);
        }
        [TestCase("skip-use")] [TestCase("skip-contact")] [TestCase("oversized-input")] [TestCase("wrong-outcome")]
        public void HandsOnTransferRejectsFabricatedUseSequences(string defect)
        {
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                var records=p.learning.Select(JsonUtility.FromJson<LearningRecord>).ToList();
                if(defect=="skip-use") records.RemoveAll(r=>r.kind=="hands-on-input");
                else if(defect=="skip-contact") {
                    int release=records.FindIndex(r=>r.kind=="hands-on-input" && r.target=="tester" && r.actionTarget=="Release"); records.RemoveAt(release);
                } else {
                    var input=records.First(r=>r.kind=="hands-on-input");
                    if(defect=="oversized-input") input.actionValue="1"; else input.outcome=input.outcome=="correct" ? "retry":"correct";
                }
                p.learning=records.Select(JsonUtility.ToJson).ToArray();
            });
            using(var teacher=Teacher()) Assert.Throws<InvalidDataException>(()=>teacher.Preview(json));
        }
    }
}
