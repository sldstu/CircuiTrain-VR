using System;
using System.Globalization;
using System.IO;
using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The learner's progress page in the menus' style: headline numbers, Location 1's four
    /// missions with what is cleared, and every saved boss attempt as a card with its score,
    /// mistakes and time. A card opens the saved result. Everything is read from saved records.
    /// </summary>
    public sealed partial class TrainingWorkflowScreen
    {
        static readonly (string id, string title, bool boss)[] LocationOneMissions =
        {
            (BoardAssessment.BasicsMissionId, "Tool basics", false),
            (BoardAssessment.ConnectMissionId, "First connection", false),
            (BoardAssessment.MadameMissionId, "Madame Short", true),
            (BoardAssessment.RevengeMissionId, "Madame Short's revenge", true),
        };

        void LearnerHistory()
        {
            var rows = provider.History();
            var summary = HistorySummary.From(rows);
            var bosses = rows.Where(a => BoardAssessment.IsBoss(a.missionId)).ToArray();

            var header = HistoryRow("Header", 104);
            var title = GameUi.Heading(header, "Title", "Your progress", 44);
            GameUi.TopLeft(title.rectTransform, 4, 6, 900, 56);
            var who = GameUi.Label(header, "Learner", (session.Learner?.alias ?? "") + "  ·  Saved on this device", 18, GameUi.TextDim, FontStyle.Bold);
            GameUi.TopLeft(who.rectTransform, 6, 64, 900, 28);
            var back = GameUi.Button(header, "Back", () => Command(() => Go("workshop")), GameButtonKind.Secondary, 20);
            GameUi.Place((RectTransform)back.transform, Vector2.one, Vector2.one, new Vector2(-4, -14), new Vector2(220, 58));
            if (firstButton == null) firstButton = back;

            var stats = HistoryRow("Stats", 132, true);
            int cleared = LocationOneMissions.Count(m => session.BoardMissionCleared(m.id));
            var bestBoss = bosses.Where(a => a.IsValid).Select(a => (float?)a.score).DefaultIfEmpty(null).Max();
            StatTile(stats, "Missions cleared", cleared + " / 4", cleared == 4 ? GameUi.SuccessBright : GameUi.Text);
            StatTile(stats, "Best boss score", bestBoss.HasValue ? bestBoss.Value.ToString("0") : "–", bestBoss.HasValue ? GameUi.IntegrityColour(bestBoss.Value / 100f) : GameUi.TextDim);
            StatTile(stats, "Boss attempts", bosses.Length.ToString(), GameUi.Text);
            StatTile(stats, "Pass rate", summary.passRate.HasValue ? summary.passRate.Value.ToString("0") + "%" : "–", GameUi.Text);

            SectionHeading("Location 1 · Manong Ohmar's house and garage");
            var track = HistoryRow("Location 1", 164, true);
            for (int i = 0; i < LocationOneMissions.Length; i++) MissionTile(track, i, rows);

            SectionHeading(bosses.Length == 0 ? "Boss attempts" : "Boss attempts · newest first");
            if (bosses.Length == 0)
            {
                var none = HistoryRow("No attempts", 70);
                var text = GameUi.Label(none, "Text", "No boss attempts yet. Madame Short is waiting after First connection.", 20, GameUi.TextDim, FontStyle.Bold);
                GameUi.Stretch(text.rectTransform, 24, 0, 24, 0);
            }

            // Tries are counted per mission, oldest first, so the cards read "Try 2" rather than a database number.
            var tries = rows.GroupBy(a => a.missionId).SelectMany(g => g.OrderBy(a => a.sourceSequence).Select((a, i) => (a.id, i + 1))).ToDictionary(x => x.id, x => x.Item2);
            foreach (var attempt in bosses.Reverse()) AttemptCard(attempt, tries);
            var older = rows.Where(a => !BoardAssessment.IsBoss(a.missionId)).ToArray();
            if (older.Length > 0)
            {
                SectionHeading("Earlier route · " + older.Length + " saved result" + (older.Length == 1 ? "" : "s"));
                foreach (var attempt in older.Reverse()) AttemptCard(attempt, tries);
            }

            var learning = provider.LearningHistory();
            SectionHeading("Lessons (not scored)");
            var toggle = HistoryRow("Lesson toggle", 64);
            var show = GameUi.Button(toggle, showPreparation ? "Hide lesson steps" : "Show lesson steps (" + learning.Length + ")",
                () => { showPreparation = !showPreparation; dirty = true; }, GameButtonKind.Quiet, 18);
            GameUi.Place((RectTransform)show.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, 0), new Vector2(460, 54));
            if (showPreparation)
            {
                if (learning.Length == 0) Label("No lesson steps are saved yet.", 16);
                foreach (var entry in learning.Reverse().Take(60))
                    Label(When(entry.utc) + "  ·  " + LearningCaption(entry.kind) + (string.IsNullOrEmpty(entry.target) ? "" : " · " + entry.target)
                        + (string.IsNullOrEmpty(entry.outcome) ? "" : " · " + entry.outcome), 16);
            }

            var share = HistoryRow("Share", 80);
            var export = GameUi.Button(share, "Export my progress file", () => Command(() =>
            {
                var directory = Path.Combine(Application.persistentDataPath, "InternalDevelopment", "Exports");
                Directory.CreateDirectory(directory);
                transferPath = Path.Combine(directory, "progress-" + Guid.NewGuid().ToString("N") + ".ctrain");
                File.WriteAllText(transferPath, provider.Export());
                notice = "Saved: " + transferPath;
            }), GameButtonKind.Secondary, 18, GameUi.Skin.iconBook);
            GameUi.Place((RectTransform)export.transform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(460, 58));
            var note = GameUi.Label(share, "Note", "Give the file to your instructor to share your results.", 16, GameUi.TextDim);
            GameUi.Place(note.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(490, 0), new Vector2(900, 30));
        }

        RectTransform HistoryRow(string name, float height, bool horizontal = false)
        {
            var row = GameUi.Rect(name, content);
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            if (horizontal)
            {
                var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 14;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = true;
            }

            return row;
        }

        void SectionHeading(string text)
        {
            var row = HistoryRow("Section", 52);
            var heading = GameUi.Heading(row, "Heading", text, 20);
            heading.alignment = TextAnchor.LowerLeft;
            GameUi.Stretch(heading.rectTransform, 4, 6, 4, 0);
            var rule = GameUi.Image(row, "Rule", null, GameUi.BorderSoft);
            rule.rectTransform.anchorMin = new Vector2(0, 0);
            rule.rectTransform.anchorMax = new Vector2(1, 0);
            rule.rectTransform.sizeDelta = new Vector2(0, 1);
            rule.rectTransform.anchoredPosition = Vector2.zero;
        }

        static void StatTile(RectTransform row, string label, string value, Color colour)
        {
            var tile = GameUi.Panel(row, label, GameUi.WithAlpha(GameUi.PanelColor, .96f), null, true, true);
            var name = GameUi.Label(tile.rectTransform, "Label", label.ToUpperInvariant(), 15, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.Stretch(name.rectTransform, 24, 80, 24, 20);
            var number = GameUi.Label(tile.rectTransform, "Value", value, 48, colour, FontStyle.Bold, TextAnchor.LowerLeft);
            GameUi.Stretch(number.rectTransform, 24, 14, 24, 40);
        }

        void MissionTile(RectTransform row, int index, AttemptRecord[] rows)
        {
            var mission = LocationOneMissions[index];
            bool done = session.BoardMissionCleared(mission.id);
            var attempts = rows.Where(a => a.missionId == mission.id).ToArray();
            var best = attempts.Where(a => a.IsValid).Select(a => (float?)a.score).DefaultIfEmpty(null).Max();
            bool open = done || index == 0 || session.BoardMissionCleared(LocationOneMissions[index - 1].id);
            var tone = done ? GameUi.SuccessBright : open ? GameUi.Accent : GameUi.TextFaint;
            var tile = GameUi.Panel(row, mission.title, GameUi.WithAlpha(GameUi.PanelColor, .96f), done ? GameUi.WithAlpha(GameUi.Success, .7f) : open ? GameUi.WithAlpha(GameUi.Accent, .6f) : GameUi.BorderSoft);
            GameUi.Stripe(tile.rectTransform, tone, 4f);
            var number = GameUi.Label(tile.rectTransform, "Number", (index + 1).ToString(), 44, tone, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(number.rectTransform, 22, 14, 60, 56);
            var name = GameUi.Label(tile.rectTransform, "Title", mission.title, 21, open ? GameUi.Text : GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(name.rectTransform, 74, 20, 330, 56);
            var chip = GameUi.Pill(tile.rectTransform, "Status", GameUi.WithAlpha(tone, .14f), tone);
            GameUi.TopLeft(chip.rectTransform, 22, 86, 150, 30);
            var chipText = GameUi.Label(chip.rectTransform, "Text", done ? "CLEARED" : open ? "OPEN" : "LOCKED", 14, tone, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(chipText.rectTransform);
            string detail = mission.boss ? (best.HasValue ? "Best " + best.Value.ToString("0") + "  ·  " + attempts.Length + " tr" + (attempts.Length == 1 ? "y" : "ies") : "Not tried yet")
                : done ? "Lesson finished" : "Guided lesson";
            var info = GameUi.Label(tile.rectTransform, "Detail", detail, 16, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(info.rectTransform, 184, 86, 240, 30);
        }

        void AttemptCard(AttemptRecord attempt, System.Collections.Generic.Dictionary<string, int> tries)
        {
            var row = HistoryRow("Attempt " + attempt.sourceSequence, 112);
            bool passed = attempt.IsValid && attempt.outcome == AttemptOutcome.Passed;
            bool gameOver = attempt.failedGates.Any(g => g.id == "BOARD-HP");
            bool abandoned = attempt.reason == EndReason.Abandoned;
            var tone = !attempt.IsValid ? GameUi.TextDim : passed ? GameUi.SuccessBright : gameOver ? GameUi.Danger : GameUi.Accent;
            var plate = GameUi.Panel(row, "Card", GameUi.WithAlpha(GameUi.PanelColor, .96f), null, false);
            GameUi.Stretch(plate.rectTransform);
            GameUi.Stripe(plate.rectTransform, tone, 5f);
            var name = GameUi.Label(plate.rectTransform, "Mission", AttemptMissionCaption(attempt), 23, GameUi.Text, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(name.rectTransform, 28, 18, 640, 32);
            var when = GameUi.Label(plate.rectTransform, "When", When(attempt.startedUtc) + "  ·  Try " + (tries.TryGetValue(attempt.id, out int number) ? number : 1), 16, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(when.rectTransform, 28, 54, 640, 24);
            string verdict = !attempt.IsValid ? "NOT SCORED" : passed ? "PASSED" : gameOver ? "GAME OVER" : abandoned ? "UNFINISHED" : "NOT YET";
            var chip = GameUi.Pill(plate.rectTransform, "Outcome", GameUi.WithAlpha(tone, .14f), tone);
            GameUi.TopLeft(chip.rectTransform, 28, 80, 150, 26);
            var chipText = GameUi.Label(chip.rectTransform, "Text", verdict, 13, tone, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(chipText.rectTransform);
            string facts = "Time " + Clock(attempt.activeSeconds);
            if (BoardAssessment.IsBoss(attempt.missionId) && attempt.contentVersion == BoardAssessment.Version(attempt.missionId))
            {
                var state = BoardAssessment.State(attempt.missionId, attempt.events);
                facts += "  ·  " + state.Mistakes.Count + " mistake" + (state.Mistakes.Count == 1 ? "" : "s") + "  ·  faults fixed " + state.Milestones.Count(m => m) + " / " + state.Milestones.Length;
            }

            var factText = GameUi.Label(plate.rectTransform, "Facts", facts, 16, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(factText.rectTransform, 196, 80, 620, 26);
            var score = GameUi.Label(plate.rectTransform, "Score", attempt.IsValid ? attempt.score.ToString("0") : "–", 54, attempt.IsValid ? GameUi.IntegrityColour(attempt.score / 100f) : GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleRight);
            score.rectTransform.anchorMin = score.rectTransform.anchorMax = new Vector2(1, .5f);
            score.rectTransform.pivot = new Vector2(1, .5f);
            score.rectTransform.anchoredPosition = new Vector2(-300, 6);
            score.rectTransform.sizeDelta = new Vector2(140, 70);
            var outOf = GameUi.Label(plate.rectTransform, "Out of", attempt.IsValid ? "/ 100" : "", 18, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleLeft);
            outOf.rectTransform.anchorMin = outOf.rectTransform.anchorMax = new Vector2(1, .5f);
            outOf.rectTransform.pivot = new Vector2(0, .5f);
            outOf.rectTransform.anchoredPosition = new Vector2(-296, 0);
            outOf.rectTransform.sizeDelta = new Vector2(70, 30);
            string id = attempt.id;
            var open = GameUi.Button(plate.rectTransform, "Open saved result " + attempt.sourceSequence, () => Command(() => { session.ShowHistoryResult(id); Go("workshop"); }),
                GameButtonKind.Secondary, 17);
            open.GetComponentInChildren<Text>().text = "VIEW RESULT";
            GameUi.Place((RectTransform)open.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(200, 54));
            if (firstButton == null) firstButton = open;
        }

        static string When(string utc)
        {
            if (DateTime.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time))
                return time.ToLocalTime().ToString("MMM d, yyyy  ·  h:mm tt", CultureInfo.InvariantCulture);
            return utc ?? "";
        }

        static string Clock(float seconds)
        {
            var span = TimeSpan.FromSeconds(Mathf.Max(0, seconds));
            return (int)span.TotalMinutes + ":" + span.Seconds.ToString("00");
        }
    }
}
