using UnityEngine;

namespace CircuiTrain.UI.Style
{
    /// <summary>
    /// Keeps a big centred panel (a card, the pause menu) inside the screen when the Text size
    /// setting makes it larger than the screen: it is shrunk just enough to fit, and otherwise left
    /// at its own size.
    /// </summary>
    public sealed class FitToCanvas : MonoBehaviour
    {
        /// <summary>Space kept free around the panel, in the canvas's units.</summary>
        public float margin = 16;
        RectTransform rect, area;

        public static FitToCanvas On(RectTransform panel, float margin = 16)
        {
            var fit = panel.GetComponent<FitToCanvas>() ?? panel.gameObject.AddComponent<FitToCanvas>();
            fit.margin = margin;
            return fit;
        }

        void LateUpdate()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (area == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                area = (RectTransform)canvas.rootCanvas.transform;
            }

            var size = rect.rect.size;
            var room = area.rect.size - new Vector2(margin * 2, margin * 2);
            if (size.x <= 0 || size.y <= 0 || room.x <= 0 || room.y <= 0) return;
            float scale = Mathf.Min(1f, room.x / size.x, room.y / size.y);
            if (Mathf.Abs(rect.localScale.x - scale) > .001f) rect.localScale = new Vector3(scale, scale, 1);
        }
    }
}
