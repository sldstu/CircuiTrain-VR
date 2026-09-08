using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>What kind of thing the learner is clicking on.</summary>
    public enum TargetKind
    {
        /// <summary>A terminal screw on the device.</summary>
        Screw,
        /// <summary>A conductor the learner can strip, test, pick up and land on a screw.</summary>
        Conductor,
        /// <summary>A tool on the pegboard.</summary>
        Tool,
        /// <summary>The breaker handle in the distribution box.</summary>
        Breaker,
        /// <summary>The switch rocker.</summary>
        Rocker,
        /// <summary>The light fixture — also where the neutral is spliced.</summary>
        Lamp,
        /// <summary>Not clickable: a fixed part of the installation that exists only as a circuit node.</summary>
        Hidden
    }

    /// <summary>Which tool the learner currently has in hand.</summary>
    public enum ToolKind
    {
        Hands,
        Multimeter,
        WireCutter,

        /// <summary>The flat-head driver, the one that fits a terminal screw.</summary>
        Screwdriver,

        /// <summary>On the belt, but wrong for a terminal screw - a learner has to choose.</summary>
        PhillipsScrewdriver,

        /// <summary>On the belt for realism; nothing in this mission needs them.</summary>
        Pliers
    }

    /// <summary>
    /// One thing in the garage the learner can click, plus — where it is also part of the
    /// electrical installation — the circuit-node metadata
    /// (<see cref="CircuiTrain.Graph.NodeType"/>, <see cref="TerminalPolarity"/>, load and breaker
    /// ratings) that <see cref="MissionCircuit"/> copies into the <see cref="CircuitGraph"/>.
    ///
    /// <para>
    /// The node ids follow <c>Assets/_CircuiTrain/Tests/CircuitValidationHarness.cs</c> exactly
    /// (BUS_L / BUS_N / BUS_G / BRK / SW_IN / SW_OUT / OUT_NEU / FIX_GND / ENCL / LAMP), so the
    /// garage builds the same graph the harness builds in code for its switched-lighting cases.
    /// The learner never sees any of them — <see cref="DisplayName"/> is what reaches the screen.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionTarget : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField]
        [Tooltip("Internal id used by the mission script, e.g. SCREW_LINE. Never shown to the learner.")]
        private string id;

        [SerializeField]
        [Tooltip("What the learner is told this is, e.g. \"the brass LINE screw\".")]
        private string displayName;

        [SerializeField] private TargetKind kind = TargetKind.Screw;

        [SerializeField]
        [Tooltip("Which tool this is, when Kind is Tool.")]
        private ToolKind toolKind = ToolKind.Hands;

        [Header("Circuit node (blank when this is not part of the installation)")]
        [SerializeField] private string nodeId;
        [SerializeField] private NodeType nodeType = NodeType.Terminal;
        [SerializeField] private TerminalPolarity expectedPolarity = TerminalPolarity.Unspecified;
        [SerializeField] private bool isPowerSource;
        [SerializeField] private float loadAmps;
        [SerializeField] private float breakerRatingAmps;

        [Header("Presentation")]
        [SerializeField] private Transform attach;
        [SerializeField] private Transform guideFrame;
        [SerializeField] private Renderer[] tintRenderers;
        [SerializeField] private Color baseColor = Color.white;

        private static readonly Color GuideColor = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color AlarmColor = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        private MaterialPropertyBlock block;
        private Vector3 guideRestScale = Vector3.one;
        private bool guiding;
        private bool alarming;
        private bool hovered;
        private float alarmUntil;

        public string Id => id;
        public string DisplayName => displayName;
        public TargetKind Kind => kind;
        public ToolKind ToolKind => toolKind;
        public string NodeId => nodeId;
        public NodeType NodeType => nodeType;
        public TerminalPolarity ExpectedPolarity => expectedPolarity;
        public bool IsPowerSource => isPowerSource;
        public float LoadAmps => loadAmps;
        public float BreakerRatingAmps => breakerRatingAmps;

        /// <summary>True when this object also exists as a node in the circuit graph.</summary>
        public bool IsCircuitNode => !string.IsNullOrEmpty(nodeId);

        /// <summary>Where a conductor lands on this target.</summary>
        public Vector3 AttachPosition => attach != null ? attach.position : transform.position;

        private void Awake()
        {
            if (guideFrame != null)
            {
                guideRestScale = guideFrame.localScale;
                guideFrame.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (alarming && Time.time >= alarmUntil)
            {
                SetAlarm(false);
            }

            if (guideFrame == null || !guideFrame.gameObject.activeSelf)
            {
                return;
            }

            // Slow breathe for guidance, fast strobe for a mistake — different rhythms so the
            // learner can tell "look here" apart from "you just did something wrong".
            float speed = alarming ? 12f : 3.2f;
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * speed);
            guideFrame.localScale = guideRestScale * Mathf.Lerp(1f, alarming ? 1.22f : 1.10f, t);
            ApplyGuideColor(Color.Lerp(alarming ? AlarmColor * 0.45f : GuideColor * 0.35f, alarming ? AlarmColor : GuideColor, t));
        }

        /// <summary>Softly frames this target as the thing the learner should click next.</summary>
        public void SetGuide(bool value)
        {
            if (guiding == value)
            {
                return;
            }

            guiding = value;
            RefreshFrame();
        }

        /// <summary>Strobes this target red for a moment after a mistake.</summary>
        public void SetAlarm(bool value, float seconds = 2.5f)
        {
            alarming = value;
            if (value)
            {
                alarmUntil = Time.time + seconds;
            }

            RefreshFrame();
        }

        /// <summary>Brightens the target under the cursor.</summary>
        public void SetHovered(bool value)
        {
            if (hovered == value)
            {
                return;
            }

            hovered = value;
            ApplyTint(hovered ? Color.Lerp(baseColor, Color.white, 0.45f) : baseColor);
        }

        private void RefreshFrame()
        {
            if (guideFrame == null)
            {
                return;
            }

            bool show = guiding || alarming;
            guideFrame.gameObject.SetActive(show);
            if (!show)
            {
                guideFrame.localScale = guideRestScale;
            }
        }

        private void ApplyGuideColor(Color color)
        {
            foreach (var renderer in guideFrame.GetComponentsInChildren<Renderer>())
            {
                block ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                block.SetColor(LegacyColorId, color);
                renderer.SetPropertyBlock(block);
            }
        }

        private void ApplyTint(Color color)
        {
            if (tintRenderers == null)
            {
                return;
            }

            foreach (var renderer in tintRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                block ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                block.SetColor(LegacyColorId, color);
                renderer.SetPropertyBlock(block);
            }
        }

        /// <summary>
        /// Builder-facing setup, called once by <c>TutorialSceneBuilder</c> while the scene is being
        /// authored. Not used at runtime.
        /// </summary>
        public void Configure(
            string targetId,
            string label,
            TargetKind targetKind,
            ToolKind tool,
            Transform attachPoint,
            Transform frame,
            IEnumerable<Renderer> renderers,
            Color color)
        {
            id = targetId;
            displayName = label;
            kind = targetKind;
            toolKind = tool;
            attach = attachPoint;
            guideFrame = frame;
            baseColor = color;
            tintRenderers = renderers != null ? new List<Renderer>(renderers).ToArray() : new Renderer[0];
        }

        /// <summary>Builder-facing: declares this target as a circuit node. Not used at runtime.</summary>
        public void ConfigureNode(
            string node,
            NodeType type,
            TerminalPolarity polarity,
            bool powerSource = false,
            float deviceLoadAmps = 0f,
            float breakerAmps = 0f)
        {
            nodeId = node;
            nodeType = type;
            expectedPolarity = polarity;
            isPowerSource = powerSource;
            loadAmps = deviceLoadAmps;
            breakerRatingAmps = breakerAmps;
        }
    }
}
