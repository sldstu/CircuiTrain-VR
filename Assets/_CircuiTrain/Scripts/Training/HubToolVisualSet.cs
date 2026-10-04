using System;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Role-checked visual references. Missing artwork keeps the authored illustration;
    /// never substitute a different tool just because its mesh exists.</summary>
    [CreateAssetMenu(menuName="CircuiTrain/Training/Hub Tool Visuals")]
    public sealed class HubToolVisualSet : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string toolId;
            public GameObject prefab;
            public Vector3 displayEuler;
            [Min(.01f)] public float displayScale = 2.5f;
        }
        public Entry[] entries = Array.Empty<Entry>();
        public Entry Find(string id)
        {
            if(entries == null) return null;
            foreach(var entry in entries)
                if(entry != null && entry.toolId == id && entry.prefab != null) return entry;
            return null;
        }
    }
}
