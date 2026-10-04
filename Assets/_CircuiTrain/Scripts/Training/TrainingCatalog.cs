using System;
using UnityEngine;

namespace CircuiTrain.Training
{
    [Serializable] public sealed class TrainingMissionDefinition
    {
        public string id, title, briefing, moduleId, moduleTitle, competency, nextMission;
        public bool implemented;
    }
    [CreateAssetMenu(menuName="CircuiTrain/Training Catalog")]
    public sealed class TrainingCatalog : ScriptableObject
    {
        public string designVersion="GDD-0.8";
        public TrainingMissionDefinition[] missions=Array.Empty<TrainingMissionDefinition>();
        [Tooltip("Hash of a development-only instructor setup code. Not a server credential.")]
        public string instructorSetupCodeHash;
    }
}
