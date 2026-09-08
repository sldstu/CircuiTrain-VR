using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Turns the imported 3D assets under Assets/_CircuiTrain/Prefabs/{Tools,Electrical,Environment}
    /// (OBJ tool packs and glTF/.glb models, both handled identically once Unity has imported them
    /// as GameObjects) into interaction-ready prefabs: a MeshCollider matching every mesh in the
    /// hierarchy, a kinematic Rigidbody at the root, and the whole hierarchy set to the
    /// "Interactable" layer (created if it doesn't exist yet). Source files with no Unity-importable
    /// mesh (e.g. the .step-only electrical enclosures reference pack) are silently skipped — nothing
    /// to build a collider from.
    /// </summary>
    public static class AssetImportPipeline
    {
        private const string InteractableLayerName = "Interactable";

        private static readonly string[] SourceFolders =
        {
            "Assets/_CircuiTrain/Prefabs/Tools",
            "Assets/_CircuiTrain/Prefabs/Electrical",
            "Assets/_CircuiTrain/Prefabs/Environment"
        };

        private static readonly string[] ModelExtensions = { "*.obj", "*.glb", "*.gltf", "*.fbx" };

        [MenuItem("CircuiTrain/Setup/Build Prefabs From Imported 3D Assets")]
        public static void BuildAllPrefabs()
        {
            EnsureInteractableLayer();

            int built = 0;
            int skipped = 0;

            foreach (var folder in SourceFolders)
            {
                foreach (var modelPath in FindModelAssets(folder))
                {
                    if (BuildPrefabFromModel(modelPath, folder))
                    {
                        built++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetImportPipeline] Done. Built {built} prefab(s), skipped {skipped} source file(s) with no importable mesh.");
        }

        private static List<string> FindModelAssets(string folder)
        {
            var results = new List<string>();
            string absoluteFolder = Path.Combine(Directory.GetCurrentDirectory(), folder);
            if (!Directory.Exists(absoluteFolder))
            {
                return results;
            }

            foreach (var extension in ModelExtensions)
            {
                foreach (var file in Directory.GetFiles(absoluteFolder, extension, SearchOption.AllDirectories))
                {
                    string assetPath = "Assets" + file.Substring(Directory.GetCurrentDirectory().Length).Replace('\\', '/');
                    results.Add(assetPath);
                }
            }

            return results.Distinct().OrderBy(p => p).ToList();
        }

        /// <summary>
        /// Instantiates the imported model, adds a MeshCollider next to every mesh in its
        /// hierarchy, a kinematic Rigidbody at the root, sets the whole hierarchy to the
        /// Interactable layer, and saves it as a new .prefab beside the source model. Returns
        /// false (no prefab produced) if the source didn't import as a GameObject with any mesh —
        /// e.g. a .step file with no Unity importer, or a .glb that failed to resolve.
        /// </summary>
        private static bool BuildPrefabFromModel(string modelPath, string destFolder)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[AssetImportPipeline] '{modelPath}' did not import as a GameObject — skipping.");
                return false;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);

            bool hasMesh = false;
            foreach (var meshFilter in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (meshFilter.sharedMesh == null)
                {
                    continue;
                }

                hasMesh = true;
                var meshGo = meshFilter.gameObject;
                var collider = meshGo.GetComponent<MeshCollider>();
                if (collider == null)
                {
                    collider = meshGo.AddComponent<MeshCollider>();
                }
                collider.sharedMesh = meshFilter.sharedMesh;
            }

            if (!hasMesh)
            {
                Debug.LogWarning($"[AssetImportPipeline] '{modelPath}' imported but has no mesh in its hierarchy — skipping.");
                Object.DestroyImmediate(instance);
                return false;
            }

            var rigidbody = instance.GetComponent<Rigidbody>();
            if (rigidbody == null)
            {
                rigidbody = instance.AddComponent<Rigidbody>();
            }
            rigidbody.isKinematic = true;

            int interactableLayer = LayerMask.NameToLayer(InteractableLayerName);
            if (interactableLayer >= 0)
            {
                SetLayerRecursively(instance, interactableLayer);
            }
            else
            {
                Debug.LogWarning($"[AssetImportPipeline] Layer '{InteractableLayerName}' not found — leaving '{modelPath}' on its default layer.");
            }

            string prefabName = Path.GetFileNameWithoutExtension(modelPath);
            string prefabPath = $"{destFolder}/{prefabName}.prefab";

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);

            Debug.Log($"[AssetImportPipeline] Built prefab '{prefabPath}' from '{modelPath}'.");
            return true;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        /// <summary>
        /// Registers the "Interactable" user layer (indices 8-31) in Tags &amp; Layers if it
        /// isn't already present, using the same SerializedObject-on-TagManager.asset approach
        /// the Editor's own Tags &amp; Layers window uses.
        /// </summary>
        private static void EnsureInteractableLayer()
        {
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets.Length == 0)
            {
                Debug.LogError("[AssetImportPipeline] Could not load ProjectSettings/TagManager.asset — cannot ensure the Interactable layer exists.");
                return;
            }

            var tagManager = new SerializedObject(tagManagerAssets[0]);
            var layers = tagManager.FindProperty("layers");

            for (int i = 8; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == InteractableLayerName)
                {
                    return;
                }
            }

            for (int i = 8; i < layers.arraySize; i++)
            {
                var layerProp = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layerProp.stringValue))
                {
                    continue;
                }

                layerProp.stringValue = InteractableLayerName;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log($"[AssetImportPipeline] Registered layer '{InteractableLayerName}' at index {i}.");
                return;
            }

            Debug.LogError("[AssetImportPipeline] No free user layer slot (8-31) available to register 'Interactable'.");
        }
    }
}
