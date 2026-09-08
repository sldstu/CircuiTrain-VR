using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Interaction;
using CircuiTrain.Validation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the TestScene sandbox: a flat floor, every currently-built Electrical/Tools prefab
    /// laid out on it, a framed Main Camera, a CircuitManager running the validation stack
    /// (CircuitGraph + CircuitStateMachine + PECRuleEngine), and a desktop-fallback
    /// VRToolInteraction wired to that stack so its on-screen debug panel reflects real circuit
    /// state. Re-runs <see cref="AssetImportPipeline.BuildAllPrefabs"/> first so the scene always
    /// reflects whatever prefabs currently exist under Assets/_CircuiTrain/Prefabs.
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/_CircuiTrain/Scenes/TestScene.unity";
        private const string ElectricalFolder = "Assets/_CircuiTrain/Prefabs/Electrical";
        private const string ToolsFolder = "Assets/_CircuiTrain/Prefabs/Tools";
        private const string FloorMaterialPath = "Assets/_CircuiTrain/Materials/TestSceneFloor.mat";

        [MenuItem("CircuiTrain/Setup/Build Test Scene")]
        public static void BuildTestScene()
        {
            AssetImportPipeline.BuildAllPrefabs();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateFloor();
            CreateDirectionalLight();

            var placedElectrical = PlacePrefabRow(ElectricalFolder, rowZ: -4f);
            var placedTools = PlacePrefabRow(ToolsFolder, rowZ: 3f);

            CreateCamera();

            var circuitStateMachine = CreateCircuitManager();
            CreateToolInteraction(circuitStateMachine);

            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log("[TestSceneBuilder] === Prefabs placed in TestScene ===");
            foreach (var name in placedElectrical)
            {
                Debug.Log($"[TestSceneBuilder] Electrical: {name}");
            }
            foreach (var name in placedTools)
            {
                Debug.Log($"[TestSceneBuilder] Tools: {name}");
            }
            Debug.Log($"[TestSceneBuilder] Total placed: {placedElectrical.Count + placedTools.Count}. Saved '{ScenePath}'.");
        }

        private static void CreateFloor()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(4f, 1f, 4f); // default Plane is 10x10 -> 40x40

            var material = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.78f, 0.78f, 0.78f)
                };
                AssetDatabase.CreateAsset(material, FloorMaterialPath);
            }

            floor.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateDirectionalLight()
        {
            var lightGo = new GameObject("Directional Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        /// <summary>Instantiates every .prefab directly inside <paramref name="folder"/> in a single evenly-spaced row along X at the given Z, and returns the names actually placed.</summary>
        private static List<string> PlacePrefabRow(string folder, float rowZ)
        {
            var placed = new List<string>();
            string absoluteFolder = Path.Combine(Directory.GetCurrentDirectory(), folder);
            if (!Directory.Exists(absoluteFolder))
            {
                return placed;
            }

            var prefabPaths = Directory.GetFiles(absoluteFolder, "*.prefab", SearchOption.TopDirectoryOnly)
                .Select(f => "Assets" + f.Substring(Directory.GetCurrentDirectory().Length).Replace('\\', '/'))
                .OrderBy(p => p)
                .ToList();

            const float spacing = 2.5f;
            float startX = -(prefabPaths.Count - 1) * spacing * 0.5f;

            for (int i = 0; i < prefabPaths.Count; i++)
            {
                var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[i]);
                if (prefabAsset == null)
                {
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
                instance.transform.position = new Vector3(startX + i * spacing, 0f, rowZ);
                placed.Add(prefabAsset.name);
            }

            return placed;
        }

        private static void CreateCamera()
        {
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener))
            {
                tag = "MainCamera"
            };
            cameraGo.transform.position = new Vector3(0f, 9f, -14f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.5f, 0f));
        }

        private static CircuitStateMachine CreateCircuitManager()
        {
            var go = new GameObject("CircuitManager", typeof(CircuitGraph), typeof(CircuitStateMachine), typeof(PECRuleEngine));

            var graph = go.GetComponent<CircuitGraph>();
            var stateMachine = go.GetComponent<CircuitStateMachine>();
            var pecEngine = go.GetComponent<PECRuleEngine>();

            // Wire the FSM to the graph it validates and the PEC checker that gates its LiveSafe
            // transition — without this the components sit on the same object but don't talk to
            // each other, which would defeat the point of a validation sandbox scene.
            var soStateMachine = new SerializedObject(stateMachine);
            soStateMachine.FindProperty("circuitGraph").objectReferenceValue = graph;
            soStateMachine.FindProperty("pecComplianceCheckerSource").objectReferenceValue = pecEngine;
            soStateMachine.ApplyModifiedPropertiesWithoutUndo();

            return stateMachine;
        }

        private static void CreateToolInteraction(CircuitStateMachine circuitStateMachine)
        {
            var go = new GameObject("ToolInteraction", typeof(VRToolInteraction));
            var toolInteraction = go.GetComponent<VRToolInteraction>();

            var so = new SerializedObject(toolInteraction);
            so.FindProperty("useDesktopFallback").boolValue = true;
            // Wires the on-screen debug panel (visible in desktop fallback mode) to the real
            // CircuitStateMachine so it shows actual circuit state / last violation, not "unassigned".
            so.FindProperty("circuitStateMachine").objectReferenceValue = circuitStateMachine;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
