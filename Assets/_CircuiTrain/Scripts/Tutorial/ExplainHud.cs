using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// The panels that make the causal chain readable: the traversal step counter, the six PEC
    /// rules stamping PASS or FAIL in order, the three-state machine with the transition that just
    /// fired, and the scrolling decision log. Hidden unless Explain Mode is on.
    /// </summary>
    [DisallowMultipleComponent]
    public class ExplainHud : MonoBehaviour
    {
        private static readonly Color Pass = new Color32(0x4C, 0xAF, 0x50, 0xFF);
        private static readonly Color Fail = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color Idle = new Color32(0x5A, 0x5F, 0x73, 0xFF);
        private static readonly Color Amber = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color TextMuted = new Color32(0xAD, 0xB4, 0xC6, 0xFF);

        private const float RuleStagger = 0.13f;

        [SerializeField] private DecisionLog decisionLog;

        private GameObject root;
        private GameObject toolBelt;
        private Text bfsStepText;
        private Text slowText;
        private Text ruleDetail;
        private Text logText;
        private Text fsmArrow;
        private readonly List<Text> ruleRows = new List<Text>();
        private readonly List<Image> fsmCircles = new List<Image>();
        private readonly List<Text> fsmLabels = new List<Text>();

        private ValidationTrace pending;
        private float tickerClock;
        private int revealed;
        private float scale = 1f;
        private float arrowFlashUntil;

        private void Awake()
        {
            root = Find("ExplainOverlay");
            toolBelt = Find("ToolBelt");
            bfsStepText = FindText("ExplainOverlay/BfsStep");
            slowText = FindText("ExplainOverlay/Slow");
            ruleDetail = FindText("ExplainOverlay/RuleTicker/Detail");
            logText = FindText("ExplainOverlay/Log/Text");
            fsmArrow = FindText("ExplainOverlay/Fsm/Arrow");

            for (int i = 0; i < 6; i++)
            {
                var row = FindText($"ExplainOverlay/RuleTicker/Rule{i}");
                if (row != null)
                {
                    ruleRows.Add(row);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                var circle = FindImage($"ExplainOverlay/Fsm/State{i}");
                var label = FindText($"ExplainOverlay/Fsm/State{i}/Label");
                if (circle != null && label != null)
                {
                    fsmCircles.Add(circle);
                    fsmLabels.Add(label);
                }
            }

            if (decisionLog == null)
            {
                decisionLog = Object.FindAnyObjectByType<DecisionLog>();
            }

            if (root != null)
            {
                root.SetActive(false);
            }
        }

        private void Update()
        {
            if (root == null || !root.activeSelf || pending == null)
            {
                return;
            }

            if (revealed < ruleRows.Count)
            {
                tickerClock += Time.deltaTime;
                float step = RuleStagger * scale;
                while (revealed < ruleRows.Count && tickerClock >= step)
                {
                    tickerClock -= step;
                    RevealRule(revealed);
                    revealed++;
                }
            }

            if (fsmArrow != null && fsmArrow.gameObject.activeSelf && Time.time < arrowFlashUntil)
            {
                float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                fsmArrow.color = Color.Lerp(Idle, Amber, t);
            }
        }

        /// <summary>Shows or hides the whole overlay. The tool belt steps aside while it is up.</summary>
        public void SetVisible(bool value)
        {
            if (root != null)
            {
                root.SetActive(value);
            }

            if (toolBelt != null)
            {
                toolBelt.SetActive(!value);
            }

            if (value && decisionLog != null && logText != null)
            {
                logText.text = decisionLog.RecentText();
            }
        }

        /// <summary>"BFS step 4 of 7 — reached OUT_HOT".</summary>
        public void SetBfsStep(int step, int total, string reachedNodeId)
        {
            if (bfsStepText != null)
            {
                bfsStepText.text = $"BFS step {step} of {total - 1} — reached <b>{reachedNodeId}</b>";
            }
        }

        /// <summary>Restarts the rule ticker for a fresh trace and refreshes the log and the FSM.</summary>
        public void StartRuleTicker(ValidationTrace trace, float animationScale)
        {
            pending = trace;
            scale = Mathf.Max(animationScale, 0.01f);
            tickerClock = 0f;
            revealed = 0;

            foreach (var row in ruleRows)
            {
                row.text = string.Empty;
                row.color = Idle;
            }

            if (ruleDetail != null)
            {
                ruleDetail.text = string.Empty;
            }

            PaintFsm(trace);

            if (decisionLog != null && logText != null)
            {
                logText.text = decisionLog.RecentText();
            }
        }

        /// <summary>F3 indicator.</summary>
        public void SetSlowMode(bool slow)
        {
            if (slowText != null)
            {
                slowText.text = slow ? "F3  SLOW 0.3x" : "F3  slow mode";
                slowText.color = slow ? Amber : TextMuted;
            }
        }

        private void RevealRule(int index)
        {
            if (pending == null || index >= pending.Rules.Length || index >= ruleRows.Count)
            {
                return;
            }

            var rule = pending.Rules[index];
            string stamp = rule.Passed ? "<color=#4CAF50>PASS</color>" : "<color=#E63946>FAIL</color>";
            ruleRows[index].text = $"PEC-{rule.Number:00}  {rule.Name.PadRight(24)} {stamp}";
            ruleRows[index].color = rule.Passed ? TextMuted : Fail;

            // The failing rule is the one worth reading, so it expands underneath.
            if (!rule.Passed && ruleDetail != null)
            {
                string node = string.IsNullOrEmpty(rule.FaultNodeId) ? "the circuit" : rule.FaultNodeId;
                ruleDetail.text = $"<color=#E63946><b>PEC-{rule.Number:00} at {node}</b></color>\n{rule.Details}";
            }
        }

        private void PaintFsm(ValidationTrace trace)
        {
            var states = new[] { CircuitState.PowerOff, CircuitState.LiveSafe, CircuitState.LiveHazardous };
            for (int i = 0; i < fsmCircles.Count && i < states.Length; i++)
            {
                bool active = states[i] == trace.NewState;
                Color tint = states[i] == CircuitState.LiveHazardous ? Fail
                    : states[i] == CircuitState.LiveSafe ? Pass : Idle;
                fsmCircles[i].color = active ? tint : new Color(tint.r * 0.22f, tint.g * 0.22f, tint.b * 0.22f, 0.9f);
                fsmLabels[i].text = states[i].ToString();
                fsmLabels[i].color = active ? Color.white : TextMuted;
            }

            if (fsmArrow == null)
            {
                return;
            }

            if (trace.PreviousState != trace.NewState)
            {
                string reason = string.IsNullOrEmpty(trace.TransitionReason)
                    ? trace.ViolationSummary
                    : trace.TransitionReason.Split('\n')[0];
                fsmArrow.text = $"{trace.PreviousState}  ->  {trace.NewState}\n<size=17>{reason}</size>";
                fsmArrow.gameObject.SetActive(true);
                arrowFlashUntil = Time.time + 2.5f * scale;
            }
            else
            {
                fsmArrow.text = $"<size=17>no transition — {trace.NewState} re-confirmed</size>";
                fsmArrow.color = Idle;
                fsmArrow.gameObject.SetActive(true);
                arrowFlashUntil = 0f;
            }
        }

        private GameObject Find(string path)
        {
            var child = transform.Find(path);
            if (child == null)
            {
                Debug.LogWarning($"[ExplainHud] Missing child '{path}'.");
                return null;
            }

            return child.gameObject;
        }

        private Text FindText(string path)
        {
            var go = Find(path);
            return go != null ? go.GetComponent<Text>() : null;
        }

        private Image FindImage(string path)
        {
            var go = Find(path);
            return go != null ? go.GetComponent<Image>() : null;
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(DecisionLog log)
        {
            decisionLog = log;
        }
    }
}
