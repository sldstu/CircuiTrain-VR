using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CircuiTrain.Training
{
    public enum AttemptOutcome { Passed, Failed, Invalid }
    public enum EndReason { Submitted, SafetyStop, Abandoned, Interrupted }
    public enum TrainingAction { InspectBoard, ReadJob, InspectTool, PickUp, Place, ReturnTool, SafetyAnswer, ReviewTray, OutsideTarget, Hint, SafetyStop,
        ReadRequirements, InspectCondition, RotateItem, ClassifyTool, TagTool, QuarantineTool, ReplaceTool, EquipPpe, ReportRating, UseTool, ReadyCheck,
        MarkUnknownState, ReportUnknownState, AttemptUnverifiedUse,
        LampSelectTool, LampInput, LampPower, LampCancel,
        SetAsideUnknownState,
        LocationSymbolShow, LocationSymbolMatch, LocationBridgeDemo, LocationBridgeSelect, LocationBridgeInput, LocationBridgeCancel,
        ShortDisconnectSource, ShortReconnectSource, ShortSelectIsolationMeter, ShortIsolationInput, ShortVerifyIsolation,
        ShortIdentifyFault, ShortSetFault, ShortRepairFault, ShortDemonstration,
        // Location 1 wiring board (append only: recorded values keep their meaning).
        BoardWork, BoardStrip, BoardSeat, BoardTurn, BoardRemove, BoardBreaker, BoardSwitch, BoardMeasure, BoardInspect,
        BoardDemonstration, BoardSymbolShow, BoardSymbolMatch,
        // Location 2 outlets: screw an outlet into its box or pull it out.
        BoardMount,
        // Location 4: lock out (or unlock) the breaker before work.
        BoardLock,
        // Location 5: mount a breaker from the parts tray in a panel slot, or take one out.
        BoardSlot }

    [Serializable] public sealed class EvidenceEvent
    {
        public string id, utc, target, value;
        public int sequence;
        public float activeSeconds;
        public TrainingAction action;
    }
    [Serializable] public sealed class RubricScore
    {
        public string id, description, knowledgeTag, feedbackId;
        public float points;
        public string[] evidenceIds;
    }
    [Serializable] public sealed class GateEvidence
    {
        public string id, reason, eventId, sourceStatus = "Draft";
    }
    [Serializable] public sealed class CoachingCard
    {
        public string id, itemId, headline, reflection, hint, explanation, evidence, nextAction, tag;
        public int priority;
    }
    [Serializable] public sealed class AttemptRecord
    {
        public string id, learnerId, transferId, installationId, missionId, startedUtc, endedUtc, recoveryOfAttemptId;
        public string contentVersion = "hub-tools-01.1", rubricVersion = "gdd-0.8.1", feedbackVersion = "coaching-1";
        public string fixtureVersion = "disconnected-tool-tray-1", inputProfile = "desktop", dataset = "InternalDevelopment";
        public EndReason reason;
        public AttemptOutcome outcome;
        public float activeSeconds, task, procedure, accuracy, safety, score;
        public int sourceSequence;
        public EvidenceEvent[] events = Array.Empty<EvidenceEvent>();
        public RubricScore[] items = Array.Empty<RubricScore>();
        public GateEvidence[] failedGates = Array.Empty<GateEvidence>();
        public CoachingCard[] feedback = Array.Empty<CoachingCard>();
        public bool IsValid => outcome != AttemptOutcome.Invalid;
    }
    [Serializable] public sealed class ActiveRun
    {
        public string id, learnerId, transferId, installationId, missionId, startedUtc, recoveryOfAttemptId;
        // Missing in historical saves: null deliberately retains the original evaluator.
        public string contentVersion;
        public string inputProfile = "desktop";
        public int sourceSequence;
        public float activeSeconds;
        public List<EvidenceEvent> events = new List<EvidenceEvent>();

        public bool Append(TrainingAction action, string target = "", string value = "", string eventId = null)
        {
            if (eventId != null && events.Any(e => e.id == eventId)) return false;
            events.Add(new EvidenceEvent { id = eventId ?? Guid.NewGuid().ToString("N"), utc = DateTime.UtcNow.ToString("O"),
                sequence = events.Count + 1, activeSeconds = activeSeconds, action = action, target = target, value = value });
            return true;
        }
    }
    public static class TrainingJson
    {
        public static T Copy<T>(T value) => JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        public static string Hash(string value)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
    }
    public sealed class HistorySummary
    {
        public int valid, invalid, passed, failed, missionsAttempted, missionsPassed;
        public float? average, best, latest, passRate;
        public static HistorySummary From(IEnumerable<AttemptRecord> source)
        {
            var all = source.ToArray();
            var rows = all.Where(a => a.IsValid).ToArray();
            var s = new HistorySummary { valid = rows.Length, invalid = all.Length - rows.Length,
                passed = rows.Count(a => a.outcome == AttemptOutcome.Passed), failed = rows.Count(a => a.outcome == AttemptOutcome.Failed),
                missionsAttempted = rows.Select(a => a.missionId).Distinct().Count(),
                missionsPassed = rows.Where(a => a.outcome == AttemptOutcome.Passed).Select(a => a.missionId).Distinct().Count() };
            if (rows.Length > 0)
            {
                s.average = rows.GroupBy(a => a.missionId).Average(g => g.Average(a => a.score));
                s.best = rows.Max(a => a.score); s.latest = rows[rows.Length - 1].score;
                s.passRate = 100f * s.passed / s.valid;
            }
            return s;
        }
        public static bool NeedsRefresher(IEnumerable<AttemptRecord> source)
        {
            var rows = source.Where(a => a.IsValid).ToArray();
            return (rows.Length >= 2 && rows.Skip(rows.Length - 2).All(a => a.outcome == AttemptOutcome.Failed))
                || (rows.Length >= 3 && rows.Average(a => a.score) < 60f);
        }
    }
}
