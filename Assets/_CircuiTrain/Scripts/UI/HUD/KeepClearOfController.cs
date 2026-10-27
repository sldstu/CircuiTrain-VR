using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.UI.HUD
{
    /// <summary>
    /// Keeps a bottom panel (the mission's dialogue box) clear of what sits on the left of the screen: the
    /// controller drawing in the bottom left, and any panel registered with <see cref="Avoid"/> (the meter's
    /// close-up) that reaches down to it. While one shows, the panel's left edge moves right past it.
    /// </summary>
    public sealed class KeepClearOfController : MonoBehaviour
    {
        static readonly List<RectTransform> obstacles = new List<RectTransform>();
        readonly Vector3[] corners = new Vector3[4], theirs = new Vector3[4];
        RectTransform rect;

        /// <summary>A panel on the left of the screen the dialogue box must also stay clear of while it shows.</summary>
        public static void Avoid(RectTransform panel) { if (panel != null && !obstacles.Contains(panel)) obstacles.Add(panel); }

        void LateUpdate()
        {
            if (rect == null) rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            if (parent == null) return;
            float edge = rect.anchorMin.x * parent.rect.width;
            float shift = Mathf.Max(0, ControllerOverlay.LeftReserve - edge);

            // Overlay canvases: world corners are screen pixels, so panels on different canvases compare directly.
            rect.GetWorldCorners(corners);
            float top = corners[1].y;
            obstacles.RemoveAll(o => o == null);
            foreach (var obstacle in obstacles)
            {
                if (!obstacle.gameObject.activeInHierarchy) continue;
                obstacle.GetWorldCorners(theirs);
                if (theirs[0].y >= top) continue;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(theirs[2].x, theirs[0].y), null, out var local)) continue;
                shift = Mathf.Max(shift, local.x - parent.rect.xMin + 12 - edge);
            }

            // Only the left edge moves; the right edge stays on its anchor, as the panel's own layout sets it.
            if (Mathf.Abs(rect.offsetMin.x - shift) > .5f) rect.offsetMin = new Vector2(shift, rect.offsetMin.y);
            if (Mathf.Abs(rect.offsetMax.x) > .5f) rect.offsetMax = new Vector2(0, rect.offsetMax.y);
        }
    }
}
