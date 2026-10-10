using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Marks an object the <see cref="FocusRig"/> can lock onto — a tool, a terminal, a symbol —
    /// and describes how the camera should frame it. Drop it on the object; set a label (or it uses
    /// the GameObject name) and how close/where the camera should sit.
    /// </summary>
    [DisallowMultipleComponent]
    public class FocusTarget : MonoBehaviour
    {
        [Tooltip("Name shown in the callout when focused. Falls back to the GameObject name if empty.")]
        [SerializeField] private string label = "";

        [Tooltip("Metres the camera holds from the target when framing it. Ignored if Framing Pose is set.")]
        [SerializeField] private float framingDistance = 1.2f;

        [Tooltip("World offset added to the target position for the look-at point (e.g. aim up into the object).")]
        [SerializeField] private Vector3 lookAtOffset = Vector3.zero;

        [Tooltip("Optional. If set, the camera uses this transform's exact position + rotation, ignoring Framing Distance.")]
        [SerializeField] private Transform framingPose;

        public string Label => string.IsNullOrEmpty(label) ? name : label;
        public bool ShowCallout { get; private set; } = true;

        public void SetCalloutVisible(bool visible) => ShowCallout = visible;

        public void Configure(string title, Transform pose, Vector3 offset, bool showCallout = true)
        {
            label = title; framingPose = pose; lookAtOffset = offset; ShowCallout = showCallout;
        }

        /// <summary>The point the camera looks at.</summary>
        public Vector3 LookPoint => transform.position + lookAtOffset;

        /// <summary>Where the camera should sit + how it should be oriented to frame this target.</summary>
        public void GetFraming(out Vector3 position, out Quaternion rotation)
        {
            if (framingPose != null)
            {
                position = framingPose.position;
                rotation = framingPose.rotation;
                return;
            }

            Vector3 look = LookPoint;
            position = look + transform.forward * framingDistance; // camera sits in front (target's +Z)
            rotation = Quaternion.LookRotation(look - position, Vector3.up);
        }

        private void OnDrawGizmosSelected()
        {
            GetFraming(out var p, out var _);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(LookPoint, 0.05f);
            Gizmos.DrawLine(p, LookPoint);
            Gizmos.DrawWireCube(p, Vector3.one * 0.06f);
        }
    }
}
