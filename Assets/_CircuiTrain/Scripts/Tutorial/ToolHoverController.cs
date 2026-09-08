using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Raycasts from the cursor each frame and tells whichever tool is under it to show its hover
    /// highlight. One of these on the Main Camera covers every tool under toolsRoot. Works in both
    /// the teaching mission and the boss checkpoint.
    /// </summary>
    public class ToolHoverController : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private Transform toolsRoot;

        private ToolHover current;

        private void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        private void Update()
        {
            if (cam == null || Mouse.current == null) return;
            ToolHover hovered = null;
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 50f))
                hovered = hit.collider.GetComponentInParent<ToolHover>();

            if (hovered != current)
            {
                if (current != null) current.SetHover(false);
                current = hovered;
                if (current != null) current.SetHover(true);
            }
        }

        private void OnDisable()
        {
            if (current != null) { current.SetHover(false); current = null; }
        }
    }
}
