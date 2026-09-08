using UnityEngine;

namespace CircuiTrain.Demo
{
    /// <summary>
    /// A short arc-flash burst played at the faulty node whenever the graph BFS itself catches a
    /// hazard — a dead short or a live ground fault (the "Topology:" violations in the harness
    /// table), as opposed to a PEC rule violation, which gets the pulsing terminal and the banner
    /// but no spark. Self-destructs after <see cref="Lifetime"/> seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public class SparkFlash : MonoBehaviour
    {
        private const float Lifetime = 0.45f;
        private const int ShardCount = 7;

        private static readonly Color SparkColor = new Color(1f, 0.94f, 0.68f);

        private readonly Transform[] shards = new Transform[ShardCount];
        private readonly Vector3[] directions = new Vector3[ShardCount];
        private readonly Vector3[] restScales = new Vector3[ShardCount];

        private Light flashLight;
        private float age;

        /// <summary>Spawns a spark burst at a world position.</summary>
        public static void Play(Vector3 position, Transform parent, Material sparkMaterial)
        {
            var go = new GameObject("SparkFlash");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<SparkFlash>().Build(sparkMaterial);
        }

        private void Build(Material sparkMaterial)
        {
            for (int i = 0; i < ShardCount; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shard.name = $"Shard_{i}";
                Destroy(shard.GetComponent<Collider>());

                var renderer = shard.GetComponent<MeshRenderer>();
                if (sparkMaterial != null)
                {
                    renderer.sharedMaterial = sparkMaterial;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                shard.transform.SetParent(transform, false);
                shard.transform.localPosition = Vector3.zero;

                float scale = Random.Range(0.07f, 0.16f);
                shard.transform.localScale = Vector3.one * scale;

                shards[i] = shard.transform;
                restScales[i] = shard.transform.localScale;
                directions[i] = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(-0.4f, 1f),
                    Random.Range(-1f, -0.2f)).normalized * Random.Range(0.5f, 1.1f);
            }

            var lightGo = new GameObject("Flash");
            lightGo.transform.SetParent(transform, false);
            flashLight = lightGo.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = SparkColor;
            flashLight.range = 4f;
            flashLight.intensity = 12f;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Lifetime);

            for (int i = 0; i < ShardCount; i++)
            {
                if (shards[i] == null)
                {
                    continue;
                }

                shards[i].localPosition = directions[i] * (t * 0.6f);
                shards[i].localScale = restScales[i] * (1f - t);
            }

            if (flashLight != null)
            {
                // Flicker on the way out rather than fading smoothly — reads as an arc, not a lamp.
                flashLight.intensity = 12f * (1f - t) * (0.6f + 0.4f * Mathf.Sin(age * 70f));
            }

            if (age >= Lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
