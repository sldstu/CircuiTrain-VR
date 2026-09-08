using System.Collections.Generic;
using CircuiTrain.Demo;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Validation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Authors the model-development demo inside <c>Assets/_CircuiTrain/Scenes/TestScene.unity</c>:
    /// the mission-1 board (panel busbars, breaker, three-terminal outlet, appliance), the
    /// screen-space HUD, the mouse wire-drag rig on the camera, and the wiring that hooks all of it
    /// to the existing CircuitGraph / PECRuleEngine / CircuitStateMachine stack on CircuitManager.
    ///
    /// <para>
    /// Deliberately has no <see cref="MenuItem"/>: it is invoked explicitly (from the MCP console)
    /// so it can never be triggered by accident from the CircuiTrain menu, and it hard-asserts the
    /// scene path so it can only ever write TestScene.
    /// </para>
    ///
    /// <para>Re-running it is safe: the demo roots are rebuilt from scratch, CircuitManager is kept.</para>
    /// </summary>
    public static class CircuitDemoSceneBuilder
    {
        private const string ScenePath = "Assets/_CircuiTrain/Scenes/TestScene.unity";
        private const string MaterialFolder = "Assets/_CircuiTrain/Materials/Demo";

        private const string BoardRootName = "DemoBoard";
        private const string HudRootName = "DemoHUD";

        // -- Palette (terminals are colour-coded by polarity; wires by conductor) ----------------
        private static readonly Color Brass = new Color32(0xC8, 0x99, 0x2E, 0xFF);
        private static readonly Color Silver = new Color32(0xD5, 0xD9, 0xE0, 0xFF);
        private static readonly Color GroundGreen = new Color32(0x2F, 0xA8, 0x4F, 0xFF);
        private static readonly Color BreakerAmber = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color DeviceSlate = new Color32(0x8A, 0x97, 0xAD, 0xFF);
        private static readonly Color BackboardColor = new Color32(0x0C, 0x12, 0x19, 0xFF);
        private static readonly Color HousingColor = new Color32(0x24, 0x2E, 0x3E, 0xFF);
        private static readonly Color FaceplateColor = new Color32(0x2D, 0x38, 0x49, 0xFF);
        private static readonly Color SparkColor = new Color32(0xFF, 0xF0, 0xAE, 0xFF);
        private static readonly Color GroundInk = new Color32(0x05, 0x08, 0x0F, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color TextMuted = new Color32(0x8A, 0x8F, 0xA3, 0xFF);

        /// <summary>Label sub-lines, lifted off UIStyleKit TextMuted so they carry across a room.</summary>
        private static readonly Color LabelMuted = new Color32(0xAD, 0xB4, 0xC6, 0xFF);
        private static readonly Color PanelFill = new Color32(0x0A, 0x14, 0x20, 0xFF);

        // -- Board layout (world units, board face on the z = 0 plane) ---------------------------
        private const float BusX = -2.75f;
        private const float OutletX = 1.15f;
        private const float RowHot = 2.80f;
        private const float RowNeutral = 1.85f;
        private const float RowGround = 0.90f;

        private static Font uiFont;

        /// <summary>Builds (or rebuilds) the demo in TestScene and saves it.</summary>
        public static string Build()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                     ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            Scene scene = EditorSceneManager.GetActiveScene().path == ScenePath
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            if (scene.path != ScenePath)
            {
                return $"ABORTED: active scene is '{scene.path}', not '{ScenePath}'.";
            }

            var log = new List<string>();

            var stack = FindOrReportStack(log);
            if (stack.Graph == null)
            {
                return string.Join("\n", log);
            }

            RemoveStaleObjects(scene, log);
            var materials = CreateMaterials();

            var boardRoot = new GameObject(BoardRootName).transform;
            var terminalRoot = new GameObject("Terminals").transform;
            terminalRoot.SetParent(boardRoot, false);
            var wireRoot = new GameObject("Wires").transform;
            wireRoot.SetParent(boardRoot, false);

            BuildDecor(boardRoot, materials);
            BuildTerminals(terminalRoot, materials);

            var hud = BuildHud();
            var preview = BuildDragPreview(boardRoot, materials);

            var board = stack.Graph.gameObject.GetComponent<CircuitBoardDemo>()
                        ?? stack.Graph.gameObject.AddComponent<CircuitBoardDemo>();
            board.Configure(
                stack.Graph,
                stack.Rules,
                stack.Fsm,
                terminalRoot,
                wireRoot,
                hud,
                materials["Wire"],
                materials["Spark"]);
            log.Add("CircuitBoardDemo added to CircuitManager and wired to CircuitGraph + PECRuleEngine + CircuitStateMachine.");

            var camera = SetUpCamera(board, boardRoot, preview.Line, preview.Tip, hud, log);
            FrameCamera(camera, boardRoot);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            log.Add($"Saved '{ScenePath}'.");
            return string.Join("\n", log);
        }

        // -- Existing scene contents --------------------------------------------------------------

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

        /// <summary>
        /// Reuses the CircuitManager the earlier TestSceneBuilder left behind if it still carries a
        /// correctly wired stack; reports what was found either way.
        /// </summary>
        private static ValidationStack FindOrReportStack(List<string> log)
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
                log.Add("CircuitManager was missing or incomplete — created a fresh one.");
            }
            else
            {
                log.Add($"Reused existing '{graph.gameObject.name}' (CircuitGraph + PECRuleEngine + CircuitStateMachine).");
            }

            // Make sure the FSM points at this graph and uses the rule engine as its PEC gate.
            var serialized = new SerializedObject(fsm);
            serialized.FindProperty("circuitGraph").objectReferenceValue = graph;
            serialized.FindProperty("pecComplianceCheckerSource").objectReferenceValue = rules;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return new ValidationStack(graph, rules, fsm);
        }

        private static void RemoveStaleObjects(Scene scene, List<string> log)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                bool isDemoRoot = root.name == BoardRootName || root.name == HudRootName;
                bool isStaleStub = root.name == "ToolInteraction" || root.name == "Floor";

                if (!isDemoRoot && !isStaleStub)
                {
                    continue;
                }

                log.Add(isDemoRoot
                    ? $"Rebuilt '{root.name}' (removed the previous copy)."
                    : $"Removed '{root.name}'.");
                Object.DestroyImmediate(root);
            }
        }

        // -- Materials ----------------------------------------------------------------------------

        private static Dictionary<string, Material> CreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_CircuiTrain/Materials", "Demo");
            }

            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            // Everything on the board is unlit on purpose: flat, full-strength colour reads from
            // the back of a room, and URP/Lit washes a dark albedo out against the environment probe.
            var lit = unlit;
            // LineRenderer tints come from vertex colours, which URP/Unlit ignores — Sprites/Default does not.
            var vertexColored = Shader.Find("Sprites/Default") ?? unlit;

            return new Dictionary<string, Material>
            {
                { "Brass", EnsureMaterial("Demo_Brass", Brass, unlit) },
                { "Silver", EnsureMaterial("Demo_Silver", Silver, unlit) },
                { "Ground", EnsureMaterial("Demo_Ground", GroundGreen, unlit) },
                { "Breaker", EnsureMaterial("Demo_Breaker", BreakerAmber, unlit) },
                { "Device", EnsureMaterial("Demo_Device", DeviceSlate, unlit) },
                { "Spark", EnsureMaterial("Demo_Spark", SparkColor, unlit) },
                { "Backboard", EnsureMaterial("Demo_Backboard", BackboardColor, lit) },
                { "Housing", EnsureMaterial("Demo_Housing", HousingColor, lit) },
                { "Faceplate", EnsureMaterial("Demo_Faceplate", FaceplateColor, lit) },
                { "Wire", EnsureMaterial("Demo_Wire", Color.white, vertexColored) }
            };
        }

        private static Material EnsureMaterial(string name, Color color, Shader shader)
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

            EditorUtility.SetDirty(material);
            return material;
        }

        // -- Board ---------------------------------------------------------------------------------

        private static void BuildDecor(Transform root, Dictionary<string, Material> materials)
        {
            CreateBox(root, "Backboard", new Vector3(0.1f, 1.85f, 0.36f), new Vector3(8.4f, 4.1f, 0.3f), materials["Backboard"], false);
            CreateBox(root, "PanelHousing", new Vector3(BusX, 1.85f, 0.14f), new Vector3(1.9f, 3.15f, 0.22f), materials["Housing"], false);
            CreateBox(root, "OutletFaceplate", new Vector3(OutletX, 1.85f, 0.14f), new Vector3(1.15f, 3.15f, 0.22f), materials["Faceplate"], false);

            CreateWorldLabel(root, "Label_Panel", new Vector3(BusX, 3.56f, -0.22f), "DISTRIBUTION PANEL", null, LabelMuted, LabelMuted, 40);
            CreateWorldLabel(root, "Label_Outlet", new Vector3(OutletX, 3.56f, -0.22f), "OUTLET", null, LabelMuted, LabelMuted, 40);
            CreateWorldLabel(root, "Label_Load", new Vector3(3.05f, 3.56f, -0.22f), "APPLIANCE", null, LabelMuted, LabelMuted, 40);
        }

        private static void BuildTerminals(Transform root, Dictionary<string, Material> materials)
        {
            var busSize = new Vector3(1.25f, 0.2f, 0.16f);
            var screwSize = new Vector3(0.32f, 0.32f, 0.18f);

            CreateTerminal(root, "BUS_L", NodeType.PanelBusbar, TerminalPolarity.Phase, true, 0f, 0f,
                new Vector3(BusX, RowHot, 0f), busSize, materials["Brass"], Brass,
                "line busbar · source · Phase", 0.30f);

            CreateTerminal(root, "BUS_N", NodeType.PanelBusbar, TerminalPolarity.Neutral, false, 0f, 0f,
                new Vector3(BusX, RowNeutral, 0f), busSize, materials["Silver"], Silver,
                "neutral busbar · Neutral", 0.30f);

            CreateTerminal(root, "BUS_G", NodeType.PanelBusbar, TerminalPolarity.Ground, false, 0f, 0f,
                new Vector3(BusX, RowGround, 0f), busSize, materials["Ground"], GroundGreen,
                "ground busbar · Ground", 0.30f);

            // Polarity is deliberately Unspecified on the breaker, exactly as in the harness fixtures.
            CreateTerminal(root, "BRK", NodeType.Protection, TerminalPolarity.Unspecified, false, 0f, 20f,
                new Vector3(-1.05f, RowHot, 0f), new Vector3(0.52f, 0.66f, 0.24f), materials["Breaker"], BreakerAmber,
                "20 A breaker · Protection", 0.46f);

            CreateTerminal(root, "OUT_HOT", NodeType.Terminal, TerminalPolarity.Phase, false, 0f, 0f,
                new Vector3(OutletX, RowHot, 0f), screwSize, materials["Brass"], Brass,
                "brass screw · Phase", 0.32f);

            CreateTerminal(root, "OUT_NEU", NodeType.Terminal, TerminalPolarity.Neutral, false, 0f, 0f,
                new Vector3(OutletX, RowNeutral, 0f), screwSize, materials["Silver"], Silver,
                "silver screw · Neutral", 0.32f);

            CreateTerminal(root, "OUT_GND", NodeType.Terminal, TerminalPolarity.Ground, false, 0f, 0f,
                new Vector3(OutletX, RowGround, 0f), screwSize, materials["Ground"], GroundGreen,
                "green screw · Ground", 0.32f);

            CreateTerminal(root, "LOAD", NodeType.Device, TerminalPolarity.Unspecified, false, 10f, 0f,
                new Vector3(3.05f, RowNeutral, 0f), new Vector3(0.9f, 0.9f, 0.34f), materials["Device"], DeviceSlate,
                "appliance · 10 A · Device", 0.60f);
        }

        private static void CreateTerminal(
            Transform parent,
            string id,
            NodeType type,
            TerminalPolarity polarity,
            bool isPowerSource,
            float loadAmps,
            float breakerAmps,
            Vector3 position,
            Vector3 size,
            Material material,
            Color color,
            string subtitle,
            float labelDrop)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = size;
            body.GetComponent<MeshRenderer>().sharedMaterial = material;

            // Generous pick volume: this has to be hittable first time, live, in front of a panel.
            var collider = body.GetComponent<BoxCollider>();
            collider.size = new Vector3(1.25f, 1.25f, 2.6f);

            var attach = new GameObject("Attach").transform;
            attach.SetParent(root.transform, false);
            attach.localPosition = new Vector3(0f, 0f, -(size.z * 0.5f + 0.06f));

            CreateWorldLabel(
                root.transform,
                "Label",
                new Vector3(0f, -labelDrop, -0.24f),
                id,
                subtitle,
                color,
                LabelMuted,
                48);

            var view = root.AddComponent<TerminalView>();
            view.Configure(
                id,
                type,
                polarity,
                isPowerSource,
                loadAmps,
                breakerAmps,
                body.GetComponent<MeshRenderer>(),
                attach,
                body.transform,
                color);
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        /// <summary>
        /// A floating world-space label. Uses a tiny world-space Canvas rather than a TextMesh
        /// because the built-in font material for TextMesh is not a URP shader.
        /// </summary>
        private static void CreateWorldLabel(
            Transform parent,
            string name,
            Vector3 localPosition,
            string title,
            string subtitle,
            Color titleColor,
            Color subtitleColor,
            int titleSize)
        {
            var go = new GameObject(name, typeof(Canvas));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.0032f;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(620f, 220f);
            rect.pivot = new Vector2(0.5f, 1f);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textGo.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = titleSize;
            text.alignment = TextAnchor.UpperCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            text.color = titleColor;

            string titleHex = ColorUtility.ToHtmlStringRGB(titleColor);
            string subtitleHex = ColorUtility.ToHtmlStringRGB(subtitleColor);
            text.text = string.IsNullOrEmpty(subtitle)
                ? $"<b><color=#{titleHex}>{title}</color></b>"
                : $"<b><color=#{titleHex}>{title}</color></b>\n<size={Mathf.RoundToInt(titleSize * 0.68f)}><color=#{subtitleHex}>{subtitle}</color></size>";
        }

        private readonly struct DragPreview
        {
            public readonly LineRenderer Line;
            public readonly Transform Tip;

            public DragPreview(LineRenderer line, Transform tip)
            {
                Line = line;
                Tip = tip;
            }
        }

        private static DragPreview BuildDragPreview(Transform boardRoot, Dictionary<string, Material> materials)
        {
            var go = new GameObject("WirePreview");
            go.transform.SetParent(boardRoot, false);

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 4;
            line.widthMultiplier = 0.045f;
            line.sharedMaterial = materials["Wire"];
            line.positionCount = 2;
            line.startColor = CircuitBoardDemo.PhaseColor;
            line.endColor = CircuitBoardDemo.PhaseColor;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "Tip";
            tip.transform.SetParent(go.transform, false);
            tip.transform.localScale = Vector3.one * 0.13f;
            tip.GetComponent<MeshRenderer>().sharedMaterial = materials["Spark"];
            Object.DestroyImmediate(tip.GetComponent<Collider>());

            go.SetActive(true);
            return new DragPreview(line, tip.transform);
        }

        // -- HUD -------------------------------------------------------------------------------

        private static CircuitDemoHud BuildHud()
        {
            var canvasGo = new GameObject(HudRootName, typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGo.transform;

            // Title, top-left.
            var titleRect = CreateRect(root, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -30f), new Vector2(600f, 80f));
            var title = AddText(titleRect, "CircuiTrain — live validation model\nMission 1  ·  20 A outlet branch circuit", 25, TextAnchor.UpperLeft, TextMuted);
            title.fontStyle = FontStyle.Bold;

            // State pill, top-centre.
            var pillRect = CreateRect(root, "StatePill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(460f, 92f));
            var pill = pillRect.gameObject.AddComponent<Image>();
            pill.color = CircuitDemoHud.PowerOffColor;

            var pillLabelRect = CreateRect(pillRect, "Label", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var pillLabel = AddText(pillLabelRect, "POWER OFF", 54, TextAnchor.MiddleCenter, GroundInk);
            pillLabel.fontStyle = FontStyle.Bold;

            // Violation banner, directly below the pill.
            var bannerRect = CreateRect(root, "ViolationBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(1580f, 130f));
            var bannerImage = bannerRect.gameObject.AddComponent<Image>();
            bannerImage.color = new Color(0.16f, 0.05f, 0.06f, 0.94f);

            var bannerTextRect = CreateRect(bannerRect, "Text", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            bannerTextRect.offsetMin = new Vector2(28f, 12f);
            bannerTextRect.offsetMax = new Vector2(-28f, -12f);
            var bannerText = AddText(bannerTextRect, string.Empty, 30, TextAnchor.MiddleLeft, CircuitDemoHud.HazardColor);
            bannerText.fontStyle = FontStyle.Bold;
            bannerRect.gameObject.SetActive(false);

            // Graph readout, bottom-left.
            var readoutRect = CreateRect(root, "GraphReadout", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(36f, 36f), new Vector2(360f, 180f));
            var readoutBg = readoutRect.gameObject.AddComponent<Image>();
            readoutBg.color = new Color(PanelFill.r, PanelFill.g, PanelFill.b, 0.9f);

            var readoutTextRect = CreateRect(readoutRect, "Text", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            readoutTextRect.offsetMin = new Vector2(20f, 16f);
            readoutTextRect.offsetMax = new Vector2(-20f, -16f);
            var readoutText = AddText(readoutTextRect, "GRAPH", 25, TextAnchor.UpperLeft, TextPrimary);
            readoutText.lineSpacing = 1.18f;

            // Conductor selector + hint, bottom-centre.
            var conductorRect = CreateRect(root, "ConductorSelector", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(1400f, 48f));
            var conductorText = AddText(conductorRect, string.Empty, 32, TextAnchor.MiddleCenter, TextPrimary);

            var hintRect = CreateRect(root, "Hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(1500f, 40f));
            AddText(hintRect, "drag terminal → terminal to wire   ·   click a wire to delete it   ·   R clears the board", 24, TextAnchor.MiddleCenter, TextMuted);

            var toastRect = CreateRect(root, "Toast", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 162f), new Vector2(1400f, 44f));
            var toastText = AddText(toastRect, string.Empty, 28, TextAnchor.MiddleCenter, CircuitDemoHud.CautionColor);
            toastRect.gameObject.SetActive(false);

            var hud = canvasGo.AddComponent<CircuitDemoHud>();
            hud.Configure(pill, pillLabel, bannerRect.gameObject, bannerImage, bannerText, readoutText, conductorText, toastText);
            return hud;
        }

        private static RectTransform CreateRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size)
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

        private static Text AddText(RectTransform rect, string content, int size, TextAnchor anchor, Color color)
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

        // -- Camera ------------------------------------------------------------------------------

        private static Camera SetUpCamera(
            CircuitBoardDemo board,
            Transform boardRoot,
            LineRenderer previewLine,
            Transform previewTip,
            CircuitDemoHud hud,
            List<string> log)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                camera = go.GetComponent<Camera>();
                log.Add("Main Camera was missing — created one.");
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GroundInk;
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;

            var drag = camera.GetComponent<WireDragController>() ?? camera.gameObject.AddComponent<WireDragController>();
            drag.Configure(board, boardRoot, previewLine, previewTip, hud);
            log.Add("WireDragController added to Main Camera.");

            return camera;
        }

        /// <summary>
        /// Points the camera at the board from a comfortable three-quarter angle, then pushes it
        /// back until the whole board fits inside a 1920x1080 frame. The reserved margins are
        /// deliberately asymmetric and the aim sits above the board centre, so the board lands in
        /// the clear band between the HUD banner at the top and the conductor selector at the
        /// bottom — no overlay ever covers a terminal.
        /// </summary>
        private static void FrameCamera(Camera camera, Transform boardRoot)
        {
            var renderers = boardRoot.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            var rotation = Quaternion.Euler(11f, -13f, 0f);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 center = bounds.center;

            const float aspect = 1920f / 1080f;
            const float marginX = 0.06f;
            const float marginTop = 0.24f;    // state pill + violation banner
            const float marginBottom = 0.13f; // conductor selector + hint line
            const float aimRise = 0.5f;       // pushes the board down into the clear band
            float tan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);

            var corners = new Vector3[8];
            Vector3 extents = bounds.extents;
            int index = 0;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        corners[index++] = center + new Vector3(extents.x * x, extents.y * y, extents.z * z);
                    }
                }
            }

            Vector3 aim = center + Vector3.up * aimRise;

            float low = 1f;
            float high = 80f;
            for (int i = 0; i < 48; i++)
            {
                float mid = (low + high) * 0.5f;
                if (Fits(aim - forward * mid, rotation, corners, tan, aspect, marginX, marginTop, marginBottom))
                {
                    high = mid;
                }
                else
                {
                    low = mid;
                }
            }

            camera.transform.SetPositionAndRotation(aim - forward * high, rotation);
        }

        private static bool Fits(
            Vector3 cameraPosition,
            Quaternion rotation,
            Vector3[] corners,
            float tan,
            float aspect,
            float marginX,
            float marginTop,
            float marginBottom)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            foreach (var corner in corners)
            {
                Vector3 local = inverse * (corner - cameraPosition);
                if (local.z <= 0.05f)
                {
                    return false;
                }

                float viewportX = 0.5f + local.x / (2f * local.z * tan * aspect);
                float viewportY = 0.5f + local.y / (2f * local.z * tan);
                if (viewportX < marginX || viewportX > 1f - marginX ||
                    viewportY < marginBottom || viewportY > 1f - marginTop)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
