using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Hover highlight for a tool. Put this on the tool's SLOT (same object as FocusTarget and the
    /// click collider). While the cursor is over the tool, its model gently pops toward the player,
    /// scales up a little, and bobs, so the player can see it is clickable. Yields to GhostDemo so
    /// the two never fight over the model transform.
    /// </summary>
    [DisallowMultipleComponent]
    public class ToolHover : MonoBehaviour
    {
        [SerializeField] private float lift = 0.05f;
        [SerializeField] private float scaleUp = 1.10f;
        [SerializeField] private float bob = 0.012f;
        [SerializeField] private float bobSpeed = 8f;

        private Transform model;
        private GhostDemo ghost;
        private Vector3 restPos;
        private Vector3 restScale;
        private bool captured;
        private bool hover;
        private float t;

        private void Awake() { Capture(); }

        private void Capture()
        {
            if (transform.childCount == 0) return;
            model = transform.GetChild(0);
            ghost = model.GetComponent<GhostDemo>();
            restPos = model.localPosition;
            restScale = model.localScale;
            captured = true;
        }

        public void SetHover(bool h) { hover = h; }

        private void OnDisable()
        {
            hover = false; t = 0f;
            if (captured && model != null) { model.localPosition = restPos; model.localScale = restScale; }
        }

        private void Update()
        {
            if (!captured || model == null) return;
            if (ghost != null && ghost.Playing) return;   // ghost demo owns the transform during LEARN

            float target = hover ? 1f : 0f;
            t = Mathf.MoveTowards(t, target, Time.deltaTime * (hover ? 7f : 9f));
            float bobOff = hover ? Mathf.Sin(Time.time * bobSpeed) * bob : 0f;
            model.localPosition = restPos + (Vector3.forward * lift + Vector3.up * bobOff) * t;
            model.localScale = Vector3.Lerp(restScale, restScale * scaleUp, t);
        }
    }
}
