using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// A SHOW / HIDE button inside a password box, so the player can check what they typed. The
    /// password goes back to hidden whenever the box is shown again.
    /// </summary>
    public static class PasswordReveal
    {
        public const string ButtonName = "Show password";

        public static Button Attach(AccessFieldView field, bool force = false)
        {
            var input = field != null ? field.Input : null;
            if (input == null) return null;
            if (!force && input.transform.Find(ButtonName) != null) return null;
            var box = (RectTransform)input.transform;
            var go = new GameObject(ButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(box, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(1, 0); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(1, .5f);
            rect.anchoredPosition = new Vector2(-6, 0); rect.sizeDelta = new Vector2(78, -12);
            var image = go.GetComponent<Image>(); image.color = new Color(0, 0, 0, 0);
            var label = GameUi.Label(rect, "Label", "SHOW", 15, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(label.rectTransform);
            // The typed text stays clear of the button.
            foreach (var graphic in new Graphic[] { input.textComponent, input.placeholder })
                if (graphic != null) { var r = graphic.rectTransform; r.offsetMax = new Vector2(Mathf.Min(r.offsetMax.x, -86), r.offsetMax.y); }
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                bool hidden = input.contentType == InputField.ContentType.Password;
                input.contentType = hidden ? InputField.ContentType.Standard : InputField.ContentType.Password;
                input.ForceLabelUpdate();
                label.text = hidden ? "HIDE" : "SHOW";
            });
            return button;
        }
    }
}
