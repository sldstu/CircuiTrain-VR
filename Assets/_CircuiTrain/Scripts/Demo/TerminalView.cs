using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// The 3D handle for one <see cref="CircuitNode"/> on the training board: a small collider the
    /// learner can drag a wire from or to, plus the node metadata
    /// (<see cref="CircuiTrain.Graph.NodeType"/>, <see cref="TerminalPolarity"/>, load/breaker
    /// ratings) that <see cref="CircuitBoardDemo"/> copies into the <see cref="CircuitGraph"/>
    /// every time the wiring changes.
    ///
    /// <para>
    /// Ids and polarities deliberately mirror the fixtures in
    /// <c>Assets/_CircuiTrain/Tests/CircuitValidationHarness.cs</c> (BUS_L / BUS_N / BUS_G / BRK /
    /// OUT_HOT / OUT_NEU / OUT_GND / LOAD), so a board wired by hand produces exactly the same
    /// graph the harness builds in code.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class TerminalView : MonoBehaviour
    {
        [Header("Circuit identity (mirrors CircuitValidationHarness fixtures)")]
        [SerializeField]
        [Tooltip("Node id used in the CircuitGraph, e.g. OUT_NEU. Must be unique on the board.")]
        private string nodeId;

        [SerializeField]
        private NodeType nodeType = NodeType.Terminal;

        [SerializeField]
        [Tooltip("Conductor this terminal is designed to accept. Drives PEC Rule 2 (reverse polarity).")]
        private TerminalPolarity expectedPolarity = TerminalPolarity.Unspecified;

        [SerializeField]
        [Tooltip("Set on the line busbar: the BFS in CircuitGraph.ValidateCircuit starts here.")]
        private bool isPowerSource;

        [SerializeField]
        [Tooltip("Amps drawn when NodeType is Device. Drives PEC Rule 1 (wire gauge vs load).")]
        private float loadAmps;

        [SerializeField]
        [Tooltip("Trip rating when NodeType is Protection. Drives PEC Rule 5 (breaker sizing).")]
        private float breakerRatingAmps;

        [Header("Presentation")]
        [SerializeField]
        private Renderer bodyRenderer;

        [SerializeField]
        [Tooltip("Where wires land — a little in front of the body so lines float clear of the board.")]
        private Transform wireAttach;

        [SerializeField]
        [Tooltip("What scales while pulsing. Usually the body mesh, so the label underneath stays put.")]
        private Transform pulseTarget;

        [SerializeField]
        [Tooltip("Resting colour, colour-coded by polarity so the board reads from the back of a room.")]
        private Color baseColor = Color.white;

        /// <summary>Colour the terminal pulses to while it is the offending node of a violation.</summary>
        private static readonly Color FaultColor = new Color32(0xE6, 0x39, 0x46, 0xFF);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        private MaterialPropertyBlock propertyBlock;
        private Vector3 restScale;
        private bool faulted;
        private bool hovered;

        public string NodeId => nodeId;
        public NodeType NodeType => nodeType;
        public TerminalPolarity ExpectedPolarity => expectedPolarity;
        public bool IsPowerSource => isPowerSource;
        public float LoadAmps => loadAmps;
        public float BreakerRatingAmps => breakerRatingAmps;

        /// <summary>World point wires attach to.</summary>
        public Vector3 WireAttachPosition => wireAttach != null ? wireAttach.position : transform.position;

        /// <summary>True while this terminal is flagged as the offending node of the current violation.</summary>
        public bool IsFaulted => faulted;

        private void Awake()
        {
            if (pulseTarget == null)
            {
                pulseTarget = transform;
            }

            restScale = pulseTarget.localScale;
            ApplyColor(baseColor);
        }

        private void Update()
        {
            if (!faulted)
            {
                return;
            }

            // Pulse both colour and size: colour alone is easy to miss on a projector.
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
            ApplyColor(Color.Lerp(baseColor, FaultColor, t));
            pulseTarget.localScale = restScale * Mathf.Lerp(1f, 1.3f, t);
        }

        /// <summary>Flags/unflags this terminal as the offending node; while flagged it pulses red.</summary>
        public void SetFaulted(bool value)
        {
            if (faulted == value)
            {
                return;
            }

            faulted = value;
            if (!faulted)
            {
                pulseTarget.localScale = restScale;
                ApplyColor(hovered ? HoverColor() : baseColor);
            }
        }

        /// <summary>Brightens the terminal while the cursor is over it, so drag targets are obvious.</summary>
        public void SetHovered(bool value)
        {
            if (hovered == value)
            {
                return;
            }

            hovered = value;
            if (!faulted)
            {
                ApplyColor(hovered ? HoverColor() : baseColor);
            }
        }

        private Color HoverColor() => Color.Lerp(baseColor, Color.white, 0.5f);

        private void ApplyColor(Color color)
        {
            if (bodyRenderer == null)
            {
                return;
            }

            propertyBlock ??= new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetColor(LegacyColorId, color);
            bodyRenderer.SetPropertyBlock(propertyBlock);
        }

        /// <summary>
        /// Builder-facing setup, called once by <c>CircuitDemoSceneBuilder</c> while the scene is
        /// being authored. Not used at runtime.
        /// </summary>
        public void Configure(
            string id,
            NodeType type,
            TerminalPolarity polarity,
            bool powerSource,
            float deviceLoadAmps,
            float breakerAmps,
            Renderer renderer,
            Transform attach,
            Transform pulse,
            Color color)
        {
            nodeId = id;
            nodeType = type;
            expectedPolarity = polarity;
            isPowerSource = powerSource;
            loadAmps = deviceLoadAmps;
            breakerRatingAmps = breakerAmps;
            bodyRenderer = renderer;
            wireAttach = attach;
            pulseTarget = pulse;
            baseColor = color;
        }
    }
}
