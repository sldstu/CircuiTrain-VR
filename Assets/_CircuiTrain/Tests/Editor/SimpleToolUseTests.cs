using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    public sealed class SimpleToolUseTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void OneUseRequiresSelectionAndCorrectTargetAndPlaysTheAction(int tool)
        {
            var p=new ToolUsePractice(tool);
            Assert.IsFalse(p.Apply(ToolPracticeAction.Use));
            p.Select(tool); Assert.IsFalse(p.Apply(ToolPracticeAction.Use));
            Assert.IsFalse(p.Apply(ToolPracticeAction.AdvanceUse,.1f));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,p.UseTargetX,0);
            Assert.IsTrue(p.Apply(ToolPracticeAction.Use)); Assert.IsFalse(p.Completed);
            Assert.IsFalse(p.Apply(ToolPracticeAction.Use)); Assert.IsFalse(p.Apply(ToolPracticeAction.Pull,.1f));
            while(p.Using) Assert.IsTrue(p.Apply(ToolPracticeAction.AdvanceUse,.1f));
            if(tool==1) {
                Assert.AreEqual(1,p.Phase); Assert.IsFalse(p.Completed);
                ToolPracticeTestDriver.Aim(()=>p,p.Apply,p.UseTargetX,0);
                Assert.IsTrue(p.Apply(ToolPracticeAction.Use));
                while(p.Using) Assert.IsTrue(p.Apply(ToolPracticeAction.AdvanceUse,.1f));
            }
            Assert.IsTrue(p.Completed);
        }
        [Test] public void CancelledAnimationCannotCompleteAnOperation()
        {
            var p=new ToolUsePractice(3); p.Select(3); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0);
            p.Apply(ToolPracticeAction.Use); p.Apply(ToolPracticeAction.AdvanceUse,.1f);
            Assert.IsTrue(p.Apply(ToolPracticeAction.CancelUse));
            Assert.IsFalse(p.Completed); Assert.AreEqual(0,p.Progress);
            Assert.IsFalse(p.Apply(ToolPracticeAction.AdvanceUse,.1f));
        }
    }
    public sealed partial class TrainingTests
    {
        [Test] public void SimpleLampEvidenceTransfersWithHonestActionDescriptions()
        {
            var session=LampSession(); session.Begin();
            while(!session.LampState.ReadyToPower) {
                int step=session.LampState.Step;
                Assert.IsTrue(session.LampSelectTool(session.LampState.Tool));
                while(session.LampState.Step==step) {
                    ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),session.LampState.Practice.UseTargetX,0);
                    Assert.IsTrue(session.LampInput(ToolPracticeAction.Use));
                    while(session.LampState.Step==step && session.LampState.Practice.Using)
                        Assert.IsTrue(session.LampInput(ToolPracticeAction.AdvanceUse,.1f));
                }
            }
            Assert.IsTrue(session.LampPower(true)); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(LampAssemblyAssessment.SimpleRubricVersion,session.Result.rubricVersion);
            Assert.AreEqual("Use the stripper at the marked bands",session.Result.items.Single(i=>i.id.EndsWith("-A1")).description);
            string exact=JsonUtility.ToJson(session.Result);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("SIMPLE-LAMP-TRANSFER",true);
                teacher.Import(db.Export(learner.id),student.id);
                Assert.AreEqual(exact,JsonUtility.ToJson(teacher.StudentHistory(student.id).Single(r=>r.missionId==LampAssemblyAssessment.MissionId)));
                string forged=RewriteTransfer(db.Export(learner.id),payload=> {
                    var record=JsonUtility.FromJson<AttemptRecord>(payload.attempts[1]);
                    record.rubricVersion=LampAssemblyAssessment.RubricVersion; payload.attempts[1]=JsonUtility.ToJson(record);
                });
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(forged));
            }
        }
        [Test] public void LegacyLampRecordsKeepTheirManualDescriptionsAndRubric()
        {
            var session=LampSession(); session.Begin(); LampTestDriver.Complete(session);
            Assert.AreEqual(LampAssemblyAssessment.RubricVersion,session.Result.rubricVersion);
            Assert.AreEqual("Align, grip and pull the stripper",session.Result.items.Single(i=>i.id.EndsWith("-A1")).description);
            string exact=JsonUtility.ToJson(session.Result);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("LEGACY-LAMP-TRANSFER",true); teacher.Import(db.Export(learner.id),student.id);
                Assert.AreEqual(exact,JsonUtility.ToJson(teacher.StudentHistory(student.id).Single(r=>r.missionId==LampAssemblyAssessment.MissionId)));
            }
        }
        [Test] public void SimpleUsePreparationPersistsWithoutTheDuplicateSelectionRehearsal()
        {
            var p=db.CreateLearner("SIMPLE-USE"); var session=new HubTrainingSession(db); session.SelectProfile(p.id); session.OrientationCompleted();
            for(int tool=0;tool<4;tool++) {
                session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(tool);
                do {
                    ToolPracticeTestDriver.Aim(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n),session.ToolPractice.UseTargetX,0);
                    Assert.IsTrue(session.PracticeInput(ToolPracticeAction.Use));
                    while(session.ToolPractice.Using) Assert.IsTrue(session.PracticeInput(ToolPracticeAction.AdvanceUse,.1f));
                } while(!session.ToolPractice.Completed);
                Assert.IsTrue(session.NextTool());
            }
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(db.CurrentToolTeaching(p.id).SimpleUse);
            Assert.IsEmpty(db.History(p.id)); Assert.AreEqual(0,db.RehearsalStep(p.id));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(p.id); Assert.AreEqual(TrainingStage.Ready,session.Stage);
            session.Begin(); Assert.AreEqual(TrainingStage.Assessment,session.Stage);
        }
        [Test] public void LegacyManualTeachingRemainsReplayableAndKeepsItsMeaning()
        {
            var p=db.CreateLearner("LEGACY-MANUAL"); db.CompleteOrientation(p.id); ToolPracticeTestDriver.Complete(db,p.id);
            string path=db.DatabasePath; db.Dispose();
            using(var old=new SQLite.SQLiteConnection(path)) {
                old.Execute("UPDATE LearningEvidence SET Json=replace(Json, ?, ?) WHERE Json LIKE '%hands-on-%'",ToolUsePractice.Version,ToolUsePractice.LegacyVersion);
            }
            db=new TrainingRepository(path);
            Assert.IsTrue(db.CurrentToolTeaching(p.id).Complete); Assert.IsFalse(db.CurrentToolTeaching(p.id).SimpleUse);
        }
    }
}
