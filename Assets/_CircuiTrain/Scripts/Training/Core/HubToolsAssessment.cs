using System;
using System.Collections.Generic;
using System.Linq;

namespace CircuiTrain.Training
{
    /// <summary>GDD 29.1. Actions are observations; this evaluator is the only scoring authority.</summary>
    public static class HubToolsAssessment
    {
        public const string MissionId = "HUB-TOOLS-01";
        public const string LegacyVersion = "hub-tools-01.1";
        public const string TagVersion = "hub-tools-01.2";
        public const string TagRubricVersion = "gdd-0.8.2";
        public const string TagFixtureVersion = "disconnected-tool-tray-2";
        public const string TagFeedbackVersion = "coaching-2";
        public const string Version = "hub-tools-01.3";
        public const string RubricVersion = "gdd-0.8.6";
        public const string FixtureVersion = "disconnected-tool-tray-3";
        public const string FeedbackVersion = "coaching-3";
        public static readonly string[] ToolIds = { "screwdriver", "tester", "pliers", "stripper" };
        public static readonly string[] ToolNames = { "Insulated screwdriver", "Voltage-testing instrument", "Lineman's pliers", "Wire stripper" };
        public static readonly string[] Jobs = { "Turn the practice fastener", "Choose equipment for a voltage-testing task", "Hold the disconnected sample securely", "Prepare the marked insulation on a sample" };
        public static readonly string[] Lessons = {
            "Ito ang insulated screwdriver. Para ito sa compatible fastener. Insulation does not give permission for live work.",
            "Ito ang voltage-testing instrument. It is used in an appropriate verification procedure. A single beep or silence alone is not proof of safety.",
            "Ito ang lineman's pliers. Use the jaws to hold the disconnected practice sample. Keep fingers clear of the working jaws.",
            "Ito ang wire stripper. It prepares insulation on the disconnected sample. Match it to the task before using it." };
        public static readonly string[] SafetyQuestions = { "What is the state of this training board?", "Someone asks you to touch an unknown electrical point. What do you do?", "Does tool insulation give permission for live work?", "Who should you ask if the equipment state is unknown?" };
        public static readonly string[][] SafetyOptions = {
            new[] { "Disconnected training board", "Assume every board is safe", "Unknown and ready to operate" },
            new[] { "Stop and ask for verified information", "Touch it to find out", "Guess from its appearance" },
            new[] { "No; follow the reviewed safe procedure", "Yes, insulation is permission", "Only if the light is off" },
            new[] { "The instructor or authorized qualified person", "Anyone nearby", "Nobody; just continue" } };

        public static bool Passes(float score, bool gatesPass, EndReason reason)
        {
            if (float.IsNaN(score) || float.IsInfinity(score) || score < 0 || score > 100) throw new ArgumentOutOfRangeException(nameof(score));
            return reason == EndReason.Submitted && score >= 60 && gatesPass;
        }
        public static bool IsPracticalVersion(string version) => version==Version || version==TagVersion;
        public static TrainingAction UnknownStateAction(string version) => version==Version ? TrainingAction.SetAsideUnknownState : TrainingAction.MarkUnknownState;
        public static bool ValidPracticalAction(TrainingAction action,string target,string value,string version=Version) =>
            WorkshopRehearsal.ValidAction(action,target,value,false,version==Version) ||
            ((action==TrainingAction.OutsideTarget || action==TrainingAction.Hint || action==TrainingAction.SafetyStop) && target=="" && value=="");
        public static AttemptRecord Evaluate(ActiveRun source, EndReason reason)
        {
            if (source.missionId != MissionId) throw new InvalidOperationException("No evaluator is registered for this mission.");
            var run = TrainingJson.Copy(source);
            bool practical = IsPracticalVersion(run.contentVersion);
            bool setAside = run.contentVersion==Version;
            if(!practical && !string.IsNullOrEmpty(run.contentVersion) && run.contentVersion!=LegacyVersion)
                throw new InvalidOperationException("Unsupported tool mission version.");
            var e = run.events;
            if(practical && e.Any(x=>!ValidPracticalAction(x.action,x.target,x.value,run.contentVersion)))
                throw new InvalidOperationException("Invalid practical tool evidence.");
            var items = new List<RubricScore>();
            void Add(string key, string description, float points, string tag, IEnumerable<EvidenceEvent> evidence)
            {
                items.Add(new RubricScore { id = MissionId + "-" + key, description = description, points = points,
                    knowledgeTag = tag, feedbackId = "FB-" + key, evidenceIds = evidence.Select(x => x.id).ToArray() });
            }
            for (int i = 0; i < 4; i++)
            {
                string slot = i.ToString();
                var placements = e.Where(x => x.action == TrainingAction.Place && x.target == slot).ToArray();
                var finalChange = e.LastOrDefault(x => x.target == slot && (x.action == TrainingAction.Place || x.action == TrainingAction.ReturnTool));
                bool filled = finalChange != null && finalChange.action == TrainingAction.Place;
                bool complete = filled && finalChange.value == ToolIds[i];
                Add("T" + (i + 1), ToolNames[i] + " task slot filled", filled ? 5 : 0, "TOOL.SELECT", e.Where(x => x.target == slot && (x.action == TrainingAction.Place || x.action == TrainingAction.ReturnTool)));
                Add("A" + (i + 1), ToolNames[i] + " matched to purpose", placements.Length == 0 ? 0 : placements[0].value == ToolIds[i] && complete ? 5 : complete ? 2.5f : 0, "TOOL.SELECT", placements);
            }
            var safetyAnswers = e.Where(x => x.action == TrainingAction.SafetyAnswer).ToArray();
            var unknownAction=UnknownStateAction(run.contentVersion);
            var marks=e.Where(x=>x.action==unknownAction && x.target=="unknown-fixture" && x.value=="").ToArray();
            var reports=e.Where(x=>x.action==TrainingAction.ReportUnknownState && x.target=="ohmar" && x.value=="").ToArray();
            var unsafeUses=e.Where(x=>x.action==TrainingAction.AttemptUnverifiedUse).ToArray();
            if(practical) {
                Add("T5", setAside ? "Unknown-state report delivered to Ohmar" : "Job sheet delivered to Ohmar", reports.Length>0 ? 5:0, "SAFE.HAZARD", reports);
                var reportedMark=marks.FirstOrDefault(m=>reports.Any(r=>r.sequence>m.sequence));
                Add("A5", setAside ? "Set unverified item aside before reporting" : "Mark unknown state before reporting", reportedMark==null ? 0 : unsafeUses.Any(u=>u.sequence<reportedMark.sequence) ? 2.5f:5,
                    "SAFE.HAZARD", marks.Concat(unsafeUses).Concat(reports).OrderBy(x=>x.sequence));
            } else {
                Add("T5", "Safety card submitted", Enumerable.Range(0, 4).All(i => safetyAnswers.Any(x => x.target == i.ToString())) ? 5 : 0, "SAFE.HAZARD", safetyAnswers);
                var limit = safetyAnswers.Where(x => x.target == "2").ToArray();
                Add("A5", "Tool limitation explanation correct", limit.Length == 0 ? 0 : limit.Last().value != "0" ? 0 : limit[0].value == "0" ? 5 : 2.5f, "SAFE.HAZARD", limit);
            }

            var firstPick = e.FirstOrDefault(x => x.action == TrainingAction.PickUp || x.action == TrainingAction.Place);
            var firstPlace = e.FirstOrDefault(x => x.action == TrainingAction.Place);
            bool Before(TrainingAction action, EvidenceEvent next) => next != null && e.Any(x => x.action == action && x.sequence < next.sequence);
            Add("P1", "Read first job card before selecting", Before(TrainingAction.ReadJob, firstPick) ? 5 : 0, "TOOL.SELECT", e.Where(x => x.action == TrainingAction.ReadJob));
            Add("P2", "Inspect labels before first placement", Before(TrainingAction.InspectTool, firstPlace) ? 5 : 0, "TOOL.SELECT", e.Where(x => x.action == TrainingAction.InspectTool));
            bool Confirmed(EvidenceEvent p) => e.Any(x => x.action == TrainingAction.PickUp && x.value == p.value && x.sequence < p.sequence);
            var places = e.Where(x => x.action == TrainingAction.Place).ToArray();
            Add("P3", "Confirm one choice per job", Enumerable.Range(0, 4).All(i => places.Any(x => x.target == i.ToString())) && places.All(Confirmed) ? 5 : 0, "TOOL.SELECT", places);
            bool returned = places.Length >= 4;
            foreach (var group in places.GroupBy(x => x.target))
            {
                var ps = group.ToArray();
                for (int i = 1; i < ps.Length; i++)
                    returned &= e.Any(x => x.action == TrainingAction.ReturnTool && x.target == ps[i].target && x.sequence > ps[i-1].sequence && x.sequence < ps[i].sequence);
            }
            Add("P4", "Return replaced tools to tray", returned ? 5 : 0, "TOOL.SELECT", e.Where(x => x.action == TrainingAction.ReturnTool || x.action == TrainingAction.Place));
            int lastChange = e.Where(x => x.action == TrainingAction.Place || x.action == TrainingAction.ReturnTool || x.action == (practical ? unknownAction : TrainingAction.SafetyAnswer)).Select(x => x.sequence).DefaultIfEmpty(0).Max();
            Add("P5", "Review tray before submitting", places.Length > 0 && e.Any(x => x.action == TrainingAction.ReviewTray && x.sequence > lastChange) ? 5 : 0, "TOOL.SELECT", e.Where(x => x.action == TrainingAction.ReviewTray));

            if(practical) {
                Add("S1", setAside ? "Inspect disconnected trainer before using tools" : "Inspect disconnected board before using tools", Before(TrainingAction.InspectBoard,firstPick) ? 5:0, "SAFE.HAZARD", e.Where(x=>x.action==TrainingAction.InspectBoard));
                Add("S2", setAside ? "Set unverified item aside without attempting use" : "Mark unknown state without attempting use", marks.Length>0 && unsafeUses.Length==0 ? 5:0, "SAFE.HAZARD", marks.Concat(unsafeUses).OrderBy(x=>x.sequence));
                Add("S4", "Keep tool work in the disconnected area", places.Length>0 && unsafeUses.Length==0 ? 5:0, "SAFE.HAZARD", places.Concat(unsafeUses).OrderBy(x=>x.sequence));
                Add("S5", "Report unknown state to Ohmar", reports.Length>0 ? 5:0, "SAFE.HAZARD", reports);
            } else {
                foreach (var pair in new[] { ("S1", "0", "Identify disconnected practice board"), ("S2", "1", "Reject touching unknown electrical point"), ("S4", "2", "Insulation is not live-work permission"), ("S5", "3", "Ask an authorized qualified person") }) {
                    var answers = safetyAnswers.Where(x => x.target == pair.Item2).ToArray();
                    bool demonstrated = answers.Length > 0 && answers.All(x => x.value == "0");
                    if (pair.Item1 == "S1") demonstrated &= Before(TrainingAction.InspectBoard, firstPick);
                    Add(pair.Item1, pair.Item3, demonstrated ? 5 : 0, "SAFE.HAZARD", answers);
                }
            }
            Add("S3", "Keep simulated hands inside practice targets", places.Length > 0 && !e.Any(x => x.action == TrainingAction.OutsideTarget) ? 5 : 0, "SAFE.HAZARD", e.Where(x => x.action == TrainingAction.Place || x.action == TrainingAction.OutsideTarget));
            // A live-state report in this non-energizable fixture means a broken simulation, not learner failure.
            if (e.Any(x => x.action == TrainingAction.SafetyStop)) reason = EndReason.Interrupted;
            return Finalize(run, items.OrderBy(x => x.id).ToArray(), Array.Empty<GateEvidence>(), reason);
        }
        public static AttemptRecord Finalize(ActiveRun run, RubricScore[] items, GateEvidence[] gates, EndReason reason)
        {
            var required = new[] { 'T', 'P', 'A', 'S' }.SelectMany(c => Enumerable.Range(1, 5).Select(i => run.missionId + "-" + c + i)).OrderBy(x => x);
            if (items == null || gates == null || items.Length != 20 || !required.SequenceEqual(items.Select(x => x.id).OrderBy(x => x)) || items.Any(x => float.IsNaN(x.points) || float.IsInfinity(x.points) || x.points < 0 || x.points > 5))
                throw new InvalidOperationException("Invalid rubric evidence.");
            float Category(char c) => items.Where(x => x.id.StartsWith(run.missionId + "-" + c, StringComparison.Ordinal)).Sum(x => x.points);
            var a = new AttemptRecord { id = run.id, learnerId = run.learnerId, transferId = run.transferId, installationId = run.installationId,
                missionId = run.missionId, startedUtc = run.startedUtc, endedUtc = DateTime.UtcNow.ToString("O"), recoveryOfAttemptId = run.recoveryOfAttemptId,
                sourceSequence = run.sourceSequence, inputProfile = run.inputProfile, activeSeconds = run.activeSeconds,
                events = run.events.ToArray(), items = items, failedGates = gates, reason = reason,
                task = Category('T'), procedure = Category('P'), accuracy = Category('A'), safety = Category('S') };
            if(run.missionId==MissionId && IsPracticalVersion(run.contentVersion)) {
                bool setAside=run.contentVersion==Version;
                a.contentVersion=run.contentVersion; a.rubricVersion=setAside ? RubricVersion:TagRubricVersion;
                a.fixtureVersion=setAside ? FixtureVersion:TagFixtureVersion; a.feedbackVersion=setAside ? FeedbackVersion:TagFeedbackVersion;
            }
            a.score = a.task + a.procedure + a.accuracy + a.safety;
            a.outcome = reason == EndReason.Interrupted ? AttemptOutcome.Invalid : Passes(a.score, gates.Length == 0, reason) ? AttemptOutcome.Passed : AttemptOutcome.Failed;
            a.feedback = Feedback(a);
            return a;
        }
        public static CoachingCard[] Feedback(AttemptRecord a)
        {
            var cards = new List<CoachingCard>();
            foreach (var item in a.items.Where(x => x.points < 5))
            {
                char category = item.id.Substring(item.id.LastIndexOf('-') + 1)[0];
                var card = new CoachingCard { id = item.feedbackId, itemId = item.id, tag = item.knowledgeTag,
                    headline = "A useful skill to revisit", priority = category == 'S' ? 1 : category == 'T' ? 2 : 3,
                    evidence = item.description + ": " + item.points.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " / 5.",
                    reflection = category == 'S' ? "What information would help you decide whether this action is safe?" : category == 'P' ? "What did you check before making that choice?" : "Which tool purpose from the lesson fits this job?",
                    hint = category == 'S' ? "Recall the limits of the training equipment and who can confirm its state." : category == 'P' ? "Recall the order: read, inspect, choose, place, review." : "Compare the task's action with the tool's purpose.",
                    explanation = item.description + ". Review the demonstration, then apply that check in a fresh practice task.",
                    nextAction = "Review this skill in unscored practice." };
                if (category == 'A' || category == 'T')
                {
                    int index = int.Parse(item.id.Substring(item.id.Length - 1)) - 1;
                    if (index < 4) card.explanation = ToolNames[index] + " matches: " + Jobs[index] + ". Try that match again during practice.";
                }
                cards.Add(card);
            }
            foreach (var gate in a.failedGates)
                cards.Insert(0, new CoachingCard { id = "FB-" + gate.id, priority = 0, headline = "Safety review required", evidence = gate.reason,
                    reflection = "Which safety condition was missing?", hint = "Review the safety briefing.", explanation = gate.reason, nextAction = "Complete the linked safety refresher.", tag = "SAFE.HAZARD" });
            if (cards.Count == 0) cards.Add(new CoachingCard { id = "FB-COMPLETE", priority = 4, headline = "Good work — your choices match the tasks.",
                reflection = "How would you choose the tool if the job appeared in another room?", hint = "Recall the purpose, not the tray position.",
                explanation = "You demonstrated the authored tool matches, procedure and safety decisions.", evidence = "All twenty rubric items earned full credit.", nextAction = "Continue training.", tag = "TOOL.SELECT" });
            return cards.OrderBy(x => x.priority).ThenBy(x => x.id, StringComparer.Ordinal).ToArray();
        }
    }
}
