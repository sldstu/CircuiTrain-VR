using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Materials for 3D text (<see cref="TextMesh"/>) in the rooms that hide behind walls, covers and
    /// doors like any surface. URP draws the built-in font material over everything, so a sign outside
    /// a window or a breaker's label behind the panel's dead-front would otherwise show through.
    /// </summary>
    public static class WorldText
    {
        static readonly Dictionary<Font,Material> materials=new Dictionary<Font,Material>();
        static Shader shader;
        static bool listening;

        /// <summary>The depth-tested material for <paramref name="font"/>, kept in step with its texture.</summary>
        public static Material For(Font font)
        {
            if(font==null) return null;
            if(materials.TryGetValue(font,out var material) && material!=null) return material;
            if(shader==null) shader=Resources.Load<Shader>("Text/WorldText");
            if(shader==null) return font.material;
            if(!listening) { Font.textureRebuilt+=Rebuilt; listening=true; }
            material=new Material(shader) {name=font.name+" world text",mainTexture=font.material.mainTexture,hideFlags=HideFlags.DontSave};
            materials[font]=material;
            return material;
        }
        /// <summary>A dynamic font's texture grows as new letters are needed; the copies follow it.</summary>
        static void Rebuilt(Font font)
        {
            if(materials.TryGetValue(font,out var material) && material!=null) material.mainTexture=font.material.mainTexture;
        }
        /// <summary>Every sign in the work rooms (the house, the lab, the bay, the power room) gets the depth-tested material.</summary>
        public static void ApplyToRooms()
        {
            foreach(var room in Object.FindObjectsByType<ResidentialHouse>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                foreach(var text in room.GetComponentsInChildren<TextMesh>(true)) {
                    var renderer=text.GetComponent<MeshRenderer>();
                    if(renderer!=null && text.font!=null && renderer.sharedMaterial==text.font.material) renderer.sharedMaterial=For(text.font);
                }
        }
    }
}
