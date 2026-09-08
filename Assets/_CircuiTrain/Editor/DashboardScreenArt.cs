using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Generates the plates the Main Menu (Dashboard) reference design needs but uGUI cannot draw
    /// on its own: the four <c>clip-path</c> chamfers in
    /// <c>main_menu_reference.html</c> (panel, stat pill, gear button, CTA button), their 1px
    /// hairline borders, the panel's masked grid wash and its diagonal corner tick.
    ///
    /// <para>
    /// Every number here is a value read out of that file — chamfer sizes, grid period, gradient
    /// stops — multiplied by <see cref="Scale"/>. Shapes are drawn white with an alpha coverage
    /// mask so the colour still comes from the <see cref="UnityEngine.UI.Image"/> tint, which keeps
    /// the palette in the builder and lets a <see cref="UnityEngine.UI.Button"/>'s colour block
    /// drive hover and press.
    /// </para>
    ///
    /// <para>
    /// <b>Why this is not <see cref="AccessScreenArt"/>.</b> The Login screen's plates are authored
    /// to <c>login_register_reference.html</c>: a 20px panel chamfer, a 10px button chamfer, and
    /// its own scale. This reference asks for 16px, 12px, 10px and 8px chamfers at a different
    /// scale, so the two sets cannot share sprites. The page-level art they <i>do</i> share — the
    /// backdrop grid, the trace pattern, the two radial glows — is drawn at 1:1 in both files and
    /// is referenced from <see cref="AccessScreenArt"/> rather than generated twice.
    /// </para>
    /// </summary>
    public static class DashboardScreenArt
    {
        public const string Folder = "Assets/_CircuiTrain/Art/UI/Dashboard";

        public const string PanelFillPath = Folder + "/panel_chamfer_fill.png";
        public const string PanelBorderPath = Folder + "/panel_chamfer_border.png";
        public const string PanelCornerAccentPath = Folder + "/panel_corner_accent.png";
        public const string PanelGridPath = Folder + "/panel_grid_wash.png";
        public const string PillFillPath = Folder + "/pill_chamfer_fill.png";
        public const string PillBorderPath = Folder + "/pill_chamfer_border.png";
        public const string GearFillPath = Folder + "/gear_chamfer_fill.png";
        public const string GearBorderPath = Folder + "/gear_chamfer_border.png";
        public const string ButtonFillPath = Folder + "/cta_chamfer_fill.png";
        public const string RectBorderPath = Folder + "/rect_border_1px.png";

        public const string IconCheckPath = Folder + "/icon_check.png";
        public const string IconCheckBoldPath = Folder + "/icon_check_bold.png";
        public const string IconGearPath = Folder + "/icon_gear.png";
        public const string IconPulsePath = Folder + "/icon_pulse.png";
        public const string IconPlayPath = Folder + "/icon_play.png";
        public const string IconBookPath = Folder + "/icon_book.png";
        public const string IconStarPath = Folder + "/icon_star.png";
        public const string IconExitPath = Folder + "/icon_exit.png";
        public const string IconShieldPath = Folder + "/icon_shield.png";
        public const string IconSquarePath = Folder + "/icon_square.png";
        public const string IconChevronPath = Folder + "/icon_chevron.png";
        public const string IconBulletPath = Folder + "/icon_bullet.png";

        /// <summary>The hero panel's single-line circuit diagram, baked in colour.</summary>
        public const string HeroDiagramPath = Folder + "/hero_diagram.png";

        /// <summary>
        /// How much larger than the reference the dashboard is drawn.
        ///
        /// <para>
        /// The design is a 1240px column inside 24px of body padding — 1288px of content laid out
        /// for a browser window, which fills barely two thirds of a 1920x1080 canvas and reads as a
        /// small island in the middle of the screen. The same complaint was raised about the Login
        /// screen at 1:1. Every measurement of the dashboard is therefore the reference's own value
        /// times this, so nothing is re-proportioned by eye: at 1.45 the app is 1798px wide with a
        /// 61px margin either side. The backdrop is not scaled — it fills the same 1920x1080 either
        /// way, exactly as the page does.
        /// </para>
        /// </summary>
        public const float Scale = 1.45f;

        /// <summary>Every <c>border: 1px solid</c> in the reference, at the dashboard's scale.</summary>
        private const float BorderWidth = Scale;

        // -- Reference values ---------------------------------------------------------------------
        // .panel     clip-path: polygon(0 0, calc(100% - 16px) 0, 100% 16px, 100% 100%, 0 100%)
        // .stat-pill clip-path: polygon(0 0, calc(100% - 10px) 0, 100% 10px, 100% 100%, 0 100%)
        // .gearBtn   clip-path: polygon(0 0, calc(100% -  8px) 0, 100%  8px, 100% 100%, 0 100%)
        private static readonly int PanelChamfer = Px(16f);
        private static readonly int PillChamfer = Px(10f);
        private static readonly int GearChamfer = Px(8f);

        // .btn clip-path: polygon(12px 0, 100% 0, 100% calc(100% - 12px), calc(100% - 12px) 100%, 0 100%, 0 12px)
        private static readonly int ButtonChamfer = Px(12f);

        // .panel::before  background-size: 26px 26px; mask-image: radial-gradient(circle at 100% 0%, black, transparent 55%)
        private static readonly int PanelGridCell = Px(26f);

        /// <summary>
        /// A CSS radial gradient with no size keyword reaches its stop at a fraction of the
        /// <i>farthest corner</i>, so the wash's fade depends on the panel it is painted on. One
        /// plate is baked instead of one per panel, sized to the hero — the largest of the five and
        /// the one where the wash is most visible. On the smaller panels the fade runs a little
        /// wider than CSS would give it, which on a 0.5-alpha #1E2740 grid over #141B2E is under a
        /// visible step.
        /// </summary>
        private static readonly float WashMaskRadius =
            0.55f * Mathf.Sqrt(Px(672f) * (float)Px(672f) + Px(420f) * (float)Px(420f));

        /// <summary>
        /// The wash is pinned to a panel's top-right corner at this size rather than stretched, so
        /// the grid keeps its 26px period on all five panels. Past
        /// <see cref="WashMaskRadius"/> the mask is zero, so there is nothing to gain by baking it
        /// larger — it is rounded up to a whole number of cells so the pattern ends on a line.
        /// </summary>
        public static readonly int PanelGridSize = PanelGridCell * Mathf.CeilToInt(WashMaskRadius / PanelGridCell);

        [MenuItem("CircuiTrain/Setup/Generate Dashboard Screen Art", priority = 40)]
        public static void Generate()
        {
            UiBuildKit.EnsureFolder(Folder);

            BuildTopRightPlate(PanelFillPath, PanelBorderPath, PanelChamfer);
            BuildTopRightPlate(PillFillPath, PillBorderPath, PillChamfer);
            BuildTopRightPlate(GearFillPath, GearBorderPath, GearChamfer);
            BuildCornerAccent();
            BuildPanelGridWash();
            BuildButtonPlate();
            BuildRectBorder();
            BuildIcons();
            BuildHeroDiagram();

            AssetDatabase.Refresh();
            Debug.Log($"[DashboardScreenArt] Generated the Main Menu plates into '{Folder}' at {Scale:0.##}x.");
        }

        /// <summary>Generates the plates only if any of them is missing, so the builder can call it freely.</summary>
        public static void EnsureGenerated()
        {
            string[] required =
            {
                PanelFillPath, PanelBorderPath, PanelCornerAccentPath, PanelGridPath,
                PillFillPath, PillBorderPath, GearFillPath, GearBorderPath,
                ButtonFillPath, RectBorderPath,
                IconCheckPath, IconCheckBoldPath, IconGearPath, IconPulsePath, IconPlayPath,
                IconBookPath, IconStarPath, IconExitPath, IconShieldPath, IconSquarePath,
                IconChevronPath, IconBulletPath, HeroDiagramPath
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

        // -- Plates ------------------------------------------------------------------------------

        /// <summary>
        /// A rectangle with its top-right corner cut away, as a fill and a separate 1px outline so
        /// the two can carry the reference's two different colours (<c>--panel</c> and
        /// <c>--border</c>). The corner cells hold the whole chamfer plus the border, so the cut
        /// survives at any size while the straight edges stretch.
        /// </summary>
        private static void BuildTopRightPlate(string fillPath, string borderPath, int chamfer)
        {
            int corner = chamfer + Mathf.CeilToInt(BorderWidth) + 2;
            int size = corner * 2 + 1;

            var fill = new Canvas2D(size, size);
            var border = new Canvas2D(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = TopRightDistance(new Vector2(x + 0.5f, y + 0.5f), size, size, chamfer);

                    fill.Blend(x, y, Color.white, Mathf.Clamp01(0.5f - d));
                    border.Blend(x, y, Color.white, BandCoverage(d, BorderWidth));
                }
            }

            var slice = new Vector4(corner, corner, corner, corner);
            WritePng(fillPath, fill.ToTexture(), slice);
            WritePng(borderPath, border.ToTexture(), slice);
        }

        /// <summary>
        /// Signed distance to the chamfered plate: the intersection of the four edges and the
        /// top-right cut, which is convex, so the largest half-plane distance is the answer.
        /// </summary>
        private static float TopRightDistance(Vector2 p, float w, float h, int chamfer)
        {
            float d = Mathf.Max(-p.x, -p.y);
            d = Mathf.Max(d, p.x - w);
            d = Mathf.Max(d, p.y - h);

            // The cut runs from (w - chamfer, 0) to (w, chamfer), outward normal up and to the right.
            float cut = Vector2.Dot(p - new Vector2(w - chamfer, 0f), new Vector2(0.70710678f, -0.70710678f));
            return Mathf.Max(d, cut);
        }

        /// <summary>
        /// .panel::after — a 16x16 box at the top-right filled with
        /// <c>linear-gradient(135deg, transparent 48%, #B87F0C 50%, transparent 52%)</c>, which
        /// draws a thin diagonal tick, then clipped by the same chamfer as the plate under it.
        /// </summary>
        private static void BuildCornerAccent()
        {
            var accent = new Canvas2D(PanelChamfer, PanelChamfer);

            float gradientLength = PanelChamfer * (Mathf.Abs(Mathf.Sin(Mathf.Deg2Rad * 135f)) + Mathf.Abs(Mathf.Cos(Mathf.Deg2Rad * 135f)));
            var axis = new Vector2(Mathf.Sin(Mathf.Deg2Rad * 135f), Mathf.Cos(Mathf.Deg2Rad * 135f) * -1f);
            var boxCentre = new Vector2(PanelChamfer * 0.5f, PanelChamfer * 0.5f);

            for (int y = 0; y < PanelChamfer; y++)
            {
                for (int x = 0; x < PanelChamfer; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float cut = Vector2.Dot(p, new Vector2(0.70710678f, -0.70710678f));
                    if (cut > 0.5f)
                    {
                        continue;
                    }

                    float t = 0.5f + Vector2.Dot(p - boxCentre, axis) / gradientLength;
                    float band = 1f - Mathf.Abs(t - 0.5f) / 0.02f;
                    accent.Blend(x, y, Color.white, Mathf.Clamp01(band) * Mathf.Clamp01(0.5f - cut));
                }
            }

            WritePng(PanelCornerAccentPath, accent.ToTexture(), Vector4.zero);
        }

        /// <summary>
        /// .panel::before — a 26px grid in --border-soft, faded out by a radial mask centred on the
        /// panel's top-right corner. Pinned to that corner at its authored size rather than
        /// stretched, so the grid keeps its period on every panel; the chamfered triangle is
        /// cleared so the wash cannot spill past the cut.
        /// </summary>
        private static void BuildPanelGridWash()
        {
            var wash = new Canvas2D(PanelGridSize, PanelGridSize);

            for (int y = 0; y < PanelGridSize; y++)
            {
                for (int x = 0; x < PanelGridSize; x++)
                {
                    // Texture space runs left-to-right from the panel's right edge inwards.
                    float fromCornerX = PanelGridSize - x - 0.5f;
                    float fromCornerY = y + 0.5f;

                    float mask = 1f - Mathf.Sqrt(fromCornerX * fromCornerX + fromCornerY * fromCornerY) / WashMaskRadius;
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

            WritePng(PanelGridPath, wash.ToTexture(), Vector4.zero);
        }

        /// <summary>The CTA's plate: chamfered top-left and bottom-right, no border.</summary>
        private static void BuildButtonPlate()
        {
            int corner = ButtonChamfer + 2;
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

                    // A 12px cut at the top-left, and another at the bottom-right.
                    d = Mathf.Max(d, Vector2.Dot(p - new Vector2(ButtonChamfer, 0f), new Vector2(-0.70710678f, -0.70710678f)));
                    d = Mathf.Max(d, Vector2.Dot(p - new Vector2(size, size - ButtonChamfer), new Vector2(0.70710678f, 0.70710678f)));

                    fill.Blend(x, y, Color.white, Mathf.Clamp01(0.5f - d));
                }
            }

            WritePng(ButtonFillPath, fill.ToTexture(), new Vector4(corner, corner, corner, corner));
        }

        /// <summary>
        /// A square outline, 9-sliced, for every un-chamfered <c>border: 1px solid</c> in the
        /// reference — the nav items, the stat boxes, the bar tracks. Authored at the dashboard's
        /// border width rather than stretched from one texel, so a fractional width stays a clean
        /// antialiased hairline instead of an alternating one- and two-pixel edge.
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

            WritePng(RectBorderPath, border.ToTexture(), new Vector4(inset, inset, inset, inset));
        }

        // -- Icons -------------------------------------------------------------------------------

        /// <summary>How many texture pixels one unit of an SVG viewBox becomes.</summary>
        private const int IconScale = 4;

        /// <summary>A 24-unit viewBox at <see cref="IconScale"/>.</summary>
        private const int IconSize = 24 * IconScale;

        /// <summary>
        /// Every inline SVG in the reference except the hero diagram, traced from its own path data.
        ///
        /// <para>
        /// Drawn at 4x the viewBox and left to Unity's bilinear downscale, which is what gives a
        /// 15px glyph clean edges. The reference's stroke widths differ per icon — 1.5 for the
        /// pulse, 1.8 for the nav set, 2 for the check and chevron, 2.4 for a completed drill — so
        /// each is passed its own rather than sharing one.
        /// </para>
        ///
        /// <para>
        /// The few <c>a</c> arcs in this set span about a unit on a radius of 2 to 7. They are
        /// traced as real arcs rather than chords, since the centre and sweep are recoverable from
        /// the endpoints, the radius and the two flags.
        /// </para>
        /// </summary>
        private static void BuildIcons()
        {
            // <path d="M5 13l4 4L19 7"/> — stroke-width 2 in the stat pill, 2.4 on a finished drill.
            var check = new[] { V(5, 13), V(9, 17), V(19, 7) };
            StrokeIcon(IconCheckPath, IconSize, IconSize, 2f, check);
            StrokeIcon(IconCheckBoldPath, IconSize, IconSize, 2.4f, check);

            BuildGearIcon();

            // <svg viewBox="0 0 30 16"><path d="M0 8h6l2-6 3 12 2-8 2 4h15"/></svg>
            StrokeIcon(IconPulsePath, 30 * IconScale, 16 * IconScale, 1.5f,
                new[] { V(0, 8), V(6, 8), V(8, 2), V(11, 14), V(13, 6), V(15, 10), V(30, 10) });

            // <path d="M8 5v14l11-7Z"/> — filled, not stroked.
            FillIcon(IconPlayPath, new[] { V(8, 5), V(8, 19), V(19, 12) });

            BuildBookIcon();

            // <path d="m12 3 2.6 5.3 5.8.8-4.2 4.1 1 5.8-5.2-2.7-5.2 2.7 1-5.8-4.2-4.1 5.8-.8Z"/>
            StrokeIcon(IconStarPath, IconSize, IconSize, 1.8f,
                new[]
                {
                    V(12, 3), V(14.6f, 8.3f), V(20.4f, 9.1f), V(16.2f, 13.2f), V(17.2f, 19f),
                    V(12, 16.3f), V(6.8f, 19f), V(7.8f, 13.2f), V(3.6f, 9.1f), V(9.4f, 8.3f), V(12, 3)
                });

            BuildExitIcon();
            BuildShieldIcon();

            // <rect x="4" y="4" width="16" height="16" rx="2"/>
            StrokeIcon(IconSquarePath, IconSize, IconSize, 1.8f, RoundRect(4f, 4f, 16f, 16f, 2f, IconScale));

            // <path d="m9 6 6 6-6 6"/>
            StrokeIcon(IconChevronPath, IconSize, IconSize, 2f, new[] { V(9, 6), V(15, 12), V(9, 18) });

            // .tagline::before / ::after — the reference's ◦ (U+25E6 WHITE BULLET) in --border.
            // The project's LegacyRuntime.ttf has no glyph at that code point, so the mark is drawn
            // rather than typed; it fills its box so the builder can size it against the tagline.
            StrokeIcon(IconBulletPath, IconSize, IconSize, 2f, Ring(12, 12, 10f));
        }

        /// <summary>
        /// &lt;circle cx="12" cy="12" r="3"/&gt; inside the cog outline
        /// &lt;path d="M19 12a7 7 0 0 0-.1-1.2l2-1.5..."/&gt;, both stroked at 1.8.
        /// </summary>
        private static void BuildGearIcon()
        {
            var cog = new List<Vector2> { V(19, 12) };

            // a7 7 0 0 0 -.1 -1.2 — the shoulder of a tooth, one of six identical cuts.
            cog.AddRange(Arc(V(19, 12), V(18.9f, 10.8f), 7f, false));

            cog.Add(V(20.9f, 9.3f));
            cog.Add(V(18.9f, 5.9f));
            cog.Add(V(16.6f, 6.8f));
            cog.AddRange(Arc(V(16.6f, 6.8f), V(14.6f, 5.6f), 7f, false));

            cog.Add(V(14, 3));
            cog.Add(V(10, 3));
            cog.Add(V(9.4f, 5.6f));
            cog.AddRange(Arc(V(9.4f, 5.6f), V(7.4f, 6.8f), 7f, false));

            cog.Add(V(5.1f, 5.9f));
            cog.Add(V(3.1f, 9.3f));
            cog.Add(V(5.1f, 10.8f));
            cog.AddRange(Arc(V(5.1f, 10.8f), V(5, 12), 7f, false));

            // c0 .4 0 .8 .1 1.2
            AppendCubic(cog, V(5, 12), V(5, 12.4f), V(5, 12.8f), V(5.1f, 13.2f));

            cog.Add(V(3.1f, 14.7f));
            cog.Add(V(5.1f, 18.1f));
            cog.Add(V(7.4f, 17.2f));

            // c.6 .5 1.3 .9 2 1.2
            AppendCubic(cog, V(7.4f, 17.2f), V(8f, 17.7f), V(8.7f, 18.1f), V(9.4f, 18.4f));

            cog.Add(V(10, 21));
            cog.Add(V(14, 21));
            cog.Add(V(14.6f, 18.4f));

            // c.7 -.3 1.4 -.7 2 -1.2
            AppendCubic(cog, V(14.6f, 18.4f), V(15.3f, 18.1f), V(16f, 17.7f), V(16.6f, 17.2f));

            cog.Add(V(18.9f, 18.1f));
            cog.Add(V(20.9f, 14.7f));
            cog.Add(V(18.9f, 13.2f));

            // c.1 -.4 .1 -.8 .1 -1.2, then Z back onto the start.
            AppendCubic(cog, V(18.9f, 13.2f), V(19f, 12.8f), V(19f, 12.4f), V(19, 12));

            StrokeIcon(IconGearPath, IconSize, IconSize, 1.8f, cog.ToArray(), Ring(12f, 12f, 3f));
        }

        /// <summary>
        /// &lt;path d="M6 4h9a3 3 0 0 1 3 3v13H8a2 2 0 0 1-2-2V4Z"/&gt; with the spine
        /// &lt;path d="M8 4v14"/&gt; — a cover rounded at the top-right and the bottom-left.
        /// </summary>
        private static void BuildBookIcon()
        {
            var cover = new List<Vector2> { V(6, 4), V(15, 4) };
            cover.AddRange(Arc(V(15, 4), V(18, 7), 3f, true));

            cover.Add(V(18, 20));
            cover.Add(V(8, 20));
            cover.AddRange(Arc(V(8, 20), V(6, 18), 2f, true));

            cover.Add(V(6, 4));

            StrokeIcon(IconBookPath, IconSize, IconSize, 1.8f, cover.ToArray(), new[] { V(8, 4), V(8, 18) });
        }

        /// <summary>
        /// The three strokes of &lt;path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/&gt;,
        /// &lt;path d="m16 17 5-5-5-5"/&gt; and &lt;path d="M21 12H9"/&gt;.
        /// </summary>
        private static void BuildExitIcon()
        {
            var frame = new List<Vector2> { V(9, 21), V(5, 21) };
            frame.AddRange(Arc(V(5, 21), V(3, 19), 2f, true));

            frame.Add(V(3, 5));
            frame.AddRange(Arc(V(3, 5), V(5, 3), 2f, true));

            frame.Add(V(9, 3));

            StrokeIcon(IconExitPath, IconSize, IconSize, 1.8f,
                frame.ToArray(),
                new[] { V(16, 17), V(21, 12), V(16, 7) },
                new[] { V(21, 12), V(9, 12) });
        }

        /// <summary>&lt;path d="M12 2 4 7v6c0 5 3.6 8.6 8 9 4.4-.4 8-4 8-9V7l-8-5Z"/&gt;</summary>
        private static void BuildShieldIcon()
        {
            var shield = new List<Vector2> { V(12, 2), V(4, 7), V(4, 13) };

            AppendCubic(shield, V(4, 13), V(4, 18), V(7.6f, 21.6f), V(12, 22));
            AppendCubic(shield, V(12, 22), V(16.4f, 21.6f), V(20, 18), V(20, 13));

            shield.Add(V(20, 7));
            shield.Add(V(12, 2));

            StrokeIcon(IconShieldPath, IconSize, IconSize, 1.8f, shield.ToArray());
        }

        /// <summary>Traces one or more polylines at <paramref name="strokeWidth"/> viewBox units.</summary>
        private static void StrokeIcon(string path, int width, int height, float strokeWidth, params Vector2[][] strokes)
        {
            var canvas = new Canvas2D(width, height);
            float half = strokeWidth * IconScale * 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);

                    float best = float.MaxValue;
                    foreach (Vector2[] stroke in strokes)
                    {
                        best = Mathf.Min(best, PolylineDistance(p, stroke));
                    }

                    canvas.Blend(x, y, Color.white, Mathf.Clamp01(half + 0.5f - best));
                }
            }

            WritePng(path, canvas.ToTexture(), Vector4.zero);
        }

        /// <summary>Fills a closed polygon, for the icons the reference draws with <c>fill</c>.</summary>
        private static void FillIcon(string path, Vector2[] polygon)
        {
            var canvas = new Canvas2D(IconSize, IconSize);

            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    canvas.Blend(x, y, Color.white, PolygonCoverage(x, y, polygon));
                }
            }

            WritePng(path, canvas.ToTexture(), Vector4.zero);
        }

        // -- Hero diagram ------------------------------------------------------------------------

        /// <summary>How many texture pixels one unit of the hero diagram's viewBox becomes.</summary>
        private const int HeroScale = 4;

        /// <summary>The <c>.hero-graphic</c> svg's own <c>viewBox="0 0 460 130"</c>, at that scale.</summary>
        private const int HeroWidth = 460 * HeroScale;

        private const int HeroHeight = 130 * HeroScale;

        // The diagram's colours, as its own markup gives them.
        //
        // Unlike every other plate in this file, this one is baked in colour rather than as a white
        // coverage mask. It is a six-colour illustration, not a glyph, and no single Image tint
        // could carry it. The reference writes these as literal hexes inline rather than as var()
        // references, so baking them keeps exactly the promise its markup makes.
        private static readonly Color HeroInk = Hex(0x2A3550);        // --border, the de-energised runs
        private static readonly Color HeroWell = Hex(0x0E1424);       // --input-bg, inside terminals and boxes
        private static readonly Color HeroPanel = Hex(0x141B2E);      // --panel, inside the breaker
        private static readonly Color HeroAccent = Hex(0xF2A900);     // --accent, the breaker and the lamp
        private static readonly Color HeroAccentInk = Hex(0x241800);  // --accent-ink, inside the lamp
        private static readonly Color HeroLive = Hex(0x4CAF50);       // --success, the load end of the run

        /// <summary>
        /// .hero-graphic — the single-line diagram in the middle of the hero panel: a supply
        /// terminal, a tee up and down to two junction boxes, an amber breaker, a lamp, and a green
        /// load terminal.
        ///
        /// <para>
        /// Traced from the reference's own path data, shape for shape and in its paint order, so
        /// the fills sit under the strokes exactly as the browser draws them.
        /// </para>
        /// </summary>
        private static void BuildHeroDiagram()
        {
            var canvas = new Canvas2D(HeroWidth, HeroHeight);

            // <g stroke="#2A3550" stroke-width="2"> — the supply run, the tee to the two junction
            // boxes, and the two runs either side of the lamp.
            HeroStroke(canvas, HeroInk, 2f, HP(20, 65), HP(100, 65));
            HeroStroke(canvas, HeroInk, 2f, HP(100, 65), HP(140, 65), HP(160, 45), HP(160, 25));
            HeroStroke(canvas, HeroInk, 2f, HP(100, 65), HP(140, 65), HP(160, 85), HP(160, 105));
            HeroStroke(canvas, HeroInk, 2f, HP(220, 65), HP(300, 65));
            HeroStroke(canvas, HeroInk, 2f, HP(340, 65), HP(440, 65));

            // <circle cx="20" cy="65" r="7" fill="#0E1424" stroke="#2A3550" stroke-width="2"/>
            HeroCircle(canvas, HP(20, 65), 7f, HeroWell, HeroInk, 2f);

            // The two <rect ... rx="2"/> junction boxes on the ends of the tee.
            HeroRect(canvas, 150f, 15f, 20f, 20f, 2f, HeroWell, HeroInk, 2f);
            HeroRect(canvas, 150f, 95f, 20f, 20f, 2f, HeroWell, HeroInk, 2f);

            // <rect x="180" y="50" width="40" height="30" rx="3" fill="#141B2E" stroke="#F2A900"/>
            HeroRect(canvas, 180f, 50f, 40f, 30f, 3f, HeroPanel, HeroAccent, 2f);

            // <path d="M204 56 l-8 10h6l-3 8 10-11h-7z" fill="#F2A900"/> — the bolt on the breaker.
            HeroFill(canvas, HeroAccent,
                HP(204, 56), HP(196, 66), HP(202, 66), HP(199, 74), HP(209, 63), HP(202, 63));

            // The lamp: an --accent-ink disc inside an --accent ring, the four round-capped rays of
            // <path d="M340 55v6M340 69v6M330 65h6M344 65h6"/>, then the filled element.
            HeroCircle(canvas, HP(340, 65), 18f, HeroAccentInk, HeroAccent, 2f);
            HeroStroke(canvas, HeroAccent, 2f, HP(340, 55), HP(340, 61));
            HeroStroke(canvas, HeroAccent, 2f, HP(340, 69), HP(340, 75));
            HeroStroke(canvas, HeroAccent, 2f, HP(330, 65), HP(336, 65));
            HeroStroke(canvas, HeroAccent, 2f, HP(344, 65), HP(350, 65));
            HeroDisc(canvas, HP(340, 65), 5f, HeroAccent);

            // <circle cx="440" cy="65" r="7" fill="#0E1424" stroke="#4CAF50" stroke-width="2"/>
            HeroCircle(canvas, HP(440, 65), 7f, HeroWell, HeroLive, 2f);

            WritePng(HeroDiagramPath, canvas.ToTexture(), Vector4.zero);
        }

        /// <summary>A point in the hero diagram's viewBox, in texture space.</summary>
        private static Vector2 HP(float x, float y)
        {
            return new Vector2(x * HeroScale, y * HeroScale);
        }

        /// <summary>
        /// One stroked path of the diagram. The distance field gives round caps and joins, which is
        /// what <c>stroke-linecap="round"</c> asks for on the lamp's rays; on the runs every end is
        /// either buried under a terminal or a unit of overhang in open space.
        /// </summary>
        private static void HeroStroke(Canvas2D canvas, Color color, float strokeWidth, params Vector2[] points)
        {
            float half = strokeWidth * HeroScale * 0.5f;
            RectInt bounds = HeroBounds(points, half + 1f);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    canvas.Blend(x, y, color, Mathf.Clamp01(half + 0.5f - PolylineDistance(p, points)));
                }
            }
        }

        /// <summary>A closed <c>fill</c> path, sampled for coverage like the filled icons are.</summary>
        private static void HeroFill(Canvas2D canvas, Color color, params Vector2[] polygon)
        {
            RectInt bounds = HeroBounds(polygon, 1f);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    canvas.Blend(x, y, color, PolygonCoverage(x, y, polygon));
                }
            }
        }

        /// <summary>A filled disc, for the lamp's element and the fill under each terminal.</summary>
        private static void HeroDisc(Canvas2D canvas, Vector2 centre, float radius, Color color)
        {
            float r = radius * HeroScale;
            RectInt bounds = HeroBounds(new[] { centre }, r + 1f);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) - r;
                    canvas.Blend(x, y, color, Mathf.Clamp01(0.5f - d));
                }
            }
        }

        /// <summary>
        /// A &lt;circle&gt; carrying both a <c>fill</c> and a <c>stroke</c>. SVG centres a stroke on
        /// its path, so the outline straddles the radius the fill runs up to — the fill goes down
        /// first and the ring over it, which is the order the browser paints them in.
        /// </summary>
        private static void HeroCircle(Canvas2D canvas, Vector2 centre, float radius,
            Color fill, Color stroke, float strokeWidth)
        {
            HeroDisc(canvas, centre, radius, fill);

            float r = radius * HeroScale;
            float half = strokeWidth * HeroScale * 0.5f;
            RectInt bounds = HeroBounds(new[] { centre }, r + half + 1f);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) - r) - half;
                    canvas.Blend(x, y, stroke, Mathf.Clamp01(0.5f - d));
                }
            }
        }

        /// <summary>An <c>rx</c>-rounded &lt;rect&gt; with a fill and a stroke, in viewBox units.</summary>
        private static void HeroRect(Canvas2D canvas, float x, float y, float w, float h, float r,
            Color fill, Color stroke, float strokeWidth)
        {
            Vector2[] outline = RoundRect(x, y, w, h, r, HeroScale);

            // RoundRect closes itself for stroking; the coverage test wraps on its own, so the
            // repeated first point is dropped for the fill.
            var polygon = new Vector2[outline.Length - 1];
            System.Array.Copy(outline, polygon, polygon.Length);

            HeroFill(canvas, fill, polygon);
            HeroStroke(canvas, stroke, strokeWidth, outline);
        }

        /// <summary>
        /// The pixels a shape can reach, clamped to the canvas, so each of the fifteen shapes scans
        /// its own corner of a 1840x520 surface rather than all of it.
        /// </summary>
        private static RectInt HeroBounds(Vector2[] points, float pad)
        {
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            foreach (Vector2 p in points)
            {
                minX = Mathf.Min(minX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x);
                maxY = Mathf.Max(maxY, p.y);
            }

            int x0 = Mathf.Clamp(Mathf.FloorToInt(minX - pad), 0, HeroWidth);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(minY - pad), 0, HeroHeight);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX + pad), 0, HeroWidth);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(maxY + pad), 0, HeroHeight);

            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        // -- Geometry ----------------------------------------------------------------------------

        /// <summary>A point in an SVG viewBox, in texture space.</summary>
        private static Vector2 V(float x, float y)
        {
            return new Vector2(x * IconScale, y * IconScale);
        }

        /// <summary>
        /// An SVG elliptical arc, given as the path data gives it: two endpoints, a radius and the
        /// sweep flag. Both circles of that radius through both points are candidates; with the
        /// large-arc flag clear the answer is the minor arc, so the centre is the one that puts the
        /// sweep on the side the flag asks for.
        /// </summary>
        private static Vector2[] Arc(Vector2 from, Vector2 to, float radius, bool sweep)
        {
            float scaled = radius * IconScale;
            Vector2 mid = (from + to) * 0.5f;
            Vector2 span = to - from;
            float half = span.magnitude * 0.5f;

            // A perpendicular offset from the chord's midpoint reaches either candidate centre.
            float offset = Mathf.Sqrt(Mathf.Max(0f, scaled * scaled - half * half));
            Vector2 normal = new Vector2(-span.y, span.x).normalized;

            // sweep-flag 1 draws in the direction of increasing angle, which in SVG's y-down space
            // is clockwise on screen and puts the centre on the (-dy, dx) side of the chord.
            Vector2 centre = sweep ? mid + normal * offset : mid - normal * offset;

            float fromAngle = Mathf.Atan2(from.y - centre.y, from.x - centre.x);
            float toAngle = Mathf.Atan2(to.y - centre.y, to.x - centre.x);

            // Take the minor arc: large-arc-flag is 0 on every arc in this icon set.
            float delta = Mathf.DeltaAngle(fromAngle * Mathf.Rad2Deg, toAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;

            const int steps = 16;
            var points = new Vector2[steps];

            for (int i = 1; i <= steps; i++)
            {
                float a = fromAngle + delta * (i / (float)steps);
                points[i - 1] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * scaled;
            }

            return points;
        }

        /// <summary>A full circle about a viewBox centre, for the gear's hub.</summary>
        private static Vector2[] Ring(float cx, float cy, float radius)
        {
            const int steps = 48;
            var points = new Vector2[steps + 1];

            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * (360f * i / steps);
                points[i] = V(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius);
            }

            return points;
        }

        /// <summary>
        /// An <c>rx</c>-rounded &lt;rect&gt;, closed back onto its first point. Takes the scale it
        /// is drawn at rather than assuming the icon set's, so the hero diagram's boxes come off
        /// the same corner arithmetic as the icons'.
        /// </summary>
        private static Vector2[] RoundRect(float x, float y, float w, float h, float r, int scale)
        {
            var points = new List<Vector2>();

            points.AddRange(Quarter(x + w - r, y + r, r, 270f, scale));
            points.AddRange(Quarter(x + w - r, y + h - r, r, 0f, scale));
            points.AddRange(Quarter(x + r, y + h - r, r, 90f, scale));
            points.AddRange(Quarter(x + r, y + r, r, 180f, scale));
            points.Add(points[0]);

            return points.ToArray();
        }

        private static Vector2[] Quarter(float cx, float cy, float radius, float fromDegrees, int scale)
        {
            const int steps = 8;
            var points = new Vector2[steps + 1];

            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * (fromDegrees + 90f * i / steps);
                points[i] = new Vector2(
                    (cx + Mathf.Cos(a) * radius) * scale,
                    (cy + Mathf.Sin(a) * radius) * scale);
            }

            return points;
        }

        private static void AppendCubic(List<Vector2> into, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            const int steps = 20;

            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                into.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
        }

        private static float PolylineDistance(Vector2 p, Vector2[] points)
        {
            float best = float.MaxValue;

            for (int i = 0; i < points.Length - 1; i++)
            {
                best = Mathf.Min(best, SegmentDistance(p, points[i], points[i + 1]));
            }

            return best;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;

            if (lengthSquared <= Mathf.Epsilon)
            {
                return Vector2.Distance(p, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Coverage of one pixel by a polygon, sampled on a 4x4 grid inside it.</summary>
        private static float PolygonCoverage(int x, int y, Vector2[] polygon)
        {
            const int samples = 4;
            int hits = 0;

            for (int sy = 0; sy < samples; sy++)
            {
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples);
                    if (Contains(p, polygon))
                    {
                        hits++;
                    }
                }
            }

            return hits / (float)(samples * samples);
        }

        private static bool Contains(Vector2 p, Vector2[] polygon)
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

        // -- Helpers -----------------------------------------------------------------------------

        /// <summary>One of the reference's literal hex colours.</summary>
        private static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16 & 0xFF), (byte)(rgb >> 8 & 0xFF), (byte)(rgb & 0xFF), 0xFF);
        }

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

        private static void WritePng(string assetPath, Texture2D texture, Vector4 border)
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
            // inside every panel. These are drawn at 1:1, so point sampling costs nothing and keeps
            // the middle exactly as transparent as it was authored.
            bool sliced = border != Vector4.zero;
            importer.filterMode = sliced ? FilterMode.Point : FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// A straight-alpha drawing surface in y-down space, so path data can be copied out of the
        /// reference's CSS and SVG without flipping every coordinate by hand.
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
