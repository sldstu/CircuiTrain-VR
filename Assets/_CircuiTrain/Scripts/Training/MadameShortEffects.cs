using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.Training
{
    /// <summary>
    /// A boss's electricity, at their own scale: crackling arcs between hands and head, spark
    /// showers on a hit, a flickering glow in the boss's colour (Madame Short's violet by default),
    /// and the discharge that ends them. Presentation only; it reads nothing from the session.
    /// </summary>
    public sealed class MadameShortEffects : MonoBehaviour
    {
        static readonly Color Violet = new Color(.72f, .45f, 1f), Hot = new Color(1f, .93f, .75f), Ember = new Color(1f, .55f, .15f);
        readonly List<Object> owned = new List<Object>();
        readonly List<Transform> points = new List<Transform>();
        readonly List<(LineRenderer line, Transform a, Transform b, float until)> arcs = new List<(LineRenderer, Transform, Transform, float)>();
        ParticleSystem sparks, embers, smoke;
        Light glow;
        Transform model;
        Color tint = Violet;
        int layer;
        float height = 1.3f, nextCrackle, glowFlash, timeScale = 1f;
        bool ambient, built;

        /// <summary>Ambient crackles play while true: her presence in a fight.</summary>
        public bool Ambient
        {
            get => ambient;
            set { ambient = value; nextCrackle = Time.unscaledTime + Random.Range(.3f, 1f); }
        }

        /// <summary>Raised on each crackle, so a portrait backdrop can flash with it.</summary>
        public event System.Action Crackled;

        /// <summary>
        /// Creates the effects beside the character rather than inside it, so hiding her at the
        /// end of her defeat does not cut off her last discharge, and her bounds stay her own.
        /// </summary>
        public static MadameShortEffects Create(Transform parent, GameObject character, int renderLayer, Color? colour = null)
        {
            var go = new GameObject(character.name + " effects") { layer = renderLayer };
            go.transform.SetParent(parent, false);
            var effects = go.AddComponent<MadameShortEffects>();
            effects.Initialize(character, renderLayer, colour);
            return effects;
        }

        public void Initialize(GameObject character, int renderLayer, Color? colour = null)
        {
            model = character.transform;
            layer = renderLayer;
            tint = colour ?? Violet;
            var renderers = character.GetComponentsInChildren<Renderer>(true);
            bodies = renderers;
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                height = Mathf.Max(.3f, bounds.size.y);
            }

            foreach (var name in new[] { "Head", "LeftHand", "RightHand", "Chest", "LeftLowerArm", "RightLowerArm", "Hips" })
                foreach (var bone in character.GetComponentsInChildren<Transform>(true))
                    if (bone.name == name) { points.Add(bone); break; }
            if (points.Count == 0) points.Add(model);
            Build();
        }

        void Build()
        {
            if (built) return;
            built = true;
            var soft = Track(SoftDot());
            var additive = Additive("Madame Short sparks", Color.white, soft);
            sparks = MakeSparks("Madame Short spark shower", additive, Hot, tint, 1.6f);
            embers = MakeSparks("Madame Short embers", additive, Hot, Ember, 1.1f);
            smoke = MakeSmoke(Track(Alpha("Madame Short smoke", new Color(.2f, .19f, .22f, .5f), soft)));
            var light = new GameObject("Madame Short glow") { layer = layer };
            light.transform.SetParent(transform, false);
            glow = light.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.range = height * 1.6f;
            glow.intensity = 0;
            glow.shadows = LightShadows.None;
        }

        Transform Point(int index) => points[Mathf.Clamp(index, 0, points.Count - 1)];
        Transform RandomPoint() => points[Random.Range(0, points.Count)];
        Renderer[] bodies = new Renderer[0];

        /// <summary>The middle of her body as drawn now, so it follows her when she falls.</summary>
        Vector3 Centre
        {
            get
            {
                if (model == null) return transform.position;
                bool any = false;
                var bounds = new Bounds(model.position, Vector3.zero);
                foreach (var body in bodies)
                {
                    if (body == null) continue;
                    if (!any) { bounds = body.bounds; any = true; }
                    else bounds.Encapsulate(body.bounds);
                }

                return any ? bounds.center : model.position + Vector3.up * height * .5f;
            }
        }

        /// <summary>Arcs between her hands and head with a few sparks: her laugh, or an ambient crackle.</summary>
        public void Crackle(float strength = 1f)
        {
            if (!built) return;
            int count = strength > 1.2f ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                var a = RandomPoint();
                var b = RandomPoint();
                if (a == b) b = Point(0);
                Arc(a, b, Random.Range(.10f, .22f) * strength);
            }

            Emit(sparks, RandomPoint().position, Mathf.RoundToInt(14 * strength), .35f);
            glowFlash = Mathf.Max(glowFlash, .55f * strength);
            Crackled?.Invoke();
        }

        /// <summary>A shower of sparks from her body: a hit, or the fight's last blows.</summary>
        public void Burst(float strength = 1f)
        {
            if (!built) return;
            var at = Centre + Random.insideUnitSphere * height * .12f;
            Emit(sparks, at, Mathf.RoundToInt(60 * strength), 1f);
            Emit(embers, at, Mathf.RoundToInt(24 * strength), .8f);
            Emit(smoke, at, Mathf.RoundToInt(6 * strength), 1f);
            for (int i = 0; i < 2; i++) Arc(RandomPoint(), RandomPoint(), .18f);
            glowFlash = Mathf.Max(glowFlash, 1.2f * strength);
            Crackled?.Invoke();
        }

        /// <summary>A small fizz somewhere on her body, while she lies beaten.</summary>
        public void Fizzle()
        {
            if (!built) return;
            Emit(embers, RandomPoint().position, Random.Range(5, 11), .45f);
            if (Random.value < .4f) Emit(smoke, Centre, 2, .6f);
            glowFlash = Mathf.Max(glowFlash, .25f);
        }

        /// <summary>The final discharge as she vanishes: everything at once.</summary>
        public void Discharge()
        {
            if (!built) return;
            var at = Centre;
            Emit(sparks, at, 180, 1.8f);
            Emit(embers, at, 90, 1.5f);
            Emit(smoke, at, 16, 1.6f);
            for (int i = 0; i < 5; i++) Arc(RandomPoint(), RandomPoint(), .3f);
            glowFlash = 3.2f;
            Crackled?.Invoke();
        }

        /// <summary>Slows the particles for slow motion; 1 is normal speed.</summary>
        public void SetTimeScale(float scale)
        {
            timeScale = Mathf.Max(.02f, scale);
            if (!built) return;
            foreach (var system in new[] { sparks, embers, smoke })
            {
                var main = system.main;
                main.simulationSpeed = timeScale;
            }
        }

        public void Clear()
        {
            if (!built) return;
            foreach (var system in new[] { sparks, embers, smoke }) system.Clear();
            foreach (var arc in arcs) if (arc.line != null) arc.line.enabled = false;
            glowFlash = 0;
        }

        void Arc(Transform a, Transform b, float seconds)
        {
            LineRenderer line = null;
            for (int i = 0; i < arcs.Count; i++)
                if (arcs[i].line != null && !arcs[i].line.enabled) { line = arcs[i].line; arcs.RemoveAt(i); break; }
            if (line == null)
            {
                var go = new GameObject("Arc") { layer = layer };
                go.transform.SetParent(transform, false);
                line = go.AddComponent<LineRenderer>();
                line.positionCount = 9;
                line.useWorldSpace = true;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.material = Additive("Arc", Color.white, null);
                line.numCapVertices = 2;
            }

            float width = height * .012f;
            line.startWidth = width;
            line.endWidth = width * .45f;
            line.startColor = Color.white;
            line.endColor = tint;
            line.enabled = true;
            arcs.Add((line, a, b, Time.unscaledTime + seconds));
        }

        void Update()
        {
            if (!built) return;
            float now = Time.unscaledTime;
            if (ambient && now >= nextCrackle)
            {
                nextCrackle = now + Random.Range(.9f, 2.3f);
                Crackle(Random.Range(.7f, 1.1f));
            }

            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                var arc = arcs[i];
                if (arc.line == null) { arcs.RemoveAt(i); continue; }
                if (!arc.line.enabled) continue;
                if (now > arc.until || arc.a == null || arc.b == null) { arc.line.enabled = false; continue; }
                Vector3 from = arc.a.position, to = arc.b.position;
                var side = Vector3.Cross((to - from).normalized, Vector3.forward);
                if (side.sqrMagnitude < .01f) side = Vector3.right;
                for (int k = 0; k < arc.line.positionCount; k++)
                {
                    float t = k / (float)(arc.line.positionCount - 1);
                    float bow = Mathf.Sin(t * Mathf.PI) * height * .08f;
                    var jitter = k == 0 || k == arc.line.positionCount - 1 ? Vector3.zero : Random.insideUnitSphere * height * .035f;
                    arc.line.SetPosition(k, Vector3.Lerp(from, to, t) + side.normalized * bow + jitter);
                }
            }

            glowFlash = Mathf.MoveTowards(glowFlash, 0, Time.unscaledDeltaTime * 3.5f);
            float idle = ambient ? .25f + .15f * Mathf.PerlinNoise(now * 7f, 1.3f) : 0f;
            glow.intensity = (idle + glowFlash) * height * 1.4f;
            glow.transform.position = Centre + Vector3.back * height * .25f;
        }

        void Emit(ParticleSystem system, Vector3 at, int count, float speed)
        {
            system.transform.position = at;
            var emit = new ParticleSystem.EmitParams();
            var main = system.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(height * .4f * speed, height * 1.6f * speed);
            system.Emit(emit, count);
        }

        ParticleSystem MakeSparks(string name, Material material, Color hot, Color cool, float speed)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = .5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .7f);
            main.startSize = new ParticleSystem.MinMaxCurve(height * .006f, height * .014f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.useUnscaledTime = true;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = height * .03f;
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(hot, 0), new GradientColorKey(cool, .45f), new GradientColorKey(cool * .5f, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.9f, .6f), new GradientAlphaKey(0, 1) });
            colour.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .04f;
            renderer.lengthScale = 1.6f;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        ParticleSystem MakeSmoke(Material material)
        {
            var go = new GameObject("Madame Short smoke") { layer = layer };
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(height * .06f, height * .14f);
            main.gravityModifier = -.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = height * .08f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 2.4f));
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(.3f, .26f, .36f), 0), new GradientColorKey(new Color(.55f, .55f, .58f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.45f, .12f), new GradientAlphaKey(0, 1) });
            colour.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        Material Additive(string name, Color colour, Texture texture)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 2);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", colour);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            return Track(material);
        }

        Material Alpha(string name, Color colour, Texture texture)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", colour);
            material.SetTexture("_BaseMap", texture);
            return material;
        }

        static Texture2D SoftDot()
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Soft spark", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1;
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    a *= a;
                    pixels[y * n + x] = new Color(1, 1, 1, a);
                }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        T Track<T>(T item) where T : Object
        {
            owned.Add(item);
            return item;
        }

        void OnDestroy()
        {
            foreach (var item in owned) if (item != null) Destroy(item);
        }
    }
}
