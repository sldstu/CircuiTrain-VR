using System;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The device's side of the Supabase link: which learner is which class-list student, the
    /// signed-in session, and what has been uploaded. Results are still committed here first;
    /// a class account can also restore its saved results and guided lessons on another device.
    /// </summary>
    public sealed partial class TrainingRepository
    {
        public string CloudValue(string key) => Setting("cloud:"+key);
        public void SetCloudValue(string key,string value) => SetSetting("cloud:"+key,value);
        /// <summary>Saves the missions the teacher opened for this learner on the dashboard (testing and showcase).</summary>
        public void SetTeacherUnlocks(string learner,System.Collections.Generic.IEnumerable<string> missionIds) =>
            SetCloudValue("unlocks:"+learner,string.Join(",",missionIds.Where(id=>!string.IsNullOrEmpty(id))));
        /// <summary>Did the teacher open this mission for this learner? It can then be played out of the usual order.</summary>
        public bool TeacherUnlocked(string learner,string missionId) =>
            learner!=null && (","+CloudValue("unlocks:"+learner)+",").Contains(","+missionId+",");
        public bool RestoreAttempts(string learner, CloudRows.SavedAttempt[] rows)
        {
            var profile = RequiredProfile(learner);
            bool changed = false;
            db.RunInTransaction(() => {
                foreach (var row in rows) {
                    if (!BoardAssessment.IsScored(row.mission_id) || string.IsNullOrEmpty(row.client_attempt_id)
                        || db.ExecuteScalar<int>("SELECT COUNT(*) FROM Attempts WHERE Id=?", row.client_attempt_id) != 0) continue;
                    var record = row.ToRecord(profile);
                    if (record == null) continue; // The originating phone may still be uploading evidence.
                    InsertAttempt(JsonUtility.ToJson(record));
                    SetCloudValue("attempt:"+record.id, "done");
                    changed = true;
                }
            });
            return changed;
        }

        public bool RestoreLesson(string learner, string mission, CloudRows.LearningEvent[] rows)
        {
            var profile = RequiredProfile(learner);
            var version = mission == BoardAssessment.BasicsMissionId ? BoardAssessment.BasicsBoardVersion : BoardAssessment.Version(mission);
            var remote = rows.Where(r => r.content_version == version).OrderBy(r => r.sequence).ToArray();
            var existing = LearningHistory(learner).Where(r => r.missionId == mission && r.contentVersion == version).ToArray();
            // Only extend a matching run. Independent offline branches retain their own evidence.
            if (remote.Length <= existing.Length || !existing.Select(r => r.id).SequenceEqual(remote.Take(existing.Length).Select(r => r.client_record_id))) return false;
            var records = remote.Select(r => {
                Enum.TryParse(r.action, out TrainingAction action);
                return new LearningRecord { id=r.client_record_id, learnerId=learner, transferId=profile.transferId,
                    installationId=InstallationId, missionId=mission, contentVersion=version, sequence=r.sequence,
                    kind=r.kind, action=action, actionTarget=r.target, actionValue=r.value, outcome=r.outcome, utc=r.occurred_at };
            }).ToArray();
            // Never combine two independent runs into a fabricated lesson.
            try {
                switch (mission) {
                    case BoardAssessment.BasicsMissionId: ReplayBasicsBoard(records); break;
                    case BoardAssessment.ConnectMissionId: ReplayBoardLesson(records); break;
                    case BoardAssessment.ResIntroMissionId: ReplayOutletLesson(records); break;
                    case BoardAssessment.SchIntroMissionId: ReplayBondLesson(records); break;
                    case BoardAssessment.FacIntroMissionId: ReplayLightLesson(records); break;
                    case BoardAssessment.PwrIntroMissionId: ReplayPanelLesson(records); break;
                    default: return false;
                }
            } catch (System.IO.InvalidDataException) { return false; }
            db.RunInTransaction(() => {
                int last = db.ExecuteScalar<int>("SELECT COALESCE(MAX(Seq),0) FROM LearningEvidence WHERE LearnerId=? AND Source=?", learner, InstallationId);
                foreach (var record in records.Skip(existing.Length)) {
                    record.sequence = last = Math.Max(last + 1, record.sequence);
                    InsertLearning(JsonUtility.ToJson(record));
                    SetCloudValue("restored:"+record.id, "1");
                }
            });
            basicsBoards.Remove(learner); boardLessons.Remove(learner); outletLessons.Remove(learner);
            bondLessons.Remove(learner); lightLessons.Remove(learner); panelLessons.Remove(learner);
            return true;
        }

        /// <summary>Is this account a class-list student's (signed in through Supabase on this device at least once)?</summary>
        public bool IsClassAccount(string identity)
        {
            string learner=db.ExecuteScalar<string>("SELECT LearnerId FROM LocalAccounts WHERE Username=? OR Email=?",Identity(identity),Identity(identity));
            return learner!=null && !string.IsNullOrEmpty(CloudValue("student:"+learner));
        }

        /// <summary>
        /// A student signed in online: their device account is created, or brought up to date with
        /// their class-list name and current password (a teacher may have reset it), so the next
        /// sign-in also works offline. The email is both the username and the email.
        /// </summary>
        public LocalAccount UpsertCloudAccount(string first,string last,string email,string password)
        {
            first=string.IsNullOrWhiteSpace(first) ? "Student":first.Trim(); last=string.IsNullOrWhiteSpace(last) ? "-":last.Trim();
            string identity=Identity(email);
            if(!AccountExists(identity)) return RegisterAccount(first,last,identity,identity,password);
            var salt=new byte[16]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string credential=Convert.ToBase64String(salt)+":"+PinHash(password,salt);
            var account=JsonUtility.FromJson<LocalAccount>(db.ExecuteScalar<string>("SELECT Json FROM LocalAccounts WHERE Username=? OR Email=?",identity,identity));
            account.first=first; account.last=last;
            db.Execute("UPDATE LocalAccounts SET Json=?, Credential=? WHERE LearnerId=?",JsonUtility.ToJson(account),credential,account.learnerId);
            return account;
        }
    }
}
