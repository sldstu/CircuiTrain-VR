using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CircuiTrain.Tutorial;

namespace CircuiTrain.UI.HUD
{
    /// <summary>
    /// The learner's utility belt, drawn as a hotbar along the bottom of the screen. This is the
    /// first place they see the inventory: the kit a real electrician carries, one slot per tool,
    /// number keys 1-5 to grab. The slot they are holding lights amber.
    ///
    /// When a <see cref="CircuiTrain.Tutorial.ToolBelt"/> is in the scene, the strip is built from
    /// that belt's real slots, so names and the selected slot always match what the player holds.
    /// Standalone (no belt in the scene) it shows a default starter kit. Self-building in the
    /// shared CircuiTrain style (dark panel, amber accents).
    /// </summary>
    public class InventoryBeltHud : MonoBehaviour
    {
        [Serializable]
        public class BeltItem
        {
            public string name = "Tool";
            public bool unlocked = true;
            public Color accent = new Color(0.62f, 0.66f, 0.74f, 1f);
        }

        private static readonly Color Amber = new Color(1f, 0.66f, 0f, 1f);
        private static readonly Color AmberBright = new Color(1f, 0.79f, 0.23f, 1f);
        private static readonly Color Ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        private static readonly Color BeltBg = new Color(0.06f, 0.06f, 0.09f, 0.94f);
        private static readonly Color SlotBg = new Color(0.12f, 0.12f, 0.16f, 1f);
        private static readonly Color SlotSel = new Color(0.20f, 0.16f, 0.05f, 1f);
        private static readonly Color SlotLocked = new Color(0.08f, 0.08f, 0.10f, 1f);
        private static readonly Color Border = new Color(0.24f, 0.26f, 0.32f, 1f);
        private static readonly Color Muted = new Color(0.42f, 0.44f, 0.52f, 1f);

        [SerializeField]
        private List<BeltItem> items = new List<BeltItem>
        {
            new BeltItem { name = "Insulated Screwdriver", unlocked = true,  accent = new Color(1f, 0.66f, 0f) },
            new BeltItem { name = "Voltage Tester",        unlocked = true,  accent = new Color(0.98f, 0.85f, 0.2f) },
            new BeltItem { name = "Lineman's Pliers",      unlocked = true,  accent = new Color(0.36f, 0.72f, 0.95f) },
            new BeltItem { name = "Wire Stripper",         unlocked = true,  accent = new Color(0.55f, 0.82f, 0.42f) },
        };

        private ToolBelt belt;
        private readonly List<Image> slotBgs = new List<Image>();
        private readonly List<Image> borders = new List<Image>();
        private readonly List<Text> names = new List<Text>();
        private int shownSelected = -2;

        private void Start()
        {
            belt = UnityEngine.Object.FindObjectOfType<ToolBelt>();
            if (belt != null) PopulateFromBelt(belt);
            Build();
            Refresh(-1);
        }

        private void Update()
        {
            int sel = belt != null ? belt.SelectedIndex : -1;
            if (sel != shownSelected) Refresh(sel);
        }

        // Rebuild the shown kit from the real belt so labels and the lit slot always line up with
        // the tool the learner actually holds. Every carried tool reads as unlocked.
        private void PopulateFromBelt(ToolBelt b)
        {
            items = new List<BeltItem>();
            for (int i = 0; i < b.Slots.Count; i++)
            {
                var s = b.Slots[i];
                items.Add(new BeltItem
                {
                    name = DisplayName(s.Tool, s.Label),
                    unlocked = true,
                    accent = AccentFor(s.Tool)
                });
            }
        }

        private static string DisplayName(ToolKind tool, string fallback)
        {
            switch (tool)
            {
                case ToolKind.Screwdriver: return "Flat-head Screwdriver";
                case ToolKind.PhillipsScrewdriver: return "Phillips Screwdriver";
                case ToolKind.WireCutter: return "Wire Cutter";
                case ToolKind.Pliers: return "Long-nose Pliers";
                case ToolKind.Multimeter: return "Multimeter";
                default:
                    return string.IsNullOrEmpty(fallback) ? tool.ToString() : fallback;
            }
        }

        private static Color AccentFor(ToolKind tool)
        {
            switch (tool)
            {
                case ToolKind.Screwdriver: return new Color(1f, 0.66f, 0f);
                case ToolKind.PhillipsScrewdriver: return new Color(0.98f, 0.85f, 0.2f);
                case ToolKind.WireCutter: return new Color(0.9f, 0.42f, 0.42f);
                case ToolKind.Pliers: return new Color(0.36f, 0.72f, 0.95f);
                case ToolKind.Multimeter: return new Color(0.55f, 0.82f, 0.42f);
                default: return new Color(0.62f, 0.66f, 0.74f);
            }
        }

        private void Refresh(int selected)
        {
            shownSelected = selected;
            for (int i = 0; i < slotBgs.Count; i++)
            {
                bool unlocked = items[i].unlocked;
                bool isSel = unlocked && i == selected;
                slotBgs[i].color = !unlocked ? SlotLocked : (isSel ? SlotSel : SlotBg);
                borders[i].color = isSel ? Amber : Border;
                if (names[i] != null) names[i].color = !unlocked ? Muted : (isSel ? AmberBright : Ink);
            }
        }

        private void Build()
        {
            var root = new GameObject("InventoryBeltCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400; // above mission HUD, below the pause menu (1000)
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            root.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            const float slotW = 118f, slotH = 118f, gap = 12f, pad = 16f, labelH = 30f;
            int n = items.Count;
            float stripW = pad * 2 + n * slotW + (n - 1) * gap;
            float stripH = pad * 2 + slotH + labelH;

            // belt backing strip, anchored bottom-center
            var strip = MakeImage(root.transform, "BeltStrip", BeltBg);
            var srt = strip.rectTransform;
            srt.anchorMin = new Vector2(0.5f, 0f); srt.anchorMax = new Vector2(0.5f, 0f); srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(0, 20); srt.sizeDelta = new Vector2(stripW, stripH);

            // amber buckle rule along the top edge of the belt
            var rule = MakeImage(strip.transform, "Buckle", Amber);
            var rrt = rule.rectTransform;
            rrt.anchorMin = new Vector2(0.5f, 1f); rrt.anchorMax = new Vector2(0.5f, 1f); rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = new Vector2(0, 0); rrt.sizeDelta = new Vector2(stripW, 4);

            float x0 = -stripW / 2f + pad + slotW / 2f;
            float slotY = labelH / 2f;

            for (int i = 0; i < n; i++)
            {
                float cx = x0 + i * (slotW + gap);

                var border = MakeImage(strip.transform, "Slot" + (i + 1) + "Border", Border);
                var brt = border.rectTransform;
                brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f); brt.pivot = new Vector2(0.5f, 0f);
                brt.anchoredPosition = new Vector2(cx, pad + slotY); brt.sizeDelta = new Vector2(slotW, slotH);

                var fill = MakeImage(border.transform, "Fill", SlotBg);
                var frt = fill.rectTransform;
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = new Vector2(3, 3); frt.offsetMax = new Vector2(-3, -3);

                var key = MakeText(fill.transform, "Key", font, 28, TextAnchor.UpperLeft, Amber);
                key.fontStyle = FontStyle.Bold; key.text = (i + 1).ToString();
                var krt = key.rectTransform;
                krt.anchorMin = new Vector2(0, 1); krt.anchorMax = new Vector2(0, 1); krt.pivot = new Vector2(0, 1);
                krt.anchoredPosition = new Vector2(7, -5); krt.sizeDelta = new Vector2(38, 38);

                var chip = MakeImage(fill.transform, "Accent", items[i].accent);
                var crt = chip.rectTransform;
                crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f); crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(0, 4); crt.sizeDelta = new Vector2(52, 52);
                if (!items[i].unlocked) chip.color = new Color(items[i].accent.r, items[i].accent.g, items[i].accent.b, 0.22f);

                if (!items[i].unlocked)
                {
                    var lockT = MakeText(fill.transform, "Lock", font, 38, TextAnchor.MiddleCenter, Muted);
                    lockT.text = "X";
                    var lrt = lockT.rectTransform;
                    lrt.anchorMin = new Vector2(0.5f, 0.5f); lrt.anchorMax = new Vector2(0.5f, 0.5f); lrt.pivot = new Vector2(0.5f, 0.5f);
                    lrt.anchoredPosition = new Vector2(0, 4); lrt.sizeDelta = new Vector2(56, 56);
                }

                var nm = MakeText(strip.transform, "Name" + (i + 1), font, 18, TextAnchor.UpperCenter, Ink);
                nm.text = items[i].name;
                nm.horizontalOverflow = HorizontalWrapMode.Wrap;
                var nrt = nm.rectTransform;
                nrt.anchorMin = new Vector2(0.5f, 0f); nrt.anchorMax = new Vector2(0.5f, 0f); nrt.pivot = new Vector2(0.5f, 0f);
                nrt.anchoredPosition = new Vector2(cx, pad - 2); nrt.sizeDelta = new Vector2(slotW + 4, labelH);

                slotBgs.Add(fill);
                borders.Add(border);
                names.Add(nm);
            }
        }

        private Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
