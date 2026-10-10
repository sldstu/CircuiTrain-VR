using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class ShortCircuitTestDriver
    {
        public static void CompleteFirst(IHubTrainingSession session)
        {
            if(session.MissionId!=LocationOneAssessment.FirstMissionId) session.SelectMission(LocationOneAssessment.FirstMissionId);
            if(session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.Result) session.Begin();
            LocationOneTestDriver.CompleteBoss(session);
            Assert.IsTrue(session.FirstLampComplete); Assert.AreEqual(TrainingStage.Result,session.Stage);
        }
        public static void CompleteIntroduction(IHubTrainingSession session)
        {
            if(session.MissionId!=LocationOneAssessment.IntroMissionId) session.SelectMission(LocationOneAssessment.IntroMissionId);
            LocationOneTestDriver.CompleteIntroduction(session);
            Assert.AreEqual(TrainingStage.ShortCircuitTeaching,session.Stage); session.ShortDemonstrationCompleted();
            Assert.AreEqual(TrainingStage.ShortCircuitPractice,session.Stage); CompleteBoss(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsTrue(session.IntroductionComplete);
        }
        public static void CompleteBoss(IHubTrainingSession session)
        {
            if(session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.Result) session.Begin();
            if(session.ShortState.SwitchOn) Assert.IsTrue(session.LampPower(false));
            if(!session.ShortState.SourceDisconnected) Assert.IsTrue(session.ShortDisconnectSource());
            if(!session.ShortState.IsolationVerified) {
                Assert.IsTrue(session.ShortSelectIsolationMeter());
                ControlledToolTestDriver.Complete(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n));
                Assert.IsTrue(session.ShortVerifyIsolation());
            }
            if(!session.ShortState.FaultIdentified) Assert.IsTrue(session.ShortIdentifyFault());
            if(!session.ShortState.Location.BridgeComplete) LocationOneTestDriver.CompleteBridge(session);
            if(!session.ShortState.RepairVerified) Assert.IsTrue(session.ShortRepairFault());
            CompleteLampWork(session);
            Assert.IsTrue(session.ShortState.Checked); Assert.IsTrue(session.ShortReconnectSource());
            bool refresher=session.Stage==TrainingStage.Refresher;
            Assert.IsTrue(session.LampPower(true));
            if(refresher) Assert.AreEqual(TrainingStage.Ready,session.Stage); else Assert.IsTrue(session.ShortState.Complete);
        }
        public static void CompleteLampWork(IHubTrainingSession session)
        {
            while(!session.LampState.ReadyToPower) {
                Assert.IsTrue(session.LampSelectTool(session.LampState.Tool)); int step=session.LampState.Step; ToolUsePractice completed=null;
                ToolUsePractice Read()=>completed ?? session.LampState.Practice;
                bool Input(ToolPracticeAction action,float amount) {
                    var before=session.LampState.Practice; bool accepted=session.LampInput(action,amount);
                    if(session.LampState.Step!=step) { before.Apply(action,amount); completed=before; } return accepted;
                }
                ControlledToolTestDriver.Complete(Read,Input);
            }
        }
    }

    public sealed partial class TrainingTests
    {
        HubTrainingSession FreshShortSession(string alias="SHORT-ROUTE")
        {
            var p=db.CreateLearner(alias); var session=new HubTrainingSession(db); session.EnableShortCircuitCampaign(); session.SelectProfile(p.id); return session;
        }
        HubTrainingSession FinalShortSession(string alias="SHORT-FINAL")
        {
            var session=FreshShortSession(alias); ShortCircuitTestDriver.CompleteFirst(session); ShortCircuitTestDriver.CompleteIntroduction(session);
            session.SelectMission(ShortCircuitAssessment.MissionId); session.Begin(); return session;
        }
        [Test] public void NewRouteStartsWithAnUntaughtOrdinaryLampAndKeepsTwoSeparateResults()
        {
            var session=FreshShortSession(); Assert.AreEqual(LocationOneAssessment.FirstMissionId,session.MissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsFalse(db.CurrentToolTeaching(session.LearnerId).Complete);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(LocationOneAssessment.IntroMissionId));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(ShortCircuitAssessment.MissionId));
            ShortCircuitTestDriver.CompleteFirst(session); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(LocationOneAssessment.FirstVersion,session.Result.contentVersion);
            Assert.IsEmpty(db.LearningHistory(session.LearnerId).Where(r=>r.kind.StartsWith("hands-on-")));
            ShortCircuitTestDriver.CompleteIntroduction(session); Assert.AreEqual(1,db.History(session.LearnerId).Length);
            session.SelectMission(ShortCircuitAssessment.MissionId); session.Begin(); ShortCircuitTestDriver.CompleteBoss(session);
            Assert.AreEqual(100,session.Result.score); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual(20,session.Result.items.Length); Assert.IsEmpty(session.Result.failedGates);
            CollectionAssert.AreEqual(new[]{LocationOneAssessment.FirstMissionId,ShortCircuitAssessment.MissionId},db.History(session.LearnerId).Select(a=>a.missionId));
            Assert.AreEqual(0,session.ShortState.BossHealth01); Assert.AreEqual(1,session.ShortState.PlayerHealth01);
            Assert.AreEqual(3,session.ShortState.CompletedMilestones);
        }
        [Test] public void RockerOffAndACompletionButtonCannotReplacePhysicalIsolationAndPractice()
        {
            var session=FinalShortSession(); Assert.IsFalse(session.ShortState.SourceDisconnected);
            Assert.IsTrue(session.LampPower(false)); Assert.IsFalse(session.ShortState.SourceDisconnected);
            Assert.IsFalse(session.ShortVerifyIsolation()); Assert.IsFalse(session.ShortIdentifyFault()); Assert.IsFalse(session.BridgeSelectTool(2));
            Assert.IsTrue(session.ShortDisconnectSource()); Assert.IsFalse(session.ShortVerifyIsolation());
            Assert.IsTrue(session.ShortSelectIsolationMeter()); session.ShortIsolationInput(ToolPracticeAction.BeginControl);
            session.ShortIsolationInput(ToolPracticeAction.ChooseBlackClip); ToolPracticeTestDriver.Aim(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n),0,0);
            session.ShortIsolationInput(ToolPracticeAction.AttachClip); session.SetPaused(true);
            Assert.IsFalse(session.ShortState.IsolationPractice.BlackAttached); Assert.IsFalse(session.ShortState.IsolationVerified); session.SetPaused(false);
            ShortCircuitTestDriver.CompleteBoss(session); Assert.AreEqual(100,session.Result.score);
        }
        [Test] public void PoweringAShortTripsProtectionAndRecoveryCannotEraseTheSafetyGate()
        {
            var session=FinalShortSession(); Assert.IsFalse(session.LampPower(true));
            Assert.IsTrue(session.ShortState.ProtectionTripped); Assert.IsFalse(session.ShortState.SourceDisconnected);
            Assert.AreEqual(.8f,session.ShortState.PlayerHealth01); Assert.AreEqual(1,session.ShortState.SafetyViolations);
            ShortCircuitTestDriver.CompleteBoss(session); Assert.IsTrue(session.ShortState.Complete);
            Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome); Assert.GreaterOrEqual(session.Result.score,60);
            Assert.AreEqual("SHORT-UNSAFE-ENERGIZATION",session.Result.failedGates.Single().id);
            Assert.AreEqual(.8f,session.ShortState.PlayerHealth01); Assert.AreEqual(0,session.ShortState.BossHealth01);
        }
        [Test] public void PlayerCreatedContactsInvalidateRepairAndRequireFreshControlledRepairAndMeterCheck()
        {
            var session=FinalShortSession(); session.ShortDisconnectSource(); session.ShortSelectIsolationMeter();
            ControlledToolTestDriver.Complete(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n)); session.ShortVerifyIsolation(); session.ShortIdentifyFault();
            LocationOneTestDriver.CompleteBridge(session); session.ShortRepairFault(); ShortCircuitTestDriver.CompleteLampWork(session);
            Assert.IsTrue(session.ShortState.Checked); Assert.AreEqual(2,session.ShortState.CompletedMilestones);
            Assert.IsTrue(session.ShortSetFault(ShortCircuitFault.ExposedContact)); Assert.IsFalse(session.ShortState.Checked);
            Assert.AreEqual(1,session.ShortState.CompletedMilestones);
            Assert.AreEqual(.9f,session.ShortState.PlayerHealth01); Assert.IsFalse(session.ShortSetFault(ShortCircuitFault.ExposedContact));
            Assert.AreEqual(1,session.ShortState.FaultsCreated); Assert.IsFalse(session.ShortRepairFault());
            ShortCircuitTestDriver.CompleteBoss(session); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual(95,session.Result.score); Assert.AreEqual(1,session.ShortState.FaultsCreated);
        }
        [Test] public void ReconnectingAPlayerCreatedShortTripsOnceAndStillAllowsAnObservedRepair()
        {
            var session=FinalShortSession(); session.ShortDisconnectSource(); session.ShortSelectIsolationMeter();
            ControlledToolTestDriver.Complete(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n)); session.ShortVerifyIsolation(); session.ShortIdentifyFault();
            LocationOneTestDriver.CompleteBridge(session); session.ShortRepairFault(); ShortCircuitTestDriver.CompleteLampWork(session);
            Assert.IsTrue(session.ShortSetFault(ShortCircuitFault.CrossedContact)); Assert.IsTrue(session.LampPower(true));
            Assert.IsFalse(session.ShortReconnectSource());
            Assert.IsTrue(session.ShortState.ProtectionTripped); Assert.IsFalse(session.ShortState.SourceDisconnected);
            Assert.IsFalse(session.ShortState.IsolationVerified); Assert.AreEqual(.7f,session.ShortState.PlayerHealth01);
            Assert.AreEqual(1,session.ShortState.SafetyViolations); Assert.IsFalse(session.ShortReconnectSource()); Assert.IsFalse(session.LampPower(true));
            Assert.AreEqual(1,session.ShortState.SafetyViolations); Assert.AreEqual(.7f,session.ShortState.PlayerHealth01);
            ShortCircuitTestDriver.CompleteBoss(session); Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome);
            Assert.AreEqual("SHORT-UNSAFE-ENERGIZATION",session.Result.failedGates.Single().id); Assert.IsTrue(session.ShortState.Complete);
        }
        [Test] public void ReconnectingWithRockerOffHasNoShortCurrentUntilItIsSwitchedOn()
        {
            var session=FinalShortSession(); Assert.IsFalse(session.ShortState.SwitchOn);
            Assert.IsTrue(session.ShortDisconnectSource()); Assert.IsFalse(session.ShortReconnectSource());
            Assert.IsFalse(session.ShortState.SwitchOn); Assert.IsFalse(session.ShortState.ProtectionTripped);
            Assert.AreEqual(1,session.ShortState.SafetyViolations);
            Assert.IsFalse(session.LampPower(true)); Assert.IsTrue(session.ShortState.SwitchOn);
            Assert.IsTrue(session.ShortState.ProtectionTripped); Assert.AreEqual(1,session.ShortState.SafetyViolations);
            Assert.IsTrue(session.ShortDisconnectSource()); Assert.IsTrue(session.ShortState.SwitchOn);
            ShortCircuitTestDriver.CompleteBoss(session); Assert.IsTrue(session.ShortState.Complete);
        }
        [TestCase(ShortCircuitFault.LooseConnection)] [TestCase(ShortCircuitFault.OpenCircuit)]
        public void LooseAndOpenConnectionsDoNotPretendToBeShortCircuitTrips(ShortCircuitFault fault)
        {
            var session=FinalShortSession(); session.ShortDisconnectSource(); session.ShortSelectIsolationMeter();
            ControlledToolTestDriver.Complete(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n)); session.ShortVerifyIsolation(); session.ShortIdentifyFault();
            Assert.IsTrue(session.ShortSetFault(fault)); Assert.IsFalse(session.ShortReconnectSource());
            Assert.IsFalse(session.ShortState.ProtectionTripped); Assert.AreEqual(fault,session.ShortState.Fault);
            Assert.IsFalse(session.ShortState.Location.Lamp.Lit); Assert.IsTrue(session.ShortState.Cue.Contains(fault==ShortCircuitFault.LooseConnection ? "loose":"open"));
            ShortCircuitTestDriver.CompleteBoss(session); Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome);
        }
        [Test] public void FaultRefresherAndInterruptedAttemptsReplayAfterRestart()
        {
            var session=FinalShortSession(); session.Submit(); session.Begin(); session.Submit(); Assert.IsTrue(session.NeedsRefresher);
            Assert.Throws<InvalidOperationException>(()=>session.Begin()); session.BeginRefresher(); session.ShortDisconnectSource();
            string id=session.LearnerId; db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var next=new HubTrainingSession(db); next.EnableShortCircuitCampaign(); next.SelectProfile(id); next.SelectMission(ShortCircuitAssessment.MissionId);
            Assert.AreEqual(TrainingStage.Refresher,next.Stage); Assert.IsTrue(next.ShortState.SourceDisconnected);
            ShortCircuitTestDriver.CompleteBoss(next); Assert.AreEqual(TrainingStage.Ready,next.Stage); Assert.IsFalse(next.NeedsRefresher);
            next.Begin(); next.ShortDisconnectSource(); var recovered=new HubTrainingSession(db); recovered.EnableShortCircuitCampaign(); recovered.SelectProfile(id);
            Assert.AreEqual(AttemptOutcome.Invalid,recovered.Result.outcome); Assert.AreEqual(ShortCircuitAssessment.MissionId,recovered.MissionId);
        }
        [Test] public void NewCourseTransferRejectsMissingDemonstrationPracticeAndInitialTaskEvidence()
        {
            var session=FinalShortSession(); ShortCircuitTestDriver.CompleteBoss(session);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("CURRENT-SHORT",true); string json=db.Export(session.LearnerId);
                Assert.AreEqual(2,teacher.Import(json,student.id).added); Assert.AreEqual(2,teacher.Import(json,student.id).unchanged);
                Assert.AreEqual(JsonUtility.ToJson(session.Result),JsonUtility.ToJson(teacher.StudentHistory(student.id).Last()));
                foreach(var kind in new[]{"current-short-action","current-location-action","current-location-completed"}) {
                    string bad=RewriteTransfer(json,p=>p.learning=p.learning.Where(row=>JsonUtility.FromJson<LearningRecord>(row).kind!=kind).ToArray());
                    Assert.Throws<InvalidDataException>(()=>teacher.Preview(bad));
                }
                string missingFirst=RewriteTransfer(json,p=>p.attempts=p.attempts.Where(row=>JsonUtility.FromJson<AttemptRecord>(row).missionId!=LocationOneAssessment.FirstMissionId).ToArray());
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(missingFirst));
            }
        }
        [Test] public void FailedDurableFaultLessonCompletionDoesNotUnlockTheBoss()
        {
            var session=FreshShortSession(); ShortCircuitTestDriver.CompleteFirst(session); session.SelectMission(LocationOneAssessment.IntroMissionId);
            LocationOneTestDriver.CompleteIntroduction(session); session.ShortDemonstrationCompleted();
            session.ShortDisconnectSource(); session.ShortSelectIsolationMeter(); ControlledToolTestDriver.Complete(()=>session.ShortState.IsolationPractice,(a,n)=>session.ShortIsolationInput(a,n));
            session.ShortVerifyIsolation(); session.ShortIdentifyFault(); LocationOneTestDriver.CompleteBridge(session); session.ShortRepairFault();
            ShortCircuitTestDriver.CompleteLampWork(session); session.ShortReconnectSource();
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectCurrentIntroComplete BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%current-location-completed%' BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.LampPower(true)); Assert.IsFalse(session.IntroductionComplete); Assert.IsFalse(session.ShortState.Complete);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectCurrentIntroComplete");
            Assert.IsTrue(session.LampPower(true)); Assert.IsTrue(session.IntroductionComplete);
        }
    }
}
