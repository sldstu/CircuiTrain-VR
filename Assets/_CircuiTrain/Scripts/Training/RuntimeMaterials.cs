using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Particle materials made in code for sparks, smoke and crackle. Shader.Find only finds shaders
    /// the build includes, and the phone build leaves out any shader no saved material uses: the
    /// particle shader is kept in the build by the two template materials in
    /// Resources/RuntimeMaterials, and each effect gets its own copy of one.
    /// </summary>
    public static class RuntimeMaterials
    {
        public const string ParticlesUnlit = "Universal Render Pipeline/Particles/Unlit";

        /// <summary>A new particle material: additive (sparks, glows) or alpha blended (smoke, marks).</summary>
        public static Material Particles(string name, bool additive)
        {
            var template = Resources.Load<Material>(additive ? "RuntimeMaterials/ParticlesAdditive" : "RuntimeMaterials/ParticlesAlpha");
            Material material;
            if (template != null) material = new Material(template);
            else
            {
                // Never left without a shader: a missing one would stop the whole mission from opening.
                var shader = Shader.Find(ParticlesUnlit);
                if (shader == null) shader = Shader.Find("Sprites/Default");
                material = new Material(shader);
            }
            material.name = name;
            return material;
        }
    }
}
