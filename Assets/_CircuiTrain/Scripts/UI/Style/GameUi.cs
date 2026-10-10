using System;
using CircuiTrain.UI.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.UI.Style
{
    public enum GameButtonKind { Secondary, Primary, Danger, Quiet }

    /// <summary>
    /// Builds code-made interface in the menu screens' style: navy panels with a cut top-right
    /// corner, a hairline border and an amber tick, amber primary buttons and bold upper-case
    /// labels. The palette is the Login and Dashboard one, so the mission HUD, pause menu,
    /// results and history read as the same game as the menus.
    /// </summary>
    public static class GameUi
    {
        public static readonly Color Background = Hex(0x0A0E1A);
        public static readonly Color PanelColor = Hex(0x141B2E);
        public static readonly Color PanelRaised = Hex(0x17203A);
        public static readonly Color Border = Hex(0x2A3550);
        public static readonly Color BorderSoft = Hex(0x1E2740);
        public static readonly Color Inset = Hex(0x0E1424);
        public static readonly Color Accent = Hex(0xF2A900);
        public static readonly Color AccentHover = Hex(0xFFBC1F);
        public static readonly Color AccentInk = Hex(0x241800);
        public static readonly Color AccentDim = Hex(0x43300B);
        public static readonly Color CornerAccent = new Color(0xB8 / 255f, 0x7F / 255f, 0x0C / 255f, 0.7f);
        public static readonly Color Success = Hex(0x4CAF50);
        public static readonly Color SuccessBright = Hex(0x6FE08A);
        public static readonly Color Danger = Hex(0xE63946);
        public static readonly Color Purple = Hex(0x8B3FD9);
        public static readonly Color PurpleBright = Hex(0xC263E7);
        public static readonly Color Guide = Hex(0x5BC8F5);
        public static readonly Color Text = Hex(0xE8E8EC);
        public static readonly Color TextDim = Hex(0x8A8FA3);
        public static readonly Color TextFaint = Hex(0x545C74);

        static Font font;

        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static HudSkin Skin => HudSkin.Current;

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        public static Color WithAlpha(Color colour, float alpha)
        {
            colour.a = alpha;
            return colour;
        }

        /// <summary>Health colour: green when full, amber at the pass mark, red below it.</summary>
        public static Color IntegrityColour(float value01)
        {
            float v = Mathf.Clamp01(value01);
            var high = Hex(0x8FD64A);
            var mid = Accent;
            return v >= .6f ? Color.Lerp(mid, high, (v - .6f) / .4f) : Color.Lerp(Danger, mid, v / .6f);
        }

        // -- Layout ----------------------------------------------------------------------------

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect, float inset = 0f) => Stretch(rect, inset, inset, inset, inset);

        public static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Places a child by its top-left corner, in the parent's top-left coordinates.</summary>
        public static void TopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            Place(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height));
        }

        /// <summary>A full-width row at a distance from the top of its parent.</summary>
        public static void Row(RectTransform rect, float top, float height, float inset = 0f)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -top);
            rect.sizeDelta = new Vector2(-inset * 2, height);
        }

        // -- Graphics --------------------------------------------------------------------------

        public static Image Image(Transform parent, string name, Sprite sprite, Color colour, bool sliced = true)
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;
            if (sprite != null)
            {
                image.type = sliced && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                image.preserveAspect = !sliced;
            }

            return image;
        }

        /// <summary>An icon sized and pinned inside its parent; nothing when the sprite is missing.</summary>
        public static Image Icon(Transform parent, string name, Sprite sprite, Color colour, float size)
        {
            var image = Image(parent, name, sprite, colour, false);
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            if (sprite == null) image.enabled = false;
            return image;
        }

        /// <summary>
        /// A Dashboard panel: navy fill with the top-right corner cut, a 1px border and the amber
        /// tick in the cut corner. Returns the fill; its children are the border and decorations.
        /// </summary>
        public static Image Panel(Transform parent, string name, Color? fill = null, Color? border = null, bool cornerAccent = true, bool grid = false)
        {
            var skin = Skin;
            var image = Image(parent, name, skin.panelFill, fill ?? WithAlpha(PanelColor, .96f));
            var rect = image.rectTransform;
            if (grid && skin.panelGrid != null)
            {
                var wash = Image(rect, "Grid wash", skin.panelGrid, WithAlpha(BorderSoft, .55f), false);
                Place(wash.rectTransform, Vector2.one, Vector2.one, Vector2.zero, new Vector2(420, 420));
                wash.preserveAspect = false;
            }

            if (skin.panelBorder != null)
            {
                var line = Image(rect, "Border", skin.panelBorder, border ?? Border);
                Stretch(line.rectTransform);
            }

            if (cornerAccent && skin.panelCornerAccent != null)
            {
                var tick = Image(rect, "Corner accent", skin.panelCornerAccent, CornerAccent, false);
                Place(tick.rectTransform, Vector2.one, Vector2.one, Vector2.zero, new Vector2(23, 23));
            }

            return image;
        }

        /// <summary>The Dashboard's small chamfered pill: stat chips, toasts and headers.</summary>
        public static Image Pill(Transform parent, string name, Color? fill = null, Color? border = null)
        {
            var skin = Skin;
            var image = Image(parent, name, skin.pillFill, fill ?? WithAlpha(PanelColor, .95f));
            if (skin.pillBorder != null)
            {
                var line = Image(image.rectTransform, "Border", skin.pillBorder, border ?? Border);
                Stretch(line.rectTransform);
            }

            return image;
        }

        /// <summary>A thin solid bar along one edge, the colour that says what a panel is about.</summary>
        public static Image Stripe(Transform parent, Color colour, float width = 4f, bool left = true)
        {
            var image = Image(parent, "Accent stripe", null, colour);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(left ? 0 : 1, 0);
            rect.anchorMax = new Vector2(left ? 0 : 1, 1);
            rect.pivot = new Vector2(left ? 0 : 1, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, -16);
            return image;
        }

        /// <summary>A full-screen dim with the access screen's grid, behind menus that pause play.</summary>
        public static Image Backdrop(Transform parent, string name, float alpha = .82f)
        {
            var dim = Image(parent, name, null, WithAlpha(Background, alpha));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var skin = Skin;
            if (skin.backdropGrid != null)
            {
                var grid = Rect("Grid", dim.rectTransform);
                Stretch(grid);
                var raw = grid.gameObject.AddComponent<RawImage>();
                raw.texture = skin.backdropGrid;
                raw.color = WithAlpha(Border, .35f);
                raw.raycastTarget = false;
                raw.uvRect = new Rect(0, 0, 1920f / Mathf.Max(1, skin.backdropGrid.width), 1080f / Mathf.Max(1, skin.backdropGrid.height));
            }

            if (skin.glow != null)
            {
                var glow = Image(dim.rectTransform, "Amber glow", skin.glow, WithAlpha(Accent, .10f), false);
                Place(glow.rectTransform, new Vector2(.5f, .62f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 1100));
                glow.preserveAspect = false;
            }

            return dim;
        }

        // -- Text ------------------------------------------------------------------------------

        public static Text Label(Transform parent, string name, string value, int size, Color colour,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rect = Rect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = align;
            text.text = value ?? "";
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Upper-case bold, amber by default: panel titles and section names.</summary>
        public static Text Heading(Transform parent, string name, string value, int size, Color? colour = null,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            return Label(parent, name, (value ?? "").ToUpperInvariant(), size, colour ?? Accent, FontStyle.Bold, align);
        }

        // -- Buttons ---------------------------------------------------------------------------

        /// <summary>
        /// A menu-style button. The GameObject is named after <paramref name="label"/> so screens
        /// and tests can find it; the caption is drawn upper-case.
        /// </summary>
        public static Button Button(Transform parent, string label, Action onClick, GameButtonKind kind = GameButtonKind.Secondary,
            int size = 20, Sprite icon = null)
        {
            var skin = Skin;
            var rect = Rect(label, parent);
            bool primary = kind == GameButtonKind.Primary;
            var fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = primary ? skin.buttonFill : skin.pillFill;
            fill.type = fill.sprite != null && fill.sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            fill.raycastTarget = true;
            Image line = null;
            if (!primary && skin.pillBorder != null)
            {
                line = Image(rect, "Border", skin.pillBorder, Border);
                Stretch(line.rectTransform);
            }

            var focus = Image(rect, "Focus marker", skin.iconChevron, Accent, false);
            Place(focus.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, 0), new Vector2(16, 16));
            focus.preserveAspect = true;
            focus.enabled = false;
            Image glyph = null;
            float left = 14;
            if (icon != null)
            {
                glyph = Icon(rect, "Icon", icon, Text, Mathf.Round(size * 1.25f));
                Place(glyph.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(30, 0), glyph.rectTransform.sizeDelta);
                left = 30 + size * 1.25f + 8;
            }

            var caption = Label(rect, "Label", (label ?? "").ToUpperInvariant(), size, primary ? AccentInk : Text, FontStyle.Bold,
                icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            Stretch(caption.rectTransform, icon != null ? left : 30, 2, 30, 2);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = Mathf.Max(10, size - 7);
            caption.resizeTextMaxSize = size;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            rect.gameObject.AddComponent<UiButtonSfx>();
            if (primary)
            {
                var ring = rect.gameObject.AddComponent<Outline>();
                ring.effectColor = new Color(1f, .96f, .86f, .95f);
                ring.effectDistance = new Vector2(2.5f, -2.5f);
                ring.enabled = false;
            }

            rect.gameObject.AddComponent<GameButtonVisual>().Bind(button, kind, fill, line, focus, caption, glyph);
            return button;
        }

        /// <summary>A horizontal bar: a dark track and a fill sized by <see cref="GameBar.Value"/>.</summary>
        public static GameBar Bar(Transform parent, string name, Color fill, float height = 12f)
        {
            var skin = Skin;
            var sprite = skin.style != null ? skin.style.Pill : null;
            var track = Image(parent, name, sprite, Inset);
            track.rectTransform.sizeDelta = new Vector2(0, height);
            var outline = sprite != null && skin.style.PillBorder != null ? Image(track.rectTransform, "Outline", skin.style.PillBorder, Border) : null;
            if (outline != null) Stretch(outline.rectTransform);
            var area = Rect("Fill area", track.rectTransform);
            Stretch(area, 2);
            var bar = Image(area, "Fill", sprite, fill);
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            return new GameBar(track, bar);
        }

        /// <summary>Selects the first usable button under <paramref name="root"/> for the stick and A.</summary>
        public static bool SelectFirst(Transform root)
        {
            if (root == null || EventSystem.current == null) return false;
            foreach (var selectable in root.GetComponentsInChildren<Selectable>())
            {
                if (!selectable.IsInteractable() || !selectable.gameObject.activeInHierarchy) continue;
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
                return true;
            }

            return false;
        }

        public static void Select(Selectable selectable)
        {
            if (selectable != null && EventSystem.current != null && selectable.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }

    /// <summary>A track and fill made by <see cref="GameUi.Bar"/>.</summary>
    public sealed class GameBar
    {
        public readonly Image Track;
        public readonly Image Fill;
        float value = 1f;

        public GameBar(Image track, Image fill)
        {
            Track = track;
            Fill = fill;
        }

        public RectTransform Rect => Track.rectTransform;

        public float Value
        {
            get => value;
            set
            {
                this.value = Mathf.Clamp01(value);
                Fill.rectTransform.anchorMax = new Vector2(this.value, 1);
                Fill.enabled = this.value > .001f;
            }
        }
    }

    /// <summary>
    /// The menu buttons' look for each state. A controller user sees exactly which button is
    /// selected: an amber border, an amber caption and a chevron, as on the Dashboard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Button button;
        GameButtonKind kind;
        Image fill, line, focus, glyph;
        Outline ring;
        Text caption;
        bool hover, down;
        int shown = -1;

        public bool Focused => button != null && button.IsInteractable() && (Selected || hover);
        bool Selected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

        public void Bind(Button target, GameButtonKind look, Image background, Image border, Image marker, Text label, Image icon)
        {
            button = target;
            kind = look;
            fill = background;
            line = border;
            focus = marker;
            caption = label;
            glyph = icon;
            ring = GetComponent<Outline>();
            Apply(true);
        }

        public void OnPointerEnter(PointerEventData eventData) => hover = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            hover = false;
            down = false;
        }

        public void OnPointerDown(PointerEventData eventData) => down = true;

        public void OnPointerUp(PointerEventData eventData) => down = false;

        void OnDisable()
        {
            hover = down = false;
            shown = -1;
        }

        void LateUpdate() => Apply(false);

        void Apply(bool force)
        {
            if (button == null) return;
            int state = !button.IsInteractable() ? 0 : down ? 3 : Selected || hover ? 2 : 1;
            if (state == shown && !force) return;
            shown = state;
            bool focused = state >= 2;
            Color fillColour, lineColour, textColour;
            switch (kind)
            {
                case GameButtonKind.Primary:
                    fillColour = state == 0 ? GameUi.WithAlpha(GameUi.Accent, .35f) : state == 3 ? GameUi.Accent : focused ? GameUi.AccentHover : GameUi.Accent;
                    lineColour = Color.clear;
                    textColour = state == 0 ? GameUi.WithAlpha(GameUi.AccentInk, .6f) : GameUi.AccentInk;
                    break;
                case GameButtonKind.Danger:
                    fillColour = state == 0 ? GameUi.WithAlpha(GameUi.PanelColor, .6f) : focused ? GameUi.Hex(0x3A1219) : GameUi.WithAlpha(GameUi.PanelRaised, .97f);
                    lineColour = state == 0 ? GameUi.BorderSoft : focused ? GameUi.Danger : GameUi.WithAlpha(GameUi.Danger, .55f);
                    textColour = state == 0 ? GameUi.TextFaint : focused ? GameUi.Hex(0xFF7A84) : GameUi.Danger;
                    break;
                case GameButtonKind.Quiet:
                    fillColour = focused ? GameUi.WithAlpha(GameUi.AccentDim, .85f) : Color.clear;
                    lineColour = focused ? GameUi.WithAlpha(GameUi.Accent, .6f) : Color.clear;
                    textColour = state == 0 ? GameUi.TextFaint : focused ? GameUi.AccentHover : GameUi.TextDim;
                    break;
                default:
                    fillColour = state == 0 ? GameUi.WithAlpha(GameUi.PanelColor, .6f) : focused ? GameUi.AccentDim : GameUi.WithAlpha(GameUi.PanelRaised, .97f);
                    lineColour = state == 0 ? GameUi.BorderSoft : focused ? GameUi.Accent : GameUi.Border;
                    textColour = state == 0 ? GameUi.TextFaint : focused ? GameUi.AccentHover : GameUi.Text;
                    break;
            }

            if (state == 3 && kind != GameButtonKind.Primary) fillColour = GameUi.Hex(0x5A400C);
            fill.color = fillColour;
            if (line != null) line.color = lineColour;
            caption.color = textColour;
            if (glyph != null) glyph.color = textColour;
            if (focus != null) focus.enabled = focused && kind != GameButtonKind.Primary && focus.sprite != null;
            if (ring != null) ring.enabled = focused && kind == GameButtonKind.Primary;
        }
    }

    /// <summary>
    /// Whether the player is steering with a controller (or the keyboard's arrows) rather than
    /// the mouse, so menus can keep a button selected and show controller hints.
    /// </summary>
    public static class PadInput
    {
        static int polled = -1;
        static bool active, mouseSeen;
        static Vector2 lastMouse;

        public static bool Active
        {
            get
            {
                Poll();
                return active;
            }
        }

        /// <summary>Call once a frame or more; repeated calls in a frame are free.</summary>
        public static void Poll()
        {
            if (polled == Time.frameCount) return;
            polled = Time.frameCount;
            var pad = Gamepad.current;
            if (pad != null && pad.enabled && (pad.leftStick.ReadValue().sqrMagnitude > .25f || pad.dpad.ReadValue().sqrMagnitude > .25f ||
                pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                active = true;
            var stick = Joystick.current;
            if (stick != null && stick.enabled && (stick.stick.ReadValue().sqrMagnitude > .25f || stick.trigger.wasPressedThisFrame))
                active = true;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
                active = true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.enabled)
            {
                var position = mouse.position.ReadValue();
                bool moved = mouseSeen && (position - lastMouse).sqrMagnitude > 64f;
                if (moved || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) active = false;
                if (moved || !mouseSeen) lastMouse = position;
                mouseSeen = true;
            }
        }

        /// <summary>A move from the stick, the d-pad or the arrow keys, repeated while held.</summary>
        public static Vector2Int Move(ref float repeatAt, float firstDelay = .32f, float repeat = .16f)
        {
            Vector2 value = Vector2.zero;
            var pad = Gamepad.current;
            if (pad != null && pad.enabled)
            {
                value += pad.leftStick.ReadValue();
                value += pad.dpad.ReadValue();
            }

            var stick = Joystick.current;
            if (stick != null && stick.enabled) value += stick.stick.ReadValue();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.leftArrowKey.isPressed) value.x -= 1;
                if (keyboard.rightArrowKey.isPressed) value.x += 1;
                if (keyboard.upArrowKey.isPressed) value.y += 1;
                if (keyboard.downArrowKey.isPressed) value.y -= 1;
            }

            if (value.sqrMagnitude < .36f)
            {
                repeatAt = 0;
                return Vector2Int.zero;
            }

            float now = Time.unscaledTime;
            if (repeatAt > 0 && now < repeatAt) return Vector2Int.zero;
            repeatAt = now + (repeatAt == 0 ? firstDelay : repeat);
            var step = Mathf.Abs(value.x) > Mathf.Abs(value.y) ? new Vector2Int(value.x > 0 ? 1 : -1, 0) : new Vector2Int(0, value.y > 0 ? 1 : -1);
            active = true;
            return step;
        }

        public static bool Submit()
        {
            var pad = Gamepad.current;
            var stick = Joystick.current;
            var keyboard = Keyboard.current;
            return pad != null && pad.enabled && pad.buttonSouth.wasPressedThisFrame
                || stick != null && stick.enabled && stick.trigger.wasPressedThisFrame
                || keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        }

        public static bool Back()
        {
            var pad = Gamepad.current;
            var keyboard = Keyboard.current;
            return pad != null && pad.enabled && pad.buttonEast.wasPressedThisFrame
                || keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        }
    }
}
