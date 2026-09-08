using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Flow
{
    /// <summary>
    /// Put this in any mission scene. Press Esc to return to the Main hub. A mission calls
    /// Complete(passed) when it finishes to return with a result.
    /// </summary>
    public class HubReturn : MonoBehaviour
    {
        [SerializeField] private bool escReturns = true;

        private void Update()
        {
            if (escReturns && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                GameFlow.ReturnToHub(false);
        }

        public void Complete(bool passed)
        {
            GameFlow.ReturnToHub(passed);
        }
    }
}
