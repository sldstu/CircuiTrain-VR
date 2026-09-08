using CircuiTrain.Graph;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// The input layer of the demo, and the only part that changes when this moves to VR: press on
    /// a terminal collider to start a wire, drag it across the board plane, release on a second
    /// terminal to commit, release anywhere else to cancel, and click an existing wire to delete
    /// it. Keys 1 / 2 / 3 pick the conductor type; R clears the board.
    ///
    /// <para>
    /// Reads the Input System directly (<see cref="Mouse"/> / <see cref="Keyboard"/>) because the
    /// project runs with the new input backend only. Swapping to XR controllers means replacing
    /// <see cref="TryPick"/> and the button reads with a controller ray and trigger — everything
    /// below the <see cref="CircuitBoardDemo"/> API is untouched.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class WireDragController : MonoBehaviour
    {
        [SerializeField] private CircuitBoardDemo board;

        [SerializeField]
        [Tooltip("Defines the plane the dragged wire end follows: the board face, normal -Z.")]
        private Transform boardPlane;

        [SerializeField] private LineRenderer previewLine;

        [SerializeField]
        [Tooltip("Marker drawn at the loose end of the wire being dragged.")]
        private Transform previewTip;

        [SerializeField] private CircuitDemoHud hud;

        [SerializeField] private float maxPickDistance = 100f;

        private Camera cam;
        private ConductorType conductor = ConductorType.Phase;

        private TerminalView dragOrigin;
        private TerminalView hoveredTerminal;
        private WireView hoveredWire;
        private WireView pressedWire;

        /// <summary>The conductor type new wires are drawn with.</summary>
        public ConductorType CurrentConductor => conductor;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            SetPreviewActive(false);
            if (hud != null)
            {
                hud.SetConductor(conductor);
            }
        }

        private void Update()
        {
            ReadKeyboard();
            ReadMouse();
        }

        private void ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                SetConductor(ConductorType.Phase);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                SetConductor(ConductorType.Neutral);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                SetConductor(ConductorType.Ground);
            }

            if (keyboard.rKey.wasPressedThisFrame && board != null)
            {
                CancelDrag();
                board.ResetBoard();
                board.Toast("Board reset.");
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelDrag();
            }
        }

        private void SetConductor(ConductorType value)
        {
            conductor = value;
            if (hud != null)
            {
                hud.SetConductor(conductor);
            }

            if (previewLine != null)
            {
                Color color = CircuitBoardDemo.ColorFor(conductor);
                previewLine.startColor = color;
                previewLine.endColor = color;
            }
        }

        private void ReadMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null || board == null)
            {
                return;
            }

            Vector2 screenPosition = mouse.position.ReadValue();
            TryPick(screenPosition, out TerminalView terminal, out WireView wire);

            // While dragging, wires stop being hover targets — only the terminal under the cursor matters.
            UpdateHover(terminal, dragOrigin == null ? wire : null);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (terminal != null)
                {
                    BeginDrag(terminal);
                }
                else if (wire != null)
                {
                    pressedWire = wire;
                }
            }

            if (dragOrigin != null)
            {
                UpdatePreview(screenPosition, terminal);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (dragOrigin != null)
                {
                    CommitDrag(terminal);
                }
                else if (pressedWire != null && pressedWire == wire)
                {
                    board.RemoveWire(pressedWire);
                    hoveredWire = null;
                }

                pressedWire = null;
            }
        }

        /// <summary>
        /// Raycasts the cursor into the board. Terminals win over wires whenever both are hit, so a
        /// wire lying across a screw never blocks starting a new run from it.
        /// </summary>
        private void TryPick(Vector2 screenPosition, out TerminalView terminal, out WireView wire)
        {
            terminal = null;
            wire = null;

            var ray = cam.ScreenPointToRay(screenPosition);
            var hits = Physics.RaycastAll(ray, maxPickDistance);
            float terminalDistance = float.MaxValue;
            float wireDistance = float.MaxValue;

            foreach (var hit in hits)
            {
                var hitTerminal = hit.collider.GetComponentInParent<TerminalView>();
                if (hitTerminal != null)
                {
                    if (hit.distance < terminalDistance)
                    {
                        terminalDistance = hit.distance;
                        terminal = hitTerminal;
                    }

                    continue;
                }

                var hitWire = hit.collider.GetComponentInParent<WireView>();
                if (hitWire != null && hit.distance < wireDistance)
                {
                    wireDistance = hit.distance;
                    wire = hitWire;
                }
            }

            if (terminal != null)
            {
                wire = null;
            }
        }

        private void UpdateHover(TerminalView terminal, WireView wire)
        {
            if (hoveredTerminal != terminal)
            {
                if (hoveredTerminal != null)
                {
                    hoveredTerminal.SetHovered(false);
                }

                hoveredTerminal = terminal;
                if (hoveredTerminal != null)
                {
                    hoveredTerminal.SetHovered(true);
                }
            }

            if (hoveredWire != wire)
            {
                if (hoveredWire != null)
                {
                    hoveredWire.SetHovered(false);
                }

                hoveredWire = wire;
                if (hoveredWire != null)
                {
                    hoveredWire.SetHovered(true);
                }
            }
        }

        private void BeginDrag(TerminalView terminal)
        {
            dragOrigin = terminal;
            terminal.SetHovered(true);
            SetPreviewActive(true);
        }

        private void UpdatePreview(Vector2 screenPosition, TerminalView candidate)
        {
            if (previewLine == null)
            {
                return;
            }

            Vector3 start = dragOrigin.WireAttachPosition;
            Vector3 end = candidate != null && candidate != dragOrigin
                ? candidate.WireAttachPosition
                : PointOnBoardPlane(screenPosition);

            previewLine.positionCount = 2;
            previewLine.SetPosition(0, start);
            previewLine.SetPosition(1, end);

            if (previewTip != null)
            {
                previewTip.position = end;
            }
        }

        /// <summary>Projects the cursor onto the board face, so a dragged wire end stays in the wiring plane.</summary>
        private Vector3 PointOnBoardPlane(Vector2 screenPosition)
        {
            Vector3 origin = boardPlane != null ? boardPlane.position : Vector3.zero;
            Vector3 normal = boardPlane != null ? -boardPlane.forward : Vector3.back;

            var plane = new Plane(normal, origin);
            var ray = cam.ScreenPointToRay(screenPosition);
            return plane.Raycast(ray, out float distance)
                ? ray.GetPoint(distance)
                : ray.GetPoint(10f);
        }

        private void CommitDrag(TerminalView target)
        {
            var origin = dragOrigin;
            CancelDrag();

            if (target == null || origin == null)
            {
                return;
            }

            board.TryAddWire(origin, target, conductor);
        }

        private void CancelDrag()
        {
            if (dragOrigin != null)
            {
                // Leave it lit if the cursor is still on it, so the highlight does not flicker.
                dragOrigin.SetHovered(hoveredTerminal == dragOrigin);
                dragOrigin = null;
            }

            SetPreviewActive(false);
        }

        private void SetPreviewActive(bool value)
        {
            if (previewLine != null)
            {
                previewLine.gameObject.SetActive(value);
            }

            if (previewTip != null)
            {
                previewTip.gameObject.SetActive(value);
            }
        }

        /// <summary>
        /// Builder-facing setup, called once by <c>CircuitDemoSceneBuilder</c> while the scene is
        /// being authored. Not used at runtime.
        /// </summary>
        public void Configure(
            CircuitBoardDemo demoBoard,
            Transform plane,
            LineRenderer preview,
            Transform tip,
            CircuitDemoHud demoHud)
        {
            board = demoBoard;
            boardPlane = plane;
            previewLine = preview;
            previewTip = tip;
            hud = demoHud;
        }
    }
}
