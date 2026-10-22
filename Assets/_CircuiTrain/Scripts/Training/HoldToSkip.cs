using CircuiTrain.UI.HUD;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// "Hold to skip" for a cinematic or an explanation the learner has already seen: hold ✕,
    /// Space or Enter (or the remote's trigger), click the chip, or on a phone hold a finger on
    /// the chip or anywhere on the screen. A short press does nothing, so nothing is skipped by
    /// accident, and a press that began before the chip appeared does not count.
    /// </summary>
    public sealed class HoldToSkip
    {
        public const float HoldSeconds = .7f;
        readonly RectTransform root;
        readonly Image ring;
        readonly Text label;
        float held;
        bool clicked, armed;
        /// <summary>Where the finger went down: a finger that drags (moving the view) is not a hold.</summary>
        static Vector2 touchStart;
        static bool touchMoved;

        public RectTransform Rect => root;
        public bool Visible => root.gameObject.activeSelf;
        public float Progress => held / HoldSeconds;

        public HoldToSkip(Transform parent, string name)
        {
            var pill = GameUi.Pill(parent, name, GameUi.WithAlpha(GameUi.PanelColor, .92f), GameUi.Border);
            pill.raycastTarget = true;
            root = pill.rectTransform;
            root.sizeDelta = new Vector2(340, 58);
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            // On a phone a tap is not enough: the finger is held, like everywhere else on the screen.
            button.onClick.AddListener(() => { if (!TouchMode) clicked = true; });
            var skin = GameUi.Skin;
            var track = GameUi.Image(root, "Ring track", skin.circleRing, GameUi.Border, false);
            GameUi.Place(track.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(36, 36));
            ring = GameUi.Image(root, "Hold ring", skin.circleRing, GameUi.Accent, false);
            GameUi.Place(ring.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(36, 36));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0;
            label = GameUi.Label(root, "Label", "", 20, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.Stretch(label.rectTransform, 62, 0, 14, 0);
            root.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the chip and returns true once on the frame the skip happens.</summary>
        public bool Tick(bool allowed)
        {
            if (root.gameObject.activeSelf != allowed)
            {
                root.gameObject.SetActive(allowed);
                held = 0;
                clicked = false;
                armed = false;
            }

            if (!allowed) return false;
            ControllerOverlay.Show("Hold ✕: skip");
            bool holding = Holding();
            if (!armed)
            {
                if (!holding) armed = true;
                holding = false;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            held = holding ? held + dt : Mathf.MoveTowards(held, 0, dt * 2f);
            ring.fillAmount = Mathf.Clamp01(held / HoldSeconds);
            bool touch = TouchMode;
            label.text = PadInput.Active ? "HOLD  ✕  TO SKIP  »" : touch ? "HOLD HERE OR ANYWHERE TO SKIP  »" : "HOLD SPACE TO SKIP  »";
            root.sizeDelta = new Vector2(touch && !PadInput.Active ? 500 : 340, 58);
            if (clicked || held >= HoldSeconds)
            {
                held = 0;
                clicked = false;
                armed = false;
                ring.fillAmount = 0;
                return true;
            }

            return false;
        }

        /// <summary>Playing by touch: the phone's screen, with no controller in use.</summary>
        static bool TouchMode => Touchscreen.current != null && !PadInput.Active;

        static bool Holding()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var stick = Joystick.current;
            return keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed)
                || FingerHeld()
                || pad != null && pad.enabled && pad.buttonSouth.isPressed
                || stick != null && stick.enabled && stick.trigger.isPressed;
        }

        /// <summary>A finger held still anywhere on the screen, the chip included.</summary>
        static bool FingerHeld()
        {
            var screen = Touchscreen.current;
            if (screen == null) return false;
            var touch = screen.primaryTouch;
            if (touch.press.wasPressedThisFrame) { touchStart = touch.position.ReadValue(); touchMoved = false; }
            if (!touch.press.isPressed) return false;
            if ((touch.position.ReadValue() - touchStart).sqrMagnitude > 40 * 40) touchMoved = true;
            return !touchMoved;
        }
    }
}
