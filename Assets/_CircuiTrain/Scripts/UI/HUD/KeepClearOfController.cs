using UnityEngine;

namespace CircuiTrain.UI.HUD
{
    /// <summary>
    /// Keeps a bottom panel (the mission's dialogue box) clear of the controller drawing in the bottom
    /// left: while the drawing is shown there, the panel's left edge moves right past it.
    /// </summary>
    public sealed class KeepClearOfController : MonoBehaviour
    {
        RectTransform rect;

        void LateUpdate()
        {
            if (rect == null) rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            if (parent == null) return;
            float edge = rect.anchorMin.x * parent.rect.width;
            float shift = Mathf.Max(0, ControllerOverlay.LeftReserve - edge);
            // Only the left edge moves; the right edge stays on its anchor, as the panel's own layout sets it.
            if (Mathf.Abs(rect.offsetMin.x - shift) > .5f) rect.offsetMin = new Vector2(shift, rect.offsetMin.y);
            if (Mathf.Abs(rect.offsetMax.x) > .5f) rect.offsetMax = new Vector2(0, rect.offsetMax.y);
        }
    }
}
