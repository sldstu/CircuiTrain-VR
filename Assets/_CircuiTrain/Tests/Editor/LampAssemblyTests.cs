using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class LampTestDriver
    {
        public static void Operation(IHubTrainingSession session)
        {
            int step=session.LampState.Step,tool=session.LampState.Tool;
            Assert.IsTrue(session.LampSelectTool(tool));
            int phases=tool==1 ? 2:1;
            for(int phase=0;phase<phases;phase++) {
                ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),phase==1 ? .65f:0,0);
                Assert.IsTrue(session.LampInput(ToolPracticeAction.Engage));
                for(int i=0;i<10;i++) Assert.IsTrue(session.LampInput(ToolPracticeAction.Operate,.1f));
                if(tool==2) ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),.65f,0);
                if(tool==3) for(int i=0;i<10;i++) Assert.IsTrue(session.LampInput(ToolPracticeAction.Pull,.1f));
                Assert.IsTrue(session.LampInput(ToolPracticeAction.Release));
                Assert.AreEqual(phase<phases-1 ? step:step+1,session.LampState.Step);
            }
        }
        public static void Complete(IHubTrainingSession session)
        {
            while(!session.LampState.ReadyToPower) Operation(session);
            Assert.IsTrue(session.LampPower(true));
        }
    }

    public sealed partial class TrainingTests
    {
        HubTrainingSession LampSession()
        {
            if(!db.HasPassed(learner.id,HubToolsAssessment.MissionId)) { var first=db.Start(learner.id); Perfect(first); db.Finish(first,EndReason.Submitted); }
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.SelectMission(LampAssemblyAssessment.MissionId);
            Assert.IsTrue(session.IsLampMission); return session;
        }
        [Test] public void LampUsesAllFourToolsOnSevenOperationsThenExplicitPower()
        {
            var session=LampSession(); Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.AreEqual(0,db.SafetyLearningStep(learner.id));
            session.Begin();
            for(int i=0;i<LampAssemblyAssessment.Tools.Length;i++) {
                Assert.AreEqual(LampAssemblyAssessment.Tools[i],session.LampState.Tool);
                Assert.IsFalse(session.LampState.Practice.Selected); Assert.IsFalse(session.LampState.Lit);
                LampTestDriver.Operation(session);
            }
            Assert.IsTrue(session.LampState.ReadyToPower); Assert.IsFalse(session.LampState.Lit); Assert.AreEqual(TrainingStage.Assessment,session.Stage);
            Assert.IsTrue(session.LampPower(true)); Assert.AreEqual(TrainingStage.Result,session.Stage); Assert.IsTrue(session.LampState.Lit);
            Assert.AreEqual(100,session.Result.score); Assert.AreEqual(20,session.Result.items.Length); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual(LampAssemblyAssessment.Version,session.Result.contentVersion); Assert.IsEmpty(session.Result.failedGates);
            Assert.IsFalse(session.LampPower(true)); Assert.IsFalse(session.LampInput(ToolPracticeAction.Release));
        }
        [Test] public void LampWrongToolAndPrematurePowerAreRecordedWithoutProgressOrLight()
        {
            var session=LampSession(); session.Begin();
            Assert.IsFalse(session.LampSelectTool(0)); Assert.IsFalse(session.LampPower(true));
            Assert.AreEqual(2,session.Snapshot.events.Count); Assert.AreEqual(0,session.LampState.Step); Assert.IsFalse(session.LampState.Lit);
            Assert.IsFalse(session.LampState.Practice.Selected);
            LampTestDriver.Complete(session); Assert.AreEqual(90,session.Result.score); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual(0,Item(session.Result,"S4")); Assert.AreEqual(2.5f,Item(session.Result,"P5")); Assert.AreEqual(2.5f,Item(session.Result,"A5"));
        }
        [Test] public void LampBoundedInputSelectionAndReleaseCannotBeSkipped()
        {
            var session=LampSession(); session.Begin();
            Assert.IsFalse(session.LampInput(ToolPracticeAction.Operate,.1f)); Assert.IsFalse(session.LampInput(ToolPracticeAction.Engage));
            int count=session.Snapshot.events.Count;
            Assert.IsFalse(session.LampInput(ToolPracticeAction.Pull,1)); Assert.IsFalse(session.LampInput(ToolPracticeAction.Pull,float.NaN));
            Assert.AreEqual(count,session.Snapshot.events.Count);
            Assert.IsTrue(session.LampSelectTool(3));
            ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),0,0);
            session.LampInput(ToolPracticeAction.Engage); session.LampInput(ToolPracticeAction.Operate,.1f);
            session.LampInput(ToolPracticeAction.Release); Assert.AreEqual(0,session.LampState.Step);
            LampTestDriver.Operation(session); Assert.AreEqual(1,session.LampState.Step); Assert.IsFalse(session.LampState.Practice.Selected);
        }
        [Test] public void LampPauseAndFocusCancellationNeverCompleteEarnedButUnreleasedAction()
        {
            var session=LampSession(); session.Begin(); session.LampSelectTool(3);
            ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),0,0);
            session.LampInput(ToolPracticeAction.Engage);
            for(int i=0;i<10;i++) session.LampInput(ToolPracticeAction.Operate,.1f);
            for(int i=0;i<10;i++) session.LampInput(ToolPracticeAction.Pull,.1f);
            Assert.AreEqual(1,session.LampState.Practice.Progress);
            session.SetPaused(true); Assert.AreEqual(0,session.LampState.Step); Assert.IsFalse(session.LampState.Practice.Engaged);
            int count=session.Snapshot.events.Count; Assert.IsFalse(session.LampInput(ToolPracticeAction.Release)); Assert.AreEqual(count,session.Snapshot.events.Count);
            session.SetPaused(false); Assert.IsFalse(session.LampInput(ToolPracticeAction.Release));
            LampTestDriver.Operation(session); Assert.AreEqual(1,session.LampState.Step);
        }
        [Test] public void LampExposedStateIsACopyAndFailedInputWriteDoesNotPublishProgress()
        {
            var session=LampSession(); session.Begin(); session.LampState.Practice.Select(3);
            Assert.IsFalse(session.LampState.Practice.Selected);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectLampActive BEFORE INSERT ON ActiveRuns BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.LampSelectTool(3)); Assert.IsFalse(session.LampState.Practice.Selected);
            Assert.IsEmpty(session.Snapshot.events); Assert.IsEmpty(db.Active(learner.id).events);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectLampActive");
            Assert.IsTrue(session.LampSelectTool(3));
        }
        [Test] public void LampFinalSaveFailureFreezesExactPowerEvidenceUntilSaveRetry()
        {
            var session=LampSession(); session.Begin(); while(!session.LampState.ReadyToPower) LampTestDriver.Operation(session);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectLampResult BEFORE INSERT ON Attempts BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.LampPower(true)); Assert.IsTrue(session.SavePending); Assert.IsTrue(session.Paused); Assert.IsTrue(session.LampState.Lit);
            int count=session.Snapshot.events.Count; Assert.IsFalse(session.LampPower(false)); Assert.IsFalse(session.LampCancel());
            session.SetPaused(false); Assert.IsTrue(session.Paused); Assert.AreEqual(count,session.Snapshot.events.Count);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectLampResult");
            session.Submit(EndReason.Abandoned); Assert.AreEqual(EndReason.Submitted,session.Result.reason); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(1,session.Result.events.Count(e=>e.action==TrainingAction.LampPower && e.value=="on"));
        }
        [Test] public void LampIncompleteCircuitCannotPassAndInterruptedWorkRemainsInvalid()
        {
            var session=LampSession(); session.Begin(); while(!session.LampState.ReadyToPower) LampTestDriver.Operation(session);
            session.Submit(); Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome); Assert.AreEqual("TRAINER-INCOMPLETE",session.Result.failedGates.Single().id);
            session.Begin(); LampTestDriver.Operation(session);
            var recovered=new HubTrainingSession(db); recovered.SelectProfile(learner.id);
            Assert.AreEqual(AttemptOutcome.Invalid,recovered.Result.outcome); Assert.AreEqual(1,recovered.LampState.Step);
            Assert.AreEqual(session.Snapshot.events.Count,recovered.Result.events.Length); Assert.IsTrue(recovered.IsLampMission);
        }
        [Test] public void LampRefresherRepeatsRealCircuitAndRestoresPartialProgress()
        {
            var session=LampSession(); session.Begin(); session.Submit(); session.Begin(); session.Submit(); Assert.IsTrue(session.NeedsRefresher);
            Assert.Throws<InvalidOperationException>(()=>session.Begin()); session.BeginRefresher(); Assert.AreEqual(TrainingStage.Refresher,session.Stage);
            LampTestDriver.Operation(session); Assert.AreEqual(1,session.LampState.Step);
            var resumed=new HubTrainingSession(db); resumed.SelectProfile(learner.id); resumed.SelectMission(LampAssemblyAssessment.MissionId);
            Assert.AreEqual(TrainingStage.Refresher,resumed.Stage); Assert.AreEqual(1,resumed.LampState.Step);
            LampTestDriver.Complete(resumed); Assert.AreEqual(TrainingStage.Ready,resumed.Stage); Assert.IsFalse(resumed.NeedsRefresher);
            Assert.AreEqual(1,db.LearningHistory(learner.id).Count(r=>r.kind=="lamp-refresher-completed"));
            resumed.Begin(); Assert.AreEqual(0,resumed.LampState.Step); resumed.LampSelectTool(3);
            var interrupted=new HubTrainingSession(db); interrupted.SelectProfile(learner.id); Assert.IsFalse(interrupted.NeedsRefresher);
            interrupted.Begin(); interrupted.Submit(); Assert.IsTrue(interrupted.NeedsRefresher);
        }
        [Test] public void HistoricalMenuRefresherCannotGrantNewLampRetry()
        {
            var session=LampSession(); session.Begin(); session.Submit(); session.Begin(); session.Submit();
            db.StartSafetyRefresher(learner.id);
            foreach(var step in ToolSafetyLearning.Steps) Assert.IsTrue(db.SafetyPractice(learner.id,step.Action,step.Target,step.Value,true));
            Assert.IsTrue(session.NeedsRefresher); Assert.Throws<InvalidOperationException>(()=>session.Begin());
        }
        [Test] public void LampRefresherCompletionAndRetryGrantCommitAtomically()
        {
            var session=LampSession(); session.BeginRefresher(); while(!session.LampState.ReadyToPower) LampTestDriver.Operation(session);
            int count=db.LearningHistory(learner.id).Length;
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectLampLearning BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%lamp-refresher-completed%' BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.LampPower(true)); Assert.IsFalse(session.LampState.Lit); Assert.IsFalse(db.LampRefresher(learner.id).Lit);
            Assert.AreEqual(count,db.LearningHistory(learner.id).Length);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectLampLearning");
            Assert.IsTrue(session.LampPower(true));
        }
        [Test] public void LampAndHistoricalM2TransferRetainExactIndependentVersions()
        {
            var session=LampSession(); session.Begin(); LampTestDriver.Complete(session); string lamp=JsonUtility.ToJson(session.Result);
            var old=db.Start(learner.id,missionId:LampAssemblyAssessment.MissionId); old.contentVersion=ToolSafetyAssessment.Version;
            old.Append(TrainingAction.ReadRequirements); string legacy=JsonUtility.ToJson(db.Finish(old,EndReason.Submitted));
            session.BeginRefresher(); LampTestDriver.Complete(session);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("LAMP-TRANSFER",true); var json=db.Export(learner.id);
                Assert.AreEqual(3,teacher.Import(json,student.id).added); Assert.AreEqual(3,teacher.Import(json,student.id).unchanged);
                var results=teacher.StudentHistory(student.id);
                Assert.AreEqual(lamp,JsonUtility.ToJson(results.Single(r=>r.contentVersion==LampAssemblyAssessment.Version)));
                Assert.AreEqual(legacy,JsonUtility.ToJson(results.Single(r=>r.contentVersion==ToolSafetyAssessment.Version)));
                Assert.IsTrue(teacher.StudentLearning(student.id).Any(r=>r.kind=="lamp-refresher-completed"));
            }
        }
        [TestCase("skip-input")] [TestCase("oversized-input")] [TestCase("after-light")] [TestCase("forged-refresher")]
        public void LampTransferRejectsFabricatedOperationOrRetryEvidence(string defect)
        {
            var session=LampSession(); session.Begin(); LampTestDriver.Complete(session); session.BeginRefresher(); LampTestDriver.Complete(session);
            string json=RewriteTransfer(db.Export(learner.id),payload=> {
                if(defect=="forged-refresher") {
                    payload.learning=payload.learning.Where(row=>JsonUtility.FromJson<LearningRecord>(row).kind!="lamp-refresher-action").ToArray(); return;
                }
                var record=JsonUtility.FromJson<AttemptRecord>(payload.attempts[1]); var events=record.events.ToList();
                if(defect=="skip-input") events.RemoveAll(e=>e.action==TrainingAction.LampInput && e.target=="Pull");
                if(defect=="oversized-input") events.First(e=>e.action==TrainingAction.LampInput).value="1";
                if(defect=="after-light") events.Add(new EvidenceEvent {id=Guid.NewGuid().ToString("N"),utc=DateTime.UtcNow.ToString("O"),action=TrainingAction.LampPower,target="switch",value="off"});
                for(int i=0;i<events.Count;i++) events[i].sequence=i+1;
                record.events=events.ToArray(); payload.attempts[1]=JsonUtility.ToJson(record);
            });
            using(var teacher=Teacher()) Assert.Throws<InvalidDataException>(()=>teacher.Preview(json));
        }
    }
}
