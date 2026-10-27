using System;
using System.Collections.Generic;
using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The end-of-mission screen, in the menus' style: what happened, the HP score and the way on.
    /// A boss shows its score, time, mistakes and faults fixed, read back from the saved attempt;
    /// a guided mission shows what was learned. Button names stay the actions they perform.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        RectTransform resultsRoot, resultsCard, resultsButtons;
        string resultsKey = "";

        public bool ResultsCardVisible => resultsRoot != null && resultsRoot.gameObject.activeSelf;
        public string ResultsHeadline { get; private set; } = "";
        /// <summary>The end card's list as shown, one entry per line (for automated checks).</summary>
        public string[] ResultsRows { get; private set; } = Array.Empty<string>();

        void BuildResultsCard()
        {
            resultsRoot = GameUi.Rect("Mission results", missionSafeArea);
            GameUi.Stretch(resultsRoot);
            // Above the board's readouts (615), so a last confirmation cannot sit on the card.
            var layer = resultsRoot.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 640;
            resultsRoot.gameObject.AddComponent<GraphicRaycaster>();
            var dim = resultsRoot.gameObject.AddComponent<Image>();
            dim.color = GameUi.WithAlpha(GameUi.Background, .55f);
            dim.raycastTarget = true;
            resultsRoot.gameObject.SetActive(false);
        }

        void HideResults()
        {
            if (resultsRoot == null || !resultsRoot.gameObject.activeSelf) return;
            resultsRoot.gameObject.SetActive(false);
            resultsKey = "";
        }

        RectTransform NewCard(float width, float height, Color stripe)
        {
            foreach (Transform child in resultsRoot) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var card = GameUi.Panel(resultsRoot, "Card", GameUi.WithAlpha(GameUi.PanelColor, .97f), null, true, true);
            resultsCard = card.rectTransform;
            GameUi.Place(resultsCard, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(width, height));
            FitToCanvas.On(resultsCard);
            GameUi.Stripe(resultsCard, stripe, 6f);
            resultsButtons = GameUi.Rect("Buttons", resultsCard);
            resultsButtons.anchorMin = new Vector2(0, 0);
            resultsButtons.anchorMax = new Vector2(1, 0);
            resultsButtons.pivot = new Vector2(.5f, 0);
            resultsButtons.anchoredPosition = new Vector2(0, 34);
            resultsButtons.sizeDelta = new Vector2(-88, 64);
            var row = resultsButtons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 14;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            resultsRoot.gameObject.SetActive(true);
            return resultsCard;
        }

        Button CardButton(string label, Action action, GameButtonKind kind = GameButtonKind.Secondary)
        {
            var button = GameUi.Button(resultsButtons, label, () => { VoiceOver.PlayerAdvanced(); Command(action); }, kind, 20);
            button.gameObject.AddComponent<LayoutElement>().flexibleWidth = kind == GameButtonKind.Primary ? 1.4f : 1f;
            return button;
        }

        Text CardText(string name, string value, int size, Color colour, float x, float y, float width, float height,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.UpperLeft)
        {
            var text = GameUi.Label(resultsCard, name, value, size, colour, style, align);
            GameUi.TopLeft(text.rectTransform, x, y, width, height);
            return text;
        }

        void FinishCard(string key)
        {
            resultsKey = key;
            Canvas.ForceUpdateCanvases();
            KeepResultsSelection(true);
        }

        /// <summary>Keeps the stick and A on the card's buttons; the primary action is chosen first.</summary>
        void KeepResultsSelection(bool force = false)
        {
            if (EventSystem.current == null || resultsButtons == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (!force && selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(resultsRoot)) return;
            var buttons = resultsButtons.GetComponentsInChildren<Button>().Where(b => b.IsInteractable()).ToArray();
            var primary = buttons.FirstOrDefault(b => b.name == PrimaryName) ?? buttons.FirstOrDefault();
            EventSystem.current.SetSelectedGameObject(primary != null ? primary.gameObject : null);
        }

        /// <summary>The card's main action, selected first for the controller.</summary>
        string PrimaryName = "";

        static string Clock(float seconds)
        {
            var span = TimeSpan.FromSeconds(Mathf.Max(0, seconds));
            return (int)span.TotalMinutes + ":" + span.Seconds.ToString("00");
        }

        // -- Boss --------------------------------------------------------------------------------

        void ShowBossResults()
        {
            var result = session.Result;
            if (result == null) { HideResults(); return; }
            string key = "boss|" + result.id + "|" + resultDisclosure;
            if (key == resultsKey && ResultsCardVisible) return;
            bool passed = result.IsValid && result.outcome == AttemptOutcome.Passed;
            bool gameOver = result.failedGates.Any(g => g.id == "BOARD-HP");
            bool revenge = session.MissionId == BoardAssessment.RevengeMissionId;
            bool houseJob = BoardAssessment.IsResidential(session.MissionId) || BoardAssessment.IsSchool(session.MissionId) || BoardAssessment.IsFactory(session.MissionId) || BoardAssessment.IsPower(session.MissionId);
            bool powerJob = BoardAssessment.IsPower(session.MissionId);
            bool campaignDone = passed && session.MissionId == BoardAssessment.ArchibaldMissionId;
            bool labJob = BoardAssessment.IsSchool(session.MissionId);
            bool bayJob = BoardAssessment.IsFactory(session.MissionId);
            string boss = BoardAssessment.BossName(session.MissionId);
            // The last mission of a location: its result points back to the map, where the next location opens.
            bool lastOfLocation = revenge || session.MissionId == BoardAssessment.RevvyMissionId || session.MissionId == BoardAssessment.FloaterMissionId || session.MissionId == BoardAssessment.OverloadMissionId
                || session.MissionId == BoardAssessment.ArchibaldMissionId;
            string nextMission = session.MissionId == BoardAssessment.MadameMissionId ? BoardAssessment.RevengeMissionId
                : session.MissionId == BoardAssessment.ResSoloMissionId ? BoardAssessment.RevvyMissionId
                : session.MissionId == BoardAssessment.SchSoloMissionId ? BoardAssessment.FloaterMissionId
                : session.MissionId == BoardAssessment.FacSoloMissionId ? BoardAssessment.OverloadMissionId
                : session.MissionId == BoardAssessment.PwrSoloMissionId ? BoardAssessment.ArchibaldMissionId : null;
            var colour = passed ? GameUi.SuccessBright : gameOver ? GameUi.Danger : GameUi.Accent;
            var state = BoardAssessment.State(result.missionId, result.events);
            bool evidence = resultDisclosure == "evidence";
            var rows = ResultRows(state, evidence, passed, labJob, houseJob, bayJob, powerJob);
            float rowHeight = evidence ? 78 : 62, rowsTop = 434;
            float nextY = rowsTop + rows.Count * (rowHeight + 8) + 6;
            NewCard(1200, Mathf.Max(660, nextY + 30 + 120), colour);
            ResultsHeadline = passed ? (boss != null ? boss.ToUpperInvariant() + " DEFEATED" : "JOB DONE") : gameOver ? "GAME OVER" : result.IsValid ? "NOT YET" : "ATTEMPT INTERRUPTED";
            CardText("Kicker", LocationLabel + BoardMissionTitle, 16, GameUi.TextDim, 48, 36, 900, 24, FontStyle.Bold);
            CardText("Title", ResultsHeadline, 50, colour, 48, 62, 1000, 64, FontStyle.Bold);

            int score = result.IsValid ? Mathf.RoundToInt(result.score) : 0;
            // Score block.
            CardText("Score label", "HP SCORE", 15, GameUi.TextDim, 48, 150, 300, 22, FontStyle.Bold);
            var big = CardText("Score", result.IsValid ? score.ToString() : "–", 112, result.IsValid ? GameUi.IntegrityColour(score / 100f) : GameUi.TextDim, 40, 166, 260, 130, FontStyle.Bold);
            big.horizontalOverflow = HorizontalWrapMode.Overflow;
            CardText("Out of", "/ 100", 30, GameUi.TextDim, 40 + big.preferredWidth + 10, 236, 140, 44, FontStyle.Bold);
            var bar = GameUi.Bar(resultsCard, "HP bar", GameUi.IntegrityColour(score / 100f), 14);
            GameUi.TopLeft(bar.Rect, 48, 306, 330, 14);
            bar.Value = score / 100f;
            var mark = GameUi.Image(bar.Rect, "Pass mark", null, GameUi.Text);
            mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(.6f, .5f);
            mark.rectTransform.sizeDelta = new Vector2(2, 24);
            var verdict = GameUi.Pill(resultsCard, "Verdict", GameUi.WithAlpha(colour, .16f), colour);
            GameUi.TopLeft(verdict.rectTransform, 48, 336, 330, 38);
            var verdictText = GameUi.Label(verdict.rectTransform, "Text", !result.IsValid ? "NOT SCORED" : passed ? "PASSED · 60 TO PASS" : "UNDER 60 · TRY AGAIN", 16, colour, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(verdictText.rectTransform);

            // Stats.
            int lost = 100 - state.HP;
            var milestones = state.Milestones;
            Tile("Time", Clock(result.activeSeconds), GameUi.Text, 450, 150);
            Tile("Mistakes", state.Mistakes.Count.ToString(), state.Mistakes.Count == 0 ? GameUi.SuccessBright : GameUi.Accent, 800, 150);
            Tile("HP lost", lost == 0 ? "0" : "−" + lost, lost == 0 ? GameUi.SuccessBright : GameUi.Danger, 450, 262);
            Tile(boss != null ? "Faults fixed" : "Steps done", milestones.Count(m => m) + " / " + milestones.Length, GameUi.Text, 800, 262);

            // What went wrong: each kind of mistake once, the most serious first; with Details, how to do each right.
            int count = state.Mistakes.Count;
            CardText("List heading", evidence ? "HOW TO DO IT RIGHT" : count == 0 ? "WHAT HAPPENED" : "WHAT WENT WRONG  ·  " + count + (count == 1 ? " MISTAKE" : " MISTAKES"),
                15, GameUi.Accent, 48, 404, 900, 22, FontStyle.Bold);
            for (int i = 0; i < rows.Count; i++) ResultRowView(rows[i], 48, rowsTop + i * (rowHeight + 8), 1104, rowHeight);
            ResultsRows = rows.Select(r => r.Tag + " | " + r.Title + (string.IsNullOrEmpty(r.Sub) ? "" : " | " + r.Sub) + " | " + r.Cost).ToArray();

            string next = passed && revenge ? "Location 1 complete. Location 2 is now open on the map."
                : campaignDone ? "Location 5 complete. Every location is done: the campaign is complete."
                : passed && lastOfLocation ? (bayJob ? "Location 4 complete. Location 5 opens on the map." : labJob ? "Location 3 complete. Location 4 opens on the map." : "Location 2 complete. Location 3 opens on the map.")
                : passed && nextMission == BoardAssessment.ArchibaldMissionId ? "Archibald the Arc is now open."
                : passed && nextMission == BoardAssessment.OverloadMissionId ? "Lord Overload is now open."
                : passed && nextMission == BoardAssessment.RevvyMissionId ? "Revvy is now open."
                : passed && nextMission == BoardAssessment.FloaterMissionId ? "The Floater is now open."
                : passed ? "Madame Short's revenge is now open."
                : result.IsValid ? "Pass this mission (60 or more) to open the next one." : "";
            if (next != "") CardText("Next", next, 19, passed ? GameUi.SuccessBright : GameUi.TextDim, 48, nextY, 1020, 30, FontStyle.Bold);

            var card = result.feedback.FirstOrDefault();
            PrimaryName = "";
            if (passed && nextMission != null) { CardButton("Next mission", () => session.SelectMission(nextMission), GameButtonKind.Primary); PrimaryName = "Next mission"; }
            if (campaignDone) CardButton("Watch the ending", PlayEnding);
            CardButton(passed ? "Replay" : "Retry", houseJob ? StartHouseJob : StartBoardBoss, passed ? GameButtonKind.Secondary : GameButtonKind.Primary);
            if (!passed) PrimaryName = "Retry";
            CardButton("Back to missions", () => MissionsRequested?.Invoke(), passed && lastOfLocation ? GameButtonKind.Primary : GameButtonKind.Secondary);
            if (passed && lastOfLocation) PrimaryName = "Back to missions";
            if (card != null)
            {
                if (resultDisclosure == "evidence") CardButton("Back to result", () => resultDisclosure = "");
                else CardButton(passed ? "Details" : "What went wrong", () => { provider.LogReview(result.id, card.id, "evidence"); resultDisclosure = "evidence"; });
            }

            CardButton("History", () => HistoryRequested?.Invoke(), GameButtonKind.Quiet);
            FinishCard(key);
        }

        /// <summary>One line of the end card's list: a severity tag, what happened, under it where (or, with Details, how to do it right), and what it cost.</summary>
        struct ResultRow { public string Tag, Title, Sub, Cost; public Color Colour; }
        const int MaxResultRows = 4;
        static int Rank(MistakeSeverity severity) => severity == MistakeSeverity.Dangerous ? 0 : severity == MistakeSeverity.Workmanship ? 1 : 2;
        static Color SeverityColour(MistakeSeverity severity) => severity == MistakeSeverity.Dangerous ? GameUi.Hex(0xFF7A84)
            : severity == MistakeSeverity.Workmanship ? GameUi.Accent : GameUi.Guide;

        /// <summary>
        /// The end card's list: each kind of mistake once, the most serious first, with how often, where
        /// and the HP it cost in all (with Details, how to do it right instead of where). A clean run is one line.
        /// </summary>
        static List<ResultRow> ResultRows(BoardMissionState state, bool evidence, bool passed, bool labJob, bool houseJob, bool bayJob = false, bool powerJob = false)
        {
            var rows = new List<ResultRow>();
            if (state.Mistakes.Count == 0)
            {
                rows.Add(new ResultRow { Tag = passed ? "CLEAN RUN" : "NO MISTAKES", Colour = GameUi.SuccessBright, Cost = passed ? "100 HP" : "",
                    Title = passed ? "Every step safe and right first time." : powerJob ? "But the panel is not fixed, tested and proved yet." : bayJob ? "But the lights are not wired, tested and proved yet." : labJob ? "But the lab is not bonded, tested and powered yet."
                        : houseJob ? "But the outlets are not finished and checked yet." : "But the lamp is not safely lit yet." });
                return rows;
            }
            foreach (var kind in state.Mistakes.GroupBy(m => m.Kind).OrderBy(g => Rank(g.First().Severity)).ThenBy(g => g.Min(m => m.EventIndex)))
            {
                var first = kind.First(); int times = kind.Count();
                var places = kind.Select(m => BoardMistake.PlaceOf(m.Where)).Where(p => p != "").Distinct().ToList();
                string where = places.Count == 1 ? places[0] : places.Count > 1 ? places.Count + " places" : "";
                rows.Add(new ResultRow {
                    Tag = first.Severity == MistakeSeverity.Dangerous ? "DANGEROUS" : first.Severity == MistakeSeverity.Workmanship ? "WORKMANSHIP" : "SMALL",
                    Colour = SeverityColour(first.Severity),
                    Title = BoardMistake.Describe(kind.Key),
                    Sub = evidence ? BoardAssessment.Hint(kind.Key) : where != "" ? "Where: " + where : null,
                    Cost = (times > 1 ? "×" + times + "    " : "") + "−" + kind.Sum(m => m.Cost) + " HP" });
            }
            if (rows.Count > MaxResultRows)
            {
                int more = rows.Count - (MaxResultRows - 1);
                rows = rows.Take(MaxResultRows - 1).ToList();
                rows.Add(new ResultRow { Tag = "+ " + more + " MORE", Colour = GameUi.TextDim, Title = evidence ? "The rest are in your History." : "See them all under Details.", Cost = "" });
            }
            return rows;
        }

        void ResultRowView(ResultRow row, float x, float y, float width, float height)
        {
            var panel = GameUi.Panel(resultsCard, "Row " + row.Tag, GameUi.WithAlpha(GameUi.Inset, .9f), GameUi.BorderSoft, false);
            GameUi.TopLeft(panel.rectTransform, x, y, width, height);
            var tag = GameUi.Pill(panel.rectTransform, "Tag", GameUi.WithAlpha(row.Colour, .16f), row.Colour);
            GameUi.TopLeft(tag.rectTransform, 14, Mathf.Round((height - 28) * .5f), 156, 28);
            var tagText = GameUi.Label(tag.rectTransform, "Text", row.Tag, 13, row.Colour, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(tagText.rectTransform);
            bool two = !string.IsNullOrEmpty(row.Sub);
            float textWidth = width - 188 - 176;
            var title = GameUi.Label(panel.rectTransform, "Title", row.Title, 19, GameUi.Text, two ? FontStyle.Bold : FontStyle.Normal, two ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            GameUi.TopLeft(title.rectTransform, 188, two ? 9 : 0, textWidth, two ? 26 : height);
            title.horizontalOverflow = HorizontalWrapMode.Wrap; title.verticalOverflow = VerticalWrapMode.Truncate;
            if (two)
            {
                var sub = GameUi.Label(panel.rectTransform, "Detail", row.Sub, 16, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
                GameUi.TopLeft(sub.rectTransform, 188, 36, textWidth, height - 38);
                sub.horizontalOverflow = HorizontalWrapMode.Wrap; sub.verticalOverflow = VerticalWrapMode.Truncate;
            }
            if (!string.IsNullOrEmpty(row.Cost))
            {
                var cost = GameUi.Label(panel.rectTransform, "Cost", row.Cost, 19, row.Colour, FontStyle.Bold, TextAnchor.MiddleRight);
                GameUi.TopLeft(cost.rectTransform, width - 176, 0, 160, height);
            }
        }

        void Tile(string label, string value, Color colour, float x, float y)
        {
            var tile = GameUi.Panel(resultsCard, label + " tile", GameUi.WithAlpha(GameUi.Inset, .9f), GameUi.BorderSoft, false);
            GameUi.TopLeft(tile.rectTransform, x, y, 340, 96);
            var name = GameUi.Label(tile.rectTransform, "Label", label.ToUpperInvariant(), 14, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.Stretch(name.rectTransform, 20, 60, 16, 14);
            var text = GameUi.Label(tile.rectTransform, "Value", value, 40, colour, FontStyle.Bold, TextAnchor.LowerLeft);
            GameUi.Stretch(text.rectTransform, 20, 10, 16, 30);
        }

        // -- Guided ------------------------------------------------------------------------------

        void ShowLessonResults()
        {
            bool basics = session.IsBasicsMission;
            string key = "lesson|" + session.MissionId;
            if (key == resultsKey && ResultsCardVisible) return;
            NewCard(1040, 620, GameUi.SuccessBright);
            ResultsHeadline = basics ? "TOOL BASICS COMPLETE" : "FIRST CONNECTION COMPLETE";
            CardText("Kicker", "LOCATION 1 · " + BoardMissionTitle, 16, GameUi.TextDim, 48, 36, 900, 24, FontStyle.Bold);
            CardText("Title", ResultsHeadline, 48, GameUi.SuccessBright, 48, 62, 960, 62, FontStyle.Bold);
            CardText("Heading", basics ? "YOU CAN NOW" : "YOU", 15, GameUi.Accent, 48, 148, 600, 22, FontStyle.Bold);
            string[] items = basics
                ? new[] { "Strip about 2 cm with the wire stripper", "Hook the copper clockwise with the pliers", "Tighten the screw with the insulated screwdriver", "Test the circuit on Ω with the multimeter" }
                : new[] { "Found the four symbols on the board", "Wired, tested and lit the lamp", "Saw what one bad connection does", "Made it safe and fixed it" };
            string[] icons = { "Stripper", "Pliers", "Screwdriver", "Meter" };
            for (int i = 0; i < items.Length; i++)
            {
                float y = 182 + i * 72;
                var row = GameUi.Panel(resultsCard, "Skill " + i, GameUi.WithAlpha(GameUi.Inset, .9f), GameUi.BorderSoft, false);
                GameUi.TopLeft(row.rectTransform, 48, y, 944, 60);
                var check = GameUi.Icon(row.rectTransform, "Check", GameUi.Skin.iconCheck, GameUi.SuccessBright, 24);
                GameUi.Place(check.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(20, 0), new Vector2(24, 24));
                if (basics)
                {
                    var art = Resources.Load<Texture2D>("WorkshopToolIcons/" + icons[i]);
                    if (art != null)
                    {
                        var picture = GameUi.Rect("Tool", row.rectTransform);
                        GameUi.Place(picture, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(58, 0), new Vector2(64, 46));
                        var raw = picture.gameObject.AddComponent<RawImage>();
                        raw.texture = art;
                        raw.raycastTarget = false;
                    }
                }

                var text = GameUi.Label(row.rectTransform, "Skill", items[i], 21, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
                GameUi.Stretch(text.rectTransform, basics ? 136 : 60, 0, 16, 0);
            }

            CardText("Next", basics ? "Next: wire a whole lamp circuit on this board with Ohmar." : "Next: Madame Short. No help from Ohmar this time.",
                19, GameUi.TextDim, 48, 478, 944, 30, FontStyle.Bold);
            if (basics)
            {
                CardButton("Next mission", () => session.SelectMission(BoardAssessment.ConnectMissionId), GameButtonKind.Primary);
                PrimaryName = "Next mission";
                CardButton("Play again", () => { session.ReplayBasics(); boardStation.ResetPresentation(); });
            }
            else
            {
                CardButton("Face Madame Short", () => session.SelectMission(BoardAssessment.MadameMissionId), GameButtonKind.Primary);
                PrimaryName = "Face Madame Short";
                CardButton("Play again", () => { session.ReplayConnect(); boardStation.ResetPresentation(); });
            }

            CardButton("Back to missions", () => MissionsRequested?.Invoke());
            FinishCard(key);
        }
    }
}
