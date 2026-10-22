using CircuiTrain.UI.Components;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Password boxes that can be shown while typing, and the step after signing in with a temporary
    /// password from the teacher: the student chooses their own password before the game opens.
    /// </summary>
    public partial class LoginScreen
    {
        bool revealsAttached;
        RectTransform newPasswordPanel;
        AccessFieldView newPasswordField, newPasswordConfirm;
        Text newPasswordStatus;
        Button newPasswordSave;
        /// <summary>The "Create a new password" step is on screen.</summary>
        public bool NewPasswordShown => newPasswordPanel != null && newPasswordPanel.gameObject.activeInHierarchy;

        void AttachPasswordReveals()
        {
            if (revealsAttached) return;
            revealsAttached = true;
            foreach (var field in new[] { loginPasswordField, passwordField, confirmPasswordField }) PasswordReveal.Attach(field);
        }

        void ShowNewPassword()
        {
            if (newPasswordPanel == null) BuildNewPassword();
            newPasswordField.SetValue(""); newPasswordConfirm.SetValue("");
            newPasswordStatus.text = "";
            newPasswordSave.interactable = true;
            newPasswordPanel.gameObject.SetActive(true);
            newPasswordPanel.SetAsLastSibling();
            newPasswordField.Input?.Select();
        }

        void BuildNewPassword()
        {
            var backdrop = GameUi.Backdrop(transform, "New password", .86f).rectTransform;
            newPasswordPanel = backdrop;
            var panel = GameUi.Panel(backdrop, "Card", GameUi.WithAlpha(GameUi.PanelColor, .98f), GameUi.Accent, true).rectTransform;
            GameUi.Place(panel, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(640, 600));
            FitToCanvas.On(panel);
            GameUi.Stripe(panel, GameUi.Accent, 5f);
            GameUi.TopLeft(GameUi.Heading(panel, "Title", "CREATE A NEW PASSWORD", 30, GameUi.Accent).rectTransform, 44, 36, 560, 40);
            var intro = GameUi.Label(panel, "Intro", "You signed in with a temporary password from your teacher. Choose your own password to continue: at least 8 characters.",
                17, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
            intro.horizontalOverflow = HorizontalWrapMode.Wrap;
            GameUi.TopLeft(intro.rectTransform, 44, 84, 552, 50);
            newPasswordField = Field(panel, "NEW PASSWORD", 152);
            newPasswordConfirm = Field(panel, "CONFIRM NEW PASSWORD", 258);
            newPasswordStatus = GameUi.Label(panel, "Status", "", 16, GameUi.Danger, FontStyle.Bold, TextAnchor.UpperLeft);
            newPasswordStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            GameUi.TopLeft(newPasswordStatus.rectTransform, 44, 372, 552, 48);
            newPasswordSave = GameUi.Button(panel, "Save password", SaveNewPassword, GameButtonKind.Primary, 22, GameUi.Skin.iconCheck);
            GameUi.Place((RectTransform)newPasswordSave.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 44), new Vector2(552, 68));
        }

        /// <summary>A copy of the log-in password box (same look), its label renamed, with its own SHOW button.</summary>
        AccessFieldView Field(RectTransform panel, string label, float top)
        {
            var copy = Instantiate(loginPasswordField.gameObject, panel, false);
            copy.name = label;
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(44, -top); rect.sizeDelta = new Vector2(552, 80);
            var field = copy.GetComponent<AccessFieldView>();
            foreach (var text in copy.GetComponentsInChildren<Text>(true))
                if (!text.transform.IsChildOf(field.Input.transform) && text.text.Trim().ToUpperInvariant() == "PASSWORD") text.text = label;
            field.SetError(false);
            // The copy carries the original's SHOW button; it is given its own.
            foreach (Transform child in field.Input.transform) if (child.name == PasswordReveal.ButtonName) Destroy(child.gameObject);
            PasswordReveal.Attach(field, true);
            return field;
        }

        void SaveNewPassword()
        {
            string password = newPasswordField.RawValue, confirm = newPasswordConfirm.RawValue;
            newPasswordField.SetError(false); newPasswordConfirm.SetError(false);
            newPasswordStatus.color = GameUi.Danger;
            if (password.Length < 8) { newPasswordField.SetError(true); newPasswordStatus.text = "Use at least 8 characters."; return; }
            if (confirm != password) { newPasswordConfirm.SetError(true); newPasswordStatus.text = "The two passwords do not match."; return; }
            newPasswordSave.interactable = false;
            newPasswordStatus.color = GameUi.TextDim; newPasswordStatus.text = "Saving...";
            Services.Training.ChangeCloudPassword(password, (ok, message) =>
            {
                if (this == null) return;
                newPasswordStatus.color = ok ? GameUi.SuccessBright : GameUi.Danger;
                newPasswordStatus.text = message;
                if (!ok) { newPasswordSave.interactable = true; return; }
                newPasswordPanel.gameObject.SetActive(false);
                Report(loginStatus, true, message);
                handoff = StartCoroutine(AfterDelay(Proceed));
            });
        }
    }
}
