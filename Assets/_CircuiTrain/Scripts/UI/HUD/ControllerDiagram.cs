using System.Collections.Generic;
using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.HUD
{
    /// <summary>
    /// A large labelled map of the PS4 controller: the same drawing as the corner display, with each
    /// control the game uses filled in its colour and a line out to what it does. Controls on the
    /// left half are named on the left, the rest on the right. Shown in the first mission's
    /// introduction and on the pause menu's Controls page.
    /// </summary>
    public static class ControllerDiagram
    {
        /// <summary>The board's controls, as Location 1 teaches them.</summary>
        public static readonly (ControllerOverlay.Part part, string does)[] BoardControls =
        {
            (ControllerOverlay.Part.L1, "Previous tool"),
            (ControllerOverlay.Part.LeftStick, "Move · circle to turn"),
            (ControllerOverlay.Part.R1, "Next tool"),
            (ControllerOverlay.Part.Options, "Pause"),
            (ControllerOverlay.Part.Triangle, "Pick a tool"),
            (ControllerOverlay.Part.Circle, "Back · put down"),
            (ControllerOverlay.Part.Square, "Meter dial"),
            (ControllerOverlay.Part.Cross, "Choose · hold to use"),
        };

        /// <summary>
        /// Builds the map in <paramref name="parent"/>, its drawing <paramref name="drawingWidth"/> wide and
        /// centred, with <paramref name="labelWidth"/> for the names on each side. Returns the map's rect.
        /// </summary>
        public static RectTransform Build(RectTransform parent, float drawingWidth, float labelWidth,
            IEnumerable<(ControllerOverlay.Part part, string does)> controls, int fontSize = 22)
        {
            float scale = drawingWidth / ControllerOverlay.ArtWidth, drawingHeight = ControllerOverlay.ArtHeight * scale;
            const float gap = 26;
            var map = GameUi.Rect("Controller map", parent);
            map.sizeDelta = new Vector2(drawingWidth + 2 * (labelWidth + gap), drawingHeight);
            var drawing = GameUi.Rect("Drawing", map);
            drawing.anchorMin = drawing.anchorMax = new Vector2(.5f, .5f);
            drawing.sizeDelta = new Vector2(drawingWidth, drawingHeight);

            var list = controls.ToList();
            // Each named control filled in its colour, under the outline.
            foreach (var (part, _) in list)
            {
                var (file, box) = ControllerOverlay.Shapes[part];
                var colour = ControllerOverlay.Colour(part);
                var fill = GameUi.Image(drawing, part.ToString(), ControllerOverlay.Load("Controller/part_" + file), GameUi.WithAlpha(colour, .55f), false);
                Centre(fill.rectTransform, Point(box, scale), new Vector2(box.width, box.height) * scale);
            }

            var outline = GameUi.Image(drawing, "Outline", ControllerOverlay.Load("Controller/ps4_outline"), Color.white, false);
            GameUi.Stretch(outline.rectTransform);
            outline.raycastTarget = false;

            // Names: left-half controls on the left, the rest on the right, each side spread top to bottom.
            float rowHeight = fontSize + 18;
            foreach (bool leftSide in new[] { true, false })
            {
                var side = list.Where(c => (ControllerOverlay.Shapes[c.part].box.center.x < ControllerOverlay.ArtWidth * .5f) == leftSide)
                    .OrderBy(c => ControllerOverlay.Shapes[c.part].box.center.y).ToList();
                float y = 0, top = drawingHeight * .5f;
                for (int i = 0; i < side.Count; i++)
                {
                    var (part, does) = side[i];
                    var box = ControllerOverlay.Shapes[part].box;
                    var point = Point(box, scale);
                    // Rows keep their part's height where they can, and never overlap the row above.
                    float want = Mathf.Clamp(point.y, -drawingHeight + rowHeight * .5f, -rowHeight * .5f);
                    y = i == 0 ? want : Mathf.Min(want, y - rowHeight);
                    float labelX = leftSide ? -gap : drawingWidth + gap;
                    Label(drawing, part, does, new Vector2(labelX, y), labelWidth, rowHeight, leftSide, fontSize);
                    // A line from the control's edge to its name.
                    float edge = leftSide ? point.x - box.width * scale * .5f : point.x + box.width * scale * .5f;
                    Line(drawing, new Vector2(edge, point.y), new Vector2(labelX + (leftSide ? -4 : 4), y), ControllerOverlay.Colour(part));
                }
            }

            return map;
        }

        static Vector2 Point(Rect box, float scale) => new Vector2(box.center.x * scale, -box.center.y * scale);

        static void Centre(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var graphic = rect.GetComponent<Graphic>();
            if (graphic != null) graphic.raycastTarget = false;
        }

        static void Label(RectTransform drawing, ControllerOverlay.Part part, string does, Vector2 at, float width, float height, bool leftSide, int fontSize)
        {
            var row = GameUi.Rect(part + " name", drawing);
            row.anchorMin = row.anchorMax = new Vector2(0, 1);
            row.pivot = new Vector2(leftSide ? 1 : 0, .5f);
            row.anchoredPosition = at;
            row.sizeDelta = new Vector2(width, height);
            string symbol = ControllerOverlay.Symbol(part);
            bool shape = symbol.Length == 1;
            var key = GameUi.Label(row, "Button", symbol, shape ? fontSize + 8 : fontSize - 4, ControllerOverlay.Colour(part), FontStyle.Bold,
                leftSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            key.horizontalOverflow = HorizontalWrapMode.Overflow; key.verticalOverflow = VerticalWrapMode.Overflow;
            var text = GameUi.Label(row, "Does", does, fontSize, GameUi.Text, FontStyle.Bold, leftSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = Mathf.Max(12, fontSize - 8); text.resizeTextMaxSize = fontSize;
            float keyWidth = shape ? 34 : 84;
            if (leftSide)
            {
                GameUi.Stretch(key.rectTransform, width - keyWidth, 0, 0, 0);
                GameUi.Stretch(text.rectTransform, 0, 0, keyWidth + 10, 0);
            }
            else
            {
                GameUi.Stretch(key.rectTransform, 0, 0, width - keyWidth, 0);
                GameUi.Stretch(text.rectTransform, keyWidth + 10, 0, 0, 0);
            }
        }

        static void Line(RectTransform drawing, Vector2 from, Vector2 to, Color colour)
        {
            var line = GameUi.Image(drawing, "Line", null, GameUi.WithAlpha(colour, .85f), false).rectTransform;
            line.anchorMin = line.anchorMax = new Vector2(0, 1);
            line.pivot = new Vector2(0, .5f);
            var along = to - from;
            line.anchoredPosition = from;
            line.sizeDelta = new Vector2(along.magnitude, 2.5f);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            line.GetComponent<Image>().raycastTarget = false;
        }
    }
}
