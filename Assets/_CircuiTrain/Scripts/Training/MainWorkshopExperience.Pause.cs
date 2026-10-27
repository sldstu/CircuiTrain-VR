using System;
using System.Linq;
using CircuiTrain.UI.Style;
using CircuiTrain.Vr;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The pause menu, as in any game: Resume, Restart, Controls, Settings, Mission select and
    /// Main menu, with the mission's state beside it. It opens with Esc, Start, the pause button,
    /// or B when there is nothing left to step back from on the board, and on its own when the
    /// game loses focus. While it is open the world stops: the scored attempt's clock, Ohmar's
    /// demonstrations, cinematics, animation and input. Leaving a scored attempt asks first,
    /// because it is saved as unfinished.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        Canvas pauseCanvas;
        RectTransform pauseMenuColumn, pauseDetail;
        Text pauseMission, pausePhase, pauseHint;
        string pausePage = "main";
        bool menuOpen, menuPausedSession;
        int menuOpenedFrame = -1;
        float menuTimeScale = 1f;
        string confirmTitle, confirmBody, confirmLabel;
        Action confirmAction;
        Button pauseButton;

        public bool PauseMenuOpen => menuOpen;
        public string PausePage => pausePage;

        bool PauseMenuApplies => session != null && session.IsBoardCampaign && session.IsBoardMission;

        void BuildPauseMenu()
        {
            var go = new GameObject("Pause menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            pauseCanvas = go.GetComponent<Canvas>();
            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 680;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            GameUi.Backdrop(go.transform, "Backdrop", .84f);
            // The menu column and its page sit side by side in one body, kept inside the screen at any text size.
            var body = GameUi.Rect("Body", go.transform);
            GameUi.Place(body, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1450, 760));
            FitToCanvas.On(body);
            var column = GameUi.Panel(body, "Menu", GameUi.WithAlpha(GameUi.PanelColor, .97f), null, true, true);
            GameUi.Place(column.rectTransform, new Vector2(.5f, .5f), new Vector2(1, .5f), new Vector2(-30, 0), new Vector2(560, 760));
            GameUi.Stripe(column.rectTransform, GameUi.Accent, 5f);
            var title = GameUi.Heading(column.rectTransform, "Title", "Paused", 58, GameUi.Accent);
            GameUi.Row(title.rectTransform, 34, 70, 44);
            pauseMission = GameUi.Label(column.rectTransform, "Mission", "", 22, GameUi.Text, FontStyle.Bold);
            // A long mission name shrinks to one line rather than running into the phase below it.
            pauseMission.resizeTextForBestFit = true; pauseMission.resizeTextMinSize = 14; pauseMission.resizeTextMaxSize = 22;
            pauseMission.horizontalOverflow = HorizontalWrapMode.Wrap; pauseMission.verticalOverflow = VerticalWrapMode.Truncate;
            GameUi.Row(pauseMission.rectTransform, 108, 30, 44);
            pausePhase = GameUi.Label(column.rectTransform, "Phase", "", 17, GameUi.TextDim, FontStyle.Bold);
            GameUi.Row(pausePhase.rectTransform, 140, 26, 44);
            pauseMenuColumn = GameUi.Rect("Buttons", column.rectTransform);
            pauseMenuColumn.anchorMin = new Vector2(0, 0);
            pauseMenuColumn.anchorMax = new Vector2(1, 1);
            pauseMenuColumn.offsetMin = new Vector2(44, 70);
            pauseMenuColumn.offsetMax = new Vector2(-44, -192);
            var layout = pauseMenuColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            pauseHint = GameUi.Label(column.rectTransform, "Hint", "", 15, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleLeft);
            pauseHint.rectTransform.anchorMin = new Vector2(0, 0);
            pauseHint.rectTransform.anchorMax = new Vector2(1, 0);
            pauseHint.rectTransform.pivot = new Vector2(.5f, 0);
            pauseHint.rectTransform.anchoredPosition = new Vector2(0, 26);
            pauseHint.rectTransform.sizeDelta = new Vector2(-88, 26);
            var detail = GameUi.Panel(body, "Detail", GameUi.WithAlpha(GameUi.PanelColor, .95f), null, true, true);
            pauseDetail = detail.rectTransform;
            GameUi.Place(pauseDetail, new Vector2(.5f, .5f), new Vector2(0, .5f), new Vector2(0, 0), new Vector2(720, 760));
            go.SetActive(false);
        }

        void BuildPauseButton()
        {
            // The kit's square pause button, top right, the way games place it.
            var skin = GameUi.Skin;
            var rect = GameUi.Rect("Pause", missionSafeArea);
            GameUi.Place(rect, Vector2.one, Vector2.one, new Vector2(-28, -24), new Vector2(64, 64));
            var fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = skin.squareFill;
            fill.type = skin.squareFill != null ? Image.Type.Sliced : Image.Type.Simple;
            fill.color = GameUi.WithAlpha(GameUi.PanelColor, .94f);
            if (skin.squareBorder != null)
            {
                var line = GameUi.Image(rect, "Border", skin.squareBorder, GameUi.Border);
                GameUi.Stretch(line.rectTransform);
            }

            var bars = GameUi.Label(rect, "Glyph", "II", 26, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(bars.rectTransform);
            pauseButton = rect.gameObject.AddComponent<Button>();
            pauseButton.targetGraphic = fill;
            var colours = pauseButton.colors;
            colours.normalColor = Color.white;
            colours.highlightedColor = GameUi.Accent;
            colours.selectedColor = Color.white;
            colours.pressedColor = GameUi.AccentHover;
            pauseButton.colors = colours;
            pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
            pauseButton.onClick.AddListener(OpenPauseMenu);
            rect.gameObject.AddComponent<CircuiTrain.UI.Audio.UiButtonSfx>();
            var key = GameUi.Label(rect, "Key", "ESC", 11, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperCenter);
            key.rectTransform.anchorMin = new Vector2(0, 0);
            key.rectTransform.anchorMax = new Vector2(1, 0);
            key.rectTransform.pivot = new Vector2(.5f, 1);
            key.rectTransform.anchoredPosition = new Vector2(0, -4);
            key.rectTransform.sizeDelta = new Vector2(40, 16);
            rect.gameObject.SetActive(false);
        }

        /// <summary>Opens the pause menu; the world stops until Resume.</summary>
        public void OpenPauseMenu()
        {
            if (menuOpen || !initialized || !isActiveAndEnabled || !PauseMenuApplies || pauseCanvas == null) return;
            menuOpen = true;
            menuOpenedFrame = Time.frameCount;
            pausePage = "main";
            menuPausedSession = false;
            if (session.Stage == TrainingStage.Assessment && !session.SavePending)
            {
                if (!session.Paused) Command(() => session.SetPaused(true));
                menuPausedSession = true;
            }

            boardStation.MenuPaused = true;
            boardCinematic.Paused = true;
            bossPerformance?.SetPaused(true);
            portraitPerformance?.SetPaused(true);
            menuTimeScale = Time.timeScale > 0 ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            pauseCanvas.gameObject.SetActive(true);
            WorkshopSoundPlayer.Play(WorkshopCue.Select);
            DrawPause();
        }

        /// <summary>Closes the menu and lets the world run again.</summary>
        public void ClosePauseMenu() => ClosePauseMenu(true);

        void ClosePauseMenu(bool resumeAttempt)
        {
            if (!menuOpen) return;
            menuOpen = false;
            pausePage = "main";
            confirmAction = null;
            Time.timeScale = menuTimeScale;
            if (pauseCanvas != null) pauseCanvas.gameObject.SetActive(false);
            if (boardStation != null) boardStation.MenuPaused = false;
            if (boardCinematic != null) boardCinematic.Paused = false;
            bossPerformance?.SetPaused(false);
            portraitPerformance?.SetPaused(false);
            if (resumeAttempt && menuPausedSession && session.Stage == TrainingStage.Assessment && session.Paused && !session.SavePending)
                Command(() => session.SetPaused(false));
            menuPausedSession = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            dirty = true;
        }

        static bool AnyPad(Func<Gamepad, bool> pressed)
        {
            foreach (var pad in Gamepad.all) if (pad.enabled && pressed(pad)) return true;
            return false;
        }

        /// <summary>Esc, Start and B drive the menu; it also opens when the game is paused from outside.</summary>
        void UpdatePauseMenu()
        {
            if (!PauseMenuApplies)
            {
                if (menuOpen) ClosePauseMenu(false);
                if (pauseButton != null) pauseButton.gameObject.SetActive(false);
                return;
            }

            bool cinematic = boardCinematic.Active;
            if (pauseButton != null)
                pauseButton.gameObject.SetActive(!menuOpen && !cinematic && session.Stage != TrainingStage.Result && session.Stage != TrainingStage.IntroductionComplete);
            var keyboard = Keyboard.current;
            // Any connected controller counts, not only the one Unity last used.
            bool toggle = keyboard != null && keyboard.escapeKey.wasPressedThisFrame
                || AnyPad(p => p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame);
            if (!menuOpen)
            {
                // Losing focus pauses a scored attempt; show the menu so the way back is obvious.
                if (session.Stage == TrainingStage.Assessment && session.Paused && !session.SavePending) OpenPauseMenu();
                else if (toggle) OpenPauseMenu();
                return;
            }

            // Something else resumed the attempt (focus came back): follow it.
            if (menuPausedSession && session.Stage == TrainingStage.Assessment && !session.Paused)
            {
                ClosePauseMenu(false);
                return;
            }

            pauseHint.text = PadInput.Active ? "STICK  MOVE     ✕  SELECT     ○  BACK" : "ESC  RESUME";
            if (Time.frameCount == menuOpenedFrame) return;
            bool back = toggle || AnyPad(p => p.buttonEast.wasPressedThisFrame);
            if (back)
            {
                if (pausePage == "main") ClosePauseMenu();
                else
                {
                    // The VR picture page is part of Settings, so back goes there first.
                    pausePage = pausePage == "vr" ? "settings" : "main";
                    DrawPause();
                }

                return;
            }

            if (PadInput.Active && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(pauseCanvas.transform)) SelectPauseDefault();
            }
        }

        void SelectPauseDefault()
        {
            if (pausePage == "main") GameUi.SelectFirst(pauseMenuColumn);
            else if (pausePage == "confirm") GameUi.Select(pauseDetail.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "Cancel"));
            else if (!GameUi.SelectFirst(pauseDetail)) GameUi.SelectFirst(pauseMenuColumn);
        }

        void DrawPause()
        {
            foreach (Transform child in pauseMenuColumn) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            foreach (Transform child in pauseDetail)
            {
                if (child.name == "Border" || child.name == "Corner accent" || child.name == "Grid wash") continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            pauseMission.text = LocationLabel + BoardMissionTitle;
            pausePhase.text = BoardMissionPhase;
            bool scored = session.Stage == TrainingStage.Assessment;
            MenuButton("Resume", ClosePauseMenu, GameButtonKind.Primary, GameUi.Skin.iconPlay);
            if (CanRestart) MenuButton("Retry", () => Confirm(true, session.IsScoredBoard ? "Retry the mission?" : "Start the lesson again?",
                session.IsScoredBoard ? "This attempt is saved as unfinished, and a new one starts from the beginning."
                : Replaying ? "The practice starts again from the beginning, explanation and all."
                : "You go back to the beginning, explanation and all. What you did so far stays in your record.", "Retry", RestartMission),
                GameButtonKind.Secondary, GameUi.Skin.iconBolt);
            MenuButton("Controls", () => ShowPausePage("controls"), GameButtonKind.Secondary, GameUi.Skin.iconPulse);
            MenuButton("Settings", () => ShowPausePage("settings"), GameButtonKind.Secondary, GameUi.Skin.iconGear);
            MenuButton("Mission select", () => Confirm(scored, "Leave this mission?",
                "This attempt is saved as unfinished. Your earlier results stay.", "Leave", () => LeaveTo(MissionsRequested)), GameButtonKind.Secondary, GameUi.Skin.iconChevron);
            MenuButton("Main menu", () => Confirm(scored, "Go to the main menu?",
                "This attempt is saved as unfinished. Your earlier results stay.", "Leave", () => LeaveTo(HubRequested)), GameButtonKind.Quiet, GameUi.Skin.iconExit);
            switch (pausePage)
            {
                case "controls": DrawControlsPage(); break;
                case "settings": DrawSettingsPage(); break;
                case "vr": DrawVrPage(); break;
                case "confirm": DrawConfirmPage(); break;
                default: DrawMissionPage(); break;
            }

            Canvas.ForceUpdateCanvases();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (pausePage == "main") GameUi.SelectFirst(pauseMenuColumn);
            else SelectPauseDefault();
        }

        void MenuButton(string label, Action action, GameButtonKind kind, Sprite icon)
        {
            var button = GameUi.Button(pauseMenuColumn, label, () => { try { action(); } catch (Exception ex) { error = ex.Message; } }, kind, 22, icon);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
        }

        void ShowPausePage(string page)
        {
            pausePage = page;
            DrawPause();
        }

        /// <summary>Retry: a scored mission starts a new attempt; a guided introduction starts again from its beginning.</summary>
        bool CanRestart => session.IsScoredBoard ? session.Stage == TrainingStage.Assessment || session.Stage == TrainingStage.Ready
            : session.CanRestartLesson;
        /// <summary>An introduction being played again, unrecorded.</summary>
        bool Replaying => session.ReplayingBasics || session.ReplayingConnect || session.ReplayingOutlet || session.ReplayingBond || session.ReplayingLight || session.ReplayingPanel;

        void Confirm(bool ask, string title, string body, string label, Action action)
        {
            if (!ask)
            {
                action();
                return;
            }

            confirmTitle = title;
            confirmBody = body;
            confirmLabel = label;
            confirmAction = action;
            ShowPausePage("confirm");
        }

        void RestartMission()
        {
            ClosePauseMenu(false);
            if (session.IsBoardBoss)
            {
                // An attempt under way is closed as unfinished; the fight starts again from the entrance.
                if (session.Stage == TrainingStage.Assessment) Command(() => session.Submit(EndReason.Abandoned));
                StartBoardBoss();
            }
            else if (session.IsScoredBoard)
            {
                if (session.Stage == TrainingStage.Assessment) Command(() => session.Submit(EndReason.Abandoned));
                StartHouseJob();
            }
            else
            {
                // A guided introduction: back to its welcome and explanation, the board as it was at the start.
                Command(() => { if (session.RestartLesson()) boardStation.ResetPresentation(); });
            }
        }

        void LeaveTo(Action destination)
        {
            ClosePauseMenu(false);
            Command(() =>
            {
                if (session.Stage == TrainingStage.Assessment && !session.SavePending) session.Submit(EndReason.Abandoned);
                session.EndToolReview();
            });
            destination?.Invoke();
        }

        // -- Pages -----------------------------------------------------------------------------

        Text DetailText(string name, string value, int size, Color colour, float top, float height, FontStyle style = FontStyle.Normal)
        {
            var text = GameUi.Label(pauseDetail, name, value, size, colour, style, TextAnchor.UpperLeft);
            GameUi.Row(text.rectTransform, top, height, 44);
            return text;
        }

        void DrawMissionPage()
        {
            GameUi.Heading(pauseDetail, "Heading", "This mission", 26).rectTransform.Let(r => GameUi.Row(r, 40, 40, 44));
            bool boss = session.IsScoredBoard;
            bool again = Replaying;
            DetailText("Kind", boss ? (BoardAssessment.BossName(session.MissionId) != null ? "BOSS MISSION" : "SOLO JOB") + " · NO HELP · HP IS YOUR SCORE" : again ? "PLAYING AGAIN · NOT RECORDED" : "GUIDED LESSON · NOT SCORED",
                17, boss ? GameUi.PurpleBright : GameUi.Guide, 90, 28, FontStyle.Bold);
            float top = 136;
            if (boss && session.Stage == TrainingStage.Assessment)
            {
                var state = boardStation.State;
                if (state != null)
                {
                    DetailText("HP label", "YOUR HP", 15, GameUi.TextDim, top, 22, FontStyle.Bold);
                    var value = DetailText("HP value", state.HP.ToString(), 64, GameUi.IntegrityColour(state.HP01), top + 20, 74, FontStyle.Bold);
                    value.alignment = TextAnchor.UpperLeft;
                    var bar = GameUi.Bar(pauseDetail, "HP bar", GameUi.IntegrityColour(state.HP01), 16);
                    GameUi.Row(bar.Rect, top + 104, 16, 44);
                    bar.Value = state.HP01;
                    DetailText("Rule", "Pass at 60 HP. Below 60 is Game Over and the next mission stays locked.", 18, GameUi.Text, top + 136, 56);
                    bool unnamed = BoardAssessment.HidesMistakes(session.MissionId) && session.Stage == TrainingStage.Assessment;
                    DetailText("Mistakes", state.Mistakes.Count == 0 ? "No mistakes so far." : "Mistakes so far: " + state.Mistakes.Count + "  (−" + (100 - state.HP) + " HP)"
                        + (unnamed ? "  ·  what they were, at the end" : ""),
                        18, state.Mistakes.Count == 0 ? GameUi.SuccessBright : GameUi.Text, top + 196, 30, FontStyle.Bold);
                    top += 250;
                }
            }
            else if (session.IsBasicsMission && session.Stage != TrainingStage.IntroductionComplete && session.Stage != TrainingStage.Orientation)
            {
                int lesson = Mathf.Clamp(session.BasicsLesson.Lesson, 0, 3);
                DetailText("Step", "TOOL " + (lesson + 1) + " OF 4", 15, GameUi.TextDim, top, 22, FontStyle.Bold);
                DetailText("Tool", BoardBasicsProgress.Names[lesson], 34, GameUi.Text, top + 22, 46, FontStyle.Bold);
                var bar = GameUi.Bar(pauseDetail, "Progress", GameUi.Accent, 12);
                GameUi.Row(bar.Rect, top + 80, 12, 44);
                bar.Value = lesson / 4f;
                top += 120;
            }
            else if (session.IsConnectMission)
            {
                var lesson = session.BoardLesson;
                int done = (lesson.SymbolsDone ? 1 : 0) + (lesson.Build.Complete ? 1 : 0) + (lesson.Demonstrated ? 1 : 0) + (lesson.Complete ? 1 : 0);
                DetailText("Step", "PART " + Mathf.Min(done + 1, 4) + " OF 4", 15, GameUi.TextDim, top, 22, FontStyle.Bold);
                DetailText("Part", new[] { "Learn the symbols", "Wire the lamp with Ohmar", "Watch a short circuit", "Fix the bad connection" }[Mathf.Clamp(done, 0, 3)], 30, GameUi.Text, top + 22, 44, FontStyle.Bold);
                var bar = GameUi.Bar(pauseDetail, "Progress", GameUi.Accent, 12);
                GameUi.Row(bar.Rect, top + 78, 12, 44);
                bar.Value = done / 4f;
                top += 118;
            }

            top = DrawPauseSteps(top);
            DetailText("Saved", boss ? "Retry or leaving now saves this attempt as unfinished." : again
                ? "This is practice: nothing is recorded." : "Your progress is saved after every step.", 17, GameUi.TextDim, top + 10, 52);
        }

        void DrawControlsPage()
        {
            GameUi.Heading(pauseDetail, "Heading", "Controls", 26).rectTransform.Let(r => GameUi.Row(r, 40, 40, 44));
            if (Gamepad.current != null)
            {
                // With a controller connected: the same labelled map as in Tool basics' introduction.
                var map = CircuiTrain.UI.HUD.ControllerDiagram.Build(pauseDetail, 230, 215, CircuiTrain.UI.HUD.ControllerDiagram.BoardControls, 17);
                map.anchorMin = map.anchorMax = new Vector2(.5f, 1); map.pivot = new Vector2(.5f, 1);
                map.anchoredPosition = new Vector2(0, -130);
                DetailText("Skip", "Hold ✕ to skip a scene you have seen. Without the controller: 1–4 pick a tool, right click goes back, Esc pauses.", 16, GameUi.TextDim, 470, 60);
                return;
            }

            string[,] rows =
            {
                { "STICK", "Move between parts", "MOUSE", "Point at a part" },
                { "✕ (HOLD)", "Use the tool: circle the stick, push up to strip", "LEFT DRAG", "Strip, hook or turn" },
                { "△ / R1", "Next tool", "1 – 4", "Pick a tool" },
                { "L1", "Previous tool", "WHEEL", "Zoom" },
                { "□", "Turn the meter dial", "CLICK METER", "Turn the dial" },
                { "○", "Back, put the tool down", "RIGHT CLICK", "Back" },
                { "OPTIONS / ○", "Pause", "ESC", "Pause" },
                { "HOLD ✕", "Skip a replayed scene", "HOLD SPACE", "Skip a replayed scene" },
            };
            DetailText("Pad", "CONTROLLER", 15, GameUi.Accent, 92, 22, FontStyle.Bold);
            var mouseHeading = GameUi.Label(pauseDetail, "Mouse heading", "MOUSE AND KEYBOARD", 15, GameUi.Accent, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(mouseHeading.rectTransform, 400, 92, 280, 22);
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = 126 + i * 66;
                KeyChip(rows[i, 0], 44, y);
                var what = GameUi.Label(pauseDetail, "Action", rows[i, 1], 15, GameUi.Text, FontStyle.Normal, TextAnchor.UpperLeft);
                GameUi.TopLeft(what.rectTransform, 44, y + 30, 320, 34);
                KeyChip(rows[i, 2], 400, y);
                var mouse = GameUi.Label(pauseDetail, "Action", rows[i, 3], 15, GameUi.Text, FontStyle.Normal, TextAnchor.UpperLeft);
                GameUi.TopLeft(mouse.rectTransform, 400, y + 30, 280, 34);
            }
        }

        void KeyChip(string key, float x, float y)
        {
            var chip = GameUi.Pill(pauseDetail, "Key " + key, GameUi.Inset, GameUi.Border);
            GameUi.TopLeft(chip.rectTransform, x, y, Mathf.Max(48, key.Length * 11 + 24), 26);
            var label = GameUi.Label(chip.rectTransform, "Key", key, 14, GameUi.AccentHover, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(label.rectTransform);
        }

        void DrawSettingsPage()
        {
            GameUi.Heading(pauseDetail, "Heading", "Settings", 26).rectTransform.Let(r => GameUi.Row(r, 40, 40, 44));
            Stepper("Volume", Row(0), () => GameSettings.Volume, v => GameSettings.Volume = v);
            Stepper("Music", Row(1), () => GameSettings.Music, v => GameSettings.Music = v);
            Stepper("Voices", Row(2), () => GameSettings.Voices, v => GameSettings.Voices = v);
            Stepper("Room sound", Row(3), () => GameSettings.Ambience, v => GameSettings.Ambience = v);
            Toggle("Menu sounds", Row(4), () => GameSettings.MenuSounds, v => GameSettings.MenuSounds = v);
            Toggle("Camera shake", Row(5), () => GameSettings.CameraShake, v => GameSettings.CameraShake = v);
            Stepper("Text size", Row(6), () => GameSettings.TextSize + "%",
                () => Mathf.InverseLerp(GameSettings.MinTextSize, GameSettings.MaxTextSize, GameSettings.TextSize),
                () => GameSettings.TextSize -= GameSettings.TextSizeStep, () => GameSettings.TextSize += GameSettings.TextSizeStep);
            Toggle("Controller on screen", Row(7), () => GameSettings.ControllerOnScreen, v => GameSettings.ControllerOnScreen = v);
            if (VrSession.Supported) DrawVrSwitch();
            if (!VrSession.Running) DetailText("Note", "Settings are kept on this device.", 16, GameUi.TextDim, Row(VrSession.Supported ? 9 : 8), 30);
        }

        const float SettingsGap = 63;
        float Row(int i) => 100 + i * SettingsGap;

        /// <summary>The VR glasses switch and, while the glasses view is on, the way to the picture's fit.</summary>
        void DrawVrSwitch()
        {
            // The glasses are played with the controller: the screen cannot be touched inside them.
            bool ready = VrSession.Running || Gamepad.current != null || Application.isEditor;
            Toggle(ready ? "VR glasses" : "VR glasses (connect the controller)", Row(8), () => VrSession.Running, on =>
            {
                if (on && ready) VrSession.Enter();
                else if (!on) VrSession.Exit();
                VrSession.Preferred = VrSession.Running;
                ShowPausePage("settings");
            });
            if (!VrSession.Running) return;
            var fit = GameUi.Button(pauseDetail, "VR picture", () => ShowPausePage("vr"), GameButtonKind.Secondary, 20, GameUi.Skin.iconChevron);
            GameUi.TopLeft((RectTransform)fit.transform, 44, Row(9) + 4, 574, 50);
        }

        /// <summary>The VR picture's size, lens distance and position, on a page of their own.</summary>
        void DrawVrPage()
        {
            GameUi.Heading(pauseDetail, "Heading", "VR picture", 26).rectTransform.Let(r => GameUi.Row(r, 40, 40, 44));
            Stepper("Picture size", Row(0), () => Mathf.RoundToInt(VrSession.Size * 100) + "%",
                () => Mathf.InverseLerp(VrSession.MinSize, VrSession.MaxSize, VrSession.Size),
                () => VrSession.Size -= VrSession.SizeStep, () => VrSession.Size += VrSession.SizeStep);
            Stepper("Lens distance", Row(1), () => Mathf.RoundToInt(VrSession.Spread * 100) + "%",
                () => Mathf.InverseLerp(VrSession.MinSpread, VrSession.MaxSpread, VrSession.Spread),
                () => VrSession.Spread -= VrSession.SpreadStep, () => VrSession.Spread += VrSession.SpreadStep);
            Stepper("Up / down", Row(2), () => VrSession.AlignText(VrSession.Lift),
                () => Mathf.InverseLerp(-VrSession.MaxLift, VrSession.MaxLift, VrSession.Lift),
                () => VrSession.Lift -= VrSession.AlignStep, () => VrSession.Lift += VrSession.AlignStep);
            Stepper("Left / right", Row(3), () => VrSession.AlignText(VrSession.Shift),
                () => Mathf.InverseLerp(-VrSession.MaxShift, VrSession.MaxShift, VrSession.Shift),
                () => VrSession.Shift -= VrSession.AlignStep, () => VrSession.Shift += VrSession.AlignStep);
            DetailText("Note", "○ or Esc goes back to Settings.", 16, GameUi.TextDim, Row(4), 30);
        }

        void Stepper(string name, float y, Func<int> read, Action<int> write) =>
            Stepper(name, y, () => (read() * 10) + "%", () => read() / (float)GameSettings.Steps, () => write(read() - 1), () => write(read() + 1));

        void Stepper(string name, float y, Func<string> text, Func<float> level, Action down, Action up)
        {
            var label = GameUi.Label(pauseDetail, name, name.ToUpperInvariant(), 18, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(label.rectTransform, 44, y, 250, 58);
            var value = GameUi.Label(pauseDetail, name + " value", "", 24, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.TopLeft(value.rectTransform, 452, y, 104, 58);
            var bar = GameUi.Bar(pauseDetail, name + " level", GameUi.Accent, 10);
            GameUi.TopLeft(bar.Rect, 300, y + 24, 80, 10);
            void Show() { value.text = text(); bar.Value = level(); }
            var less = GameUi.Button(pauseDetail, name + " down", () => { down(); Show(); }, GameButtonKind.Secondary, 26);
            StepperSign(less, "–");
            GameUi.TopLeft((RectTransform)less.transform, 390, y + 4, 58, 50);
            var more = GameUi.Button(pauseDetail, name + " up", () => { up(); Show(); }, GameButtonKind.Secondary, 26);
            StepperSign(more, "+");
            GameUi.TopLeft((RectTransform)more.transform, 560, y + 4, 58, 50);
            Show();
        }

        /// <summary>The − or + on a small stepper button, filling the button so it is never cut off.</summary>
        static void StepperSign(Button button, string sign)
        {
            var text = button.GetComponentInChildren<Text>();
            text.text = sign;
            GameUi.Stretch(text.rectTransform);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        void Toggle(string name, float y, Func<bool> read, Action<bool> write)
        {
            var label = GameUi.Label(pauseDetail, name, name.ToUpperInvariant(), 18, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(label.rectTransform, 44, y, 300, 58);
            Button button = null;
            button = GameUi.Button(pauseDetail, name + " switch", () =>
            {
                write(!read());
                button.GetComponentInChildren<Text>().text = read() ? "ON" : "OFF";
            }, GameButtonKind.Secondary, 20);
            button.GetComponentInChildren<Text>().text = read() ? "ON" : "OFF";
            GameUi.TopLeft((RectTransform)button.transform, 390, y + 4, 228, 50);
        }

        void DrawConfirmPage()
        {
            GameUi.Heading(pauseDetail, "Heading", confirmTitle, 30, GameUi.Text).rectTransform.Let(r => GameUi.Row(r, 60, 46, 44));
            DetailText("Body", confirmBody, 20, GameUi.TextDim, 124, 90);
            var confirm = GameUi.Button(pauseDetail, confirmLabel, () => { var act = confirmAction; confirmAction = null; act?.Invoke(); }, GameButtonKind.Danger, 22);
            GameUi.TopLeft((RectTransform)confirm.transform, 44, 240, 300, 64);
            var cancel = GameUi.Button(pauseDetail, "Cancel", () => ShowPausePage("main"), GameButtonKind.Secondary, 22);
            GameUi.TopLeft((RectTransform)cancel.transform, 364, 240, 300, 64);
        }
    }

    static class RectExtensions
    {
        /// <summary>Applies a layout call inline, so a builder line stays one line.</summary>
        public static void Let(this RectTransform rect, Action<RectTransform> apply) => apply(rect);
    }
}
