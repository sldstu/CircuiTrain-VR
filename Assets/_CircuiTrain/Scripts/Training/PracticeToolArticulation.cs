using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Visible jaw motion only. Lesson completion belongs to the training session.</summary>
    public sealed class PracticeToolArticulation : MonoBehaviour
    {
        [SerializeField] Transform tip;
        [SerializeField] Transform firstArm;
        [SerializeField] Transform secondArm;
        [SerializeField] Quaternion firstOpenRotation = Quaternion.identity;
        [SerializeField] Quaternion secondOpenRotation = Quaternion.identity;
        [SerializeField] float firstClosingAngle;
        [SerializeField] float secondClosingAngle;

        /// <summary>Working contact in world space; forward is the axis through the jaw opening.</summary>
        public Transform Tip => tip;
        public float Grip { get; private set; }

        public void SetGrip(float value)
        {
            Grip = Mathf.Clamp01(value);
            if (firstArm != null)
                firstArm.localRotation = firstOpenRotation * Quaternion.AngleAxis(firstClosingAngle * Grip, Vector3.forward);
            if (secondArm != null)
                secondArm.localRotation = secondOpenRotation * Quaternion.AngleAxis(secondClosingAngle * Grip, Vector3.forward);
        }

        /// <summary>Asset-authoring setup. These references and open poses are serialized in Main.</summary>
        public void Configure(Transform contact, Transform first, Transform second, float firstClose, float secondClose)
        {
            tip = contact;
            firstArm = first;
            secondArm = second;
            firstOpenRotation = first.localRotation;
            secondOpenRotation = second.localRotation;
            firstClosingAngle = firstClose;
            secondClosingAngle = secondClose;
            SetGrip(0);
        }
    }
}
