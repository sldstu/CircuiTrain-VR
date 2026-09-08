using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// The research view. F1 dims the house and draws the live <see cref="CircuitGraph"/> in 3D on
    /// top of it, each node floating at the real position of the thing it stands for — the breaker
    /// node at the breaker, the brass-screw node at the brass screw. SPACE replays the last
    /// validation as an animated traversal; F3 slows everything to a third for narrating.
    ///
    /// <para>
    /// The point is that the abstract graph and the physical house are visibly the same object.
    /// Off by default, and never part of what a learner sees.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class ExplainMode : MonoBehaviour
    {
        private const float StepSeconds = 0.25f;
        private const float SlowFactor = 0.3f;
        private const float HouseDim = 0.2f;

        private static readonly Color PhaseColor = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color NeutralColor = new Color32(0xE8, 0xE8, 0xEC, 0xFF);
        private static readonly Color GroundColor = new Color32(0x4C, 0xAF, 0x50, 0xFF);
        private static readonly Color DarkNode = new Color32(0x2A, 0x31, 0x40, 0xFF);
        private static readonly Color LitNode = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color SourceNode = new Color32(0x4C, 0xAF, 0x50, 0xFF);

        [SerializeField] private TutorialMission mission;
        [SerializeField] private MissionCircuit circuit;
        [SerializeField] private ExplainHud hud;
        [SerializeField] private SalaLamp salaLamp;
        [SerializeField] private Material nodeMaterial;
        [SerializeField] private Material edgeMaterial;

        private readonly Dictionary<string, Transform> nodeViews = new Dictionary<string, Transform>();
        private readonly List<LineRenderer> edgeViews = new List<LineRenderer>();
        private readonly Dictionary<string, MissionTarget> nodeAnchors = new Dictionary<string, MissionTarget>();
        private readonly List<Light> dimmedLights = new List<Light>();
        private readonly List<float> dimmedIntensities = new List<float>();

        private Transform graphRoot;
        private Color ambientBeforeDim;
        private ValidationTrace current;
        private int bfsIndex;
        private float bfsTimer;
        private bool replaying;

        /// <summary>True while the overlay is up.</summary>
        public bool IsOn { get; private set; }

        /// <summary>True while animations run at a third speed, for narrating to a room.</summary>
        public bool SlowMode { get; private set; }

        private float Scale => SlowMode ? 1f / SlowFactor : 1f;

        private void Awake()
        {
            if (mission == null) mission = Object.FindAnyObjectByType<TutorialMission>();
            if (circuit == null) circuit = Object.FindAnyObjectByType<MissionCircuit>();
            if (hud == null) hud = Object.FindAnyObjectByType<ExplainHud>();
            if (salaLamp == null) salaLamp = Object.FindAnyObjectByType<SalaLamp>();

            graphRoot = new GameObject("ExplainGraph").transform;
            graphRoot.SetParent(transform, false);
            graphRoot.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (circuit != null)
            {
                circuit.Traced += OnTraced;
            }
        }

        private void OnDisable()
        {
            if (circuit != null)
            {
                circuit.Traced -= OnTraced;
            }
        }

        private void Update()
        {
            if (!IsOn || !replaying || current == null)
            {
                return;
            }

            bfsTimer += Time.deltaTime;
            float interval = StepSeconds * Scale;
            while (replaying && bfsTimer >= interval)
            {
                bfsTimer -= interval;
                AdvanceBfs();
            }
        }

        /// <summary>F1.</summary>
        public void Toggle()
        {
            SetOn(!IsOn);
        }

        /// <summary>F3.</summary>
        public void ToggleSlowMode()
        {
            SlowMode = !SlowMode;
            if (hud != null)
            {
                hud.SetSlowMode(SlowMode);
            }
        }

        /// <summary>SPACE while Explain Mode is up: replay the last validation as a traversal.</summary>
        public void Replay()
        {
            if (!IsOn || current == null)
            {
                return;
            }

            bfsIndex = 0;
            bfsTimer = 0f;
            replaying = true;
            PaintNodes();

            if (hud != null)
            {
                hud.SetBfsStep(0, current.BfsOrder.Count + 1, SourceIdOf(current));
                hud.StartRuleTicker(current, Scale);
            }
        }

        private void SetOn(bool value)
        {
            if (IsOn == value)
            {
                return;
            }

            IsOn = value;
            graphRoot.gameObject.SetActive(value);

            if (value)
            {
                DimHouse();
                current = circuit != null ? circuit.LastTrace : null;
                RebuildGraph();
                Replay();
            }
            else
            {
                RestoreHouse();
                replaying = false;
            }

            if (hud != null)
            {
                hud.SetVisible(value);
                if (value)
                {
                    hud.SetSlowMode(SlowMode);
                }
            }
        }

        // -- The house goes down so the graph reads on top of it -----------------------------------

        private void DimHouse()
        {
            ambientBeforeDim = RenderSettings.ambientLight;
            RenderSettings.ambientLight = ambientBeforeDim * HouseDim;

            dimmedLights.Clear();
            dimmedIntensities.Clear();
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                dimmedLights.Add(light);
                dimmedIntensities.Add(light.intensity);
                light.intensity *= HouseDim;
            }

            if (salaLamp != null)
            {
                salaLamp.DimFactor = HouseDim;
            }
        }

        private void RestoreHouse()
        {
            RenderSettings.ambientLight = ambientBeforeDim;
            for (int i = 0; i < dimmedLights.Count; i++)
            {
                if (dimmedLights[i] != null)
                {
                    dimmedLights[i].intensity = dimmedIntensities[i];
                }
            }

            dimmedLights.Clear();
            dimmedIntensities.Clear();

            if (salaLamp != null)
            {
                salaLamp.DimFactor = 1f;
            }
        }

        // -- Graph drawn over the house -------------------------------------------------------------

        private void OnTraced(ValidationTrace trace)
        {
            current = trace;
            if (!IsOn)
            {
                return;
            }

            RebuildGraph();
            Replay();
        }

        private void RebuildGraph()
        {
            if (current == null)
            {
                return;
            }

            CacheAnchors();

            // Nodes: one marker floating at the real thing it stands for.
            var wanted = new HashSet<string>();
            foreach (var edge in current.Edges)
            {
                wanted.Add(edge.NodeAId);
                wanted.Add(edge.NodeBId);
            }

            foreach (var pair in nodeAnchors)
            {
                wanted.Add(pair.Key);
            }

            foreach (var id in wanted)
            {
                if (nodeViews.ContainsKey(id))
                {
                    continue;
                }

                var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Node_" + id;
                marker.transform.SetParent(graphRoot, false);
                marker.transform.localScale = Vector3.one * 0.13f;
                Destroy(marker.GetComponent<Collider>());
                if (nodeMaterial != null)
                {
                    marker.GetComponent<MeshRenderer>().sharedMaterial = nodeMaterial;
                }

                nodeViews[id] = marker.transform;
            }

            foreach (var pair in nodeViews)
            {
                pair.Value.position = PositionOf(pair.Key);
                pair.Value.gameObject.SetActive(wanted.Contains(pair.Key));
            }

            // Edges: conductor-coloured lines between the same two points the wires run between.
            while (edgeViews.Count < current.Edges.Count)
            {
                var go = new GameObject("Edge_" + edgeViews.Count);
                go.transform.SetParent(graphRoot, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.alignment = LineAlignment.View;
                line.widthMultiplier = 0.02f;
                line.positionCount = 2;
                line.numCapVertices = 2;
                if (edgeMaterial != null)
                {
                    line.sharedMaterial = edgeMaterial;
                }

                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                edgeViews.Add(line);
            }

            for (int i = 0; i < edgeViews.Count; i++)
            {
                bool used = i < current.Edges.Count;
                edgeViews[i].gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                var edge = current.Edges[i];
                edgeViews[i].SetPosition(0, PositionOf(edge.NodeAId));
                edgeViews[i].SetPosition(1, PositionOf(edge.NodeBId));
                SetEdgeColor(edgeViews[i], ColorFor(edge.Conductor) * 0.25f);
            }

            PaintNodes();
        }

        private void CacheAnchors()
        {
            if (nodeAnchors.Count > 0 || mission == null || mission.Hardware == null)
            {
                return;
            }

            foreach (var target in mission.Hardware)
            {
                if (target != null && target.IsCircuitNode && !nodeAnchors.ContainsKey(target.NodeId))
                {
                    nodeAnchors[target.NodeId] = target;
                }
            }
        }

        private Vector3 PositionOf(string nodeId)
        {
            return nodeAnchors.TryGetValue(nodeId, out var target) && target != null
                ? target.AttachPosition
                : Vector3.zero;
        }

        private static Color ColorFor(ConductorType conductor)
        {
            switch (conductor)
            {
                case ConductorType.Neutral: return NeutralColor;
                case ConductorType.Ground: return GroundColor;
                default: return PhaseColor;
            }
        }

        private static void SetEdgeColor(LineRenderer line, Color color)
        {
            line.startColor = color;
            line.endColor = color;
        }

        // -- Traversal animation ---------------------------------------------------------------------

        private string SourceIdOf(ValidationTrace trace)
        {
            foreach (var pair in nodeAnchors)
            {
                if (pair.Value != null && pair.Value.IsPowerSource)
                {
                    return pair.Key;
                }
            }

            return trace.BfsOrder.Count > 0 ? trace.BfsOrder[0] : "?";
        }

        /// <summary>One node per tick, lighting the node reached and the edge crossed to get there.</summary>
        private void AdvanceBfs()
        {
            if (current == null)
            {
                replaying = false;
                return;
            }

            // Step 0 is the source itself; steps 1..n are the nodes BFS discovered, in order.
            int total = current.BfsOrder.Count + 1;
            bfsIndex++;
            if (bfsIndex >= total)
            {
                replaying = false;
                bfsIndex = total - 1;
            }

            PaintNodes();

            string reached = bfsIndex == 0
                ? SourceIdOf(current)
                : current.BfsOrder[Mathf.Clamp(bfsIndex - 1, 0, current.BfsOrder.Count - 1)];

            if (hud != null)
            {
                hud.SetBfsStep(bfsIndex, total, reached);
            }
        }

        /// <summary>Reached nodes light; everything the traversal never got to stays dark.</summary>
        private void PaintNodes()
        {
            if (current == null)
            {
                return;
            }

            string sourceId = SourceIdOf(current);
            var reached = new HashSet<string> { sourceId };
            for (int i = 0; i < bfsIndex && i < current.BfsOrder.Count; i++)
            {
                reached.Add(current.BfsOrder[i]);
            }

            foreach (var pair in nodeViews)
            {
                if (!pair.Value.gameObject.activeSelf)
                {
                    continue;
                }

                bool lit = reached.Contains(pair.Key);
                var color = pair.Key == sourceId ? SourceNode : (lit ? LitNode : DarkNode);
                Paint(pair.Value.GetComponent<Renderer>(), color);
                pair.Value.localScale = Vector3.one * (lit ? 0.17f : 0.11f);
            }

            for (int i = 0; i < edgeViews.Count && i < current.Edges.Count; i++)
            {
                var edge = current.Edges[i];
                bool crossed = reached.Contains(edge.NodeAId) && reached.Contains(edge.NodeBId);
                SetEdgeColor(edgeViews[i], ColorFor(edge.Conductor) * (crossed ? 1f : 0.22f));
                edgeViews[i].widthMultiplier = crossed ? 0.032f : 0.016f;
            }
        }

        private static void Paint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, MissionCircuit missionCircuit, ExplainHud explainHud, SalaLamp lamp, Material node, Material edge)
        {
            mission = tutorialMission;
            circuit = missionCircuit;
            hud = explainHud;
            salaLamp = lamp;
            nodeMaterial = node;
            edgeMaterial = edge;
        }
    }
}
