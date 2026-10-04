using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.EditorTools
{
    /// <summary>Builds only reviewed Mobile FBXs; raw Tripo GLBs never enter these prefabs.</summary>
    public static class CharacterAssetPipeline
    {
        const string Art = "Assets/_CircuiTrain/Art";
        const string Prefabs = "Assets/_CircuiTrain/Prefabs";
        [Serializable] public class Check
        {
            public string asset, prefab, shader;
            public int[] triangles;
            public int bones, clips;
            public float height, maximumSampledDisplacement;
            public bool validAvatar, normalizedWeights, animationMovesMesh;
        }
        [Serializable] public class Report { public string unityVersion; public List<Check> assets = new List<Check>(); }

        [MenuItem("CircuiTrain/Assets/Build Mobile Character and Boss Prefabs")]
        public static void BuildAll()
        {
            var report = new Report { unityVersion = Application.unityVersion };
            foreach (var category in new[] { "Characters", "Bosses" })
            {
                var folder = Art + "/" + category;
                if (!Directory.Exists(folder)) continue;
                foreach (var path in Directory.GetFiles(folder, "*_Mobile.fbx", SearchOption.AllDirectories).OrderBy(p => p))
                    report.assets.Add(Build(path.Replace('\\', '/'), category));
            }
            AssetDatabase.SaveAssets();
            BuildReviewScene(report);
            Directory.CreateDirectory("Docs/AssetReports");
            File.WriteAllText("Docs/AssetReports/unity_prefab_validation.json", JsonUtility.ToJson(report, true));
            Debug.Log("CHARACTER_PREFABS_VALIDATED " + report.assets.Count);
            if (report.assets.Count != 13) throw new InvalidOperationException("Expected the 12 supplied assets plus first-person hands.");
        }

        static Check Build(string path, string category)
        {
            var id = Path.GetFileNameWithoutExtension(path).Replace("_Mobile", "");
            var folder = Path.GetDirectoryName(path).Replace('\\', '/');
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1;
            importer.useFileScale = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.optimizeGameObjects = false; // Preserve named bones for dialogue/tool sockets.
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var takeSettings = importer.defaultClipAnimations;
            foreach (var clip in takeSettings)
            {
                clip.name = clip.name.Split('|').Last();
                clip.loopTime = clip.name == "Idle" || clip.name == "Talk";
                clip.loopPose = clip.loopTime;
                clip.lockRootPositionXZ = true;
                clip.lockRootHeightY = true;
                clip.lockRootRotation = true;
            }
            importer.clipAnimations = takeSettings;
            importer.SaveAndReimport();
            foreach (var texturePath in Directory.GetFiles(folder, "*.png")) ConfigureTexture(texturePath.Replace('\\', '/'));
            var material = MaterialFor(folder, id.Replace("_Hands", ""));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!model) throw new InvalidOperationException("FBX import failed: " + path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                instance.name = id;
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
                if (skins.Length != 3) throw new InvalidOperationException(id + ": expected three skinned LOD meshes.");
                foreach (var skin in skins)
                {
                    skin.sharedMaterials = new[] { material };
                    skin.quality = SkinQuality.Bone4;
                    skin.updateWhenOffscreen = false;
                    skin.shadowCastingMode = ShadowCastingMode.On;
                    skin.receiveShadows = true;
                    skin.skinnedMotionVectors = false;
                    // Cover modest dialogue/idle/reaction movement without offscreen skinning.
                    var bounds = skin.localBounds;
                    bounds.Expand(new Vector3(.35f, .18f, .35f));
                    skin.localBounds = bounds;
                    skin.gameObject.SetActive(true);
                }
                foreach (var existing in instance.GetComponentsInChildren<LODGroup>()) UnityEngine.Object.DestroyImmediate(existing);
                var lodGroup = instance.AddComponent<LODGroup>();
                lodGroup.fadeMode = LODFadeMode.None;
                lodGroup.SetLODs(new[] { new LOD(.35f, new Renderer[] { skins[0] }), new LOD(.15f, new Renderer[] { skins[1] }), new LOD(.025f, new Renderer[] { skins[2] }) });
                lodGroup.RecalculateBounds();
                var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                var controllerFolder = folder + "/Animation";
                Directory.CreateDirectory(controllerFolder);
                AssetDatabase.Refresh();
                animator.runtimeAnimatorController = ControllerFor(controllerFolder, id, clips);
                var boundsWorld = RestBounds(skins[0]);
                if (!id.EndsWith("_Hands"))
                {
                    var collider = instance.AddComponent<CapsuleCollider>();
                    collider.height = boundsWorld.size.y;
                    collider.radius = Mathf.Min(boundsWorld.extents.x * .65f, collider.height * .25f);
                    collider.center = instance.transform.InverseTransformPoint(boundsWorld.center);
                    collider.direction = 1;
                    collider.isTrigger = true;
                }
                foreach (var side in new[] { "Left", "Right" })
                {
                    var bone = instance.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == side + "Hand");
                    if (bone) new GameObject(side + "ToolSocket").transform.SetParent(bone, false);
                }
                var check = Validate(instance, skins, clips, id);
                var destination = Prefabs + "/" + category;
                Directory.CreateDirectory(destination);
                AssetDatabase.Refresh();
                check.prefab = destination + "/" + id + ".prefab";
                if (id == "main_character")
                {
                    // Full body is retained only as an editor reference prefab.
                    destination += "/Reference";
                    Directory.CreateDirectory(destination);
                    AssetDatabase.Refresh();
                    check.prefab = destination + "/" + id + ".prefab";
                }
                PrefabUtility.SaveAsPrefabAsset(instance, check.prefab);
                check.shader = material.shader.name;
                return check;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static void ConfigureTexture(string path)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t == null) throw new InvalidOperationException("Missing texture importer: " + path);
            bool normal = path.EndsWith("_Normal.png");
            bool color = path.EndsWith("_BaseColor.png");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = color;
            t.maxTextureSize = 1024;
            t.mipmapEnabled = true;
            t.isReadable = false;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 2;
            t.textureCompression = TextureImporterCompression.Compressed;
            t.alphaSource = path.EndsWith("_Mask.png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024,
                format = normal ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6, compressionQuality = 80 });
            t.SaveAndReimport();
        }

        static Material MaterialFor(string folder, string id)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader is required.");
            var path = folder + "/" + id + "_URP.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + id + "_BaseColor.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + id + "_Normal.png"));
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + id + "_Mask.png");
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_Smoothness", 1);
            material.SetFloat("_BumpScale", .65f);
            material.SetFloat("_OcclusionStrength", .7f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            material.SetFloat("_Surface", 0);
            material.SetFloat("_ZWrite", 1);
            material.SetFloat("_Cull", 2);
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);
            return material;
        }

        static AnimatorController ControllerFor(string folder, string id, AnimationClip[] clips)
        {
            var path = folder + "/" + id + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller) return controller; // Preserve any subsequent authored state-machine edits.
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var idleClip = clips.FirstOrDefault(c => c.name == "Idle");
            if (!idleClip) throw new InvalidOperationException(id + ": missing Idle clip.");
            var idle = machine.AddState("Idle"); idle.motion = idleClip; machine.defaultState = idle;
            foreach (var clip in clips.Where(c => c != idleClip))
            {
                var state = machine.AddState(clip.name); state.motion = clip;
                bool loop = clip.name == "Talk";
                controller.AddParameter(clip.name, loop ? AnimatorControllerParameterType.Bool : AnimatorControllerParameterType.Trigger);
                var enter = idle.AddTransition(state); enter.hasExitTime = false; enter.duration = .15f;
                enter.AddCondition(AnimatorConditionMode.If, 0, clip.name);
                var exit = state.AddTransition(idle); exit.duration = .15f; exit.hasExitTime = !loop; exit.exitTime = 1;
                if (loop) exit.AddCondition(AnimatorConditionMode.IfNot, 0, clip.name);
            }
            return controller;
        }

        static Check Validate(GameObject instance, SkinnedMeshRenderer[] skins, AnimationClip[] clips, string id)
        {
            var animator = instance.GetComponent<Animator>();
            var result = new Check { asset = id, triangles = skins.Select(s => (int)s.sharedMesh.GetIndexCount(0) / 3).ToArray(),
                bones = skins[0].bones.Length, clips = clips.Length, height = RestBounds(skins[0]).size.y,
                validAvatar = animator.avatar && animator.avatar.isValid, normalizedWeights = skins.All(s => s.sharedMesh.boneWeights.All(w =>
                    Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1) < .001f && w.weight0 > 0)) };
            if (result.triangles.Any(t => t > 3000) || !result.validAvatar || !result.normalizedWeights || result.bones < 10 || result.clips < 3)
                throw new InvalidOperationException(id + ": model/rig/animation checks failed " + JsonUtility.ToJson(result));
            // Bake imported animation samples to prove skinning changes actual geometry.
            var before = new Mesh(); var after = new Mesh();
            try
            {
                foreach (var clip in clips)
                {
                    clip.SampleAnimation(instance, 0); skins[0].BakeMesh(before);
                    clip.SampleAnimation(instance, clip.length * .25f); skins[0].BakeMesh(after);
                    var a = before.vertices; var b = after.vertices;
                    for (int i = 0; i < a.Length; i++) result.maximumSampledDisplacement = Mathf.Max(result.maximumSampledDisplacement, Vector3.Distance(a[i], b[i]));
                    clip.SampleAnimation(instance, 0);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(before); UnityEngine.Object.DestroyImmediate(after); }
            result.animationMovesMesh = result.maximumSampledDisplacement > .0001f;
            if (!result.animationMovesMesh || result.maximumSampledDisplacement > result.height * .35f)
                throw new InvalidOperationException(id + ": animation displacement is invalid " + result.maximumSampledDisplacement);
            return result;
        }

        static Bounds RestBounds(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            try
            {
                skin.BakeMesh(mesh);
                var vertices = mesh.vertices;
                var bounds = new Bounds(skin.transform.TransformPoint(vertices[0]), Vector3.zero);
                foreach (var vertex in vertices) bounds.Encapsulate(skin.transform.TransformPoint(vertex));
                return bounds;
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        static void BuildReviewScene(Report report)
        {
            const string path = "Assets/_CircuiTrain/Scenes/ArtReview/CharacterAndBossReview.unity";
            // Explicit rebuild menu regenerates this dedicated review scene, never a gameplay scene.
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            // Batch startup leaves an empty, untitled scene which Unity cannot add to.
            // Never discard an interactive scene or a batch scene containing objects.
            bool emptyBatch = Application.isBatchMode && string.IsNullOrEmpty(previous.path)
                && previous.rootCount == 0 && UnityEngine.SceneManagement.SceneManager.sceneCount == 1;
            if (!emptyBatch && string.IsNullOrEmpty(previous.path))
                throw new InvalidOperationException("Save the current untitled scene before building the art-review scene.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, emptyBatch ? NewSceneMode.Single : NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            try
            {
                int index = 0;
                foreach (var asset in report.assets.Where(a => a.asset != "main_character"))
                {
                    var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset.prefab), scene);
                    obj.transform.position = new Vector3((index % 4) * 3, 0, (index / 4) * 3.5f);
                    obj.transform.rotation = Quaternion.Euler(0,180,0);
                    var label = new GameObject("Label_" + asset.asset).AddComponent<TextMesh>();
                    label.text = asset.asset.Replace('_', ' ');
                    label.fontSize = 42; label.characterSize = .09f; label.anchor = TextAnchor.MiddleCenter;
                    label.transform.position = obj.transform.position + new Vector3(0,.05f,-.65f);
                    label.transform.rotation = Quaternion.Euler(65,0,0);
                    index++;
                }
                var light = new GameObject("Key Light").AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(35,-25,0);
                var fill = new GameObject("Fill Light").AddComponent<Light>();
                fill.type = LightType.Directional; fill.intensity = .5f; fill.transform.rotation = Quaternion.Euler(25,130,0);
                var camera = new GameObject("Review Camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(4.5f,7,-11);
                camera.transform.LookAt(new Vector3(4.5f,1,3));
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.07f,.085f,.11f);
                camera.nearClipPlane = .05f; camera.farClipPlane = 60;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                EditorSceneManager.SaveScene(scene,path);
            }
            finally
            {
                if (!emptyBatch)
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene,true);
                }
            }
        }
    }
}
