using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// The sala ceiling light. Off while the circuit is dead, warm and steady once it is energised
    /// and safe — and, if it is energised while something is still wrong, flickering and red-tinted
    /// rather than lighting the room properly. The room genuinely changes, which is the whole point
    /// of doing the job.
    /// </summary>
    [DisallowMultipleComponent]
    public class SalaLamp : MonoBehaviour
    {
        /// <summary>Roughly 2700 K, the warm tungsten of a Filipino sala.</summary>
        private static readonly Color WarmWhite = new Color(1f, 0.78f, 0.55f);

        private static readonly Color HazardTint = new Color(1f, 0.34f, 0.28f);
        private static readonly Color BulbOff = new Color(0.26f, 0.28f, 0.33f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private TutorialMission mission;
        [SerializeField] private Renderer bulbRenderer;
        [SerializeField] private Light bulbLight;
        [SerializeField] private float steadyIntensity = 4.2f;

        private MaterialPropertyBlock block;

        /// <summary>Scaled down while Explain Mode dims the house so the graph reads on top.</summary>
        public float DimFactor { get; set; } = 1f;

        private void Awake()
        {
            if (mission == null)
            {
                mission = Object.FindAnyObjectByType<TutorialMission>();
            }
        }

        private void Update()
        {
            if (mission == null)
            {
                return;
            }

            // The lamp follows the current, not the verdict: a badly wired circuit still lights the
            // bulb. That is exactly why a learner cannot judge their own work by whether it "works".
            bool current = mission.LampLit;
            bool hazardous = mission.StateForLearner == LearnerState.EnergizedDanger;

            if (!current)
            {
                Apply(BulbOff, 0f, Color.black);
                return;
            }

            if (hazardous)
            {
                // Arcing, not lighting.
                float flicker = Mathf.PerlinNoise(Time.time * 14f, 0f);
                flicker = flicker * flicker;
                Apply(Color.Lerp(BulbOff, HazardTint, flicker), steadyIntensity * 0.55f * flicker, HazardTint * flicker * 1.8f);
                return;
            }

            Apply(WarmWhite, steadyIntensity, WarmWhite * 2.4f);
        }

        private void Apply(Color bulbColor, float intensity, Color emission)
        {
            if (bulbLight != null)
            {
                bulbLight.enabled = intensity > 0.01f;
                bulbLight.intensity = intensity * DimFactor;
                bulbLight.color = intensity > 0.01f ? bulbColor : Color.white;
            }

            if (bulbRenderer == null)
            {
                return;
            }

            block ??= new MaterialPropertyBlock();
            bulbRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, bulbColor);
            block.SetColor(LegacyColorId, bulbColor);
            block.SetColor(EmissionId, emission);
            bulbRenderer.SetPropertyBlock(block);
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, Renderer bulb, Light light)
        {
            mission = tutorialMission;
            bulbRenderer = bulb;
            bulbLight = light;
        }
    }
}
