using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Generates the sprites the Login / Register reference design needs but uGUI cannot draw on
    /// its own: the panel's <c>clip-path</c> chamfer, the button's two-corner chamfer, 1px hairline
    /// borders, the backdrop's grid and circuit-trace patterns, the panel's masked grid wash, and
    /// the four line icons that are inline SVG in the reference file.
    ///
    /// <para>
    /// Everything here is a direct rasterisation of a value in
    /// <c>login_register_reference.html</c> — corner sizes, stroke widths, pattern periods and
    /// icon path data are copied from it rather than eyeballed. Shapes are drawn white with an
    /// alpha coverage mask so the colour still comes from the <see cref="UnityEngine.UI.Image"/>
    /// tint, which keeps the reference's palette in one place (the builder) and lets a
    /// <see cref="UnityEngine.UI.Button"/>'s colour block drive hover and press.
    /// </para>
    ///
    /// <para>
    /// The two chamfered plates are 9-sliced: each corner cell is large enough to hold its whole
    /// chamfer, so the cut survives at any panel or button size while the straight edges stretch.
    /// </para>
    /// </summary>
    public static class AccessScreenArt
    {
        public const string Folder = "Assets/_CircuiTrain/Art/UI/Access";

        public const string PanelFillPath = Folder + "/panel_chamfer_fill.png";
        public const string PanelBorderPath = Folder + "/panel_chamfer_border.png";
        public const string PanelCornerAccentPath = Folder + "/panel_corner_accent.png";
        public const string PanelGridPath = Folder + "/panel_grid_wash.png";
        public const string ButtonFillPath = Folder + "/button_chamfer_fill.png";
        public const string RectBorderPath = Folder + "/rect_border_1px.png";
        public const string BackdropGridPath = Folder + "/backdrop_grid_46.png";
        public const string BackdropTracesPath = Folder + "/backdrop_traces_230.png";
        public const string Glow65Path = Folder + "/glow_falloff_65.png";
        public const string Glow60Path = Folder + "/glow_falloff_60.png";
        public const string IconUserPath = Folder + "/icon_user.png";
        public const string IconLockPath = Folder + "/icon_lock.png";
        public const string IconMailPath = Folder + "/icon_mail.png";
        public const string IconBoltPath = Folder + "/icon_bolt.png";

        /// <summary>
        /// How much larger than the reference the card is drawn.
        ///
        /// <para>
        /// The design is a 440px column in a browser. On this screen it takes one half of a
        /// two-column layout, so every measurement of the card — here and in the builder — is the
        /// reference's value times this. The plates are <b>authored</b> at their final size rather
        /// than stretched, which keeps the chamfer in proportion and point-sharp. The backdrop is
        /// not scaled: it fills the same 1920x1080 either way, exactly as the page does.
        /// </para>
        /// </summary>
        public const float Scale = 1.4f;

        /// <summary>Every <c>border: 1px solid</c> in the reference, at the card's scale.</summary>
        private const float BorderWidth = Scale;

        // -- Reference values ---------------------------------------------------------------------
        // .panel  clip-path: polygon(0 0, calc(100% - 20px) 0, 100% 20px, 100% 100%, 0 100%)
        private static readonly int PanelChamfer = Px(20f);

        // .btn  clip-path: polygon(10px 0, 100% 0, 100% calc(100% - 10px), calc(100% - 10px) 100%, 0 100%, 0 10px)
        private static readonly int ButtonChamfer = Px(10f);

        // .panel::before  background-size: 26px 26px; mask-image: radial-gradient(circle at 100% 0%, black, transparent 55%)
        private static readonly int PanelGridCell = Px(26f);
        private static readonly int PanelGridSize = Px(440f);

        // #grid pattern width/height 46, stroke-width 1
        private const int BackdropGridCell = 46;

        // #traces pattern width/height 230, stroke-width 1.4, via circles r 2.6
        private const int TracePeriod = 230;
        private const float TraceStroke = 1.4f;
        private const float TraceViaRadius = 2.6f;

        // Icons are drawn from a 24-unit viewBox at 4x so the 1.8 stroke lands on whole pixels.
        private const int IconScale = 4;
        private const int IconSize = 24 * IconScale;
        private const float IconStroke = 1.8f * IconScale;

        private static readonly Color TracePathColor = Hex(0x1A2440);
        private static readonly Color TraceViaColor = Hex(0x233052);

        [MenuItem("CircuiTrain/Setup/Generate Access Screen Art", priority = 39)]
        public static void Generate()
        {
            UiBuildKit.EnsureFolder(Folder);

            BuildPanelPlates();
            BuildButtonPlate();
            BuildRectBorder();
            BuildBackdropGrid();
            BuildBackdropTraces();
            BuildGlow(Glow65Path, 0.65f);
            BuildGlow(Glow60Path, 0.60f);
            BuildIcons();

            AssetDatabase.Refresh();
            Debug.Log($"[AccessScreenArt] Generated the Login / Register sprites into '{Folder}'.");
        }

        /// <summary>Generates the sprites only if any of them is missing, so the builder can call it freely.</summary>
        public static void EnsureGenerated()
        {
            string[] required =
            {
                PanelFillPath, PanelBorderPath, PanelCornerAccentPath, PanelGridPath,
                ButtonFillPath, RectBorderPath, BackdropGridPath, BackdropTracesPath,
                Glow65Path, Glow60Path, IconUserPath, IconLockPath, IconMailPath, IconBoltPath
            };

            foreach (string path in required)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    Generate();
                    return;
                }
            }
        }

        // -- Panel -------------------------------------------------------------------------------

        /// <summary>
        /// The chamfered plate, as a fill and a separate 1px outline so the two can carry the
        /// reference's two different colours (<c>--panel</c> and <c>--border</c>).
        /// </summary>
        private static void BuildPanelPlates()
        {
            // The corner cells leave a little slack around the chamfer and a 1px stretchable centre,
            // so the plate 9-slices cleanly at any panel height.
            int corner = Px(24f);
            int size = corner * 2 + 1;

            var fill = new Canvas2D(size, size);
            var border = new Canvas2D(size, size);
            var accent = new Canvas2D(PanelChamfer, PanelChamfer);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = PanelDistance(p, size, size);

                    fill.Blend(x, y, Color.white, Mathf.Clamp01(0.5f - d));

                    border.Blend(x, y, Color.white, BandCoverage(d, BorderWidth));
                }
            }

            // .panel::after — linear-gradient(135deg, transparent 48%, #B87F0C 50%, transparent 52%)
            // over the 20x20 corner box, then clipped by the same chamfer as the plate.
            float gradientLength = PanelChamfer * (Mathf.Abs(Mathf.Sin(Mathf.Deg2Rad * 135f)) + Mathf.Abs(Mathf.Cos(Mathf.Deg2Rad * 135f)));
            var axis = new Vector2(Mathf.Sin(Mathf.Deg2Rad * 135f), Mathf.Cos(Mathf.Deg2Rad * 135f) * -1f);
            var boxCentre = new Vector2(PanelChamfer * 0.5f, PanelChamfer * 0.5f);

            for (int y = 0; y < PanelChamfer; y++)
            {
                for (int x = 0; x < PanelChamfer; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    // The chamfer cut runs corner to corner across this box.
                    float cut = Vector2.Dot(p - new Vector2(0f, 0f), new Vector2(0.70710678f, -0.70710678f));
                    if (cut > 0.5f)
                    {
                        continue;
                    }

                    float t = 0.5f + Vector2.Dot(p - boxCentre, axis) / gradientLength;
                    float band = 1f - Mathf.Abs(t - 0.5f) / 0.02f;
                    accent.Blend(x, y, Color.white, Mathf.Clamp01(band) * Mathf.Clamp01(0.5f - cut));
                }
            }

            WritePng(PanelFillPath, fill.ToTexture(), new Vector4(corner, corner, corner, corner), false);
            WritePng(PanelBorderPath, border.ToTexture(), new Vector4(corner, corner, corner, corner), false);
            WritePng(PanelCornerAccentPath, accent.ToTexture(), Vector4.zero, false);

            BuildPanelGridWash();
        }

        /// <summary>
        /// Signed distance to the chamfered plate: the intersection of the four edges and the
        /// top-right cut, which is convex, so the largest half-plane distance is the answer.
        /// </summary>
        private static float PanelDistance(Vector2 p, float w, float h)
        {
            float d = Mathf.Max(-p.x, -p.y);
            d = Mathf.Max(d, p.x - w);
            d = Mathf.Max(d, p.y - h);

            // Cut from (w - 20, 0) to (w, 20), outward normal pointing up and to the right.
            float cut = Vector2.Dot(p - new Vector2(w - PanelChamfer, 0f), new Vector2(0.70710678f, -0.70710678f));
            return Mathf.Max(d, cut);
        }

        /// <summary>
        /// .panel::before — a 26px grid in --border-soft, faded out by a radial mask centred on the
        /// panel's top-right corner. Baked at a fixed size and pinned to that corner, since the mask
        /// reaches zero well inside the plate; the chamfered triangle is cleared so the wash cannot
        /// spill past the cut.
        /// </summary>
        private static void BuildPanelGridWash()
        {
            var wash = new Canvas2D(PanelGridSize, PanelGridSize);

            // radial-gradient(circle at 100% 0%, black, transparent 55%) sizes itself to the
            // farthest corner; 440x560 is the register view, the taller of the two.
            float maskRadius = 0.55f * Mathf.Sqrt(Px(440f) * (float)Px(440f) + Px(560f) * (float)Px(560f));

            for (int y = 0; y < PanelGridSize; y++)
            {
                for (int x = 0; x < PanelGridSize; x++)
                {
                    // Texture space runs left-to-right from the panel's right edge inwards.
                    float fromCornerX = PanelGridSize - x - 0.5f;
                    float fromCornerY = y + 0.5f;

                    float mask = 1f - Mathf.Sqrt(fromCornerX * fromCornerX + fromCornerY * fromCornerY) / maskRadius;
                    if (mask <= 0f)
                    {
                        continue;
                    }

                    // background-position: -1px -1px on a 26px grid.
                    bool line = (x + 1) % PanelGridCell == 0 || (y + 1) % PanelGridCell == 0;
                    if (!line)
                    {
                        continue;
                    }

                    float cut = Vector2.Dot(
                        new Vector2(x + 0.5f, y + 0.5f) - new Vector2(PanelGridSize - PanelChamfer, 0f),
                        new Vector2(0.70710678f, -0.70710678f));

                    wash.Blend(x, y, Color.white, Mathf.Clamp01(mask) * Mathf.Clamp01(0.5f - cut));
                }
            }

            WritePng(PanelGridPath, wash.ToTexture(), Vector4.zero, false);
        }

        // -- Button ------------------------------------------------------------------------------

        /// <summary>The primary button's plate: chamfered top-left and bottom-right, no border.</summary>
        private static void BuildButtonPlate()
        {
            int corner = Px(13f);
            int size = corner * 2 + 1;

            var fill = new Canvas2D(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float d = Mathf.Max(-p.x, -p.y);
                    d = Mathf.Max(d, p.x - size);
                    d = Mathf.Max(d, p.y - size);

                    // 10px cut at the top-left, and another at the bottom-right.
                    d = Mathf.Max(d, Vector2.Dot(p - new Vector2(ButtonChamfer, 0f), new Vector2(-0.70710678f, -0.70710678f)));
                    d = Mathf.Max(d, Vector2.Dot(p - new Vector2(size, size - ButtonChamfer), new Vector2(0.70710678f, 0.70710678f)));

                    fill.Blend(x, y, Color.white, Mathf.Clamp01(0.5f - d));
                }
            }

            WritePng(ButtonFillPath, fill.ToTexture(), new Vector4(corner, corner, corner, corner), false);
        }

        /// <summary>
        /// A square outline, 9-sliced, for every <c>border: 1px solid</c> in the reference. Authored
        /// at the card's border width rather than stretched from one texel, so a fractional width
        /// stays a clean antialiased hairline instead of an alternating one- and two-pixel edge.
        /// </summary>
        private static void BuildRectBorder()
        {
            int inset = Mathf.CeilToInt(BorderWidth);
            int size = inset * 2 + 1;
            var border = new Canvas2D(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float d = Mathf.Max(-p.x, -p.y);
                    d = Mathf.Max(d, p.x - size);
                    d = Mathf.Max(d, p.y - size);

                    border.Blend(x, y, Color.white, BandCoverage(d, BorderWidth));
                }
            }

            WritePng(RectBorderPath, border.ToTexture(), new Vector4(inset, inset, inset, inset), false);
        }

        // -- Backdrop ----------------------------------------------------------------------------

        /// <summary>#grid — <c>M 46 0 L 0 0 0 46</c>, a 1px top and left edge, tiled.</summary>
        private static void BuildBackdropGrid()
        {
            var grid = new Canvas2D(BackdropGridCell, BackdropGridCell);

            for (int i = 0; i < BackdropGridCell; i++)
            {
                grid.Blend(i, 0, Color.white, 1f);
                grid.Blend(0, i, Color.white, 1f);
            }

            WritePng(BackdropGridPath, grid.ToTexture(), Vector4.zero, true);
        }

        /// <summary>
        /// #traces — the four wire runs and six vias, at their two reference colours. Tinted white
        /// on the Image so both colours survive; the SVG pattern clips at the tile edge, so no path
        /// is wrapped here either.
        /// </summary>
        private static void BuildBackdropTraces()
        {
            var traces = new Canvas2D(TracePeriod, TracePeriod);

            var runs = new List<Vector2[]>
            {
                // M0 40 H70 L90 60 V150 L110 170 H230
                new[] { V(0, 40), V(70, 40), V(90, 60), V(90, 150), V(110, 170), V(230, 170) },
                // M40 0 V70 L60 90 H150 L170 110 V230
                new[] { V(40, 0), V(40, 70), V(60, 90), V(150, 90), V(170, 110), V(170, 230) },
                // M200 0 V50 L180 70 H90
                new[] { V(200, 0), V(200, 50), V(180, 70), V(90, 70) },
                // M0 190 H60 L80 210
                new[] { V(0, 190), V(60, 190), V(80, 210) }
            };

            var vias = new[]
            {
                V(70, 40), V(90, 150), V(150, 90), V(170, 230), V(200, 50), V(90, 70)
            };

            for (int y = 0; y < TracePeriod; y++)
            {
                for (int x = 0; x < TracePeriod; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float best = float.MaxValue;
                    foreach (var run in runs)
                    {
                        best = Mathf.Min(best, PolylineDistance(p, run));
                    }

                    traces.Blend(x, y, TracePathColor, Mathf.Clamp01(TraceStroke * 0.5f + 0.5f - best));

                    float via = float.MaxValue;
                    foreach (var v in vias)
                    {
                        via = Mathf.Min(via, Vector2.Distance(p, v));
                    }

                    traces.Blend(x, y, TraceViaColor, Mathf.Clamp01(TraceViaRadius + 0.5f - via));
                }
            }

            WritePng(BackdropTracesPath, traces.ToTexture(), Vector4.zero, true);
        }

        /// <summary>
        /// One radial falloff, alpha reaching zero at <paramref name="stop"/> of the sprite's
        /// half-size — the <c>transparent 65%</c> / <c>transparent 60%</c> stops on the two
        /// backdrop glows.
        /// </summary>
        private static void BuildGlow(string path, float stop)
        {
            const int size = 128;
            var glow = new Canvas2D(size, size);
            var centre = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) / (size * 0.5f);
                    glow.Blend(x, y, Color.white, Mathf.Clamp01(1f - u / stop));
                }
            }

            WritePng(path, glow.ToTexture(), Vector4.zero, false);
        }

        // -- Icons -------------------------------------------------------------------------------

        /// <summary>The four inline SVGs, traced from their path data at 4x.</summary>
        private static void BuildIcons()
        {
            BuildUserIcon();
            BuildLockIcon();
            BuildMailIcon();
            BuildBoltIcon();
        }

        /// <summary>&lt;circle cx=12 cy=8 r=4/&gt; and &lt;path d="M4 21c0-4.4 3.6-7 8-7s8 2.6 8 7"/&gt;</summary>
        private static void BuildUserIcon()
        {
            var head = RingPoints(V(12, 8), 4f, 0f, 360f);
            var shoulders = new List<Vector2>();
            AppendCubic(shoulders, V(4, 21), V(4, 16.6f), V(7.6f, 14), V(12, 14));
            AppendCubic(shoulders, V(12, 14), V(16.4f, 14), V(20, 16.6f), V(20, 21));

            StrokeIcon(IconUserPath, new List<Vector2[]> { head.ToArray(), shoulders.ToArray() });
        }

        /// <summary>&lt;rect x=5 y=11 w=14 h=9 rx=1.5/&gt; and &lt;path d="M8 11V7a4 4 0 0 1 8 0v4"/&gt;</summary>
        private static void BuildLockIcon()
        {
            var body = RoundRectPoints(5f, 11f, 14f, 9f, 1.5f);

            var shackle = new List<Vector2> { V(8, 11), V(8, 7) };
            shackle.AddRange(RingPoints(V(12, 7), 4f, 180f, 360f));
            shackle.Add(V(16, 11));

            StrokeIcon(IconLockPath, new List<Vector2[]> { body, shackle.ToArray() });
        }

        /// <summary>&lt;rect x=3 y=5 w=18 h=14 rx=1.5/&gt; and &lt;path d="m3 6 9 7 9-7"/&gt;</summary>
        private static void BuildMailIcon()
        {
            var body = RoundRectPoints(3f, 5f, 18f, 14f, 1.5f);
            var flap = new[] { V(3, 6), V(12, 13), V(21, 6) };

            StrokeIcon(IconMailPath, new List<Vector2[]> { body, flap });
        }

        /// <summary>&lt;path d="M13 2 3 14h7l-1 8 11-14h-7z"/&gt;, filled rather than stroked.</summary>
        private static void BuildBoltIcon()
        {
            var bolt = new[] { V(13, 2), V(3, 14), V(10, 14), V(9, 22), V(20, 8), V(13, 8) };
            var canvas = new Canvas2D(IconSize, IconSize);

            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    canvas.Blend(x, y, Color.white, PolygonCoverage(x, y, bolt));
                }
            }

            WritePng(IconBoltPath, canvas.ToTexture(), Vector4.zero, false);
        }

        private static void StrokeIcon(string path, List<Vector2[]> strokes)
        {
            var canvas = new Canvas2D(IconSize, IconSize);
            float half = IconStroke * 0.5f;

            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float best = float.MaxValue;
                    foreach (var stroke in strokes)
                    {
                        best = Mathf.Min(best, PolylineDistance(p, stroke));
                    }

                    canvas.Blend(x, y, Color.white, Mathf.Clamp01(half + 0.5f - best));
                }
            }

            WritePng(path, canvas.ToTexture(), Vector4.zero, false);
        }

        // -- Geometry ----------------------------------------------------------------------------

        /// <summary>A point in the 24-unit icon viewBox, scaled into texture space.</summary>
        private static Vector2 V(float x, float y)
        {
            return new Vector2(x * IconScale, y * IconScale);
        }

        private static void AppendCubic(List<Vector2> into, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            const int steps = 24;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                into.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
        }

        private static List<Vector2> RingPoints(Vector2 centre, float radius, float fromDegrees, float toDegrees)
        {
            var points = new List<Vector2>();
            const int steps = 48;
            float scaled = radius * IconScale;

            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps);

                // SVG y grows downwards, so the sweep is mirrored to match the path data.
                points.Add(centre + new Vector2(Mathf.Cos(a) * scaled, Mathf.Sin(a) * scaled));
            }

            return points;
        }

        private static Vector2[] RoundRectPoints(float x, float y, float w, float h, float radius)
        {
            var points = new List<Vector2>();
            float r = radius;

            points.AddRange(CornerArc(V(x + w - r, y + r), r, 270f, 360f));
            points.AddRange(CornerArc(V(x + w - r, y + h - r), r, 0f, 90f));
            points.AddRange(CornerArc(V(x + r, y + h - r), r, 90f, 180f));
            points.AddRange(CornerArc(V(x + r, y + r), r, 180f, 270f));
            points.Add(points[0]);

            return points.ToArray();
        }

        private static List<Vector2> CornerArc(Vector2 centre, float radius, float fromDegrees, float toDegrees)
        {
            return RingPoints(centre, radius, fromDegrees, toDegrees);
        }

        private static float PolylineDistance(Vector2 p, IList<Vector2> points)
        {
            float best = float.MaxValue;

            for (int i = 0; i < points.Count - 1; i++)
            {
                best = Mathf.Min(best, SegmentDistance(p, points[i], points[i + 1]));
            }

            return best;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;

            if (lengthSquared < 1e-6f)
            {
                return Vector2.Distance(p, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Coverage of a filled polygon over one pixel, sampled 4x4.</summary>
        private static float PolygonCoverage(int x, int y, Vector2[] polygon)
        {
            const int samples = 4;
            int inside = 0;

            for (int sy = 0; sy < samples; sy++)
            {
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples);
                    if (Contains(polygon, p))
                    {
                        inside++;
                    }
                }
            }

            return inside / (float)(samples * samples);
        }

        private static bool Contains(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;

            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if (polygon[i].y > p.y != polygon[j].y > p.y &&
                    p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16 & 0xFF), (byte)(rgb >> 8 & 0xFF), (byte)(rgb & 0xFF), 0xFF);
        }

        // -- Helpers -----------------------------------------------------------------------------

        /// <summary>A reference measurement in this screen's pixels.</summary>
        private static int Px(float reference)
        {
            return Mathf.RoundToInt(reference * Scale);
        }

        /// <summary>
        /// Coverage of a band <paramref name="width"/> wide lying inside an edge, given the signed
        /// distance to that edge. A CSS border paints inwards from the boundary, so this is the
        /// shape's own coverage minus the coverage of the same shape shrunk by the border width —
        /// which stays exact for fractional widths, and reaches full opacity in the middle.
        /// </summary>
        private static float BandCoverage(float distance, float width)
        {
            return Mathf.Clamp01(0.5f - distance) - Mathf.Clamp01(0.5f - (distance + width));
        }

        // -- Output ------------------------------------------------------------------------------

        private static void WritePng(string assetPath, Texture2D texture, Vector4 border, bool repeat)
        {
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            // A nine-sliced plate stretches its 1px middle texel across the whole interior, and
            // bilinear filtering would smear the opaque edge texels into it — which reads as a haze
            // inside every panel and input well. These are drawn at 1:1, so point sampling costs
            // nothing and keeps the middle exactly as transparent as it was authored.
            bool sliced = border != Vector4.zero;
            importer.filterMode = sliced ? FilterMode.Point : FilterMode.Bilinear;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// A straight-alpha drawing surface in y-down space, so path data can be copied out of the
        /// reference's SVG without flipping every coordinate by hand.
        /// </summary>
        private sealed class Canvas2D
        {
            private readonly int width;
            private readonly int height;
            private readonly Color[] pixels;

            public Canvas2D(int width, int height)
            {
                this.width = width;
                this.height = height;
                pixels = new Color[width * height];

                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color(1f, 1f, 1f, 0f);
                }
            }

            public void Blend(int x, int y, Color source, float alpha)
            {
                if (alpha <= 0f || x < 0 || y < 0 || x >= width || y >= height)
                {
                    return;
                }

                alpha = Mathf.Clamp01(alpha);
                Color destination = pixels[y * width + x];
                float outAlpha = alpha + destination.a * (1f - alpha);

                if (outAlpha <= 0f)
                {
                    pixels[y * width + x] = new Color(1f, 1f, 1f, 0f);
                    return;
                }

                float r = (source.r * alpha + destination.r * destination.a * (1f - alpha)) / outAlpha;
                float g = (source.g * alpha + destination.g * destination.a * (1f - alpha)) / outAlpha;
                float b = (source.b * alpha + destination.b * destination.a * (1f - alpha)) / outAlpha;

                pixels[y * width + x] = new Color(r, g, b, outAlpha);
            }

            /// <summary>Flips into Unity's bottom-up row order on the way out.</summary>
            public Texture2D ToTexture()
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var flipped = new Color[pixels.Length];

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        flipped[(height - 1 - y) * width + x] = pixels[y * width + x];
                    }
                }

                texture.SetPixels(flipped);
                texture.Apply();
                return texture;
            }
        }
    }
}
