using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Append-only disclosure choice; the referenced attempt retains the actual coaching text.</summary>
    [Serializable] public sealed class ReviewRecord
    {
        public string id, attemptId, ruleId, level, utc, contentVersion, feedbackVersion;
        public int sequence;
    }

    public sealed partial class TrainingRepository
    {
        // Called within the schema transaction. Keep the original legacy rows for recovery/audit.
        void InitializeReviewStorage(int version)
        {
            db.Execute("CREATE TABLE IF NOT EXISTS CoachingReviews (Id TEXT PRIMARY KEY, AttemptId TEXT NOT NULL REFERENCES Attempts(Id), Seq INTEGER NOT NULL, Json TEXT NOT NULL, UNIQUE(AttemptId,Seq))");
            if(version>=2) return;
            foreach(var row in db.Query<JsonRow>("SELECT Id,Json FROM ReviewEvents ORDER BY rowid")) {
                var attemptId=db.ExecuteScalar<string>("SELECT AttemptId FROM ReviewEvents WHERE Id=?",row.Id);
                var attempt=Records("SELECT Id,Json FROM Attempts WHERE Id=?",attemptId).SingleOrDefault();
                var parts=row.Json.Split(new[]{':'},3);
                if(attempt==null || parts.Length!=3) throw new InvalidDataException("Legacy review history is unreadable; migration was rolled back.");
                var review=MakeReview(attempt,row.Id,parts[0],parts[1],parts[2]);
                ValidateReview(review,attempt);
                InsertReview(JsonUtility.ToJson(review));
            }
        }
        ReviewRecord MakeReview(AttemptRecord attempt,string id,string ruleId,string level,string utc) => new ReviewRecord {
            id=id,attemptId=attempt.id,ruleId=ruleId,level=level,utc=utc,
            contentVersion=attempt.contentVersion,feedbackVersion=attempt.feedbackVersion,
            sequence=db.ExecuteScalar<int>("SELECT COALESCE(MAX(Seq),0)+1 FROM CoachingReviews WHERE AttemptId=?",attempt.id)
        };
        static void ValidateReview(ReviewRecord review,AttemptRecord attempt)
        {
            if(review==null || attempt==null || !Id(review.id) || review.attemptId!=attempt.id || review.sequence<1
                || review.contentVersion!=attempt.contentVersion || review.feedbackVersion!=attempt.feedbackVersion
                || !DateTimeOffset.TryParseExact(review.utc,"O",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _)
                || (review.level!="hint" && review.level!="evidence" && review.level!="explanation")
                || !attempt.feedback.Any(card=>card.id==review.ruleId))
                throw new InvalidDataException("Invalid review identity, disclosure, time or frozen feedback reference.");
        }
        void InsertReview(string json)
        {
            var review=JsonUtility.FromJson<ReviewRecord>(json);
            db.Execute("INSERT INTO CoachingReviews VALUES(?,?,?,?)",review.id,review.attemptId,review.sequence,json);
        }
        public void LogReview(string learnerId,string attemptId,string ruleId,string level,string eventId=null)
        {
            RequiredProfile(learnerId);
            var attempt=Records("SELECT Id,Json FROM Attempts WHERE Id=? AND LearnerId=? AND Source=?",attemptId,learnerId,InstallationId).SingleOrDefault()
                ?? throw new ArgumentException("Select a saved result belonging to this local learner.");
            db.RunInTransaction(()=> {
                string id=eventId ?? Guid.NewGuid().ToString("N");
                var existing=db.ExecuteScalar<string>("SELECT Json FROM CoachingReviews WHERE Id=?",id);
                if(existing!=null) {
                    var saved=JsonUtility.FromJson<ReviewRecord>(existing);
                    if(saved.attemptId!=attemptId || saved.ruleId!=ruleId || saved.level!=level) throw new InvalidOperationException("Review event ID conflicts with existing evidence.");
                    return;
                }
                var review=MakeReview(attempt,id,ruleId,level,DateTime.UtcNow.ToString("O"));
                ValidateReview(review,attempt); InsertReview(JsonUtility.ToJson(review));
            });
        }
        JsonRow[] LocalReviewRows(string learnerId) => db.Query<JsonRow>(
            "SELECT R.Id,R.Json FROM CoachingReviews R JOIN Attempts A ON A.Id=R.AttemptId WHERE A.LearnerId=? AND A.Source=? ORDER BY A.Seq,R.Seq",learnerId,InstallationId).ToArray();
        public ReviewRecord[] Reviews(string learnerId)
        {
            RequiredProfile(learnerId);
            return LocalReviewRows(learnerId).Select(r=>JsonUtility.FromJson<ReviewRecord>(r.Json)).ToArray();
        }
        public ReviewRecord[] StudentReviews(string studentId)
        {
            var student=Roster().SingleOrDefault(s=>s.id==studentId) ?? throw new ArgumentException("Unknown roster student.");
            return db.Query<JsonRow>("SELECT R.Id,R.Json FROM CoachingReviews R JOIN Attempts A ON A.Id=R.AttemptId WHERE A.TransferId=? ORDER BY A.Source,A.Seq,R.Seq",student.transferId ?? "")
                .Select(r=>JsonUtility.FromJson<ReviewRecord>(r.Json)).ToArray();
        }
        // 0=new; 1=identical; 2=conflicting review or parent attempt. Never attach new evidence to a rejected parent.
        int ReviewImportState(ReviewRecord review,string row,ImportPreview preview)
        {
            string parentHash=db.ExecuteScalar<string>("SELECT Hash FROM Attempts WHERE Id=?",review.attemptId);
            if(parentHash!=null && parentHash!=preview.attemptHashes[review.attemptId]) return 2;
            var matches=db.Query<JsonRow>("SELECT Id,Json FROM CoachingReviews WHERE Id=? OR (AttemptId=? AND Seq=?)",review.id,review.attemptId,review.sequence);
            return matches.Count==0 ? 0 : matches.Count==1 && matches[0].Json==row ? 1 : 2;
        }
        void PreviewReviews(ImportPreview preview)
        {
            var ids=new HashSet<string>(); var sequences=new HashSet<string>();
            foreach(var row in preview.payload.reviews ?? Array.Empty<string>()) {
                ReviewRecord review;
                try { review=JsonUtility.FromJson<ReviewRecord>(row); }
                catch(ArgumentException ex) { throw new InvalidDataException("Unreadable review history.",ex); }
                if(review==null || review.attemptId==null || !preview.attempts.TryGetValue(review.attemptId,out var parent)) throw new InvalidDataException("Review refers to an attempt missing from this transfer.");
                ValidateReview(review,parent);
                if(!ids.Add(review.id) || !sequences.Add(review.attemptId+":"+review.sequence)) throw new InvalidDataException("Duplicate review ID or sequence.");
                switch(ReviewImportState(review,row,preview)) {
                    case 0: preview.reviewsAdded++; break;
                    case 1: preview.reviewsUnchanged++; break;
                    case 2: preview.reviewsConflicting++; break;
                }
            }
        }
        void ImportReviews(ImportPreview preview)
        {
            foreach(var row in preview.payload.reviews ?? Array.Empty<string>()) {
                var review=JsonUtility.FromJson<ReviewRecord>(row);
                switch(ReviewImportState(review,row,preview)) {
                    case 0: InsertReview(row); break;
                    case 2: db.Execute("INSERT OR IGNORE INTO Quarantine VALUES(?,?)",preview.payload.exportId+":review:"+review.id,row); break;
                }
            }
        }
    }
}
