using System;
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
            var button = GameUi.Button(resultsButtons, label, () => Command(action), kind, 20);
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
            bool houseJob = BoardAssessment.IsResidential(session.MissionId);
            string boss = BoardAssessment.BossName(session.MissionId);
            // The last mission of a location: its result points back to the map, where the next location opens.
            bool lastOfLocation = revenge || session.MissionId == BoardAssessment.RevvyMissionId;
            string nextMission = session.MissionId == BoardAssessment.MadameMissionId ? BoardAssessment.RevengeMissionId
                : session.MissionId == BoardAssessment.ResSoloMissionId ? BoardAssessment.RevvyMissionId : null;
            var colour = passed ? GameUi.SuccessBright : gameOver ? GameUi.Danger : GameUi.Accent;
            NewCard(1200, 660, colour);
            ResultsHeadline = passed ? (boss != null ? boss.ToUpperInvariant() + " DEFEATED" : "JOB DONE") : gameOver ? "GAME OVER" : result.IsValid ? "NOT YET" : "ATTEMPT INTERRUPTED";
            CardText("Kicker", LocationLabel + BoardMissionTitle, 16, GameUi.TextDim, 48, 36, 900, 24, FontStyle.Bold);
            CardText("Title", ResultsHeadline, 50, colour, 48, 62, 1000, 64, FontStyle.Bold);

            var state = BoardAssessment.State(result.missionId, result.events);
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

            // What happened.
            CardText("List heading", resultDisclosure == "evidence" ? (houseJob ? "JOB NOTES" : "OHMAR'S NOTES") : "WHAT HAPPENED", 15, GameUi.Accent, 48, 400, 600, 22, FontStyle.Bold);
            string[] lines;
            if (resultDisclosure == "evidence")
                lines = result.feedback.Take(3).Select(c => c.headline + (string.IsNullOrEmpty(c.evidence) ? "" : " · " + c.evidence)).ToArray();
            else if (state.Mistakes.Count == 0)
                lines = new[] { passed ? "✓  A clean run: every step safe and right first time." : houseJob ? "No mistakes, but the outlets are not finished and checked yet." : "No mistakes, but the lamp is not safely lit yet." };
            else
                lines = state.Mistakes.Take(3).Select(m => "−" + m.Cost + "   " + BoardMistake.Describe(m.Kind)).ToArray();
            for (int i = 0; i < lines.Length; i++)
            {
                var colourLine = resultDisclosure == "evidence" || state.Mistakes.Count == 0 ? GameUi.Text
                    : state.Mistakes[i].Severity == MistakeSeverity.Dangerous ? GameUi.Hex(0xFF7A84) : GameUi.Text;
                CardText("Line " + i, lines[i], 19, colourLine, 48, 430 + i * 34, 1020, 32);
            }

            if (passed && revenge) CardText("Next", "Location 1 complete. Location 2 is now open on the map.", 19, GameUi.SuccessBright, 48, 538, 1020, 30, FontStyle.Bold);
            else if (passed && lastOfLocation) CardText("Next", "Location 2 complete. Location 3 opens on the map.", 19, GameUi.SuccessBright, 48, 538, 1020, 30, FontStyle.Bold);
            else if (passed && nextMission == BoardAssessment.RevvyMissionId) CardText("Next", "Revvy is now open.", 19, GameUi.SuccessBright, 48, 538, 1020, 30, FontStyle.Bold);
            else if (passed) CardText("Next", "Madame Short's revenge is now open.", 19, GameUi.SuccessBright, 48, 538, 1020, 30, FontStyle.Bold);
            else if (result.IsValid) CardText("Next", "Pass this mission (60 or more) to open the next one.", 19, GameUi.TextDim, 48, 538, 1020, 30, FontStyle.Bold);

            var card = result.feedback.FirstOrDefault();
            PrimaryName = "";
            if (passed && nextMission != null) { CardButton("Next mission", () => session.SelectMission(nextMission), GameButtonKind.Primary); PrimaryName = "Next mission"; }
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
