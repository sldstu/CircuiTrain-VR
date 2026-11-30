using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace CircuiTrain.Training
{
    public enum CloudSignIn { SignedIn, WrongPassword, NotAStudent, Offline, Failed }

    /// <summary>
    /// Keeps the class's Supabase project up to date with what this device records: each finished
    /// attempt (with its mistakes and full evidence), each tutorial step, tutorial progress, and a
    /// completed row when a tutorial is finished. Results are always saved on the device first;
    /// uploads happen after each result and every minute, survive being offline, and never send
    /// the same thing twice (the database ignores a client id it already has).
    /// </summary>
    public sealed class CloudSync : MonoBehaviour
    {
        TrainingRepository repository;
        HubTrainingSession training;
        SupabaseClient client;
        CloudSession session;
        /// <summary>The session the running upload pass started with: another student signing in meanwhile never changes whose token it uses.</summary>
        CloudSession pass;
        string learnerId;
        readonly Dictionary<string,string> levels=new Dictionary<string,string>();
        bool busy, again, binding;
        float nextPump;
        public bool SignedIn => session!=null;
        /// <summary>Signed in with a temporary password from the teacher: a new one must be chosen first.</summary>
        public bool MustChangePassword => session!=null && session.mustChangePassword;
        public int Pending { get; private set; }
        public string LastError { get; private set; } = "";
        public DateTime LastUpload { get; private set; }

        public void Initialize(TrainingRepository repository,HubTrainingSession training,CloudSettings settings)
        {
            this.repository=repository; this.training=training; client=new SupabaseClient(settings);
        }

        // ---------------------------------------------------------------- signing in
        [Serializable] sealed class StudentRow { public string id, first_name, last_name, student_number; }
        [Serializable] sealed class Rows<T> { public T[] items; }
        static T[] Parse<T>(string body) => JsonUtility.FromJson<Rows<T>>("{\"items\":"+(string.IsNullOrEmpty(body) ? "[]":body)+"}")?.items ?? Array.Empty<T>();

        /// <summary>Checks the email and password with Supabase and finds the class-list student behind them.</summary>
        public async Task<(CloudSignIn result,string first,string last)> SignIn(string email,string password)
        {
            var (reply,signed)=await client.SignIn(email.Trim().ToLowerInvariant(),password);
            if(reply.Offline) return (CloudSignIn.Offline,null,null);
            if(reply.Code==400 || reply.Code==401) return (CloudSignIn.WrongPassword,null,null);
            if(!reply.Ok || signed==null) { LastError="Sign-in: "+reply; return (CloudSignIn.Failed,null,null); }
            var rows=await client.Get("students?select=id,first_name,last_name,student_number&auth_user_id=eq."+signed.userId,signed.accessToken);
            if(rows.Offline) return (CloudSignIn.Offline,null,null);
            var student=rows.Ok ? Parse<StudentRow>(rows.Body).FirstOrDefault():null;
            if(student==null) return (CloudSignIn.NotAStudent,null,null);
            signed.studentId=student.id;
            session=signed; learnerId=null;
            return (CloudSignIn.SignedIn,student.first_name,student.last_name);
        }
        /// <summary>The device learner now playing is this signed-in student: remember the link and start uploading.</summary>
        public async Task Bind(string learner)
        {
            learnerId=learner;
            if(session!=null) { repository.SetCloudValue("session:"+learner,JsonUtility.ToJson(session)); repository.SetCloudValue("student:"+learner,session.studentId); }
            var signed = session;
            if (signed != null && !CloudSettings.LocalOnly) {
                binding = true;
                try {
                    if (await Download(learner, signed, true)) {
                        await Unlocks(learner, signed);
                        if (session == signed && training.LearnerId == learner && training.Stage != TrainingStage.Result)
                            training.SelectProfile(learner);
                    }
                }
                catch (Exception ex) { LastError = "Restore: " + ex.Message; }
                finally { binding = false; }
            }
            if (session == signed && learnerId == learner) Kick();
        }
        /// <summary>Signed in offline: resume the student's saved session, if they ever signed in online on this device.</summary>
        public void ResumeOffline(string learner)
        {
            learnerId=learner;
            string saved=repository.CloudValue("session:"+learner);
            session=string.IsNullOrEmpty(saved) ? null:JsonUtility.FromJson<CloudSession>(saved);
            Kick();
        }
        public void SignOut() { session=null; learnerId=null; }
        /// <summary>Sets the signed-in student's own password in Supabase. Returns an error to show, or null when it is done.</summary>
        public async Task<string> ChangePassword(string password)
        {
            if(session==null) return "Sign in again first.";
            var reply=await client.ChangePassword(session.accessToken,password);
            if(reply.Offline) return "Can't reach the server. Connect to the internet and try again.";
            if(!reply.Ok) { LastError="Password: "+reply; return reply.Body.Contains("same") ? "Choose a password different from the temporary one.":"The password was not changed. Try another one (at least 8 characters)."; }
            session.mustChangePassword=false;
            return null;
        }

        // ---------------------------------------------------------------- uploading
        /// <summary>Upload whatever is new, now (or as soon as the current upload finishes).</summary>
        public void Kick() { if(busy) again=true; else Pump(); }
        /// <summary>Something small changed (a tutorial step): upload once in a few seconds, however many come in.</summary>
        public void Soon() { nextPump=Mathf.Min(nextPump,Time.unscaledTime+8); }
        void OnApplicationFocus(bool focused) { if (focused) nextPump=0; }
        NetworkReachability reachability;
        void Update()
        {
            if (reachability != Application.internetReachability) {
                reachability = Application.internetReachability;
                nextPump = 0;
            }
            if(session==null || busy || Time.unscaledTime<nextPump) return;
            Pump();
        }
        async void Pump()
        {
            if(session==null || learnerId==null || binding || CloudSettings.LocalOnly) return;
            busy=true; nextPump=Time.unscaledTime+60;
            try {
                do { again=false; await Upload(); } while(again);
            } catch(Exception ex) { LastError=ex.Message; Debug.LogWarning("CircuiTrain cloud: "+ex.Message); }
            finally { busy=false; }
        }
        async Task<bool> Fresh(string learner)
        {
            if(!pass.Expiring) return true;
            var (reply,renewed)=await client.Refresh(pass.refreshToken);
            if(reply.Offline) return false;
            if(renewed==null) { LastError="Sign in again to upload ("+reply.Code+")."; return false; }
            renewed.studentId=pass.studentId;
            // Only the student still signed in gets the renewed session; it is saved for its own learner either way.
            if(session==pass) session=renewed;
            pass=renewed;
            repository.SetCloudValue("session:"+learner,JsonUtility.ToJson(renewed));
            return true;
        }
        async Task<bool> Levels()
        {
            if(levels.Count>0) return true;
            var reply=await client.Get("circuit_levels?select=id,mission_id",pass.accessToken);
            if(!reply.Ok) { LastError="Levels: "+reply; return false; }
            foreach(var row in Parse<LevelRow>(reply.Body)) if(!string.IsNullOrEmpty(row.mission_id)) levels[row.mission_id]=row.id;
            return levels.Count>0;
        }
        [Serializable] sealed class LevelRow { public string id, mission_id; }
        [Serializable] sealed class UnlockRow { public string mission_id; }

        /// <summary>
        /// The missions the teacher opened for this student on the dashboard (testing and showcase), kept on the
        /// device so they stay open offline. Read at sign-in and with every upload pass (about once a minute).
        /// </summary>
        async Task Unlocks(string learner,CloudSession signed)
        {
            var reply=await client.Get("mission_unlocks?select=mission_id&student_id=eq."+signed.studentId,signed.accessToken);
            // Offline, or the dashboard's migration has not been run yet (no such table): keep what is saved.
            if(!reply.Ok) return;
            if (learnerId != learner || session != signed) return;
            var grants = Parse<UnlockRow>(reply.Body).Select(r => r.mission_id).OrderBy(id => id).ToArray();
            if (repository.CloudValue("unlocks:"+learner) == string.Join(",", grants)) return;
            repository.SetTeacherUnlocks(learner, grants);
            ProgressDownloaded?.Invoke();
        }
        [Serializable] sealed class IdRow { public string id; }

        public event Action ProgressDownloaded;

        async Task<T[]> ReadPages<T>(string query, CloudSession signed)
        {
            const int size = 100;
            var records = new List<T>();
            while (session == signed) {
                var reply = await client.Get(query + "&limit=" + size + "&offset=" + records.Count, signed.accessToken);
                if (!reply.Ok) { Fail("Restore", reply); return null; }
                var page = Parse<T>(reply.Body);
                records.AddRange(page);
                if (page.Length < size) return records.ToArray();
            }
            return null;
        }

        async Task<bool> Download(string learner, CloudSession signed, bool signingIn)
        {
            string filter = "&student_id=eq." + Uri.EscapeDataString(signed.studentId);
            var attempts = await ReadPages<CloudRows.SavedAttempt>("student_attempts?select=*,attempt_evidence(*)&order=id" + filter, signed);
            if (attempts == null || session != signed || learnerId != learner) return false;
            bool changed = repository.RestoreAttempts(learner, attempts);
            var events = await ReadPages<CloudRows.LearningEvent>("learning_events?select=*&order=sequence,client_record_id" + filter, signed);
            if (events == null || session != signed || learnerId != learner) return false;
            // A previous build trusted summary-only server rows as proof of completion.
            // Scored missions now rely on restored, replayable attempts instead.
            foreach (var mission in attempts.Select(a => a.mission_id).Where(BoardAssessment.IsScored).Distinct()) {
                string key = "completed:" + learner + ":" + mission;
                if (repository.CloudValue(key) != "1") continue;
                repository.SetCloudValue(key, "");
                changed = true;
            }
            foreach (var lesson in CloudRows.Lessons) {
                var rows = events.Where(r => r.mission_id == lesson.missionId).ToArray();
                string key = "completed:" + learner + ":" + lesson.missionId;
                string value = rows.Any(r => r.kind == lesson.completed) ? "1" : "";
                if (repository.CloudValue(key) != value) {
                    repository.SetCloudValue(key, value);
                    changed = true;
                }
                if (signingIn || training.MissionId != lesson.missionId)
                    changed |= repository.RestoreLesson(learner, lesson.missionId, rows);
            }
            if (changed) ProgressDownloaded?.Invoke();
            return true;
        }

        async Task Upload()
        {
            // A follow-up pass after a sign-out has nobody to upload for.
            if(session==null || learnerId==null) return;
            pass=session;
            string learner=learnerId, student=pass.studentId;
            if(!await Fresh(learner)) return;
            await Unlocks(learner,pass);
            if(!await Levels()) return;
            var attempts=repository.History(learner).Where(a=>BoardAssessment.IsBoardCampaign(a.missionId) && levels.ContainsKey(a.missionId)).ToArray();
            var learning=repository.LearningHistory(learner).Where(r=>r.missionId!=null && levels.ContainsKey(r.missionId) && CloudRows.Lessons.Any(l=>l.missionId==r.missionId)).OrderBy(r=>r.sequence).ToArray();
            var waiting=attempts.Where(a=>repository.CloudValue("attempt:"+a.id)!="done").ToList();
            Pending=waiting.Count;
            foreach(var a in waiting) {
                if(learner!=learnerId || !await UploadAttempt(a,student)) return;
                Pending--;
            }
            if(!await UploadLearning(learner,student,learning)) return;
            if (session != pass || !await Download(learner, pass, false)) return;
            LastError=""; LastUpload=DateTime.Now;
        }

        /// <summary>An attempt in three retry-safe steps: the attempt row, its mistakes, its evidence.</summary>
        async Task<bool> UploadAttempt(AttemptRecord a,string student)
        {
            string key="attempt:"+a.id;
            string remote=await EnsureAttempt(CloudRows.FromAttempt(a,student,levels[a.missionId]));
            if(remote==null) return false;
            var mistakes=CloudRows.Mistakes(a,remote);
            if(mistakes.Length>0 && repository.CloudValue(key)!="mistakes") {
                var existing=await client.Get("attempt_mistakes?select=id&limit=1&attempt_id=eq."+remote,pass.accessToken);
                if(!existing.Ok) return Fail("Mistakes check",existing);
                if(Parse<IdRow>(existing.Body).Length==0) {
                    var sent=await client.Post("attempt_mistakes",CloudRows.JsonArray(mistakes),pass.accessToken,"return=minimal");
                    if(!sent.Ok) return Fail("Mistakes",sent);
                }
            }
            repository.SetCloudValue(key,"mistakes");
            var evidence=await client.Post("attempt_evidence?on_conflict=attempt_id",JsonUtility.ToJson(CloudRows.FromEvidence(a,remote)),pass.accessToken,"resolution=ignore-duplicates,return=minimal");
            if(!evidence.Ok) return Fail("Evidence",evidence);
            repository.SetCloudValue(key,"done");
            return true;
        }
        /// <summary>Inserts the attempt once (its client id is unique) and returns its database id either way.</summary>
        async Task<string> EnsureAttempt(CloudRows.Attempt row)
        {
            var sent=await client.Post("student_attempts?on_conflict=client_attempt_id",JsonUtility.ToJson(row),pass.accessToken,"resolution=ignore-duplicates,return=representation");
            if(!sent.Ok) { Fail("Attempt "+row.mission_id,sent); return null; }
            var id=Parse<IdRow>(sent.Body).FirstOrDefault()?.id;
            if(id!=null) return id;
            var found=await client.Get("student_attempts?select=id&client_attempt_id=eq."+Uri.EscapeDataString(row.client_attempt_id),pass.accessToken);
            if(!found.Ok) { Fail("Attempt lookup",found); return null; }
            return Parse<IdRow>(found.Body).FirstOrDefault()?.id;
        }
        /// <summary>Tutorial steps, tutorial progress, and a completed row for each finished tutorial.</summary>
        async Task<bool> UploadLearning(string learner,string student,LearningRecord[] learning)
        {
            int sent=int.TryParse(repository.CloudValue("learning:"+learner),out var s) ? s:0;
            var fresh=learning.Where(r=>r.sequence>sent && repository.CloudValue("restored:"+r.id)!="1").ToArray();
            if(fresh.Length==0) return true;
            var events=await client.Post("learning_events?on_conflict=client_record_id",CloudRows.JsonArray(fresh.Select(r=>CloudRows.FromLearning(r,student,levels[r.missionId]))),
                pass.accessToken,"resolution=ignore-duplicates,return=minimal");
            if(!events.Ok) return Fail("Learning",events);
            foreach(var (missionId,startedKind,completedKind) in CloudRows.Lessons) {
                if(!fresh.Any(r=>r.missionId==missionId)) continue;
                var mine=CloudRows.CurrentRun(learning,missionId);
                if(mine.Length==0) continue;
                var started=mine.FirstOrDefault(r=>r.kind==startedKind); var completed=mine.LastOrDefault(r=>r.kind==completedKind);
                int steps=mine.Count(r=>r.kind.EndsWith("-action") && r.outcome=="correct");
                string now=DateTime.UtcNow.ToString("O"), begun=started?.utc ?? mine[0].utc;
                string json=completed!=null
                    ? JsonUtility.ToJson(new CloudRows.CompletedLesson {student_id=student,level_id=levels[missionId],mission_id=missionId,content_version=completed.contentVersion ?? "",current_step=steps,started_at=begun,completed_at=completed.utc,updated_at=now})
                    : JsonUtility.ToJson(new CloudRows.Lesson {student_id=student,level_id=levels[missionId],mission_id=missionId,content_version=mine[0].contentVersion ?? "",current_step=steps,started_at=begun,updated_at=now});
                var progress=await client.Post("lesson_progress?on_conflict=student_id,level_id",json,pass.accessToken,"resolution=merge-duplicates,return=minimal");
                if(!progress.Ok) return Fail("Lesson progress",progress);
                if(completed!=null && await EnsureAttempt(CloudRows.LessonCompleted(started,completed,student,levels[missionId],repository.InstallationId))==null) return false;
            }
            repository.SetCloudValue("learning:"+learner,fresh.Max(r=>r.sequence).ToString());
            return true;
        }
        bool Fail(string what,CloudResponse reply)
        {
            LastError=what+": "+reply;
            if(!reply.Offline) Debug.LogWarning("CircuiTrain cloud upload stopped. "+LastError);
            return false;
        }
    }
}
