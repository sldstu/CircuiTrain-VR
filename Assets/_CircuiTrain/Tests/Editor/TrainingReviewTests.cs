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
        AttemptRecord ReviewedAttempt()
        {
            var run=db.Start(learner.id); Perfect(run);
            var attempt=db.Finish(run,EndReason.Submitted);
            db.LogReview(learner.id,attempt.id,attempt.feedback[0].id,"hint");
            return attempt;
        }
        static string RewriteTransfer(string json,Action<TransferPayload> edit)
        {
            var envelope=JsonUtility.FromJson<TransferEnvelope>(json);
            var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
            edit(payload); payload.exportId=Guid.NewGuid().ToString("N");
            envelope.payload=JsonUtility.ToJson(payload); envelope.checksum=TrainingJson.Hash(envelope.payload);
            return JsonUtility.ToJson(envelope);
        }
        TrainingRepository Teacher(string name="review-instructor.sqlite3")
        {
            var teacher=new TrainingRepository(Path.Combine(directory,name));
            teacher.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
            return teacher;
        }
        [Test] public void ReviewChoices_PersistDeduplicateAndRespectLearnerOwnership()
        {
            var attempt=ReviewedAttempt(); var frozen=JsonUtility.ToJson(attempt);
            var eventId=Guid.NewGuid().ToString("N");
            db.LogReview(learner.id,attempt.id,attempt.feedback[0].id,"explanation",eventId);
            db.LogReview(learner.id,attempt.id,attempt.feedback[0].id,"explanation",eventId);
            Assert.Throws<InvalidOperationException>(()=>db.LogReview(learner.id,attempt.id,attempt.feedback[0].id,"hint",eventId));
            var other=db.CreateLearner("OTHER-REVIEWER");
            Assert.Throws<ArgumentException>(()=>db.LogReview(other.id,attempt.id,attempt.feedback[0].id,"hint"));
            Assert.IsEmpty(db.Reviews(other.id));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            CollectionAssert.AreEqual(new[]{"hint","explanation"},db.Reviews(learner.id).Select(r=>r.level).ToArray());
            CollectionAssert.AreEqual(new[]{1,2},db.Reviews(learner.id).Select(r=>r.sequence).ToArray());
            Assert.AreEqual(frozen,JsonUtility.ToJson(db.History(learner.id).Single()));
        }
        [Test] public void ReviewMigration_PreservesLegacyIdsTimesAndOriginalRows()
        {
            var run=db.Start(learner.id); Perfect(run); var attempt=db.Finish(run,EndReason.Submitted);
            string id=Guid.NewGuid().ToString("N"), utc="2026-09-14T10:00:00.0000000Z";
            string path=db.DatabasePath; db.Dispose();
            using(var old=new SQLite.SQLiteConnection(path)) {
                old.Execute("DROP TABLE CoachingReviews"); old.Execute("PRAGMA user_version=1");
                old.Execute("INSERT INTO ReviewEvents VALUES(?,?,?)",id,attempt.id,attempt.feedback[0].id+":hint:"+utc);
            }
            db=new TrainingRepository(path);
            var migrated=db.Reviews(learner.id).Single();
            Assert.AreEqual(id,migrated.id); Assert.AreEqual(utc,migrated.utc);
            Assert.AreEqual(attempt.feedbackVersion,migrated.feedbackVersion);
            Assert.AreEqual(JsonUtility.ToJson(attempt),JsonUtility.ToJson(db.History(learner.id).Single()));
            db.Dispose(); db=new TrainingRepository(path);
            Assert.AreEqual(1,db.Reviews(learner.id).Length);
            using(var raw=new SQLite.SQLiteConnection(path)) {
                Assert.AreEqual(3,raw.ExecuteScalar<int>("PRAGMA user_version"));
                Assert.AreEqual(1,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM ReviewEvents"));
            }
        }
        [Test] public void ReviewMigration_UnreadableLegacyRecordRollsBackWithoutReset()
        {
            var run=db.Start(learner.id); var attempt=db.Finish(run,EndReason.Submitted);
            string path=db.DatabasePath; db.Dispose(); db=null;
            using(var old=new SQLite.SQLiteConnection(path)) {
                old.Execute("DROP TABLE CoachingReviews"); old.Execute("PRAGMA user_version=1");
                old.Execute("INSERT INTO ReviewEvents VALUES(?,?,?)",Guid.NewGuid().ToString("N"),attempt.id,"unreadable");
            }
            Assert.Throws<InvalidDataException>(()=>new TrainingRepository(path));
            using(var old=new SQLite.SQLiteConnection(path)) {
                Assert.AreEqual(1,old.ExecuteScalar<int>("PRAGMA user_version"));
                Assert.AreEqual(1,old.ExecuteScalar<int>("SELECT COUNT(*) FROM Attempts"));
                Assert.AreEqual(1,old.ExecuteScalar<int>("SELECT COUNT(*) FROM ReviewEvents"));
                Assert.AreEqual(0,old.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE name='CoachingReviews'"));
            }
        }
        [Test] public void ReviewTransfer_MergesLaterChoicesWithoutChangingAttemptOrOtherLearners()
        {
            var attempt=ReviewedAttempt(); var first=db.Export(learner.id);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("REVIEW-STUDENT",true);
                Assert.AreEqual(1,teacher.Preview(first).reviewsAdded);
                teacher.Import(first,student.id);
                db.LogReview(learner.id,attempt.id,attempt.feedback[0].id,"explanation");
                var next=db.Export(learner.id); var preview=teacher.Preview(next);
                Assert.AreEqual(0,preview.added); Assert.AreEqual(1,preview.unchanged);
                Assert.AreEqual(1,preview.reviewsAdded); Assert.AreEqual(1,preview.reviewsUnchanged);
                teacher.Import(next,student.id); teacher.Import(next,student.id); teacher.Import(first,student.id);
                CollectionAssert.AreEqual(db.Reviews(learner.id).Select(JsonUtility.ToJson).ToArray(),teacher.StudentReviews(student.id).Select(JsonUtility.ToJson).ToArray());
                Assert.AreEqual(JsonUtility.ToJson(attempt),JsonUtility.ToJson(teacher.StudentHistory(student.id).Single()));
                var other=teacher.AddStudent("UNASSIGNED",true); Assert.IsEmpty(teacher.StudentReviews(other.id));
                teacher.LogoutInstructor(); Assert.Throws<UnauthorizedAccessException>(()=>teacher.StudentReviews(student.id));
            }
        }
        [TestCase("missing-parent")] [TestCase("unknown-rule")] [TestCase("unknown-version")]
        [TestCase("invalid-level")] [TestCase("invalid-time")] [TestCase("duplicate-id")]
        [TestCase("duplicate-sequence")] [TestCase("missing-reviews")] [TestCase("missing-schema")]
        public void ReviewTransfer_InvalidEvidenceIsRejectedBeforeAssignment(string defect)
        {
            ReviewedAttempt();
            string json=RewriteTransfer(db.Export(learner.id),p=> {
                var r=JsonUtility.FromJson<ReviewRecord>(p.reviews[0]);
                if(defect=="missing-parent") r.attemptId=Guid.NewGuid().ToString("N");
                if(defect=="unknown-rule") r.ruleId="UNKNOWN";
                if(defect=="unknown-version") r.feedbackVersion="future";
                if(defect=="invalid-level") r.level="auto-answer";
                if(defect=="invalid-time") r.utc="yesterday";
                p.reviews[0]=JsonUtility.ToJson(r);
                if(defect=="duplicate-id") p.reviews=new[]{p.reviews[0],p.reviews[0]};
                if(defect=="duplicate-sequence") { r.id=Guid.NewGuid().ToString("N"); p.reviews=new[]{p.reviews[0],JsonUtility.ToJson(r)}; }
                if(defect=="missing-reviews") p.reviews=null;
            });
            // JsonUtility serializes a null array as []; remove the required field to model omission.
            if(defect=="missing-reviews" || defect=="missing-schema") {
                var envelope=JsonUtility.FromJson<TransferEnvelope>(json);
                envelope.payload=defect=="missing-reviews" ? envelope.payload.Replace(",\"reviews\":[]","") : envelope.payload.Replace("\"schemaVersion\":3,","");
                envelope.checksum=TrainingJson.Hash(envelope.payload); json=JsonUtility.ToJson(envelope);
            }
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("REJECT-TEST",true);
                Assert.Throws<InvalidDataException>(()=>teacher.Import(json,student.id));
                Assert.IsTrue(string.IsNullOrEmpty(teacher.Roster().Single().transferId));
                Assert.IsEmpty(teacher.StudentHistory(student.id)); Assert.IsEmpty(teacher.StudentReviews(student.id));
            }
        }
        [TestCase(false,false)] [TestCase(false,true)] [TestCase(true,false)]
        public void ReviewTransfer_ConflictingChoiceOrParentIsQuarantined(bool parentConflict,bool sequenceConflict)
        {
            ReviewedAttempt(); var first=db.Export(learner.id);
            string conflict=RewriteTransfer(first,p=> {
                var review=JsonUtility.FromJson<ReviewRecord>(p.reviews[0]);
                if(parentConflict) {
                    var attempt=JsonUtility.FromJson<AttemptRecord>(p.attempts[0]); attempt.inputProfile="different-source-profile";
                    p.attempts[0]=JsonUtility.ToJson(attempt); review.id=Guid.NewGuid().ToString("N"); review.sequence=2;
                } else { review.level="explanation"; if(sequenceConflict) review.id=Guid.NewGuid().ToString("N"); }
                p.reviews[0]=JsonUtility.ToJson(review);
            });
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("CONFLICT-TEST",true); teacher.Import(first,student.id);
                Assert.AreEqual(1,teacher.Preview(conflict).reviewsConflicting);
                teacher.Import(conflict,student.id); teacher.Import(conflict,student.id);
                Assert.AreEqual("hint",teacher.StudentReviews(student.id).Single().level);
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) Assert.AreEqual(parentConflict ? 2 : 1,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM Quarantine"));
            }
        }
        [Test] public void ReviewTransfer_WriteFailureRollsBackAssignmentAttemptAndLedger()
        {
            ReviewedAttempt(); string json=db.Export(learner.id);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("ROLLBACK-TEST",true);
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) raw.Execute("CREATE TRIGGER RejectReview BEFORE INSERT ON CoachingReviews BEGIN SELECT RAISE(ABORT,'simulated review write failure'); END");
                Assert.Throws<SQLite.SQLiteException>(()=>teacher.Import(json,student.id));
                Assert.IsTrue(string.IsNullOrEmpty(teacher.Roster().Single().transferId)); Assert.IsEmpty(teacher.StudentHistory(student.id));
                using(var raw=new SQLite.SQLiteConnection(teacher.DatabasePath)) {
                    Assert.AreEqual(0,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM Attempts"));
                    Assert.AreEqual(0,raw.ExecuteScalar<int>("SELECT COUNT(*) FROM ImportLedger"));
                    raw.Execute("DROP TRIGGER RejectReview");
                }
                Assert.AreEqual(1,teacher.Import(json,student.id).reviewsAdded);
            }
        }
        [Test] public void ReviewTransfer_LegacyFileIsAcceptedWithoutInventedReviewHistory()
        {
            ReviewedAttempt(); var legacy=RewriteTransfer(db.Export(learner.id),p=> { p.schemaVersion=1; p.reviews=null; p.learning=null; });
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("LEGACY-TEST",true);
                Assert.IsFalse(teacher.Preview(legacy).includesReviewHistory);
                teacher.Import(legacy,student.id);
                Assert.AreEqual(1,teacher.StudentHistory(student.id).Length); Assert.IsEmpty(teacher.StudentReviews(student.id));
                teacher.Import(db.Export(learner.id),student.id); Assert.AreEqual(1,teacher.StudentReviews(student.id).Length);
                teacher.Import(legacy,student.id); Assert.AreEqual(1,teacher.StudentReviews(student.id).Length);
            }
        }
    }
}
