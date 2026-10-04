using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// A lightweight "ghost demonstration": while the LEARN beat plays, the tool lifts off the
    /// board toward the viewer and mimes a characteristic motion, so the player is *shown* how the
    /// tool is used rather than only told. Whole-object motion (models aren't rigged yet); upgrade
    /// to real animation later. Put this on the tool MODEL (the child inside a Slot). Play() during
    /// LEARN, Stop() before DO returns it to rest so it can be clicked cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    public class GhostDemo : MonoBehaviour
    {
        public enum MotionType { DriveScrew, Probe, GripTwist, Strip, Bob }

        [SerializeField] private MotionType motion = MotionType.Bob;
        [SerializeField] private float speed = 3f;
        [SerializeField] private float amplitude = 0.035f;

        private Vector3 restPos;
        private Quaternion restRot;
        private bool captured;
        private bool playing;
        private bool worldUpPresentation;
        private float phase;

        public void SetMotion(MotionType m) { motion = m; }
        public void UseWorldUpPresentation() { worldUpPresentation = true; }
        public bool Playing { get { return playing; } }

        private void Awake() { Capture(); }

        private void Capture()
        {
            restPos = transform.localPosition;
            restRot = transform.localRotation;
            captured = true;
        }

        public void Play()
        {
            if (!captured) Capture();
            phase = 0f;
            playing = true;
        }

        public void Stop()
        {
            playing = false;
            Restore();
        }

        private void Restore()
        {
            if (!captured) return;
            transform.localPosition = restPos;
            transform.localRotation = restRot;
        }

        private void OnDisable() { playing = false; Restore(); }

        private void Update()
        {
            if (!playing) return;
            phase += Time.deltaTime * speed;
            float s = Mathf.Sin(phase);          // -1..1
            float fwd = Mathf.Max(0f, s);         // 0..1 (one-directional)

            if (worldUpPresentation)
            {
                // Bench models can be rotated/scaled differently from the original upright board.
                // Lift in world metres so the demonstration stays above the physical tabletop.
                Vector3 liftWorld = Vector3.up * (0.055f + 0.012f * s);
                transform.localPosition = restPos + (transform.parent != null ? transform.parent.InverseTransformVector(liftWorld) : liftWorld);
                transform.localRotation = restRot;
                return;
            }

            // "present": lift off the board toward the viewer (local +Z faces the camera here)
            Vector3 lift = Vector3.forward * (amplitude * 1.6f);
            Vector3 p = restPos + lift;
            Quaternion r = restRot;

            switch (motion)
            {
                case MotionType.DriveScrew:
                    // turn like driving a screw + a small seat-in / back-out along Z
                    r = restRot * Quaternion.Euler(0f, 0f, phase * 160f);
                    p += Vector3.forward * (fwd * amplitude);
                    break;
                case MotionType.Probe:
                    // repeated forward jab, as if touching a terminal
                    p = restPos + Vector3.forward * (fwd * amplitude * 3f);
                    break;
                case MotionType.GripTwist:
                    // grip-and-twist wobble
                    r = restRot * Quaternion.Euler(0f, s * 22f, 0f);
                    break;
                case MotionType.Strip:
                    // pull along the wire (slide up/down)
                    p += Vector3.up * (s * amplitude * 2f);
                    break;
                default: // Bob
                    p += Vector3.up * (fwd * amplitude);
                    break;
            }

            transform.localPosition = p;
            transform.localRotation = r;
        }
    }
}
