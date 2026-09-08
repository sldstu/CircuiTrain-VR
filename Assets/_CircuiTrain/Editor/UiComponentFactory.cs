using CircuiTrain.UI.Components;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the styled UI components described in the visual pass — panels, buttons, bars,
    /// star rows, step badges, module rows, and checklist rows — entirely from a
    /// <see cref="UIStyleKit"/>.
    ///
    /// <para>
    /// Screens call these instead of assembling raw Images and Texts, which is what keeps corner
    /// radius, border weight, padding, and colour consistent across every screen rather than
    /// drifting per screen. <see cref="UiBuildKit"/> still provides the low-level rect and
    /// GameObject plumbing underneath.
    /// </para>
    /// </summary>
    public static class UiComponentFactory
    {
        /// <summary>Which accent a panel's top strip carries.</summary>
        public enum AccentTone
        {
            None,
            Amber,
            Purple,
            Danger,
            Success
        }

        // -- Text ------------------------------------------------------------------------------

        /// <summary>A header/label in the condensed display face, upper-cased per the style kit.</summary>
        public static Text Header(UIStyleKit kit, Transform parent, string name, string content, int size, Color color,
            TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var text = UiBuildKit.CreateText(parent, name, kit.HeaderCase(content), size, color, FontStyle.Bold, align,
                anchorMin, anchorMax, pivot, pos, sizeDelta);
            text.font = kit.ResolveDisplayFont();
            return text;
        }

        /// <summary>
        /// A label in the display face that keeps its original casing. The reference sets section
        /// headers in caps but leaves list items and titles in Title Case, so those use this.
        /// </summary>
        public static Text Label(UIStyleKit kit, Transform parent, string name, string content, int size, Color color,
            TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var text = UiBuildKit.CreateText(parent, name, content, size, color, FontStyle.Bold, align,
                anchorMin, anchorMax, pivot, pos, sizeDelta);
            text.font = kit.ResolveDisplayFont();
            return text;
        }

        /// <summary>Body copy in the reading face.</summary>
        public static Text Body(UIStyleKit kit, Transform parent, string name, string content, int size, Color color,
            TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var text = UiBuildKit.CreateText(parent, name, content, size, color, FontStyle.Normal, align,
                anchorMin, anchorMax, pivot, pos, sizeDelta);
            text.font = kit.ResolveBodyFont();
            return text;
        }

        // -- PanelBase -------------------------------------------------------------------------

        /// <summary>
        /// A rounded panel with the kit's fill, a 1-2px border ring, and an optional coloured accent
        /// strip along the top edge. Returns the panel root; children go under it.
        /// </summary>
        public static RectTransform PanelBase(UIStyleKit kit, Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta,
            AccentTone accent = AccentTone.None, bool raised = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            var fill = go.GetComponent<Image>();
            fill.sprite = kit.PanelR12;
            fill.type = Image.Type.Sliced;
            fill.color = raised ? kit.PanelFillRaised : kit.PanelFill;

            var border = UiBuildKit.CreateStretchedImage(go.transform, "Border", kit.PanelBorder);
            border.sprite = kit.PanelR12Border;
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;

            if (accent != AccentTone.None)
            {
                var strip = UiBuildKit.CreateImage(go.transform, "AccentStrip", AccentColor(kit, accent),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -3), new Vector2(-24, 4));
                strip.raycastTarget = false;
            }

            return go.GetComponent<RectTransform>();
        }

        /// <summary>Resolves an <see cref="AccentTone"/> to its style-kit colour.</summary>
        public static Color AccentColor(UIStyleKit kit, AccentTone tone)
        {
            switch (tone)
            {
                case AccentTone.Purple: return kit.Purple;
                case AccentTone.Danger: return kit.Danger;
                case AccentTone.Success: return kit.Success;
                case AccentTone.Amber:
                default: return kit.Amber;
            }
        }

        // -- Buttons ---------------------------------------------------------------------------

        /// <summary>Solid amber button for the dominant action on a screen — PLAY, START MISSION, CONTINUE.</summary>
        public static Button PrimaryButton(UIStyleKit kit, Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var go = NewButtonObject(kit, parent, name, anchorMin, anchorMax, pivot, pos, sizeDelta);

            var image = go.GetComponent<Image>();
            image.color = Color.white;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = kit.Amber;
            colors.highlightedColor = kit.AmberBright;
            colors.pressedColor = Color.Lerp(kit.Amber, Color.black, 0.25f);
            colors.selectedColor = kit.AmberBright;
            colors.disabledColor = kit.Muted;
            button.colors = colors;

            var text = Header(kit, go.transform, "Label", label, kit.SizeH3, kit.TextOnAmber, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            text.raycastTarget = false;

            return button;
        }

        /// <summary>Dark outlined button for supporting actions — MODULES, OPTIONS, CREDITS, EXIT, BACK.</summary>
        public static Button SecondaryButton(UIStyleKit kit, Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta,
            AccentTone borderTone = AccentTone.None)
        {
            var go = NewButtonObject(kit, parent, name, anchorMin, anchorMax, pivot, pos, sizeDelta);

            var image = go.GetComponent<Image>();
            image.color = Color.white;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = kit.PanelFill;
            colors.highlightedColor = kit.PanelFillRaised;
            colors.pressedColor = kit.AmberDim;
            colors.selectedColor = kit.PanelFillRaised;
            colors.disabledColor = Color.Lerp(kit.PanelFill, Color.black, 0.4f);
            button.colors = colors;

            Color borderColor = borderTone == AccentTone.None ? kit.PanelBorder : AccentColor(kit, borderTone);
            var border = UiBuildKit.CreateStretchedImage(go.transform, "Border", borderColor);
            border.sprite = kit.PanelR8Border;
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;

            Color labelColor = borderTone == AccentTone.None ? kit.TextPrimary : AccentColor(kit, borderTone);
            var text = Header(kit, go.transform, "Label", label, kit.SizeH3, labelColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            text.raycastTarget = false;

            return button;
        }

        private static GameObject NewButtonObject(UIStyleKit kit, Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            var image = go.GetComponent<Image>();
            image.sprite = kit.PanelR8;
            image.type = Image.Type.Sliced;

            return go;
        }

        // -- Text field ------------------------------------------------------------------------

        /// <summary>
        /// A single-line text field built from the same rounded sprites and colours as the buttons,
        /// so a form row sits at the same radius and border weight as everything around it. The
        /// well is filled with the kit's ground colour so it reads as inset into its panel.
        ///
        /// <para>
        /// The style kit carried no field of its own because nothing needed one until the login
        /// screen. This is that shape, assembled from existing kit sprites and colours rather than
        /// imported art.
        /// </para>
        /// </summary>
        /// <param name="textLeftInset">
        /// Left padding for the typed text and the placeholder. Widen it when an icon sits inside
        /// the well, so the caret starts clear of the glyph instead of on top of it.
        /// </param>
        public static InputField TextField(UIStyleKit kit, Transform parent, string name, string placeholder,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta,
            int characterLimit = 0, float textLeftInset = 20f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            var background = go.GetComponent<Image>();
            background.sprite = kit.PanelR8;
            background.type = Image.Type.Sliced;
            background.color = Color.white;

            var border = UiBuildKit.CreateStretchedImage(go.transform, "Border", kit.PanelBorder);
            border.sprite = kit.PanelR8Border;
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;

            var placeholderText = Body(kit, go.transform, "Placeholder", placeholder, kit.SizeBody, kit.TextDim,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            InsetFieldText(placeholderText, textLeftInset);

            var text = Body(kit, go.transform, "Text", string.Empty, kit.SizeBody, kit.TextPrimary,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            text.supportRichText = false;
            InsetFieldText(text, textLeftInset);

            var field = go.GetComponent<InputField>();
            field.targetGraphic = background;
            field.textComponent = text;
            field.placeholder = placeholderText;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = characterLimit;
            field.customCaretColor = true;
            field.caretColor = kit.Amber;
            field.selectionColor = new Color(kit.Amber.r, kit.Amber.g, kit.Amber.b, 0.35f);

            // The field is a Selectable, so its tint multiplies the white background sprite exactly
            // the way a button's does. Focus lifts the well from ground to the raised panel fill.
            var colors = field.colors;
            colors.normalColor = kit.Ground;
            colors.highlightedColor = kit.PanelFillRaised;
            colors.pressedColor = kit.PanelFillRaised;
            colors.selectedColor = kit.PanelFillRaised;
            colors.disabledColor = Color.Lerp(kit.Ground, Color.black, 0.4f);
            field.colors = colors;

            return field;
        }

        /// <summary>Pads a field's text and placeholder so neither sits against the border.</summary>
        private static void InsetFieldText(Text text, float leftInset)
        {
            var rect = text.rectTransform;
            rect.offsetMin = new Vector2(leftInset, 6f);
            rect.offsetMax = new Vector2(-20f, -6f);
        }

        // -- Person glyph ----------------------------------------------------------------------

        /// <summary>
        /// A head-and-shoulders glyph, for a name field and a profile avatar.
        ///
        /// <para>
        /// Composed from the kit's circle rather than imported: the two icon kits have no
        /// single-person mark (the nearest is a framed three-person "users" button, which reads as
        /// a group and carries its own frame), and drawing one shape twice under a mask keeps the
        /// glyph on the kit's own geometry instead of introducing a lone imported icon.
        /// </para>
        ///
        /// <para>
        /// The shoulders are a second circle placed mostly below the mask, so only its top arc
        /// shows. Every offset is a fraction of <paramref name="size"/>, so the glyph holds its
        /// proportions at field size and at avatar size.
        /// </para>
        /// </summary>
        public static RectTransform PersonGlyph(UIStyleKit kit, Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.SetRect(rect, anchorMin, anchorMax, pivot, pos, new Vector2(size, size));

            var head = UiBuildKit.CreateImage(go.transform, "Head", color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, size * 0.27f), new Vector2(size * 0.40f, size * 0.40f));
            head.sprite = kit.Circle;
            head.raycastTarget = false;

            var shoulders = UiBuildKit.CreateImage(go.transform, "Shoulders", color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -size * 0.48f), new Vector2(size * 0.86f, size * 0.86f));
            shoulders.sprite = kit.Circle;
            shoulders.raycastTarget = false;

            return rect;
        }

        // -- Link button -----------------------------------------------------------------------

        /// <summary>
        /// Text that behaves like a button — the "New here? Register" line under a form. There is
        /// no plate and no border, so the label itself is the button's target graphic and the
        /// colour block drives hover and press on the text colour.
        ///
        /// <para>
        /// The label is left white and tinted entirely through the colour block. A
        /// <see cref="Selectable"/> multiplies its state colour into the graphic's own colour, so a
        /// label pre-coloured muted grey could never brighten to amber on hover.
        /// </para>
        /// </summary>
        public static Button LinkButton(UIStyleKit kit, Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            // Invisible, but still the raycast target: it gives the line a click area taller than
            // the glyphs, which a text-only hit box would not.
            var hitArea = go.GetComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);

            var text = Body(kit, go.transform, "Label", label, kit.SizeBody, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            text.raycastTarget = false;

            var button = go.GetComponent<Button>();
            button.targetGraphic = text;

            var colors = button.colors;
            colors.normalColor = kit.TextMuted;
            colors.highlightedColor = kit.Amber;
            colors.pressedColor = kit.AmberBright;
            colors.selectedColor = kit.TextMuted;
            colors.disabledColor = kit.Muted;
            button.colors = colors;

            return button;
        }

        // -- Tab -------------------------------------------------------------------------------

        /// <summary>
        /// One tab of a tab strip, built on the kit's secondary button so it inherits the same
        /// plate, radius, and hover/press transitions as every other supporting control. The
        /// returned <see cref="TabButtonView"/> owns the selected look on top of that.
        /// </summary>
        public static TabButtonView Tab(UIStyleKit kit, Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            Button button = SecondaryButton(kit, parent, name, label, anchorMin, anchorMax, pivot, pos, sizeDelta);

            var underline = UiBuildKit.CreateImage(button.transform, "Underline", kit.Amber,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(-24f, 4f));
            underline.sprite = kit.Pill;
            underline.type = Image.Type.Sliced;
            underline.raycastTarget = false;

            var view = button.gameObject.AddComponent<TabButtonView>();

            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "button", button);
                UiBuildKit.SetRef(so, "border", button.transform.Find("Border").GetComponent<Image>());
                UiBuildKit.SetRef(so, "underline", underline);
                UiBuildKit.SetRef(so, "label", button.transform.Find("Label").GetComponent<Text>());
                UiBuildKit.SetColor(so, "selectedColor", kit.Amber);
                UiBuildKit.SetColor(so, "unselectedBorderColor", kit.PanelBorder);
                UiBuildKit.SetColor(so, "unselectedLabelColor", kit.TextMuted);
                UiBuildKit.SetColor(so, "selectedFill", kit.PanelFillRaised);
                UiBuildKit.SetColor(so, "unselectedFill", kit.PanelFill);
            });

            return view;
        }

        // -- Badge -----------------------------------------------------------------------------

        /// <summary>
        /// A small outlined pill carrying one line of status text — a rank, a state, a tag. Hollow
        /// rather than filled so it reads as a label beside a name instead of competing with the
        /// screen's one solid amber button.
        /// </summary>
        public static Text Badge(UIStyleKit kit, Transform parent, string name, string content, Color tone,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            var fill = go.GetComponent<Image>();
            fill.sprite = kit.Pill;
            fill.type = Image.Type.Sliced;
            fill.color = new Color(tone.r, tone.g, tone.b, 0.12f);
            fill.raycastTarget = false;

            var border = UiBuildKit.CreateStretchedImage(go.transform, "Border", tone);
            border.sprite = kit.PillBorder;
            border.type = Image.Type.Sliced;
            border.raycastTarget = false;

            var text = Header(kit, go.transform, "Label", content, kit.SizeSmall, tone, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, 0f));
            text.raycastTarget = false;

            return text;
        }

        // -- ProgressBar -----------------------------------------------------------------------

        /// <summary>
        /// A pill-shaped bar with optional caption and percentage readout, wired to a
        /// <see cref="ProgressBarView"/> so the screen sets a 0-1 value and nothing else.
        /// </summary>
        public static ProgressBarView ProgressBar(UIStyleKit kit, Transform parent, string name,
            ProgressBarView.BarMode mode, string caption, bool showPercentage,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            if (kit == null)
            {
                Debug.LogError($"[UiComponentFactory] ProgressBar '{name}' was built with a null style kit — " +
                               "its colours and sprites will be missing. Run CircuiTrain > Setup > Build UI Style Kit.");
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(ProgressBarView));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, sizeDelta);

            Text captionLabel = null;
            Text valueLabel = null;
            float barTop = 0f;

            if (!string.IsNullOrEmpty(caption))
            {
                captionLabel = Header(kit, go.transform, "Caption", caption, kit.SizeSmall, kit.TextMuted, TextAnchor.LowerLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(0, 20));
                barTop = 24f;
            }

            if (showPercentage)
            {
                valueLabel = Header(kit, go.transform, "Value", "0%", kit.SizeSmall, kit.TextPrimary, TextAnchor.LowerRight,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(0, 20));
            }

            // Track
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(go.transform, false);
            var trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 1f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.anchoredPosition = new Vector2(0f, -barTop);
            trackRect.sizeDelta = new Vector2(0f, kit.BarHeight);

            var track = trackGo.GetComponent<Image>();
            track.sprite = kit.Pill;
            track.type = Image.Type.Sliced;
            track.color = kit.PanelFillRaised;
            track.raycastTarget = false;

            // Fill — anchorMax.x is driven by ProgressBarView.
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var fillImage = fillGo.GetComponent<Image>();
            fillImage.sprite = kit.Pill;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = kit.Amber;
            fillImage.raycastTarget = false;

            var view = go.GetComponent<ProgressBarView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "style", kit);
                UiBuildKit.SetEnum(so, "mode", (int)mode);
                UiBuildKit.SetRef(so, "track", track);
                UiBuildKit.SetRef(so, "fill", fillRect);
                UiBuildKit.SetRef(so, "fillImage", fillImage);
                UiBuildKit.SetRef(so, "captionLabel", captionLabel);
                UiBuildKit.SetRef(so, "valueLabel", valueLabel);
                UiBuildKit.SetBool(so, "showPercentage", showPercentage);
            });

            return view;
        }

        // -- StarRating ------------------------------------------------------------------------

        /// <summary>A horizontal star row wired to a <see cref="StarRatingView"/>.</summary>
        public static StarRatingView StarRating(UIStyleKit kit, Transform parent, string name, int starCount, float starSize, float gap,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos)
        {
            float width = (starCount * starSize) + ((starCount - 1) * gap);

            var go = new GameObject(name, typeof(RectTransform), typeof(StarRatingView));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, new Vector2(width, starSize));

            var stars = new System.Collections.Generic.List<Image>();
            for (int i = 0; i < starCount; i++)
            {
                var star = UiBuildKit.CreateImage(go.transform, $"Star_{i}", kit.TextDim,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * (starSize + gap), 0f), new Vector2(starSize, starSize));

                star.sprite = kit.StarOutline;
                star.raycastTarget = false;
                stars.Add(star);
            }

            var view = go.GetComponent<StarRatingView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "style", kit);
                UiBuildKit.SetObjectList(so, "stars", stars);
            });

            return view;
        }

        // -- StepBadge -------------------------------------------------------------------------

        /// <summary>A small circular numbered badge wired to a <see cref="StepBadgeView"/>.</summary>
        public static StepBadgeView StepBadge(UIStyleKit kit, Transform parent, string name, int number, float diameter,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, bool purple = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(StepBadgeView));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, new Vector2(diameter, diameter));

            var badge = UiBuildKit.CreateStretchedImage(go.transform, "Badge", purple ? kit.Purple : kit.Amber);
            badge.sprite = kit.CircleRing;
            badge.raycastTarget = false;

            var label = Header(kit, go.transform, "Number", number.ToString(), kit.SizeSmall, kit.TextPrimary, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            label.raycastTarget = false;

            var view = go.GetComponent<StepBadgeView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "style", kit);
                UiBuildKit.SetBool(so, "usePurpleAccent", purple);
                UiBuildKit.SetRef(so, "badge", badge);
                UiBuildKit.SetRef(so, "numberLabel", label);
            });

            return view;
        }
    }
}
