using System.Collections.Generic;
using System.Text.RegularExpressions;
using CircuiTrain.Training;
using CircuiTrain.UI.Style;
using CircuiTrain.Vr;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.UI.HUD
{
    /// <summary>
    /// The PS4 controller drawn in a corner while one is connected, for players who cannot see the
    /// one in their hands (inside the VR glasses, or new to it), like the controller displays
    /// streamers use. It is a white outline, faint while nothing is pressed; any press brings it to
    /// full brightness. On the drawing itself, the pressed button fills in its PlayStation colour,
    /// glows and pops, and a tag above it says what it does there now ("△ Next tool", read from the
    /// game's controls line); each stick's top follows the real stick and leaves a short fading
    /// trail, so a circle on the stick draws a circle. It fades back a moment after the last press.
    /// The drawing and each button's fill shape are in Resources/Controller.
    /// </summary>
    public sealed class ControllerOverlay : MonoBehaviour
    {
        /// <summary>A button or stick on the drawing.</summary>
        public enum Part { Cross, Circle, Square, Triangle, Up, Down, Left, Right, L1, R1, Share, Options, LeftStick, RightStick }

        const float Width = 400, Margin = 8, Tucked = .18f, Idle = .28f, Hold = 1.5f, FadeIn = .1f, FadeOut = .6f;
        const float TagShow = 1.1f, TagFade = .3f, StickReach = 46, TrailLife = .45f;
        const int TrailDots = 12;
        /// <summary>The drawing's size: 1170 × 732.</summary>
        internal const float ArtWidth = 1170, ArtHeight = 732;
        // Each part's box in the drawing (x, y from the top left, width, height).
        internal static readonly Dictionary<Part, (string file, Rect box)> Shapes = new Dictionary<Part, (string, Rect)>
        {
            { Part.Cross, ("cross", new Rect(892, 259, 85, 85)) },
            { Part.Square, ("square", new Rect(811, 178, 82, 85)) },
            { Part.Circle, ("circle", new Rect(973, 178, 85, 82)) },
            { Part.Triangle, ("triangle", new Rect(892, 97, 85, 82)) },
            { Part.Up, ("up", new Rect(199, 124, 70, 82)) },
            { Part.Right, ("right", new Rect(247, 187, 82, 70)) },
            { Part.Down, ("down", new Rect(196, 232, 70, 82)) },
            { Part.Left, ("left", new Rect(136, 184, 82, 70)) },
            { Part.LeftStick, ("lstick", new Rect(331, 304, 145, 145)) },
            { Part.RightStick, ("rstick", new Rect(691, 304, 145, 145)) },
            { Part.Share, ("share", new Rect(334, 76, 43, 64)) },
            { Part.Options, ("options", new Rect(790, 76, 43, 64)) },
            { Part.L1, ("l1", new Rect(178, 13, 130, 22)) },
            { Part.R1, ("r1", new Rect(859, 13, 130, 22)) },
        };

        static ControllerOverlay instance;
        static int rightFrame = -10, hintFrame = -10;
        static string hintLine = "";

        sealed class Trail
        {
            public readonly Image[] dots = new Image[TrailDots];
            public readonly Vector2[] at = new Vector2[TrailDots];
            public readonly float[] born = new float[TrailDots];
            public int next;
            public float lastDrop;
        }

        readonly Dictionary<Part, Image> fills = new Dictionary<Part, Image>();
        readonly Dictionary<Part, Image> halos = new Dictionary<Part, Image>();
        readonly Dictionary<Part, Vector2> homes = new Dictionary<Part, Vector2>();
        readonly Dictionary<Part, Trail> trails = new Dictionary<Part, Trail>();
        RectTransform root, tag, tagLine;
        CanvasGroup group, tagGroup;
        Text tagSymbol, tagText;
        bool right, inGlasses;
        /// <summary>In the VR glasses the picture's edges are hard to see, so the drawing moves in from the corner.</summary>
        const float GlassesInset = 70;
        float lastInput = -100, tagAt = -100;
        float lookAgain;
        string lastEcho = "";
        Part tagPart;
        MainWorkshopExperience room;
        MainBoardStation station;

        /// <summary>The drawing is on the screen now (faint or bright).</summary>
        public static bool Visible => instance != null && instance.root != null && instance.root.gameObject.activeSelf;
        /// <summary>How far from the left edge, in the screens' layout units, the drawing reaches while it is shown there.</summary>
        public static float LeftReserve => Visible && !instance.right ? Margin + (instance.inGlasses ? GlassesInset : 0) + Width + 12 : 0;
        /// <summary>The drawing's brightness now: faint at rest, 1 while the controller is in use.</summary>
        public static float Brightness => instance != null && instance.group != null ? instance.group.alpha : 0;
        /// <summary>The last press named on the drawing ("△ Next tool"), for checks.</summary>
        public static string LastEcho => instance != null ? instance.lastEcho : "";
        /// <summary>A press is being named on the drawing now.</summary>
        public static bool Echoing => instance != null && instance.tag != null && instance.tag.gameObject.activeSelf;
        /// <summary>The buttons that are lit on the drawing now, for checks.</summary>
        public static string Lit
        {
            get
            {
                if (instance == null) return "";
                var lit = new List<string>();
                foreach (var pair in instance.fills) if (pair.Value.color.a > .5f) lit.Add(pair.Key.ToString());
                return string.Join(",", lit);
            }
        }

        /// <summary>
        /// A screen tells the drawing about itself this frame: its controls line ("Stick: move · ✕: open"),
        /// from which a pressed button's tag is named, and whether the drawing goes on the right (the
        /// map, whose location card is on the left).
        /// </summary>
        public static void Show(string hint, bool rightSide = false)
        {
            if (rightSide) rightFrame = Time.frameCount;
            hintLine = hint ?? "";
            hintFrame = Time.frameCount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("Controller on screen", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ControllerOverlay>();
        }

        void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            Build();
            SetSide(false);
            root.gameObject.SetActive(false);
        }

        /// <summary>A picture from Resources made a sprite (they are plain textures there).</summary>
        internal static Sprite Load(string path)
        {
            var texture = Resources.Load<Texture2D>(path);
            return texture != null ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100) : null;
        }

        void Build()
        {
            float height = Width * ArtHeight / ArtWidth, scale = Width / ArtWidth;
            root = GameUi.Rect("Controller", transform);
            root.sizeDelta = new Vector2(Width, height);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false; group.alpha = Idle;
            foreach (var pair in Shapes)
            {
                var box = pair.Value.box;
                var home = new Vector2((box.x + box.width * .5f) * scale, -(box.y + box.height * .5f) * scale);
                homes[pair.Key] = home;
                // A soft glow behind the button, seen only while it is pressed.
                var halo = GameUi.Image(root, pair.Key + " glow", GameUi.Skin.glow, new Color(1, 1, 1, 0), false);
                Place(halo.rectTransform, home, new Vector2(box.width, box.height) * scale * 2.6f);
                halos[pair.Key] = halo;
                if (pair.Key == Part.LeftStick || pair.Key == Part.RightStick) trails[pair.Key] = MakeTrail(pair.Key, scale);
            }

            // The fills sit under the outline, so the white lines stay on top of a lit button.
            foreach (var pair in Shapes)
            {
                var box = pair.Value.box;
                var image = GameUi.Image(root, pair.Key.ToString(), Load("Controller/part_" + pair.Value.file), new Color(1, 1, 1, 0), false);
                Place(image.rectTransform, homes[pair.Key], new Vector2(box.width, box.height) * scale);
                fills[pair.Key] = image;
            }

            var outline = GameUi.Image(root, "Outline", Load("Controller/ps4_outline"), Color.white, false);
            GameUi.Stretch(outline.rectTransform);
            outline.raycastTarget = false;

            // The tag: what the pressed button does, just above the drawing, with a line down to the button.
            tagLine = GameUi.Image(root, "Tag line", null, GameUi.Accent, false).rectTransform;
            tagLine.anchorMin = tagLine.anchorMax = new Vector2(0, 1); tagLine.pivot = new Vector2(.5f, 0);
            tag = GameUi.Pill(root, "Tag", GameUi.WithAlpha(GameUi.Inset, .95f), GameUi.Accent).rectTransform;
            tag.anchorMin = tag.anchorMax = new Vector2(0, 1); tag.pivot = new Vector2(.5f, 0);
            tagGroup = tag.gameObject.AddComponent<CanvasGroup>();
            tagSymbol = GameUi.Label(tag, "Symbol", "", 30, GameUi.Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
            tagSymbol.horizontalOverflow = HorizontalWrapMode.Overflow; tagSymbol.verticalOverflow = VerticalWrapMode.Overflow;
            tagText = GameUi.Label(tag, "Does", "", 24, GameUi.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            tagText.horizontalOverflow = HorizontalWrapMode.Overflow;
            tag.gameObject.SetActive(false); tagLine.gameObject.SetActive(false);
        }

        Trail MakeTrail(Part stick, float scale)
        {
            var trail = new Trail();
            for (int i = 0; i < TrailDots; i++)
            {
                var dot = GameUi.Image(root, stick + " trail", GameUi.Skin.circle, new Color(1, 1, 1, 0), false);
                Place(dot.rectTransform, homes[stick], Vector2.one * 40 * scale);
                trail.dots[i] = dot;
                trail.born[i] = -100;
            }

            return trail;
        }

        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var graphic = rect.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = false;
        }

        void SetSide(bool rightSide)
        {
            right = rightSide;
            var corner = rightSide ? new Vector2(1, 0) : Vector2.zero;
            root.anchorMin = root.anchorMax = root.pivot = corner;
            // Partly tucked under the bottom edge: the buttons show, the grips go off screen. In the glasses it
            // sits fully on the screen and in from the corner, where the lenses still show it clearly.
            float inset = Margin + (inGlasses ? GlassesInset : 0);
            root.anchoredPosition = new Vector2(rightSide ? -inset : inset, inGlasses ? GlassesInset * .5f : -root.sizeDelta.y * Tucked);
        }

        void LateUpdate()
        {
            var pad = Gamepad.current;
            if (Time.unscaledTime >= lookAgain)
            {
                lookAgain = Time.unscaledTime + 1;
                if (room == null) room = FindAnyObjectByType<MainWorkshopExperience>();
                if (station == null) station = FindAnyObjectByType<MainBoardStation>();
            }

            bool paused = room != null && room.PauseMenuOpen;
            bool show = pad != null && pad.enabled && GameSettings.ControllerOnScreen && !paused;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            bool side = rightFrame >= Time.frameCount - 1;
            bool glasses = VrSession.Running;
            if (side != right || glasses != inGlasses) { inGlasses = glasses; SetSide(side); }

            bool any = false;
            float scale = Width / ArtWidth, now = Time.unscaledTime;
            foreach (var pair in fills)
            {
                var part = pair.Key;
                bool pressed = Pressed(pad, part);
                any |= pressed;
                var colour = Colour(part);
                pair.Value.color = pressed ? new Color(colour.r, colour.g, colour.b, .95f) : new Color(1, 1, 1, 0);
                var halo = halos[part];
                halo.color = new Color(colour.r, colour.g, colour.b, Mathf.MoveTowards(halo.color.a, pressed ? .85f : 0, Time.unscaledDeltaTime * 6));
                // A pop as the button goes down, then it stays a little larger while held.
                float target = pressed ? 1.15f : 1f;
                var rect = pair.Value.rectTransform;
                rect.localScale = Vector3.Lerp(rect.localScale, new Vector3(target, target, 1), .35f);
                if (Pressed(pad, part, true)) rect.localScale = new Vector3(1.4f, 1.4f, 1);
                if (trails.TryGetValue(part, out var trail))
                {
                    var value = part == Part.LeftStick ? pad.leftStick.ReadValue() : pad.rightStick.ReadValue();
                    // The stick's top follows the real one and drops a fading dot along its way.
                    var at = homes[part] + value * StickReach * scale;
                    rect.anchoredPosition = at;
                    halo.rectTransform.anchoredPosition = at;
                    if (value.magnitude > .25f && now - trail.lastDrop > .03f)
                    {
                        trail.lastDrop = now;
                        trail.at[trail.next] = at; trail.born[trail.next] = now;
                        trail.next = (trail.next + 1) % TrailDots;
                    }

                    for (int i = 0; i < TrailDots; i++)
                    {
                        float age = (now - trail.born[i]) / TrailLife;
                        trail.dots[i].rectTransform.anchoredPosition = trail.at[i];
                        trail.dots[i].color = age >= 1 ? new Color(1, 1, 1, 0) : new Color(colour.r, colour.g, colour.b, .55f * (1 - age));
                    }
                }
            }

            if (any) lastInput = now;
            bool active = now - lastInput < Hold;
            float speed = Time.unscaledDeltaTime / (active ? FadeIn : FadeOut);
            group.alpha = Mathf.MoveTowards(group.alpha, active ? 1 : Idle, speed);
            UpdateTag(pad, scale);
        }

        /// <summary>A new press of a button names it on the drawing: a tag above it with what it does now.</summary>
        void UpdateTag(Gamepad pad, float scale)
        {
            foreach (var part in Shapes.Keys)
            {
                if (part == Part.LeftStick || part == Part.RightStick || !Pressed(pad, part, true)) continue;
                string label = Action(Token(part), CurrentLine());
                tagSymbol.text = Symbol(part);
                tagSymbol.color = Colour(part);
                tagSymbol.fontSize = Symbol(part).Length > 2 ? 18 : Symbol(part) == "✕" ? 30 : 38;
                tagText.text = label;
                float symbolWidth = Mathf.Max(40, tagSymbol.preferredWidth + 8);
                float width = 16 + symbolWidth + (label.Length > 0 ? 8 + tagText.preferredWidth : 0) + 16;
                tag.sizeDelta = new Vector2(width, 48);
                GameUi.TopLeft(tagSymbol.rectTransform, 16, 0, symbolWidth, 48);
                GameUi.TopLeft(tagText.rectTransform, 16 + symbolWidth + 8, 0, tagText.preferredWidth + 4, 48);
                // Above the drawing, over the button where it can be, kept within the drawing's width.
                var button = homes[part];
                float x = Mathf.Clamp(button.x, width * .5f, Mathf.Max(width * .5f, Width - width * .5f));
                tag.anchoredPosition = new Vector2(x, 16);
                tagPart = part;
                tagAt = Time.unscaledTime;
                lastEcho = (Symbol(part) + " " + label).Trim();
                tag.gameObject.SetActive(true); tagLine.gameObject.SetActive(true);
                break;
            }

            if (!tag.gameObject.activeSelf) return;
            float age = Time.unscaledTime - tagAt;
            if (age > TagShow + TagFade) { tag.gameObject.SetActive(false); tagLine.gameObject.SetActive(false); return; }
            float alpha = age < TagShow ? 1 : 1 - (age - TagShow) / TagFade;
            tagGroup.alpha = alpha;
            // The line from the tag's foot down to the button.
            var from = tag.anchoredPosition;
            var to = homes[tagPart];
            var along = to - from;
            tagLine.pivot = new Vector2(0, .5f);
            tagLine.anchoredPosition = from;
            tagLine.sizeDelta = new Vector2(along.magnitude, 3);
            tagLine.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            tagLine.GetComponent<Image>().color = GameUi.WithAlpha(GameUi.Accent, alpha);
        }

        /// <summary>The controls line that applies now: the one a screen gave this frame, the board's, or the menus'.</summary>
        string CurrentLine()
        {
            if (hintFrame >= Time.frameCount - 1 && hintLine.Length > 0) return hintLine;
            if (station != null && station.isActiveAndEnabled && station.Active && station.PadMode) return station.ControlsHint;
            return "Stick: move · ✕: choose · ○: back";
        }

        /// <summary>What a button does in a controls line ("hold ✕: use the tool" gives "Use the tool"), or "" when it is not in it.</summary>
        public static string Action(string token, string line)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(line)) return "";
            foreach (var raw in Regex.Split(line, @"\s*·\s*|\s{3,}"))
            {
                string segment = raw.Trim();
                int at = segment.IndexOf(token, System.StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                int colon = segment.IndexOf(':');
                string action = colon >= 0 ? segment.Substring(colon + 1) : segment.Remove(at, token.Length);
                action = Regex.Replace(action, @"\s{2,}", " ").Trim(' ', ':', ',');
                if (action == action.ToUpperInvariant()) action = action.ToLowerInvariant();
                return action.Length == 0 ? "" : char.ToUpperInvariant(action[0]) + action.Substring(1);
            }

            return "";
        }

        /// <summary>How a part is written: the PlayStation symbol, an arrow, or its name.</summary>
        internal static string Symbol(Part part)
        {
            switch (part)
            {
                case Part.Cross: return "✕";
                case Part.Circle: return "○";
                case Part.Square: return "□";
                case Part.Triangle: return "△";
                case Part.Up: return "▲";
                case Part.Down: return "▼";
                case Part.Left: return "◀";
                case Part.Right: return "▶";
                case Part.Share: return "SHARE";
                case Part.Options: return "OPTIONS";
                case Part.LeftStick: return "L";
                case Part.RightStick: return "R";
                default: return part.ToString();
            }
        }

        /// <summary>The word a part goes by in a controls line.</summary>
        static string Token(Part part) => part >= Part.Up && part <= Part.Right ? "d-pad" : Symbol(part);

        internal static Color Colour(Part part)
        {
            switch (part)
            {
                case Part.Cross: return GameUi.Hex(0x7DA6F0);
                case Part.Circle: return GameUi.Hex(0xF07D86);
                case Part.Square: return GameUi.Hex(0xF09BD7);
                case Part.Triangle: return GameUi.Hex(0x6FE0B4);
                default: return GameUi.Accent;
            }
        }

        /// <summary>Whether a part is down now, or (with <paramref name="justNow"/>) went down this frame.</summary>
        static bool Pressed(Gamepad pad, Part part, bool justNow = false)
        {
            bool Down(UnityEngine.InputSystem.Controls.ButtonControl b) => justNow ? b.wasPressedThisFrame : b.isPressed;
            switch (part)
            {
                case Part.Cross: return Down(pad.buttonSouth);
                case Part.Circle: return Down(pad.buttonEast);
                case Part.Square: return Down(pad.buttonWest);
                case Part.Triangle: return Down(pad.buttonNorth);
                case Part.Up: return Down(pad.dpad.up);
                case Part.Down: return Down(pad.dpad.down);
                case Part.Left: return Down(pad.dpad.left);
                case Part.Right: return Down(pad.dpad.right);
                // The drawing has one shoulder a side: L2 / R2 light it too.
                case Part.L1: return Down(pad.leftShoulder) || Down(pad.leftTrigger);
                case Part.R1: return Down(pad.rightShoulder) || Down(pad.rightTrigger);
                case Part.Share: return Down(pad.selectButton);
                case Part.Options: return Down(pad.startButton);
                case Part.LeftStick: return Down(pad.leftStickButton) || !justNow && pad.leftStick.ReadValue().magnitude > .3f;
                case Part.RightStick: return Down(pad.rightStickButton) || !justNow && pad.rightStick.ReadValue().magnitude > .3f;
                default: return false;
            }
        }
    }
}
