using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class LocationOneTestDriver
    {
        public static void CompleteIntroduction(IHubTrainingSession session)
        {
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            while(session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Practice || session.Stage==TrainingStage.Demonstration) {
                if(session.Stage==TrainingStage.Teaching) session.BeginDemonstration();
                if(session.Stage==TrainingStage.Demonstration) session.DemonstrationCompleted();
                session.PracticeChoice(session.Lesson);
                ControlledToolTestDriver.Complete(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n)); Assert.IsTrue(session.NextTool());
            }
            while(session.LocationSymbolIndex<4) {
                session.LocationSymbolDemonstrated(); Assert.IsTrue(session.ConfirmLocationSymbol(session.LocationSymbolIndex));
            }
            session.BridgeDemonstrationCompleted(); CompleteBridge(session); ControlledToolTestDriver.CompleteLamp(session);
        }
        public static void CompleteBridge(IHubTrainingSession session)
        {
            Assert.IsTrue(session.BridgeSelectTool(2)); ControlledToolTestDriver.Complete(()=>session.BridgeState,(a,n)=>session.BridgeInput(a,n));
        }
        public static void CompleteBoss(IHubTrainingSession session)
        {
            CompleteBridge(session); ControlledToolTestDriver.CompleteLamp(session);
        }
    }
    public sealed partial class TrainingTests
    {
        HubTrainingSession LocationIntroductionSession(string name="LOCATION-ONE")
        {
            var session=PreparedManualSession(name); session.EnableLocationOneCampaign();
            Assert.AreEqual(LocationOneAssessment.IntroMissionId,session.MissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); session.OrientationCompleted();
            Assert.AreEqual(TrainingStage.SymbolTeaching,session.Stage); return session;
        }
        static void CompleteSymbolsAndBridgeDemo(IHubTrainingSession session)
        {
            for(int part=0;part<4;part++) {
                Assert.AreEqual(TrainingStage.SymbolTeaching,session.Stage); Assert.AreEqual(part,session.LocationSymbolIndex);
                Assert.IsFalse(session.ConfirmLocationSymbol(part)); session.LocationSymbolDemonstrated();
                Assert.AreEqual(TrainingStage.SymbolPractice,session.Stage);
                Assert.IsFalse(session.ConfirmLocationSymbol((part+1)%4)); Assert.AreEqual(part,session.LocationSymbolIndex);
                Assert.IsTrue(session.ConfirmLocationSymbol(part));
            }
            Assert.AreEqual(TrainingStage.BridgeDemonstration,session.Stage);
            Assert.IsFalse(session.BridgeSelectTool(2)); session.BridgeDemonstrationCompleted();
            Assert.AreEqual(TrainingStage.BridgePractice,session.Stage);
        }
        static void CompleteLocationBridge(IHubTrainingSession session)
        {
            Assert.IsTrue(session.IsBridgePractice); Assert.IsTrue(session.BridgeSelectTool(2));
            ControlledToolTestDriver.Complete(()=>session.BridgeState,(a,n)=>session.BridgeInput(a,n));
            Assert.IsTrue(session.LocationState.BridgeComplete); Assert.IsFalse(session.IsBridgePractice);
        }
        HubTrainingSession LocationBossSession(string name="LOCATION-BOSS")
        {
            var session=LocationIntroductionSession(name); CompleteSymbolsAndBridgeDemo(session); CompleteLocationBridge(session);
            Assert.AreEqual(TrainingStage.GuidedLamp,session.Stage); ControlledToolTestDriver.CompleteLamp(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); session.SelectMission(LocationOneAssessment.BossMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); session.Begin(); return session;
        }
        [Test] public void ReducedIntroductionRequiresObservedSymbolsBridgeAndAllManualToolsWithoutAScore()
        {
            var p=db.CreateLearner("NEW-INTRO"); var session=new HubTrainingSession(db); session.EnableLocationOneCampaign(); session.SelectProfile(p.id);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(LocationOneAssessment.BossMissionId));
            Assert.Throws<InvalidOperationException>(()=>db.Start(p.id,missionId:LocationOneAssessment.IntroMissionId));
            session.OrientationCompleted();
            for(int tool=0;tool<4;tool++) {
                Assert.AreEqual(TrainingStage.Teaching,session.Stage); session.BeginDemonstration(); session.DemonstrationCompleted();
                Assert.IsFalse(session.NextTool()); session.PracticeChoice(tool);
                ControlledToolTestDriver.Complete(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n)); Assert.IsTrue(session.NextTool());
            }
            CompleteSymbolsAndBridgeDemo(session); Assert.IsFalse(session.LampSelectTool(3));
            CompleteLocationBridge(session); ControlledToolTestDriver.CompleteLamp(session);
            Assert.IsTrue(session.IntroductionComplete); Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            Assert.IsNull(session.Result); Assert.IsEmpty(db.History(p.id));
            Assert.AreEqual(1,db.LearningHistory(p.id).Count(r=>r.kind=="location-intro-completed"));
        }
        [Test] public void MadameShortUsesOneNewVersionedResultAndNineObservedObjectives()
        {
            var session=LocationBossSession(); Assert.AreEqual(1,session.LocationState.BossHealth01);
            Assert.AreEqual(0,session.LocationState.ObjectivesCompleted); Assert.IsFalse(session.LampSelectTool(3));
            CompleteLocationBridge(session); Assert.AreEqual(1,session.LocationState.ObjectivesCompleted);
            ControlledToolTestDriver.CompleteLamp(session);
            var result=session.Result; Assert.AreEqual(TrainingStage.Result,session.Stage);
            Assert.AreEqual(LocationOneAssessment.BossMissionId,result.missionId); Assert.AreEqual(LocationOneAssessment.Version,result.contentVersion);
            Assert.AreEqual(LocationOneAssessment.RubricVersion,result.rubricVersion); Assert.AreEqual(LocationOneAssessment.FixtureVersion,result.fixtureVersion);
            Assert.AreEqual(100,result.score); Assert.AreEqual(25,result.task); Assert.AreEqual(25,result.procedure); Assert.AreEqual(25,result.accuracy); Assert.AreEqual(25,result.safety);
            Assert.AreEqual(AttemptOutcome.Passed,result.outcome); Assert.IsEmpty(result.failedGates); Assert.AreEqual(20,result.items.Length);
            Assert.AreEqual(9,session.LocationState.ObjectivesCompleted); Assert.AreEqual(0,session.LocationState.BossHealth01);
            Assert.AreEqual(1,db.History(session.LearnerId).Length);
            Assert.IsFalse(result.events.Any(e=>e.action==TrainingAction.ReportUnknownState || e.action==TrainingAction.SetAsideUnknownState || e.action==TrainingAction.SafetyAnswer));
        }
        [Test] public void IntroductionAndPhysicalRetryPracticeSurviveRestartWithoutOldScoresUnlockingBoss()
        {
            var session=LocationIntroductionSession(); CompleteSymbolsAndBridgeDemo(session); session.BridgeSelectTool(2); session.BridgeInput(ToolPracticeAction.BeginControl);
            ToolPracticeTestDriver.Aim(()=>session.BridgeState,(a,n)=>session.BridgeInput(a,n),0,0); session.BridgeInput(ToolPracticeAction.GripHold);
            string id=session.LearnerId; db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var resumed=new HubTrainingSession(db); resumed.EnableLocationOneCampaign(); resumed.SelectProfile(id);
            Assert.AreEqual(TrainingStage.Orientation,resumed.Stage); resumed.OrientationCompleted(); Assert.AreEqual(TrainingStage.BridgePractice,resumed.Stage);
            Assert.AreEqual(1,resumed.BridgeState.Grip); resumed.LampCancel(); Assert.IsFalse(resumed.BridgeState.Selected); Assert.IsFalse(resumed.LocationState.BridgeComplete);
            CompleteLocationBridge(resumed); ControlledToolTestDriver.CompleteLamp(resumed); resumed.SelectMission(LocationOneAssessment.BossMissionId);
            resumed.Begin(); resumed.Submit(); resumed.Begin(); resumed.Submit(); Assert.IsTrue(resumed.NeedsRefresher);
            Assert.Throws<InvalidOperationException>(()=>resumed.Begin()); resumed.BeginRefresher(); CompleteLocationBridge(resumed);
            var next=new HubTrainingSession(db); next.EnableLocationOneCampaign(); next.SelectProfile(id); next.SelectMission(LocationOneAssessment.BossMissionId);
            Assert.AreEqual(TrainingStage.Refresher,next.Stage); Assert.IsTrue(next.LocationState.BridgeComplete);
            ControlledToolTestDriver.CompleteLamp(next); Assert.AreEqual(TrainingStage.Ready,next.Stage); Assert.IsFalse(next.NeedsRefresher);
            Assert.AreEqual(2,db.History(id).Length); next.Begin(); Assert.IsFalse(next.LocationState.BridgeComplete);
        }
        [Test] public void BridgeRejectsAutomaticUseAndPauseDoesNotCreditAnUnreleasedGrip()
        {
            var session=LocationBossSession(); Assert.IsTrue(session.BridgeSelectTool(2));
            int count=session.Snapshot.events.Count; Assert.IsFalse(session.BridgeInput(ToolPracticeAction.Use)); Assert.IsFalse(session.BridgeInput(ToolPracticeAction.AimX,1));
            Assert.AreEqual(count,session.Snapshot.events.Count);
            session.BridgeInput(ToolPracticeAction.BeginControl); ToolPracticeTestDriver.Aim(()=>session.BridgeState,(a,n)=>session.BridgeInput(a,n),0,0);
            session.BridgeInput(ToolPracticeAction.GripHold); ToolPracticeTestDriver.Aim(()=>session.BridgeState,(a,n)=>session.BridgeInput(a,n),.65f,0);
            session.BridgeInput(ToolPracticeAction.LockTarget); Assert.IsFalse(session.LocationState.BridgeComplete);
            session.SetPaused(true); Assert.IsFalse(session.BridgeState.Selected); Assert.IsFalse(session.LocationState.BridgeComplete);
            session.SetPaused(false); Assert.IsFalse(session.BridgeInput(ToolPracticeAction.GripRelease));
            CompleteLocationBridge(session); ControlledToolTestDriver.CompleteLamp(session); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
        }
        [Test] public void IncompleteTrainerCannotPassEvenWithAHighNumericScoreAndInterruptionsAreInvalid()
        {
            var session=LocationBossSession(); CompleteLocationBridge(session);
            // Complete every tool action, but leave the switch off.
            var run=session.Snapshot;
            var local=LocationOneAssessment.State(run.events);
            while(!local.Lamp.ReadyToPower) {
                int step=local.Lamp.Step,tool=local.Lamp.Tool;
                run.Append(TrainingAction.LampSelectTool,HubToolsAssessment.ToolIds[tool]); local=LocationOneAssessment.State(run.events);
                ToolUsePractice completed=null;
                ToolUsePractice Read()=>completed ?? local.Lamp.Practice;
                bool Input(ToolPracticeAction a,float n) {
                    var previous=local.Lamp.Practice.Copy(); run.Append(TrainingAction.LampInput,a.ToString(),n.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
                    local=LocationOneAssessment.State(run.events); if(local.Lamp.Step!=step) { previous.Apply(a,n); completed=previous; } return true;
                }
                ControlledToolTestDriver.Complete(Read,Input);
            }
            db.SaveActive(run); var failed=db.Finish(run,EndReason.Submitted);
            Assert.GreaterOrEqual(failed.score,60); Assert.AreEqual(AttemptOutcome.Failed,failed.outcome); Assert.AreEqual("SHORT-TRAINER-INCOMPLETE",failed.failedGates.Single().id);
            var next=new HubTrainingSession(db); next.EnableLocationOneCampaign(); next.SelectProfile(session.LearnerId); next.SelectMission(LocationOneAssessment.BossMissionId); next.Begin(); next.BridgeSelectTool(2);
            var recovered=new HubTrainingSession(db); recovered.EnableLocationOneCampaign(); recovered.SelectProfile(session.LearnerId);
            Assert.AreEqual(AttemptOutcome.Invalid,recovered.Result.outcome); Assert.AreEqual(LocationOneAssessment.BossMissionId,recovered.MissionId);
        }
        [Test] public void BossTransferIncludesUnscoredIntroductionAndRejectsFabricatedCompletion()
        {
            var session=LocationBossSession(); CompleteLocationBridge(session); ControlledToolTestDriver.CompleteLamp(session);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("SHORT-TRANSFER",true); string json=db.Export(session.LearnerId);
                Assert.AreEqual(1,teacher.Import(json,student.id).added); Assert.AreEqual(1,teacher.Import(json,student.id).unchanged);
                Assert.AreEqual(JsonUtility.ToJson(session.Result),JsonUtility.ToJson(teacher.StudentHistory(student.id).Single()));
                Assert.IsTrue(teacher.StudentLearning(student.id).Any(r=>r.kind=="location-intro-completed"));
                string bad=RewriteTransfer(json,p=>p.learning=p.learning.Where(row=>JsonUtility.FromJson<LearningRecord>(row).kind!="location-intro-action").ToArray());
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(bad));
                bad=RewriteTransfer(json,p=>p.learning=p.learning.Where(row=>JsonUtility.FromJson<LearningRecord>(row).missionId!=LocationOneAssessment.IntroMissionId).ToArray());
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(bad));
            }
        }
        [Test] public void FailedDurableIntroCompletionDoesNotPublishLampOrBossUnlock()
        {
            var session=LocationIntroductionSession(); CompleteSymbolsAndBridgeDemo(session); CompleteLocationBridge(session);
            // Reach the final switch through the same complete manual operations used by the player.
            var intercepted=false;
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("CREATE TRIGGER RejectIntroComplete BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%location-intro-completed%' BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            try { ControlledToolTestDriver.CompleteLamp(session); }
            catch(SQLite.SQLiteException) { intercepted=true; }
            Assert.IsTrue(intercepted); Assert.IsFalse(session.IntroductionComplete); Assert.IsFalse(session.LampState.Lit);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectIntroComplete");
            Assert.IsTrue(session.LampPower(true)); Assert.IsTrue(session.IntroductionComplete);
        }
        [Test] public void HistoricalAssistedCourseIsUpgradedAppendOnlyWhileManualCourseIsReused()
        {
            Assert.IsFalse(db.CurrentToolTeaching(learner.id).ManualPrepared);
            var oldLearning=db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray();
            var session=new HubTrainingSession(db); session.EnableLocationOneCampaign(); session.SelectProfile(learner.id); session.OrientationCompleted();
            Assert.AreEqual(TrainingStage.Teaching,session.Stage); Assert.AreEqual(0,session.Lesson);
            CollectionAssert.AreEqual(oldLearning,db.LearningHistory(learner.id).Take(oldLearning.Length).Select(JsonUtility.ToJson).ToArray());
            Assert.AreEqual(1,db.LearningHistory(learner.id).Count(r=>r.kind=="hands-on-reset"));
            LocationOneTestDriver.CompleteIntroduction(session); Assert.IsTrue(db.CurrentToolTeaching(learner.id).ManualPrepared);
            var resumed=new HubTrainingSession(db); resumed.EnableLocationOneCampaign(); resumed.SelectProfile(learner.id); resumed.OrientationCompleted();
            Assert.AreEqual(TrainingStage.IntroductionComplete,resumed.Stage);
            Assert.AreEqual(1,db.LearningHistory(learner.id).Count(r=>r.kind=="hands-on-reset"));
        }
    }
}
