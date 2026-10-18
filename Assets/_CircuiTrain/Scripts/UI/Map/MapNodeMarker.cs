using System.Collections.Generic;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CircuiTrain.UI.Map
{
    /// <summary>
    /// What makes a location on the map read as a place to go: an amber halo and a pulsing ring
    /// behind an open location, a numbered pin over the next one to play, and a name plate under
    /// every location with its progress. Locked locations keep a dim plate and a padlock.
    ///
    /// <para>
    /// The halo sits just behind its node and the plate in front of every node, so a large
    /// neighbour's artwork cannot cover a name. Placement follows the painted part of the art
    /// rather than its rectangle, which on some nodes is mostly transparent. Presentation only:
    /// clicks on the plate are passed to the node.
    /// </para>
    /// </summary>
    public sealed class MapNodeMarker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        MapLocationNode node;
        Image art;
        /// <summary>The numbered pin over the next location: big enough to read its number at a glance.</summary>
        const float PinSize = 74f;
        RectTransform back, front, plate, pin, halo, ring, sparksRoot;
        Image plateFill, plateLine, haloImage, ringImage, pinImage, badge;
        Text kicker, title, pinNumber;
        Rect visible = new Rect(.1f, 0f, .8f, .9f);
        bool measured, focused, recommended;
        MapLocationNode.NodeState state = MapLocationNode.NodeState.Locked;
        bool comingSoon;
        float flareAt = -10f;
        readonly List<(RectTransform rect, Image image, Vector2 velocity, float born)> sparks = new List<(RectTransform, Image, Vector2, float)>();

        public static MapNodeMarker Create(MapLocationNode node, Image art)
        {
            var parent = node.transform.parent;
            var go = new GameObject("Marker " + node.name, typeof(RectTransform));
            go.layer = node.gameObject.layer;
            go.transform.SetParent(parent, false);
            var marker = go.AddComponent<MapNodeMarker>();
            marker.Build(node, art);
            return marker;
        }

        public RectTransform Plate => plate;
        /// <summary>The numbered pin and the name plate, in map units: the room a framing keeps above and below the art.</summary>
        public const float PinRoom = PinSize + 30f, PlateRoom = 80f;

        /// <summary>The painted part of the location's art, as a rectangle in <paramref name="space"/>'s local coordinates.</summary>
        public Rect VisibleRectIn(Transform space)
        {
            if (!measured) Measure();
            var corners = new Vector3[4];
            art.rectTransform.GetWorldCorners(corners);
            Vector2 min = space.InverseTransformPoint(corners[0]);
            Vector2 max = space.InverseTransformPoint(corners[2]);
            var size = max - min;
            return new Rect(min + Vector2.Scale(size, visible.min), Vector2.Scale(size, visible.size));
        }

        void Build(MapLocationNode owner, Image artwork)
        {
            node = owner;
            art = artwork;
            var parent = node.transform.parent;
            var self = (RectTransform)transform;
            Fill(self);
            self.SetAsLastSibling();
            front = self;
            back = GameUi.Rect("Halo " + node.name, parent);
            Fill(back);
            back.SetSiblingIndex(node.transform.GetSiblingIndex());
            var skin = GameUi.Skin;
            haloImage = GameUi.Image(back, "Halo", skin.glow, GameUi.WithAlpha(GameUi.Accent, 0f), false);
            haloImage.preserveAspect = false;
            halo = haloImage.rectTransform;
            ringImage = GameUi.Image(back, "Ring", skin.circleRing, GameUi.WithAlpha(GameUi.Accent, 0f), false);
            ringImage.preserveAspect = false;
            ring = ringImage.rectTransform;

            plateFill = GameUi.Pill(front, "Name plate", GameUi.WithAlpha(GameUi.PanelColor, .93f), GameUi.Border);
            plateFill.raycastTarget = true;
            plate = plateFill.rectTransform;
            plate.pivot = new Vector2(.5f, 1f);
            plate.sizeDelta = new Vector2(300, 58);
            plateLine = plate.Find("Border")?.GetComponent<Image>();
            badge = GameUi.Icon(plate, "Status icon", skin.lockClosed, GameUi.TextDim, 22);
            GameUi.Place(badge.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(22, 22));
            kicker = GameUi.Label(plate, "Kicker", "", 13, GameUi.Accent, FontStyle.Bold, TextAnchor.UpperLeft);
            GameUi.Stretch(kicker.rectTransform, 46, 30, 12, 7);
            title = GameUi.Label(plate, "Name", "", 17, GameUi.Text, FontStyle.Bold, TextAnchor.LowerLeft);
            GameUi.Stretch(title.rectTransform, 46, 7, 12, 24);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            kicker.horizontalOverflow = HorizontalWrapMode.Overflow;

            pinImage = GameUi.Image(front, "Pin", skin.mapPin, GameUi.Accent, false);
            pinImage.preserveAspect = true;
            pin = pinImage.rectTransform;
            // The pin's tip is 6% up its square image; its round head is centred 57% up, 66% of its width across.
            pin.pivot = new Vector2(.5f, .06f);
            pin.sizeDelta = new Vector2(PinSize, PinSize);
            pinNumber = GameUi.Label(pin, "Number", "", 34, GameUi.AccentInk, FontStyle.Bold, TextAnchor.MiddleCenter);
            // Centred on the digit's own shape, not the font's line box, so it sits in the middle of the head.
            pinNumber.alignByGeometry = true;
            GameUi.Place(pinNumber.rectTransform, new Vector2(.5f, .57f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(PinSize * .66f, PinSize * .66f));
            sparksRoot = GameUi.Rect("Unlock sparks", front);
            Fill(sparksRoot);
            pin.gameObject.SetActive(false);
        }

        static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(.5f, .5f);
        }

        /// <summary>Updates what the plate says and how strongly the location calls for attention.</summary>
        public void Apply(MapLocationNode.NodeState nodeState, bool isRecommended, int number, string name, string status, bool soon)
        {
            state = nodeState;
            recommended = isRecommended && nodeState != MapLocationNode.NodeState.Locked;
            comingSoon = soon;
            var skin = GameUi.Skin;
            bool locked = state == MapLocationNode.NodeState.Locked;
            bool done = state == MapLocationNode.NodeState.Completed;
            kicker.text = ("LOCATION " + number + (string.IsNullOrEmpty(status) ? "" : " · " + status)).ToUpperInvariant();
            title.text = name ?? "";
            kicker.color = locked ? GameUi.TextFaint : done ? GameUi.SuccessBright : soon ? GameUi.TextDim : GameUi.Accent;
            title.color = locked ? GameUi.TextDim : GameUi.Text;
            badge.sprite = locked ? skin.lockClosed : done ? skin.iconCheck : skin.iconPlay;
            badge.enabled = badge.sprite != null;
            badge.color = locked ? GameUi.TextFaint : done ? GameUi.SuccessBright : GameUi.Accent;
            // Wide enough for the longest line, so a long name stays on one line.
            float width = Mathf.Max(title.preferredWidth, kicker.preferredWidth) + 62f;
            plate.sizeDelta = new Vector2(Mathf.Clamp(width, locked ? 230f : 270f, 480f), locked ? 52 : 60);
            pinNumber.text = number.ToString();
            pin.gameObject.SetActive(recommended && !soon);
            ApplyFocusLook();
        }

        public void SetFocused(bool value)
        {
            focused = value;
            ApplyFocusLook();
        }

        void ApplyFocusLook()
        {
            bool locked = state == MapLocationNode.NodeState.Locked;
            bool done = state == MapLocationNode.NodeState.Completed;
            plateFill.color = focused ? (locked ? GameUi.Hex(0x221430) : GameUi.AccentDim) : GameUi.WithAlpha(GameUi.PanelColor, locked ? .80f : .93f);
            if (plateLine != null)
                plateLine.color = focused ? (locked ? GameUi.Purple : GameUi.AccentHover) : locked ? GameUi.BorderSoft : done ? GameUi.WithAlpha(GameUi.Success, .8f) : comingSoon ? GameUi.Border : GameUi.Accent;
            plate.localScale = Vector3.one * (focused ? 1.08f : 1f);
        }

        /// <summary>A bright flash and a burst of sparks, for the moment a location unlocks.</summary>
        public void Flare()
        {
            flareAt = Time.unscaledTime;
            var skin = GameUi.Skin;
            var centre = VisibleCentre();
            for (int i = 0; i < 26; i++)
            {
                var image = GameUi.Image(sparksRoot, "Spark", skin.circle, i % 3 == 0 ? Color.white : GameUi.AccentHover, false);
                var rect = image.rectTransform;
                rect.sizeDelta = Vector2.one * Random.Range(6f, 13f);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = centre;
                float angle = Random.Range(0f, Mathf.PI * 2f);
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .8f + .45f) * Random.Range(260f, 640f);
                sparks.Add((rect, image, velocity, Time.unscaledTime));
            }
        }

        void LateUpdate()
        {
            if (node == null || art == null) return;
            if (!measured) Measure();
            var parent = (RectTransform)node.transform.parent;
            var corners = new Vector3[4];
            art.rectTransform.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            var size = max - min;
            var low = min + Vector2.Scale(size, visible.min);
            var high = min + Vector2.Scale(size, visible.max);
            var centre = (low + high) * .5f - parent.rect.center;
            var extent = high - low;
            float t = Time.unscaledTime;
            bool locked = state == MapLocationNode.NodeState.Locked;
            bool done = state == MapLocationNode.NodeState.Completed;

            // Halo: strongest on the next location to play, a soft green once cleared.
            float flare = Mathf.Clamp01(1f - (t - flareAt) / 1.4f);
            float pulse = .5f + .5f * Mathf.Sin(t * 3.2f);
            float alpha = locked ? 0f : recommended ? Mathf.Lerp(.38f, .7f, pulse) : done ? .22f : comingSoon ? .16f : .32f;
            alpha = Mathf.Max(alpha, flare * .95f);
            var haloColour = done && flare <= 0f ? GameUi.Success : GameUi.Accent;
            haloImage.color = GameUi.WithAlpha(haloColour, alpha + (focused ? .2f : 0f));
            halo.anchoredPosition = centre;
            halo.sizeDelta = extent * (1.9f + .25f * pulse + flare * 1.2f) + Vector2.one * 60f;

            // Ring: a slow ping from the base of the next location.
            float ping = Mathf.Repeat(t / 1.7f, 1f);
            bool rings = recommended && !comingSoon || flare > 0f;
            ringImage.color = GameUi.WithAlpha(GameUi.AccentHover, rings ? (1f - ping) * .85f : 0f);
            ring.anchoredPosition = new Vector2(centre.x, low.y - parent.rect.center.y + extent.y * .08f);
            float width = Mathf.Max(120f, extent.x) * Mathf.Lerp(.7f, 1.7f, ping);
            ring.sizeDelta = new Vector2(width, width * .38f);

            // The plate hangs under the building, or sits over it when that would leave the screen.
            float under = low.y - parent.rect.center.y - 10f;
            bool above = under - plate.sizeDelta.y < parent.rect.yMin - parent.rect.center.y + 120f;
            float plateTop = above ? high.y - parent.rect.center.y + 14f + plate.sizeDelta.y : under;
            plate.anchoredPosition = new Vector2(centre.x, plateTop);
            float pinBase = above ? plateTop + 10f : high.y - parent.rect.center.y + 8f;
            pin.anchoredPosition = new Vector2(centre.x, pinBase + Mathf.Abs(Mathf.Sin(t * 3.4f)) * 16f);

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i];
                float age = t - spark.born;
                if (age > 1.1f || spark.rect == null)
                {
                    if (spark.rect != null) Destroy(spark.rect.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }

                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                spark.velocity += Vector2.down * 900f * dt;
                spark.rect.anchoredPosition += spark.velocity * dt;
                spark.image.color = GameUi.WithAlpha(spark.image.color, 1f - age / 1.1f);
                sparks[i] = spark;
            }
        }

        Vector2 VisibleCentre()
        {
            var parent = (RectTransform)node.transform.parent;
            var corners = new Vector3[4];
            art.rectTransform.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            var size = max - min;
            return min + Vector2.Scale(size, visible.center) - parent.rect.center;
        }

        /// <summary>Finds the painted part of the art: its alpha bounds, sampled coarsely once.</summary>
        void Measure()
        {
            measured = true;
            var sprite = art.sprite;
            if (sprite == null || sprite.texture == null || !sprite.texture.isReadable) return;
            var texture = sprite.texture;
            var area = sprite.textureRect;
            const int samples = 56;
            float minX = 1, minY = 1, maxX = 0, maxY = 0;
            for (int y = 0; y < samples; y++)
            {
                for (int x = 0; x < samples; x++)
                {
                    float u = (x + .5f) / samples, v = (y + .5f) / samples;
                    var colour = texture.GetPixelBilinear((area.x + u * area.width) / texture.width, (area.y + v * area.height) / texture.height);
                    if (colour.a < .25f) continue;
                    minX = Mathf.Min(minX, u);
                    maxX = Mathf.Max(maxX, u);
                    minY = Mathf.Min(minY, v);
                    maxY = Mathf.Max(maxY, v);
                }
            }

            if (maxX > minX && maxY > minY) visible = Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public void OnPointerEnter(PointerEventData eventData) => node.OnPointerEnter(eventData);

        public void OnPointerExit(PointerEventData eventData) => node.OnPointerExit(eventData);

        public void OnPointerClick(PointerEventData eventData) => node.OnPointerClick(eventData);

        void OnDestroy()
        {
            if (back != null) Destroy(back.gameObject);
        }
    }
}
