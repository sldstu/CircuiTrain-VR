using System.Collections.Generic;
using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Map;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds Mission Select as a flat, layered map on the canvas: the painted map art with the
    /// five location paintings composited over it.
    ///
    /// <para>Layers, each its own object so they can move independently:</para>
    /// <list type="number">
    ///   <item><description>BackgroundLayer — the painted map, stretched to the canvas.</description></item>
    ///   <item><description>LocationLayer — one <see cref="MapLocationNode"/> per location, never baked into the background.</description></item>
    /// </list>
    ///
    /// <para>
    /// Both layers live under MapRoot, which <see cref="MapWorldController"/> scales and offsets to
    /// push in on a location — the flat equivalent of the camera dolly this screen used while the
    /// map was placeholder 3D geometry.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string MapBackgroundPath = "Assets/Art/Backgrounds/MissionMap/map_state_blackout.jpg";
        private const string LocationArtFolder = "Assets/Art/Environments/MissionMap/Locations";
        private const string LocationGlowFolder = "Assets/Art/Environments/MissionMap/Locations/Glow";
        private const string LockIconPath = "Assets/Art/UI/Icons/icon_lock.png";

        /// <summary>Padlock badge size, in canvas pixels.</summary>
        private const float LockIconSize = 64f;

        /// <summary>
        /// Vertical anchor of the padlock inside the node: the node's centre, so the badge sits
        /// over the middle of the building. Expressed as an anchor fraction rather than a pixel
        /// offset so it keeps its place if a node is resized by hand.
        /// </summary>
        private const float LockIconAnchorY = 0.5f;

        /// <summary>Padlock tint — the same near-white as the UI's primary text.</summary>
        private static readonly Color LockIconTint = new Color32(0xE8, 0xE8, 0xEC, 0xFF);

        /// <summary>
        /// Applied on top of every per-location scale below.
        ///
        /// <para>
        /// The location art is authored at 2048px square, and the node images are sized from the
        /// sprite's native size — so an unmodified scale of 1.20 would lay out a 2458px image on a
        /// 1920x1080 canvas, wider than the screen. This factor brings native size down to map
        /// scale while leaving the authored ratios between locations exactly as they are. Set it to
        /// 1 to lay the art out at true native size.
        /// </para>
        /// </summary>
        /// <summary>Hand-placed rank chip offset for this screen, from its top-right anchor.</summary>
        private static readonly Vector2 RankChipLockedPosition = new Vector2(-73f, -888f);

        /// <summary>Hand-placed rank chip size for this screen.</summary>
        private static readonly Vector2 RankChipLockedSize = new Vector2(400f, 104f);

        /// <summary>
        /// The five locations, in route order. Anchors are fractions of the canvas; scale is the
        /// authored size relationship between locations, from the small garage up to the power
        /// plant.
        /// </summary>
        private static readonly (string id, string name, string sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)[] MapBeats =
        {
            ("loc-training-academy",   "Manong Ohmar's House & Garage",   "loc_01_ohmar_garage",
                new Vector2(0.102f, 0.24f), new Vector2(0.102f, 0.24f),
                new Vector2(0f, -87f),               new Vector2(184.9904f, 169.5284f)),

            ("loc-residential-house",  "Residential House & Sari-Sari Store",  "loc_02_residential_house",
                new Vector2(0.286f, 0.462704f), new Vector2(0.286f, 0.462704f),
                new Vector2(-5f, -82f),              new Vector2(191.6778f, 171.8243f)),

            ("loc-school-building",    "School Building",    "loc_03_school_building",
                new Vector2(0.522354f, 0.24f), new Vector2(0.522354f, 0.24f),
                new Vector2(-9f, -295.49f),          new Vector2(812.0448f, 586.5004f)),

            ("loc-industrial-factory", "Industrial Factory", "loc_04_industrial_factory",
                new Vector2(0.677f, 0.585f), new Vector2(0.677f, 0.585f),
                new Vector2(1f, -150f),              new Vector2(303.282f, 297.6721f)),

            ("loc-power-plant",        "Power Plant",        "loc_05_power_plant",
                new Vector2(0.796438f, 0.781259f), new Vector2(0.796438f, 0.781259f),
                new Vector2(-0.185669f, -335.0847f), new Vector2(837.72f, 676.1163f))
        };

        private static UiScreen BuildMissionMapScreen(Transform canvas, UIStyleKit kit)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_MissionSelect");
            var screen = root.AddComponent<MissionMapScreen>();
            var t = root.transform;

            // -- Map layers ----------------------------------------------------------------------
            // Built first so every piece of chrome below draws over the map.
            var mapRoot = BuildMapRoot(t, out MapWorldController controller);
            BuildBackgroundLayer(mapRoot);
            var nodes = BuildLocationNodes(mapRoot);

            UiBuildKit.Configure(controller, so =>
            {
                UiBuildKit.SetRef(so, "mapRoot", mapRoot);
                UiBuildKit.SetObjectList(so, "nodes", nodes);
                UiBuildKit.SetFloat(so, "overviewZoom", 1f);
                UiBuildKit.SetFloat(so, "focusZoom", 1.35f);
                UiBuildKit.SetFloat(so, "zoomSeconds", 0.55f);
            });

            // -- UI chrome over the map ----------------------------------------------------------
            var backButton = UiComponentFactory.SecondaryButton(kit, t, "BackButton", "Back",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40, -40), new Vector2(200, kit.ButtonHeight));

            RectTransform rankChip = BuildRankChip(kit, t, out Text rankLabel, out Text xpLabel,
                out ProgressBarView rankBar);

            // LOCKED LAYOUT: hand-placed for this screen only. BuildRankChip is shared with the
            // main menu, so the override lives here rather than in the shared factory.
            rankChip.anchoredPosition = RankChipLockedPosition;
            rankChip.sizeDelta = RankChipLockedSize;

            UiComponentFactory.Header(kit, t, "MapTitle", "Select Location", kit.SizeH2,
                kit.Amber, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -44), new Vector2(700, 40));

            BuildFocusPanel(kit, t, out GameObject focusPanel, out Text focusName, out Text focusDetail);

            var tooltip = UiComponentFactory.PanelBase(kit, t, "LockedTooltip",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 120), new Vector2(760, 72), UiComponentFactory.AccentTone.Danger);

            var tooltipLabel = UiComponentFactory.Label(kit, tooltip, "LockedTooltipLabel", "Locked", kit.SizeH3,
                kit.TextPrimary, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-32, 0));
            tooltip.gameObject.SetActive(false);

            BuildLocationPopup(kit, t, out GameObject popup, out Text popupTitle,
                out Transform popupList, out Button popupClose);

            var rowPrefab = BuildModuleRowPrefab(kit);

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "mapWorld", controller);
                UiBuildKit.SetRef(so, "focusPanel", focusPanel);
                UiBuildKit.SetRef(so, "focusNameLabel", focusName);
                UiBuildKit.SetRef(so, "focusDetailLabel", focusDetail);
                UiBuildKit.SetRef(so, "backButton", backButton);
                UiBuildKit.SetRef(so, "locationPopup", popup);
                UiBuildKit.SetRef(so, "popupTitleLabel", popupTitle);
                UiBuildKit.SetRef(so, "popupModuleList", popupList);
                UiBuildKit.SetRef(so, "moduleRowPrefab", rowPrefab);
                UiBuildKit.SetRef(so, "popupCloseButton", popupClose);
                UiBuildKit.SetRef(so, "lockedTooltip", tooltip.gameObject);
                UiBuildKit.SetRef(so, "lockedTooltipLabel", tooltipLabel);
                UiBuildKit.SetRef(so, "rankLabel", rankLabel);
                UiBuildKit.SetRef(so, "xpLabel", xpLabel);
                UiBuildKit.SetRef(so, "rankBarView", rankBar);

                WriteLocations(so);
            });

            return screen;
        }

        // -- Map construction ------------------------------------------------------------------------

        /// <summary>
        /// The pan/zoom parent. Both map layers hang off this, so pushing in on a location moves
        /// the background and the locations together.
        /// </summary>
        private static RectTransform BuildMapRoot(Transform parent, out MapWorldController controller)
        {
            var go = new GameObject("MapRoot", typeof(RectTransform), typeof(MapWorldController));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            UiBuildKit.StretchFull(rect);

            controller = go.GetComponent<MapWorldController>();
            return rect;
        }

        /// <summary>
        /// The painted map, filling the canvas behind everything else. Aspect is preserved rather
        /// than stretched, so the art is never distorted to fit a mismatched screen ratio.
        /// </summary>
        private static void BuildBackgroundLayer(Transform parent)
        {
            var background = UiBuildKit.CreateBackgroundSprite(parent, "BackgroundLayer", MapBackgroundPath);

            background.preserveAspect = true;

            // Scenery, not a hit target — leaving this on would swallow clicks aimed past the
            // locations and block the pointer-exit that clears the focus readout.
            background.raycastTarget = false;

            background.rectTransform.SetAsFirstSibling();
        }

        /// <summary>
        /// One node per location, sized from its own artwork and placed at its fraction of the
        /// canvas. Returns them in route order — the controller indexes this list positionally when
        /// the screen seeds location ids, so it must not be resorted to match draw order.
        /// </summary>
        private static List<MapLocationNode> BuildLocationNodes(Transform parent)
        {
            var layerGo = new GameObject("LocationLayer", typeof(RectTransform));
            layerGo.transform.SetParent(parent, false);
            UiBuildKit.StretchFull(layerGo.GetComponent<RectTransform>());

            Transform layer = layerGo.transform;
            var nodes = new List<MapLocationNode>();

            for (int i = 0; i < MapBeats.Length; i++)
            {
                var beat = MapBeats[i];

                // The node itself carries no Image: uGUI draws a parent behind its children, so the
                // glow can only sit behind the art by being an earlier sibling of it. The node is
                // therefore a container, and "the node's main Image" is the Art child.
                var nodeGo = new GameObject($"Node_{i + 1:00}",
                    typeof(RectTransform), typeof(MapLocationNode));
                nodeGo.transform.SetParent(layer, false);

                var rect = nodeGo.GetComponent<RectTransform>();

                // Anchored to its fraction of the canvas, so the location holds its place on the
                // map at any resolution rather than sitting at a fixed pixel offset.
                //
                // The pivot is bottom-centre to match how this art is imported (ConfigureMapSprites
                // aligns these sprites BottomCenter): the anchor marks where the building meets the
                // ground, not the middle of its bounding box. That is what makes the depth sort
                // below read correctly, and it makes the hover swell grow upward from the ground
                // rather than ballooning about the building's middle.
                UiBuildKit.SetRect(rect, beat.anchorMin, beat.anchorMax, new Vector2(0.5f, 0f),
                    beat.anchoredPos, beat.size);

                string spritePath = $"{LocationArtFolder}/{beat.sprite}.png";
                Sprite sprite = UiBuildKit.LoadSprite(spritePath);

                if (sprite == null)
                {
                    Debug.LogWarning($"[MainSceneBuilder] Location art '{spritePath}' is missing — " +
                                     $"'{nodeGo.name}' will be an untextured box.");
                }

                // LOCKED LAYOUT: size comes from the MapBeats table, hand-placed in the Scene view.
                // Do NOT recompute it from the sprite's native size — that is what kept wiping the
                // hand-tuned layout on every rebuild.

                // Drawn first, so it sits behind the art. The glow is a blurred white copy of this
                // same silhouette at the same resolution, so it fills the node's rect exactly: the
                // blur supplies the spread, and no scale or pivot offset is needed to get it.
                string glowPath = $"{LocationGlowFolder}/{beat.sprite}_glow.png";
                UiBuildKit.EnsureSpriteImport(glowPath);
                EnsureFullRectSprite(glowPath);
                Sprite glowSprite = UiBuildKit.LoadSprite(glowPath);

                if (glowSprite == null)
                {
                    Debug.LogWarning($"[MainSceneBuilder] Glow sprite '{glowPath}' is missing — " +
                                     $"'{nodeGo.name}' will have no glow. Regenerate the glow art.");
                }

                var glow = CreateNodeLayer(rect, "Glow", glowSprite);

                // Fully transparent at build time; MapLocationNode drives colour and alpha by state.
                glow.color = new Color(1f, 1f, 1f, 0f);

                var art = CreateNodeLayer(rect, "Art", sprite);

                // The one hit target on the node. The glow is deliberately excluded, so the
                // clickable area stays the building rather than its halo.
                art.raycastTarget = true;

                var lockIcon = BuildLockIcon(rect);

                var view = nodeGo.GetComponent<MapLocationNode>();
                UiBuildKit.Configure(view, so =>
                {
                    UiBuildKit.SetRef(so, "art", art);
                    UiBuildKit.SetRef(so, "glow", glow);
                    UiBuildKit.SetRef(so, "lockIcon", lockIcon);
                });

                nodes.Add(view);
            }

            SortNodesByDepth(nodes);

            return nodes;
        }

        /// <summary>
        /// Forces a sprite to a full-rect mesh. Unity defaults new sprites to a tight mesh, which
        /// trims away the faint outer falloff of a blurred glow — precisely the part doing the work.
        /// </summary>
        private static void EnsureFullRectSprite(string assetPath)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                return;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            if (settings.spriteMeshType == SpriteMeshType.FullRect)
            {
                return;
            }

            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        /// <summary>
        /// One full-bleed layer of a node — the glow or the art. Both use the same sprite and fill
        /// the node's rect, so they stay in register however the node is sized.
        /// </summary>
        private static Image CreateNodeLayer(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiBuildKit.StretchFull(go.GetComponent<RectTransform>());

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            return image;
        }

        /// <summary>
        /// The padlock badge floating over a locked building. Built for every node and switched off
        /// by state, rather than created on demand, so nothing is instantiated at runtime.
        /// </summary>
        private static Image BuildLockIcon(Transform parent)
        {
            var go = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var anchor = new Vector2(0.5f, LockIconAnchorY);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(), anchor, anchor,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LockIconSize, LockIconSize));

            var image = go.GetComponent<Image>();
            image.sprite = UiBuildKit.LoadSprite(LockIconPath);
            image.color = LockIconTint;
            image.preserveAspect = true;
            image.raycastTarget = false;

            if (image.sprite == null)
            {
                Debug.LogWarning($"[MainSceneBuilder] Lock icon '{LockIconPath}' is missing — " +
                                 "locked locations will show an untextured badge.");
            }

            return image;
        }

        /// <summary>
        /// Orders the nodes so locations lower on the map overlap the ones behind them. uGUI paints
        /// later siblings on top, so the highest anchor is placed first and the lowest last.
        /// </summary>
        private static void SortNodesByDepth(List<MapLocationNode> nodes)
        {
            var byDepth = new List<MapLocationNode>(nodes);
            byDepth.Sort((a, b) =>
            {
                float ay = ((RectTransform)a.transform).anchorMin.y;
                float by = ((RectTransform)b.transform).anchorMin.y;
                return by.CompareTo(ay);
            });

            foreach (var node in byDepth)
            {
                node.transform.SetAsLastSibling();
            }
        }

        // -- UI chrome -------------------------------------------------------------------------------

        private static void BuildFocusPanel(UIStyleKit kit, Transform parent,
            out GameObject panelGo, out Text nameLabel, out Text detailLabel)
        {
            // Sized to survive the two longest location display names ("Manong Ohmar's House &
            // Garage", "Residential House & Sari-Sari Store") wrapping to two lines at SizeH2 bold:
            // FocusNameLabel gets a tall-enough box for two wrapped lines instead of one, and
            // FocusDetailLabel is pushed down clear of it, so a wrapped title can never draw over
            // the module-count subtext beneath it.
            var panel = UiComponentFactory.PanelBase(kit, parent, "FocusPanel",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40, 40), new Vector2(620, 150), UiComponentFactory.AccentTone.Amber);

            nameLabel = UiComponentFactory.Label(kit, panel, "FocusNameLabel", "Location", kit.SizeH2,
                kit.TextPrimary, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -18), new Vector2(-40, 76));

            detailLabel = UiComponentFactory.Body(kit, panel, "FocusDetailLabel", "", kit.SizeBody,
                kit.TextMuted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -104), new Vector2(-40, 26));

            panelGo = panel.gameObject;
            panelGo.SetActive(false);
        }

        private static void BuildLocationPopup(UIStyleKit kit, Transform parent,
            out GameObject popup, out Text title, out Transform list, out Button close)
        {
            var backdrop = UiBuildKit.CreateStretchedImage(parent, "LocationPopup", kit.Scrim);
            popup = backdrop.gameObject;

            var panel = UiComponentFactory.PanelBase(kit, backdrop.transform, "PopupPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(880, 420), UiComponentFactory.AccentTone.Amber);

            title = UiComponentFactory.Header(kit, panel, "PopupTitle", "Location", kit.SizeH1,
                kit.Amber, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(kit.PanelPadding, -kit.PanelPadding), new Vector2(600, 50));

            UiComponentFactory.Body(kit, panel, "PopupSubtitle", "Choose a module to train", kit.SizeBody,
                kit.TextMuted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(kit.PanelPadding, -kit.PanelPadding - 50f), new Vector2(600, 26));

            float listTop = kit.PanelPadding + 92f;
            list = UiBuildKit.CreateVerticalList(panel, "PopupModuleList", 10f,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -listTop), new Vector2(-kit.PanelPadding * 2f, 220));

            close = UiComponentFactory.SecondaryButton(kit, panel, "PopupCloseButton", "Close",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-kit.PanelPadding, kit.PanelPadding), new Vector2(200, kit.ButtonHeight));

            popup.SetActive(false);
        }

        /// <summary>
        /// Authors the five locations. Six modules across five beats: the Manong Ohmar's House &
        /// Garage hub holds the two fundamentals, which is what makes the multi-module popup reachable.
        /// </summary>
        private static void WriteLocations(SerializedObject so)
        {
            var locations = so.FindProperty("locations");
            if (locations == null)
            {
                Debug.LogError("[MainSceneBuilder] MissionMapScreen has no 'locations' field.");
                return;
            }

            string[][] missionsPerBeat =
            {
                new[] { "mod-basic-tools", "mod-electrical-symbols" },
                new[] { "mod-wire-termination" },
                new[] { "mod-conduit-installation" },
                new[] { "mod-lighting-circuit" },
                new[] { "mod-protective-devices" }
            };

            locations.arraySize = MapBeats.Length;

            for (int i = 0; i < MapBeats.Length; i++)
            {
                var element = locations.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("LocationId").stringValue = MapBeats[i].id;
                element.FindPropertyRelative("DisplayName").stringValue = MapBeats[i].name;

                var missions = element.FindPropertyRelative("MissionIds");
                missions.arraySize = missionsPerBeat[i].Length;
                for (int m = 0; m < missionsPerBeat[i].Length; m++)
                {
                    missions.GetArrayElementAtIndex(m).stringValue = missionsPerBeat[i][m];
                }
            }
        }
    }
}
