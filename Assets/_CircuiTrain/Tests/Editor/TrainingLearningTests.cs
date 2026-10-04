using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    public sealed partial class TrainingTests
    {
        HubTrainingSession TeachFresh(out LocalProfile p)
        {
            p=db.CreateLearner("LEARNING-TEST");
            var session=new HubTrainingSession(db); session.SelectProfile(p.id); session.OrientationCompleted();
            for(int i=0;i<4;i++) {
                session.BeginDemonstration(); session.DemonstrationCompleted();
                session.PracticeChoice((i+1)%4); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool());
            }
            RehearsalTestDriver.Complete(session);
            return session;
        }
        static void CompleteRefresher(HubTrainingSession session)
        {
            session.BeginRefresher();
            for(int guard=0;guard<30 && session.Stage==TrainingStage.Refresher;guard++) RefresherAction(session);
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
        }
        static void RefresherAction(HubTrainingSession session)
        {
            string slot=session.RefresherTool.ToString(), tool=HubToolsAssessment.ToolIds[session.RefresherTool];
            bool accepted=false;
            switch(session.RefresherStep) {
                case 0: case 3: accepted=session.Act(TrainingAction.PickUp,value:tool); break;
                case 1: case 4: accepted=session.Act(TrainingAction.Place,slot,tool); break;
                case 2: accepted=session.Act(TrainingAction.ReturnTool,slot); break;
                case 5: accepted=session.Act(session.UnknownStateAction,"unknown-fixture"); break;
                case 6: accepted=session.Act(TrainingAction.ReviewTray); break;
                case 7: accepted=session.Act(TrainingAction.ReportUnknownState,"ohmar"); break;
            }
            Assert.IsTrue(accepted);
        }
        void RewriteLocalLearning(Func<LearningRecord,bool> matches,Action<LearningRecord> change)
        {
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                foreach(var record in db.LearningHistory(learner.id).Where(matches)) {
                    change(record);
                    raw.Execute("UPDATE LearningEvidence SET Json=? WHERE Id=?",JsonUtility.ToJson(record),record.id);
                }
        }
        [Test] public void HistoricalTagRefresher_ResumesWithoutRelabellingItsSavedActions()
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.BeginRefresher();
            for(int guard=0;guard<30 && session.RefresherStep!=5;guard++) RefresherAction(session);
            Assert.AreEqual(5,session.RefresherStep);
            RewriteLocalLearning(r=>r.kind.StartsWith("practical-refresher-",StringComparison.Ordinal),r=>r.contentVersion=HubToolsAssessment.TagVersion);
            var oldRows=db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray();
            session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(5,session.RefresherStep); Assert.AreEqual(TrainingAction.MarkUnknownState,session.UnknownStateAction);
            Assert.IsFalse(session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture"));
            RefresherAction(session); RefresherAction(session); RefresherAction(session);
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
            CollectionAssert.AreEqual(oldRows,db.LearningHistory(learner.id).Take(oldRows.Length).Select(JsonUtility.ToJson).ToArray());
            var records=db.LearningHistory(learner.id).Where(r=>r.kind.StartsWith("practical-refresher-",StringComparison.Ordinal)).ToArray();
            Assert.IsTrue(records.All(r=>r.contentVersion==HubToolsAssessment.TagVersion));
            Assert.IsTrue(records.Any(r=>r.action==TrainingAction.MarkUnknownState));
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("TAG-REFRESHER",true); teacher.Import(db.Export(learner.id),student.id);
                CollectionAssert.AreEqual(db.LearningHistory(learner.id).Select(JsonUtility.ToJson),teacher.StudentLearning(student.id).Select(JsonUtility.ToJson));
            }
        }
        [Test] public void HistoricalTagRehearsal_ResumesWithoutGrantingNewSetAsideEvidence()
        {
            // The shared setup completed the current rehearsal; replay its historical equivalent.
            RewriteLocalLearning(r=>r.kind=="workshop-action" || r.kind=="workshop-completed",r=> {
                r.contentVersion=WorkshopRehearsal.TagVersion;
                if(r.action==TrainingAction.SetAsideUnknownState) { r.action=TrainingAction.MarkUnknownState; r.target="mark-unknown"; }
            });
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                foreach(var record in db.LearningHistory(learner.id).Where(r=>r.kind=="workshop-completed" || r.kind=="workshop-action" && (r.target=="mark-unknown" || r.target=="review-tray" || r.target=="report-unknown")))
                    raw.Execute("DELETE FROM LearningEvidence WHERE Id=?",record.id);
            Assert.AreEqual(8,db.RehearsalStep(learner.id));
            var oldRows=db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray();
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(TrainingStage.WorkstationRehearsal,session.Stage);
            Assert.AreEqual(TrainingAction.MarkUnknownState,session.UnknownStateAction);
            Assert.IsFalse(session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture"));
            Assert.IsTrue(session.Act(session.UnknownStateAction,"unknown-fixture"));
            Assert.IsTrue(session.Act(TrainingAction.ReviewTray)); Assert.IsTrue(session.Act(TrainingAction.ReportUnknownState,"ohmar"));
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
            CollectionAssert.AreEqual(oldRows,db.LearningHistory(learner.id).Take(oldRows.Length).Select(JsonUtility.ToJson).ToArray());
            using(var teacher=Teacher()) Assert.Greater(teacher.Preview(db.Export(learner.id)).learningAdded,0);
        }
        [Test] public void PracticalRefresher_RejectsMixedVersionCompletionOnImport()
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); CompleteRefresher(session);
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                int index=Array.FindIndex(p.learning,row=>JsonUtility.FromJson<LearningRecord>(row).kind=="practical-refresher-completed");
                var record=JsonUtility.FromJson<LearningRecord>(p.learning[index]); record.contentVersion=HubToolsAssessment.TagVersion;
                p.learning[index]=JsonUtility.ToJson(record);
            });
            using(var teacher=Teacher()) Assert.Throws<InvalidDataException>(()=>teacher.Preview(json));
        }
        [Test] public void HistoricalTagRetryPermission_IsRetainedAndConsumedOnce()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                raw.Execute("INSERT INTO RefresherGrants VALUES(?,?)",learner.id+":"+HubToolsAssessment.TagVersion,DateTime.UtcNow.ToString("O"));
            Assert.IsFalse(db.RefresherRequired(learner.id));
            db.Finish(db.Start(learner.id),EndReason.Interrupted); Assert.IsFalse(db.RefresherRequired(learner.id));
            db.Finish(db.Start(learner.id),EndReason.Submitted); Assert.IsTrue(db.RefresherRequired(learner.id));
            Assert.AreEqual(1,db.LearningHistory(learner.id).Count(r=>r.kind=="retry-consumed"));
        }
        [Test] public void LearningWorkflow_RecordsPreparationAndRetryLifecycleWithoutScoringPractice()
        {
            var session=TeachFresh(out var p);
            var events=db.LearningHistory(p.id);
            Assert.Greater(events.Length,28);
            Assert.AreEqual(4,events.Count(e=>e.kind=="hands-on-demonstration"));
            Assert.AreEqual(8,events.Count(e=>e.kind=="hands-on-selection"));
            Assert.AreEqual("workshop-completed",events.Last().kind);
            Assert.IsEmpty(db.History(p.id));
            session.Begin(); session.Submit(); session.Begin(); session.Submit();
            Assert.IsTrue(session.NeedsRefresher);
            var frozen=db.History(p.id).Select(JsonUtility.ToJson).ToArray();
            Assert.AreEqual(session.Result.id,db.LearningHistory(p.id).Single(e=>e.kind=="refresher-required").attemptId);
            CompleteRefresher(session);
            var length=db.LearningHistory(p.id).Length; session.FinishRefresher(true);
            Assert.AreEqual(length,db.LearningHistory(p.id).Length);
            CollectionAssert.AreEqual(frozen,db.History(p.id).Select(JsonUtility.ToJson).ToArray());
            events=db.LearningHistory(p.id);
            Assert.AreEqual(1,events.Count(e=>e.kind=="practical-refresher-started"));
            Assert.AreEqual(23,events.Count(e=>e.kind=="practical-refresher-action"));
            Assert.AreEqual(1,events.Count(e=>e.kind=="practical-refresher-completed"));
            Assert.IsFalse(events.Any(e=>e.kind=="refresher-purpose" || e.kind=="refresher-transfer" || e.kind=="refresher-safety"));
            Assert.AreEqual(1,events.Count(e=>e.kind=="retry-granted"));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(p.id);
            Assert.IsFalse(session.NeedsRefresher); session.Begin(); session.Submit(EndReason.Interrupted);
            Assert.IsFalse(db.LearningHistory(p.id).Any(e=>e.kind=="retry-consumed"));
            session.Begin(); session.Submit();
            Assert.AreEqual(1,db.LearningHistory(p.id).Count(e=>e.kind=="retry-consumed"));
            Assert.IsTrue(session.NeedsRefresher);
            CollectionAssert.AreEqual(Enumerable.Range(1,db.LearningHistory(p.id).Length).ToArray(),db.LearningHistory(p.id).Select(e=>e.sequence).ToArray());
        }
        [Test] public void LearningRefresherRequirement_CanFollowAPassWhenMissionAverageRemainsLow()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); CompleteRefresher(session);
            var run=db.Start(learner.id); Perfect(run); var passed=db.Finish(run,EndReason.Submitted);
            Assert.AreEqual(AttemptOutcome.Passed,passed.outcome); Assert.IsTrue(db.RefresherRequired(learner.id));
            Assert.AreEqual(passed.id,db.LearningHistory(learner.id).Last(e=>e.kind=="refresher-required").attemptId);
            using(var teacher=Teacher()) Assert.Greater(teacher.Preview(db.Export(learner.id)).learningAdded,0);
        }
        [Test] public void Learning_WriteFailureCannotCommitOrientationWithoutEvidence()
        {
            var p=db.CreateLearner("ATOMIC-PREPARATION");
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                raw.Execute("CREATE TRIGGER RejectLearning BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%orientation-completed%' BEGIN SELECT RAISE(ABORT,'simulated preparation write failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>db.CompleteOrientation(p.id));
            Assert.IsFalse(db.Profile(p.id).orientationComplete); Assert.IsFalse(db.Profile(p.id).teachingComplete);
            Assert.AreEqual(0,db.Profile(p.id).teachingIndex);
            Assert.IsEmpty(db.LearningHistory(p.id));
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) {
                Assert.AreEqual(0,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM Practice WHERE LearnerId=?",p.id));
                Assert.AreEqual(0,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM RefresherGrants WHERE Id=?",p.id));
            }
        }
        [Test] public void LearningMigration_ObservesLegacyFlagsWithoutInventingOldCompletions()
        {
            db.LogPractice(learner.id,"SAFE.HAZARD",true); var p=db.Profile(learner.id);
            string path=db.DatabasePath; db.Dispose();
            using(var old=new SQLite.SQLiteConnection(path)) {
                old.Execute("INSERT INTO RefresherGrants VALUES(?,?)",p.id,DateTime.UtcNow.ToString("O"));
                old.Execute("DROP TABLE LearningEvidence"); old.Execute("PRAGMA user_version=2");
            }
            db=new TrainingRepository(path);
            var observed=db.LearningHistory(p.id);
            CollectionAssert.AreEqual(new[]{"legacy-orientation","legacy-teaching","legacy-retry-permission"},observed.Select(e=>e.kind).ToArray());
            Assert.IsTrue(observed.All(e=>e.contentVersion=="legacy-unknown"));
            Assert.AreEqual(JsonUtility.ToJson(p),JsonUtility.ToJson(db.Profile(p.id)));
            db.Dispose(); db=new TrainingRepository(path);
            CollectionAssert.AreEqual(observed.Select(JsonUtility.ToJson).ToArray(),db.LearningHistory(p.id).Select(JsonUtility.ToJson).ToArray());
            using(var raw=new SQLite.SQLiteConnection(path)) Assert.AreEqual(1,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM Practice"));
        }
        [Test] public void PracticalRefresher_RestoresHeldToolAndRequiresPhysicalHandover()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.BeginRefresher();
            session.RefresherChoice(0); session.FinishRefresher(true);
            Assert.AreEqual(0,session.RefresherStep); Assert.IsTrue(session.NeedsRefresher);
            Assert.Throws<InvalidOperationException>(()=>db.LogPractice(learner.id,"SAFE.HAZARD",true,true));
            Assert.IsFalse(session.Act(TrainingAction.ReportUnknownState,"ohmar"));
            RefresherAction(session); RefresherAction(session); RefresherAction(session); RefresherAction(session);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(TrainingStage.Refresher,session.Stage); Assert.AreEqual(4,session.RefresherStep);
            Assert.AreEqual(0,session.SelectedTool); Assert.AreEqual(-1,session.Assignments()[0]);
            for(int guard=0;guard<30 && session.RefresherStep!=7;guard++) RefresherAction(session);
            Assert.AreEqual(7,session.RefresherStep); Assert.IsTrue(session.NeedsRefresher);
            var reviewed=db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray();
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            session=new HubTrainingSession(db); session.SelectProfile(learner.id);
            Assert.AreEqual(TrainingStage.Refresher,session.Stage); Assert.AreEqual(7,session.RefresherStep);
            Assert.IsTrue(session.NeedsRefresher);
            CollectionAssert.AreEqual(reviewed,db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray());
            Assert.Throws<InvalidOperationException>(()=>session.Begin());
            Assert.IsTrue(session.Act(TrainingAction.ReportUnknownState,"ohmar"));
            Assert.IsFalse(session.NeedsRefresher); Assert.AreEqual(TrainingStage.Ready,session.Stage);
            Assert.AreEqual(2,db.History(learner.id).Length);
        }
        [Test] public void PracticalRefresher_FinalHandoverAndGrantRollBackTogetherOnSaveFailure()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); session.BeginRefresher();
            for(int guard=0;guard<30 && session.RefresherStep!=7;guard++) RefresherAction(session);
            Assert.AreEqual(7,session.RefresherStep); int count=db.LearningHistory(learner.id).Length;
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                raw.Execute("CREATE TRIGGER RejectLearning BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%retry-granted%' BEGIN SELECT RAISE(ABORT,'simulated grant write failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.Act(TrainingAction.ReportUnknownState,"ohmar"));
            Assert.AreEqual(count,db.LearningHistory(learner.id).Length); Assert.AreEqual(7,session.RefresherStep);
            Assert.AreEqual(7,db.PracticalRefresher(learner.id).Step); Assert.IsTrue(session.NeedsRefresher);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath)) raw.Execute("DROP TRIGGER RejectLearning");
            RefresherAction(session); Assert.IsFalse(session.NeedsRefresher);
        }
        [TestCase("missing-action")] [TestCase("false-completion")]
        public void PracticalRefresher_RejectsForgedCompletionOnImport(string defect)
        {
            var session=new HubTrainingSession(db); session.SelectProfile(learner.id); CompleteRefresher(session);
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                int index=Array.FindIndex(p.learning,row=>JsonUtility.FromJson<LearningRecord>(row).kind=="practical-refresher-action");
                if(defect=="missing-action") p.learning=p.learning.Where((row,i)=>i!=index).ToArray();
                else {
                    var record=JsonUtility.FromJson<LearningRecord>(p.learning[index]);
                    record.kind="practical-refresher-completed"; record.target=""; record.outcome=""; record.actionTarget=""; record.actionValue="";
                    p.learning[index]=JsonUtility.ToJson(record);
                }
            });
            using(var teacher=Teacher()) Assert.Throws<InvalidDataException>(()=>teacher.Preview(json));
        }
        [Test] public void LegacyRetryGrant_DoesNotSkipCurrentPracticalRefresher()
        {
            db.Finish(db.Start(learner.id),EndReason.Submitted); db.Finish(db.Start(learner.id),EndReason.Submitted);
            using(var raw=new SQLite.SQLiteConnection(db.DatabasePath))
                raw.Execute("INSERT INTO RefresherGrants VALUES(?,?)",learner.id,DateTime.UtcNow.ToString("O"));
            Assert.IsTrue(db.RefresherRequired(learner.id)); Assert.Throws<InvalidOperationException>(()=>db.Start(learner.id));
        }
        [Test] public void LearningTransfer_MergesIncrementallyAndNeverChangesLocalEligibility()
        {
            var session=TeachFresh(out var p); string first=db.Export(p.id); int initialLearningCount=db.LearningHistory(p.id).Length;
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("LEARNING-STUDENT",true); var local=teacher.CreateLearner("LOCAL-UNPREPARED");
                Assert.AreEqual(initialLearningCount,teacher.Preview(first).learningAdded); teacher.Import(first,student.id);
                session.Begin(); session.Submit(); session.Begin(); session.Submit(); CompleteRefresher(session);
                string next=db.Export(p.id); Assert.AreEqual(initialLearningCount,teacher.Preview(next).learningUnchanged);
                teacher.Import(next,student.id); teacher.Import(next,student.id); teacher.Import(first,student.id);
                CollectionAssert.AreEqual(db.LearningHistory(p.id).Select(JsonUtility.ToJson).ToArray(),teacher.StudentLearning(student.id).Select(JsonUtility.ToJson).ToArray());
                Assert.IsFalse(teacher.Profile(local.id).teachingComplete); Assert.IsEmpty(teacher.LearningHistory(local.id));
                var other=teacher.AddStudent("UNASSIGNED-LEARNER",true); Assert.IsEmpty(teacher.StudentLearning(other.id));
                teacher.LogoutInstructor(); Assert.Throws<UnauthorizedAccessException>(()=>teacher.StudentLearning(student.id));
            }
        }
        [TestCase("owner")] [TestCase("source")] [TestCase("version")] [TestCase("kind")]
        [TestCase("time")] [TestCase("duplicate-id")] [TestCase("duplicate-sequence")] [TestCase("missing-parent")] [TestCase("missing-field")]
        public void LearningTransfer_RejectsMalformedEvidenceBeforeAssignment(string defect)
        {
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                var e=JsonUtility.FromJson<LearningRecord>(p.learning[0]);
                if(defect=="owner") e.learnerId=Guid.NewGuid().ToString("N");
                if(defect=="source") e.installationId=Guid.NewGuid().ToString("N");
                if(defect=="version") e.contentVersion="future";
                if(defect=="kind") e.kind="automatic-pass";
                if(defect=="time") e.utc="yesterday";
                if(defect=="missing-parent") { e.kind="retry-consumed"; e.attemptId=Guid.NewGuid().ToString("N"); }
                p.learning[0]=JsonUtility.ToJson(e);
                if(defect=="duplicate-id") p.learning=new[]{p.learning[0],p.learning[0]};
                if(defect=="duplicate-sequence") { e.id=Guid.NewGuid().ToString("N"); p.learning=new[]{p.learning[0],JsonUtility.ToJson(e)}; }
                if(defect=="missing-field") p.learning=null;
            });
            if(defect=="missing-field") {
                var env=JsonUtility.FromJson<TransferEnvelope>(json); env.payload=env.payload.Replace(",\"learning\":[]","");
                env.checksum=TrainingJson.Hash(env.payload); json=JsonUtility.ToJson(env);
            }
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("REJECT-LEARNING",true);
                Assert.Throws<InvalidDataException>(()=>teacher.Import(json,student.id));
                Assert.IsTrue(string.IsNullOrEmpty(teacher.Roster().Single().transferId)); Assert.IsEmpty(teacher.StudentLearning(student.id));
            }
        }
        [TestCase("outcome")] [TestCase("action")] [TestCase("target")] [TestCase("version")]
        public void RehearsalTransfer_RejectsInconsistentActionsBeforeAssignment(string defect)
        {
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                int index=Array.FindIndex(p.learning,row=>JsonUtility.FromJson<LearningRecord>(row).kind=="workshop-action");
                var record=JsonUtility.FromJson<LearningRecord>(p.learning[index]);
                if(defect=="outcome") record.outcome="retry";
                if(defect=="action") record.action=TrainingAction.SafetyStop;
                if(defect=="target") record.target="unknown-step";
                if(defect=="version") record.contentVersion="hub-tools-01.1";
                p.learning[index]=JsonUtility.ToJson(record);
            });
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("REHEARSAL-IMPORT-REJECT",true);
                Assert.Throws<InvalidDataException>(()=>teacher.Import(json,student.id));
                Assert.IsTrue(string.IsNullOrEmpty(teacher.Roster().Single().transferId));
                Assert.IsEmpty(teacher.StudentLearning(student.id));
            }
        }
        [TestCase(false)] [TestCase(true)] public void LearningTransfer_ConflictingIdOrSequenceIsQuarantined(bool sequenceConflict)
        {
            string first=db.Export(learner.id);
            string conflict=RewriteTransfer(first,p=> {
                var e=JsonUtility.FromJson<LearningRecord>(p.learning[0]); e.utc=DateTime.UtcNow.AddDays(1).ToString("O");
                if(sequenceConflict) e.id=Guid.NewGuid().ToString("N"); p.learning[0]=JsonUtility.ToJson(e);
            });
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("CONFLICT-LEARNING",true); teacher.Import(first,student.id);
                Assert.AreEqual(1,teacher.Preview(conflict).learningConflicting); teacher.Import(conflict,student.id); teacher.Import(conflict,student.id);
                CollectionAssert.AreEqual(db.LearningHistory(learner.id).Select(JsonUtility.ToJson).ToArray(),teacher.StudentLearning(student.id).Select(JsonUtility.ToJson).ToArray());
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) Assert.AreEqual(1,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM Quarantine"));
            }
        }
        [Test] public void LearningTransfer_WriteFailureRollsBackEntireImport()
        {
            ReviewedAttempt(); string json=db.Export(learner.id);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("ROLLBACK-LEARNING",true);
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) raw.Execute("CREATE TRIGGER RejectLearning BEFORE INSERT ON LearningEvidence BEGIN SELECT RAISE(ABORT,'simulated learning write failure'); END");
                Assert.Throws<SQLite.SQLiteException>(()=>teacher.Import(json,student.id));
                Assert.IsTrue(string.IsNullOrEmpty(teacher.Roster().Single().transferId)); Assert.IsEmpty(teacher.StudentHistory(student.id)); Assert.IsEmpty(teacher.StudentReviews(student.id));
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) {
                    Assert.AreEqual(0,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM ImportLedger")); raw.Execute("DROP TRIGGER RejectLearning");
                }
                Assert.AreEqual(db.LearningHistory(learner.id).Length,teacher.Import(json,student.id).learningAdded);
            }
        }
        [TestCase(1)] [TestCase(2)] public void LearningTransfer_OlderSchemasRemainReadableWithoutInventedPreparation(int version)
        {
            string legacy=RewriteTransfer(db.Export(learner.id),p=> { p.schemaVersion=version; p.learning=null; if(version==1) p.reviews=null; });
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("LEGACY-LEARNING",true);
                Assert.IsFalse(teacher.Preview(legacy).includesLearningHistory); teacher.Import(legacy,student.id);
                Assert.IsEmpty(teacher.StudentLearning(student.id)); teacher.Import(db.Export(learner.id),student.id); teacher.Import(legacy,student.id);
                Assert.AreEqual(db.LearningHistory(learner.id).Length,teacher.StudentLearning(student.id).Length);
            }
        }
    }
}
