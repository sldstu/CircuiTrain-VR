using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class RehearsalTestDriver
    {
        public static void Complete(IHubTrainingSession session)
        {
            foreach(var step in WorkshopRehearsal.Steps) Assert.IsTrue(session.Act(step.Action,step.Target,step.Value));
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
        }
        public static void Complete(TrainingRepository repository, string learner)
        {
            foreach(var step in WorkshopRehearsal.Steps) Assert.IsTrue(repository.PracticeWorkstation(learner,step.Action,step.Target,step.Value));
        }
    }
    public sealed class WorkstationTests
    {
        string directory;
        TrainingRepository repository;
        HubTrainingSession session;
        HubWorkstationCommands station;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"WorkstationTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"workshop.db"));
            var learner=repository.CreateLearner("INTERNAL-WORKSTATION-TEST");
            session=new HubTrainingSession(repository); session.SelectProfile(learner.id);
            station=new HubWorkstationCommands(session);
        }
        [TearDown] public void Cleanup()
        {
            repository?.Dispose();
            if(directory!=null && Directory.Exists(directory)) Directory.Delete(directory,true);
        }
        void Teach()
        {
            session.OrientationCompleted();
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); station.Focus(i); Assert.IsTrue(station.Activate()); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
        }
        void EnterRehearsal()
        {
            session.OrientationCompleted();
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            Assert.AreEqual(TrainingStage.WorkstationRehearsal,session.Stage);
        }
        [Test] public void RehearsalRejectsSkippingAndWrongChoicesWithoutScoredEvidence()
        {
            EnterRehearsal();
            Assert.Throws<InvalidOperationException>(()=>session.Begin());
            Assert.Throws<InvalidOperationException>(()=>repository.Start(session.LearnerId));
            session.Act(TrainingAction.ReviewTray);
            Assert.AreEqual(0,session.RehearsalStep);
            station.Focus(8); station.Activate(); station.Focus(4); station.Activate();
            station.Focus(2); station.Inspect(); Assert.AreEqual(2,session.RehearsalStep);
            station.Focus(0); station.Inspect(); station.Activate();
            Assert.AreEqual(4,session.RehearsalStep);
            Assert.AreEqual(-1,session.Assignments()[0]);
            Assert.IsTrue(station.Place()); Assert.AreEqual(0,session.Assignments()[0]);
            Assert.IsFalse(station.Place()); Assert.AreEqual(5,session.RehearsalStep);
            Assert.IsTrue(station.Return()); Assert.AreEqual(-1,session.Assignments()[0]);
            station.Focus(0); station.Activate(); station.Place();
            Assert.AreEqual(8,session.RehearsalStep);
            Assert.IsFalse(session.Act(TrainingAction.SafetyAnswer,"0","0")); Assert.AreEqual(8,session.RehearsalStep);
            session.Act(TrainingAction.ReportUnknownState,"ohmar"); Assert.AreEqual(8,session.RehearsalStep);
            session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture"); Assert.AreEqual(9,session.RehearsalStep);
            station.Focus(9); station.Activate();
            Assert.AreEqual(10,session.RehearsalStep);
            session.Act(TrainingAction.ReportUnknownState,"ohmar");
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
            Assert.IsNull(session.Snapshot); Assert.IsEmpty(repository.History(session.LearnerId));
            var learning=repository.LearningHistory(session.LearnerId);
            Assert.AreEqual(3,learning.Count(e=>e.kind=="workshop-action" && e.outcome=="retry"));
            Assert.AreEqual(1,learning.Count(e=>e.kind=="workshop-completed"));
            session.Begin(); Assert.IsEmpty(session.Snapshot.events); CollectionAssert.AreEqual(new[]{-1,-1,-1,-1},session.Assignments());
        }
        [TestCase(4,0,-1)] [TestCase(5,-1,0)] [TestCase(6,-1,-1)] [TestCase(7,0,-1)] [TestCase(10,-1,0)]
        public void RehearsalRestartRestoresStepHeldToolAndPlacement(int completed,int held,int placed)
        {
            EnterRehearsal();
            foreach(var step in WorkshopRehearsal.Steps.Take(completed)) session.Act(step.Action,step.Target,step.Value);
            string learner=session.LearnerId;
            repository.Dispose(); repository=new TrainingRepository(Path.Combine(directory,"workshop.db"));
            session=new HubTrainingSession(repository); session.SelectProfile(learner);
            Assert.AreEqual(completed,session.RehearsalStep); Assert.AreEqual(held,session.SelectedTool); Assert.AreEqual(placed,session.Assignments()[0]);
            Assert.AreEqual(0,session.SelectedJob); Assert.IsNull(session.Snapshot);
            foreach(var step in WorkshopRehearsal.Steps.Skip(completed)) session.Act(step.Action,step.Target,step.Value);
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
        }
        [Test] public void RehearsalWriteFailureCannotAdvanceOrCompleteAndCanBeRetried()
        {
            EnterRehearsal();
            foreach(var step in WorkshopRehearsal.Steps.Take(10)) session.Act(step.Action,step.Target,step.Value);
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath))
                raw.Execute("CREATE TRIGGER RejectRehearsal BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%workshop-completed%' BEGIN SELECT RAISE(ABORT,'simulated preparation write failure'); END");
            int count=repository.LearningHistory(session.LearnerId).Length;
            Assert.Throws<SQLite.SQLiteException>(()=>session.Act(TrainingAction.ReportUnknownState,"ohmar"));
            Assert.AreEqual(10,session.RehearsalStep); Assert.AreEqual(count,repository.LearningHistory(session.LearnerId).Length);
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("DROP TRIGGER RejectRehearsal");
            session.Act(TrainingAction.ReportUnknownState,"ohmar"); Assert.AreEqual(TrainingStage.Ready,session.Stage);
        }
        [Test] public void RehearsalTransferPreservesActionsVersionsAndDeduplicatesWithoutGrantingLocalProgress()
        {
            EnterRehearsal(); session.Act(TrainingAction.PickUp,value:"pliers"); RehearsalTestDriver.Complete(session);
            var records=repository.LearningHistory(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"instructor.db"))) {
                teacher.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
                var student=teacher.AddStudent("REHEARSAL-STUDENT",true);
                string transfer=repository.Export(session.LearnerId);
                teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                CollectionAssert.AreEqual(records.Select(JsonUtility.ToJson),teacher.StudentLearning(student.id).Select(JsonUtility.ToJson));
                Assert.IsEmpty(teacher.StudentHistory(student.id)); Assert.IsEmpty(teacher.Profiles());
            }
        }
        [Test] public void FocusAndDisabledPhasesNeverProduceEvidence()
        {
            for(int i=0;i<10;i++) { station.Focus(i); Assert.IsFalse(station.Activate()); Assert.IsFalse(station.Inspect()); }
            Teach(); Assert.IsFalse(station.Activate()); Assert.IsNull(session.Snapshot); Assert.IsEmpty(repository.History(session.LearnerId));
            session.Begin();
            for(int i=0;i<10;i++) station.Focus(i);
            Assert.IsEmpty(session.Snapshot.events);
            Assert.IsFalse(station.Place()); Assert.IsFalse(station.Return());
        }
        [Test] public void WrongWorldPracticeRetriesWithoutScoringOrSkippingDemonstration()
        {
            session.OrientationCompleted(); station.Focus(0); Assert.IsFalse(station.Activate());
            session.BeginDemonstration(); Assert.IsFalse(station.Activate());
            session.DemonstrationCompleted(); station.Focus(2); Assert.IsTrue(station.Activate());
            Assert.AreEqual(0,session.Lesson); Assert.AreEqual(TrainingStage.Practice,session.Stage);
            station.Focus(0); station.Activate(); Assert.AreEqual(0,session.Lesson);
            Assert.IsTrue(session.ToolPractice.Selected); Assert.IsFalse(session.NextTool());
            ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool());
            Assert.AreEqual(1,session.Lesson);
            Assert.IsNull(session.Snapshot); Assert.IsEmpty(repository.History(session.LearnerId));
        }
        [Test] public void PlacementRequiresReadJobAndExplicitConfirmation()
        {
            Teach(); session.Begin(); station.Focus(2); station.Activate();
            Assert.IsFalse(station.Place());
            station.Focus(4); Assert.IsTrue(station.Activate());
            Assert.AreEqual(-1,session.Assignments()[0]);
            Assert.IsTrue(station.Place()); Assert.AreEqual(2,session.Assignments()[0]);
            Assert.IsFalse(station.Place()); // No held tool and no duplicate observation.
            Assert.AreEqual(3,session.Snapshot.events.Count);
            Assert.IsTrue(station.Return()); Assert.AreEqual(-1,session.Assignments()[0]);
            Assert.IsFalse(station.Return());
        }
        [Test] public void PausedWorldActionsCannotChangeSavedEvidence()
        {
            Teach(); session.Begin(); station.Focus(4); station.Activate(); station.Focus(0); station.Activate();
            session.SetPaused(true); int count=session.Snapshot.events.Count;
            Assert.IsFalse(station.Activate()); Assert.IsFalse(station.Inspect()); Assert.IsFalse(station.Place()); Assert.IsFalse(station.Return());
            Assert.AreEqual(count,session.Snapshot.events.Count);
            session.SetPaused(false); Assert.IsTrue(station.Place());
        }
        [Test] public void FlatControlsAndWorldControlsShareTheSelectedJob()
        {
            Teach(); session.Begin(); station.Focus(4); station.Activate();
            session.Act(TrainingAction.ReadJob,"2"); // Existing flat-screen control path.
            station.Focus(2); station.Activate(); station.Place();
            Assert.AreEqual(-1,session.Assignments()[0]); Assert.AreEqual(2,session.Assignments()[2]);
            session.Submit(); session.Begin();
            Assert.AreEqual(-1,station.SelectedJob); Assert.IsFalse(station.Place());
        }
        [Test] public void FullWorldSelectionSurvivesRestartAndInstructorTransfer()
        {
            Teach(); session.Begin();
            station.Focus(8); station.Activate();
            for(int i=0;i<4;i++) {
                station.Focus(i+4); station.Activate(); station.Focus(i); station.Inspect(); station.Activate(); station.Place();
            }
            session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture");
            station.Focus(9); station.Activate(); session.Act(TrainingAction.ReportUnknownState,"ohmar"); session.Submit();
            var result=session.Result; Assert.AreEqual(100,result.score); Assert.AreEqual(AttemptOutcome.Passed,result.outcome);
            Assert.IsFalse(station.Activate()); Assert.IsFalse(station.Place());
            string learner=session.LearnerId;
            repository.Dispose(); repository=new TrainingRepository(Path.Combine(directory,"workshop.db"));
            var reopened=repository.History(learner).Single();
            Assert.AreEqual(JsonUtility.ToJson(result),JsonUtility.ToJson(reopened));
            using(var teacher=new TrainingRepository(Path.Combine(directory,"instructor.db"))) {
                teacher.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
                var student=teacher.AddStudent("INTERNAL-STUDENT",true);
                string transfer=repository.Export(learner);
                teacher.Import(transfer,student.id);
                Assert.AreEqual(JsonUtility.ToJson(result),JsonUtility.ToJson(teacher.StudentHistory(student.id).Single()));
                teacher.Import(transfer,student.id);
                Assert.AreEqual(1,teacher.StudentHistory(student.id).Length);
            }
        }
        [Test] public void CorrectionKeepsWrongPlacementAndPartialAccuracy()
        {
            Teach(); session.Begin(); station.Focus(4); station.Activate();
            station.Focus(2); station.Activate(); station.Place(); station.Return();
            station.Focus(0); station.Activate(); station.Place(); session.Submit();
            Assert.AreEqual(2.5f,session.Result.items.Single(i=>i.id.EndsWith("-A1")).points);
            Assert.AreEqual(5,session.Result.items.Single(i=>i.id.EndsWith("-T1")).points);
        }
        [TestCase(-1)] [TestCase(10)] public void InvalidTargetCannotBeFocused(int target)
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>station.Focus(target)); Assert.IsNull(session.Snapshot);
        }
    }
}
