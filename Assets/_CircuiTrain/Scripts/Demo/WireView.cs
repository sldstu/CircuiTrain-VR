using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// One drawn conductor between two <see cref="TerminalView"/>s: a bowed
    /// <see cref="LineRenderer"/> coloured by <see cref="ConductorType"/> (Phase red, Neutral
    /// white, Ground green) plus a box collider so the wire can be clicked to delete it. Purely
    /// presentational — the authoritative topology lives in the <see cref="CircuitGraph"/> that
    /// <see cref="CircuitBoardDemo"/> rebuilds from the current wire list.
    /// </summary>
    [DisallowMultipleComponent]
    public class WireView : MonoBehaviour
    {
        private const int SegmentCount = 14;

        [SerializeField] private TerminalView terminalA;
        [SerializeField] private TerminalView terminalB;
        [SerializeField] private ConductorType conductor;
        [SerializeField] private LineRenderer line;
        [SerializeField] private BoxCollider pickCollider;

        private Color baseColor;
        private bool hovered;

        public TerminalView TerminalA => terminalA;
        public TerminalView TerminalB => terminalB;
        public ConductorType Conductor => conductor;

        /// <summary>True if this wire joins the given pair of terminals, in either order.</summary>
        public bool Connects(TerminalView a, TerminalView b)
        {
            return (terminalA == a && terminalB == b) || (terminalA == b && terminalB == a);
        }

        /// <summary>True if this wire lands on the given terminal.</summary>
        public bool Touches(TerminalView terminal) => terminalA == terminal || terminalB == terminal;

        /// <summary>Brightens the wire while the cursor is over it, signalling "click to delete".</summary>
        public void SetHovered(bool value)
        {
            if (hovered == value || line == null)
            {
                return;
            }

            hovered = value;
            Color color = hovered ? Color.Lerp(baseColor, Color.white, 0.55f) : baseColor;
            line.startColor = color;
            line.endColor = color;
        }

        /// <summary>
        /// Spawns a wire between two terminals. <paramref name="bowDepth"/> pushes the middle of
        /// the run toward the viewer so overlapping conductors stay separable in 3D.
        /// </summary>
        public static WireView Create(
            Transform parent,
            TerminalView a,
            TerminalView b,
            ConductorType conductorType,
            Material material,
            Color color,
            float width,
            float bowDepth)
        {
            var go = new GameObject($"Wire_{a.NodeId}_{b.NodeId}_{conductorType}");
            go.transform.SetParent(parent, false);

            var view = go.AddComponent<WireView>();
            view.terminalA = a;
            view.terminalB = b;
            view.conductor = conductorType;
            view.baseColor = color;

            var renderer = go.AddComponent<LineRenderer>();
            renderer.useWorldSpace = true;
            renderer.alignment = LineAlignment.View;
            renderer.numCapVertices = 4;
            renderer.numCornerVertices = 4;
            renderer.widthMultiplier = width;
            renderer.sharedMaterial = material;
            renderer.startColor = color;
            renderer.endColor = color;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            view.line = renderer;

            var collider = go.AddComponent<BoxCollider>();
            view.pickCollider = collider;

            view.Redraw(bowDepth);
            return view;
        }

        /// <summary>Rebuilds the curve and the pick collider from the current terminal positions.</summary>
        public void Redraw(float bowDepth)
        {
            if (line == null || terminalA == null || terminalB == null)
            {
                return;
            }

            Vector3 start = terminalA.WireAttachPosition;
            Vector3 end = terminalB.WireAttachPosition;

            // Quadratic bezier bowed toward the viewer (-Z is the front of the board).
            Vector3 control = (start + end) * 0.5f + Vector3.back * bowDepth;

            line.positionCount = SegmentCount + 1;
            for (int i = 0; i <= SegmentCount; i++)
            {
                float t = i / (float)SegmentCount;
                float inverse = 1f - t;
                Vector3 point = inverse * inverse * start + 2f * inverse * t * control + t * t * end;
                line.SetPosition(i, point);
            }

            if (pickCollider != null)
            {
                Vector3 delta = end - start;
                float length = delta.magnitude;
                transform.position = (start + end) * 0.5f + Vector3.back * bowDepth * 0.5f;
                transform.rotation = length > 0.0001f
                    ? Quaternion.LookRotation(delta, Vector3.up)
                    : Quaternion.identity;

                pickCollider.center = Vector3.zero;
                pickCollider.size = new Vector3(0.14f, 0.14f, Mathf.Max(length * 0.9f, 0.05f));
            }
        }
    }
}
