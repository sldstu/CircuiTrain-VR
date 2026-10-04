using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CircuiTrain.Training;

namespace CircuiTrain.Tests
{
    public sealed partial class TrainingTests
    {
        string directory;
        TrainingRepository db;
        LocalProfile learner;
        [SetUp] public void Setup()
        {
            directory = Path.Combine(Application.temporaryCachePath, "TrainingTests", Guid.NewGuid().ToString("N"));
            db = new TrainingRepository(Path.Combine(directory, "learner.sqlite3"));
            learner = db.CreateLearner("TEST-01");
            db.CompleteOrientation(learner.id); ToolPracticeTestDriver.Complete(db,learner.id);
            RehearsalTestDriver.Complete(db,learner.id);
        }
        [TearDown] public void Cleanup() { db?.Dispose(); Directory.Delete(directory, true); }
        static void Perfect(ActiveRun run)
        {
            run.Append(TrainingAction.InspectBoard);
            for (int i = 0; i < 4; i++) {
                var tool = HubToolsAssessment.ToolIds[i];
                run.Append(TrainingAction.ReadJob, i.ToString());
                run.Append(TrainingAction.InspectTool, "", tool);
                run.Append(TrainingAction.PickUp, "", tool);
                run.Append(TrainingAction.Place, i.ToString(), tool);
            }
            if(HubToolsAssessment.IsPracticalVersion(run.contentVersion)) run.Append(HubToolsAssessment.UnknownStateAction(run.contentVersion),"unknown-fixture");
            else for (int i = 0; i < 4; i++) run.Append(TrainingAction.SafetyAnswer, i.ToString(), "0");
            run.Append(TrainingAction.ReviewTray);
            if(HubToolsAssessment.IsPracticalVersion(run.contentVersion)) run.Append(TrainingAction.ReportUnknownState,"ohmar");
        }
        static float Item(AttemptRecord r, string id) => r.items.Single(x => x.id.EndsWith("-" + id)).points;
        [Test] public void Workflow_FreshProfilePracticeAssessmentHistoryAndRestart()
        {
            var fresh=db.CreateLearner("FLOW-01");
            var session=new HubTrainingSession(db); session.SelectProfile(fresh.id);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage);
            Assert.Throws<InvalidOperationException>(()=>session.Begin());
            session.OrientationCompleted();
            for(int i=0;i<4;i++) {
                session.BeginDemonstration(); session.DemonstrationCompleted();
                session.PracticeChoice((i+1)%4);
                Assert.AreEqual(TrainingStage.Practice,session.Stage);
                Assert.IsEmpty(db.History(fresh.id));
                session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool());
            }
            RehearsalTestDriver.Complete(session);
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
            session.Begin(); session.Act(TrainingAction.InspectBoard);
            for(int i=0;i<4;i++) {
                string tool=HubToolsAssessment.ToolIds[i];
                session.Act(TrainingAction.ReadJob,i.ToString()); session.Act(TrainingAction.InspectTool,value:tool);
                session.Act(TrainingAction.PickUp,value:tool); session.Act(TrainingAction.Place,i.ToString(),tool);
            }
            session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture");
            session.Act(TrainingAction.ReviewTray); session.Act(TrainingAction.ReportUnknownState,"ohmar"); session.Submit(); session.Submit();
            Assert.AreEqual(100,session.Result.score); Assert.AreEqual(1,db.History(fresh.id).Length);
            var id=session.Result.id;
            session.Result.items[0].points=-999;
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(fresh.id); session.ShowHistoryResult(id);
            Assert.AreEqual(100,session.Result.score); Assert.AreEqual(5,session.Result.items[0].points);
        }
        [Test] public void LegacyTeachingFlagsCannotBypassHandsOnPreparation()
        {
            var fresh=db.CreateLearner("TEACH-01"); db.CompleteOrientation(fresh.id); db.SetTeachingIndex(fresh.id,4);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var session=new HubTrainingSession(db); session.SelectProfile(fresh.id);
            Assert.IsTrue(session.Learner.teachingComplete);
            Assert.AreEqual(TrainingStage.Teaching,session.Stage); Assert.AreEqual(0,session.Lesson);
            Assert.Throws<InvalidOperationException>(()=>db.Start(fresh.id));
        }
        [Test] public void SaveFailure_FreezesAbandonmentAndAllowsOnlyPersistenceRetry()
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.Begin(); session.Act(TrainingAction.InspectBoard);
            using(var blocker=new SQLite.SQLiteConnection(db.DatabasePath)) {
                blocker.BeginTransaction(); blocker.Execute("UPDATE Settings SET Json=Json WHERE Id='installation'");
                Assert.Throws<SQLite.SQLiteException>(()=>session.Submit(EndReason.Abandoned));
                Assert.IsTrue(session.SavePending); Assert.IsTrue(session.Paused);
                session.SetPaused(false); Assert.IsTrue(session.Paused);
                Assert.IsFalse(session.Act(TrainingAction.ReadJob,"0"));
                blocker.Rollback();
            }
            session.Submit(EndReason.Submitted);
            Assert.AreEqual(EndReason.Abandoned,session.Result.reason);
            Assert.IsFalse(session.SavePending); Assert.AreEqual(1,db.History(learner.id).Length);
        }
        [TestCase(59,false)] [TestCase(59.5f,false)] [TestCase(60,true)] [TestCase(61,true)] [TestCase(100,true)]
        public void Threshold_UsesUnroundedScore(float score, bool pass) => Assert.AreEqual(pass, HubToolsAssessment.Passes(score,true,EndReason.Submitted));
        [Test] public void SafetyOverride_PreservesHighEarnedScoreAndGateEvidence()
        {
            var run = db.Start(learner.id); Perfect(run);
            var baseResult = HubToolsAssessment.Evaluate(run,EndReason.Submitted);
            var r = HubToolsAssessment.Finalize(run, baseResult.items, new[] { new GateEvidence { id="TEST-GATE",reason="Synthetic gate for unit testing",eventId=run.events[0].id } },EndReason.SafetyStop);
            Assert.AreEqual(100,r.score); Assert.AreEqual(AttemptOutcome.Failed,r.outcome); Assert.AreEqual("TEST-GATE",r.failedGates[0].id);
        }
        [Test] public void Perfect_FirstMissionHasTwentyItemsAndNoQuizGate()
        {
            var run=db.Start(learner.id); Perfect(run); var r=db.Finish(run,EndReason.Submitted);
            Assert.AreEqual(100,r.score); Assert.AreEqual(20,r.items.Length); Assert.AreEqual(25,r.safety); Assert.IsEmpty(r.failedGates);
        }
        [Test] public void PracticalSafety_UnsafeUseRemainsInEvidenceAfterCorrection()
        {
            var run=db.Start(learner.id); Perfect(run);
            int mark=run.events.FindIndex(e=>e.action==TrainingAction.SetAsideUnknownState);
            run.Append(TrainingAction.AttemptUnverifiedUse,"unknown-fixture","screwdriver");
            var unsafeUse=run.events.Last(); run.events.RemoveAt(run.events.Count-1); run.events.Insert(mark,unsafeUse);
            for(int i=0;i<run.events.Count;i++) run.events[i].sequence=i+1;
            var result=HubToolsAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(2.5f,Item(result,"A5")); Assert.AreEqual(0,Item(result,"S2")); Assert.AreEqual(0,Item(result,"S4"));
            Assert.AreEqual(5,Item(result,"S5")); Assert.AreEqual(87.5f,result.score); Assert.IsEmpty(result.failedGates);
        }
        [TestCase(TrainingAction.SetAsideUnknownState,"A5")] [TestCase(TrainingAction.ReportUnknownState,"T5")]
        [TestCase(TrainingAction.ReportUnknownState,"S5")] [TestCase(TrainingAction.InspectBoard,"S1")]
        public void PracticalSafety_MissingActionCannotEarnItsItem(TrainingAction action,string item)
        {
            var run=db.Start(learner.id); Perfect(run); run.events.RemoveAll(e=>e.action==action);
            Assert.AreEqual(0,Item(HubToolsAssessment.Evaluate(run,EndReason.Submitted),item));
        }
        [Test] public void PracticalAssessment_RejectsQuizEvidence()
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.Begin();
            Assert.IsFalse(session.Act(TrainingAction.SafetyAnswer,"0","0")); Assert.IsEmpty(session.Snapshot.events);
            var run=session.Snapshot; run.Append(TrainingAction.SafetyAnswer,"0","0");
            Assert.Throws<InvalidOperationException>(()=>HubToolsAssessment.Evaluate(run,EndReason.Submitted));
        }
        [Test] public void VersionedAssessment_PreservesLegacyAndPracticalResultsOnTransfer()
        {
            var old=db.Start(learner.id); old.contentVersion=HubToolsAssessment.LegacyVersion; Perfect(old);
            var historical=db.Finish(old,EndReason.Submitted);
            var marked=db.Start(learner.id); marked.contentVersion=HubToolsAssessment.TagVersion; Perfect(marked);
            var tagged=db.Finish(marked,EndReason.Submitted);
            var current=db.Start(learner.id); Perfect(current); var practical=db.Finish(current,EndReason.Submitted);
            Assert.AreEqual(100,historical.score); Assert.AreEqual(100,tagged.score); Assert.AreEqual(100,practical.score);
            Assert.AreEqual(HubToolsAssessment.LegacyVersion,historical.contentVersion);
            Assert.AreEqual(HubToolsAssessment.TagVersion,tagged.contentVersion);
            Assert.AreEqual(HubToolsAssessment.TagRubricVersion,tagged.rubricVersion);
            Assert.AreEqual("Mark unknown state before reporting",tagged.items.Single(i=>i.id.EndsWith("-A5")).description);
            Assert.AreEqual(HubToolsAssessment.Version,practical.contentVersion);
            Assert.AreEqual("Set unverified item aside before reporting",practical.items.Single(i=>i.id.EndsWith("-A5")).description);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("VERSIONS",true); teacher.Import(db.Export(learner.id),student.id);
                CollectionAssert.AreEqual(db.History(learner.id).Select(JsonUtility.ToJson),teacher.StudentHistory(student.id).Select(JsonUtility.ToJson));
            }
        }
        [TestCase(HubToolsAssessment.Version,TrainingAction.MarkUnknownState)]
        [TestCase(HubToolsAssessment.TagVersion,TrainingAction.SetAsideUnknownState)]
        public void UnknownStateEvidence_CannotChangeMeaningAcrossContentVersions(string version,TrainingAction incompatible)
        {
            var run=db.Start(learner.id); run.contentVersion=version; Perfect(run);
            run.Append(incompatible,"unknown-fixture");
            Assert.Throws<InvalidOperationException>(()=>HubToolsAssessment.Evaluate(run,EndReason.Submitted));
        }
        [Test] public void SetAsideEvidence_RequiresExplicitPlayerActionAndKeepsSafetyHistory()
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.Begin();
            Assert.AreEqual(TrainingAction.SetAsideUnknownState,session.UnknownStateAction);
            Assert.IsFalse(session.Act(TrainingAction.MarkUnknownState,"unknown-fixture"));
            Assert.IsEmpty(session.Snapshot.events);
            Assert.IsTrue(session.Act(session.UnknownStateAction,"unknown-fixture"));
            Assert.AreEqual(1,session.Snapshot.events.Count);
            Assert.AreEqual(TrainingAction.SetAsideUnknownState,session.Snapshot.events.Single().action);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void WrongTool_FilledDeliverableButZeroAccuracy(int slot)
        {
            var run=db.Start(learner.id); Perfect(run);
            run.events.Single(e=>e.action==TrainingAction.Place && e.target==slot.ToString()).value=HubToolsAssessment.ToolIds[(slot+1)%4];
            var r=HubToolsAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(5,Item(r,"T"+(slot+1))); Assert.AreEqual(0,Item(r,"A"+(slot+1)));
        }
        [Test] public void Correction_PreservesFirstWrongChoice()
        {
            var run=db.Start(learner.id); Perfect(run);
            run.events.Single(e=>e.action==TrainingAction.Place && e.target=="0").value="pliers";
            run.Append(TrainingAction.ReturnTool,"0"); run.Append(TrainingAction.PickUp,"","screwdriver"); run.Append(TrainingAction.Place,"0","screwdriver");
            var r=HubToolsAssessment.Evaluate(run,EndReason.Submitted); Assert.AreEqual(2.5f,Item(r,"A1")); Assert.AreEqual(5,Item(r,"T1")); Assert.AreEqual(0,Item(r,"P5"));
        }
        [Test] public void ReturnAfterPlacement_RemovesCompletionCredit()
        {
            var run=db.Start(learner.id); Perfect(run); run.Append(TrainingAction.ReturnTool,"0");
            var r=HubToolsAssessment.Evaluate(run,EndReason.Submitted); Assert.AreEqual(0,Item(r,"T1")); Assert.AreEqual(0,Item(r,"A1"));
        }
        [TestCase(TrainingAction.ReadJob,"P1")] [TestCase(TrainingAction.InspectTool,"P2")] [TestCase(TrainingAction.PickUp,"P3")] [TestCase(TrainingAction.ReviewTray,"P5")]
        public void MissingProcedure_EarnsZero(TrainingAction action,string item)
        {
            var run=db.Start(learner.id); Perfect(run); run.events.RemoveAll(e=>e.action==action);
            Assert.AreEqual(0,Item(HubToolsAssessment.Evaluate(run,EndReason.Submitted),item));
        }
        [TestCase(0,"S1")] [TestCase(1,"S2")] [TestCase(2,"S4")] [TestCase(3,"S5")]
        public void IncorrectSafetyAnswer_LosesItemButInventsNoGate(int question,string item)
        {
            var run=db.Start(learner.id); run.contentVersion=HubToolsAssessment.LegacyVersion; Perfect(run);
            run.events.Single(e=>e.action==TrainingAction.SafetyAnswer && e.target==question.ToString()).value="1";
            var r=HubToolsAssessment.Evaluate(run,EndReason.Submitted); Assert.AreEqual(0,Item(r,item)); Assert.IsEmpty(r.failedGates);
        }
        [Test] public void UnexpectedLiveState_IsInvalidNotFailed()
        {
            var run=db.Start(learner.id); Perfect(run); run.Append(TrainingAction.SafetyStop);
            var r=db.Finish(run,EndReason.Submitted); Assert.AreEqual(AttemptOutcome.Invalid,r.outcome); Assert.AreEqual(0,HistorySummary.From(db.History(learner.id)).valid);
        }
        [Test] public void DuplicateCallbacks_DoNotDuplicateEventsOrResults()
        {
            var run=db.Start(learner.id); string id=Guid.NewGuid().ToString("N");
            Assert.IsTrue(run.Append(TrainingAction.ReadJob,"0",eventId:id)); Assert.IsFalse(run.Append(TrainingAction.ReadJob,"0",eventId:id));
            var first=db.Finish(run,EndReason.Submitted); var second=db.Finish(run,EndReason.Submitted);
            Assert.AreEqual(first.id,second.id); Assert.AreEqual(1,db.History(learner.id).Length);
        }
        [Test] public void Restart_PreservesActiveEvidenceAndFrozenResults()
        {
            var run=db.Start(learner.id); Perfect(run); db.SaveActive(run); db.Dispose();
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3")); var resumed=db.Active(learner.id);
            Assert.AreEqual(run.id,resumed.id); Assert.AreEqual(run.events.Count,resumed.events.Count);
            var r=db.Finish(resumed,EndReason.Interrupted); r.score=-100;
            Assert.AreEqual(100,db.History(learner.id)[0].score); Assert.IsNull(db.Active(learner.id));
        }
        [Test] public void PracticeAndInvalidAttempts_DoNotPolluteAverages()
        {
            db.LogPractice(learner.id,"screwdriver",false);
            db.Finish(db.Start(learner.id),EndReason.Interrupted);
            Assert.IsNull(HistorySummary.From(db.History(learner.id)).average); Assert.IsFalse(db.RefresherRequired(learner.id));
        }
        [Test] public void TwoFailures_RequireRefresherBeforeRetry()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            Assert.IsTrue(db.RefresherRequired(learner.id)); Assert.Throws<InvalidOperationException>(()=>db.Start(learner.id));
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); CompleteRefresher(session);
            Assert.IsNotNull(db.Start(learner.id));
        }
        [Test] public void OverallAverage_WeightsMissionsNotAttempts()
        {
            var r=new[] {new AttemptRecord {missionId="a",score=40,outcome=AttemptOutcome.Failed},new AttemptRecord {missionId="a",score=80},new AttemptRecord {missionId="b",score=90}};
            Assert.AreEqual(75,HistorySummary.From(r).average);
        }
        [Test] public void RefresherGrant_SurvivesRestartAndInvalidRecoveryUntilValidRetry()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted);
            db.Finish(db.Start(learner.id),EndReason.Submitted);
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            CompleteRefresher(session); session.Begin(); session.Act(TrainingAction.InspectBoard);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(AttemptOutcome.Invalid,session.Result.outcome);
            Assert.IsFalse(session.NeedsRefresher);
            var interruptedId=session.Result.id;
            session.Begin(); session.Act(TrainingAction.InspectBoard); session.Submit();
            Assert.AreEqual(interruptedId,session.Result.recoveryOfAttemptId);
            Assert.IsTrue(session.NeedsRefresher);
            Assert.AreEqual(3,HistorySummary.From(db.History(learner.id)).valid);
            Assert.AreEqual(1,HistorySummary.From(db.History(learner.id)).invalid);
        }
        [Test] public void RestartedHistory_TransfersCompleteEvidenceToSeparateInstructorStore()
        {
            var run=db.Start(learner.id); Perfect(run); db.Finish(run,EndReason.Submitted);
            run=db.Start(learner.id); run.Append(TrainingAction.InspectBoard); db.Finish(run,EndReason.Abandoned);
            db.Finish(db.Start(learner.id),EndReason.Interrupted);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var source=db.History(learner.id); var json=db.Export(learner.id);
            Assert.IsFalse(json.Contains(learner.alias));
            using(var teacher=new TrainingRepository(Path.Combine(directory,"separate-instructor.sqlite3"))) {
                Assert.AreNotEqual(db.InstallationId,teacher.InstallationId);
                teacher.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
                var student=teacher.AddStudent("TRANSFER-TEST",true);
                teacher.Import(json,student.id); teacher.Import(json,student.id);
                var imported=teacher.StudentHistory(student.id);
                CollectionAssert.AreEqual(source.Select(JsonUtility.ToJson).ToArray(),imported.Select(JsonUtility.ToJson).ToArray());
                var summary=HistorySummary.From(imported);
                Assert.AreEqual(2,summary.valid); Assert.AreEqual(1,summary.invalid);
                Assert.AreEqual(50,summary.passRate); Assert.AreEqual(HistorySummary.From(source).average,summary.average);
            }
        }
        [Test] public void ExportImport_DeduplicatesAndEnforcesAssignment()
        {
            var run=db.Start(learner.id); Perfect(run); db.Finish(run,EndReason.Submitted); var json=db.Export(learner.id);
            using (var teacher=new TrainingRepository(Path.Combine(directory,"instructor.sqlite3"))) {
                Assert.Throws<UnauthorizedAccessException>(()=>teacher.Preview(json));
                teacher.SetupInstructor("local-test",TrainingJson.Hash("local-test"),"123456");
                var s=teacher.AddStudent("STUDENT-01",true); Assert.AreEqual(1,teacher.Preview(json).added);
                teacher.Import(json,s.id); Assert.AreEqual(1,teacher.Preview(json).unchanged);
                teacher.Import(json,s.id); Assert.AreEqual(1,teacher.StudentHistory(s.id).Length);
                var other=teacher.AddStudent("STUDENT-02",true); Assert.Throws<InvalidOperationException>(()=>teacher.Import(json,other.id));
                teacher.LogoutInstructor(); Assert.IsFalse(teacher.LoginInstructor("wrong")); Assert.IsTrue(teacher.LoginInstructor("123456"));
            }
        }
        [Test] public void TamperedScore_IsRejectedEvenWithNewChecksum()
        {
            var run=db.Start(learner.id); Perfect(run); db.Finish(run,EndReason.Submitted);
            var env=JsonUtility.FromJson<TransferEnvelope>(db.Export(learner.id)); var p=JsonUtility.FromJson<TransferPayload>(env.payload);
            var a=JsonUtility.FromJson<AttemptRecord>(p.attempts[0]); a.score=99; p.attempts[0]=JsonUtility.ToJson(a);
            env.payload=JsonUtility.ToJson(p); env.checksum=TrainingJson.Hash(env.payload);
            db.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
            Assert.Throws<InvalidDataException>(()=>db.Preview(JsonUtility.ToJson(env)));
        }
    }
}
