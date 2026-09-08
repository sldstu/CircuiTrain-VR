using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CircuiTrain.Missions;
using CircuiTrain.UI;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Dashboard
{
    /// <summary>TESDA-style competency attainment outcome for a single learner session, as tracked by the instructor dashboard.</summary>
    public enum CompetencyAttainmentStatus
    {
        InProgress,
        Passed,
        Failed
    }

    /// <summary>How long a single mission task took, for the per-task timing breakdown on a <see cref="SessionRecord"/>.</summary>
    [Serializable]
    public class TaskTimeEntry
    {
        public string TaskId;
        public float TimeSeconds;

        public TaskTimeEntry() { }

        public TaskTimeEntry(string taskId, float timeSeconds)
        {
            TaskId = taskId;
            TimeSeconds = timeSeconds;
        }
    }

    /// <summary>
    /// All analytics data captured for one learner's attempt at one competency unit: identity,
    /// pre/post-test scores, safety violations, timing, and the final competency attainment
    /// status. Persisted as JSON via <see cref="InstructorDashboard.SaveSession"/>.
    /// </summary>
    [Serializable]
    public class SessionRecord
    {
        /// <summary>Stable identifier used by <see cref="InstructorDashboard.SaveSession"/> to update rather than duplicate an existing record.</summary>
        public string SessionId = Guid.NewGuid().ToString();

        public string StudentName;
        public string StudentId;
        public string CompetencyUnit;

        /// <summary>0-10.</summary>
        public float PreTestScore;

        /// <summary>0-10.</summary>
        public float PostTestScore;

        public int SafetyViolationsCount;
        public List<PecViolationType> ViolationTypesCommitted = new List<PecViolationType>();

        /// <summary>0-100.</summary>
        public float TaskCompletionRate;

        public List<TaskTimeEntry> TaskTimes = new List<TaskTimeEntry>();

        public float SessionDurationSeconds;
        public CompetencyAttainmentStatus Status = CompetencyAttainmentStatus.InProgress;

        /// <summary>ISO 8601 UTC timestamp (round-trippable via DateTime.Parse), used for date-range filtering.</summary>
        public string SessionStartTimeUtc;

        /// <summary>ISO 8601 UTC timestamp, set by <see cref="InstructorDashboard.EndSession"/>.</summary>
        public string SessionEndTimeUtc;
    }

    /// <summary>Aggregated stats for one student across every session on record, returned by <see cref="InstructorDashboard.GetStudentSummary"/>.</summary>
    [Serializable]
    public class StudentSummary
    {
        public string StudentId;
        public int TotalSessions;
        public float AveragePreTestScore;
        public float AveragePostTestScore;
        public float AverageTaskCompletionRate;
        public int TotalSafetyViolations;
        public int SessionsPassed;
        public int SessionsFailed;
        public int SessionsInProgress;
        public float AverageSessionDurationSeconds;
    }

    /// <summary>
    /// Aggregates learner analytics (attempts, errors, PEC violations, completion times) across
    /// missions and exposes them for instructor review and monitoring. Tracks one "current"
    /// in-progress <see cref="SessionRecord"/> at a time (started via <see cref="BeginSession"/>),
    /// mirrors it on a live uGUI panel, and persists finished sessions as JSON under
    /// <see cref="Application.persistentDataPath"/> for later review, CSV export, and reporting.
    ///
    /// If a <see cref="CircuiTrain.Missions.MissionManager"/> is assigned, the current session is
    /// auto-finalized when that mission ends (<see cref="MissionManager.OnMissionResult"/>).
    /// Otherwise call <see cref="EndSession"/> directly (e.g. for a written pre/post-test flow
    /// with no mission involved).
    /// </summary>
    public class InstructorDashboard : MonoBehaviour
    {
        [Header("Dependencies (optional integrations)")]
        [SerializeField]
        [Tooltip("If assigned, the current session auto-finalizes (Passed/Failed) when this mission ends.")]
        private MissionManager missionManager;

        [SerializeField]
        [Tooltip("If assigned, mirrors competency unit / completion rate onto this HUD's existing display API.")]
        private UIManager uiManager;

        [Header("Live Session Panel")]
        [SerializeField]
        private GameObject sessionPanel;

        [SerializeField]
        private Text studentNameLabel;

        [SerializeField]
        private Text studentIdLabel;

        [SerializeField]
        private Text competencyUnitLabel;

        [SerializeField]
        private Text preTestScoreLabel;

        [SerializeField]
        private Text postTestScoreLabel;

        [SerializeField]
        private Text violationsLabel;

        [SerializeField]
        private Text completionRateLabel;

        [SerializeField]
        private Text sessionDurationLabel;

        [SerializeField]
        private Text statusLabel;

        [Header("Persistence (relative to Application.persistentDataPath)")]
        [SerializeField]
        private string sessionsFileName = "instructor_sessions.json";

        [SerializeField]
        private string csvExportFileName = "instructor_sessions_export.csv";

        [SerializeField]
        private string reportFileName = "instructor_report.txt";

        /// <summary>The session currently being tracked (started via <see cref="BeginSession"/>), or null between sessions.</summary>
        public SessionRecord CurrentSession => currentSession;

        private SessionRecord currentSession;
        private float sessionStartRealtime;
        private bool isSubscribedToMission;

        private string SessionsFilePath => Path.Combine(Application.persistentDataPath, sessionsFileName);
        private string CsvExportFilePath => Path.Combine(Application.persistentDataPath, csvExportFileName);
        private string ReportFilePath => Path.Combine(Application.persistentDataPath, reportFileName);

        private void Awake()
        {
            if (missionManager == null)
            {
                Debug.LogWarning("[InstructorDashboard] No MissionManager assigned — sessions won't auto-finalize on mission completion; call EndSession() manually.");
            }
        }

        private void OnEnable()
        {
            SubscribeToMission();
        }

        private void OnDisable()
        {
            UnsubscribeFromMission();
        }

        private void Update()
        {
            if (currentSession == null || currentSession.Status != CompetencyAttainmentStatus.InProgress)
            {
                return;
            }

            currentSession.SessionDurationSeconds = Time.realtimeSinceStartup - sessionStartRealtime;
            RefreshSessionPanel();
        }

        /// <summary>
        /// Starts tracking a new learner session: student identity, competency unit, and
        /// pre-test score (0-10). Shows the live session panel. Overwrites any previously
        /// tracked (but not yet ended) session.
        /// </summary>
        public SessionRecord BeginSession(string studentName, string studentId, string competencyUnit, float preTestScore)
        {
            currentSession = new SessionRecord
            {
                StudentName = studentName,
                StudentId = studentId,
                CompetencyUnit = competencyUnit,
                PreTestScore = Mathf.Clamp(preTestScore, 0f, 10f),
                Status = CompetencyAttainmentStatus.InProgress,
                SessionStartTimeUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            };

            sessionStartRealtime = Time.realtimeSinceStartup;

            if (sessionPanel != null)
            {
                sessionPanel.SetActive(true);
            }

            if (uiManager != null)
            {
                uiManager.SetCompetencyUnitName(competencyUnit);
            }

            RefreshSessionPanel();

            Debug.Log($"[InstructorDashboard] Session started for '{studentName}' ({studentId}) — unit '{competencyUnit}', pre-test {currentSession.PreTestScore:0.0}/10.");
            return currentSession;
        }

        /// <summary>Records how long a single task took in the current session's per-task timing breakdown.</summary>
        public void RecordTaskTime(string taskId, float timeSeconds)
        {
            if (currentSession == null)
            {
                Debug.LogWarning("[InstructorDashboard] RecordTaskTime: no active session. Call BeginSession first.");
                return;
            }

            currentSession.TaskTimes.Add(new TaskTimeEntry(taskId, timeSeconds));
            Debug.Log($"[InstructorDashboard] Task '{taskId}' recorded at {timeSeconds:0.0}s for student '{currentSession.StudentId}'.");
        }

        /// <summary>Records a PEC violation against the current session (count + violation type), refreshing the live panel.</summary>
        public void RecordViolation(PECViolation violation)
        {
            if (currentSession == null)
            {
                Debug.LogWarning("[InstructorDashboard] RecordViolation: no active session. Call BeginSession first.");
                return;
            }

            if (violation == null)
            {
                Debug.LogWarning("[InstructorDashboard] RecordViolation called with a null violation. Ignoring.");
                return;
            }

            currentSession.SafetyViolationsCount++;
            currentSession.ViolationTypesCommitted.Add(violation.ViolationType);

            RefreshSessionPanel();

            Debug.LogWarning($"[InstructorDashboard] Violation recorded for '{currentSession.StudentId}': {violation}");
        }

        /// <summary>Updates the current session's task completion rate (0-100), mirroring it onto the assigned UIManager if present.</summary>
        public void UpdateTaskCompletionRate(float percentage)
        {
            if (currentSession == null)
            {
                Debug.LogWarning("[InstructorDashboard] UpdateTaskCompletionRate: no active session.");
                return;
            }

            currentSession.TaskCompletionRate = Mathf.Clamp(percentage, 0f, 100f);
            RefreshSessionPanel();

            if (uiManager != null)
            {
                uiManager.UpdateProgress(currentSession.TaskCompletionRate);
            }

            Debug.Log($"[InstructorDashboard] Task completion rate updated: {currentSession.TaskCompletionRate:0.0}% for student '{currentSession.StudentId}'.");
        }

        /// <summary>Records the post-test score (0-10) on the current session.</summary>
        public void SetPostTestScore(float score)
        {
            if (currentSession == null)
            {
                Debug.LogWarning("[InstructorDashboard] SetPostTestScore: no active session.");
                return;
            }

            currentSession.PostTestScore = Mathf.Clamp(score, 0f, 10f);
            RefreshSessionPanel();

            Debug.Log($"[InstructorDashboard] Post-test score set to {currentSession.PostTestScore:0.0}/10 for student '{currentSession.StudentId}'.");
        }

        /// <summary>
        /// Finalizes the current session with the given competency status, stamps its end time
        /// and duration, saves it to disk via <see cref="SaveSession"/>, and clears it as the
        /// active session. Returns the finished record, or null if no session was active.
        /// </summary>
        public SessionRecord EndSession(CompetencyAttainmentStatus finalStatus, float postTestScore)
        {
            if (currentSession == null)
            {
                Debug.LogWarning("[InstructorDashboard] EndSession: no active session to end.");
                return null;
            }

            currentSession.PostTestScore = Mathf.Clamp(postTestScore, 0f, 10f);
            currentSession.Status = finalStatus;
            currentSession.SessionDurationSeconds = Time.realtimeSinceStartup - sessionStartRealtime;
            currentSession.SessionEndTimeUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            RefreshSessionPanel();
            SaveSession(currentSession);

            Debug.Log($"[InstructorDashboard] Session ended for '{currentSession.StudentId}' — status {finalStatus}, post-test {currentSession.PostTestScore:0.0}/10, duration {currentSession.SessionDurationSeconds:0.0}s.");

            SessionRecord finished = currentSession;
            currentSession = null;
            return finished;
        }

        /// <summary>
        /// Persists <paramref name="record"/> to <see cref="Application.persistentDataPath"/> as
        /// JSON, updating the existing entry with the same <see cref="SessionRecord.SessionId"/>
        /// if one exists, or appending a new one otherwise.
        /// </summary>
        public void SaveSession(SessionRecord record)
        {
            if (record == null)
            {
                Debug.LogWarning("[InstructorDashboard] SaveSession called with a null record. Ignoring.");
                return;
            }

            List<SessionRecord> sessions = LoadAllSessions();

            int existingIndex = sessions.FindIndex(s => s.SessionId == record.SessionId);
            if (existingIndex >= 0)
            {
                sessions[existingIndex] = record;
            }
            else
            {
                sessions.Add(record);
            }

            var wrapper = new SessionRecordListWrapper { Sessions = sessions };
            string json = JsonUtility.ToJson(wrapper, true);

            try
            {
                File.WriteAllText(SessionsFilePath, json);
                Debug.Log($"[InstructorDashboard] SaveSession: saved session '{record.SessionId}' for student '{record.StudentId}'. Total sessions on disk: {sessions.Count}. Path: {SessionsFilePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[InstructorDashboard] SaveSession failed to write '{SessionsFilePath}': {e.Message}");
            }
        }

        /// <summary>Loads every persisted session from <see cref="Application.persistentDataPath"/>. Returns an empty list if no sessions file exists yet.</summary>
        public List<SessionRecord> LoadAllSessions()
        {
            if (!File.Exists(SessionsFilePath))
            {
                Debug.Log($"[InstructorDashboard] LoadAllSessions: no sessions file found at '{SessionsFilePath}'. Returning empty list.");
                return new List<SessionRecord>();
            }

            try
            {
                string json = File.ReadAllText(SessionsFilePath);
                var wrapper = JsonUtility.FromJson<SessionRecordListWrapper>(json);
                List<SessionRecord> sessions = wrapper != null && wrapper.Sessions != null ? wrapper.Sessions : new List<SessionRecord>();

                Debug.Log($"[InstructorDashboard] LoadAllSessions: loaded {sessions.Count} session(s) from '{SessionsFilePath}'.");
                return sessions;
            }
            catch (Exception e)
            {
                Debug.LogError($"[InstructorDashboard] LoadAllSessions failed to read '{SessionsFilePath}': {e.Message}");
                return new List<SessionRecord>();
            }
        }

        /// <summary>Exports every persisted session as a CSV file under <see cref="Application.persistentDataPath"/> and returns its path.</summary>
        public string ExportSessionsToCSV()
        {
            List<SessionRecord> sessions = LoadAllSessions();
            var csv = new StringBuilder();

            csv.AppendLine("SessionId,StudentName,StudentId,CompetencyUnit,PreTestScore,PostTestScore,SafetyViolationsCount,ViolationTypes,TaskCompletionRate,SessionDurationSeconds,Status,SessionStartTimeUtc,SessionEndTimeUtc");

            foreach (var session in sessions)
            {
                string violationTypes = string.Join(";", session.ViolationTypesCommitted);

                csv.AppendLine(string.Join(",",
                    EscapeCsvField(session.SessionId),
                    EscapeCsvField(session.StudentName),
                    EscapeCsvField(session.StudentId),
                    EscapeCsvField(session.CompetencyUnit),
                    session.PreTestScore.ToString("0.0", CultureInfo.InvariantCulture),
                    session.PostTestScore.ToString("0.0", CultureInfo.InvariantCulture),
                    session.SafetyViolationsCount.ToString(CultureInfo.InvariantCulture),
                    EscapeCsvField(violationTypes),
                    session.TaskCompletionRate.ToString("0.0", CultureInfo.InvariantCulture),
                    session.SessionDurationSeconds.ToString("0.0", CultureInfo.InvariantCulture),
                    session.Status.ToString(),
                    EscapeCsvField(session.SessionStartTimeUtc),
                    EscapeCsvField(session.SessionEndTimeUtc)));
            }

            try
            {
                File.WriteAllText(CsvExportFilePath, csv.ToString());
                Debug.Log($"[InstructorDashboard] ExportSessionsToCSV: exported {sessions.Count} session(s) to '{CsvExportFilePath}'.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[InstructorDashboard] ExportSessionsToCSV failed to write '{CsvExportFilePath}': {e.Message}");
            }

            return CsvExportFilePath;
        }

        /// <summary>Returns aggregated stats (averages, totals, pass/fail counts) across every persisted session for the given student.</summary>
        public StudentSummary GetStudentSummary(string studentId)
        {
            List<SessionRecord> sessions = LoadAllSessions().FindAll(s => s.StudentId == studentId);
            var summary = new StudentSummary { StudentId = studentId, TotalSessions = sessions.Count };

            if (sessions.Count == 0)
            {
                Debug.LogWarning($"[InstructorDashboard] GetStudentSummary: no sessions found for student '{studentId}'.");
                return summary;
            }

            float preTotal = 0f, postTotal = 0f, completionTotal = 0f, durationTotal = 0f;

            foreach (var session in sessions)
            {
                preTotal += session.PreTestScore;
                postTotal += session.PostTestScore;
                completionTotal += session.TaskCompletionRate;
                durationTotal += session.SessionDurationSeconds;
                summary.TotalSafetyViolations += session.SafetyViolationsCount;

                switch (session.Status)
                {
                    case CompetencyAttainmentStatus.Passed:
                        summary.SessionsPassed++;
                        break;
                    case CompetencyAttainmentStatus.Failed:
                        summary.SessionsFailed++;
                        break;
                    default:
                        summary.SessionsInProgress++;
                        break;
                }
            }

            summary.AveragePreTestScore = preTotal / sessions.Count;
            summary.AveragePostTestScore = postTotal / sessions.Count;
            summary.AverageTaskCompletionRate = completionTotal / sessions.Count;
            summary.AverageSessionDurationSeconds = durationTotal / sessions.Count;

            Debug.Log($"[InstructorDashboard] GetStudentSummary: '{studentId}' — {sessions.Count} session(s), avg pre-test {summary.AveragePreTestScore:0.0}, avg post-test {summary.AveragePostTestScore:0.0}, {summary.SessionsPassed} passed / {summary.SessionsFailed} failed.");
            return summary;
        }

        /// <summary>Returns every persisted session for the given competency unit (case-insensitive).</summary>
        public List<SessionRecord> FilterSessionsByCompetencyUnit(string competencyUnit)
        {
            List<SessionRecord> filtered = LoadAllSessions().FindAll(s =>
                !string.IsNullOrEmpty(s.CompetencyUnit) &&
                s.CompetencyUnit.Equals(competencyUnit, StringComparison.OrdinalIgnoreCase));

            Debug.Log($"[InstructorDashboard] FilterSessionsByCompetencyUnit: found {filtered.Count} session(s) for unit '{competencyUnit}'.");
            return filtered;
        }

        /// <summary>Returns every persisted session whose start time (UTC) falls within [<paramref name="startUtc"/>, <paramref name="endUtc"/>].</summary>
        public List<SessionRecord> FilterSessionsByDateRange(DateTime startUtc, DateTime endUtc)
        {
            var result = new List<SessionRecord>();

            foreach (var session in LoadAllSessions())
            {
                if (DateTime.TryParse(session.SessionStartTimeUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime sessionStart)
                    && sessionStart >= startUtc && sessionStart <= endUtc)
                {
                    result.Add(session);
                }
            }

            Debug.Log($"[InstructorDashboard] FilterSessionsByDateRange: found {result.Count} session(s) between {startUtc:u} and {endUtc:u}.");
            return result;
        }

        /// <summary>
        /// Builds a formatted, human-readable text summary of every persisted session (one block
        /// per session), saves it to <see cref="Application.persistentDataPath"/>, and returns it.
        /// </summary>
        public string GenerateReport()
        {
            List<SessionRecord> sessions = LoadAllSessions();
            var report = new StringBuilder();

            report.AppendLine("=== CircuiTrain-VR Instructor Report ===");
            report.AppendLine($"Generated: {DateTime.UtcNow:u}");
            report.AppendLine($"Total sessions on record: {sessions.Count}");
            report.AppendLine();

            foreach (var session in sessions)
            {
                report.AppendLine($"Student: {session.StudentName} ({session.StudentId})");
                report.AppendLine($"  Competency Unit: {session.CompetencyUnit}");
                report.AppendLine($"  Pre-Test: {session.PreTestScore:0.0}/10   Post-Test: {session.PostTestScore:0.0}/10");
                report.AppendLine($"  Task Completion: {session.TaskCompletionRate:0.0}%   Duration: {session.SessionDurationSeconds:0.0}s");
                report.AppendLine($"  Safety Violations: {session.SafetyViolationsCount} ({string.Join(", ", session.ViolationTypesCommitted)})");
                report.AppendLine($"  Status: {session.Status}");
                report.AppendLine($"  Session: {session.SessionStartTimeUtc} -> {session.SessionEndTimeUtc}");
                report.AppendLine();
            }

            string reportText = report.ToString();

            try
            {
                File.WriteAllText(ReportFilePath, reportText);
                Debug.Log($"[InstructorDashboard] GenerateReport: report for {sessions.Count} session(s) saved to '{ReportFilePath}'.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[InstructorDashboard] GenerateReport failed to write '{ReportFilePath}': {e.Message}");
            }

            return reportText;
        }

        private void SubscribeToMission()
        {
            if (isSubscribedToMission || missionManager == null)
            {
                return;
            }

            missionManager.OnMissionResult += HandleMissionResult;
            isSubscribedToMission = true;
        }

        private void UnsubscribeFromMission()
        {
            if (!isSubscribedToMission || missionManager == null)
            {
                return;
            }

            missionManager.OnMissionResult -= HandleMissionResult;
            isSubscribedToMission = false;
        }

        private void HandleMissionResult(MissionResultEventArgs args)
        {
            if (currentSession == null)
            {
                Debug.Log($"[InstructorDashboard] Mission result received ({args.Rating}) but no active session is being tracked — ignoring.");
                return;
            }

            CompetencyAttainmentStatus status = args.Rating == CompetencyRating.Competent
                ? CompetencyAttainmentStatus.Passed
                : CompetencyAttainmentStatus.Failed;

            float completionRate = missionManager.Objectives.Count > 0
                ? (missionManager.CurrentObjectiveIndex / (float)missionManager.Objectives.Count) * 100f
                : currentSession.TaskCompletionRate;

            UpdateTaskCompletionRate(completionRate);
            EndSession(status, currentSession.PostTestScore);
        }

        private void RefreshSessionPanel()
        {
            if (currentSession == null)
            {
                return;
            }

            if (studentNameLabel != null)
            {
                studentNameLabel.text = currentSession.StudentName;
            }

            if (studentIdLabel != null)
            {
                studentIdLabel.text = currentSession.StudentId;
            }

            if (competencyUnitLabel != null)
            {
                competencyUnitLabel.text = currentSession.CompetencyUnit;
            }

            if (preTestScoreLabel != null)
            {
                preTestScoreLabel.text = $"Pre-Test: {currentSession.PreTestScore:0.0}/10";
            }

            if (postTestScoreLabel != null)
            {
                postTestScoreLabel.text = $"Post-Test: {currentSession.PostTestScore:0.0}/10";
            }

            if (violationsLabel != null)
            {
                violationsLabel.text = $"Violations: {currentSession.SafetyViolationsCount}";
            }

            if (completionRateLabel != null)
            {
                completionRateLabel.text = $"Completion: {currentSession.TaskCompletionRate:0.0}%";
            }

            if (sessionDurationLabel != null)
            {
                sessionDurationLabel.text = $"Duration: {currentSession.SessionDurationSeconds:0.0}s";
            }

            if (statusLabel != null)
            {
                statusLabel.text = $"Status: {currentSession.Status}";
            }
        }

        private static string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
            {
                return string.Empty;
            }

            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n"))
            {
                return $"\"{field.Replace("\"", "\"\"")}\"";
            }

            return field;
        }

        /// <summary>Wrapper class so JsonUtility (which cannot serialize a bare top-level List/array) can round-trip the full session list.</summary>
        [Serializable]
        private class SessionRecordListWrapper
        {
            public List<SessionRecord> Sessions = new List<SessionRecord>();
        }
    }
}
