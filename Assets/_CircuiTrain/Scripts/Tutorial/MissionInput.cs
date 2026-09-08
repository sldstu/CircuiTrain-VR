using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Every key in the mission, in one place, and the only part that changes when this moves to
    /// VR: a ray from the middle of the view finds whatever the learner is looking at, and the
    /// keyboard does the rest.
    ///
    /// <para>
    /// The order matters. Cards are read first and swallow their keys, so ENTER can never resolve a
    /// card and also act on the world in the same frame, and E / F stay inert while anything modal
    /// is up. Only then do the global toggles and the world actions get a look.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionInput : MonoBehaviour
    {
        [SerializeField] private TutorialMission mission;
        [SerializeField] private TutorialHud hud;
        [SerializeField] private PlayerController player;
        [SerializeField] private ToolBelt belt;
        [SerializeField] private ExplainMode explain;

        [SerializeField]
        [Tooltip("How far the learner can reach. Beyond this a target is named but cannot be worked on.")]
        private float reach = 2.5f;

        [SerializeField]
        [Tooltip("How far away a conductor can still be traced by looking at it.")]
        private float traceRange = 12f;

        private Camera cam;
        private MissionTarget hovered;
        private MissionTarget lookTarget;
        private MissionWire lookWire;
        private MissionWire hoverTraced;
        private MissionWire pinnedWire;
        private bool inReach;
        private bool lastCursorLocked = true;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
            {
                cam = Camera.main;
            }
        }

        private void Start()
        {
            if (hud != null && player != null)
            {
                hud.SetCursorMode(player.CursorLocked);
                lastCursorLocked = player.CursorLocked;
            }
        }

        private void Update()
        {
            Look();

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (!ReadCursorAndCards(keyboard))
                {
                    ReadToggles(keyboard);
                    ReadWorldKeys(keyboard);
                }
            }

            ReadMouse();
            PaintKeyHints();

            if (hud != null && player != null && player.CursorLocked != lastCursorLocked)
            {
                lastCursorLocked = player.CursorLocked;
                hud.SetCursorMode(lastCursorLocked);
            }
        }

        // -- Cursor and cards ---------------------------------------------------------------------

        /// <summary>Returns true when a card swallowed this frame's input.</summary>
        private bool ReadCursorAndCards(Keyboard keyboard)
        {
            if (keyboard.tabKey.wasPressedThisFrame && player != null)
            {
                player.SetCursorLocked(!player.CursorLocked);
            }

            if (keyboard.f2Key.wasPressedThisFrame && hud != null)
            {
                hud.ToggleControls();
                return true;
            }

            if (hud == null || !hud.HasOpenCard)
            {
                return false;
            }

            // Explain Mode is a research view, not a card, and the panel may want it at any time.
            if (keyboard.f1Key.wasPressedThisFrame && explain != null)
            {
                explain.Toggle();
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                hud.ResolveTopCard();
            }
            else if (keyboard.yKey.wasPressedThisFrame)
            {
                hud.ToggleWhyFromKey();
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                hud.AnswerWrapFromKey(true);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                hud.AnswerWrapFromKey(false);
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                hud.CloseTopCard();
            }

            return true;
        }

        private void ReadToggles(Keyboard keyboard)
        {
            // ESC only frees the cursor once nothing modal is left to close.
            if (keyboard.escapeKey.wasPressedThisFrame && player != null)
            {
                player.SetCursorLocked(false);
            }

            if (explain != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame)
                {
                    explain.Toggle();
                }

                if (keyboard.f3Key.wasPressedThisFrame)
                {
                    explain.ToggleSlowMode();
                }

                // With no card open, SPACE replays the last validation as a traversal.
                if (keyboard.spaceKey.wasPressedThisFrame && explain.IsOn)
                {
                    explain.Replay();
                }
            }

            if (hud != null)
            {

                if (keyboard.gKey.wasPressedThisFrame)
                {
                    hud.ToggleLegend();
                }

                if (keyboard.mKey.wasPressedThisFrame)
                {
                    hud.ToggleObjectivePanel();
                }

                if (keyboard.hKey.wasPressedThisFrame)
                {
                    hud.RepeatObjective();
                }
            }

            if (keyboard.rKey.wasPressedThisFrame && mission != null)
            {
                mission.ResetMission();
            }
        }

        private void ReadWorldKeys(Keyboard keyboard)
        {
            if (mission == null)
            {
                return;
            }

            if (keyboard.qKey.wasPressedThisFrame && belt != null)
            {
                belt.Select(-1);
            }

            if (keyboard.tKey.wasPressedThisFrame)
            {
                TogglePin(lookWire != null ? lookWire : WireOf(lookTarget));
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (inReach && lookTarget != null && lookTarget.Kind == TargetKind.Breaker)
                {
                    mission.HandleClick(lookTarget);
                }
                else
                {
                    mission.SendHint("Stand at the distribution box and look at the breaker to use B.");
                }
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                Interact();
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                if (mission.CurrentTool == ToolKind.Hands)
                {
                    // F is the tool key. With empty hands there is nothing for it to do.
                    return;
                }

                Interact();
            }
        }

        /// <summary>Whatever the crosshair is currently on, or null.</summary>
        public MissionTarget LookTarget => lookTarget;

        /// <summary>True when <see cref="LookTarget"/> is close enough to work on.</summary>
        public bool TargetInReach => inReach;

        /// <summary>
        /// What E does, and what F does with a tool in hand. Public so a rehearsal script can drive
        /// the exact path the keys take rather than a parallel one.
        /// </summary>
        public bool Interact()
        {
            if (!inReach || lookTarget == null || mission == null)
            {
                return false;
            }

            mission.HandleClick(lookTarget);
            return true;
        }

        private void ReadMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            // With the cursor free the mouse belongs to the UI; with a card up nothing in the
            // world is live. Otherwise a click is just another way to say E.
            if (player == null || !player.CursorLocked || (hud != null && hud.HasOpenCard))
            {
                return;
            }

            Interact();
        }

        // -- Looking ------------------------------------------------------------------------------

        private void Look()
        {
            if (cam == null || mission == null)
            {
                return;
            }

            MissionTarget target = null;
            MissionWire wire = null;
            float distance = float.MaxValue;

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            var hits = Physics.RaycastAll(ray, traceRange);
            float bestTarget = float.MaxValue;
            float bestWire = float.MaxValue;

            // A landed conductor sits on the screw it is landed on, so the two overlap. Track them
            // separately and let the tool in hand decide which one was meant.
            MissionTarget nearestScrew = null;
            float nearestScrewDistance = float.MaxValue;
            MissionTarget nearestConductor = null;
            float nearestConductorDistance = float.MaxValue;

            foreach (var hit in hits)
            {
                var candidate = hit.collider.GetComponentInParent<MissionTarget>();
                if (candidate != null && candidate.Kind != TargetKind.Hidden)
                {
                    if (hit.distance < bestTarget)
                    {
                        bestTarget = hit.distance;
                        target = candidate;
                    }

                    if (candidate.Kind == TargetKind.Screw && hit.distance < nearestScrewDistance)
                    {
                        nearestScrewDistance = hit.distance;
                        nearestScrew = candidate;
                    }
                    else if (candidate.Kind == TargetKind.Conductor && hit.distance < nearestConductorDistance)
                    {
                        nearestConductorDistance = hit.distance;
                        nearestConductor = candidate;
                    }

                    continue;
                }

                var segment = hit.collider.GetComponentInParent<MissionWireSegment>();
                if (segment != null && segment.Wire != null && hit.distance < bestWire)
                {
                    bestWire = hit.distance;
                    wire = segment.Wire;
                }
            }

            // With a tool out you mean the terminal; bare-handed you mean the wire on it.
            if (nearestScrew != null && nearestConductor != null &&
                Mathf.Abs(nearestScrewDistance - nearestConductorDistance) < 0.45f)
            {
                bool wantScrew = mission.CurrentTool != ToolKind.Hands;
                target = wantScrew ? nearestScrew : nearestConductor;
                bestTarget = wantScrew ? nearestScrewDistance : nearestConductorDistance;
            }

            // A workable part always wins once it is within arm's reach — otherwise the last
            // length of cable, which necessarily overlaps its own free end, would shadow the very
            // thing the learner is trying to pick up.
            if (target != null && (bestTarget <= reach || bestTarget <= bestWire))
            {
                distance = bestTarget;
                wire = null;
            }
            else if (wire != null)
            {
                target = null;
                distance = bestWire;
            }

            inReach = target != null && distance <= reach;
            lookTarget = target;
            SetHovered(inReach ? target : null);

            // Looking at a conductor — at its end or anywhere along it — traces the whole run.
            if (target != null && target.Kind == TargetKind.Conductor)
            {
                wire = WireOf(target);
            }

            lookWire = wire;
            ApplyTrace(wire);

            if (hud == null)
            {
                return;
            }

            if (target != null)
            {
                hud.SetLookTarget(target.DisplayName, inReach);
            }
            else if (wire != null)
            {
                hud.SetLookTarget(wire.DisplayName + " — following the run", false);
            }
            else
            {
                hud.SetLookTarget(null, false);
            }
        }

        private static MissionWire WireOf(MissionTarget target)
        {
            return target == null ? null : target.GetComponentInParent<MissionWire>();
        }

        private void SetHovered(MissionTarget target)
        {
            if (hovered == target)
            {
                return;
            }

            if (hovered != null)
            {
                hovered.SetHovered(false);
            }

            hovered = target;

            if (hovered != null)
            {
                hovered.SetHovered(true);
                if (AudioDirector.Instance != null)
                {
                    AudioDirector.Instance.PlayUi("sfx_ui_hover", 0.45f);
                }
            }
        }

        private void ApplyTrace(MissionWire wire)
        {
            if (hoverTraced != null && hoverTraced != wire && hoverTraced != pinnedWire)
            {
                hoverTraced.SetTraced(false);
            }

            hoverTraced = wire;

            if (hoverTraced != null)
            {
                hoverTraced.SetTraced(true);
            }

            if (pinnedWire != null)
            {
                pinnedWire.SetTraced(true);
            }
        }

        /// <summary>
        /// T. Pins a conductor so the whole run keeps pulsing while the learner walks along it —
        /// following a cable across a house is the point, and it cannot need a steady head.
        /// </summary>
        private void TogglePin(MissionWire wire)
        {
            if (pinnedWire != null && (wire == null || wire == pinnedWire))
            {
                if (pinnedWire != hoverTraced)
                {
                    pinnedWire.SetTraced(false);
                }

                if (hud != null)
                {
                    hud.SetKeyHints(string.Empty);
                }

                mission?.SendHint("Stopped following that wire.");
                pinnedWire = null;
                return;
            }

            if (wire == null)
            {
                mission?.SendHint("Look at a wire first, then press T to follow it.");
                return;
            }

            if (pinnedWire != null && pinnedWire != hoverTraced)
            {
                pinnedWire.SetTraced(false);
            }

            pinnedWire = wire;
            pinnedWire.SetTraced(true);
            mission?.SendHint("Following " + wire.DisplayName + " — press T again to stop.");
        }

        // -- The context strip along the bottom -----------------------------------------------------

        private void PaintKeyHints()
        {
            if (hud == null || mission == null)
            {
                return;
            }

            if (hud.HasOpenCard)
            {
                switch (hud.TopCard)
                {
                    case TutorialHud.CardCoaching:
                        hud.SetKeyHints("Enter  Got it      Y  Why?      Esc  Close");
                        return;
                    case TutorialHud.CardWrap:
                        hud.SetKeyHints("Left Arrow  Clockwise      Right Arrow  Counter-clockwise      Esc  Cancel");
                        return;
                    default:
                        hud.SetKeyHints("Enter  Close      F2  Close");
                        return;
                }
            }

            var hints = new StringBuilder();
            if (inReach && lookTarget != null)
            {
                string toolAction = DescribeToolAction(lookTarget);
                if (toolAction != null)
                {
                    hints.Append("F  ").Append(toolAction).Append("      ");
                }

                string handAction = DescribeHandAction(lookTarget);
                if (handAction != null)
                {
                    hints.Append("E  ").Append(handAction).Append("      ");
                }

                if (lookTarget.Kind == TargetKind.Breaker)
                {
                    hints.Append("B  Breaker      ");
                }

                if (lookTarget.Kind == TargetKind.Conductor)
                {
                    hints.Append("T  Follow this wire      ");
                }
            }
            else if (lookWire != null)
            {
                hints.Append("T  Follow this wire      ");
            }

            if (hints.Length == 0)
            {
                hints.Append("WASD  Move      TAB  Cursor      M  Objective      ");
            }

            hints.Append("F2  Controls");
            hud.SetKeyHints(hints.ToString());
        }

        /// <summary>What F would do with the tool currently in hand, or null.</summary>
        private string DescribeToolAction(MissionTarget target)
        {
            switch (mission.CurrentTool)
            {
                case ToolKind.Multimeter:
                    return target.Kind == TargetKind.Screw || target.Kind == TargetKind.Conductor || target.Kind == TargetKind.Lamp
                        ? "Test for power"
                        : null;
                case ToolKind.WireCutter:
                    return target.Kind == TargetKind.Conductor && !mission.IsWireStripped(target.Id) ? "Strip" : null;
                case ToolKind.Screwdriver:
                    if (target.Kind != TargetKind.Screw || mission.WireOn(target.Id) == null)
                    {
                        return null;
                    }

                    return mission.IsTargetTight(target.Id) ? null : "Tighten";
                default:
                    return null;
            }
        }

        /// <summary>What E would do, or null.</summary>
        private string DescribeHandAction(MissionTarget target)
        {
            switch (target.Kind)
            {
                case TargetKind.Breaker:
                    return mission.BreakerOn ? "Switch the breaker off" : "Switch the breaker on";
                case TargetKind.Rocker:
                    return mission.SwitchOn ? "Turn the light off" : "Turn the light on";
                case TargetKind.Conductor:
                    if (mission.IsWireLanded(target.Id))
                    {
                        return "Take it back off";
                    }

                    return mission.IsWireStripped(target.Id) ? "Pick up the wire" : "Inspect";
                case TargetKind.Screw:
                case TargetKind.Lamp:
                    return string.IsNullOrEmpty(mission.WireInHand) ? "Inspect" : "Land the wire here";
                default:
                    return null;
            }
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, TutorialHud tutorialHud, PlayerController playerController, ToolBelt toolBelt, ExplainMode explainMode)
        {
            mission = tutorialMission;
            hud = tutorialHud;
            player = playerController;
            belt = toolBelt;
            explain = explainMode;
        }
    }
}
