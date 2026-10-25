using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Where the controller is on the board: four thick amber corners frame the part the stick is on,
    /// breathing gently, with a small arrow bobbing above it. Big enough to see on a phone, and not
    /// a glow, so it is never mistaken for Ohmar's guidance glow on the part to work on next.
    /// Beside the corners, a large prompt says what the controller does to that part now: the
    /// button in its PlayStation colour and the action ("✕ Hold · tighten"), and under it what the
    /// stick does ("L Circle clockwise").
    /// </summary>
    public sealed partial class MainBoardStation
    {
        const float MarkerBar = 30, MarkerThick = 7, MarkerPad = 12, MarkerMin = 76, MarkerMax = 560;
        RectTransform marker, markerArrow;
        Transform markerTarget;
        int markerFrame = -10;
        readonly Dictionary<Transform, Renderer[]> markerRenderers = new Dictionary<Transform, Renderer[]>();
        readonly Vector3[] markerCorners = new Vector3[8];

        /// <summary>Ohmar's blue guide glow is on a part now (for checks).</summary>
        public bool GuideShowing => guidance != null && guidance.Visible;
        /// <summary>The part the controller's corners frame now, or null when they are hidden (for checks).</summary>
        public Transform MarkedPart => marker != null && marker.gameObject.activeSelf ? markerTarget : null;

        void BuildMarker()
        {
            marker = Node("Controller target", overlayRoot);
            var amber = new Color(1f, .74f, .1f, 1f);
            var shadow = new Color(0, 0, 0, .55f);
            foreach (var corner in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                // Each corner is an L: a bar along the edge and a bar down the side, over a dark shadow.
                foreach (var (colour, grow) in new[] { (shadow, 3f), (amber, 0f) })
                {
                    Bar(corner, new Vector2(MarkerBar + grow, MarkerThick + grow), colour);
                    Bar(corner, new Vector2(MarkerThick + grow, MarkerBar + grow), colour);
                }
            }

            markerArrow = Node("Arrow", marker);
            markerArrow.anchorMin = markerArrow.anchorMax = new Vector2(.5f, 1);
            markerArrow.sizeDelta = new Vector2(44, 34);
            var arrow = markerArrow.gameObject.AddComponent<Text>();
            arrow.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            arrow.text = "▼"; arrow.fontSize = 30; arrow.alignment = TextAnchor.MiddleCenter; arrow.color = amber; arrow.raycastTarget = false;
            var outline = markerArrow.gameObject.AddComponent<Outline>(); outline.effectColor = shadow; outline.effectDistance = new Vector2(2, -2);
            marker.gameObject.SetActive(false);
        }

        void Bar(Vector2 corner, Vector2 size, Color colour)
        {
            var bar = Node("Corner", marker);
            bar.anchorMin = bar.anchorMax = bar.pivot = corner;
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = size;
            var image = bar.gameObject.AddComponent<Image>(); image.color = colour; image.raycastTarget = false;
        }

        RectTransform prompt, promptSub;
        Image promptKey, promptStick;
        Text promptKeyText, promptMain, promptSubText;

        /// <summary>What the prompt beside the corners says now ("✕ Hold · tighten | L Circle clockwise"), or "" when hidden (for checks).</summary>
        public string ControllerPrompt => prompt != null && prompt.gameObject.activeSelf
            ? promptKeyText.text + " " + promptMain.text + (promptSub.gameObject.activeSelf ? " | L " + promptSubText.text : "") : "";

        void BuildPrompt()
        {
            prompt = Node("Controller prompt", overlayRoot);
            prompt.pivot = new Vector2(0, .5f);
            Panel(prompt, new Color(0, 0, 0, .94f));
            var border = prompt.Find("Border")?.GetComponent<Image>();
            if (border != null) border.color = new Color(1f, .74f, .1f, 1f);
            promptKey = Key(prompt, "Button", 48, out promptKeyText, 30);
            promptMain = Label(prompt, 30); promptMain.color = Color.white; promptMain.alignment = TextAnchor.MiddleLeft;
            promptSub = Node("Stick row", prompt);
            promptStick = Key(promptSub, "Stick", 34, out var stickText, 18);
            stickText.text = "L"; stickText.color = new Color(.85f, .87f, .92f, 1); promptStick.color = new Color(.55f, .58f, .66f, 1);
            promptSubText = Label(promptSub, 22); promptSubText.color = new Color(.85f, .87f, .92f, 1); promptSubText.alignment = TextAnchor.MiddleLeft;
            prompt.gameObject.SetActive(false);
        }

        /// <summary>A round button badge: a ring in the button's colour around its symbol.</summary>
        Image Key(RectTransform parent, string name, float size, out Text symbol, int fontSize)
        {
            var key = Node(name, parent);
            key.anchorMin = key.anchorMax = key.pivot = new Vector2(0, .5f);
            key.sizeDelta = new Vector2(size, size);
            var ring = key.gameObject.AddComponent<Image>(); ring.sprite = ringSprite; ring.raycastTarget = false;
            var inner = Node("Inside", key); inner.sizeDelta = new Vector2(size * .8f, size * .8f);
            var fill = inner.gameObject.AddComponent<Image>(); fill.sprite = discSprite; fill.color = new Color(.05f, .08f, .14f, 1); fill.raycastTarget = false;
            symbol = Label(key, fontSize); symbol.alignment = TextAnchor.MiddleCenter;
            symbol.rectTransform.anchorMin = Vector2.zero; symbol.rectTransform.anchorMax = Vector2.one;
            symbol.rectTransform.offsetMin = symbol.rectTransform.offsetMax = Vector2.zero;
            return ring;
        }

        /// <summary>What the controller does to the marked part now, from the same lines as the controls hint.</summary>
        bool PromptFor(out string main, out string stick)
        {
            main = stick = "";
            if (!Interactive || gesture != Gesture.None) return false;
            string tip;
            if (SelectedTool == (int)BoardTool.Meter)
                tip = HasClamp && MeterMode == MeterMode.Amps ? "✕: clamp this wire" : nextProbeRed ? "✕: red probe here" : "✕: black probe here";
            else if (SelectedTool >= 0)
                tip = HoveredPoint != null ? PadToolTip((BoardTool)SelectedTool, HoveredPoint.Value) : "";
            else
            {
                // No tool in hand: the controls line's ✕ part ("✕: look closely", "✕: zoom in or flip the switch").
                tip = "";
                foreach (var part in PadHint.Split('·')) if (part.Contains("✕")) { tip = part.Trim(); break; }
            }

            if (string.IsNullOrEmpty(tip)) return false;
            if (tip.StartsWith("Hold ✕,"))
            {
                string rest = tip.Substring(7).Trim(), verb = "";
                int to = rest.IndexOf(" to ");
                if (to >= 0) { verb = rest.Substring(to + 4); rest = rest.Substring(0, to); }
                else if (rest.Contains("counter-clockwise")) verb = "loosen";
                else if (rest.Contains("clockwise")) verb = "tighten";
                main = "Hold" + (verb.Length > 0 ? " · " + verb : "");
                stick = rest.Replace("the stick ", "").Replace(" the stick", "").Trim();
            }
            else main = tip.Replace("✕:", "").Replace("✕", "").Trim();
            main = Capital(main); stick = Capital(stick);
            return main.Length > 0;
        }

        static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        void UpdatePrompt()
        {
            if (prompt == null) return;
            string main = "", stick = "";
            bool show = marker != null && marker.gameObject.activeSelf && PromptFor(out main, out stick);
            if (prompt.gameObject.activeSelf != show) prompt.gameObject.SetActive(show);
            if (!show) return;
            var blue = new Color(.49f, .65f, .94f, 1);
            promptKeyText.text = "✕"; promptKey.color = blue; promptKeyText.color = blue;
            promptMain.text = main;
            promptSubText.text = stick;
            bool sub = stick.Length > 0;
            if (promptSub.gameObject.activeSelf != sub) promptSub.gameObject.SetActive(sub);
            // The button badge, the action beside it, and the stick's line under them.
            const float pad = 14, gap = 12, keySize = 48, row = 62, subRow = 42, stickSize = 34;
            float mainWidth = promptMain.preferredWidth, subWidth = sub ? stickSize + gap + promptSubText.preferredWidth : 0;
            float width = pad * 2 + Mathf.Max(keySize + gap + mainWidth, subWidth);
            float height = row + (sub ? subRow : 0);
            prompt.sizeDelta = new Vector2(width, height);
            var key = (RectTransform)promptKey.transform;
            key.anchorMin = key.anchorMax = key.pivot = new Vector2(0, 1); key.anchoredPosition = new Vector2(pad, -(row - keySize) * .5f);
            var mainRect = promptMain.rectTransform;
            mainRect.anchorMin = mainRect.anchorMax = mainRect.pivot = new Vector2(0, 1);
            mainRect.anchoredPosition = new Vector2(pad + keySize + gap, 0); mainRect.sizeDelta = new Vector2(mainWidth + 4, row);
            if (sub)
            {
                promptSub.anchorMin = promptSub.anchorMax = promptSub.pivot = new Vector2(0, 1);
                promptSub.anchoredPosition = new Vector2(pad, -row + 2); promptSub.sizeDelta = new Vector2(subWidth, subRow - 6);
                ((RectTransform)promptStick.transform).anchoredPosition = Vector2.zero;
                var subRect = promptSubText.rectTransform;
                subRect.anchorMin = subRect.anchorMax = subRect.pivot = new Vector2(0, .5f);
                subRect.anchoredPosition = new Vector2(stickSize + gap, 0); subRect.sizeDelta = new Vector2(promptSubText.preferredWidth + 4, subRow - 6);
            }

            // Beside the corners, on whichever side has room: clear of the tools rail on the right.
            var centre = marker.anchoredPosition;
            float half = marker.sizeDelta.x * .5f, edge = overlayRoot.rect.width * .5f - 230;
            bool left = centre.x + half + 16 + width > edge;
            prompt.pivot = new Vector2(left ? 1 : 0, .5f);
            prompt.anchoredPosition = new Vector2(centre.x + (left ? -(half + 16) : half + 16), centre.y);
        }

        /// <summary>The controller is on this part this frame.</summary>
        void MarkPadTarget(Transform target)
        {
            markerTarget = target;
            markerFrame = Time.frameCount;
        }

        void UpdateMarker()
        {
            if (marker == null) return;
            Vector2 min = Vector2.zero, max = Vector2.zero;
            bool show = markerTarget != null && markerFrame >= Time.frameCount - 1 && padMode && !CinematicOwned && !MenuPaused
                && ScreenBounds(markerTarget, out min, out max);
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) { if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false); return; }
            float scale = Mathf.Max(.01f, overlay.scaleFactor);
            float breathe = 4 * Mathf.Sin(Time.unscaledTime * 4.5f);
            var size = (max - min) / scale + Vector2.one * (MarkerPad * 2 + breathe);
            size = new Vector2(Mathf.Clamp(size.x, MarkerMin, MarkerMax), Mathf.Clamp(size.y, MarkerMin, MarkerMax));
            marker.sizeDelta = size;
            Place(marker, (min + max) * .5f, Vector2.zero, false);
            markerArrow.anchoredPosition = new Vector2(0, 22 + 5 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f)));
            UpdatePrompt();
        }

        /// <summary>The part's outline on the screen, from its renderers' bounds.</summary>
        bool ScreenBounds(Transform target, out Vector2 min, out Vector2 max)
        {
            min = max = Vector2.zero;
            if (!markerRenderers.TryGetValue(target, out var renderers) || renderers == null)
                markerRenderers[target] = renderers = target.GetComponentsInChildren<Renderer>(false);
            bool any = false;
            Bounds bounds = default;
            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (!any) { bounds = renderer.bounds; any = true; } else bounds.Encapsulate(renderer.bounds);
            }

            if (!any) bounds = new Bounds(target.position, Vector3.one * .02f);
            var c = bounds.center; var e = bounds.extents;
            int n = 0;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        markerCorners[n++] = c + Vector3.Scale(e, new Vector3(x, y, z));
            min = new Vector2(float.MaxValue, float.MaxValue); max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in markerCorners)
            {
                var screen = view.WorldToScreenPoint(corner);
                if (screen.z <= 0) return false;
                min = Vector2.Min(min, screen); max = Vector2.Max(max, screen);
            }

            return true;
        }
    }
}
