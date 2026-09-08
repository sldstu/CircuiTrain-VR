using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Sits on one straight length of a conductor and points back at the run it belongs to, so a
    /// look-at anywhere along a wire can light up the whole thing.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionWireSegment : MonoBehaviour
    {
        [SerializeField] private MissionWire wire;

        /// <summary>The conductor this length is part of.</summary>
        public MissionWire Wire => wire;

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(MissionWire owner)
        {
            wire = owner;
        }
    }
}
