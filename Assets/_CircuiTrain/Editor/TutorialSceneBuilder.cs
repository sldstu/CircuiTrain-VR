using System.Collections.Generic;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Tutorial;
using CircuiTrain.Validation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Authors "Ohmar's Garage — One Switch, One Light" inside
    /// <c>Assets/_CircuiTrain/Scenes/TestScene.unity</c>: a small single-storey Filipino bungalow
    /// with a sala, kitchen, bedroom and service area; a first-person learner who walks through it;
    /// the circuit routed the way it really runs — panel, up the wall, along the ceiling, down to
    /// the switch, up to the lamp; and the teaching HUD from the previous pass, unchanged.
    ///
    /// <para>
    /// Deliberately has no <see cref="MenuItem"/>: it is invoked explicitly (from the MCP console)
    /// so it can never be triggered by accident from the CircuiTrain menu, and it hard-asserts the
    /// scene path so it can only ever write TestScene.
    /// </para>
    /// </summary>
    public static class TutorialSceneBuilder
    {
        private const string ScenePath = "Assets/_CircuiTrain/Scenes/TestScene.unity";
        private const string MaterialFolder = "Assets/_CircuiTrain/Materials/Tutorial";

        private const string HouseRootName = "House";
        private const string HudRootName = "TutorialHUD";
        private const string PlayerRootName = "Player";

        private const string SwitchAsset = "Assets/_CircuiTrain/Prefabs/Electrical/LightSwitchOutlet_A.glb";
        private const string BoxAsset = "Assets/_CircuiTrain/Prefabs/Electrical/DistributionBox.glb";
        private const string MeterAsset = "Assets/_CircuiTrain/Prefabs/Tools/Multimeter.glb";
        private const string CutterAsset = "Assets/_CircuiTrain/Prefabs/Tools/WireCutter_Simple.glb";
        private const string FlatDriverAsset = "Assets/_CircuiTrain/Prefabs/Tools/FlatHeadScrewdriver/10287_Flat_Head_Screwdriver_v2_iterations-2.obj";
        private const string PhillipsAsset = "Assets/_CircuiTrain/Prefabs/Tools/PhillipsScrewdriver/10304_Phillips_Head_ Screwdriver_v1_iterations-2.obj";
        private const string PliersAsset = "Assets/_CircuiTrain/Prefabs/Tools/Pliers/10307_Pilers_v2_Max2011_it2.obj";

        // -- Conductor palette, used everywhere -------------------------------------------------
        private static readonly Color HotRed = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color NeutralWhite = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color GroundGreen = new Color32(0x4C, 0xAF, 0x50, 0xFF);
        private static readonly Color Copper = new Color32(0xC9, 0x7B, 0x3C, 0xFF);

        // -- Fittings ---------------------------------------------------------------------------
        private static readonly Color Brass = new Color32(0xC8, 0x99, 0x2E, 0xFF);
        private static readonly Color Silver = new Color32(0xD5, 0xD9, 0xE0, 0xFF);
        private static readonly Color Amber = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color SparkColor = new Color32(0xFF, 0xF0, 0xAE, 0xFF);

        // -- Building ------------------------------------------------------------------------------
        private static readonly Color ConcreteColor = new Color32(0xB4, 0xAE, 0xA2, 0xFF);
        private static readonly Color FloorColor = new Color32(0x8C, 0x87, 0x7E, 0xFF);
        private static readonly Color CeilingColor = new Color32(0xC6, 0xC2, 0xB8, 0xFF);
        private static readonly Color RoofColor = new Color32(0x54, 0x48, 0x3C, 0xFF);
        private static readonly Color YardColor = new Color32(0x39, 0x42, 0x30, 0xFF);
        private static readonly Color WoodColor = new Color32(0x6B, 0x4E, 0x35, 0xFF);
        private static readonly Color FabricColor = new Color32(0x46, 0x56, 0x66, 0xFF);
        private static readonly Color MetalColor = new Color32(0xA2, 0xA8, 0xB0, 0xFF);
        private static readonly Color DarkColor = new Color32(0x1A, 0x1C, 0x20, 0xFF);
        private static readonly Color EarColor = new Color32(0x2E, 0x36, 0x44, 0xFF);

        // -- HUD -----------------------------------------------------------------------------------
        private static readonly Color Ink = new Color32(0x05, 0x08, 0x0F, 0xFF);
        private static readonly Color PanelFill = new Color32(0x0A, 0x14, 0x20, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color TextMuted = new Color32(0xAD, 0xB4, 0xC6, 0xFF);

        // -- House plan (metres). Interior floor y = 0, ceiling y = 2.70. --------------------------
        private const float Width = 12f;     // x
        private const float Depth = 8f;      // z
        private const float WallHeight = 2.70f;
        private const float WallThickness = 0.20f;
        private const float PartitionX = 8f; // sala | kitchen
        private const float PartitionZ = 5f; // front rooms | back rooms
        private const float BedroomX = 5f;   // bedroom | service area

        // -- Where the work is ----------------------------------------------------------------------
        private static readonly Vector3 SwitchPos = new Vector3(5.30f, 1.20f, PartitionZ - 0.12f);
        private static readonly Vector3 LampPos = new Vector3(4.00f, 2.42f, 2.50f);
        private static readonly Vector3 BoxPos = new Vector3(8.40f, 1.50f, Depth - 0.20f);
        private static readonly Vector3 PlayerStart = new Vector3(3.40f, 0.95f, 1.30f);

        private const float CeilingRun = 2.60f;

        private static Font uiFont;
        private static Dictionary<string, Material> materials;
        private static readonly List<MissionTarget> targets = new List<MissionTarget>();
        private static readonly List<MissionWire> wires = new List<MissionWire>();

        /// <summary>An opening in a wall, measured along it from the start point.</summary>
        private struct Opening
        {
            public float From;
            public float To;
            public float Bottom;
            public float Top;

            public static Opening Door(float from, float to) => new Opening { From = from, To = to, Bottom = 0f, Top = 2.10f };
            public static Opening Window(float from, float to) => new Opening { From = from, To = to, Bottom = 1.00f, Top = 1.90f };
        }

        /// <summary>Builds (or rebuilds) the house and the mission in TestScene, and saves it.</summary>
        public static string Build()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                     ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            targets.Clear();
            wires.Clear();

            Scene scene = EditorSceneManager.GetActiveScene().path == ScenePath
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            if (scene.path != ScenePath)
            {
                return $"ABORTED: active scene is '{scene.path}', not '{ScenePath}'.";
            }

            var log = new List<string>();
            var stack = FindStack(log);
            RemoveStaleRoots(scene, log);
            materials = CreateMaterials();

            var house = new GameObject(HouseRootName).transform;
            BuildShell(house, log);
            BuildFurniture(house);

            var breakerPivot = BuildDistributionBox(house, log);
            var rockerPivot = BuildSwitchDevice(house, log);
            var lamp = BuildLamp(house);
            BuildHiddenNodes(house);
            BuildConductors(house, log);

            var hud = BuildHud();
            EnsureEventSystem();

            var circuit = stack.Graph.gameObject.GetComponent<MissionCircuit>()
                          ?? stack.Graph.gameObject.AddComponent<MissionCircuit>();
            circuit.Configure(stack.Graph, stack.Rules, stack.Fsm);

            var mission = stack.Graph.gameObject.GetComponent<TutorialMission>()
                          ?? stack.Graph.gameObject.AddComponent<TutorialMission>();
            mission.Configure(circuit, targets.ToArray(), wires.ToArray(), breakerPivot, rockerPivot, materials["Spark"]);

            var salaLamp = lamp.Item1.gameObject.GetComponent<SalaLamp>() ?? lamp.Item1.gameObject.AddComponent<SalaLamp>();
            salaLamp.Configure(mission, lamp.Item1, lamp.Item2);

            var explainHud = hud.gameObject.AddComponent<ExplainHud>();
            var decisionLog = stack.Graph.gameObject.GetComponent<DecisionLog>() ?? stack.Graph.gameObject.AddComponent<DecisionLog>();
            decisionLog.Configure(circuit);
            explainHud.Configure(decisionLog);

            var explain = stack.Graph.gameObject.GetComponent<ExplainMode>() ?? stack.Graph.gameObject.AddComponent<ExplainMode>();
            explain.Configure(mission, circuit, explainHud, salaLamp, materials["Guide"], materials["Wire"]);

            var belt = BuildPlayer(mission, hud, explain, log);
            hud.Configure(mission, belt);
            BuildAudio(house, mission, hud, belt, log);
            log.Add($"Mission wired: {targets.Count} interactable targets, {wires.Count} conductors.");

            ApplyEveningLighting(log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.Add($"Saved '{ScenePath}'.");
            return string.Join("\n", log);
        }

        // -- Existing scene ---------------------------------------------------------------------

        private readonly struct ValidationStack
        {
            public readonly CircuitGraph Graph;
            public readonly PECRuleEngine Rules;
            public readonly CircuitStateMachine Fsm;

            public ValidationStack(CircuitGraph graph, PECRuleEngine rules, CircuitStateMachine fsm)
            {
                Graph = graph;
                Rules = rules;
                Fsm = fsm;
            }
        }

        private static ValidationStack FindStack(List<string> log)
        {
            var graph = Object.FindAnyObjectByType<CircuitGraph>();
            var rules = Object.FindAnyObjectByType<PECRuleEngine>();
            var fsm = Object.FindAnyObjectByType<CircuitStateMachine>();

            if (graph == null || rules == null || fsm == null)
            {
                var go = new GameObject("CircuitManager", typeof(CircuitGraph), typeof(PECRuleEngine), typeof(CircuitStateMachine));
                graph = go.GetComponent<CircuitGraph>();
                rules = go.GetComponent<PECRuleEngine>();
                fsm = go.GetComponent<CircuitStateMachine>();
                log.Add("CircuitManager was missing — created a fresh one.");
            }
            else
            {
                log.Add($"Reused '{graph.gameObject.name}' (CircuitGraph + PECRuleEngine + CircuitStateMachine) unchanged.");
            }

            var serialized = new SerializedObject(fsm);
            serialized.FindProperty("circuitGraph").objectReferenceValue = graph;
            serialized.FindProperty("pecComplianceCheckerSource").objectReferenceValue = rules;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return new ValidationStack(graph, rules, fsm);
        }

        private static void RemoveStaleRoots(Scene scene, List<string> log)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                bool stale = root.name == "Garage" || root.name == "DemoBoard" || root.name == "DemoHUD" ||
                             root.name == HouseRootName || root.name == HudRootName || root.name == PlayerRootName ||
                             root.name == "Floor" || root.name == "ToolInteraction" || root.name == "Main Camera";
                if (!stale)
                {
                    continue;
                }

                log.Add($"Removed '{root.name}'.");
                Object.DestroyImmediate(root);
            }
        }

        // -- Materials ----------------------------------------------------------------------------

        private static Dictionary<string, Material> CreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_CircuiTrain/Materials", "Tutorial");
            }

            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? unlit;
            var vertexColored = Shader.Find("Sprites/Default") ?? unlit;

            return new Dictionary<string, Material>
            {
                // The house is lit, so the room genuinely changes when the lamp comes on.
                { "Concrete", Ensure("Tut_Concrete", ConcreteColor, lit) },
                { "Floor", Ensure("Tut_Floor", FloorColor, lit) },
                { "Ceiling", Ensure("Tut_Ceiling", CeilingColor, lit) },
                { "Roof", Ensure("Tut_Roof", RoofColor, lit) },
                { "Yard", Ensure("Tut_Yard", YardColor, lit) },
                { "Wood", Ensure("Tut_Wood", WoodColor, lit) },
                { "Fabric", Ensure("Tut_Fabric", FabricColor, lit) },
                { "Metal", Ensure("Tut_Metal", MetalColor, lit) },
                { "Dark", Ensure("Tut_Dark", DarkColor, lit) },
                { "Ear", Ensure("Tut_Ear", EarColor, lit) },
                { "Bulb", Ensure("Tut_Bulb", new Color(0.26f, 0.28f, 0.33f), lit) },

                // Conductors and terminals stay unlit so they read at full colour across a dark room.
                { "Brass", Ensure("Tut_Brass", Brass, unlit) },
                { "Silver", Ensure("Tut_Silver", Silver, unlit) },
                { "Green", Ensure("Tut_Green", GroundGreen, unlit) },
                { "Slot", Ensure("Tut_Slot", Ink, unlit) },
                { "Guide", Ensure("Tut_Guide", Amber, unlit) },
                { "Spark", Ensure("Tut_Spark", SparkColor, unlit) },
                { "Wire", Ensure("Tut_Wire", Color.white, vertexColored) }
            };
        }

        private static Material Ensure(string name, Color color, Shader shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.08f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        // -- The house shell -----------------------------------------------------------------------

        private static void BuildShell(Transform root, List<string> log)
        {
            var shell = new GameObject("Shell").transform;
            shell.SetParent(root, false);

            Box(shell, "Yard", new Vector3(Width * 0.5f, -0.06f, Depth * 0.5f), new Vector3(34f, 0.12f, 30f), materials["Yard"], true);
            Box(shell, "Floor", new Vector3(Width * 0.5f, -0.05f, Depth * 0.5f), new Vector3(Width, 0.10f, Depth), materials["Floor"], true);
            Box(shell, "Ceiling", new Vector3(Width * 0.5f, WallHeight + 0.06f, Depth * 0.5f), new Vector3(Width, 0.12f, Depth), materials["Ceiling"], true);
            Box(shell, "Roof", new Vector3(Width * 0.5f, WallHeight + 0.24f, Depth * 0.5f), new Vector3(Width + 0.9f, 0.20f, Depth + 0.9f), materials["Roof"], true);
            // Named so the footstep ray can tell boards from concrete.
            Box(shell, "Floor_Bedroom", new Vector3(BedroomX * 0.5f, 0.005f, (PartitionZ + Depth) * 0.5f), new Vector3(BedroomX, 0.02f, Depth - PartitionZ), materials["Wood"], true);
            Box(shell, "Stoop", new Vector3(3.80f, -0.04f, -0.55f), new Vector3(1.9f, 0.14f, 1.1f), materials["Floor"], true);

            // Exterior: front door and a sala window south, back door north, windows east and west.
            Wall(shell, "Wall_South", new Vector3(0f, 0f, 0f), new Vector3(Width, 0f, 0f), materials["Concrete"],
                Opening.Door(3.20f, 4.40f), Opening.Window(6.20f, 7.60f));
            Wall(shell, "Wall_North", new Vector3(0f, 0f, Depth), new Vector3(Width, 0f, Depth), materials["Concrete"],
                Opening.Door(9.40f, 10.60f));
            Wall(shell, "Wall_West", new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, Depth), materials["Concrete"],
                Opening.Window(6.00f, 7.20f));
            Wall(shell, "Wall_East", new Vector3(Width, 0f, 0f), new Vector3(Width, 0f, Depth), materials["Concrete"],
                Opening.Window(1.60f, 2.80f));

            // Interior partitions, all doorless openings so movement is easy.
            Wall(shell, "Wall_SalaKitchen", new Vector3(PartitionX, 0f, 0f), new Vector3(PartitionX, 0f, PartitionZ), materials["Concrete"],
                Opening.Door(3.40f, 4.40f));
            Wall(shell, "Wall_Back", new Vector3(0f, 0f, PartitionZ), new Vector3(Width, 0f, PartitionZ), materials["Concrete"],
                Opening.Door(1.40f, 2.60f), Opening.Door(6.20f, 7.40f));
            Wall(shell, "Wall_BedroomService", new Vector3(BedroomX, 0f, PartitionZ), new Vector3(BedroomX, 0f, Depth), materials["Concrete"]);

            RoomLabel(root, "SALA", new Vector3(2.2f, 2.35f, 4.86f));
            RoomLabel(root, "KITCHEN", new Vector3(10.0f, 2.35f, 4.86f));
            RoomLabel(root, "BEDROOM", new Vector3(2.0f, 2.35f, 5.14f));
            RoomLabel(root, "SERVICE AREA", new Vector3(9.0f, 2.35f, 5.14f));

            log.Add($"House shell: {Width}m x {Depth}m bungalow — sala, kitchen, bedroom, service area, ceiling on, 4 windows.");
        }

        /// <summary>Builds one wall from a to b, leaving the given openings.</summary>
        private static void Wall(Transform parent, string name, Vector3 a, Vector3 b, Material material, params Opening[] openings)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);

            Vector3 delta = b - a;
            float length = delta.magnitude;
            Vector3 dir = delta / length;
            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);

            var sorted = new List<Opening>(openings);
            sorted.Sort((x, y) => x.From.CompareTo(y.From));

            float cursor = 0f;
            int index = 0;
            foreach (var opening in sorted)
            {
                if (opening.From > cursor + 0.001f)
                {
                    Slab(group, $"Solid_{index++}", a, dir, rotation, cursor, opening.From, 0f, WallHeight, material);
                }

                if (opening.Bottom > 0.001f)
                {
                    Slab(group, $"Sill_{index++}", a, dir, rotation, opening.From, opening.To, 0f, opening.Bottom, material);
                }

                if (opening.Top < WallHeight - 0.001f)
                {
                    Slab(group, $"Lintel_{index++}", a, dir, rotation, opening.From, opening.To, opening.Top, WallHeight, material);
                }

                cursor = opening.To;
            }

            if (cursor < length - 0.001f)
            {
                Slab(group, $"Solid_{index}", a, dir, rotation, cursor, length, 0f, WallHeight, material);
            }
        }

        private static void Slab(Transform parent, string name, Vector3 origin, Vector3 dir, Quaternion rotation, float from, float to, float bottom, float top, Material material)
        {
            float length = to - from;
            if (length <= 0.001f || top - bottom <= 0.001f)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = origin + dir * (from + length * 0.5f) + Vector3.up * (bottom + (top - bottom) * 0.5f);
            go.transform.rotation = rotation;
            go.transform.localScale = new Vector3(WallThickness, top - bottom, length);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        // -- Furniture ------------------------------------------------------------------------------

        private static void BuildFurniture(Transform root)
        {
            var props = new GameObject("Furniture").transform;
            props.SetParent(root, false);

            // Sala — the room being fixed. Kept clear along the walk from the door to the switch.
            Box(props, "Sofa", new Vector3(1.30f, 0.34f, 1.20f), new Vector3(0.95f, 0.55f, 2.10f), materials["Fabric"], true);
            Box(props, "SofaBack", new Vector3(0.85f, 0.62f, 1.20f), new Vector3(0.22f, 0.65f, 2.10f), materials["Fabric"], true);
            Box(props, "LowTable", new Vector3(2.60f, 0.21f, 1.20f), new Vector3(0.70f, 0.42f, 1.30f), materials["Wood"], true);
            Box(props, "TVStand", new Vector3(4.30f, 0.28f, 0.55f), new Vector3(1.40f, 0.55f, 0.45f), materials["Wood"], true);
            Box(props, "TV", new Vector3(4.30f, 0.86f, 0.55f), new Vector3(1.10f, 0.62f, 0.12f), materials["Dark"], true);
            Fan(props, "SalaFan", new Vector3(6.90f, 0f, 1.10f));
            Box(props, "Picture", new Vector3(0.13f, 1.75f, 3.40f), new Vector3(0.05f, 0.52f, 0.40f), materials["Wood"], false);

            // Kitchen — along the east wall, under the window.
            Box(props, "Counter", new Vector3(11.35f, 0.44f, 2.40f), new Vector3(0.65f, 0.88f, 3.20f), materials["Wood"], true);
            Cylinder(props, "RiceCooker", new Vector3(11.30f, 1.02f, 1.40f), new Vector3(0.32f, 0.14f, 0.32f), materials["Metal"]);
            Box(props, "Fridge", new Vector3(8.75f, 0.85f, 4.35f), new Vector3(0.72f, 1.70f, 0.68f), materials["Metal"], true);
            Box(props, "KitchenTable", new Vector3(9.60f, 0.38f, 1.60f), new Vector3(1.10f, 0.75f, 0.80f), materials["Wood"], true);

            // Bedroom.
            Box(props, "Bed", new Vector3(1.30f, 0.27f, 6.60f), new Vector3(1.60f, 0.52f, 2.00f), materials["Fabric"], true);
            Box(props, "Pillow", new Vector3(1.30f, 0.58f, 7.35f), new Vector3(1.20f, 0.14f, 0.40f), materials["Ceiling"], false);
            Box(props, "Cabinet", new Vector3(4.40f, 0.90f, 6.20f), new Vector3(0.55f, 1.80f, 1.20f), materials["Wood"], true);
            Fan(props, "BedroomFan", new Vector3(3.90f, 0f, 7.60f));

            // Service area — laundry and shelving, clear of the panel.
            Box(props, "UtilityShelf", new Vector3(5.55f, 0.90f, 6.60f), new Vector3(0.50f, 1.80f, 1.40f), materials["Wood"], true);
            Cylinder(props, "LaundryBasket", new Vector3(6.60f, 0.28f, 7.50f), new Vector3(0.60f, 0.28f, 0.60f), materials["Wood"]);
            Box(props, "Laundry", new Vector3(6.60f, 0.58f, 7.50f), new Vector3(0.52f, 0.22f, 0.52f), materials["Fabric"], false);
            Box(props, "WashBasin", new Vector3(11.30f, 0.45f, 7.40f), new Vector3(0.70f, 0.90f, 0.90f), materials["Metal"], true);
        }

        private static void Fan(Transform parent, string name, Vector3 basePosition)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = basePosition;
            Cylinder(root, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.34f, 0.03f, 0.34f), materials["Dark"]);
            Cylinder(root, "Pole", new Vector3(0f, 0.45f, 0f), new Vector3(0.06f, 0.45f, 0.06f), materials["Metal"]);
            Cylinder(root, "Head", new Vector3(0f, 0.95f, 0f), new Vector3(0.46f, 0.06f, 0.46f), materials["Dark"]);
        }

        // -- Electrical fittings ---------------------------------------------------------------------

        private static Transform BuildDistributionBox(Transform parent, List<string> log)
        {
            var coverParts = new HashSet<string> { "Cube.003", "Cylinder.004", "Cylinder.006", "Cylinder.007", "Cylinder.008" };
            var mount = MountModel(parent, "DistributionBox", BoxAsset, BoxPos, Vector3.zero, 0.62f, out _, null, coverParts);
            if (mount == null)
            {
                log.Add("WARNING: DistributionBox.glb could not be loaded.");
                return null;
            }

            var handle = FindDeep(mount.transform, "Cylinder.002");
            if (handle != null)
            {
                var handleRenderer = FirstRenderer(handle);
                // The panel must face into the service area, whichever way the importer put it.
                if (handleRenderer != null && handleRenderer.bounds.center.z > MeasureBounds(mount).center.z)
                {
                    mount.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            Transform pivot = null;
            if (handle != null)
            {
                var handleRenderer = FirstRenderer(handle);
                pivot = new GameObject("BreakerPivot").transform;
                pivot.SetParent(handle.parent, false);
                pivot.position = handleRenderer != null ? handleRenderer.bounds.center : handle.position;
                pivot.rotation = Quaternion.identity;
                handle.SetParent(pivot, true);
                log.Add("Breaker handle bound to the model's own toggle geometry (Cylinder.002).");
            }

            var bounds = handle != null && FirstRenderer(handle) != null
                ? FirstRenderer(handle).bounds
                : new Bounds(BoxPos, Vector3.one * 0.2f);

            var target = MakeTarget(parent, TutorialMission.TargetBreaker, "the breaker", TargetKind.Breaker,
                bounds.center + new Vector3(0f, 0f, -0.06f),
                new Vector3(Mathf.Max(bounds.size.x, 0.16f) + 0.06f, 0.14f, 0.16f),
                new Vector2(Mathf.Max(bounds.size.x, 0.18f) + 0.12f, 0.22f));
            target.ConfigureNode("BRK", NodeType.Protection, TerminalPolarity.Unspecified, false, 0f, 15f);

            WorldLabel(parent, "Label_Panel", new Vector3(BoxPos.x, BoxPos.y + 0.48f, BoxPos.z - 0.22f), "PANEL", null, TextMuted, 40);
            return pivot;
        }

        private static Transform BuildSwitchDevice(Transform parent, List<string> log)
        {
            var keep = new HashSet<string> { "Wall_Plate", "Switch", "Screw_002", "Screw_003" };
            var mount = MountModel(parent, "SwitchDevice", SwitchAsset, SwitchPos, new Vector3(-90f, 180f, 0f), 0.42f, out Bounds deviceBounds, keep);
            if (mount == null)
            {
                log.Add("WARNING: LightSwitchOutlet_A.glb could not be loaded.");
                return null;
            }

            log.Add($"Switch: single-gang plate on the sala wall beside the service doorway, {SwitchPos.y:F2} m high.");

            var paddle = FindDeep(mount.transform, "Switch");
            Transform rockerPivot = null;
            if (paddle != null)
            {
                var paddleRenderer = FirstRenderer(paddle);
                rockerPivot = new GameObject("RockerPivot").transform;
                rockerPivot.SetParent(paddle.parent, false);
                rockerPivot.position = paddleRenderer != null ? paddleRenderer.bounds.center : paddle.position;
                rockerPivot.rotation = Quaternion.identity;
                paddle.SetParent(rockerPivot, true);

                MakeTarget(parent, TutorialMission.TargetRocker, "the light switch", TargetKind.Rocker,
                    (paddleRenderer != null ? paddleRenderer.bounds.center : paddle.position) + new Vector3(0f, 0f, -0.05f),
                    new Vector3(0.16f, 0.24f, 0.12f), new Vector2(0.24f, 0.34f));
            }

            float half = deviceBounds.size.x * 0.5f;
            float rightX = SwitchPos.x + half + 0.11f;
            float leftX = SwitchPos.x - half - 0.11f;
            float bottomY = SwitchPos.y - deviceBounds.size.y * 0.5f - 0.10f;
            float faceZ = SwitchPos.z - 0.05f;

            Box(parent, "Ear_Right", new Vector3(rightX, SwitchPos.y, SwitchPos.z + 0.02f), new Vector3(0.22f, 0.36f, 0.08f), materials["Ear"], false);
            Box(parent, "Ear_Left", new Vector3(leftX, SwitchPos.y, SwitchPos.z + 0.02f), new Vector3(0.22f, 0.36f, 0.08f), materials["Ear"], false);
            Box(parent, "Ear_Bottom", new Vector3(SwitchPos.x, bottomY, SwitchPos.z + 0.02f), new Vector3(0.26f, 0.14f, 0.08f), materials["Ear"], false);

            MakeScrew(parent, TutorialMission.ScrewLine, "the brass LINE screw", new Vector3(rightX, SwitchPos.y + 0.10f, faceZ), materials["Brass"], Brass)
                .ConfigureNode("SW_IN", NodeType.Terminal, TerminalPolarity.Phase);
            MakeScrew(parent, TutorialMission.ScrewLoad, "the brass screw that feeds the light", new Vector3(rightX, SwitchPos.y - 0.10f, faceZ), materials["Brass"], Brass)
                .ConfigureNode("SW_OUT", NodeType.Terminal, TerminalPolarity.Phase);
            MakeScrew(parent, TutorialMission.ScrewNeutral, "the silver screw", new Vector3(leftX, SwitchPos.y, faceZ), materials["Silver"], Silver)
                .ConfigureNode("OUT_NEU", NodeType.Terminal, TerminalPolarity.Neutral);
            MakeScrew(parent, TutorialMission.ScrewGround, "the green ground screw", new Vector3(SwitchPos.x, bottomY, faceZ), materials["Green"], GroundGreen)
                .ConfigureNode("FIX_GND", NodeType.Terminal, TerminalPolarity.Ground);

            WorldLabel(parent, "Label_Line", new Vector3(rightX + 0.30f, SwitchPos.y + 0.10f, faceZ - 0.06f), "LINE", "brass", Brass, 30);
            WorldLabel(parent, "Label_Load", new Vector3(rightX + 0.30f, SwitchPos.y - 0.10f, faceZ - 0.06f), "TO LIGHT", "brass", Brass, 30);
            WorldLabel(parent, "Label_Neu", new Vector3(leftX - 0.30f, SwitchPos.y, faceZ - 0.06f), "NEUTRAL", "silver", Silver, 30);
            WorldLabel(parent, "Label_Gnd", new Vector3(SwitchPos.x + 0.34f, bottomY, faceZ - 0.06f), "GROUND", "green", GroundGreen, 30);

            return rockerPivot;
        }

        private static System.Tuple<Renderer, Light> BuildLamp(Transform parent)
        {
            var root = new GameObject("SalaLight").transform;
            root.SetParent(parent, false);
            root.position = LampPos;

            Box(root, "Canopy", new Vector3(0f, 0.26f, 0f), new Vector3(0.30f, 0.05f, 0.30f), materials["Ear"], false);
            Cylinder(root, "Cord", new Vector3(0f, 0.16f, 0f), new Vector3(0.02f, 0.10f, 0.02f), materials["Dark"]);

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Bulb";
            bulb.transform.SetParent(root, false);
            bulb.transform.localScale = Vector3.one * 0.20f;
            var bulbRenderer = bulb.GetComponent<MeshRenderer>();
            bulbRenderer.sharedMaterial = materials["Bulb"];
            Object.DestroyImmediate(bulb.GetComponent<Collider>());

            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.55f);
            light.intensity = 0f;
            light.range = 11f;
            light.shadows = LightShadows.Soft;
            light.enabled = false;

            var target = MakeTarget(parent, TutorialMission.TargetLamp, "the light fitting", TargetKind.Lamp,
                LampPos + new Vector3(0f, 0f, -0.02f), new Vector3(0.28f, 0.28f, 0.28f), new Vector2(0.38f, 0.38f));
            target.ConfigureNode("LAMP", NodeType.Device, TerminalPolarity.Unspecified, false, 2f);

            return System.Tuple.Create((Renderer)bulbRenderer, light);
        }

        private static void BuildHiddenNodes(Transform parent)
        {
            HiddenNode(parent, "NODE_BUS_L", "BUS_L", NodeType.PanelBusbar, TerminalPolarity.Phase, true, BoxPos + new Vector3(0f, 0.10f, 0.08f));
            HiddenNode(parent, "NODE_BUS_N", "BUS_N", NodeType.PanelBusbar, TerminalPolarity.Neutral, false, BoxPos + new Vector3(0f, 0f, 0.08f));
            HiddenNode(parent, "NODE_BUS_G", "BUS_G", NodeType.PanelBusbar, TerminalPolarity.Ground, false, BoxPos + new Vector3(0f, -0.10f, 0.08f));
            HiddenNode(parent, "NODE_ENCL", "ENCL", NodeType.Terminal, TerminalPolarity.Unspecified, false, SwitchPos + new Vector3(0f, 0f, 0.08f));
        }

        private static void HiddenNode(Transform parent, string id, string nodeId, NodeType type, TerminalPolarity polarity, bool source, Vector3 position)
        {
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var target = go.AddComponent<MissionTarget>();
            target.Configure(id, nodeId, TargetKind.Hidden, ToolKind.Hands, go.transform, null, null, Color.white);
            target.ConfigureNode(nodeId, type, polarity, source);
            targets.Add(target);
        }

        // -- Conductors, routed the way they really run ----------------------------------------------

        private static void BuildConductors(Transform parent, List<string> log)
        {
            var run = new GameObject("Wiring").transform;
            run.SetParent(parent, false);

            float panelX = BoxPos.x;
            float panelZ = BoxPos.z - 0.10f;
            float wallZ = PartitionZ - 0.14f;   // the sala face of the back wall
            float dropX = SwitchPos.x - 0.75f;  // drops hang clear of the device and the doorway

            // Hot: panel -> up the service-area wall -> along the ceiling -> down to the switch.
            MakeConductor(run, TutorialMission.WireBlack, "the black wire (hot)", HotRed, new[]
            {
                new Vector3(panelX, BoxPos.y + 0.24f, panelZ),
                new Vector3(panelX, CeilingRun, panelZ),
                new Vector3(panelX, CeilingRun, wallZ),
                new Vector3(dropX, CeilingRun, wallZ),
                new Vector3(dropX, SwitchPos.y + 0.30f, wallZ)
            }, new Vector3(dropX, SwitchPos.y + 0.12f, wallZ - 0.08f));

            // Ground: same run, one notch below and beside so the three read apart.
            MakeConductor(run, TutorialMission.WireGround, "the ground wire", GroundGreen, new[]
            {
                new Vector3(panelX + 0.14f, BoxPos.y + 0.24f, panelZ),
                new Vector3(panelX + 0.14f, CeilingRun - 0.14f, panelZ),
                new Vector3(panelX + 0.14f, CeilingRun - 0.14f, wallZ),
                new Vector3(dropX - 0.44f, CeilingRun - 0.14f, wallZ),
                new Vector3(dropX - 0.44f, SwitchPos.y + 0.30f, wallZ)
            }, new Vector3(dropX - 0.44f, SwitchPos.y + 0.12f, wallZ - 0.08f));

            // Neutral: panel -> ceiling -> straight to the lamp. It never reaches the switch.
            MakeConductor(run, TutorialMission.WireWhite, "the white wire (neutral)", NeutralWhite, new[]
            {
                new Vector3(panelX - 0.14f, BoxPos.y + 0.24f, panelZ),
                new Vector3(panelX - 0.14f, CeilingRun - 0.28f, panelZ),
                new Vector3(panelX - 0.14f, CeilingRun - 0.28f, LampPos.z),
                new Vector3(LampPos.x + 0.62f, CeilingRun - 0.28f, LampPos.z)
            }, new Vector3(LampPos.x + 0.46f, LampPos.y + 0.10f, LampPos.z));

            // Switch leg: lamp -> ceiling -> down to the switch.
            MakeConductor(run, TutorialMission.WireLamp, "the red wire (to the light)", HotRed, new[]
            {
                new Vector3(LampPos.x, LampPos.y + 0.26f, LampPos.z),
                new Vector3(LampPos.x, CeilingRun - 0.42f, LampPos.z),
                new Vector3(LampPos.x, CeilingRun - 0.42f, wallZ),
                new Vector3(dropX - 0.22f, CeilingRun - 0.42f, wallZ),
                new Vector3(dropX - 0.22f, SwitchPos.y + 0.30f, wallZ)
            }, new Vector3(dropX - 0.22f, SwitchPos.y + 0.12f, wallZ - 0.08f));

            log.Add("Conductors routed panel -> wall -> ceiling -> switch, with the neutral carried through to the lamp.");
        }

        private static void MakeConductor(Transform parent, string id, string label, Color color, Vector3[] routePoints, Vector3 restPosition)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);

            var waypoints = new Transform[routePoints.Length];
            for (int i = 0; i < routePoints.Length; i++)
            {
                var point = new GameObject($"P{i}").transform;
                point.SetParent(root.transform, false);
                point.position = routePoints[i];
                waypoints[i] = point;
            }

            var rest = new GameObject("Rest").transform;
            rest.SetParent(root.transform, false);
            rest.position = restPosition;

            var body = new GameObject("Body").AddComponent<LineRenderer>();
            body.transform.SetParent(root.transform, false);
            SetUpLine(body, color, 0.028f);

            var bare = new GameObject("Bare").AddComponent<LineRenderer>();
            bare.transform.SetParent(root.transform, false);
            SetUpLine(bare, Copper, 0.024f);
            bare.gameObject.SetActive(false);

            var tip = new GameObject("Tip").transform;
            tip.SetParent(root.transform, false);
            tip.position = restPosition;
            var tipCollider = tip.gameObject.AddComponent<BoxCollider>();
            tipCollider.size = new Vector3(0.13f, 0.13f, 0.13f);

            var frame = GuideFrame(tip, new Vector2(0.22f, 0.22f), 0f);
            var target = tip.gameObject.AddComponent<MissionTarget>();
            target.Configure(id, label, TargetKind.Conductor, ToolKind.Hands, tip, frame, new[] { (Renderer)body }, color);
            targets.Add(target);

            var wire = root.AddComponent<MissionWire>();
            wire.Configure(waypoints, rest, tip, tip, tipCollider, body, bare, color, label, 0.028f);
            wires.Add(wire);
        }

        private static void SetUpLine(LineRenderer line, Color color, float width)
        {
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 3;
            line.numCornerVertices = 3;
            line.widthMultiplier = width;
            line.sharedMaterial = materials["Wire"];
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        // -- Player -----------------------------------------------------------------------------------

        private static ToolBelt BuildPlayer(TutorialMission mission, TutorialHud hud, ExplainMode explain, List<string> log)
        {
            var player = new GameObject(PlayerRootName);
            player.transform.position = PlayerStart;
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.80f;
            controller.radius = 0.30f;
            controller.center = new Vector3(0f, 0f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.25f;

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraGo.transform.SetParent(player.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 0.70f, 0f); // eye height 1.6 m off the floor
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;

            var playerController = player.AddComponent<PlayerController>();
            playerController.Configure(cameraGo.transform);

            var input = cameraGo.AddComponent<MissionInput>();

            // Held tools sit in the bottom-right of the view, lit by a tiny lamp that reaches no
            // further than the learner's own hands.
            var handLight = new GameObject("Headlamp").AddComponent<Light>();
            handLight.transform.SetParent(cameraGo.transform, false);
            handLight.transform.localPosition = new Vector3(0.10f, -0.06f, 0.15f);
            handLight.type = LightType.Point;
            handLight.color = new Color(1f, 0.95f, 0.88f);
            handLight.intensity = 2.4f;
            handLight.range = 3.2f;
            handLight.shadows = LightShadows.None;

            var slots = new[]
            {
                MakeBeltSlot(cameraGo.transform, ToolKind.Screwdriver, "flat-head", FlatDriverAsset, new Vector3(18f, 0f, 26f), 0.17f, log),
                MakeBeltSlot(cameraGo.transform, ToolKind.PhillipsScrewdriver, "Phillips", PhillipsAsset, new Vector3(18f, 0f, 26f), 0.17f, log),
                MakeBeltSlot(cameraGo.transform, ToolKind.WireCutter, "wire cutter", CutterAsset, new Vector3(14f, 200f, 30f), 0.16f, log),
                MakeBeltSlot(cameraGo.transform, ToolKind.Pliers, "pliers", PliersAsset, new Vector3(14f, 0f, 30f), 0.16f, log),
                MakeBeltSlot(cameraGo.transform, ToolKind.Multimeter, "multimeter", MeterAsset, new Vector3(-14f, 200f, 8f), 0.15f, log)
            };

            var belt = player.AddComponent<ToolBelt>();
            belt.Configure(mission, hud, slots);
            input.Configure(mission, hud, playerController, belt, explain);

            // Footsteps live on the player, driven by distance rather than by a clock.
            var stepSource = player.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0f;
            player.AddComponent<FootstepAudio>().Configure(
                stepSource,
                new[] { "sfx_footstep_concrete_1", "sfx_footstep_concrete_2", "sfx_footstep_concrete_3", "sfx_footstep_concrete_4" },
                new[] { "sfx_footstep_wood_1", "sfx_footstep_wood_2" },
                "Bedroom");
            log.Add("First-person player: CharacterController at 1.6 m eye height, 2.5 m/s walk, 5-slot tool belt, keyboard-only UI.");
            return belt;
        }

        private static BeltSlot MakeBeltSlot(Transform cameraTransform, ToolKind tool, string label, string assetPath, Vector3 euler, float size, List<string> log)
        {
            var slot = new BeltSlot { Tool = tool, Label = label };
            var mount = MountModel(cameraTransform, "View_" + tool, assetPath, Vector3.zero, euler, size, out _, null);
            if (mount == null)
            {
                log.Add($"WARNING: {assetPath} could not be loaded — belt slot '{label}' has no model.");
                return slot;
            }

            mount.transform.localPosition = new Vector3(0.30f, -0.23f, 0.52f);
            foreach (var collider in mount.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collider);
            }

            mount.SetActive(false);
            slot.ViewModel = mount.transform;
            return slot;
        }

        // -- Audio ------------------------------------------------------------------------------

        private const string SfxFolder = "Assets/Audio/SFX";
        private const string AmbienceFolder = "Assets/Audio/Ambience";
        private const string MixerPath = "Assets/_CircuiTrain/Audio/CircuiTrainMixer.mixer";

        /// <summary>
        /// Applies the import settings the brief asks for: one-shots decompressed and mono so they
        /// fire without a hitch, ambience streamed so five looping beds do not sit in memory.
        /// </summary>
        private static void ApplyAudioImportSettings(List<string> log)
        {
            int sfx = ConfigureClips(SfxFolder, AudioClipLoadType.DecompressOnLoad);
            int ambience = ConfigureClips(AmbienceFolder, AudioClipLoadType.Streaming);
            log.Add($"Audio import: {sfx} SFX (Decompress On Load, mono), {ambience} ambience (Streaming, mono " +
                    "except amb_night_crickets_loop which stays stereo). " +
                    "Looping is set on the AudioSources — AudioImporter has no loop flag.");
        }

        /// <summary>Clips that must keep their channels. A stereo field recording is stereo on purpose.</summary>
        private static readonly HashSet<string> KeepStereo = new HashSet<string> { "amb_night_crickets_loop" };

        private static int ConfigureClips(string folder, AudioClipLoadType loadType)
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                var settings = importer.defaultSampleSettings;
                settings.loadType = loadType;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = !KeepStereo.Contains(System.IO.Path.GetFileNameWithoutExtension(path));
                importer.loadInBackground = loadType == AudioClipLoadType.Streaming;
                importer.SaveAndReimport();

                // The files are regenerated in place, so the cached import can be stale even when
                // the settings have not changed. Force the bytes to be read again.
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }

            return count;
        }

        /// <summary>
        /// Builds Master > SFX / Ambience / UI. There is no public API for authoring a mixer, so
        /// this goes through the editor's own controller type; if that ever changes the scene still
        /// works, it just runs unrouted.
        /// </summary>
        private static AudioMixerGroup[] EnsureMixer(List<string> log)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null)
            {
                ExposeAmbienceVolume(existing, log);
                return FindGroups(existing);
            }

            try
            {
                if (!AssetDatabase.IsValidFolder("Assets/_CircuiTrain/Audio"))
                {
                    AssetDatabase.CreateFolder("Assets/_CircuiTrain", "Audio");
                }

                var controllerType = System.Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
                var create = controllerType.GetMethod("CreateMixerControllerAtPath",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                create.Invoke(null, new object[] { MixerPath });

                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                object controller = mixer;
                var masterProperty = controllerType.GetProperty("masterGroup",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var master = masterProperty.GetValue(controller);

                var newGroup = controllerType.GetMethod("CreateNewGroup",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var addChild = controllerType.GetMethod("AddChildToParent",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                foreach (var name in new[] { "SFX", "Ambience", "UI" })
                {
                    var group = newGroup.Invoke(controller, new object[] { name, true });
                    addChild.Invoke(controller, new[] { group, master });
                }

                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(MixerPath);
                log.Add("AudioMixer created: Master > SFX, Ambience, UI.");
                var built = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                ExposeAmbienceVolume(built, log);
                return FindGroups(built);
            }
            catch (System.Exception exception)
            {
                log.Add("WARNING: could not author the AudioMixer (" + exception.GetType().Name + "). " +
                        "Sources run unrouted; ducking and master volume are handled in code either way.");
                return new AudioMixerGroup[3];
            }
        }

        /// <summary>
        /// Binds the Ambience group's volume to a named parameter so the duck — and any trim — can
        /// happen at the group instead of on the individual sources.
        /// </summary>
        private static void ExposeAmbienceVolume(AudioMixer mixer, List<string> log)
        {
            try
            {
                var group = FirstGroup(mixer, "Ambience");
                if (group == null)
                {
                    return;
                }

                var controllerType = System.Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
                var groupType = System.Type.GetType("UnityEditor.Audio.AudioMixerGroupController, UnityEditor");
                var pathType = System.Type.GetType("UnityEditor.Audio.AudioGroupParameterPath, UnityEditor");
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public |
                                                           System.Reflection.BindingFlags.NonPublic |
                                                           System.Reflection.BindingFlags.Instance;

                var exposedProperty = controllerType.GetProperty("exposedParameters", any);
                var already = (System.Array)exposedProperty.GetValue(mixer);
                foreach (var entry in already)
                {
                    var nameField = entry.GetType().GetField("name");
                    if ((string)nameField.GetValue(entry) == AudioDirector.AmbienceParameter)
                    {
                        return;
                    }
                }

                var guid = groupType.GetMethod("GetGUIDForVolume", any).Invoke(group, null);
                var path = System.Activator.CreateInstance(pathType, group, guid);
                controllerType.GetMethod("AddExposedParameter", any).Invoke(mixer, new[] { path });

                // AddExposedParameter names it for us; rename it to something we can call by hand.
                var parameters = (System.Array)exposedProperty.GetValue(mixer);
                for (int i = 0; i < parameters.Length; i++)
                {
                    var entry = parameters.GetValue(i);
                    var guidField = entry.GetType().GetField("guid");
                    if (!guidField.GetValue(entry).Equals(guid))
                    {
                        continue;
                    }

                    entry.GetType().GetField("name").SetValue(entry, AudioDirector.AmbienceParameter);
                    parameters.SetValue(entry, i);
                    break;
                }

                exposedProperty.SetValue(mixer, parameters);
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
                log.Add($"Ambience group volume exposed as '{AudioDirector.AmbienceParameter}' — ducking and trim happen there.");
            }
            catch (System.Exception exception)
            {
                log.Add("WARNING: could not expose the Ambience group volume (" + exception.GetType().Name +
                        "). Ducking will have no effect until it is exposed by hand in the Audio Mixer window.");
            }
        }

        private static AudioMixerGroup[] FindGroups(AudioMixer mixer)
        {
            var groups = new AudioMixerGroup[3];
            if (mixer == null)
            {
                return groups;
            }

            groups[0] = FirstGroup(mixer, "SFX");
            groups[1] = FirstGroup(mixer, "Ambience");
            groups[2] = FirstGroup(mixer, "UI");
            return groups;
        }

        private static AudioMixerGroup FirstGroup(AudioMixer mixer, string name)
        {
            var found = mixer.FindMatchingGroups(name);
            return found != null && found.Length > 0 ? found[0] : null;
        }

        private static void BuildAudio(Transform house, TutorialMission mission, TutorialHud hud, ToolBelt belt, List<string> log)
        {
            ApplyAudioImportSettings(log);
            var groups = EnsureMixer(log);

            var root = new GameObject("Audio").transform;
            root.SetParent(house, false);

            var clips = new List<AudioClip>();
            foreach (var folder in new[] { SfxFolder, AmbienceFolder })
            {
                foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                    if (clip != null)
                    {
                        clips.Add(clip);
                    }
                }
            }

            var sfxSource = Bus(root, "Bus_SFX", groups[0]);
            var uiSource = Bus(root, "Bus_UI", groups[2]);

            var ambience = new List<AudioSource>();

            // The three night beds are real field recordings, already balanced against each other,
            // so every one of them runs at unity and the mix is set at the Ambience group.
            ambience.Add(Loop(root, "Amb_Crickets", "amb_night_crickets_loop", Vector3.zero, 0f, 0f, groups[1], 1f));
            ambience.Add(Loop(root, "Amb_Muffled", "amb_night_muffled_loop", Vector3.zero, 0f, 0f, groups[1], 1f));

            var windows = new[]
            {
                new Vector3(6.90f, 1.45f, 0.10f),
                new Vector3(Width - 0.10f, 1.45f, 2.20f),
                new Vector3(0.10f, 1.45f, 6.60f)
            };
            for (int i = 0; i < windows.Length; i++)
            {
                ambience.Add(Loop(root, "Amb_Night_" + i, "amb_night_outside_loop", windows[i], 1f, 6f, groups[1], 1f));
            }

            // Older beds from before the field recordings arrived; kept, but well underneath them.
            ambience.Add(Loop(root, "Amb_RoomTone", "amb_room_tone_loop", Vector3.zero, 0f, 0f, groups[1], 0.10f));
            ambience.Add(Loop(root, "Amb_Street", "amb_street_distant_loop", Vector3.zero, 0f, 0f, groups[1], 0.06f));

            // Motors: these two answer to the breaker.
            var fridge = Loop(root, "Amb_Refrigerator", "amb_refrigerator_loop", new Vector3(8.75f, 0.85f, 4.35f), 1f, 5f, groups[1], 0.20f);
            fridge.gameObject.AddComponent<ApplianceAudio>().Configure(mission, 0.20f);
            ambience.Add(fridge);

            var fan = Loop(root, "Amb_Fan", "amb_electric_fan_loop", new Vector3(6.90f, 0.95f, 1.10f), 1f, 5f, groups[1], 0.20f);
            fan.gameObject.AddComponent<ApplianceAudio>().Configure(mission, 0.20f);
            ambience.Add(fan);

            var mixerAsset = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var director = root.gameObject.AddComponent<AudioDirector>();
            director.Configure(mission, hud, sfxSource, uiSource, clips.ToArray(), mixerAsset, 0f);
            log.Add($"Audio: {clips.Count} clips, {ambience.Count} ambience beds at unity on the group, " +
                    "fridge and fan tied to the breaker.");
        }

        private static AudioSource Bus(Transform parent, string name, AudioMixerGroup group)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        private static AudioSource Loop(Transform parent, string name, string clipName, Vector3 position, float spatial, float range, AudioMixerGroup group, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var source = go.AddComponent<AudioSource>();
            source.clip = LoadClip(clipName);
            source.loop = true;
            source.playOnAwake = spatial < 0.5f;
            source.spatialBlend = spatial;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.5f;
            source.maxDistance = range > 0f ? range : 500f;
            source.volume = volume;
            source.outputAudioMixerGroup = group;
            return source;
        }

        private static AudioClip LoadClip(string clipName)
        {
            foreach (var folder in new[] { SfxFolder, AmbienceFolder })
            {
                foreach (var guid in AssetDatabase.FindAssets(clipName + " t:AudioClip", new[] { folder }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                    if (clip != null && clip.name == clipName)
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        // -- Lighting ------------------------------------------------------------------------------

        private static void ApplyEveningLighting(List<string> log)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.115f, 0.155f);
            RenderSettings.fog = false;

            var moon = Object.FindAnyObjectByType<Light>();
            foreach (var candidate in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (candidate.type == LightType.Directional)
                {
                    moon = candidate;
                    break;
                }
            }

            if (moon == null || moon.type != LightType.Directional)
            {
                moon = new GameObject("Moonlight").AddComponent<Light>();
                moon.type = LightType.Directional;
            }

            moon.gameObject.name = "Moonlight";
            moon.color = new Color(0.56f, 0.66f, 1f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;
            // Angled to come in low through the south and east windows.
            moon.transform.rotation = Quaternion.LookRotation(new Vector3(-0.35f, -0.42f, 0.84f).normalized, Vector3.up);

            log.Add("Interior evening: dim ambient, cool moonlight through the windows, sala lamp off.");
        }

        // -- Building blocks ---------------------------------------------------------------------

        private static MissionTarget MakeScrew(Transform parent, string id, string label, Vector3 position, Material material, Color color)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var head = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            head.transform.localScale = new Vector3(0.075f, 0.014f, 0.075f);
            head.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(head.GetComponent<Collider>());

            var slot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slot.name = "Slot";
            slot.transform.SetParent(root.transform, false);
            slot.transform.localPosition = new Vector3(0f, 0f, -0.016f);
            slot.transform.localScale = new Vector3(0.062f, 0.010f, 0.008f);
            slot.GetComponent<MeshRenderer>().sharedMaterial = materials["Slot"];
            Object.DestroyImmediate(slot.GetComponent<Collider>());

            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.13f, 0.13f, 0.12f);

            var attach = new GameObject("Attach").transform;
            attach.SetParent(root.transform, false);
            attach.localPosition = new Vector3(0f, 0f, -0.03f);

            var frame = GuideFrame(root.transform, new Vector2(0.17f, 0.17f), -0.04f);
            var target = root.AddComponent<MissionTarget>();
            target.Configure(id, label, TargetKind.Screw, ToolKind.Hands, attach, frame, new[] { head.GetComponent<Renderer>() }, color);
            targets.Add(target);
            return target;
        }

        private static MissionTarget MakeTarget(Transform parent, string id, string label, TargetKind kind, Vector3 position, Vector3 colliderSize, Vector2 frameSize)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var collider = root.AddComponent<BoxCollider>();
            collider.size = colliderSize;

            var attach = new GameObject("Attach").transform;
            attach.SetParent(root.transform, false);
            attach.localPosition = new Vector3(0f, 0f, -0.04f);

            var frame = GuideFrame(root.transform, frameSize, -0.05f);
            var target = root.AddComponent<MissionTarget>();
            target.Configure(id, label, kind, ToolKind.Hands, attach, frame, null, Color.white);
            targets.Add(target);
            return target;
        }

        private static Transform GuideFrame(Transform parent, Vector2 size, float z)
        {
            var frame = new GameObject("Guide").transform;
            frame.SetParent(parent, false);
            frame.localPosition = new Vector3(0f, 0f, z);

            const float thickness = 0.016f;
            AddBar(frame, "Top", new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x + thickness, thickness, thickness));
            AddBar(frame, "Bottom", new Vector3(0f, -size.y * 0.5f, 0f), new Vector3(size.x + thickness, thickness, thickness));
            AddBar(frame, "Left", new Vector3(-size.x * 0.5f, 0f, 0f), new Vector3(thickness, size.y, thickness));
            AddBar(frame, "Right", new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(thickness, size.y, thickness));
            frame.gameObject.SetActive(false);
            return frame;
        }

        private static void AddBar(Transform parent, string name, Vector3 localPosition, Vector3 scale)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = localPosition;
            bar.transform.localScale = scale;
            bar.GetComponent<MeshRenderer>().sharedMaterial = materials["Guide"];
            Object.DestroyImmediate(bar.GetComponent<Collider>());
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        private static void Cylinder(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static GameObject MountModel(
            Transform parent,
            string name,
            string assetPath,
            Vector3 position,
            Vector3 euler,
            float targetSize,
            out Bounds finalBounds,
            HashSet<string> keepGroups,
            HashSet<string> dropGroups = null)
        {
            finalBounds = new Bounds(position, Vector3.zero);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null)
            {
                return null;
            }

            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = position;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.transform.SetParent(wrapper.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(euler);
            instance.transform.localScale = Vector3.one;

            if (keepGroups != null || dropGroups != null)
            {
                var doomed = new List<GameObject>();
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    var group = renderer.transform.parent;
                    if (group == null)
                    {
                        continue;
                    }

                    bool unwanted = (keepGroups != null && !keepGroups.Contains(group.name)) ||
                                    (dropGroups != null && dropGroups.Contains(group.name));
                    if (unwanted && !doomed.Contains(group.gameObject))
                    {
                        doomed.Add(group.gameObject);
                    }
                }

                foreach (var group in doomed)
                {
                    Object.DestroyImmediate(group);
                }
            }

            var bounds = MeasureBounds(instance);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y);
            if (largest > 0.0001f)
            {
                instance.transform.localScale = Vector3.one * (targetSize / largest);
            }

            bounds = MeasureBounds(instance);
            instance.transform.position += wrapper.transform.position - bounds.center;
            finalBounds = MeasureBounds(instance);
            return wrapper;
        }

        private static Bounds MeasureBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }

            return null;
        }

        private static Renderer FirstRenderer(Transform root)
        {
            return root == null ? null : root.GetComponentInChildren<Renderer>();
        }

        // -- HUD -------------------------------------------------------------------------------

        private static TutorialHud BuildHud()
        {
            var canvasGo = new GameObject(HudRootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGo.transform;

            // Objective card, top-left.
            var objective = Rect(root, "Objective", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -28f), new Vector2(620f, 268f));
            Fill(objective, PanelFill, 0.93f);
            var stepLabel = Label(Rect(objective, "StepLabel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -18f), new Vector2(568f, 32f)),
                "STEP 1 OF 5", 24, TextAnchor.UpperLeft, Amber);
            stepLabel.fontStyle = FontStyle.Bold;
            Label(Rect(objective, "Text", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -56f), new Vector2(568f, 96f)),
                string.Empty, 29, TextAnchor.UpperLeft, TextPrimary);

            var checklist = Rect(objective, "Checklist", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -156f), new Vector2(568f, 104f));
            for (int i = 0; i < 4; i++)
            {
                Label(Rect(checklist, $"Row{i}", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -i * 27f), new Vector2(568f, 26f)),
                    string.Empty, 21, TextAnchor.UpperLeft, TextMuted);
            }

            // State pill and reason, top-centre.
            var pill = Rect(root, "StatePill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(620f, 80f));
            pill.gameObject.AddComponent<Image>().color = new Color32(0x8A, 0x8F, 0xA3, 0xFF);
            var pillLabel = Label(Rect(pill, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                "POWER OFF — safe to work", 38, TextAnchor.MiddleCenter, Ink);
            pillLabel.fontStyle = FontStyle.Bold;
            Label(Rect(root, "StateReason", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1000f, 38f)),
                string.Empty, 25, TextAnchor.UpperCenter, TextMuted);

            // Crosshair and the name of whatever is being looked at.
            var crosshair = Rect(root, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f));
            var crossImage = crosshair.gameObject.AddComponent<Image>();
            crossImage.color = new Color(1f, 1f, 1f, 0.55f);
            crossImage.raycastTarget = false;
            Label(Rect(root, "LookLabel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(900f, 80f)),
                string.Empty, 26, TextAnchor.UpperCenter, Amber);

            // Coaching card, bottom-centre.
            var coaching = Rect(root, "Coaching", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var coachPanel = Rect(coaching, "Panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(1340f, 356f));
            Fill(coachPanel, new Color32(0x16, 0x0A, 0x0E, 0xFF), 0.97f);
            var coachTitle = Label(Rect(coachPanel, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -22f), new Vector2(1276f, 44f)),
                string.Empty, 33, TextAnchor.UpperLeft, new Color32(0xE6, 0x39, 0x46, 0xFF));
            coachTitle.fontStyle = FontStyle.Bold;
            Label(Rect(coachPanel, "Body", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -74f), new Vector2(1276f, 110f)),
                string.Empty, 27, TextAnchor.UpperLeft, TextPrimary);
            Label(Rect(coachPanel, "WhyText", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -190f), new Vector2(1276f, 96f)),
                string.Empty, 21, TextAnchor.UpperLeft, TextMuted);
            MakeButton(coachPanel, "WhyButton", "Why?", new Vector2(0f, 0f), new Vector2(32f, 24f), new Vector2(180f, 54f), new Color32(0x2A, 0x33, 0x44, 0xFF));
            MakeButton(coachPanel, "GotIt", "Got it", new Vector2(1f, 0f), new Vector2(-32f, 24f), new Vector2(220f, 54f), new Color32(0x2F, 0x4A, 0x33, 0xFF));

            // Wrap-direction question.
            var wrap = Rect(root, "WrapPrompt", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var wrapPanel = Rect(wrap, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(1000f, 250f));
            Fill(wrapPanel, new Color32(0x11, 0x1B, 0x2A, 0xFF), 0.97f);
            Label(Rect(wrapPanel, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-60f, 86f)),
                string.Empty, 27, TextAnchor.UpperCenter, TextPrimary);
            MakeButton(wrapPanel, "Clockwise", "Wrapped CLOCKWISE", new Vector2(0f, 0f), new Vector2(46f, 30f), new Vector2(430f, 82f), new Color32(0x2A, 0x33, 0x44, 0xFF));
            MakeButton(wrapPanel, "CounterClockwise", "Wrapped COUNTER-CLOCKWISE", new Vector2(1f, 0f), new Vector2(-46f, 30f), new Vector2(430f, 82f), new Color32(0x2A, 0x33, 0x44, 0xFF));

            // Tool belt, right side.
            var belt = Rect(root, "ToolBelt", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 60f), new Vector2(300f, 420f));
            for (int i = 0; i < 5; i++)
            {
                var slot = Rect(belt, $"Slot{i}", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 68f), new Vector2(0f, 60f));
                var image = slot.gameObject.AddComponent<Image>();
                image.color = new Color(0.06f, 0.09f, 0.14f, 0.86f);
                image.raycastTarget = false;
                var slotLabel = Label(Rect(slot, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, 0f)),
                    string.Empty, 23, TextAnchor.MiddleLeft, TextMuted);
                slotLabel.fontStyle = FontStyle.Bold;
            }

            var selected = Label(Rect(belt, "Selected", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -352f), new Vector2(0f, 40f)),
                string.Empty, 26, TextAnchor.UpperCenter, Amber);
            selected.fontStyle = FontStyle.Bold;

            // Tool bar, bottom-left.
            var toolBar = Rect(root, "ToolBar", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(34f, 26f), new Vector2(430f, 104f));
            Fill(toolBar, PanelFill, 0.9f);
            Label(Rect(toolBar, "Text", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, -28f)),
                string.Empty, 24, TextAnchor.MiddleLeft, TextPrimary);

            Label(Rect(root, "Hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 108f), new Vector2(1200f, 42f)),
                string.Empty, 26, TextAnchor.MiddleCenter, Amber);
            // Only the keys that are live right now, refreshed every frame by MissionInput.
            Label(Rect(root, "KeyHints", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 52f), new Vector2(1240f, 36f)),
                string.Empty, 21, TextAnchor.MiddleCenter, new Color32(0x7C, 0x84, 0x96, 0xFF));

            Label(Rect(root, "CursorMode", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(34f, 140f), new Vector2(430f, 30f)),
                "TAB — free cursor", 20, TextAnchor.MiddleLeft, TextMuted);

            // Conductor legend (G).
            var legend = Rect(root, "Legend", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, -40f), new Vector2(480f, 220f));
            Fill(legend, PanelFill, 0.93f);
            var legendTitle = Label(Rect(legend, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(-40f, 30f)),
                "WHAT THE COLOURS MEAN", 21, TextAnchor.UpperLeft, Amber);
            legendTitle.fontStyle = FontStyle.Bold;
            Label(Rect(legend, "Body", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(-40f, 140f)),
                "<color=#E63946><b>RED</b></color>      hot / line — the dangerous one\n" +
                "<color=#E8E8EC><b>WHITE</b></color>    neutral — carries current back\n" +
                "<color=#4CAF50><b>GREEN</b></color>    ground — only ever for faults\n\n" +
                "<color=#ADB4C6>Brass screws take hot. Silver takes neutral.\nGreen takes ground, and nothing else.</color>",
                21, TextAnchor.UpperLeft, TextPrimary);

            // Full controls card (F2, and once on the first run).
            var controls = Rect(root, "Controls", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Fill(controls, new Color(0.01f, 0.02f, 0.04f, 1f), 0.72f);
            var controlsPanel = Rect(controls, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 760f));
            Fill(controlsPanel, new Color32(0x08, 0x10, 0x1C, 0xFF), 0.97f);
            var controlsTitle = Label(Rect(controlsPanel, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-72f, 44f)),
                "CONTROLS", 34, TextAnchor.UpperLeft, Amber);
            controlsTitle.fontStyle = FontStyle.Bold;
            Label(Rect(controlsPanel, "Left", new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-72f, 560f)),
                "<b><color=#F2A900>MOVING</color></b>\n" +
                "WASD           walk\n" +
                "Shift          run\n" +
                "Mouse          look around\n" +
                "TAB            free the cursor / mouse look\n" +
                "Esc            free the cursor (or close a card)\n\n" +
                "<b><color=#F2A900>WORKING</color></b>\n" +
                "E              use what you are looking at\n" +
                "F              use the tool in your hand\n" +
                "B              flip the breaker you are looking at\n" +
                "T              follow the wire you are looking at\n" +
                "Q              put the tool away",
                22, TextAnchor.UpperLeft, TextPrimary);
            Label(Rect(controlsPanel, "Right", new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-72f, 560f)),
                "<b><color=#F2A900>TOOLS</color></b>\n" +
                "1 - 5          pick a tool from the belt\n" +
                "Mouse wheel    cycle through the belt\n" +
                "0 or Q         bare hands\n\n" +
                "<b><color=#F2A900>CARDS AND PANELS</color></b>\n" +
                "Enter / Space  OK, continue, dismiss\n" +
                "Y              why? on a coaching card\n" +
                "Left / Right   choose the wrap direction\n" +
                "Esc            close the card on top\n" +
                "M              hide or show the objective\n" +
                "H              say the objective again\n" +
                "G              what the wire colours mean\n" +
                "F1             developer overlay\n" +
                "F2             this list\n" +
                "R              start the job again",
                22, TextAnchor.UpperLeft, TextPrimary);
            MakeButton(controlsPanel, "Close", "Close   (Enter / Esc / F2)", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(460f, 56f), new Color32(0x2A, 0x33, 0x44, 0xFF));
            BuildVolumeSlider(controlsPanel);

            // Explain Mode: the research view. Hidden unless F1 is on.
            var explain = Rect(root, "ExplainOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Label(Rect(explain, "BfsStep", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1000f, 40f)),
                string.Empty, 27, TextAnchor.UpperCenter, Amber);
            Label(Rect(explain, "Slow", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -26f), new Vector2(300f, 32f)),
                "F3  slow mode", 21, TextAnchor.UpperRight, TextMuted);

            // Six rules, stamped in order.
            var ticker = Rect(explain, "RuleTicker", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -70f), new Vector2(620f, 400f));
            Fill(ticker, new Color32(0x06, 0x0C, 0x14, 0xFF), 0.95f);
            var tickerTitle = Label(Rect(ticker, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(-36f, 28f)),
                "PEC RULE EVALUATION", 21, TextAnchor.UpperLeft, Amber);
            tickerTitle.fontStyle = FontStyle.Bold;
            for (int i = 0; i < 6; i++)
            {
                Label(Rect(ticker, $"Rule{i}", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f - i * 26f), new Vector2(-36f, 24f)),
                    string.Empty, 19, TextAnchor.UpperLeft, TextMuted);
            }

            Label(Rect(ticker, "Detail", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(-36f, 160f)),
                string.Empty, 18, TextAnchor.UpperLeft, TextPrimary);

            // Three-state machine, bottom right.
            var fsm = Rect(explain, "Fsm", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 150f), new Vector2(620f, 190f));
            Fill(fsm, new Color32(0x06, 0x0C, 0x14, 0xFF), 0.95f);
            var fsmTitle = Label(Rect(fsm, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-36f, 26f)),
                "CIRCUIT STATE MACHINE", 21, TextAnchor.UpperLeft, Amber);
            fsmTitle.fontStyle = FontStyle.Bold;
            for (int i = 0; i < 3; i++)
            {
                var circle = Rect(fsm, $"State{i}", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f + i * 196f, -48f), new Vector2(180f, 52f));
                var image = circle.gameObject.AddComponent<Image>();
                image.color = new Color(0.2f, 0.2f, 0.24f, 0.9f);
                image.raycastTarget = false;
                Label(Rect(circle, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                    string.Empty, 18, TextAnchor.MiddleCenter, TextMuted);
            }

            Label(Rect(fsm, "Arrow", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-36f, 60f)),
                string.Empty, 20, TextAnchor.UpperCenter, Amber);

            // Decision log, bottom left.
            var logPanel = Rect(explain, "Log", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(28f, 150f), new Vector2(980f, 330f));
            Fill(logPanel, new Color32(0x06, 0x0C, 0x14, 0xFF), 0.95f);
            var logTitle = Label(Rect(logPanel, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-36f, 26f)),
                "DECISION LOG", 21, TextAnchor.UpperLeft, Amber);
            logTitle.fontStyle = FontStyle.Bold;
            var logBody = Label(Rect(logPanel, "Text", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(-36f, 270f)),
                string.Empty, 16, TextAnchor.UpperLeft, TextPrimary);
            logBody.lineSpacing = 1.05f;

            // Developer overlay, left side under the objective card. Off by default.
            var dev = Rect(root, "DevOverlay", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -312f), new Vector2(620f, 700f));
            Fill(dev, new Color32(0x06, 0x0C, 0x14, 0xFF), 0.95f);
            var devText = Label(Rect(dev, "Text", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -32f)),
                string.Empty, 20, TextAnchor.UpperLeft, TextPrimary);
            devText.lineSpacing = 1.1f;

            return canvasGo.AddComponent<TutorialHud>();
        }

        /// <summary>Master volume, on the controls card where the rest of the settings live.</summary>
        private static void BuildVolumeSlider(Transform parent)
        {
            var row = Rect(parent, "Volume", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(620f, 46f));
            Label(Rect(row, "Label", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(220f, 0f)),
                "Master volume", 22, TextAnchor.MiddleLeft, TextPrimary);

            var sliderRect = Rect(row, "Slider", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(360f, 22f));
            var background = sliderRect.gameObject.AddComponent<Image>();
            background.color = new Color(0.16f, 0.2f, 0.26f, 1f);

            var fillArea = Rect(sliderRect, "Fill Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fill = Rect(fillArea, "Fill", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 0f));
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = Amber;

            var handleArea = Rect(sliderRect, "Handle Slide Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var handle = Rect(handleArea, "Handle", Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 0f));
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Color.white;

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            sliderRect.gameObject.AddComponent<MasterVolumeSlider>();
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Fill(RectTransform rect, Color color, float alpha)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(color.r, color.g, color.b, alpha);
            image.raycastTarget = false;
        }

        private static Text Label(RectTransform rect, string content, int size, TextAnchor anchor, Color color)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.text = content;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void MakeButton(Transform parent, string name, string caption, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var rect = Rect(parent, name, anchor, anchor, anchor, anchoredPosition, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var label = Label(Rect(rect, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                caption, 24, TextAnchor.MiddleCenter, TextPrimary);
            label.fontStyle = FontStyle.Bold;
        }

        private static void RoomLabel(Transform parent, string text, Vector3 position)
        {
            WorldLabel(parent, "Room_" + text, position, text, null, new Color32(0x7A, 0x82, 0x94, 0xFF), 44);
        }

        private static void WorldLabel(Transform parent, string name, Vector3 position, string title, string subtitle, Color color, int size)
        {
            var go = new GameObject(name, typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.0022f;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(620f, 160f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var label = textGo.AddComponent<Text>();
            label.font = uiFont;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = true;
            label.raycastTarget = false;
            string hex = ColorUtility.ToHtmlStringRGB(color);
            label.text = string.IsNullOrEmpty(subtitle)
                ? $"<b><color=#{hex}>{title}</color></b>"
                : $"<b><color=#{hex}>{title}</color></b>\n<size={Mathf.RoundToInt(size * 0.7f)}><color=#8A8FA3>{subtitle}</color></size>";
            label.color = color;
        }
    }
}
