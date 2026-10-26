using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.HUD;
using CircuiTrain.UI.Map;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The map's controller play and its reveals. The stick moves a highlight between locations,
    /// A opens one and B goes back; in a location's mission list the stick moves between the
    /// cards. Right after the mission that opens a new location for the first time, the map shows
    /// it opening: the camera flies to it, the padlock bursts and the place lights up. A boss beaten
    /// again gets a short "defeated again" moment instead, and nothing already open is locked.
    /// </summary>
    public partial class MissionMapScreen
    {
        const string CelebratedKey = "circuitrain.map.celebrated.";
        float padRepeat;
        Coroutine reveal;
        RectTransform revealOverlay, hintBar;
        Text revealTitle, revealSubtitle, revealKicker, hintText;
        Image revealTop, revealBottom;
        string popupSelectId;

        /// <summary>True while a location reveal is playing; input waits for it.</summary>
        public bool RevealPlaying => reveal != null;

        /// <summary>The location id the last reveal opened, for tests and the status line.</summary>
        public string LastRevealedLocation { get; private set; }

        // -- Controller ----------------------------------------------------------------------

        void HandleInput()
        {
            PadInput.Poll();
            UpdateHintBar();
            if (reveal != null) return;
            bool popupOpen = locationPopup != null && locationPopup.activeSelf;
            if (popupOpen)
            {
                KeepPopupSelection();
                if (PadInput.Back()) OnBackPressed();
                return;
            }

            if (mapWorld == null) return;
            if (PadInput.Back())
            {
                OnBackPressed();
                return;
            }

            if (!mapWorld.InteractionEnabled) return;
            var move = PadInput.Move(ref padRepeat);
            if (move != Vector2Int.zero)
            {
                // The map's own highlight replaces any button selection, so A opens the location.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                mapWorld.MovePadFocus(move);
            }

            if (PadInput.Submit() && (mapWorld.PadFocused != null || PadInput.Active))
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                mapWorld.ActivatePadFocus();
            }
        }

        void HandlePadFocusChanged(MapLocationNode node)
        {
            SetFocusPanel(node);
        }

        /// <summary>Keeps a card selected in the mission list while the controller is in use.</summary>
        void KeepPopupSelection()
        {
            if (!PadInput.Active || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(locationPopup.transform)) return;
            SelectPopupRow(popupSelectId);
        }

        void SelectPopupRow(string missionId)
        {
            popupSelectId = missionId;
            if (EventSystem.current == null) return;
            var rows = spawnedPopupRows.Where(r => r != null).ToArray();
            var target = rows.FirstOrDefault(r => r.MissionId == missionId && Interactable(r)) ?? rows.FirstOrDefault(Interactable);
            var button = target != null ? target.GetComponentInChildren<Button>() : null;
            if (button != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
            else if (popupCloseButton != null) EventSystem.current.SetSelectedGameObject(popupCloseButton.gameObject);
        }

        static bool Interactable(ModuleListItemView row)
        {
            var button = row.GetComponentInChildren<Button>();
            return button != null && button.IsInteractable();
        }

        void UpdateHintBar()
        {
            bool popupOpen = locationPopup != null && locationPopup.activeSelf;
            string hint = popupOpen ? "STICK  CHOOSE MISSION     ✕  OPEN     ○  CLOSE" : "STICK  CHOOSE LOCATION     ✕  OPEN     ○  BACK";
            // The controller on screen says the same with its buttons, at the bottom right, clear of the location card.
            ControllerOverlay.Show(hint, true);
            if (!PadInput.Active || reveal != null || ControllerOverlay.Visible)
            {
                if (hintBar != null) hintBar.gameObject.SetActive(false);
                return;
            }

            if (hintBar == null) BuildHintBar();
            hintBar.gameObject.SetActive(true);
            hintText.text = hint;
        }

        void BuildHintBar()
        {
            var pill = GameUi.Pill(transform, "Controller hints", GameUi.WithAlpha(GameUi.PanelColor, .92f), GameUi.Border);
            hintBar = pill.rectTransform;
            // Bottom right, where the controller drawing would be: at the top it covered the title on a phone.
            GameUi.Place(hintBar, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(700, 46));
            hintText = GameUi.Label(hintBar, "Hint", "", 17, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(hintText.rectTransform, 16, 0, 16, 0);
        }

        // -- Location states -----------------------------------------------------------------

        /// <summary>
        /// Plate text for a location. A location whose predecessor is cleared reads as open even
        /// when its missions are still coming soon, so finishing a location visibly opens the
        /// next one.
        /// </summary>
        void DescribeLocation(int index, MapLocation location, ref MapLocationNode.NodeState state, bool recommended,
            out string status, out bool comingSoon)
        {
            var parts = PartsOf(location);
            int done = parts.Count(id => Progress?.GetLockState(id) == MissionLockState.Completed);
            comingSoon = parts.Length == 0 || parts.All(IsComingSoon);
            if (state == MapLocationNode.NodeState.Locked && index > 0 && comingSoon && LocationCleared(locations[index - 1]))
                state = MapLocationNode.NodeState.Available;
            if (state == MapLocationNode.NodeState.Locked) status = "Locked";
            else if (state == MapLocationNode.NodeState.Completed) status = "Cleared";
            else if (comingSoon) status = "Coming soon";
            else if (done > 0) status = done + " of " + parts.Length + " cleared";
            else status = recommended ? "Start here" : "Open";
        }

        string[] PartsOf(MapLocation location) =>
            (location?.MissionIds ?? Array.Empty<string>()).Select(id => Missions.GetModule(id)).Where(m => m != null)
                .SelectMany(m => m.MissionIds ?? Array.Empty<string>()).ToArray();

        bool LocationCleared(MapLocation location)
        {
            var parts = PartsOf(location);
            return parts.Length > 0 && parts.All(id => Progress?.GetLockState(id) == MissionLockState.Completed);
        }

        bool IsComingSoon(string missionId)
        {
            var requirement = Progress?.GetUnlockRequirement(missionId);
            return requirement != null && requirement.IndexOf("coming soon", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // -- Reveals -------------------------------------------------------------------------

        string LearnerKey => Services?.Training?.Training?.LearnerId;

        HashSet<string> Celebrated()
        {
            var learner = LearnerKey;
            if (string.IsNullOrEmpty(learner)) return null;
            var stored = PlayerPrefs.GetString(CelebratedKey + learner, "");
            return new HashSet<string>(stored.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        void Celebrate(string id)
        {
            var learner = LearnerKey;
            var set = Celebrated();
            if (set == null || !set.Add(id)) return;
            PlayerPrefs.SetString(CelebratedKey + learner, string.Join(",", set));
            PlayerPrefs.Save();
        }

        /// <summary>Results the map has already greeted in this run of the game, so each is greeted once.</summary>
        static readonly HashSet<string> greetedResults = new HashSet<string>();

        /// <summary>What the last arrival moment said, for checks ("" when none played).</summary>
        public string LastMomentTitle { get; private set; } = "";

        void GreetResult()
        {
            if (!string.IsNullOrEmpty(arrivalResultId)) greetedResults.Add(arrivalResultId);
        }

        /// <summary>
        /// What the map shows on arrival after a passed mission, once per result. A location's last
        /// mission passed for the first time opens the next location: its reveal. A boss beaten again
        /// gets "defeated again" instead, and nothing is locked for it. Nothing else gets a moment, so
        /// a location already open (on a new device, after a reinstall) is never shown locked again.
        /// </summary>
        void PlanArrival(IList<MapWorldController.NodeBinding> bindings)
        {
            pendingReveal = null; pendingMoment = null; arrivalResultId = null;
            var training = Services?.Training?.Training;
            var result = training?.Result;
            if (result == null || !result.IsValid || result.outcome != CircuiTrain.Training.AttemptOutcome.Passed
                || greetedResults.Contains(result.id) || locations == null) return;
            int index = Array.FindIndex(locations, l => PartsOf(l).Contains(result.missionId));
            if (index < 0) return;
            var location = locations[index];
            var next = index + 1 < locations.Length ? locations[index + 1] : null;
            string boss = CircuiTrain.Training.BoardAssessment.BossName(result.missionId);
            bool cleared = LocationCleared(location);
            if (training.ResultFirstPass)
            {
                if (!cleared) return;
                arrivalResultId = result.id;
                if (next != null && index + 1 < bindings.Count && bindings[index + 1].State != MapLocationNode.NodeState.Locked)
                    pendingReveal = (next, bindings[index + 1], location);
                else if (next == null)
                    pendingMoment = (location, location.DisplayName.ToUpperInvariant(), "LOCATION " + (index + 1) + " CLEARED", "THE CAMPAIGN IS COMPLETE");
            }
            else if (boss != null)
            {
                arrivalResultId = result.id;
                pendingMoment = (location, boss.ToUpperInvariant() + " DEFEATED AGAIN",
                    "LOCATION " + (index + 1) + " · " + location.DisplayName.ToUpperInvariant(),
                    "THIS RUN: " + Mathf.RoundToInt(result.score) + " HP" + (cleared && next != null ? "  ·  " + next.DisplayName.ToUpperInvariant() + " IS ALREADY OPEN" : ""));
            }
        }

        void StartMoment(MapLocation location, string title, string subtitle, string kicker)
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = StartCoroutine(MomentRoutine(location, title, subtitle, kicker));
        }

        /// <summary>A short moment on a location that opens nothing: the camera to it, a flare and a banner, then back.</summary>
        IEnumerator MomentRoutine(MapLocation location, string title, string subtitle, string kicker)
        {
            var node = mapWorld.NodeFor(location.LocationId);
            if (node == null)
            {
                reveal = null;
                yield break;
            }

            LastMomentTitle = title;
            mapWorld.SetInteractionEnabled(false);
            SetFocusPanel(null);
            if (revealOverlay == null) BuildRevealOverlay();
            revealOverlay.gameObject.SetActive(true);
            ShowBanner("", "", "", GameUi.SuccessBright);
            for (float t = 0; t < .45f; t += Time.unscaledDeltaTime) { SetBars(Mathf.SmoothStep(0, 1, t / .45f)); yield return null; }
            SetBars(1);
            bool arrived = false;
            mapWorld.FrameNode(node, 1.35f, .9f, () => arrived = true);
            while (!arrived) yield return null;
            if (node.Marker != null) node.Marker.Flare();
            CircuiTrain.Training.WorkshopSoundPlayer.Play(CircuiTrain.Training.WorkshopCue.MissionEnd);
            ShowBanner(title, subtitle, kicker, GameUi.SuccessBright);
            yield return new WaitForSecondsRealtime(2.8f);
            ShowBanner("", "", "", GameUi.Accent);
            mapWorld.ReturnToOverview();
            for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { SetBars(1 - Mathf.SmoothStep(0, 1, t / .5f)); yield return null; }
            SetBars(0);
            revealOverlay.gameObject.SetActive(false);
            reveal = null;
            mapWorld.SetInteractionEnabled(true);
            PushMapState();
            if (PadInput.Active) mapWorld.SetPadFocus(node);
        }

        void StartReveal(MapLocation target, MapWorldController.NodeBinding opened, MapLocation previous)
        {
            if (reveal != null) StopCoroutine(reveal);
            reveal = StartCoroutine(RevealRoutine(target, opened, previous));
        }

        void StopReveal()
        {
            if (reveal != null)
            {
                StopCoroutine(reveal);
                reveal = null;
            }

            if (revealOverlay != null) revealOverlay.gameObject.SetActive(false);
        }

        IEnumerator RevealRoutine(MapLocation target, MapWorldController.NodeBinding opened, MapLocation previous)
        {
            var node = mapWorld.NodeFor(target.LocationId);
            if (node == null)
            {
                reveal = null;
                yield break;
            }

            LastRevealedLocation = target.LocationId;
            mapWorld.SetInteractionEnabled(false);
            SetFocusPanel(null);
            if (revealOverlay == null) BuildRevealOverlay();
            revealOverlay.gameObject.SetActive(true);
            revealKicker.text = revealTitle.text = revealSubtitle.text = "";
            float bars = 0;
            IEnumerator Bars(float to, float seconds)
            {
                float from = bars, start = Time.unscaledTime;
                while (Time.unscaledTime - start < seconds)
                {
                    bars = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, (Time.unscaledTime - start) / seconds));
                    SetBars(bars);
                    yield return null;
                }

                bars = to;
                SetBars(bars);
            }

            yield return Bars(1, .45f);

            // The location just cleared, then the one it opened.
            var cleared = previous != null ? mapWorld.NodeFor(previous.LocationId) : null;
            if (cleared != null)
            {
                bool arrived = false;
                mapWorld.FrameNode(cleared, 1.35f, .9f, () => arrived = true);
                while (!arrived) yield return null;
                ShowBanner(previous.DisplayName.ToUpperInvariant(), "LOCATION CLEARED", "", GameUi.SuccessBright);
                yield return new WaitForSecondsRealtime(1.4f);
                ShowBanner("", "", "", GameUi.Accent);
            }

            bool there = false;
            mapWorld.FrameNode(node, 1.45f, 1.1f, () => there = true);
            while (!there) yield return null;
            int number = Array.IndexOf(locations, target) + 1;
            bool unlocked = false;
            node.PlayUnlock(opened.State, opened.Recommended, opened.Status, () => unlocked = true);
            yield return new WaitForSecondsRealtime(1.2f);
            CircuiTrain.Training.WorkshopSoundPlayer.Play(CircuiTrain.Training.WorkshopCue.MissionEnd);
            ShowBanner("NEW LOCATION UNLOCKED", "LOCATION " + number + " · " + target.DisplayName.ToUpperInvariant(),
                opened.ComingSoon ? "ITS MISSIONS ARE COMING SOON" : "NEW MISSIONS ARE WAITING", GameUi.Accent);
            while (!unlocked) yield return null;
            yield return new WaitForSecondsRealtime(2.2f);
            ShowBanner("", "", "", GameUi.Accent);
            mapWorld.ReturnToOverview();
            yield return Bars(0, .5f);
            revealOverlay.gameObject.SetActive(false);
            Celebrate(target.LocationId);
            reveal = null;
            revealingId = null;
            mapWorld.SetInteractionEnabled(true);
            PushMapState();
            if (PadInput.Active) mapWorld.SetPadFocus(node);
        }

        void SetBars(float amount)
        {
            float height = .11f * amount;
            revealTop.rectTransform.anchorMin = new Vector2(0, 1 - height);
            revealBottom.rectTransform.anchorMax = new Vector2(1, height);
        }

        void ShowBanner(string title, string subtitle, string kicker, Color colour)
        {
            revealTitle.text = title;
            revealTitle.color = colour;
            revealSubtitle.text = subtitle;
            revealKicker.text = kicker;
        }

        void BuildRevealOverlay()
        {
            revealOverlay = GameUi.Rect("Location reveal", transform);
            GameUi.Stretch(revealOverlay);
            revealOverlay.SetAsLastSibling();
            var blocker = revealOverlay.gameObject.AddComponent<Image>();
            blocker.color = new Color(0, 0, 0, 0);
            blocker.raycastTarget = true;
            revealTop = GameUi.Image(revealOverlay, "Top bar", null, Color.black);
            revealTop.rectTransform.anchorMin = new Vector2(0, 1);
            revealTop.rectTransform.anchorMax = Vector2.one;
            revealTop.rectTransform.offsetMin = revealTop.rectTransform.offsetMax = Vector2.zero;
            revealBottom = GameUi.Image(revealOverlay, "Bottom bar", null, Color.black);
            revealBottom.rectTransform.anchorMin = Vector2.zero;
            revealBottom.rectTransform.anchorMax = new Vector2(1, 0);
            revealBottom.rectTransform.offsetMin = revealBottom.rectTransform.offsetMax = Vector2.zero;
            revealTitle = GameUi.Label(revealOverlay, "Banner", "", 64, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Place(revealTitle.rectTransform, new Vector2(.5f, .78f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1600, 90));
            var outline = revealTitle.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .85f);
            outline.effectDistance = new Vector2(3, -3);
            revealSubtitle = GameUi.Label(revealOverlay, "Location name", "", 30, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Place(revealSubtitle.rectTransform, new Vector2(.5f, .78f), new Vector2(.5f, .5f), new Vector2(0, -66), new Vector2(1600, 44));
            revealSubtitle.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            revealKicker = GameUi.Label(revealOverlay, "Note", "", 22, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Place(revealKicker.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(1600, 40));
            revealOverlay.gameObject.SetActive(false);
        }

        // -- New missions ------------------------------------------------------------------------

        /// <summary>
        /// A mission card that just opened plays its own small reveal, once. The first time a
        /// learner's mission list is seen, missions already open are taken as known, so a learner
        /// from before this reveal existed does not get a burst of them.
        /// </summary>
        void RevealNewMissions(IList<string> missionIds)
        {
            var celebrated = Celebrated();
            if (celebrated == null) return;
            if (!celebrated.Contains("missions-known"))
            {
                foreach (var id in missionIds)
                    if ((Progress?.GetLockState(id) ?? MissionLockState.Unlocked) != MissionLockState.Locked) Celebrate("mission:" + id);
                Celebrate("missions-known");
                return;
            }

            float delay = .35f;
            for (int i = 1; i < missionIds.Count; i++)
            {
                string id = missionIds[i];
                if (celebrated.Contains("mission:" + id)) continue;
                var state = Progress?.GetLockState(id) ?? MissionLockState.Unlocked;
                if (state == MissionLockState.Locked) continue;
                var row = spawnedPopupRows.FirstOrDefault(r => r != null && r.MissionId == id);
                if (row == null) continue;
                row.RevealUnlock(delay);
                delay += .5f;
                Celebrate("mission:" + id);
            }
        }
    }
}
