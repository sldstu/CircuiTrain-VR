using System;
using System.Collections.Generic;
using System.Linq;
using CircuiTrain.Session;
using CircuiTrain.Training;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Style;
using CircuiTrain.Vr;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The dashboard as the player's home (owner, 2026-10-19): the town at dusk behind everything, a
    /// short menu on the left, one large Continue card for the next mission (with a picture of its
    /// room), and the player's progress through the five locations on the right. Handbook (each job's
    /// steps) and Settings open over it. Built in code in the menus' own style, so it fits the phone's
    /// wide screen and the VR glasses' view; the older hand-laid layout in the scene is hidden.
    /// </summary>
    public partial class DashboardScreen
    {
        /// <summary>The five locations, their names as the map shows them, and their missions in order.</summary>
        static readonly (string id, string name, string[] missions)[] Places = {
            ("loc-training-academy", "Manong Ohmar's House & Garage", new[]{BoardAssessment.BasicsMissionId,BoardAssessment.ConnectMissionId,BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId}),
            ("loc-residential-house", "Residential House & Sari-Sari Store", new[]{BoardAssessment.ResIntroMissionId,BoardAssessment.ResSoloMissionId,BoardAssessment.RevvyMissionId}),
            ("loc-school-building", "School Building", new[]{BoardAssessment.SchIntroMissionId,BoardAssessment.SchSoloMissionId,BoardAssessment.FloaterMissionId}),
            ("loc-industrial-factory", "Industrial Factory", new[]{BoardAssessment.FacIntroMissionId,BoardAssessment.FacSoloMissionId,BoardAssessment.OverloadMissionId}),
            ("loc-power-plant", "Power Plant", new[]{BoardAssessment.PwrIntroMissionId,BoardAssessment.PwrSoloMissionId,BoardAssessment.ArchibaldMissionId}),
        };

        RectTransform home, continueCard, progressPanel, overlayPanel;
        RawImage continuePicture;
        Text playerName, playerHandle, continueKicker, continueTitle, continueBrief, continueStep, progressCount;
        GameBar progressBar;
        Button continueButton;
        readonly List<(Text name, Text status, Image icon)> placeRows = new List<(Text, Text, Image)>();
        readonly List<Text> bossRows = new List<Text>();
        string nextMission, nextPlace;
        bool campaignDone;

        /// <summary>The mission the Continue card starts, or null when the campaign is complete.</summary>
        public string ContinueMissionId => nextMission;
        /// <summary>The Continue card's location line, for checks.</summary>
        public string ContinueKicker => continueKicker != null ? continueKicker.text : "";
        /// <summary>The panel open over the dashboard ("handbook", "settings" or "").</summary>
        public string OpenPanel { get; private set; } = "";

        void BuildHome()
        {
            // The older layout stays in the scene, hidden; everything below is built here.
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            home = GameUi.Rect("Dashboard home", transform);
            GameUi.Stretch(home);
            home.SetAsLastSibling();

            var hero = new GameObject("Hero", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            hero.transform.SetParent(home, false);
            var heroImage = hero.GetComponent<RawImage>();
            heroImage.texture = Resources.Load<Texture2D>("Dashboard/hero");
            heroImage.color = heroImage.texture != null ? Color.white : GameUi.Background;
            heroImage.raycastTarget = false;
            var fitter = hero.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fitter.aspectRatio = 16f / 9f;

            var wordmark = new GameObject("Wordmark", typeof(RectTransform), typeof(RawImage));
            wordmark.transform.SetParent(home, false);
            var mark = wordmark.GetComponent<RawImage>();
            mark.texture = Resources.Load<Texture2D>("Dashboard/wordmark"); mark.raycastTarget = false;
            wordmark.SetActive(mark.texture != null);
            GameUi.Place((RectTransform)wordmark.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -18), new Vector2(250, 136));

            BuildLogoLoop(wordmark);
            BuildMenu();
            BuildContinueCard();
            BuildProgress();
        }

        VideoPlayer logoPlayer;
        RenderTexture logoTexture;
        RawImage logoImage;
        RectTransform logoRect, logoShade;
        float logoAspect = 16f / 9f;

        /// <summary>
        /// The game's animated logo, looping in the upper middle over the town. Its black background is
        /// left out by a "screen" blend, so only the logo shows. With the loop, the corner wordmark goes.
        /// </summary>
        void BuildLogoLoop(GameObject cornerWordmark)
        {
            var clip = Resources.Load<VideoClip>("Dashboard/logo_loop");
            var shader = Resources.Load<Shader>("Dashboard/ScreenBlend");
            if (clip == null || shader == null) return;
            cornerWordmark.SetActive(false);
            // A soft dark glow behind the logo, so it stands clear of the busy town picture.
            var shade = new GameObject("Logo shade", typeof(RectTransform), typeof(RawImage));
            shade.transform.SetParent(home, false);
            var shadeImage = shade.GetComponent<RawImage>(); shadeImage.texture = Glow(); shadeImage.raycastTarget = false;
            shadeImage.color = new Color(0.02f, 0.03f, 0.07f, .78f);
            logoShade = (RectTransform)shade.transform;
            GameUi.Place(logoShade, new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(-14, -280), new Vector2(1000, 430));
            var go = new GameObject("Logo loop", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(home, false);
            logoImage = go.GetComponent<RawImage>();
            logoImage.material = new Material(shader) { name = "Logo loop screen blend" };
            logoImage.raycastTarget = false;
            // Without the video tool's sparkle watermark (see IntroSplash.LogoCrop).
            logoImage.uvRect = IntroSplash.LogoCrop;
            float aspect = IntroSplash.CroppedAspect(clip);
            var fit = go.GetComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; fit.aspectRatio = aspect;
            // Upper middle, between the menu and the progress panel, above the Continue card.
            // Its black is see-through, so the frame can reach behind the panels; only the logo shows.
            logoRect = (RectTransform)go.transform;
            logoAspect = aspect;
            // Sized and placed in LateUpdate, which fits it between the panels and allows for the crop.
            GameUi.Place(logoRect, new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(-14, -280), Vector2.zero);
            logoTexture = new RenderTexture((int)Mathf.Max(16, clip.width), (int)Mathf.Max(16, clip.height), 0) { name = "Logo loop" };
            logoImage.texture = logoTexture;
            logoPlayer = go.AddComponent<VideoPlayer>();
            logoPlayer.playOnAwake = false; logoPlayer.isLooping = true; logoPlayer.skipOnDrop = true;
            logoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            logoPlayer.renderMode = VideoRenderMode.RenderTexture; logoPlayer.targetTexture = logoTexture;
            logoPlayer.source = VideoSource.VideoClip; logoPlayer.clip = clip;
        }
        /// <summary>
        /// The logo stays between the menu and the progress panel: with bigger text the screen is
        /// narrower in the layout's units, so the logo is made smaller to keep clear of both.
        /// </summary>
        void LateUpdate()
        {
            if (logoRect == null || home == null) return;
            // The video's frame is wider than the logo in it: about 80 % of the frame is logo.
            float room = home.rect.width - (40 + 380) - (40 + 400) - 56;
            float width = Mathf.Clamp(room / .8f, 520, 1120);
            if (Mathf.Abs(logoRect.sizeDelta.x - width) < 1) return;
            logoRect.sizeDelta = new Vector2(width, width / logoAspect);
            float scale = width / 1120f;
            var centre = new Vector2(-14, -280 * Mathf.Lerp(.75f, 1, scale));
            // The crop's middle is above the whole frame's: the picture moves up by as much, so the logo stays put.
            float frameHeight = width / (logoAspect * IntroSplash.LogoCrop.height);
            logoRect.anchoredPosition = centre + new Vector2(0, (IntroSplash.LogoCrop.center.y - .5f) * frameHeight);
            if (logoShade != null) { logoShade.sizeDelta = new Vector2(1000, 430) * scale; logoShade.anchoredPosition = centre; }
        }

        /// <summary>A round soft-edged spot: solid in the middle, fading out to the edges.</summary>
        static Texture2D Glow()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Dashboard logo shade" };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1;
                    float a = 1 - Mathf.SmoothStep(.35f, 1f, Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            texture.Apply();
            return texture;
        }
        void PlayLogo(bool play)
        {
            if (logoPlayer == null) return;
            if (play) logoPlayer.Play(); else logoPlayer.Stop();
        }
        /// <summary>The logo loop is playing on the home screen.</summary>
        public bool LogoPlaying => logoPlayer != null && logoPlayer.isPlaying;

        // ---------------------------------------------------------------- left: who is playing, and the menu
        void BuildMenu()
        {
            var menu = GameUi.Panel(home, "Menu", GameUi.WithAlpha(GameUi.PanelColor, .9f), null, true).rectTransform;
            // As tall as its buttons; under the corner wordmark, or level with the progress panel when the logo loop replaces it.
            bool loop = logoPlayer != null;
            GameUi.Place(menu, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, loop ? -40 : -168), new Vector2(380, 452));
            GameUi.Stripe(menu, GameUi.Accent, 5f);
            var kicker = GameUi.Label(menu, "Kicker", "PLAYER", 14, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(kicker.rectTransform, 32, 26, 320, 20);
            playerName = GameUi.Label(menu, "Name", "", 26, GameUi.Text, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(playerName.rectTransform, 32, 48, 320, 34);
            playerName.horizontalOverflow = HorizontalWrapMode.Wrap; playerName.resizeTextForBestFit = true;
            playerName.resizeTextMinSize = 16; playerName.resizeTextMaxSize = 26;
            playerHandle = GameUi.Label(menu, "Handle", "", 15, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
            GameUi.TopLeft(playerHandle.rectTransform, 32, 84, 320, 22);

            var column = GameUi.Rect("Buttons", menu);
            column.anchorMin = new Vector2(0, 0); column.anchorMax = new Vector2(1, 1);
            column.offsetMin = new Vector2(28, 28); column.offsetMax = new Vector2(-28, -124);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            MenuButton(column, "Missions", OnMissionsPressed, GameUi.Skin.iconChevron);
            MenuButton(column, "Handbook", () => ShowPanel("handbook"), GameUi.Skin.iconBook);
            MenuButton(column, "Settings", () => ShowPanel("settings"), GameUi.Skin.iconGear);
            MenuButton(column, "Sign out", () => Flow.GoTo(ScreenId.Login), GameUi.Skin.iconExit, GameButtonKind.Quiet);
        }

        static void MenuButton(Transform parent, string label, Action action, Sprite icon, GameButtonKind kind = GameButtonKind.Secondary)
        {
            var button = GameUi.Button(parent, label, action, kind, 22, icon);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
        }

        // ---------------------------------------------------------------- middle: the next mission
        void BuildContinueCard()
        {
            var card = GameUi.Panel(home, "Continue", GameUi.WithAlpha(GameUi.PanelColor, .96f), GameUi.Accent, true);
            continueCard = card.rectTransform;
            continueCard.anchorMin = new Vector2(0, 0); continueCard.anchorMax = new Vector2(1, 0); continueCard.pivot = new Vector2(.5f, 0);
            continueCard.offsetMin = new Vector2(40 + 380 + 28, 40); continueCard.offsetMax = new Vector2(-(40 + 400 + 28), 40 + 330);

            // The mission's own room, fading into the card on the left so its words stay readable.
            var mask = GameUi.Rect("Picture", continueCard); GameUi.Stretch(mask, 3);
            mask.gameObject.AddComponent<RectMask2D>();
            var picture = new GameObject("Room", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            picture.transform.SetParent(mask, false);
            continuePicture = picture.GetComponent<RawImage>(); continuePicture.raycastTarget = false;
            var fit = picture.GetComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1680f / 720f;
            var fade = new GameObject("Fade", typeof(RectTransform), typeof(RawImage));
            fade.transform.SetParent(mask, false); GameUi.Stretch((RectTransform)fade.transform);
            var fadeImage = fade.GetComponent<RawImage>(); fadeImage.texture = Fade(); fadeImage.raycastTarget = false;

            continueKicker = GameUi.Label(continueCard, "Location", "", 16, GameUi.Accent, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(continueKicker.rectTransform, 40, 32, 760, 24);
            continueTitle = GameUi.Heading(continueCard, "Mission", "", 44, GameUi.Text);
            GameUi.TopLeft(continueTitle.rectTransform, 40, 60, 760, 58);
            continueTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            continueBrief = GameUi.Label(continueCard, "Brief", "", 18, GameUi.Text, FontStyle.Normal, TextAnchor.UpperLeft);
            GameUi.TopLeft(continueBrief.rectTransform, 40, 124, 560, 80);
            continueStep = GameUi.Label(continueCard, "Step", "", 15, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(continueStep.rectTransform, 40, 210, 560, 22);
            continueButton = GameUi.Button(continueCard, "Continue", OnContinuePressed, GameButtonKind.Primary, 24, GameUi.Skin.iconPlay);
            GameUi.Place((RectTransform)continueButton.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 32), new Vector2(320, 68));
        }

        /// <summary>A left-to-right fade: the card's colour on the left, clear on the right.</summary>
        static Texture2D Fade()
        {
            var texture = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Dashboard card fade" };
            var colour = GameUi.PanelColor;
            for (int x = 0; x < 64; x++)
            {
                float t = x / 63f;
                texture.SetPixel(x, 0, GameUi.WithAlpha(colour, Mathf.Lerp(.97f, .08f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .85f, t)))));
            }
            texture.Apply();
            return texture;
        }

        // ---------------------------------------------------------------- right: progress
        void BuildProgress()
        {
            progressPanel = GameUi.Panel(home, "Progress", GameUi.WithAlpha(GameUi.PanelColor, .92f), null, true).rectTransform;
            progressPanel.anchorMin = new Vector2(1, 0); progressPanel.anchorMax = new Vector2(1, 1); progressPanel.pivot = new Vector2(1, .5f);
            progressPanel.offsetMin = new Vector2(-(40 + 400), 40); progressPanel.offsetMax = new Vector2(-40, -40);
            GameUi.Heading(progressPanel, "Heading", "YOUR PROGRESS", 22, GameUi.Accent).rectTransform.Let(r => GameUi.TopLeft(r, 28, 24, 340, 30));
            progressCount = GameUi.Label(progressPanel, "Count", "", 16, GameUi.Text, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(progressCount.rectTransform, 28, 60, 340, 22);
            progressBar = GameUi.Bar(progressPanel, "Bar", GameUi.Accent, 10);
            GameUi.TopLeft(progressBar.Rect, 28, 88, 344, 10);
            for (int i = 0; i < Places.Length; i++)
            {
                float y = 116 + i * 58;
                var row = GameUi.Panel(progressPanel, "Location " + (i + 1), GameUi.WithAlpha(GameUi.Inset, .9f), GameUi.BorderSoft, false).rectTransform;
                GameUi.TopLeft(row, 24, y, 352, 50);
                var icon = GameUi.Icon(row, "Status", GameUi.Skin.lockClosed, GameUi.TextFaint, 20);
                GameUi.Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(20, 20));
                var name = GameUi.Label(row, "Name", (i + 1) + "  " + Places[i].name, 15, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
                GameUi.Stretch(name.rectTransform, 44, 0, 96, 0);
                name.horizontalOverflow = HorizontalWrapMode.Wrap; name.resizeTextForBestFit = true; name.resizeTextMinSize = 11; name.resizeTextMaxSize = 15;
                var status = GameUi.Label(row, "State", "", 14, GameUi.TextDim, FontStyle.Bold, TextAnchor.MiddleRight);
                GameUi.Stretch(status.rectTransform, 250, 0, 14, 0);
                placeRows.Add((name, status, icon));
            }
            float bossTop = 116 + Places.Length * 58 + 14;
            GameUi.Label(progressPanel, "Bosses", "BEST HP AGAINST EACH BOSS", 14, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft)
                .rectTransform.Let(r => GameUi.TopLeft(r, 28, bossTop, 340, 20));
            for (int i = 0; i < 6; i++)
            {
                var line = GameUi.Label(progressPanel, "Boss " + i, "", 14, GameUi.Text, FontStyle.Normal, TextAnchor.UpperLeft);
                GameUi.TopLeft(line.rectTransform, 28, bossTop + 24 + i * 20, 340, 20);
                bossRows.Add(line);
            }
        }

        // ---------------------------------------------------------------- filling it in
        void RefreshHome()
        {
            if (home == null) return;
            PlayLogo(true);
            var training = Services?.Training;
            var account = training?.Account;
            playerName.text = account?.FullName ?? PlayerProfileStore.Load()?.FullName ?? "Guest";
            playerHandle.text = account != null ? "@" + account.username : "";

            // The next mission: the first open one not yet cleared, in campaign order.
            nextMission = null; nextPlace = null; campaignDone = true;
            int done = 0, total = 0;
            for (int i = 0; i < Places.Length; i++)
            {
                int cleared = 0, open = 0;
                foreach (var id in Places[i].missions)
                {
                    total++;
                    var state = Progress != null ? Progress.GetLockState(id) : MissionLockState.Locked;
                    if (state == MissionLockState.Completed) { cleared++; done++; continue; }
                    if (state != MissionLockState.Locked) open++;
                    campaignDone = false;
                    if (nextMission == null && state != MissionLockState.Locked) { nextMission = id; nextPlace = Places[i].id; }
                }
                var row = placeRows[i];
                bool all = cleared == Places[i].missions.Length, locked = cleared == 0 && open == 0;
                row.status.text = all ? "Cleared" : locked ? "Locked" : cleared + " of " + Places[i].missions.Length;
                row.status.color = all ? GameUi.SuccessBright : locked ? GameUi.TextFaint : GameUi.Accent;
                row.name.color = locked ? GameUi.TextDim : GameUi.Text;
                row.icon.sprite = all ? GameUi.Skin.iconCheck : locked ? GameUi.Skin.lockClosed : GameUi.Skin.iconPlay;
                row.icon.color = row.status.color;
            }
            progressCount.text = done + " of " + total + " missions cleared";
            progressBar.Value = total > 0 ? done / (float)total : 0;

            // Best HP against each boss, from this player's saved results.
            var history = training?.History() ?? Array.Empty<AttemptRecord>();
            string[] bosses = { BoardAssessment.MadameMissionId, BoardAssessment.RevengeMissionId, BoardAssessment.RevvyMissionId,
                BoardAssessment.FloaterMissionId, BoardAssessment.OverloadMissionId, BoardAssessment.ArchibaldMissionId };
            for (int i = 0; i < bosses.Length; i++)
            {
                var runs = history.Where(a => a.missionId == bosses[i] && a.IsValid).ToArray();
                string name = i == 1 ? "Madame Short's revenge" : BoardAssessment.BossName(bosses[i]);
                bossRows[i].text = runs.Length == 0 ? name + ":  not yet faced" : name + ":  " + Mathf.RoundToInt(runs.Max(a => a.score)) + " HP";
                bossRows[i].color = runs.Length == 0 ? GameUi.TextFaint : runs.Any(a => a.outcome == AttemptOutcome.Passed) ? GameUi.Text : GameUi.TextDim;
            }

            // The Continue card.
            if (campaignDone)
            {
                continueKicker.text = "ALL FIVE LOCATIONS CLEARED";
                continueTitle.text = "Campaign complete";
                continueBrief.text = "Play any mission again from the map to beat your best HP.";
                continueStep.text = done + " of " + total + " missions cleared";
                SetButton("Open the map");
                continuePicture.texture = Resources.Load<Texture2D>("Dashboard/hero");
                continuePicture.enabled = continuePicture.texture != null;
                return;
            }
            int place = Array.FindIndex(Places, p => p.id == nextPlace);
            var mission = nextMission != null ? Missions?.GetMission(nextMission) : null;
            var missions = place >= 0 ? Places[place].missions : Array.Empty<string>();
            int index = Array.IndexOf(missions, nextMission);
            continueKicker.text = place >= 0 ? ("LOCATION " + (place + 1) + " · " + Places[place].name).ToUpperInvariant() : "";
            continueTitle.text = mission?.Title ?? "Missions";
            continueBrief.text = mission?.BriefingText ?? "";
            string boss = BoardAssessment.BossName(nextMission ?? "");
            continueStep.text = "MISSION " + (index + 1) + " OF " + missions.Length + (boss != null ? "  ·  BOSS: " + boss.ToUpperInvariant() : "");
            bool started = nextMission != null && Progress != null && Progress.GetRating(nextMission) != null;
            SetButton(index == 0 && !started ? "Start" : "Continue");
            continuePicture.texture = place >= 0 ? Resources.Load<Texture2D>("Dashboard/Rooms/" + (place + 1)) ?? Resources.Load<Texture2D>("Dashboard/hero") : null;
            continuePicture.enabled = continuePicture.texture != null;
        }

        void SetButton(string label)
        {
            continueButton.name = label;
            var text = continueButton.GetComponentInChildren<Text>();
            if (text != null) text.text = label.ToUpperInvariant();
        }

        void OnContinuePressed()
        {
            if (campaignDone || nextMission == null) { Flow.GoTo(ScreenId.MissionSelect); return; }
            // Through the mission's briefing, as from the map, so Back returns to its location.
            Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(nextMission, nextPlace));
        }

        // ---------------------------------------------------------------- Handbook and Settings, over the dashboard
        void ShowPanel(string which)
        {
            ClosePanel();
            OpenPanel = which;
            var backdrop = GameUi.Backdrop(home, "Panel backdrop", .78f).rectTransform;
            overlayPanel = backdrop;
            var panel = GameUi.Panel(backdrop, which == "handbook" ? "Handbook" : "Settings", GameUi.WithAlpha(GameUi.PanelColor, .98f), GameUi.Accent, true).rectTransform;
            bool book = which == "handbook";
            GameUi.Place(panel, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, book ? new Vector2(1500, 780) : new Vector2(760, 856));
            FitToCanvas.On(panel);
            GameUi.Stripe(panel, GameUi.Accent, 5f);
            GameUi.Heading(panel, "Title", book ? "Handbook" : "Settings", 34, GameUi.Accent).rectTransform.Let(r => GameUi.TopLeft(r, 40, 28, 600, 44));
            var close = GameUi.Button(panel, "Close", ClosePanel, GameButtonKind.Secondary, 20);
            GameUi.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -26), new Vector2(170, 54));
            if (book) BuildHandbook(panel); else BuildSettings(panel);
            GameUi.Select(close);
        }

        void ClosePanel()
        {
            if (overlayPanel != null) { overlayPanel.gameObject.SetActive(false); Destroy(overlayPanel.gameObject); }
            overlayPanel = null;
            if (OpenPanel != "") { OpenPanel = ""; GameUi.Select(continueButton); }
        }

        /// <summary>Every mission's "now remember" steps, location by location.</summary>
        void BuildHandbook(RectTransform panel)
        {
            var list = GameUi.Rect("Missions", panel);
            list.anchorMin = new Vector2(0, 0); list.anchorMax = new Vector2(0, 1); list.pivot = new Vector2(0, 1);
            list.offsetMin = new Vector2(40, 32); list.offsetMax = new Vector2(40 + 440, -96);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            var page = GameUi.Rect("Steps", panel);
            page.anchorMin = new Vector2(0, 0); page.anchorMax = new Vector2(1, 1);
            page.offsetMin = new Vector2(40 + 440 + 32, 32); page.offsetMax = new Vector2(-40, -96);
            Button first = null;
            for (int i = 0; i < Places.Length; i++)
            {
                var header = GameUi.Label(list, "Location " + (i + 1), ("LOCATION " + (i + 1) + " · " + Places[i].name).ToUpperInvariant(), 13, GameUi.TextDim, FontStyle.Bold, TextAnchor.LowerLeft);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
                foreach (var id in Places[i].missions)
                {
                    string missionId = id;
                    var title = Missions?.GetMission(id)?.Title ?? id;
                    var button = GameUi.Button(list, title, () => ShowSteps(page, missionId), GameButtonKind.Quiet, 16);
                    button.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
                    if (first == null) first = button;
                }
            }
            ShowSteps(page, nextMission ?? BoardAssessment.BasicsMissionId);
        }

        void ShowSteps(RectTransform page, string missionId)
        {
            foreach (Transform child in page) Destroy(child.gameObject);
            var steps = JobSteps.For(missionId) ?? Array.Empty<JobSteps.Step>();
            var title = GameUi.Label(page, "Title", JobSteps.Title(missionId) ?? "", 22, GameUi.Guide, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(title.rectTransform, 0, 0, 920, 30);
            var mission = GameUi.Label(page, "Mission", Missions?.GetMission(missionId)?.Title ?? "", 16, GameUi.TextDim, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.TopLeft(mission.rectTransform, 0, 32, 920, 22);
            for (int i = 0; i < steps.Length; i++)
            {
                float y = 66 + i * 82;
                var row = GameUi.Panel(page, "Step " + (i + 1), GameUi.WithAlpha(GameUi.Inset, .9f), GameUi.BorderSoft, false).rectTransform;
                GameUi.TopLeft(row, 0, y, 920, 74);
                var number = GameUi.Label(row, "Number", (i + 1).ToString(), 26, GameUi.Guide, FontStyle.Bold, TextAnchor.MiddleCenter);
                GameUi.TopLeft(number.rectTransform, 8, 0, 44, 74);
                var what = GameUi.Label(row, "Do", steps[i].Do, 19, GameUi.Text, FontStyle.Bold, TextAnchor.UpperLeft);
                GameUi.TopLeft(what.rectTransform, 62, 8, 840, 26);
                var why = GameUi.Label(row, "Why", steps[i].Why, 15, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft);
                why.horizontalOverflow = HorizontalWrapMode.Wrap;
                GameUi.TopLeft(why.rectTransform, 62, 34, 840, 38);
            }
        }

        /// <summary>The same settings as the pause menu, kept on this device.</summary>
        void BuildSettings(RectTransform panel)
        {
            float y = 110;
            Stepper(panel, "Volume", ref y, () => GameSettings.Volume * 10 + "%", () => GameSettings.Volume--, () => GameSettings.Volume++);
            Stepper(panel, "Music", ref y, () => GameSettings.Music * 10 + "%", () => GameSettings.Music--, () => GameSettings.Music++);
            Stepper(panel, "Voices", ref y, () => GameSettings.Voices * 10 + "%", () => GameSettings.Voices--, () => GameSettings.Voices++);
            Stepper(panel, "Room sound", ref y, () => GameSettings.Ambience * 10 + "%", () => GameSettings.Ambience--, () => GameSettings.Ambience++);
            Toggle(panel, "Menu sounds", ref y, () => GameSettings.MenuSounds, v => GameSettings.MenuSounds = v);
            Toggle(panel, "Camera shake", ref y, () => GameSettings.CameraShake, v => GameSettings.CameraShake = v);
            Stepper(panel, "Text size", ref y, () => GameSettings.TextSize + "%",
                () => GameSettings.TextSize -= GameSettings.TextSizeStep, () => GameSettings.TextSize += GameSettings.TextSizeStep);
            Toggle(panel, "Controller on screen", ref y, () => GameSettings.ControllerOnScreen, v => GameSettings.ControllerOnScreen = v);
            if (VrSession.Supported)
            {
                Toggle(panel, "VR glasses", ref y, () => VrSession.Running, on => { if (on) VrSession.Enter(); else VrSession.Exit(); VrSession.Preferred = VrSession.Running; });
                // The same fit page as after logging in: size, lens distance, up / down and left / right.
                var fit = GameUi.Button(panel, "Fit the VR picture", () => VrSetupPanel.ShowFit(null), GameButtonKind.Secondary, 20, GameUi.Skin.iconChevron);
                GameUi.TopLeft((RectTransform)fit.transform, 44, y, 626, 56);
                y += 66;
            }
            GameUi.Label(panel, "Note", "Settings are kept on this device.", 15, GameUi.TextDim, FontStyle.Normal, TextAnchor.UpperLeft)
                .rectTransform.Let(r => GameUi.TopLeft(r, 44, y + 10, 600, 24));
        }

        static void Stepper(RectTransform panel, string name, ref float y, Func<string> read, Action down, Action up)
        {
            var label = GameUi.Label(panel, name, name.ToUpperInvariant(), 18, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(label.rectTransform, 44, y, 300, 56);
            var value = GameUi.Label(panel, name + " value", read(), 22, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.TopLeft(value.rectTransform, 490, y, 100, 56);
            var less = GameUi.Button(panel, name + " down", () => { down(); GameSettings.Apply(); value.text = read(); }, GameButtonKind.Secondary, 24);
            StepperSign(less, "−");
            GameUi.TopLeft((RectTransform)less.transform, 410, y, 72, 56);
            var more = GameUi.Button(panel, name + " up", () => { up(); GameSettings.Apply(); value.text = read(); }, GameButtonKind.Secondary, 24);
            StepperSign(more, "+");
            GameUi.TopLeft((RectTransform)more.transform, 598, y, 72, 56);
            y += 66;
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

        static void Toggle(RectTransform panel, string name, ref float y, Func<bool> read, Action<bool> write)
        {
            var label = GameUi.Label(panel, name, name.ToUpperInvariant(), 18, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            GameUi.TopLeft(label.rectTransform, 44, y, 300, 56);
            Button button = null;
            button = GameUi.Button(panel, name + " switch", () =>
            {
                write(!read()); GameSettings.Apply();
                button.GetComponentInChildren<Text>().text = read() ? "ON" : "OFF";
            }, GameButtonKind.Secondary, 20);
            button.GetComponentInChildren<Text>().text = read() ? "ON" : "OFF";
            GameUi.TopLeft((RectTransform)button.transform, 410, y, 260, 56);
            y += 66;
        }
    }
}
