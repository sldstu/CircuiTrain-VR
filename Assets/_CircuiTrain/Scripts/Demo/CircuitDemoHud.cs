using System.Text;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// The screen-space overlay the panel watches: a state pill (SAFE / HAZARD / POWER OFF), a
    /// violation banner carrying the full rule text, a live graph readout that makes the traversal
    /// visible (node count, wire count, BFS reachable count, DFS path count), the current conductor
    /// selection, and a transient toast line for rejected drags.
    ///
    /// <para>Colours are the UIStyleKit values (Success #4CAF50, Danger #E63946, TextMuted #8A8FA3,
    /// Caution #F2C33D, PanelFill #0A1420), inlined so the demo scene has no asset dependency.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class CircuitDemoHud : MonoBehaviour
    {
        /// <summary>UIStyleKit Success — LiveSafe.</summary>
        public static readonly Color SafeColor = new Color32(0x4C, 0xAF, 0x50, 0xFF);

        /// <summary>UIStyleKit Danger — LiveHazardous.</summary>
        public static readonly Color HazardColor = new Color32(0xE6, 0x39, 0x46, 0xFF);

        /// <summary>UIStyleKit TextMuted — PowerOff.</summary>
        public static readonly Color PowerOffColor = new Color32(0x8A, 0x8F, 0xA3, 0xFF);

        /// <summary>UIStyleKit Caution — Major-severity violations.</summary>
        public static readonly Color CautionColor = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        /// <summary>UIStyleKit Ground — ink used on light pills.</summary>
        public static readonly Color InkColor = new Color32(0x05, 0x08, 0x0F, 0xFF);

        /// <summary>UIStyleKit TextPrimary.</summary>
        public static readonly Color TextPrimaryColor = new Color32(0xE8, 0xE8, 0xEC, 0xFF);

        private const float ToastDuration = 2.2f;

        [SerializeField] private Image statePill;
        [SerializeField] private Text stateLabel;
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private Image bannerBackground;
        [SerializeField] private Text bannerText;
        [SerializeField] private Text readoutText;
        [SerializeField] private Text conductorText;
        [SerializeField] private Text toastText;

        private float toastExpiry;

        private void Update()
        {
            if (toastText == null || !toastText.gameObject.activeSelf)
            {
                return;
            }

            if (Time.unscaledTime >= toastExpiry)
            {
                toastText.gameObject.SetActive(false);
            }
        }

        /// <summary>Repaints the whole overlay from one validation pass.</summary>
        public void Present(in ValidationReport report)
        {
            PresentState(report.State);
            PresentViolations(report);
            PresentReadout(report);
        }

        private void PresentState(CircuitState state)
        {
            Color fill;
            Color ink;
            string label;

            switch (state)
            {
                case CircuitState.LiveSafe:
                    fill = SafeColor;
                    ink = InkColor;
                    label = "SAFE";
                    break;
                case CircuitState.LiveHazardous:
                    fill = HazardColor;
                    ink = Color.white;
                    label = "HAZARD";
                    break;
                default:
                    fill = PowerOffColor;
                    ink = InkColor;
                    label = "POWER OFF";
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
        }

        private void PresentViolations(in ValidationReport report)
        {
            var text = new StringBuilder();
            Color accent = HazardColor;

            if (report.Violations != null && report.Violations.Count > 0)
            {
                bool onlyMajorOrLower = true;
                foreach (var violation in report.Violations)
                {
                    if (violation.Severity == ViolationSeverity.Critical)
                    {
                        onlyMajorOrLower = false;
                    }

                    if (text.Length > 0)
                    {
                        text.Append('\n');
                    }

                    text.Append(FormatViolation(violation));
                }

                if (onlyMajorOrLower)
                {
                    accent = CautionColor;
                }
            }
            else if (report.HasTopologyFault)
            {
                text.Append("TOPOLOGY  ")
                    .Append(report.ViolationDescriptor.Replace("Topology:", string.Empty))
                    .Append("  —  ")
                    .Append(report.TopologyMessage);
            }

            bool hasContent = text.Length > 0;
            if (bannerRoot != null)
            {
                bannerRoot.SetActive(hasContent);
            }

            if (bannerText != null)
            {
                bannerText.text = text.ToString();
                bannerText.color = accent;
            }

            if (bannerBackground != null)
            {
                // Tint the banner edge with the same accent so severity reads at a glance.
                bannerBackground.color = new Color(accent.r * 0.18f, accent.g * 0.14f, accent.b * 0.16f, 0.94f);
            }
        }

        /// <summary>
        /// Renders one violation as the full rule text, e.g.
        /// "PEC-02 Reverse Polarity — Terminal OUT_NEU expects Neutral but is wired with a Phase conductor".
        /// </summary>
        private static string FormatViolation(PECViolation violation)
        {
            var line = new StringBuilder();
            line.Append("PEC-").Append(violation.RuleNumber.ToString("00")).Append(' ');
            line.Append(Humanize(violation.ViolationType.ToString()));

            if (violation.Severity != ViolationSeverity.Critical)
            {
                line.Append(" (").Append(violation.Severity).Append(')');
            }

            if (!string.IsNullOrEmpty(violation.Details))
            {
                line.Append("  —  ").Append(violation.Details);
            }

            return line.ToString();
        }

        /// <summary>"ReversePolarity" -> "Reverse Polarity".</summary>
        private static string Humanize(string pascalCase)
        {
            var text = new StringBuilder(pascalCase.Length + 4);
            for (int i = 0; i < pascalCase.Length; i++)
            {
                if (i > 0 && char.IsUpper(pascalCase[i]))
                {
                    text.Append(' ');
                }

                text.Append(pascalCase[i]);
            }

            return text.ToString();
        }

        private void PresentReadout(in ValidationReport report)
        {
            if (readoutText == null)
            {
                return;
            }

            var text = new StringBuilder();
            text.Append("GRAPH\n");
            text.Append("nodes            ").Append(report.NodeCount).Append('\n');
            text.Append("wires            ").Append(report.WireCount).Append('\n');
            text.Append("BFS reachable    ").Append(report.ReachableCount).Append('\n');
            text.Append("DFS paths to N   ").Append(report.PathCount);
            readoutText.text = text.ToString();
        }

        /// <summary>Updates the conductor-type selector line (keys 1 / 2 / 3).</summary>
        public void SetConductor(ConductorType conductor)
        {
            if (conductorText == null)
            {
                return;
            }

            var text = new StringBuilder();
            text.Append("CONDUCTOR   ");
            text.Append(Option("1", "PHASE", CircuitBoardDemo.PhaseColor, conductor == ConductorType.Phase));
            text.Append("   ");
            text.Append(Option("2", "NEUTRAL", CircuitBoardDemo.NeutralColor, conductor == ConductorType.Neutral));
            text.Append("   ");
            text.Append(Option("3", "GROUND", CircuitBoardDemo.GroundColor, conductor == ConductorType.Ground));
            conductorText.text = text.ToString();
        }

        private static string Option(string key, string label, Color color, bool selected)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);
            return selected
                ? $"<color=#{hex}><b>[{key}] {label}</b></color>"
                : $"<color=#5A5F73>{key} {label}</color>";
        }

        /// <summary>Shows a short transient message (rejected drag, board reset, ...).</summary>
        public void Toast(string message)
        {
            if (toastText == null)
            {
                return;
            }

            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastExpiry = Time.unscaledTime + ToastDuration;
        }

        /// <summary>
        /// Builder-facing setup, called once by <c>CircuitDemoSceneBuilder</c> while the scene is
        /// being authored. Not used at runtime.
        /// </summary>
        public void Configure(
            Image pill,
            Text pillLabel,
            GameObject banner,
            Image bannerFill,
            Text bannerBody,
            Text readout,
            Text conductor,
            Text toast)
        {
            statePill = pill;
            stateLabel = pillLabel;
            bannerRoot = banner;
            bannerBackground = bannerFill;
            bannerText = bannerBody;
            readoutText = readout;
            conductorText = conductor;
            toastText = toast;
        }
    }
}
