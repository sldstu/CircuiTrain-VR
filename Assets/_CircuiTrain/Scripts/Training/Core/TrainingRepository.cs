using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SQLite;
using UnityEngine;

namespace CircuiTrain.Training
{
    [Serializable] public sealed class LocalProfile
    {
        public string id, alias, transferId;
        public bool orientationComplete, teachingComplete;
        public int teachingIndex;
    }
    [Serializable] public sealed class RosterStudent { public string id, alias, transferId; public bool consent; }
    [Serializable] public sealed class TransferPayload
    {
        public int schemaVersion;
        public string exportId, createdUtc, sourceInstallationId, learnerId, transferId, appVersion;
        public string[] attempts;
        public string[] practice;
        public string[] reviews;
        public string[] learning;
    }
    [Serializable] public sealed class TransferEnvelope { public string algorithm = "SHA256-UTF8-payload-1", payload, checksum; }
    public sealed class ImportPreview
    {
        public string transferId, learnerId, createdUtc, checksum;
        public int added, unchanged, conflicts;
        public int reviewsAdded, reviewsUnchanged, reviewsConflicting;
        public bool includesReviewHistory;
        public int learningAdded, learningUnchanged, learningConflicting;
        public bool includesLearningHistory;
        internal TransferPayload payload;
        internal Dictionary<string,AttemptRecord> attempts;
        internal Dictionary<string,string> attemptHashes;
    }
    public sealed class JsonRow { [PrimaryKey] public string Id { get; set; } public string Json { get; set; } }
    public sealed partial class TrainingRepository : IDisposable
    {
        public const int MaxTransferBytes = 25 * 1024 * 1024;
        readonly SQLiteConnection db;
        bool instructorAuthenticated;
        public string InstallationId { get; }
        public string DatabasePath { get; }
        public bool IsInstructorAuthenticated => instructorAuthenticated;

        public TrainingRepository(string path)
        {
            DatabasePath = path;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            db = new SQLiteConnection(path);
            try {
            db.Execute("PRAGMA foreign_keys=ON");
            db.BusyTimeout=TimeSpan.FromSeconds(5);
            var version = db.ExecuteScalar<int>("PRAGMA user_version");
            if (version > 3) throw new InvalidDataException("Database comes from a newer version. Use a compatible app.");
            db.RunInTransaction(() => {
                db.Execute("CREATE TABLE IF NOT EXISTS Settings (Id TEXT PRIMARY KEY, Json TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS Learners (Id TEXT PRIMARY KEY, Json TEXT NOT NULL)");
                InitializeAccounts();
                db.Execute("CREATE TABLE IF NOT EXISTS Attempts (Id TEXT PRIMARY KEY, LearnerId TEXT NOT NULL, TransferId TEXT NOT NULL, Source TEXT NOT NULL, Seq INTEGER NOT NULL, Json TEXT NOT NULL, Hash TEXT NOT NULL)");
                db.Execute("CREATE INDEX IF NOT EXISTS AttemptOwner ON Attempts(LearnerId, Source, Seq)");
                db.Execute("CREATE TABLE IF NOT EXISTS Scores (AttemptId TEXT NOT NULL REFERENCES Attempts(Id), ItemId TEXT NOT NULL, Points REAL NOT NULL CHECK(Points>=0 AND Points<=5), Json TEXT NOT NULL, PRIMARY KEY(AttemptId, ItemId))");
                db.Execute("CREATE TABLE IF NOT EXISTS Events (AttemptId TEXT NOT NULL REFERENCES Attempts(Id), EventId TEXT NOT NULL, Seq INTEGER NOT NULL, Json TEXT NOT NULL, PRIMARY KEY(AttemptId,EventId), UNIQUE(AttemptId,Seq))");
                db.Execute("CREATE TABLE IF NOT EXISTS ActiveRuns (Id TEXT PRIMARY KEY REFERENCES Learners(Id), Json TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS Roster (Id TEXT PRIMARY KEY, Json TEXT NOT NULL, TransferId TEXT UNIQUE)");
                db.Execute("CREATE TABLE IF NOT EXISTS Practice (Id TEXT PRIMARY KEY, LearnerId TEXT NOT NULL, Json TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS RefresherGrants (Id TEXT PRIMARY KEY, Json TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS ImportLedger (Id TEXT PRIMARY KEY, Hash TEXT NOT NULL, CreatedUtc TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS ExportLedger (Id TEXT PRIMARY KEY, Hash TEXT NOT NULL, CreatedUtc TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS Quarantine (Id TEXT PRIMARY KEY, Json TEXT NOT NULL)");
                db.Execute("CREATE TABLE IF NOT EXISTS ReviewEvents (Id TEXT PRIMARY KEY, AttemptId TEXT NOT NULL REFERENCES Attempts(Id), Json TEXT NOT NULL)");
                InitializeReviewStorage(version);
                InitializeLearningStorage();
                if(Setting("installation")==null) SetSetting("installation",Guid.NewGuid().ToString("N"));
                if(version<3) ObserveLegacyPreparation();
                db.Execute("PRAGMA user_version=3");
            });
            InstallationId = Setting("installation");
            if (InstallationId == null) { InstallationId = Guid.NewGuid().ToString("N"); SetSetting("installation", InstallationId); }
            } catch { db.Dispose(); throw; }
        }
        string Setting(string id) => db.ExecuteScalar<string>("SELECT Json FROM Settings WHERE Id=?", id);
        void SetSetting(string id, string value) => db.Execute("INSERT OR REPLACE INTO Settings VALUES(?,?)", id, value);
        public LocalProfile[] Profiles() => db.Query<JsonRow>("SELECT Id, Json FROM Learners ORDER BY rowid").Select(r => JsonUtility.FromJson<LocalProfile>(r.Json)).ToArray();
        public LocalProfile Profile(string id) => Profiles().FirstOrDefault(p => p.id == id);
        public LocalProfile CreateLearner(string alias)
        {
            alias = ValidAlias(alias);
            var p = new LocalProfile { id = Guid.NewGuid().ToString("N"), alias = alias, transferId = Guid.NewGuid().ToString("N") };
            db.Execute("INSERT INTO Learners VALUES (?,?)", p.id, JsonUtility.ToJson(p));
            return p;
        }
        public void CompleteOrientation(string id) { var p = RequiredProfile(id); if(p.orientationComplete) return; db.RunInTransaction(()=> { p.orientationComplete=true; SaveProfile(p); AppendLearning(p,"orientation-completed"); }); }
        public void CompleteTeaching(string id) { var p = RequiredProfile(id); if(p.teachingComplete) return; db.RunInTransaction(()=> { p.teachingComplete=true; SaveProfile(p); AppendLearning(p,"teaching-completed"); }); }
        public void SetTeachingIndex(string id, int index)
        {
            var p = RequiredProfile(id);
            p.teachingIndex = Math.Max(0, Math.Min(4,index));
            // The last guided action and its completion flag must survive a restart together.
            db.RunInTransaction(()=> {
                if(p.teachingIndex==4 && !p.teachingComplete) { p.teachingComplete=true; AppendLearning(p,"teaching-completed"); }
                SaveProfile(p);
            });
        }
        LocalProfile RequiredProfile(string id) => Profile(id) ?? throw new InvalidOperationException("Select a local learner first.");
        void SaveProfile(LocalProfile p) => db.Execute("UPDATE Learners SET Json=? WHERE Id=?", JsonUtility.ToJson(p), p.id);
        static string ValidAlias(string alias)
        {
            alias = (alias ?? "").Trim();
            if (alias.Length < 2 || alias.Length > 40 || alias.Any(char.IsControl)) throw new ArgumentException("Use a participant code of 2–40 characters.");
            return alias;
        }
        public AttemptRecord[] History(string learnerId)
        {
            RequiredProfile(learnerId);
            return Records("SELECT Id,Json FROM Attempts WHERE LearnerId=? AND Source=? ORDER BY Seq", learnerId, InstallationId);
        }
        AttemptRecord[] Records(string query, params object[] args) => db.Query<JsonRow>(query, args).Select(r => JsonUtility.FromJson<AttemptRecord>(r.Json)).ToArray();
        public ActiveRun Start(string learnerId, string recoveryOf = null, string missionId=HubToolsAssessment.MissionId)
        {
            var p = RequiredProfile(learnerId);
            bool first=missionId==LocationOneAssessment.FirstMissionId;
            bool board=BoardAssessment.IsScored(missionId);
            if (!first && !board && (!p.orientationComplete || !HasCurrentToolTeaching(learnerId))) throw new InvalidOperationException("Complete orientation and hands-on tool practice first.");
            if (missionId==HubToolsAssessment.MissionId && !CurrentToolTeaching(learnerId).PreparedToolUse && RehearsalStep(learnerId)<WorkshopRehearsal.Steps.Length) throw new InvalidOperationException("Complete the unscored workstation rehearsal before starting an independent check.");
            if(missionId!=HubToolsAssessment.MissionId && missionId!=ToolSafetyAssessment.MissionId && missionId!=LocationOneAssessment.BossMissionId && !first && missionId!=ShortCircuitAssessment.MissionId && !board) throw new InvalidOperationException("Mission is not implemented.");
            // Tool basics (on the board, or the earlier hands-on lessons) and the first connection come first.
            if(board && (!p.orientationComplete || !BasicsComplete(learnerId) || !BoardLessonComplete(learnerId))) throw new InvalidOperationException("Finish the first connection before Madame Short.");
            if(missionId==BoardAssessment.RevengeMissionId && !HasPassed(learnerId,BoardAssessment.MadameMissionId)) throw new InvalidOperationException("Defeat Madame Short before her revenge.");
            // Location 2: the introduction first, then the solo job, then Revvy.
            if(BoardAssessment.IsResidentialScored(missionId) && (!LocationOneCleared(learnerId) || !OutletLessonComplete(learnerId))) throw new InvalidOperationException("Finish the outlet introduction first.");
            if(missionId==BoardAssessment.RevvyMissionId && !HasPassed(learnerId,BoardAssessment.ResSoloMissionId)) throw new InvalidOperationException("Pass the solo outlet job before Revvy.");
            // Location 3: the bonding introduction first, then the solo job, then The Floater.
            if(BoardAssessment.IsSchoolScored(missionId) && (!LocationTwoCleared(learnerId) || !BondLessonComplete(learnerId))) throw new InvalidOperationException("Finish the bonding introduction first.");
            if(missionId==BoardAssessment.FloaterMissionId && !HasPassed(learnerId,BoardAssessment.SchSoloMissionId)) throw new InvalidOperationException("Pass the solo bonding job before The Floater.");
            // Location 4: the lighting introduction first, then the solo job, then Lord Overload.
            if(BoardAssessment.IsFactoryScored(missionId) && (!LocationThreeCleared(learnerId) || !LightLessonComplete(learnerId))) throw new InvalidOperationException("Finish the lighting introduction first.");
            if(missionId==BoardAssessment.OverloadMissionId && !HasPassed(learnerId,BoardAssessment.FacSoloMissionId)) throw new InvalidOperationException("Pass the solo lighting job before Lord Overload.");
            // Location 5: the panel introduction first, then the solo job, then Archibald the Arc.
            if(BoardAssessment.IsPowerScored(missionId) && (!LocationFourCleared(learnerId) || !PanelLessonComplete(learnerId))) throw new InvalidOperationException("Finish the panel introduction first.");
            if(missionId==BoardAssessment.ArchibaldMissionId && !HasPassed(learnerId,BoardAssessment.PwrSoloMissionId)) throw new InvalidOperationException("Pass the solo panel job before Archibald the Arc.");
            if(missionId==ShortCircuitAssessment.MissionId && (!CurrentLocationIntroductionComplete(learnerId) || !CurrentToolTeaching(learnerId).ManualPrepared)) throw new InvalidOperationException("Complete tools, circuit basics and the fault repair practice first.");
            if(missionId==LocationOneAssessment.BossMissionId && (!LocationIntroductionComplete(learnerId) || !CurrentToolTeaching(learnerId).ManualPrepared)) throw new InvalidOperationException("Complete the tools, symbols and guided lamp introduction first.");
            if(missionId==LampAssemblyAssessment.MissionId && !HasPassed(learnerId,HubToolsAssessment.MissionId))
                throw new InvalidOperationException("Pass Tool Identification before building the bulb trainer.");
            if (Active(learnerId) != null) throw new InvalidOperationException("An attempt is already active.");
            if (RefresherRequired(learnerId,missionId)) throw new InvalidOperationException("Complete the targeted refresher before retrying.");
            int seq = 0;
            db.RunInTransaction(() => {
                int.TryParse(Setting("nextSequence"), out seq);
                seq = Math.Max(seq, db.ExecuteScalar<int>("SELECT COALESCE(MAX(Seq),0) FROM Attempts WHERE Source=?", InstallationId)) + 1;
                SetSetting("nextSequence", seq.ToString(System.Globalization.CultureInfo.InvariantCulture));
            });
            var run = new ActiveRun { id = Guid.NewGuid().ToString("N"), learnerId = p.id, transferId = p.transferId, installationId = InstallationId,
                missionId = missionId, contentVersion=board ? BoardAssessment.Version(missionId) : first ? LocationOneAssessment.FirstVersion : missionId==ShortCircuitAssessment.MissionId ? ShortCircuitAssessment.Version : missionId==LocationOneAssessment.BossMissionId ? LocationOneAssessment.Version : missionId==HubToolsAssessment.MissionId ? HubToolsAssessment.Version : LampAssemblyAssessment.Version, startedUtc = DateTime.UtcNow.ToString("O"), sourceSequence = seq, recoveryOfAttemptId = recoveryOf };
            SaveActive(run); return run;
        }
        public ActiveRun Active(string learnerId)
        {
            var json = db.ExecuteScalar<string>("SELECT Json FROM ActiveRuns WHERE Id=?", learnerId);
            return json == null ? null : JsonUtility.FromJson<ActiveRun>(json);
        }
        public void SaveActive(ActiveRun run)
        {
            var profile = RequiredProfile(run.learnerId);
            var active = Active(run.learnerId);
            if (run.transferId != profile.transferId || run.installationId != InstallationId || (active != null && active.id != run.id)) throw new InvalidOperationException("Active attempt identity mismatch.");
            if (db.ExecuteScalar<int>("SELECT COUNT(*) FROM Attempts WHERE Id=?", run.id) > 0) throw new InvalidOperationException("Attempt already finalized.");
            db.Execute("INSERT OR REPLACE INTO ActiveRuns VALUES(?,?)", run.learnerId, JsonUtility.ToJson(run));
        }
        public AttemptRecord Finish(ActiveRun run, EndReason reason)
        {
            var existing = Records("SELECT Id,Json FROM Attempts WHERE Id=?", run.id).FirstOrDefault();
            if (existing != null) return existing;
            var active = Active(run.learnerId);
            if (active == null || active.id != run.id) throw new InvalidOperationException("This attempt is not active.");
            if (reason == EndReason.Abandoned && run.events.Count == 0) { db.Execute("DELETE FROM ActiveRuns WHERE Id=?", run.learnerId); return null; }
            var result = Evaluate(run, reason);
            db.RunInTransaction(() => {
                InsertAttempt(JsonUtility.ToJson(result));
                db.Execute("DELETE FROM ActiveRuns WHERE Id=?", run.learnerId);
                // Keep retry permission through a technical interruption; a valid retry consumes it.
                if (result.IsValid) {
                    string version=run.contentVersion==ShortCircuitAssessment.Version ? ShortCircuitAssessment.Version:run.contentVersion==LocationOneAssessment.Version ? LocationOneAssessment.Version:run.contentVersion==LampAssemblyAssessment.Version ? LampAssemblyAssessment.Version:null;
                    string grantKey=run.missionId==ToolSafetyAssessment.MissionId && version==null ? run.learnerId+":"+ToolSafetyAssessment.MissionId:RefresherKey(run.learnerId,run.missionId);
                    int consumed=db.Execute("DELETE FROM RefresherGrants WHERE Id=?",grantKey);
                    if(run.missionId==HubToolsAssessment.MissionId)
                        consumed+=db.Execute("DELETE FROM RefresherGrants WHERE Id=?",run.learnerId+":"+HubToolsAssessment.TagVersion);
                    if(consumed>0) AppendLearning(RequiredProfile(run.learnerId),"retry-consumed",attemptId:result.id,missionId:run.missionId,contentVersion:version);
                    if(RefresherRequired(run.learnerId,run.missionId)) AppendLearning(RequiredProfile(run.learnerId),"refresher-required",attemptId:result.id,missionId:run.missionId,contentVersion:version);
                }
            });
            return TrainingJson.Copy(result);
        }
        void InsertAttempt(string json)
        {
            var a = JsonUtility.FromJson<AttemptRecord>(json);
            db.Execute("INSERT INTO Attempts VALUES(?,?,?,?,?,?,?)", a.id, a.learnerId, a.transferId, a.installationId, a.sourceSequence, json, TrainingJson.Hash(json));
            foreach (var item in a.items) db.Execute("INSERT INTO Scores VALUES(?,?,?,?)", a.id, item.id, item.points, JsonUtility.ToJson(item));
            foreach (var e in a.events) db.Execute("INSERT INTO Events VALUES(?,?,?,?)", a.id, e.id, e.sequence, JsonUtility.ToJson(e));
        }
        static AttemptRecord Evaluate(ActiveRun run,EndReason reason)
        {
            if(BoardAssessment.IsScored(run.missionId)) return BoardAssessment.Evaluate(run,reason);
            if(run.missionId==LocationOneAssessment.FirstMissionId) return LocationOneAssessment.EvaluateFirst(run,reason);
            if(run.missionId==ShortCircuitAssessment.MissionId) return ShortCircuitAssessment.Evaluate(run,reason);
            if(run.missionId==LocationOneAssessment.BossMissionId) return LocationOneAssessment.Evaluate(run,reason);
            if(run.missionId!=ToolSafetyAssessment.MissionId) return HubToolsAssessment.Evaluate(run,reason);
            if(run.contentVersion==LampAssemblyAssessment.Version) return LampAssemblyAssessment.Evaluate(run,reason);
            if(string.IsNullOrEmpty(run.contentVersion) || run.contentVersion==ToolSafetyAssessment.Version) return ToolSafetyAssessment.Evaluate(run,reason);
            throw new InvalidOperationException("Unsupported second-mission content version.");
        }
        static string RefresherKey(string learnerId,string missionId) => learnerId+":"+(missionId==ShortCircuitAssessment.MissionId ? ShortCircuitAssessment.Version:missionId==LocationOneAssessment.BossMissionId ? LocationOneAssessment.Version:missionId==HubToolsAssessment.MissionId ? HubToolsAssessment.Version : missionId==LampAssemblyAssessment.MissionId ? LampAssemblyAssessment.Version:missionId);
        // Location 1's board bosses are retried directly after a failure, as the game's own Retry.
        public bool RefresherRequired(string learnerId,string missionId=HubToolsAssessment.MissionId) => missionId!=LocationOneAssessment.FirstMissionId && !BoardAssessment.IsScored(missionId) && HistorySummary.NeedsRefresher(History(learnerId).Where(a=>a.missionId==missionId && (missionId!=LampAssemblyAssessment.MissionId || a.contentVersion==LampAssemblyAssessment.Version)))
            && db.ExecuteScalar<int>("SELECT COUNT(*) FROM RefresherGrants WHERE Id=?", RefresherKey(learnerId,missionId)) == 0
            && (missionId!=HubToolsAssessment.MissionId || db.ExecuteScalar<int>("SELECT COUNT(*) FROM RefresherGrants WHERE Id=?",learnerId+":"+HubToolsAssessment.TagVersion)==0);
        public void LogPractice(string learnerId, string toolId, bool success, bool completesRefresher = false, string context = "practice")
        {
            RequiredProfile(learnerId);
            if(completesRefresher) throw new InvalidOperationException("Complete the practical refresher actions before receiving retry permission.");
            var id = Guid.NewGuid().ToString("N");
            var e = new EvidenceEvent { id = id, action = TrainingAction.Place, utc = DateTime.UtcNow.ToString("O"), target = toolId, value = success ? "correct" : "retry" };
            db.RunInTransaction(() => {
                db.Execute("INSERT INTO Practice VALUES(?,?,?)", id, learnerId, JsonUtility.ToJson(e));
                AppendLearning(RequiredProfile(learnerId),context,toolId,success ? "correct" : "retry");

            });
        }
        public bool InstructorConfigured => Setting("instructorPin") != null;
        public void SetupInstructor(string setupCode, string expectedCodeHash, string pin)
        {
            if (InstructorConfigured) throw new InvalidOperationException("Instructor mode is already configured.");
            if (string.IsNullOrEmpty(expectedCodeHash) || TrainingJson.Hash(setupCode ?? "") != expectedCodeHash) throw new ArgumentException("Setup code does not match this development installation.");
            if (pin == null || pin.Length < 6 || pin.Length > 32) throw new ArgumentException("Use a PIN/passphrase of 6–32 characters.");
            var salt = new byte[16]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            SetSetting("instructorPin", Convert.ToBase64String(salt) + ":" + PinHash(pin, salt)); instructorAuthenticated = true;
        }
        static string PinHash(string pin, byte[] salt) { using (var k = new Rfc2898DeriveBytes(pin, salt, 100000, HashAlgorithmName.SHA256)) return Convert.ToBase64String(k.GetBytes(32)); }
        public bool LoginInstructor(string pin)
        {
            var stored = Setting("instructorPin"); if (stored == null) return false;
            var parts = stored.Split(':'); var actual = PinHash(pin ?? "", Convert.FromBase64String(parts[0]));
            int diff = actual.Length ^ parts[1].Length; for (int i = 0; i < Math.Min(actual.Length, parts[1].Length); i++) diff |= actual[i] ^ parts[1][i];
            return instructorAuthenticated = diff == 0;
        }
        public void LogoutInstructor() => instructorAuthenticated = false;
        void RequireInstructor() { if (!instructorAuthenticated) throw new UnauthorizedAccessException("Unlock Instructor Mode first."); }
        public RosterStudent[] Roster() { RequireInstructor(); return db.Query<JsonRow>("SELECT Id,Json FROM Roster ORDER BY rowid").Select(r => JsonUtility.FromJson<RosterStudent>(r.Json)).ToArray(); }
        public RosterStudent AddStudent(string alias, bool consent)
        {
            RequireInstructor(); if (!consent) throw new ArgumentException("Student agreement is required.");
            var student = new RosterStudent { id = Guid.NewGuid().ToString("N"), alias = ValidAlias(alias), consent = true };
            db.Execute("INSERT INTO Roster VALUES(?,?,NULL)", student.id, JsonUtility.ToJson(student)); return student;
        }
        public AttemptRecord[] StudentHistory(string id)
        {
            var student = Roster().FirstOrDefault(s => s.id == id) ?? throw new ArgumentException("Unknown roster student.");
            return Records("SELECT Id,Json FROM Attempts WHERE TransferId=? ORDER BY Source,Seq", student.transferId ?? "");
        }
        public string Export(string learnerId)
        {
            var p = RequiredProfile(learnerId);
            string result = null;
            db.RunInTransaction(() => {
            var payload = new TransferPayload { schemaVersion=3, exportId = Guid.NewGuid().ToString("N"), createdUtc = DateTime.UtcNow.ToString("O"), sourceInstallationId = InstallationId,
                learnerId = p.id, transferId = p.transferId, appVersion = Application.version,
                attempts = db.Query<JsonRow>("SELECT Id,Json FROM Attempts WHERE LearnerId=? AND Source=? ORDER BY Seq", learnerId, InstallationId).Select(r => r.Json).ToArray(),
                practice = db.Query<JsonRow>("SELECT Id,Json FROM Practice WHERE LearnerId=? ORDER BY rowid", learnerId).Select(r => r.Json).ToArray(),
                reviews = LocalReviewRows(learnerId).Select(r => r.Json).ToArray(),
                learning = LocalLearningRows(learnerId).Select(r=>r.Json).ToArray() };
            var json = JsonUtility.ToJson(payload); var envelope = new TransferEnvelope { payload = json, checksum = TrainingJson.Hash(json) };
            result = JsonUtility.ToJson(envelope);
            if (Encoding.UTF8.GetByteCount(result) > MaxTransferBytes) throw new InvalidDataException("History exceeds this version's 25 MiB transfer limit.");
            db.Execute("INSERT INTO ExportLedger VALUES(?,?,?)", payload.exportId, envelope.checksum, payload.createdUtc);
            });
            return result;
        }
        public ImportPreview Preview(string json)
        {
            RequireInstructor();
            if (json == null || Encoding.UTF8.GetByteCount(json) > MaxTransferBytes) throw new InvalidDataException("Transfer exceeds 25 MiB.");
            TransferEnvelope envelope; TransferPayload p;
            try {
                envelope = JsonUtility.FromJson<TransferEnvelope>(json);
                if (envelope == null || envelope.algorithm != "SHA256-UTF8-payload-1" || string.IsNullOrEmpty(envelope.payload) || TrainingJson.Hash(envelope.payload) != envelope.checksum) throw new InvalidDataException("Transfer checksum mismatch.");
                p = JsonUtility.FromJson<TransferPayload>(envelope.payload);
            } catch (ArgumentException ex) { throw new InvalidDataException("Unreadable transfer file.", ex); }
            if (p == null || p.schemaVersion<1 || p.schemaVersion>3 || !Id(p.exportId) || !Id(p.learnerId) || !Id(p.transferId) || !Id(p.sourceInstallationId) || !DateTime.TryParse(p.createdUtc, out _) || p.attempts == null || p.attempts.Length > 50000 || p.practice == null || p.practice.Length > 500000)
                throw new InvalidDataException("Unsupported or incomplete transfer.");
            if(p.schemaVersion>=2 && (p.reviews==null || p.reviews.Length>500000)) throw new InvalidDataException("Missing or excessive review history.");
            if(p.schemaVersion==1 && p.reviews!=null && p.reviews.Length>0) throw new InvalidDataException("Review history requires transfer schema 2.");
            if(p.schemaVersion==3 && (p.learning==null || p.learning.Length>500000)) throw new InvalidDataException("Missing or excessive learning history.");
            if(p.schemaVersion<3 && p.learning!=null && p.learning.Length>0) throw new InvalidDataException("Learning history requires transfer schema 3.");
            var ledgerHash = db.ExecuteScalar<string>("SELECT Hash FROM ImportLedger WHERE Id=?", p.exportId);
            if (ledgerHash != null && ledgerHash != envelope.checksum) throw new InvalidDataException("Export ID conflicts with an earlier import.");
            var preview = new ImportPreview { payload = p, checksum = envelope.checksum, learnerId = p.learnerId, transferId = p.transferId, createdUtc = p.createdUtc,
                includesReviewHistory=p.schemaVersion>=2, includesLearningHistory=p.schemaVersion==3, attempts=new Dictionary<string,AttemptRecord>(), attemptHashes=new Dictionary<string,string>() };
            var ids = new HashSet<string>(); int eventCount = 0;
            foreach (var row in p.attempts)
            {
                var a = ValidateAttempt(row, p); eventCount += a.events.Length;
                if (eventCount > 500000 || !ids.Add(a.id)) throw new InvalidDataException("Duplicate attempt IDs or excessive event count.");
                preview.attempts.Add(a.id,a);
                preview.attemptHashes.Add(a.id,TrainingJson.Hash(row));
                var hash = db.ExecuteScalar<string>("SELECT Hash FROM Attempts WHERE Id=?", a.id);
                if (hash == null) preview.added++; else if (hash == preview.attemptHashes[a.id]) preview.unchanged++; else preview.conflicts++;
            }
            foreach (var row in p.practice) { var e = JsonUtility.FromJson<EvidenceEvent>(row); if (e == null || !Id(e.id) || !DateTime.TryParse(e.utc, out _)) throw new InvalidDataException("Invalid practice event."); }
            if((long)eventCount+p.practice.Length+(p.reviews?.Length ?? 0)+(p.learning?.Length ?? 0)>500000) throw new InvalidDataException("Transfer exceeds the combined event limit.");
            PreviewReviews(preview);
            PreviewLearning(preview);
            return preview;
        }
        static bool Id(string value) => Guid.TryParse(value, out _);
        static bool SupportedAttemptVersion(AttemptRecord a)
        {
            if(BoardAssessment.IsScored(a.missionId)) return a.contentVersion==BoardAssessment.Version(a.missionId) && a.rubricVersion==BoardAssessment.RubricOf(a.missionId) && a.feedbackVersion==BoardAssessment.FeedbackOf(a.missionId);
            if(a.missionId==LocationOneAssessment.FirstMissionId) return a.contentVersion==LocationOneAssessment.FirstVersion && a.rubricVersion==LocationOneAssessment.FirstRubricVersion && a.feedbackVersion==LocationOneAssessment.FirstFeedbackVersion;
            if(a.missionId==ShortCircuitAssessment.MissionId) return a.contentVersion==ShortCircuitAssessment.Version && a.rubricVersion==ShortCircuitAssessment.RubricVersion && a.feedbackVersion==ShortCircuitAssessment.FeedbackVersion;
            if(a.missionId==LocationOneAssessment.BossMissionId) return a.contentVersion==LocationOneAssessment.Version && a.rubricVersion==LocationOneAssessment.RubricVersion && a.feedbackVersion==LocationOneAssessment.FeedbackVersion;
            if(a.missionId==ToolSafetyAssessment.MissionId) return a.contentVersion==ToolSafetyAssessment.Version && a.rubricVersion=="gdd-0.8.1" && a.feedbackVersion=="tool-safety-1"
                || a.contentVersion==LampAssemblyAssessment.Version && (a.rubricVersion==LampAssemblyAssessment.RubricVersion || a.rubricVersion==LampAssemblyAssessment.SimpleRubricVersion || a.rubricVersion==LampAssemblyAssessment.ControlledRubricVersion) && a.feedbackVersion==LampAssemblyAssessment.FeedbackVersion;
            return a.contentVersion==HubToolsAssessment.LegacyVersion && a.rubricVersion=="gdd-0.8.1" && a.feedbackVersion=="coaching-1"
                || a.contentVersion==HubToolsAssessment.TagVersion && a.rubricVersion==HubToolsAssessment.TagRubricVersion && a.feedbackVersion==HubToolsAssessment.TagFeedbackVersion
                || a.contentVersion==HubToolsAssessment.Version && a.rubricVersion==HubToolsAssessment.RubricVersion && a.feedbackVersion==HubToolsAssessment.FeedbackVersion;
        }
        static AttemptRecord ValidateAttempt(string json, TransferPayload p)
        {
            var a = JsonUtility.FromJson<AttemptRecord>(json);
            if (a == null || !Id(a.id) || a.learnerId != p.learnerId || a.transferId != p.transferId || a.installationId != p.sourceInstallationId
                || (a.missionId != HubToolsAssessment.MissionId && a.missionId!=ToolSafetyAssessment.MissionId && a.missionId!=LocationOneAssessment.BossMissionId && a.missionId!=LocationOneAssessment.FirstMissionId && a.missionId!=ShortCircuitAssessment.MissionId && !BoardAssessment.IsScored(a.missionId))
                || !SupportedAttemptVersion(a)
                || a.dataset != "InternalDevelopment" || a.items == null || a.events == null || a.failedGates == null || a.feedback == null || a.sourceSequence < 1
                || !DateTime.TryParse(a.startedUtc, out _) || !DateTime.TryParse(a.endedUtc, out _) || !Enum.IsDefined(typeof(EndReason), a.reason)
                || float.IsNaN(a.activeSeconds) || float.IsInfinity(a.activeSeconds) || a.activeSeconds < 0)
                throw new InvalidDataException("Invalid attempt identity, metadata or unsupported content version.");
            var ids = new HashSet<string>(); int seq = 0;
            foreach (var e in a.events)
                if (e == null || !Id(e.id) || !ids.Add(e.id) || e.sequence != ++seq || !Enum.IsDefined(typeof(TrainingAction), e.action) || !DateTime.TryParse(e.utc, out _)
                    || float.IsNaN(e.activeSeconds) || float.IsInfinity(e.activeSeconds) || e.activeSeconds < 0 || e.activeSeconds > a.activeSeconds)
                    throw new InvalidDataException("Invalid event order or timing.");
            var run = new ActiveRun { id = a.id, learnerId = a.learnerId, transferId = a.transferId, installationId = a.installationId, missionId = a.missionId, contentVersion=a.contentVersion,
                startedUtc = a.startedUtc, sourceSequence = a.sourceSequence, inputProfile = a.inputProfile, activeSeconds = a.activeSeconds, events = a.events.ToList() };
            AttemptRecord expected;
            try { expected=Evaluate(run,a.reason); } catch(InvalidOperationException ex) { throw new InvalidDataException("Invalid mission action evidence.",ex); }
            if (expected.reason != a.reason || expected.rubricVersion != a.rubricVersion || expected.fixtureVersion != a.fixtureVersion || expected.outcome != a.outcome || expected.score != a.score || expected.task != a.task || expected.procedure != a.procedure || expected.accuracy != a.accuracy || expected.safety != a.safety
                || JsonUtility.ToJson(new ItemWrapper { items = expected.items }) != JsonUtility.ToJson(new ItemWrapper { items = a.items })
                || JsonUtility.ToJson(new GateWrapper { gates=expected.failedGates })!=JsonUtility.ToJson(new GateWrapper { gates=a.failedGates })
                || JsonUtility.ToJson(new FeedbackWrapper { cards = expected.feedback }) != JsonUtility.ToJson(new FeedbackWrapper { cards = a.feedback }))
                throw new InvalidDataException("Scores/feedback do not agree with the versioned evidence.");
            return a;
        }
        [Serializable] sealed class ItemWrapper { public RubricScore[] items; }
        [Serializable] sealed class GateWrapper { public GateEvidence[] gates; }
        [Serializable] sealed class FeedbackWrapper { public CoachingCard[] cards; }
        public ImportPreview Import(string json, string studentId)
        {
            var preview = Preview(json); var p = preview.payload;
            var student = Roster().FirstOrDefault(s => s.id == studentId) ?? throw new ArgumentException("Select a consenting roster student.");
            if (!student.consent || (student.transferId != null && student.transferId != "" && student.transferId != p.transferId)) throw new InvalidOperationException("This student is linked to a different Transfer ID.");
            if (Roster().Any(s => s.id != studentId && s.transferId == p.transferId)) throw new InvalidOperationException("This Transfer ID is already assigned to another student.");
            db.RunInTransaction(() => {
                student.transferId = p.transferId;
                db.Execute("UPDATE Roster SET Json=?,TransferId=? WHERE Id=?", JsonUtility.ToJson(student), student.transferId, student.id);
                foreach (var row in p.attempts)
                {
                    var a = JsonUtility.FromJson<AttemptRecord>(row);
                    var hash = db.ExecuteScalar<string>("SELECT Hash FROM Attempts WHERE Id=?", a.id);
                    if (hash == null) InsertAttempt(row);
                    else if (hash != TrainingJson.Hash(row)) db.Execute("INSERT OR IGNORE INTO Quarantine VALUES(?,?)", p.exportId + ":" + a.id, row);
                }
                foreach (var row in p.practice) { var e = JsonUtility.FromJson<EvidenceEvent>(row); db.Execute("INSERT OR IGNORE INTO Practice VALUES(?,?,?)", e.id, p.learnerId, row); }
                ImportReviews(preview);
                ImportLearning(preview);
                db.Execute("INSERT OR IGNORE INTO ImportLedger VALUES(?,?,?)", p.exportId, preview.checksum, DateTime.UtcNow.ToString("O"));
            });
            return preview;
        }
        public void Dispose() => db.Dispose();
    }
}
