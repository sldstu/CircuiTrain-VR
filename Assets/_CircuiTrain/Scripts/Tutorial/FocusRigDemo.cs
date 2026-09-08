using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Prototype driver: SPACE focuses the next <see cref="FocusTarget"/> in order; after the last,
    /// releases back to the overview. Collects all FocusTargets under <see cref="collectFrom"/> when
    /// the explicit list is empty.
    /// </summary>
    [DisallowMultipleComponent]
    public class FocusRigDemo : MonoBehaviour
    {
        [SerializeField] private FocusRig rig;
        [SerializeField] private Transform collectFrom;
        [SerializeField] private List<FocusTarget> targets = new List<FocusTarget>();

        private int index = -1;

        private void Start()
        {
            if (rig == null) rig = FindObjectOfType<FocusRig>();
            if (targets.Count == 0 && collectFrom != null)
                targets.AddRange(collectFrom.GetComponentsInChildren<FocusTarget>());
        }

        private void Update()
        {
            if (rig == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) { Advance(); }
            else if (kb.escapeKey.wasPressedThisFrame) { rig.Release(); index = -1; }
        }

        public void Advance()
        {
            index++;
            if (index >= targets.Count) { rig.Release(); index = -1; return; }
            rig.FocusOn(targets[index]);
        }
    }
}
