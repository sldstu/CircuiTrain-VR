using System.Collections.Generic;
using System.Text;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Everything the learner reads: the objective card, the state pill, the coaching card with its
    /// "Why?" expander, the wrap-direction question, the tool bar, and the developer overlay that
    /// F1 toggles for the panel.
    ///
    /// <para>
    /// The split matters: the learner-facing widgets only ever receive strings the
    /// <see cref="TutorialMission"/> has already translated, while the developer overlay is the one
    /// place allowed to print node ids, rule numbers and FSM state names.
    /// </para>
    ///
    /// <para>Children are found by name in <see cref="Awake"/>, so the scene builder only has to get
    /// the hierarchy right — there are no inspector references to go stale.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialHud : MonoBehaviour
    {
        // UIStyleKit values, inlined so the demo scene carries no asset dependency.
        private static readonly Color SafeGreen = new Color32(0x4C, 0xAF, 0x50, 0xFF);
        private static readonly Color DangerRed = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color OffGrey = new Color32(0x8A, 0x8F, 0xA3, 0xFF);
        private static readonly Color Ink = new Color32(0x05, 0x08, 0x0F, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color TextMuted = new Color32(0xAD, 0xB4, 0xC6, 0xFF);
        private static readonly Color Amber = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        private const float HintSeconds = 3.5f;

        [SerializeField] private TutorialMission mission;
        [SerializeField] private ToolBelt belt;

        private Text stepLabel;
        private Text objectiveText;
        private readonly List<Text> checklistRows = new List<Text>();

        private Image statePill;
        private Text stateLabel;
        private Text stateReason;

        private GameObject coachingRoot;
        private Text coachingTitle;
        private Text coachingBody;
        private Text coachingWhy;
        private Button whyButton;
        private Text whyButtonLabel;
        private Button gotItButton;

        private GameObject wrapRoot;
        private Text wrapTitle;

        private Text toolBarText;
        private Text hintText;
        private Image crosshair;
        private Text lookLabel;
        private Text beltSelectedText;
        private readonly List<Image> beltSlotFills = new List<Image>();
        private readonly List<Text> beltSlotLabels = new List<Text>();
        private GameObject devRoot;
        private Text devText;
        private GameObject objectiveRoot;
        private GameObject controlsRoot;
        private GameObject legendRoot;
        private Text keyHintsText;
        private Text cursorModeText;

        /// <summary>Open cards, oldest first. The last one is the one ENTER and ESC act on.</summary>
        private readonly List<string> openCards = new List<string>();
        private bool wrapWasOpen;
        private bool controlsSeen;

        /// <summary>Card ids, in the order they can stack.</summary>
        public const string CardControls = "controls";
        public const string CardWrap = "wrap";
        public const string CardCoaching = "coaching";

        private float hintExpiry;
        private bool whyExpanded;
        private CoachingCard currentCard;
        private MissionStep cardStep;

        /// <summary>True while the developer overlay is showing. Off by default.</summary>
        public bool DeveloperOverlayVisible => devRoot != null && devRoot.activeSelf;

        private void Awake()
        {
            stepLabel = FindText("Objective/StepLabel");
            objectiveText = FindText("Objective/Text");
            for (int i = 0; i < 4; i++)
            {
                var row = FindText($"Objective/Checklist/Row{i}");
                if (row != null)
                {
                    checklistRows.Add(row);
                }
            }

            statePill = Find<Image>("StatePill");
            stateLabel = FindText("StatePill/Label");
            stateReason = FindText("StateReason");

            coachingRoot = FindGo("Coaching");
            coachingTitle = FindText("Coaching/Panel/Title");
            coachingBody = FindText("Coaching/Panel/Body");
            coachingWhy = FindText("Coaching/Panel/WhyText");
            whyButton = Find<Button>("Coaching/Panel/WhyButton");
            whyButtonLabel = FindText("Coaching/Panel/WhyButton/Label");
            gotItButton = Find<Button>("Coaching/Panel/GotIt");

            wrapRoot = FindGo("WrapPrompt");
            wrapTitle = FindText("WrapPrompt/Panel/Title");

            toolBarText = FindText("ToolBar/Text");
            hintText = FindText("Hint");
            crosshair = Find<Image>("Crosshair");
            lookLabel = FindText("LookLabel");
            beltSelectedText = FindText("ToolBelt/Selected");
            for (int i = 0; i < 5; i++)
            {
                var fill = Find<Image>($"ToolBelt/Slot{i}");
                var label = FindText($"ToolBelt/Slot{i}/Label");
                if (fill != null && label != null)
                {
                    beltSlotFills.Add(fill);
                    beltSlotLabels.Add(label);
                }
            }
            devRoot = FindGo("DevOverlay");
            devText = FindText("DevOverlay/Text");
            objectiveRoot = FindGo("Objective");
            controlsRoot = FindGo("Controls");
            legendRoot = FindGo("Legend");
            keyHintsText = FindText("KeyHints");
            cursorModeText = FindText("CursorMode");

            if (whyButton != null)
            {
                whyButton.onClick.AddListener(ToggleWhy);
            }

            if (gotItButton != null)
            {
                gotItButton.onClick.AddListener(DismissCoaching);
            }

            var clockwise = Find<Button>("WrapPrompt/Panel/Clockwise");
            if (clockwise != null)
            {
                clockwise.onClick.AddListener(() => AnswerWrap(true));
            }

            var counter = Find<Button>("WrapPrompt/Panel/CounterClockwise");
            if (counter != null)
            {
                counter.onClick.AddListener(() => AnswerWrap(false));
            }

            var closeControls = Find<Button>("Controls/Panel/Close");
            if (closeControls != null)
            {
                closeControls.onClick.AddListener(() => ShowControls(false));
            }

            // Every button also names its key, so the learner never has to reach for the mouse.
            CaptionButton("Coaching/Panel/GotIt/Label", "Got it   (Enter)");
            CaptionButton("Coaching/Panel/WhyButton/Label", "Why?   (Y)");
            CaptionButton("WrapPrompt/Panel/Clockwise/Label", "Clockwise   (Left Arrow)");
            CaptionButton("WrapPrompt/Panel/CounterClockwise/Label", "Counter-clockwise   (Right Arrow)");
            CaptionButton("Controls/Panel/Close/Label", "Close   (Enter / Esc / F2)");

            SetActive(coachingRoot, false);
            SetActive(wrapRoot, false);
            SetActive(devRoot, false);
            SetActive(controlsRoot, false);
            SetActive(legendRoot, false);
            if (lookLabel != null)
            {
                lookLabel.text = string.Empty;
            }
            if (hintText != null)
            {
                hintText.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (mission == null)
            {
                mission = Object.FindAnyObjectByType<TutorialMission>();
            }

            if (belt == null)
            {
                belt = Object.FindAnyObjectByType<ToolBelt>();
            }

            if (mission == null)
            {
                return;
            }

            mission.Changed += Repaint;
            mission.Coached += ShowCoaching;
            mission.Hinted += ShowHint;
        }

        private void OnDisable()
        {
            if (mission == null)
            {
                return;
            }

            mission.Changed -= Repaint;
            mission.Coached -= ShowCoaching;
            mission.Hinted -= ShowHint;
        }

        private void Start()
        {
            Repaint();
            if (!controlsSeen)
            {
                // First run: show the whole control list, dismissed with ENTER like any other card.
                controlsSeen = true;
                ShowControls(true);
            }
        }

        private void Update()
        {
            if (hintText != null && hintText.gameObject.activeSelf && Time.unscaledTime >= hintExpiry)
            {
                hintText.gameObject.SetActive(false);
            }

            if (DeveloperOverlayVisible)
            {
                PaintDeveloperOverlay();
            }
        }

        /// <summary>Shows or hides the developer overlay (F1).</summary>
        public void ToggleDeveloperOverlay()
        {
            if (devRoot == null)
            {
                return;
            }

            devRoot.SetActive(!devRoot.activeSelf);
            if (devRoot.activeSelf)
            {
                PaintDeveloperOverlay();
            }
        }

        // -- Learner-facing paint ------------------------------------------------------------------

        private void Repaint()
        {
            if (mission == null)
            {
                return;
            }

            if (stepLabel != null)
            {
                stepLabel.text = mission.CurrentStep == MissionStep.Complete
                    ? "MISSION COMPLETE"
                    : $"STEP {mission.StepNumber} OF 5";
                stepLabel.color = mission.CurrentStep == MissionStep.Complete ? SafeGreen : Amber;
            }

            if (objectiveText != null)
            {
                objectiveText.text = mission.ObjectiveText;
            }

            // A card that has been acted on has done its job — clear it when the learner moves on.
            if (coachingRoot != null && coachingRoot.activeSelf && mission.CurrentStep != cardStep)
            {
                DismissCoaching();
            }

            PaintChecklist();
            PaintState();

            if (toolBarText != null)
            {
                var text = new StringBuilder();
                text.Append("HOLDING   <b>");
                text.Append(string.IsNullOrEmpty(mission.WireInHand)
                    ? ToolName(mission.CurrentTool)
                    : WireName(mission.WireInHand) + " wire");
                text.Append("</b>");

                if (!string.IsNullOrEmpty(mission.MeterReading))
                {
                    string color = mission.MeterReading == "0 V" ? "#4CAF50" : "#E63946";
                    text.Append("\nMETER   <color=").Append(color).Append("><b>").Append(mission.MeterReading).Append("</b></color>");
                }

                toolBarText.text = text.ToString();
            }

            PaintBelt();

            bool wrapping = mission.IsAwaitingWrap;
            SetActive(wrapRoot, wrapping);
            if (wrapping && wrapTitle != null)
            {
                string screw = mission.PendingScrew != null ? mission.PendingScrew.DisplayName : "the screw";
                wrapTitle.text = $"You have the wire hooked around {screw}.\nWhich way did you wrap it?";
            }

            if (wrapping != wrapWasOpen)
            {
                wrapWasOpen = wrapping;
                if (wrapping)
                {
                    PushCard(CardWrap);
                }
                else
                {
                    PopCard(CardWrap);
                }
            }
        }

        /// <summary>
        /// Paints the belt strip: selected slot in amber, and the slot this step needs outlined so
        /// the learner is never left hunting for the right tool.
        /// </summary>
        private void PaintBelt()
        {
            if (belt == null || beltSlotFills.Count == 0)
            {
                return;
            }

            var slots = belt.Slots;
            var needed = mission.GuideTool;

            for (int i = 0; i < beltSlotFills.Count; i++)
            {
                bool has = i < slots.Count;
                beltSlotFills[i].gameObject.SetActive(has);
                if (!has)
                {
                    continue;
                }

                bool selected = belt.SelectedIndex == i;
                bool wanted = needed.HasValue && needed.Value == slots[i].Tool;

                beltSlotFills[i].color = selected
                    ? Amber
                    : (wanted ? new Color(Amber.r, Amber.g, Amber.b, 0.32f) : new Color(0.06f, 0.09f, 0.14f, 0.86f));
                beltSlotLabels[i].color = selected ? Ink : (wanted ? Amber : TextMuted);
                beltSlotLabels[i].text = $"{i + 1}  {slots[i].Label}";
            }

            if (beltSelectedText != null)
            {
                beltSelectedText.text = belt.SelectedLabel;
                beltSelectedText.color = belt.SelectedIndex >= 0 ? Amber : TextMuted;
            }
        }

        /// <summary>Names whatever the learner is looking at, under the crosshair.</summary>
        public void SetLookTarget(string label, bool inReach)
        {
            if (crosshair != null)
            {
                crosshair.color = inReach ? Amber : new Color(1f, 1f, 1f, 0.55f);
            }

            if (lookLabel == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(label))
            {
                lookLabel.text = string.Empty;
                return;
            }

            lookLabel.text = inReach ? label + "\n<size=20>E to use it</size>" : label;
            lookLabel.color = inReach ? Amber : TextMuted;
        }

        private void PaintChecklist()
        {
            var items = mission.Checklist();
            for (int i = 0; i < checklistRows.Count; i++)
            {
                var row = checklistRows[i];
                if (i >= items.Count)
                {
                    row.gameObject.SetActive(false);
                    continue;
                }

                row.gameObject.SetActive(true);
                bool done = items[i].Value;
                // ASCII ticks on purpose: the built-in font has no glyph for the nicer symbols.
                row.text = (done ? "<color=#4CAF50><b>[x]</b></color>  " : "<color=#5A5F73>[  ]</color>  ") + items[i].Key;
                row.color = done ? SafeGreen : TextMuted;
            }
        }

        private void PaintState()
        {
            Color fill;
            Color ink;
            string label;

            switch (mission.StateForLearner)
            {
                case LearnerState.EnergizedSafe:
                    fill = SafeGreen;
                    ink = Ink;
                    label = "ENERGIZED — safe";
                    break;
                case LearnerState.EnergizedDanger:
                    fill = DangerRed;
                    ink = Color.white;
                    label = "ENERGIZED — DANGER";
                    break;
                default:
                    fill = OffGrey;
                    ink = Ink;
                    label = "POWER OFF — safe to work";
                    break;
            }

            if (statePill != null)
            {
                statePill.color = fill;
            }

            if (stateLabel != null)
            {
                stateLabel.text = label;
                stateLabel.color = ink;
            }

            if (stateReason == null)
            {
                return;
            }

            string reason = mission.DangerReason;
            if (string.IsNullOrEmpty(reason) && mission.BreakerOn && mission.CurrentStep != MissionStep.Complete)
            {
                reason = "the wires in this box are live";
            }

            stateReason.text = string.IsNullOrEmpty(reason) ? string.Empty : reason;
            stateReason.color = mission.StateForLearner == LearnerState.EnergizedDanger ? DangerRed : TextMuted;
        }

        private void ShowCoaching(CoachingCard card)
        {
            currentCard = card;
            cardStep = mission != null ? mission.CurrentStep : MissionStep.Safety;
            whyExpanded = false;

            if (coachingTitle != null)
            {
                coachingTitle.text = card.Title;
            }

            if (coachingBody != null)
            {
                coachingBody.text = card.Body;
            }

            if (coachingWhy != null)
            {
                coachingWhy.text = card.Why;
                coachingWhy.gameObject.SetActive(false);
            }

            if (whyButtonLabel != null)
            {
                whyButtonLabel.text = "Why?   (Y)";
            }

            SetActive(coachingRoot, true);
            PushCard(CardCoaching);
        }

        private void ToggleWhy()
        {
            whyExpanded = !whyExpanded;
            if (coachingWhy != null)
            {
                coachingWhy.gameObject.SetActive(whyExpanded);
            }

            if (whyButtonLabel != null)
            {
                whyButtonLabel.text = whyExpanded ? "Hide   (Y)" : "Why?   (Y)";
            }
        }

        private void DismissCoaching()
        {
            SetActive(coachingRoot, false);
            PopCard(CardCoaching);
            if (AudioDirector.Instance != null)
            {
                AudioDirector.Instance.PlayUi("sfx_ui_confirm");
            }
        }

        // -- Card stack ---------------------------------------------------------------------
        // Everything modal goes through here so ENTER and ESC always act on exactly one thing.

        /// <summary>True while any card is open. World keys stay inert until it is closed.</summary>
        public bool HasOpenCard => openCards.Count > 0;

        /// <summary>The card ENTER and ESC currently act on, or null.</summary>
        public string TopCard => openCards.Count > 0 ? openCards[openCards.Count - 1] : null;

        private void PushCard(string id)
        {
            openCards.Remove(id);
            openCards.Add(id);
        }

        private void PopCard(string id)
        {
            openCards.Remove(id);
        }

        /// <summary>ENTER / SPACE. Returns true if a card consumed the key.</summary>
        public bool ResolveTopCard()
        {
            switch (TopCard)
            {
                case CardControls:
                    ShowControls(false);
                    return true;
                case CardCoaching:
                    DismissCoaching();
                    return true;
                case CardWrap:
                    // Deliberately not resolvable by ENTER: choosing a direction is the lesson,
                    // and a default would let a learner mash through it without deciding.
                    ShowHint("Choose a direction — Left Arrow for clockwise, Right Arrow for counter-clockwise.");
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>ESC. Returns true if a card consumed the key, so ESC only frees the cursor otherwise.</summary>
        public bool CloseTopCard()
        {
            switch (TopCard)
            {
                case CardControls:
                    ShowControls(false);
                    return true;
                case CardCoaching:
                    DismissCoaching();
                    return true;
                case CardWrap:
                    if (mission != null)
                    {
                        mission.CancelWrap();
                    }

                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Y. Opens or hides the code reference on a coaching card.</summary>
        public bool ToggleWhyFromKey()
        {
            if (TopCard != CardCoaching)
            {
                return false;
            }

            ToggleWhy();
            return true;
        }

        /// <summary>Left / Right arrow while the wrap card is up.</summary>
        public bool AnswerWrapFromKey(bool clockwise)
        {
            if (TopCard != CardWrap)
            {
                return false;
            }

            AnswerWrap(clockwise);
            return true;
        }

        /// <summary>F2, and once automatically on the first run.</summary>
        public void ToggleControls()
        {
            ShowControls(controlsRoot == null || !controlsRoot.activeSelf);
        }

        private void ShowControls(bool value)
        {
            SetActive(controlsRoot, value);
            if (value)
            {
                PushCard(CardControls);
            }
            else
            {
                PopCard(CardControls);
            }
        }

        /// <summary>G. The conductor colour legend.</summary>
        public void ToggleLegend()
        {
            if (legendRoot != null)
            {
                legendRoot.SetActive(!legendRoot.activeSelf);
            }
        }

        /// <summary>M. Hides the objective card for an unobstructed look at the room.</summary>
        public void ToggleObjectivePanel()
        {
            if (objectiveRoot != null)
            {
                objectiveRoot.SetActive(!objectiveRoot.activeSelf);
            }
        }

        /// <summary>H. Says the current step again, in case it scrolled past.</summary>
        public void RepeatObjective()
        {
            if (objectiveRoot != null && !objectiveRoot.activeSelf)
            {
                objectiveRoot.SetActive(true);
            }

            if (mission != null)
            {
                ShowHint(mission.ObjectiveText);
            }
        }

        /// <summary>The context-sensitive key strip along the bottom.</summary>
        public void SetKeyHints(string text)
        {
            if (keyHintsText != null)
            {
                keyHintsText.text = text ?? string.Empty;
            }
        }

        /// <summary>Names what TAB will do next, bottom-left.</summary>
        public void SetCursorMode(bool locked)
        {
            if (cursorModeText != null)
            {
                cursorModeText.text = locked ? "TAB — free cursor" : "TAB — mouse look";
                cursorModeText.color = locked ? TextMuted : Amber;
            }
        }

        private void CaptionButton(string path, string caption)
        {
            var label = FindText(path);
            if (label != null)
            {
                label.text = caption;
            }
        }

        private void AnswerWrap(bool clockwise)
        {
            if (mission != null)
            {
                mission.ChooseWrap(clockwise);
            }
        }

        private void ShowHint(string text)
        {
            if (hintText == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            hintText.text = text;
            hintText.gameObject.SetActive(true);
            hintExpiry = Time.unscaledTime + HintSeconds;
        }

        // -- Developer overlay (F1) — the only place engine vocabulary is allowed ------------------

        private void PaintDeveloperOverlay()
        {
            if (devText == null || mission == null)
            {
                return;
            }

            var report = mission.LastReport;
            var text = new StringBuilder();
            text.AppendLine("<b>DEVELOPER OVERLAY</b>  (F1)");
            text.AppendLine("CircuitGraph → PECRuleEngine → CircuitStateMachine");
            text.AppendLine();
            text.Append("FSM state       ").AppendLine(report.State.ToString());
            text.Append("topology BFS    ").AppendLine(report.TopologyState.ToString());
            text.Append("nodes           ").AppendLine(report.NodeCount.ToString());
            text.Append("wires (edges)   ").AppendLine(report.WireCount.ToString());
            text.Append("BFS reachable   ").AppendLine(report.ReachableCount.ToString());
            text.Append("DFS paths to N  ").AppendLine(report.PathCount.ToString());
            text.AppendLine();

            var circuit = Object.FindAnyObjectByType<MissionCircuit>();
            if (circuit != null && circuit.ReachableNodeIds.Count > 0)
            {
                text.AppendLine("<b>BFS reachable set</b>");
                text.AppendLine(string.Join(", ", circuit.ReachableNodeIds.ToArray()));
                text.AppendLine();
            }

            text.AppendLine("<b>Active violations</b>");
            if (report.Violations == null || report.Violations.Count == 0)
            {
                text.AppendLine("<color=#4CAF50>none</color>");
            }
            else
            {
                foreach (var violation in report.Violations)
                {
                    string color = violation.Severity == ViolationSeverity.Critical ? "#E63946" : "#F2C33D";
                    text.Append("<color=").Append(color).Append(">PEC-")
                        .Append(violation.RuleNumber.ToString("00")).Append(' ')
                        .Append(violation.ViolationType).Append(" (").Append(violation.Severity).Append(')')
                        .AppendLine("</color>");
                    text.Append("   ").AppendLine(violation.Details);
                }
            }

            if (!string.IsNullOrEmpty(report.TopologyMessage))
            {
                text.AppendLine();
                text.Append("<color=#E63946>").Append(report.TopologyMessage).AppendLine("</color>");
            }

            devText.text = text.ToString();
        }

        // -- Lookup helpers --------------------------------------------------------------------

        private T Find<T>(string path) where T : Component
        {
            var child = transform.Find(path);
            if (child == null)
            {
                Debug.LogWarning($"[TutorialHud] Missing HUD child '{path}'.");
                return null;
            }

            return child.GetComponent<T>();
        }

        private Text FindText(string path) => Find<Text>(path);

        private GameObject FindGo(string path)
        {
            var child = transform.Find(path);
            if (child == null)
            {
                Debug.LogWarning($"[TutorialHud] Missing HUD child '{path}'.");
                return null;
            }

            return child.gameObject;
        }

        private static void SetActive(GameObject go, bool value)
        {
            if (go != null)
            {
                go.SetActive(value);
            }
        }

        private static string ToolName(ToolKind tool)
        {
            switch (tool)
            {
                case ToolKind.Multimeter: return "multimeter";
                case ToolKind.WireCutter: return "wire cutter";
                case ToolKind.Screwdriver: return "flat-head screwdriver";
                case ToolKind.PhillipsScrewdriver: return "Phillips screwdriver";
                case ToolKind.Pliers: return "pliers";
                default: return "nothing (bare hands)";
            }
        }

        private static string WireName(string wireId)
        {
            switch (wireId)
            {
                case TutorialMission.WireBlack: return "black";
                case TutorialMission.WireLamp: return "red";
                case TutorialMission.WireWhite: return "white";
                default: return "ground";
            }
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, ToolBelt toolBelt)
        {
            mission = tutorialMission;
            belt = toolBelt;
        }
    }
}
