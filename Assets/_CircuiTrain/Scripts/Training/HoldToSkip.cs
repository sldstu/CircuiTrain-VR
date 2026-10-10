using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// "Hold to skip" for a cinematic or an explanation the learner has already seen: hold A,
    /// Space or Enter (or the remote's trigger), or click the chip. A short press does nothing,
    /// so nothing is skipped by accident, and a press that began before the chip appeared does
    /// not count.
    /// </summary>
    public sealed class HoldToSkip
    {
        public const float HoldSeconds = .7f;
        readonly RectTransform root;
        readonly Image ring;
        readonly Text label;
        float held;
        bool clicked, armed;

        public RectTransform Rect => root;
        public bool Visible => root.gameObject.activeSelf;
        public float Progress => held / HoldSeconds;

        public HoldToSkip(Transform parent, string name)
        {
            var pill = GameUi.Pill(parent, name, GameUi.WithAlpha(GameUi.PanelColor, .92f), GameUi.Border);
            pill.raycastTarget = true;
            root = pill.rectTransform;
            root.sizeDelta = new Vector2(310, 50);
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => clicked = true);
            var skin = GameUi.Skin;
            var track = GameUi.Image(root, "Ring track", skin.circleRing, GameUi.Border, false);
            GameUi.Place(track.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(30, 30));
            ring = GameUi.Image(root, "Hold ring", skin.circleRing, GameUi.Accent, false);
            GameUi.Place(ring.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(30, 30));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0;
            label = GameUi.Label(root, "Label", "", 17, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.Stretch(label.rectTransform, 56, 0, 14, 0);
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
            bool holding = Holding();
            if (!armed)
            {
                if (!holding) armed = true;
                holding = false;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            held = holding ? held + dt : Mathf.MoveTowards(held, 0, dt * 2f);
            ring.fillAmount = Mathf.Clamp01(held / HoldSeconds);
            label.text = PadInput.Active ? "HOLD  A  TO SKIP  »" : "HOLD SPACE TO SKIP  »";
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

        static bool Holding()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var stick = Joystick.current;
            return keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed)
                || pad != null && pad.enabled && pad.buttonSouth.isPressed
                || stick != null && stick.enabled && stick.trigger.isPressed;
        }
    }
}
