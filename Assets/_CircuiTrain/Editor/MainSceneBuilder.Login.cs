using System.Collections.Generic;
using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Login / Register screen from the approved design in
    /// <c>login_register_reference.html</c>: two views — <c>[data-view="login"]</c> and
    /// <c>[data-view="register"]</c> — with only one active at a time.
    ///
    /// <para>
    /// <b>Everything inside the card is measured from that file.</b> Colours are its custom
    /// properties, proportions are its <c>px</c> values, and the structure follows its element tree:
    /// panel → panel-head → form → status-line → switch-line, with each <c>.field</c> holding a
    /// label, an input well and a message that only exists while the field is rejected.
    /// </para>
    ///
    /// <para>
    /// <b>Two deliberate departures, both requested.</b> The reference stacks one centred 440px
    /// column — wordmark, card, note — which reads too small on a 1920x1080 canvas. Here the brand
    /// holds one half of the screen and the card the other, and everything in the card is drawn at
    /// <see cref="AccessScreenArt.Scale"/>. Every measurement is still the reference's own value,
    /// multiplied through <see cref="AccessPx"/>; nothing is re-proportioned by eye.
    /// </para>
    ///
    /// <para>
    /// <b>Flow, not anchors.</b> The reference's error messages and status bar push the panel
    /// taller when they appear, so the card is built from nested layout groups with content size
    /// fitters rather than fixed positions. Showing an error grows the panel by exactly the height
    /// CSS would have given it.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        // -- :root -------------------------------------------------------------------------------
        private static readonly Color AccessBg = AccessHex(0x0A0E1A);
        private static readonly Color AccessPanel = AccessHex(0x141B2E);
        private static readonly Color AccessPanelRaised = AccessHex(0x17203A);
        private static readonly Color AccessBorder = AccessHex(0x2A3550);
        private static readonly Color AccessBorderSoft = AccessHex(0x1E2740);
        private static readonly Color AccessInputBg = AccessHex(0x0E1424);
        private static readonly Color AccessAccent = AccessHex(0xF2A900);
        private static readonly Color AccessAccentHover = AccessHex(0xFFBC1F);
        private static readonly Color AccessAccentInk = AccessHex(0x241800);
        private static readonly Color AccessSuccess = AccessHex(0x4CAF50);
        private static readonly Color AccessDanger = AccessHex(0xE63946);
        private static readonly Color AccessText = AccessHex(0xE8E8EC);
        private static readonly Color AccessTextDim = AccessHex(0x8A8FA3);
        private static readonly Color AccessTextFaint = AccessHex(0x545C74);

        /// <summary>--focus-ring: rgba(242, 169, 0, 0.35)</summary>
        private static readonly Color AccessFocusRing = new Color(242f / 255f, 169f / 255f, 0f, 0.35f);

        /// <summary>.panel::after — #B87F0C at opacity 0.7.</summary>
        private static readonly Color AccessCornerAccent = new Color(0xB8 / 255f, 0x7F / 255f, 0x0C / 255f, 0.7f);

        /// <summary>#grid stroke.</summary>
        private static readonly Color AccessBackdropGrid = AccessHex(0x141C30);

        // -- Card metrics ------------------------------------------------------------------------
        // Read these as the reference's CSS: a 440px card, 30px 28px 28px of padding, fields 14px
        // apart, and so on. AccessPx puts each one at the card's scale.
        private static readonly float AccessPanelWidth = AccessPx(440f);   // .panel max-width
        private static readonly float AccessPanelPadTop = AccessPx(30f);   // .panel padding
        private static readonly float AccessPanelPadSide = AccessPx(28f);
        private static readonly float AccessPanelPadBottom = AccessPx(28f);
        private static readonly float AccessContentWidth = AccessPanelWidth - AccessPanelPadSide * 2f;
        private static readonly float AccessHeadHeight = AccessPx(45f);    // 19px title line + 22px margin-bottom
        private static readonly float AccessLabelHeight = AccessPx(14f);   // .field-label
        private static readonly float AccessFieldSpacing = AccessPx(6f);   // label margin-bottom / error margin-top
        private static readonly float AccessWellHeight = AccessPx(40f);    // .field-icon height drives the well
        private static readonly float AccessErrorHeight = AccessPx(14f);   // .field-error
        private static readonly float AccessFieldGap = AccessPx(14f);      // .field margin-bottom
        private static readonly float AccessIconSlot = AccessPx(36f);      // .field-icon width
        private static readonly float AccessIconSize = AccessPx(16f);
        private static readonly float AccessInputPad = AccessPx(11f);      // .field-input-wrap input padding
        private static readonly float AccessRowGap = AccessPx(12f);        // .field-row gap
        private static readonly float AccessButtonHeight = AccessPx(44f);  // 13px padding + 18px line + 13px padding
        private static readonly float AccessButtonGap = AccessPx(8f);      // .btn margin-top
        private static readonly float AccessButtonIconGap = AccessPx(9f);  // .btn gap
        private static readonly float AccessStatusHeight = AccessPx(35f);  // 10px padding + 15px line + 10px padding
        private static readonly float AccessStatusGap = AccessPx(16f);     // .status-line margin-top
        private static readonly float AccessSwitchHeight = AccessPx(16f);
        private static readonly float AccessSwitchGap = AccessPx(18f);     // .switch-line margin-top
        private static readonly float AccessFocusRingWidth = AccessPx(3f); // the focus ring's 3px spread

        /// <summary>.field-row — two equal columns with the reference's gutter between them.</summary>
        private static readonly float AccessHalfFieldWidth = Mathf.Floor((AccessContentWidth - AccessRowGap) * 0.5f);

        // Font sizes, rounded to whole pixels from the reference's values.
        private static readonly int AccessTitleSize = AccessPx(19f);
        private static readonly int AccessPillSize = AccessPx(11f);
        private static readonly int AccessLabelSize = AccessPx(11.5f);
        private static readonly int AccessInputSize = AccessPx(13.5f);
        private static readonly int AccessErrorSize = AccessPx(11.5f);
        private static readonly int AccessButtonSize = AccessPx(14.5f);
        private static readonly int AccessSwitchSize = AccessPx(13f);
        private static readonly int AccessStatusSize = AccessPx(12.5f);
        private static readonly int AccessSmallSize = AccessPx(12f);

        // -- Screen layout -------------------------------------------------------------------------

        /// <summary>How far each column's centre sits from the middle of the screen.</summary>
        private const float AccessColumnOffset = 440f;

        /// <summary>The brand column's width — the wordmark's, with room for the note to wrap under it.</summary>
        private const float AccessBrandWidth = 560f;

        /// <summary>
        /// The wordmark, keeping the artwork's own 2400x1309 ratio. It leads half the screen here
        /// rather than sitting above a narrow column, so it is drawn well past the reference's 46px
        /// cap height.
        /// </summary>
        private static readonly Vector2 AccessWordmarkSize = new Vector2(540f, 295f);

        private const float AccessTaglineGap = 14f;    // .tagline margin-top
        private const float AccessNoteGap = 44f;       // the note's own breathing room under the tagline

        private const string AccessWordmarkPath = "Assets/_CircuiTrain/Art/UI/Brand/CircuiTrain_wordmark.png";

        /// <summary>
        /// Adds the Login / Register screen to the scene that is <b>currently open</b> and points
        /// the flow controller at it, without rebuilding anything else.
        ///
        /// <para>
        /// "Build Main Scene" starts from an empty scene and would discard the hand-placed work in
        /// Main.unity — the mission map nodes among it — so this follows
        /// <see cref="UiKitRetrofit"/>'s approach instead: call the same builder function against
        /// the live scene and register the result. Re-running replaces the previous Login screen
        /// rather than adding a second one.
        /// </para>
        /// </summary>
        [MenuItem("CircuiTrain/Setup/Add Login Screen To Open Scene", priority = 41)]
        public static void AddLoginScreenToOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[MainSceneBuilder] No saved scene is open. Open Main.unity first.");
                return;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            var flow = Object.FindAnyObjectByType<ScreenFlowController>();

            if (canvas == null || flow == null)
            {
                Debug.LogError("[MainSceneBuilder] The open scene has no Canvas or ScreenFlowController. " +
                               "This tool adds a screen to the built UI shell; it does not create it.");
                return;
            }

            AccessScreenArt.EnsureGenerated();

            // Drop any previous build of this screen so the tool is safe to re-run.
            foreach (var stale in Object.FindObjectsByType<LoginScreen>(FindObjectsInactive.Include))
            {
                Object.DestroyImmediate(stale.gameObject);
            }

            UiScreen screen = BuildLoginScreen(canvas.transform);
            PlaceBeforeOverlays(canvas.transform, screen.transform);
            RegisterScreenWithFlow(flow, screen, ScreenId.Login);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[MainSceneBuilder] Rebuilt the Login / Register screen in '{scene.name}' from the reference design " +
                      "and set it as the starting screen. Saved.");
        }

        /// <summary>Builds the whole screen and wires every reference <see cref="LoginScreen"/> needs.</summary>
        private static UiScreen BuildLoginScreen(Transform canvas)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Login");
            var screen = root.AddComponent<LoginScreen>();
            Transform t = root.transform;

            BuildAccessBackdrop(t);

            // .versionTag — fixed to the viewport, not to either column.
            UiBuildKit.CreateText(t, "VersionTag", "VER. 1.0.0", AccessSmallSize, AccessTextFaint,
                FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(300f, 24f));

            BuildAccessBrand(t);

            // The card's column, mirrored across the middle from the brand. Both views live in it and
            // only one is ever active, so its height is whichever view is showing.
            RectTransform stage = AccessColumn(t, "Stage", AccessPanelWidth, 0f, TextAnchor.UpperCenter);
            UiBuildKit.SetRect(stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(AccessColumnOffset, 0f), new Vector2(AccessPanelWidth, 0f));

            GameObject loginView = BuildLoginView(stage, out AccessFieldView loginId, out AccessFieldView loginPassword,
                out Button loginSubmit, out Button toRegisterLink, out StatusLineView loginStatus);

            GameObject registerView = BuildRegisterView(stage, out AccessFieldView[] registerFields,
                out Button registerSubmit, out Button toLoginLink, out StatusLineView registerStatus);

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "stage", stage);
                UiBuildKit.SetRef(so, "loginView", loginView);
                UiBuildKit.SetRef(so, "registerView", registerView);

                UiBuildKit.SetRef(so, "loginIdField", loginId);
                UiBuildKit.SetRef(so, "loginPasswordField", loginPassword);
                UiBuildKit.SetRef(so, "loginSubmit", loginSubmit);
                UiBuildKit.SetRef(so, "toRegisterLink", toRegisterLink);
                UiBuildKit.SetRef(so, "loginStatus", loginStatus);

                UiBuildKit.SetRef(so, "firstNameField", registerFields[0]);
                UiBuildKit.SetRef(so, "lastNameField", registerFields[1]);
                UiBuildKit.SetRef(so, "usernameField", registerFields[2]);
                UiBuildKit.SetRef(so, "emailField", registerFields[3]);
                UiBuildKit.SetRef(so, "passwordField", registerFields[4]);
                UiBuildKit.SetRef(so, "confirmPasswordField", registerFields[5]);
                UiBuildKit.SetRef(so, "registerSubmit", registerSubmit);
                UiBuildKit.SetRef(so, "toLoginLink", toLoginLink);
                UiBuildKit.SetRef(so, "registerStatus", registerStatus);

                UiBuildKit.SetEnum(so, "nextScreen", (int)ScreenId.Dashboard);
                UiBuildKit.SetFloat(so, "handoffSeconds", 0.9f);
            });

            // The screen opens on whichever view the device's state calls for; both are left active
            // in the scene so the panel measures correctly on the first frame.
            return screen;
        }

        // -- Backdrop ----------------------------------------------------------------------------

        /// <summary>
        /// .backdrop — flat <c>--bg</c>, the 46px grid and 230px trace patterns over it, then the two
        /// very low-opacity radial washes from <c>.backdrop::after</c>. This is the page rather than
        /// the card, so it stays at the reference's own scale.
        /// </summary>
        private static void BuildAccessBackdrop(Transform screen)
        {
            var backdrop = new GameObject("Backdrop", typeof(RectTransform));
            backdrop.transform.SetParent(screen, false);
            UiBuildKit.StretchFull(backdrop.GetComponent<RectTransform>());

            UiBuildKit.CreateStretchedImage(backdrop.transform, "Base", AccessBg);

            AccessTiledLayer(backdrop.transform, "Grid", AccessScreenArt.BackdropGridPath, 46f, AccessBackdropGrid);
            AccessTiledLayer(backdrop.transform, "Traces", AccessScreenArt.BackdropTracesPath, 230f, Color.white);

            // radial-gradient(ellipse 900px 600px at 50% 15%, rgba(242,169,0,0.05), transparent 65%)
            AccessGlow(backdrop.transform, "GlowAmber", AccessScreenArt.Glow65Path,
                new Vector2(0f, 540f - 0.15f * 1080f), new Vector2(1800f, 1200f),
                new Color(AccessAccent.r, AccessAccent.g, AccessAccent.b, 0.05f));

            // radial-gradient(ellipse 700px 500px at 50% 100%, rgba(139,63,217,0.04), transparent 60%)
            AccessGlow(backdrop.transform, "GlowViolet", AccessScreenArt.Glow60Path,
                new Vector2(0f, -540f), new Vector2(1400f, 1000f),
                new Color(0x8B / 255f, 0x3F / 255f, 0xD9 / 255f, 0.04f));
        }

        /// <summary>A full-screen repeat of one pattern tile, at its authored period.</summary>
        private static void AccessTiledLayer(Transform parent, string name, string texturePath, float period, Color tint)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                Debug.LogWarning($"[MainSceneBuilder] Pattern '{texturePath}' is missing — run CircuiTrain/Setup/Generate Access Screen Art.");
                return;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            UiBuildKit.StretchFull(go.GetComponent<RectTransform>());

            var raw = go.GetComponent<RawImage>();
            raw.texture = texture;
            raw.color = tint;
            raw.raycastTarget = false;
            raw.uvRect = new Rect(0f, 0f, 1920f / period, 1080f / period);
        }

        private static void AccessGlow(Transform parent, string name, string spritePath, Vector2 position, Vector2 size, Color tint)
        {
            var image = UiBuildKit.CreateImage(parent, name, tint,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

            image.sprite = UiBuildKit.LoadSprite(spritePath);
            image.raycastTarget = false;
        }

        // -- Brand column --------------------------------------------------------------------------

        /// <summary>
        /// The brand half of the screen: the wordmark, the tagline under it, and the note about
        /// where the profile is kept. The reference stacks these above the card; moving them
        /// opposite it is what leaves the card's column free to grow when every field is rejected.
        /// </summary>
        private static void BuildAccessBrand(Transform screen)
        {
            RectTransform brand = AccessColumn(screen, "Brand", AccessBrandWidth, AccessTaglineGap, TextAnchor.UpperCenter);
            UiBuildKit.SetRect(brand, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-AccessColumnOffset, 0f), new Vector2(AccessBrandWidth, 0f));

            var mark = new GameObject("Wordmark", typeof(RectTransform), typeof(Image));
            mark.transform.SetParent(brand, false);
            UiBuildKit.SetRect(mark.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, AccessWordmarkSize);

            var markImage = mark.GetComponent<Image>();
            markImage.sprite = UiBuildKit.LoadSprite(AccessWordmarkPath);
            markImage.preserveAspect = true;
            markImage.raycastTarget = false;

            if (markImage.sprite == null)
            {
                Debug.LogWarning($"[MainSceneBuilder] Wordmark '{AccessWordmarkPath}' is missing — the mark will render as a white box.");
            }

            // .tagline — letter-spacing: 0.35em, which legacy uGUI Text has no equivalent for, so the
            // tracking is spelled out. The bullets are the ::before / ::after marks in --border.
            UiBuildKit.CreateText(brand, "Tagline",
                "<color=#2A3550>◦</color>   W I R E   I T   R I G H T .   <color=#2A3550>◦</color>",
                AccessPx(14f), AccessTextDim, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(AccessBrandWidth, AccessPx(20f)));

            BuildAccessNote(brand);
        }

        /// <summary>
        /// .note — reworded, because the reference's copy describes the HTML prototype itself
        /// ("in this browser", "before it's rebuilt in Unity") and would be untrue on this screen.
        /// The claim it makes about the data is kept exactly.
        /// </summary>
        private static void BuildAccessNote(Transform brand)
        {
            RectTransform block = AccessColumn(brand, "NoteBlock", AccessBrandWidth, 0f, TextAnchor.UpperCenter);
            block.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, (int)AccessNoteGap, 0);

            Text note = UiBuildKit.CreateText(block, "Note",
                "Local profile only — first name, last name, username, email and password are stored " +
                "<color=#8A8FA3>on this device</color>. No server, no account system, and no password " +
                "security behind it.",
                AccessSmallSize, AccessTextFaint, FontStyle.Normal, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(AccessBrandWidth, AccessPx(64f)));

            note.lineSpacing = 1.4f;    // line-height: 1.6 against the font's own 1.15em line box
        }

        // -- Views -------------------------------------------------------------------------------

        private static GameObject BuildLoginView(Transform stage, out AccessFieldView loginId, out AccessFieldView loginPassword,
            out Button submit, out Button switchLink, out StatusLineView status)
        {
            RectTransform panel = BuildAccessPanel(stage, "Panel_Login");
            BuildAccessHead(panel, "LOG IN:", "TRAINEE ACCESS", secure: true);

            RectTransform form = AccessColumn(panel, "Form", AccessContentWidth, 0f, TextAnchor.UpperLeft);

            loginId = BuildAccessField(form, "Field_LoginId", "Email or Username", "juan@example.com or juandc",
                "No trainee found with that email or username.", AccessContentWidth, AccessScreenArt.IconUserPath, false);

            loginPassword = BuildAccessField(form, "Field_LoginPassword", "Password", "••••••••",
                "Incorrect password.", AccessContentWidth, AccessScreenArt.IconLockPath, true);

            submit = BuildAccessButton(form, "SubmitButton", "System Access");
            status = BuildAccessStatusLine(panel);
            switchLink = BuildAccessSwitchLine(panel, "Don't have a profile?", "Register Here");

            return panel.gameObject;
        }

        private static GameObject BuildRegisterView(Transform stage, out AccessFieldView[] fields,
            out Button submit, out Button switchLink, out StatusLineView status)
        {
            RectTransform panel = BuildAccessPanel(stage, "Panel_Register");
            BuildAccessHead(panel, "REGISTER:", "NEW TRAINEE", secure: false);

            RectTransform form = AccessColumn(panel, "Form", AccessContentWidth, 0f, TextAnchor.UpperLeft);

            RectTransform row = AccessRow(form, "FieldRow", AccessContentWidth, AccessRowGap);

            AccessFieldView first = BuildAccessField(row, "Field_First", "First Name", "Juan", "Required.",
                AccessHalfFieldWidth, null, false);

            AccessFieldView last = BuildAccessField(row, "Field_Last", "Last Name", "Dela Cruz", "Required.",
                AccessHalfFieldWidth, null, false);

            AccessFieldView username = BuildAccessField(form, "Field_Username", "Username", "juandc",
                "Choose a username (min 3 characters).", AccessContentWidth, AccessScreenArt.IconUserPath, false);

            AccessFieldView email = BuildAccessField(form, "Field_Email", "Email", "juan@example.com",
                "Enter a valid email address.", AccessContentWidth, AccessScreenArt.IconMailPath, false);

            AccessFieldView password = BuildAccessField(form, "Field_Password", "Password", "At least 6 characters",
                "Password must be at least 6 characters.", AccessContentWidth, AccessScreenArt.IconLockPath, true);

            AccessFieldView confirm = BuildAccessField(form, "Field_ConfirmPassword", "Confirm Password",
                "••••••••", "Passwords don't match.",
                AccessContentWidth, AccessScreenArt.IconLockPath, true);

            submit = BuildAccessButton(form, "SubmitButton", "Create Profile");
            status = BuildAccessStatusLine(panel);
            switchLink = BuildAccessSwitchLine(panel, "Already have a profile?", "Log In");

            fields = new[] { first, last, username, email, password, confirm };
            return panel.gameObject;
        }

        // -- Panel -------------------------------------------------------------------------------

        /// <summary>
        /// .panel — the chamfered plate, its border, the masked grid wash from <c>::before</c> and
        /// the diagonal tick from <c>::after</c>, with the CSS padding applied as the layout group's
        /// padding.
        /// </summary>
        private static RectTransform BuildAccessPanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(AccessPanelWidth, 0f));

            var fill = go.GetComponent<Image>();
            fill.sprite = UiBuildKit.LoadSprite(AccessScreenArt.PanelFillPath);
            fill.type = Image.Type.Sliced;
            fill.color = AccessPanel;

            // ::before, then the border, then ::after — the reference's paint order.
            Image wash = AccessDecoration(rect, "GridWash", AccessScreenArt.PanelGridPath,
                new Vector2(1f, 1f), Vector2.zero, new Vector2(AccessPanelWidth, AccessPanelWidth));
            wash.color = new Color(AccessBorderSoft.r, AccessBorderSoft.g, AccessBorderSoft.b, 0.5f);

            Image border = AccessStretchedDecoration(rect, "Border", AccessScreenArt.PanelBorderPath);
            border.color = AccessBorder;

            float tickSize = AccessPx(20f);
            Image tick = AccessDecoration(rect, "CornerAccent", AccessScreenArt.PanelCornerAccentPath,
                new Vector2(1f, 1f), Vector2.zero, new Vector2(tickSize, tickSize));
            tick.color = AccessCornerAccent;

            var group = go.AddComponent<VerticalLayoutGroup>();
            AccessConfigureGroup(group, 0f, TextAnchor.UpperLeft);
            group.padding = new RectOffset((int)AccessPanelPadSide, (int)AccessPanelPadSide,
                (int)AccessPanelPadTop, (int)AccessPanelPadBottom);

            AccessFitVertical(go);
            return rect;
        }

        /// <summary>.panel-head — the title on the left, the secure pill on the right.</summary>
        private static void BuildAccessHead(Transform panel, string prefix, string title, bool secure)
        {
            RectTransform head = AccessBox(panel, "PanelHead", AccessContentWidth, AccessHeadHeight);

            UiBuildKit.CreateText(head, "Title", $"<color=#8A8FA3>{prefix}</color> {title}",
                AccessTitleSize, AccessText, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(AccessPx(300f), AccessPx(23f)));

            if (!secure)
            {
                return;
            }

            // .secure-pill — padding-top 4px, 6px gap between the dot and the label.
            RectTransform pill = AccessRow(head, "SecurePill", 0f, AccessPx(6f));
            UiBuildKit.SetRect(pill, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -AccessPx(4f)), new Vector2(0f, AccessPx(14f)));
            AccessFitHorizontal(pill.gameObject);

            float pillDot = AccessPx(6f);
            Image dot = UiBuildKit.CreateImage(pill, "Dot", AccessSuccess,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(pillDot, pillDot));
            dot.sprite = AccessCircleSprite();
            dot.raycastTarget = false;

            Text label = UiBuildKit.CreateText(pill, "Label", "SYSTEM SECURE", AccessPillSize, AccessSuccess,
                FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(AccessPx(100f), AccessPx(14f)));
            AccessFitHorizontal(label.gameObject);
        }

        // -- Field -------------------------------------------------------------------------------

        /// <summary>
        /// .field — label, input well, and the message that is only in the layout while the field is
        /// rejected. The focus ring is a sibling drawn behind the well, since a child would sit on
        /// top of it.
        /// </summary>
        private static AccessFieldView BuildAccessField(Transform parent, string name, string label, string placeholder,
            string errorMessage, float width, string iconPath, bool password)
        {
            RectTransform field = AccessColumn(parent, name, width, AccessFieldSpacing, TextAnchor.UpperLeft);
            var group = field.GetComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(0, 0, 0, (int)AccessFieldGap);

            // Drawn first so it stays behind the well; positioned by hand because it is out of layout.
            float ring = AccessFocusRingWidth;
            Image focusRing = AccessDecoration(field, "FocusRing", AccessScreenArt.RectBorderPath,
                new Vector2(0f, 1f), new Vector2(-ring, -(AccessLabelHeight + AccessFieldSpacing) + ring),
                new Vector2(width + ring * 2f, AccessWellHeight + ring * 2f));
            focusRing.type = Image.Type.Sliced;
            focusRing.color = AccessFocusRing;
            focusRing.enabled = false;

            UiBuildKit.CreateText(field, "Label", label.ToUpperInvariant(), AccessLabelSize, AccessTextDim,
                FontStyle.Bold, TextAnchor.LowerLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(width, AccessLabelHeight));

            // .field-input-wrap
            var wellGo = new GameObject("Well", typeof(RectTransform), typeof(Image));
            wellGo.transform.SetParent(field, false);
            var wellRect = wellGo.GetComponent<RectTransform>();
            UiBuildKit.SetRect(wellRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(width, AccessWellHeight));

            var wellImage = wellGo.GetComponent<Image>();
            wellImage.color = AccessInputBg;

            Image wellBorder = AccessStretchedDecoration(wellRect, "Border", AccessScreenArt.RectBorderPath);
            wellBorder.color = AccessBorder;

            Image icon = null;
            float textInset = AccessInputPad;

            if (!string.IsNullOrEmpty(iconPath))
            {
                textInset = AccessIconSlot + AccessInputPad;

                RectTransform slot = AccessBox(wellRect, "IconSlot", AccessIconSlot, AccessWellHeight);
                UiBuildKit.SetRect(slot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(AccessIconSlot * 0.5f, 0f), new Vector2(AccessIconSlot, AccessWellHeight));

                icon = UiBuildKit.CreateImage(slot, "Icon", AccessTextFaint,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(AccessIconSize, AccessIconSize));
                icon.sprite = UiBuildKit.LoadSprite(iconPath);
                icon.raycastTarget = false;

                // border-right: 1px solid var(--border-soft)
                UiBuildKit.CreateImage(slot, "Divider", AccessBorderSoft,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    Vector2.zero, new Vector2(AccessScreenArt.Scale, AccessWellHeight))
                    .raycastTarget = false;
            }

            Text placeholderText = AccessInputText(wellRect, "Placeholder", placeholder, AccessTextFaint, textInset);
            Text valueText = AccessInputText(wellRect, "Text", string.Empty, AccessText, textInset);

            var input = wellGo.AddComponent<InputField>();
            input.textComponent = valueText;
            input.placeholder = placeholderText;
            input.targetGraphic = wellImage;
            input.transition = Selectable.Transition.None;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.customCaretColor = true;
            input.caretColor = AccessAccent;
            input.caretWidth = Mathf.Max(1, Mathf.RoundToInt(AccessScreenArt.Scale));
            input.selectionColor = AccessFocusRing;

            // .field-error — outside the layout until the field is rejected.
            RectTransform errorRow = AccessBox(field, "ErrorRow", width, AccessErrorHeight);
            UiBuildKit.CreateText(errorRow, "Message", errorMessage, AccessErrorSize, AccessDanger,
                FontStyle.Normal, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(width, AccessErrorHeight));
            errorRow.gameObject.SetActive(false);

            var view = field.gameObject.AddComponent<AccessFieldView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "input", input);
                UiBuildKit.SetRef(so, "border", wellBorder);
                UiBuildKit.SetRef(so, "focusRing", focusRing);
                UiBuildKit.SetRef(so, "icon", icon);
                UiBuildKit.SetRef(so, "errorRow", errorRow.gameObject);
                UiBuildKit.SetColor(so, "restColor", AccessBorder);
                UiBuildKit.SetColor(so, "accentColor", AccessAccent);
                UiBuildKit.SetColor(so, "dangerColor", AccessDanger);
                UiBuildKit.SetColor(so, "iconRestColor", AccessTextFaint);
            });

            return view;
        }

        /// <summary>One of the well's two text layers, inset past the icon gutter.</summary>
        private static Text AccessInputText(Transform well, string name, string content, Color color, float leftInset)
        {
            Text text = UiBuildKit.CreateText(well, name, content, AccessInputSize, color,
                FontStyle.Normal, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform rect = text.rectTransform;
            rect.offsetMin = new Vector2(leftInset, 0f);
            rect.offsetMax = new Vector2(-AccessInputPad, 0f);
            return text;
        }

        // -- Button, status, switch ----------------------------------------------------------------

        /// <summary>.btn — full width, chamfered at two corners, bolt glyph then label.</summary>
        private static Button BuildAccessButton(Transform form, string name, string label)
        {
            RectTransform slot = AccessBox(form, name + "Slot", AccessContentWidth, AccessButtonHeight + AccessButtonGap);

            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(slot, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, AccessButtonHeight));

            var image = go.GetComponent<Image>();
            image.sprite = UiBuildKit.LoadSprite(AccessScreenArt.ButtonFillPath);
            image.type = Image.Type.Sliced;
            image.color = Color.white;

            var button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = AccessAccent;
            colors.highlightedColor = AccessAccentHover;
            colors.pressedColor = AccessAccentHover;
            colors.selectedColor = AccessAccent;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            var content = go.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(content, AccessButtonIconGap, TextAnchor.MiddleCenter);

            float glyph = AccessPx(15f);
            Image bolt = UiBuildKit.CreateImage(go.transform, "Bolt", AccessAccentInk,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(glyph, glyph));
            bolt.sprite = UiBuildKit.LoadSprite(AccessScreenArt.IconBoltPath);
            bolt.raycastTarget = false;

            Text text = UiBuildKit.CreateText(go.transform, "Label", label.ToUpperInvariant(), AccessButtonSize, AccessAccentInk,
                FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(AccessPx(200f), AccessPx(18f)));
            AccessFitHorizontal(text.gameObject);

            return button;
        }

        /// <summary>.status-line — out of the layout until a submit has something to say.</summary>
        private static StatusLineView BuildAccessStatusLine(Transform panel)
        {
            RectTransform slot = AccessBox(panel, "StatusSlot", AccessContentWidth, AccessStatusHeight + AccessStatusGap);

            var bar = UiBuildKit.CreateImage(slot, "Bar", AccessPanelRaised,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, AccessStatusHeight));

            Image border = AccessStretchedDecoration(bar.rectTransform, "Border", AccessScreenArt.RectBorderPath);
            border.color = AccessBorder;

            // padding-left 12px, then a 5px dot with an 8px gap before the message.
            float barPad = AccessPx(12f);
            float statusDot = AccessPx(5f);
            Image dot = UiBuildKit.CreateImage(bar.transform, "Dot", AccessDanger,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(barPad, 0f), new Vector2(statusDot, statusDot));
            dot.sprite = AccessCircleSprite();
            dot.raycastTarget = false;

            float textX = barPad + statusDot + AccessPx(8f);
            Text label = UiBuildKit.CreateText(bar.transform, "Message", string.Empty, AccessStatusSize, AccessDanger,
                FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(textX, 0f), new Vector2(AccessContentWidth - textX - barPad, AccessStatusHeight));

            var view = slot.gameObject.AddComponent<StatusLineView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "row", slot.gameObject);
                UiBuildKit.SetRef(so, "border", border);
                UiBuildKit.SetRef(so, "dot", dot);
                UiBuildKit.SetRef(so, "label", label);
                UiBuildKit.SetColor(so, "successColor", AccessSuccess);
                UiBuildKit.SetColor(so, "dangerColor", AccessDanger);
            });

            slot.gameObject.SetActive(false);
            return view;
        }

        /// <summary>.switch-line — a sentence with an underlined accent link after it.</summary>
        private static Button BuildAccessSwitchLine(Transform panel, string prompt, string link)
        {
            RectTransform slot = AccessBox(panel, "SwitchLine", AccessContentWidth, AccessSwitchHeight + AccessSwitchGap);

            RectTransform row = AccessRow(slot, "Row", 0f, AccessPx(6f));
            UiBuildKit.SetRect(row, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, AccessSwitchHeight));
            AccessFitHorizontal(row.gameObject);

            Text prompted = UiBuildKit.CreateText(row, "Prompt", prompt, AccessSwitchSize, AccessTextFaint,
                FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(AccessPx(200f), AccessSwitchHeight));
            AccessFitHorizontal(prompted.gameObject);

            var buttonGo = new GameObject("Link", typeof(RectTransform), typeof(Button));
            buttonGo.transform.SetParent(row, false);
            UiBuildKit.SetRect(buttonGo.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(AccessPx(100f), AccessSwitchHeight));

            var inner = buttonGo.AddComponent<HorizontalLayoutGroup>();
            AccessConfigureGroup(inner, 0f, TextAnchor.MiddleCenter);
            inner.childControlWidth = true;
            inner.childControlHeight = true;
            AccessFitHorizontal(buttonGo);

            Text label = UiBuildKit.CreateText(buttonGo.transform, "Label", link.ToUpperInvariant(), AccessSwitchSize, AccessAccent,
                FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(AccessPx(100f), AccessSwitchHeight));
            label.raycastTarget = true;

            // text-decoration: underline; text-underline-offset: 3px
            Image underline = UiBuildKit.CreateImage(buttonGo.transform, "Underline", AccessAccent,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, AccessPx(2f)), new Vector2(0f, AccessScreenArt.Scale));
            underline.raycastTarget = false;
            AccessIgnoreLayout(underline.gameObject);

            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = label;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = AccessAccentHover;
            colors.pressedColor = AccessAccentHover;
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            return button;
        }

        // -- Layout helpers ------------------------------------------------------------------------

        /// <summary>One of the reference's measurements, in this card's pixels.</summary>
        private static int AccessPx(float reference)
        {
            return Mathf.RoundToInt(reference * AccessScreenArt.Scale);
        }

        /// <summary>A vertical flow box: children keep their own sizes, the box grows to fit them.</summary>
        private static RectTransform AccessColumn(Transform parent, string name, float width, float spacing, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, 0f));

            AccessConfigureGroup(go.AddComponent<VerticalLayoutGroup>(), spacing, alignment);
            AccessFitVertical(go);
            return rect;
        }

        /// <summary>A horizontal flow box, for the name row, the secure pill and the switch line.</summary>
        private static RectTransform AccessRow(Transform parent, string name, float width, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, 0f));

            AccessConfigureGroup(go.AddComponent<HorizontalLayoutGroup>(), spacing, TextAnchor.UpperLeft);
            AccessFitVertical(go);
            return rect;
        }

        /// <summary>A plain fixed-size box that still takes part in its parent's flow.</summary>
        private static RectTransform AccessBox(Transform parent, string name, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(width, height));

            return rect;
        }

        /// <summary>
        /// Every group here reads its children's own sizes rather than stretching them, which keeps
        /// the reference's fixed widths and lets each nested fitter own its own height.
        /// </summary>
        private static void AccessConfigureGroup(HorizontalOrVerticalLayoutGroup group, float spacing, TextAnchor alignment)
        {
            group.spacing = spacing;
            group.childAlignment = alignment;
            group.childControlWidth = false;
            group.childControlHeight = false;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            group.childScaleWidth = false;
            group.childScaleHeight = false;
        }

        private static void AccessFitVertical(GameObject go)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void AccessFitHorizontal(GameObject go)
        {
            var fitter = go.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = go.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void AccessIgnoreLayout(GameObject go)
        {
            go.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>A decoration pinned to one corner of its parent and kept out of the flow.</summary>
        private static Image AccessDecoration(Transform parent, string name, string spritePath,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = UiBuildKit.CreateImage(parent, name, Color.white, anchor, anchor, anchor, position, size);
            image.sprite = UiBuildKit.LoadSprite(spritePath);
            image.raycastTarget = false;
            AccessIgnoreLayout(image.gameObject);
            return image;
        }

        /// <summary>A 9-sliced decoration stretched over its parent and kept out of the flow.</summary>
        private static Image AccessStretchedDecoration(Transform parent, string name, string spritePath)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiBuildKit.StretchFull(go.GetComponent<RectTransform>());

            var image = go.GetComponent<Image>();
            image.sprite = UiBuildKit.LoadSprite(spritePath);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            AccessIgnoreLayout(go);
            return image;
        }

        /// <summary>The style kit's circle, reused for the two round dots rather than generating another.</summary>
        private static Sprite AccessCircleSprite()
        {
            UIStyleKit kit = UiStyleKitBuilder.LoadStyleKit();
            return kit != null ? kit.Circle : null;
        }

        private static Color AccessHex(int rgb)
        {
            return new Color32((byte)(rgb >> 16 & 0xFF), (byte)(rgb >> 8 & 0xFF), (byte)(rgb & 0xFF), 0xFF);
        }

        /// <summary>
        /// Keeps the new screen underneath the pause and fade overlays. A screen added as the last
        /// canvas child would draw over the fade, and the cross-fade into it would be invisible.
        /// </summary>
        private static void PlaceBeforeOverlays(Transform canvas, Transform screen)
        {
            int target = canvas.childCount;

            for (int i = 0; i < canvas.childCount; i++)
            {
                string childName = canvas.GetChild(i).name;
                if (childName == "OverlayRoot" || childName == "Overlay_Fade")
                {
                    target = Mathf.Min(target, i);
                }
            }

            screen.SetSiblingIndex(target);
        }

        /// <summary>
        /// Adds <paramref name="screen"/> to the flow controller's list and makes it the screen the
        /// shell starts on. Entries destroyed by an earlier re-run are dropped on the way through.
        /// </summary>
        private static void RegisterScreenWithFlow(ScreenFlowController flow, UiScreen screen, ScreenId initial)
        {
            var so = new SerializedObject(flow);
            var list = so.FindProperty("screens");

            var screens = new List<UiScreen>();
            if (list != null)
            {
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue is UiScreen existing && existing != null)
                    {
                        screens.Add(existing);
                    }
                }
            }

            screens.Add(screen);

            UiBuildKit.SetObjectList(so, "screens", screens);
            UiBuildKit.SetEnum(so, "initialScreen", (int)initial);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(flow);
        }
    }
}
