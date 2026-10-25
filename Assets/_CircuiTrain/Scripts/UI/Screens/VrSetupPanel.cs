using System;
using CircuiTrain.UI.HUD;
using CircuiTrain.UI.Style;
using CircuiTrain.Vr;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The card after the login: how to play. PLAY ON PHONE goes on flat (touch, or the controller);
    /// PLAY WITH VR GLASSES turns on the glasses view and shows a second page inside the glasses to
    /// fit the picture to the lenses with the d-pad (◄ ► size, ▲ ▼ lens distance), then CONTINUE (✕)
    /// goes on. The controller line follows the PS4 controller live. On the phone the glasses need a
    /// controller, because the screen cannot be touched inside them. The last choice is remembered and
    /// is the one the controller lands on. BACK (or ○) closes the card; on the fit page LEAVE VR goes
    /// back to the choice.
    /// </summary>
    public sealed class VrSetupPanel : MonoBehaviour
    {
        const float CardWidth = 1000, CardHeight = 650, Inset = 56;

        static VrSetupPanel instance;

        Text title, lead, padDetail, padChipText, note, glassesDetail, sizeValue, spreadValue, liftValue, shiftValue;
        Image padChip, padChipBorder;
        GameBar sizeBar, spreadBar, liftBar, shiftBar;
        RectTransform choosePage, fitPage;
        Button phone, glasses, back, carryOn, leave;
        Action onStarted, onBack;
        bool open, fitting, fitOnly;
        float shownAt, repeatAt, alignAt;

        public static bool IsOpen => instance != null && instance.open;

        /// <summary>True while the card asks the player to fit the picture inside the glasses.</summary>
        public static bool Fitting => IsOpen && instance.fitting;

        /// <summary>
        /// Shows the card. <paramref name="started"/> runs once the player has picked how to play (and,
        /// with the glasses, fitted the picture); <paramref name="back"/> runs when they back out.
        /// </summary>
        public static void Show(Action started, Action back)
        {
            if (instance == null) instance = Build();
            var panel = instance;
            panel.onStarted = started;
            panel.onBack = back;
            panel.open = true;
            panel.fitOnly = false;
            panel.shownAt = Time.unscaledTime;
            panel.gameObject.SetActive(true);
            panel.ShowPage(false);
        }

        /// <summary>
        /// Straight to the picture's fit, from Settings: turns the glasses view on if it is off. CONTINUE
        /// keeps the glasses on, LEAVE VR turns them off; either way <paramref name="done"/> runs.
        /// </summary>
        public static void ShowFit(Action done)
        {
            Show(done, done);
            instance.fitOnly = true;
            VrSession.Preferred = true;
            if (!VrSession.Running) VrSession.Enter();
            instance.ShowPage(true);
        }

        public static void Hide()
        {
            if (instance != null && instance.open) instance.Close();
        }

        static VrSetupPanel Build()
        {
            var go = new GameObject("VR setup", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var panel = go.AddComponent<VrSetupPanel>();
            panel.Layout(go.transform);
            go.SetActive(false);
            return panel;
        }

        void Layout(Transform root)
        {
            GameUi.Backdrop(root, "Backdrop", .9f);
            var card = GameUi.Panel(root, "Card", GameUi.WithAlpha(GameUi.PanelColor, .98f), null, true, true).rectTransform;
            GameUi.Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(CardWidth, CardHeight));
            FitToCanvas.On(card);
            GameUi.Stripe(card, GameUi.Accent, 5f);
            title = GameUi.Heading(card, "Title", "", 50);
            GameUi.Row(title.rectTransform, 38, 64, Inset);
            lead = GameUi.Label(card, "Lead", "", 20, GameUi.TextDim);
            GameUi.Row(lead.rectTransform, 106, 30, Inset);
            note = GameUi.Label(card, "Note", "", 18, GameUi.TextDim, FontStyle.Bold);
            GameUi.Row(note.rectTransform, 500, 30, Inset);

            choosePage = Page(card, "Choose");
            ControllerBox(choosePage, 156);
            phone = Choice(choosePage, "Play on phone", "Touch the screen, or use the controller.", 0, PlayOnPhone, out _);
            glasses = Choice(choosePage, "Play with VR glasses", "", 1, PlayWithGlasses, out glassesDetail);
            back = PageButton(choosePage, "Back", Back, GameButtonKind.Secondary, 220);

            fitPage = Page(card, "Fit");
            sizeBar = Setting(fitPage, 150, "Picture size", "◄ ►", out sizeValue);
            spreadBar = Setting(fitPage, 236, "Lens distance", "▲ ▼", out spreadValue);
            liftBar = Setting(fitPage, 322, "Up / down", "R ▲ ▼", out liftValue);
            shiftBar = Setting(fitPage, 408, "Left / right", "R ◄ ►", out shiftValue);
            leave = PageButton(fitPage, "Leave VR", LeaveFit, GameButtonKind.Secondary, 240, -Inset - 300 - 16);
            carryOn = PageButton(fitPage, "Continue", Continue, GameButtonKind.Primary, 300);
            // The d-pad sets the picture here, so it must not also move between the buttons.
            leave.navigation = carryOn.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        static RectTransform Page(RectTransform card, string name)
        {
            var page = GameUi.Rect(name, card);
            GameUi.Stretch(page);
            return page;
        }

        static Button PageButton(RectTransform page, string label, Action action, GameButtonKind kind, float width, float x = -Inset)
        {
            var button = GameUi.Button(page, label, action, kind, kind == GameButtonKind.Primary ? 24 : 22,
                kind == GameButtonKind.Primary ? GameUi.Skin.iconPlay : null);
            GameUi.Place((RectTransform)button.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(x, 40), new Vector2(width, 66));
            return button;
        }

        /// <summary>The PS4 controller's line: its name or how to pair it, and a state chip.</summary>
        void ControllerBox(RectTransform page, float top)
        {
            float width = CardWidth - Inset * 2;
            var box = Box(page, top, 116, "Controller");
            var label = GameUi.Heading(box, "Title", "PS4 controller", 24, GameUi.Text);
            GameUi.TopLeft(label.rectTransform, 30, 18, width - 290, 34);
            padDetail = GameUi.Label(box, "Detail", "", 19, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
            GameUi.TopLeft(padDetail.rectTransform, 30, 58, width - 290, 44);
            padChip = GameUi.Pill(box, "State", GameUi.AccentDim, GameUi.Accent);
            GameUi.Place(padChip.rectTransform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(220, 46));
            var line = padChip.transform.Find("Border");
            padChipBorder = line != null ? line.GetComponent<Image>() : null;
            padChipText = GameUi.Label(padChip.rectTransform, "Label", "", 18, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(padChipText.rectTransform);
        }

        /// <summary>One way to play: a big button with its name and a line on what it needs.</summary>
        static Button Choice(RectTransform page, string label, string detail, int column, Action action, out Text detailText)
        {
            const float gap = 16, top = 284, height = 190;
            float width = (CardWidth - Inset * 2 - gap) * .5f;
            var button = GameUi.Button(page, label, action, GameButtonKind.Secondary, 26);
            GameUi.TopLeft((RectTransform)button.transform, Inset + column * (width + gap), top, width, height);
            var caption = (RectTransform)button.transform.Find("Label");
            GameUi.Row(caption, 46, 40, 24);
            detailText = GameUi.Label(button.transform, "Detail", detail, 18, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperCenter);
            GameUi.Row(detailText.rectTransform, 100, 70, 30);
            return button;
        }

        /// <summary>A picture setting: its name, the d-pad keys that change it and a bar showing where it is.</summary>
        static GameBar Setting(RectTransform page, float top, string heading, string keys, out Text value)
        {
            float width = CardWidth - Inset * 2;
            // Four settings share the page, so each is one line: name, bar, value, keys.
            var box = Box(page, top, 76, heading);
            var label = GameUi.Heading(box, "Title", heading, 22, GameUi.Text);
            GameUi.TopLeft(label.rectTransform, 26, 20, 250, 36);
            var bar = GameUi.Bar(box, "Value", GameUi.Accent, 14);
            GameUi.TopLeft(bar.Rect, 290, 31, width - 620, 14);
            value = GameUi.Label(box, "Percent", "", 20, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleRight);
            GameUi.TopLeft(value.rectTransform, width - 320, 18, 100, 40);
            var hint = GameUi.Label(box, "Keys", keys, 24, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleRight);
            GameUi.Place(hint.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -18), new Vector2(190, 40));
            return bar;
        }

        static RectTransform Box(RectTransform page, float top, float height, string name)
        {
            var box = GameUi.Pill(page, name, GameUi.WithAlpha(GameUi.Inset, .92f)).rectTransform;
            GameUi.Row(box, top, height, Inset);
            return box;
        }

        void ShowPage(bool fit)
        {
            fitting = fit;
            choosePage.gameObject.SetActive(!fit);
            fitPage.gameObject.SetActive(fit);
            title.text = (fit ? "Fit the picture" : "How do you want to play?").ToUpperInvariant();
            lead.text = fit ? "Look through the glasses. Change these until the whole card is sharp and clear."
                : "You can switch later in the pause menu's settings.";
            repeatAt = 0;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Refresh();
        }

        void Update()
        {
            if (!open) return;
            PadInput.Poll();
            if (Time.unscaledTime >= shownAt + .25f)
            {
                if (PadInput.Back())
                {
                    // From Settings, back just closes the fit page with the glasses still on.
                    if (fitting) { if (fitOnly) Continue(); else LeaveFit(); }
                    else Back();
                    return;
                }

                var events = EventSystem.current;
                var pad = Gamepad.current;
                if (fitting)
                {
                    // ✕ goes on from inside the glasses, where the screen cannot be touched.
                    if (pad != null && pad.buttonSouth.wasPressedThisFrame && (events == null || events.currentSelectedGameObject != leave.gameObject))
                    {
                        Continue();
                        return;
                    }

                    var step = PadInput.Move(ref repeatAt, .3f, .07f);
                    if (step.x != 0) VrSession.Size += step.x * VrSession.SizeStep;
                    if (step.y != 0) VrSession.Spread += step.y * VrSession.SpreadStep;
                    // The right stick moves both pictures: up/down and left/right.
                    var aim = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
                    if (aim.magnitude > .5f && Time.unscaledTime >= alignAt)
                    {
                        alignAt = Time.unscaledTime + .07f;
                        if (Mathf.Abs(aim.x) > Mathf.Abs(aim.y)) VrSession.Shift += Mathf.Sign(aim.x) * VrSession.AlignStep;
                        else VrSession.Lift += Mathf.Sign(aim.y) * VrSession.AlignStep;
                    }
                }

                // With a controller, a choice is always selected, so ✕ picks it straight away.
                if ((PadInput.Active || pad != null) && events != null)
                {
                    var selected = events.currentSelectedGameObject;
                    if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform)) GameUi.Select(Landing);
                }
            }

            Refresh();
        }

        /// <summary>Where the controller lands: CONTINUE when fitting, otherwise the last way played.</summary>
        Selectable Landing => fitting ? carryOn : VrSession.Preferred && glasses.IsInteractable() ? glasses : phone;

        void Refresh()
        {
            if (fitting)
            {
                sizeBar.Value = Mathf.InverseLerp(VrSession.MinSize, VrSession.MaxSize, VrSession.Size);
                spreadBar.Value = Mathf.InverseLerp(VrSession.MinSpread, VrSession.MaxSpread, VrSession.Spread);
                sizeValue.text = Mathf.RoundToInt(VrSession.Size * 100) + "%";
                spreadValue.text = Mathf.RoundToInt(VrSession.Spread * 100) + "%";
                liftBar.Value = Mathf.InverseLerp(-VrSession.MaxLift, VrSession.MaxLift, VrSession.Lift);
                shiftBar.Value = Mathf.InverseLerp(-VrSession.MaxShift, VrSession.MaxShift, VrSession.Shift);
                liftValue.text = VrSession.AlignText(VrSession.Lift);
                shiftValue.text = VrSession.AlignText(VrSession.Shift);
                SetNote("D-PAD: SIZE AND LENS     RIGHT STICK: MOVE THE PICTURE     ✕ CONTINUE", GameUi.Text);
                ControllerOverlay.Show("D-pad: size and lens · Right stick: move the picture · ✕: continue · ○: leave");
                return;
            }

            var pad = Gamepad.current;
            bool connected = pad != null, vr = VrSession.Supported, glassesReady = vr && (connected || Application.isEditor);
            padDetail.text = connected
                ? "Ready: " + (pad is DualShockGamepad ? "PS4 controller" : pad.displayName) + "."
                : "Optional on the phone. Needed for the VR glasses: pair it in Bluetooth settings.";
            padChipText.text = connected ? "CONNECTED" : "NOT CONNECTED";
            var colour = connected ? GameUi.SuccessBright : GameUi.Accent;
            padChipText.color = colour;
            padChip.color = connected ? GameUi.Hex(0x123020) : GameUi.AccentDim;
            if (padChipBorder != null) padChipBorder.color = colour;
            glasses.interactable = glassesReady;
            glassesDetail.text = !vr ? "The glasses run on the phone."
                : !glassesReady ? "Connect the controller first."
                : "Pick this, then put the phone in the glasses.";
            if (connected || PadInput.Active) SetNote("STICK  CHOOSE     ✕  SELECT     ○  BACK", GameUi.TextDim);
            else SetNote("Tap how you want to play.", GameUi.TextDim);
        }

        void SetNote(string text, Color colour)
        {
            note.text = text;
            note.color = colour;
        }

        void PlayOnPhone()
        {
            if (!open || fitting) return;
            VrSession.Preferred = false;
            Finish(onStarted);
        }

        void PlayWithGlasses()
        {
            if (!open || fitting || !glasses.IsInteractable()) return;
            VrSession.Preferred = true;
            VrSession.Enter();
            ShowPage(true);
        }

        void Continue()
        {
            if (open && fitting) Finish(onStarted);
        }

        /// <summary>LEAVE VR on the fit page: out of the glasses view, back to the choice.</summary>
        void LeaveFit()
        {
            if (!open || !fitting) return;
            if (fitOnly)
            {
                // Opened from Settings: leaving turns the glasses off and goes back to Settings.
                VrSession.Exit();
                VrSession.Preferred = false;
                Finish(onBack);
                return;
            }

            VrSession.Exit();
            ShowPage(false);
        }

        void Back()
        {
            if (open && !fitting) Finish(onBack);
        }

        void Finish(Action then)
        {
            Close();
            then?.Invoke();
        }

        void Close()
        {
            open = false;
            fitting = false;
            onStarted = onBack = null;
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null && events.currentSelectedGameObject.transform.IsChildOf(transform))
                events.SetSelectedGameObject(null);
            gameObject.SetActive(false);
        }
    }
}
