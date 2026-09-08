using System;
using System.Collections.Generic;
using CircuiTrain.Graph;
using CircuiTrain.UI.Data;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The in-mission HUD: Electrical Integrity, circuit state, mission timer, boss health,
    /// objective checklist, tool quick-bar, and the PEC violation alert.
    ///
    /// <para>
    /// This is the only screen with live-updating data. Continuously-varying values (integrity,
    /// timer, boss health) are polled each frame; discrete changes arrive as events from
    /// <see cref="ISessionStateProvider"/>. It never touches a mock class — the shell's debug
    /// buttons live on a separate object and drive the provider, not this screen.
    /// </para>
    ///
    /// <para>
    /// Note this is a separate script from the existing <see cref="CircuiTrain.UI.UIManager"/>,
    /// which is left untouched. UIManager subscribes directly to CircuitStateMachine and takes
    /// PECViolation in its public API, so it cannot run without the real backend. When that backend
    /// is wired in, its violation-alert and FSM logic becomes the guts of the real session provider
    /// and the duplication retires.
    /// </para>
    /// </summary>
    public class HudScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Hud;

        [Header("Electrical Integrity")]
        [SerializeField]
        private Slider integrityBar;

        [SerializeField]
        private Image integrityFill;

        [SerializeField]
        private Text integrityValueText;

        [Header("Circuit State")]
        [SerializeField]
        private Image circuitStatePill;

        [SerializeField]
        private Text circuitStateLabel;

        [Header("Timer")]
        [SerializeField]
        private Text timerText;

        [SerializeField]
        private Text timerCaption;

        [Header("Boss")]
        [SerializeField]
        private Text bossNameText;

        [SerializeField]
        private Slider bossHealthBar;

        [Header("Objectives")]
        [SerializeField]
        private Transform objectiveList;

        [SerializeField]
        private ObjectiveRowView objectiveRowPrefab;

        [Header("Tool Quick Bar")]
        [SerializeField]
        private Transform toolBar;

        [SerializeField]
        private ToolSlotView toolSlotPrefab;

        [Header("Violation Alert")]
        [SerializeField]
        private GameObject violationAlertPanel;

        [SerializeField]
        private Image violationBorder;

        [SerializeField]
        private Text violationRuleText;

        [SerializeField]
        private Text violationDescriptionText;

        [SerializeField]
        private Text violationDetailsText;

        [SerializeField]
        private Text violationSeverityText;

        [SerializeField]
        [Tooltip("Severity triangle beside the severity word. Swapped between the yellow and red kit triangles.")]
        [Style.OptionalReference("the banner reads fine on text and border colour alone")]
        private Image violationSeverityIcon;

        [SerializeField]
        [Tooltip("Shown for Warning severity. Kit element warning_triangle_yellow.")]
        [Style.OptionalReference("only needed when violationSeverityIcon is assigned")]
        private Sprite warningSeveritySprite;

        [SerializeField]
        [Tooltip("Shown for Major and Critical severity. Kit element warning_triangle_red.")]
        [Style.OptionalReference("only needed when violationSeverityIcon is assigned")]
        private Sprite criticalSeveritySprite;

        [Header("Audio")]
        [SerializeField]
        [Tooltip("Plays the confirm cue on objective completion and the error cue on a violation.")]
        [Style.OptionalReference("falls back to UiSoundDirector.Instance")]
        private Audio.UiSoundDirector sound;

        [Header("Integrity Colors")]
        [SerializeField]
        private Color integrityHealthyColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        [SerializeField]
        private Color integrityCautionColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [SerializeField]
        private Color integrityCriticalColor = new Color32(0xC0, 0x24, 0x34, 0xFF);

        [SerializeField]
        [Range(0f, 1f)]
        private float integrityCautionThreshold = 0.5f;

        [SerializeField]
        [Range(0f, 1f)]
        private float integrityCriticalThreshold = 0.25f;

        [Header("Circuit State Colors")]
        [SerializeField]
        private Color powerOffColor = new Color32(0x4A, 0x4C, 0x66, 0xFF);

        [SerializeField]
        private Color liveSafeColor = new Color32(0x1B, 0x8A, 0x4B, 0xFF);

        [SerializeField]
        private Color liveHazardousColor = new Color32(0xC0, 0x24, 0x34, 0xFF);

        [Header("Severity Colors")]
        [SerializeField]
        private Color warningSeverityColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        [SerializeField]
        private Color majorSeverityColor = new Color32(0xFF, 0x8C, 0x00, 0xFF);

        [SerializeField]
        private Color criticalSeverityColor = new Color32(0xC0, 0x24, 0x34, 0xFF);

        [Header("Alert Animation")]
        [SerializeField]
        [Tooltip("Full pulse cycles per second for the violation border, matching UIManager's feel.")]
        private float violationPulseSpeed = 2f;

        [SerializeField]
        [Range(0f, 1f)]
        private float violationPulseMinAlpha = 0.35f;

        [SerializeField]
        [Range(0f, 1f)]
        private float violationPulseMaxAlpha = 1f;

        private readonly List<ObjectiveRowView> objectiveRows = new List<ObjectiveRowView>();
        private readonly List<ToolSlotView> toolSlots = new List<ToolSlotView>();
        private bool isSubscribed;

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            Subscribe();

            BuildObjectiveRows();
            BuildToolSlots();

            HideViolationAlert();
            RefreshCircuitState();
            RefreshPolledValues();
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            Unsubscribe();
            ClearSpawned();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (!IsShown)
            {
                return;
            }

            RefreshPolledValues();
            PulseViolationBorder();
        }

        // -- Polled ------------------------------------------------------------------------------

        private void RefreshPolledValues()
        {
            if (Session == null)
            {
                return;
            }

            float integrity = Session.ElectricalIntegrity01;

            if (integrityBar != null)
            {
                integrityBar.value = integrity;
            }

            if (integrityFill != null)
            {
                integrityFill.color = integrity <= integrityCriticalThreshold
                    ? integrityCriticalColor
                    : integrity <= integrityCautionThreshold
                        ? integrityCautionColor
                        : integrityHealthyColor;
            }

            if (integrityValueText != null)
            {
                integrityValueText.text = $"{Mathf.RoundToInt(integrity * 100f)}%";
            }

            if (bossHealthBar != null)
            {
                bossHealthBar.value = Session.BossHealth01;
            }

            if (bossNameText != null)
            {
                bossNameText.text = Session.BossDisplayName;
            }

            RefreshTimer();
        }

        private void RefreshTimer()
        {
            if (timerText == null)
            {
                return;
            }

            float limit = Session.TimeLimitSeconds;

            if (limit > 0f)
            {
                float remaining = Mathf.Max(0f, limit - Session.ElapsedSeconds);
                timerText.text = FormatTime(remaining);

                if (timerCaption != null)
                {
                    timerCaption.text = "REMAINING";
                }

                return;
            }

            timerText.text = FormatTime(Session.ElapsedSeconds);

            if (timerCaption != null)
            {
                timerCaption.text = "ELAPSED";
            }
        }

        // -- Evented -----------------------------------------------------------------------------

        private void RefreshCircuitState()
        {
            if (Session == null)
            {
                return;
            }

            Color color;
            string label;

            switch (Session.CircuitState)
            {
                case CircuitState.LiveSafe:
                    color = liveSafeColor;
                    label = "LIVE — SAFE";
                    break;
                case CircuitState.LiveHazardous:
                    color = liveHazardousColor;
                    label = "LIVE — HAZARDOUS";
                    break;
                case CircuitState.PowerOff:
                default:
                    color = powerOffColor;
                    label = "POWER OFF";
                    break;
            }

            if (circuitStatePill != null)
            {
                circuitStatePill.color = color;
            }

            if (circuitStateLabel != null)
            {
                circuitStateLabel.text = label;
            }
        }

        private void HandleObjectiveCompleted(ObjectiveStatus completed)
        {
            Debug.Log($"[HudScreen] Objective completed: '{completed?.Info?.Id}'.");
            RefreshObjectiveRows();
            Play(Audio.UiSoundKit.Cue.Confirm);
        }

        private void HandleViolationRaised(ViolationInfo violation)
        {
            if (violation == null)
            {
                return;
            }

            if (violationRuleText != null)
            {
                violationRuleText.text = $"PEC RULE {violation.RuleNumber:00}";
            }

            if (violationDescriptionText != null)
            {
                violationDescriptionText.text = violation.RuleDescription;
            }

            if (violationDetailsText != null)
            {
                violationDetailsText.text = violation.Details;
            }

            if (violationSeverityText != null)
            {
                violationSeverityText.text = violation.Severity.ToString().ToUpperInvariant();
                violationSeverityText.color = SeverityColor(violation.Severity);
            }

            if (violationSeverityIcon != null)
            {
                // Warning gets the yellow triangle; Major and Critical both get the red one. The kit
                // ships two triangles, not three, so Major reads as red rather than inventing a third.
                Sprite triangle = violation.Severity == ViolationSeverity.Warning
                    ? warningSeveritySprite
                    : criticalSeveritySprite;

                violationSeverityIcon.sprite = triangle;
                violationSeverityIcon.enabled = triangle != null;
            }

            if (violationBorder != null)
            {
                Color border = SeverityColor(violation.Severity);
                border.a = violationPulseMaxAlpha;
                violationBorder.color = border;
            }

            if (violationAlertPanel != null)
            {
                violationAlertPanel.SetActive(true);
            }

            Play(Audio.UiSoundKit.Cue.Error);
        }

        private void HideViolationAlert()
        {
            if (violationAlertPanel != null)
            {
                violationAlertPanel.SetActive(false);
            }
        }

        private void PulseViolationBorder()
        {
            if (violationBorder == null || violationAlertPanel == null || !violationAlertPanel.activeSelf)
            {
                return;
            }

            float t = (Mathf.Sin(Time.time * violationPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;

            Color color = violationBorder.color;
            color.a = Mathf.Lerp(violationPulseMinAlpha, violationPulseMaxAlpha, t);
            violationBorder.color = color;
        }

        /// <summary>
        /// Plays a cue through the assigned director, or the scene's if none was assigned. Silence is
        /// an acceptable outcome — a missing director must never stop the HUD from updating.
        /// </summary>
        private void Play(Audio.UiSoundKit.Cue cue)
        {
            if (sound != null)
            {
                sound.Play(cue);
                return;
            }

            Audio.UiSoundDirector.PlayGlobal(cue);
        }

        private Color SeverityColor(ViolationSeverity severity)
        {
            switch (severity)
            {
                case ViolationSeverity.Warning:
                    return warningSeverityColor;
                case ViolationSeverity.Major:
                    return majorSeverityColor;
                case ViolationSeverity.Critical:
                default:
                    return criticalSeverityColor;
            }
        }

        // -- Row construction --------------------------------------------------------------------

        private void BuildObjectiveRows()
        {
            ClearObjectiveRows();

            if (Session == null || objectiveList == null || objectiveRowPrefab == null)
            {
                return;
            }

            IReadOnlyList<ObjectiveStatus> objectives = Session.Objectives;
            for (int i = 0; i < objectives.Count; i++)
            {
                var row = Instantiate(objectiveRowPrefab, objectiveList);
                row.name = $"ObjectiveRow_{i:00}";
                objectiveRows.Add(row);
            }

            RefreshObjectiveRows();
        }

        private void RefreshObjectiveRows()
        {
            if (Session == null)
            {
                return;
            }

            IReadOnlyList<ObjectiveStatus> objectives = Session.Objectives;

            for (int i = 0; i < objectiveRows.Count && i < objectives.Count; i++)
            {
                // showProgress: true here, unlike the Briefing — an attempt is underway, so the
                // checkbox and current-objective marker are meaningful.
                objectiveRows[i].Bind(i + 1, objectives[i].Info, objectives[i].IsComplete, objectives[i].IsCurrent, true);
            }
        }

        private void BuildToolSlots()
        {
            ClearToolSlots();

            if (Session == null || toolBar == null || toolSlotPrefab == null)
            {
                return;
            }

            IReadOnlyList<ToolSlotInfo> slots = Session.ToolSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = Instantiate(toolSlotPrefab, toolBar);
                slot.name = $"ToolSlot_{i}";
                toolSlots.Add(slot);
            }

            RefreshToolSlots();
        }

        private void RefreshToolSlots()
        {
            if (Session == null)
            {
                return;
            }

            IReadOnlyList<ToolSlotInfo> slots = Session.ToolSlots;

            for (int i = 0; i < toolSlots.Count && i < slots.Count; i++)
            {
                toolSlots[i].Bind(i, slots[i], i == Session.SelectedToolIndex, OnToolSelected);
            }
        }

        private void OnToolSelected(int index)
        {
            if (Session == null)
            {
                return;
            }

            Session.SelectTool(index);
            RefreshToolSlots();
        }

        private void ClearSpawned()
        {
            ClearObjectiveRows();
            ClearToolSlots();
        }

        private void ClearObjectiveRows()
        {
            foreach (var row in objectiveRows)
            {
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            objectiveRows.Clear();
        }

        private void ClearToolSlots()
        {
            foreach (var slot in toolSlots)
            {
                if (slot != null)
                {
                    Destroy(slot.gameObject);
                }
            }

            toolSlots.Clear();
        }

        // -- Subscription ------------------------------------------------------------------------

        private void Subscribe()
        {
            if (isSubscribed || Session == null)
            {
                return;
            }

            Session.OnCircuitStateChanged += RefreshCircuitState;
            Session.OnObjectiveCompleted += HandleObjectiveCompleted;
            Session.OnViolationRaised += HandleViolationRaised;
            Session.OnViolationCleared += HideViolationAlert;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || Session == null)
            {
                return;
            }

            Session.OnCircuitStateChanged -= RefreshCircuitState;
            Session.OnObjectiveCompleted -= HandleObjectiveCompleted;
            Session.OnViolationRaised -= HandleViolationRaised;
            Session.OnViolationCleared -= HideViolationAlert;
            isSubscribed = false;
        }

        private static string FormatTime(float seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return $"{(int)span.TotalMinutes:00}:{span.Seconds:00}";
        }
    }
}
