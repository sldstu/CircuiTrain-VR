using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// How the game's records become rows in the Supabase tables (Docs/Supabase/circuitrain_game_schema.sql).
    /// Field names are the column names. Pure mapping, no network: tested in EditMode.
    /// </summary>
    public static class CloudRows
    {
        [Serializable] public class Attempt
        {
            public string record_origin = "game_sync";
            public string student_id, level_id, client_attempt_id, mission_id, completion_status, attempted_at, completed_at, end_reason;
            public string content_version, rubric_version, fixture_version, input_profile, installation_id;
            public int attempt_number, completion_time_seconds, mistakes, wrong_wire_selection, wrong_connection, safety_violation, tool_error;
            public int hp_lost, milestones_done, milestones_total, small_mistakes, workmanship_mistakes, dangerous_mistakes;
            public float score;
            public bool passed;
        }
        [Serializable] public sealed class SavedAttempt : Attempt
        {
            public Evidence attempt_evidence;

            public AttemptRecord ToRecord(LocalProfile profile)
            {
                var evidence = attempt_evidence;
                if (!BoardAssessment.IsScored(mission_id) || string.IsNullOrEmpty(client_attempt_id)
                    || evidence?.rubric_items == null || evidence.rubric_items.Length != 20 || evidence.events == null) return null;
                var reason = end_reason switch {
                    "interrupted" => EndReason.Interrupted, "abandoned" => EndReason.Abandoned,
                    "safety_stop" => EndReason.SafetyStop, _ => EndReason.Submitted
                };
                var run = new ActiveRun { id=client_attempt_id, missionId=mission_id, contentVersion=content_version, learnerId=profile.id,
                    transferId=profile.transferId, installationId=installation_id, startedUtc=attempted_at,
                    activeSeconds=completion_time_seconds, inputProfile=input_profile, sourceSequence=attempt_number,
                    events=evidence.events.ToList() };
                AttemptRecord record;
                try {
                    if (content_version == BoardAssessment.Version(mission_id)) {
                        record = BoardAssessment.Evaluate(run, reason);
                        // The saved rubric must describe the same actions the board evaluator replayed.
                        if (record.items.Length != evidence.rubric_items.Length ||
                            record.items.Any(item => !evidence.rubric_items.Any(saved => saved.id == item.id && Math.Abs(saved.points - item.points) < .01f)))
                            return null;
                    } else {
                        record = HubToolsAssessment.Finalize(run,evidence.rubric_items,evidence.failed_gates ?? Array.Empty<GateEvidence>(),reason);
                    }
                } catch (InvalidOperationException) { return null; }
                if (Math.Abs(record.score - score) >= .01f || (record.outcome == AttemptOutcome.Passed) != passed) return null;
                record.endedUtc=completed_at;
                record.contentVersion=content_version;
                record.fixtureVersion=content_version == BoardAssessment.Version(mission_id) ? BoardAssessment.FixtureOf(mission_id) : fixture_version;
                record.rubricVersion=content_version == BoardAssessment.Version(mission_id) ? BoardAssessment.RubricOf(mission_id) : rubric_version;
                record.feedbackVersion=BoardAssessment.FeedbackOf(mission_id);
                if (content_version != BoardAssessment.Version(mission_id))
                    record.feedback=evidence.feedback ?? Array.Empty<CoachingCard>();
                return record;
            }
        }
        [Serializable] public sealed class Mistake
        {
            public string attempt_id, kind, category, severity, description, where_on_board;
            public int hp_cost, event_sequence;
        }
        [Serializable] public sealed class Evidence
        {
            public string attempt_id;
            public EvidenceEvent[] events;
            public RubricScore[] rubric_items;
            public GateEvidence[] failed_gates;
            public CoachingCard[] feedback;
        }
        [Serializable] public sealed class LearningEvent
        {
            public string client_record_id, student_id, level_id, mission_id, content_version, kind, action, target, value, outcome, occurred_at;
            public int sequence;
        }
        [Serializable] public sealed class Lesson
        {
            public string student_id, level_id, mission_id, content_version, started_at, updated_at;
            public int current_step;
        }
        [Serializable] public sealed class CompletedLesson
        {
            public string student_id, level_id, mission_id, content_version, started_at, completed_at, updated_at;
            public int current_step;
        }

        /// <summary>The dashboard's four mistake columns.</summary>
        public static string Category(BoardMistakeKind kind) => kind switch {
            BoardMistakeKind.ExposedCopper or BoardMistakeKind.WrongWrap => "tool_error",
            BoardMistakeKind.EnergizedReversedPolarity => "wrong_connection",
            BoardMistakeKind.EnergizedWrongTerminal => "wrong_wire_selection",
            _ => "safety_violation" };   // live work, shorts, not isolated, untested power, ohms on live, live ground

        static string Status(AttemptRecord a) => !a.IsValid || a.reason==EndReason.Abandoned || a.reason==EndReason.Interrupted ? "abandoned"
            : a.outcome==AttemptOutcome.Passed ? "completed":"failed";
        static string Reason(EndReason r) => r switch { EndReason.SafetyStop=>"safety_stop", EndReason.Abandoned=>"abandoned", EndReason.Interrupted=>"interrupted", _=>"submitted" };
        static string Utc(string iso) => string.IsNullOrEmpty(iso) ? DateTime.UtcNow.ToString("O"):iso;

        /// <summary>The scored board state behind an attempt, or null for records the current rules cannot replay.</summary>
        public static BoardMissionState Board(AttemptRecord a) =>
            BoardAssessment.IsScored(a.missionId) && a.contentVersion==BoardAssessment.Version(a.missionId) ? BoardAssessment.State(a.missionId,a.events):null;

        public static Attempt FromAttempt(AttemptRecord a,string studentId,string levelId)
        {
            var board=Board(a);
            var mistakes=board?.Mistakes ?? (IReadOnlyList<BoardMistake>)Array.Empty<BoardMistake>();
            var milestones=board?.Milestones ?? Array.Empty<bool>();
            return new Attempt {
                student_id=studentId,level_id=levelId,client_attempt_id=a.id,mission_id=a.missionId,attempt_number=0,
                score=Mathf.Clamp(a.score,0,100),completion_status=Status(a),passed=a.outcome==AttemptOutcome.Passed,end_reason=Reason(a.reason),
                completion_time_seconds=Mathf.Max(0,Mathf.RoundToInt(a.activeSeconds)),attempted_at=Utc(a.startedUtc),completed_at=Utc(a.endedUtc),
                mistakes=mistakes.Count,
                safety_violation=mistakes.Count(m=>Category(m.Kind)=="safety_violation"),wrong_connection=mistakes.Count(m=>Category(m.Kind)=="wrong_connection"),
                wrong_wire_selection=mistakes.Count(m=>Category(m.Kind)=="wrong_wire_selection"),tool_error=mistakes.Count(m=>Category(m.Kind)=="tool_error"),
                small_mistakes=mistakes.Count(m=>m.Severity==MistakeSeverity.Small),workmanship_mistakes=mistakes.Count(m=>m.Severity==MistakeSeverity.Workmanship),
                dangerous_mistakes=mistakes.Count(m=>m.Severity==MistakeSeverity.Dangerous),
                hp_lost=board==null ? 0:100-board.HP,milestones_done=milestones.Count(x=>x),milestones_total=milestones.Length,
                content_version=a.contentVersion,rubric_version=a.rubricVersion,fixture_version=a.fixtureVersion,input_profile=a.inputProfile,installation_id=a.installationId };
        }
        public static Mistake[] Mistakes(AttemptRecord a,string attemptId) =>
            (Board(a)?.Mistakes ?? (IReadOnlyList<BoardMistake>)Array.Empty<BoardMistake>()).Select(m=>new Mistake {
                attempt_id=attemptId,kind=m.Kind.ToString(),category=Category(m.Kind),severity=m.Severity.ToString().ToLowerInvariant(),
                hp_cost=m.Cost,description=BoardMistake.Describe(m.Kind),where_on_board=m.Where ?? "",event_sequence=m.EventIndex }).ToArray();
        public static Evidence FromEvidence(AttemptRecord a,string attemptId) =>
            new Evidence {attempt_id=attemptId,events=a.events,rubric_items=a.items,failed_gates=a.failedGates,feedback=a.feedback};

        /// <summary>A finished tutorial, as the dashboard counts it: one completed attempt worth 100.</summary>
        public static Attempt LessonCompleted(LearningRecord started,LearningRecord completed,string studentId,string levelId,string installationId) => new Attempt {
            student_id=studentId,level_id=levelId,client_attempt_id="lesson-"+completed.id,mission_id=completed.missionId,attempt_number=0,
            score=100,completion_status="completed",passed=true,end_reason="submitted",
            attempted_at=Utc(started?.utc ?? completed.utc),completed_at=Utc(completed.utc),
            completion_time_seconds=started!=null && DateTime.TryParse(started.utc,null,System.Globalization.DateTimeStyles.RoundtripKind,out var a)
                && DateTime.TryParse(completed.utc,null,System.Globalization.DateTimeStyles.RoundtripKind,out var b) ? Mathf.Max(0,(int)(b-a).TotalSeconds):0,
            content_version=completed.contentVersion,rubric_version="",fixture_version="",input_profile="desktop",installation_id=installationId };
        public static LearningEvent FromLearning(LearningRecord r,string studentId,string levelId) => new LearningEvent {
            client_record_id=r.id,student_id=studentId,level_id=levelId,mission_id=r.missionId,content_version=r.contentVersion ?? "",kind=r.kind,
            sequence=r.sequence,action=r.kind!=null && r.kind.EndsWith("-action") ? r.action.ToString():"",target=r.actionTarget ?? r.target ?? "",
            value=r.actionValue ?? "",outcome=r.outcome ?? "",occurred_at=Utc(r.utc) };
        /// <summary>Several rows as one JSON array (JsonUtility cannot write a top-level array).</summary>
        public static string JsonArray<T>(IEnumerable<T> rows) => "["+string.Join(",",rows.Select(r=>JsonUtility.ToJson(r)))+"]";

        /// <summary>
        /// One tutorial's records from its latest content version only, oldest first: after a content
        /// update the learner redoes it, and the old version's start must not pair with the new finish.
        /// </summary>
        public static LearningRecord[] CurrentRun(IEnumerable<LearningRecord> learning,string missionId)
        {
            var mine=learning.Where(r=>r.missionId==missionId).OrderBy(r=>r.sequence).ToArray();
            if(mine.Length==0) return mine;
            string version=mine[mine.Length-1].contentVersion;
            return mine.Where(r=>r.contentVersion==version).ToArray();
        }
        /// <summary>The unscored tutorials and the learning records that mark their start and end.</summary>
        public static readonly (string missionId,string started,string completed)[] Lessons={
            (BoardAssessment.BasicsMissionId,"basics-lesson-started","basics-lesson-completed"),
            (BoardAssessment.ConnectMissionId,"board-lesson-started","board-lesson-completed"),
            (BoardAssessment.ResIntroMissionId,"res-lesson-started","res-lesson-completed"),
            (BoardAssessment.SchIntroMissionId,"sch-lesson-started","sch-lesson-completed"),
            (BoardAssessment.FacIntroMissionId,"fac-lesson-started","fac-lesson-completed"),
            (BoardAssessment.PwrIntroMissionId,"pwr-lesson-started","pwr-lesson-completed") };
    }
}
