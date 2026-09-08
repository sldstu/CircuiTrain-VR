using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Graph
{
    /// <summary>
    /// Identifies what a <see cref="CircuitNode"/> physically represents on the training rig:
    /// a wire terminal/junction, a load device (lamp, outlet, appliance), or a panel busbar
    /// (the line/neutral/ground bar inside a distribution panel).
    /// </summary>
    public enum NodeType
    {
        Terminal,
        Device,
        PanelBusbar,
        /// <summary>A circuit breaker or fuse providing overcurrent protection for a branch circuit.</summary>
        Protection
    }

    /// <summary>
    /// For a <see cref="NodeType.Terminal"/> (or busbar) node, which conductor it is designed to
    /// accept. Used by PEC reverse-polarity and open-neutral checks. Leave
    /// <see cref="Unspecified"/> on nodes that aren't polarity-checked.
    /// </summary>
    public enum TerminalPolarity
    {
        Unspecified,
        Phase,
        Neutral,
        Ground
    }

    /// <summary>
    /// Identifies which leg of the electrical system a <see cref="CircuitEdge"/> (wire) belongs
    /// to, per Philippine Electrical Code conductor conventions.
    /// </summary>
    public enum ConductorType
    {
        Phase,
        Neutral,
        Ground
    }

    /// <summary>
    /// Common AWG conductor sizes used in TESDA EIM NC II residential/commercial wiring
    /// exercises, from smallest (Awg14) to largest (Awg4_0, i.e. "4/0").
    /// </summary>
    public enum WireGauge
    {
        Awg14,
        Awg12,
        Awg10,
        Awg8,
        Awg6,
        Awg4,
        Awg2,
        Awg1,
        Awg1_0,
        Awg2_0,
        Awg3_0,
        Awg4_0
    }

    /// <summary>
    /// Standard insulation color coding referenced during training: black/red/blue for
    /// ungrounded (hot) conductors, white/gray for the grounded (neutral) conductor, and
    /// green / green-with-yellow-stripe for the equipment grounding conductor.
    /// </summary>
    public enum InsulationColor
    {
        Black,
        Red,
        Blue,
        Yellow,
        Brown,
        Gray,
        White,
        Green,
        GreenYellowStripe,
        Other
    }

    /// <summary>
    /// Overall electrical state of a circuit as determined by <see cref="CircuitGraph.ValidateCircuit"/>.
    /// Shared with <c>CircuiTrain.FSM.CircuitStateMachine</c> (which drives transitions/side effects
    /// off of it) and <c>CircuiTrain.Validation.PECRuleEngine</c> (which layers PEC compliance
    /// checks on top of a topology that is already electrically live).
    /// </summary>
    public enum CircuitState
    {
        /// <summary>No power source, or the circuit is open (no complete return path) — safe but not delivering power.</summary>
        PowerOff,
        /// <summary>Source is connected through at least one device to a neutral return with no shorts or ground faults.</summary>
        LiveSafe,
        /// <summary>Source is energized into a short circuit (phase to neutral/ground with no device) or a live ground fault.</summary>
        LiveHazardous
    }

    /// <summary>
    /// A single connection point in the circuit: a terminal, a device, or a panel busbar.
    /// Mark <see cref="IsPowerSource"/> on the busbar(s) that originate live power so
    /// <see cref="CircuitGraph.ValidateCircuit"/> knows where to start its BFS.
    /// </summary>
    [Serializable]
    public class CircuitNode
    {
        public string Id;
        public NodeType Type;
        public bool IsPowerSource;

        /// <summary>Current draw in amps when Type == Device. Used by PEC wire-gauge-vs-load checks.</summary>
        public float LoadAmps;

        /// <summary>Rated trip current in amps when Type == Protection (breaker/fuse). Used by PEC breaker-sizing checks.</summary>
        public float BreakerRatingAmps;

        /// <summary>Which conductor this node (typically a Terminal or busbar) is designed to accept. Used by PEC polarity/open-neutral checks.</summary>
        public TerminalPolarity ExpectedPolarity = TerminalPolarity.Unspecified;

        public CircuitNode() { }

        public CircuitNode(string id, NodeType type, bool isPowerSource = false)
        {
            Id = id;
            Type = type;
            IsPowerSource = isPowerSource;
        }
    }

    /// <summary>
    /// A wire connecting two <see cref="CircuitNode"/>s, carrying the physical properties an
    /// instructor/learner would care about: gauge, insulation color, and which conductor
    /// (phase/neutral/ground) it represents.
    /// </summary>
    [Serializable]
    public class CircuitEdge
    {
        public string Id;
        public string NodeAId;
        public string NodeBId;
        public WireGauge Gauge;
        public InsulationColor Insulation;
        public ConductorType Conductor;

        public CircuitEdge() { }

        public CircuitEdge(string id, string nodeAId, string nodeBId, WireGauge gauge, InsulationColor insulation, ConductorType conductor)
        {
            Id = id;
            NodeAId = nodeAId;
            NodeBId = nodeBId;
            Gauge = gauge;
            Insulation = insulation;
            Conductor = conductor;
        }
    }

    /// <summary>
    /// Represents an electrical circuit (or panel) as a graph of <see cref="CircuitNode"/>s
    /// (terminals, devices, panel busbars) connected by <see cref="CircuitEdge"/>s (wires), and
    /// provides BFS/DFS traversal to validate wiring correctness in real time.
    ///
    /// Simplified electrical model used for validation: current is assumed to originate at
    /// node(s) flagged <see cref="CircuitNode.IsPowerSource"/> and travels outward along Phase
    /// conductor edges. Passing through a <see cref="NodeType.Device"/> node counts as passing
    /// through a load. Reaching a Neutral conductor edge before any device means a short
    /// circuit; reaching a Neutral conductor edge after at least one device closes a safe loop;
    /// touching a Ground conductor edge at any point while energized is always treated as a
    /// hazard (ground fault). This intentionally models topology, not real circuit analysis —
    /// component-level rule checking (sizing, overcurrent, etc.) belongs in
    /// <c>CircuiTrain.Validation.PECRuleEngine</c>, and state transition side effects belong in
    /// <c>CircuiTrain.FSM.CircuitStateMachine</c>.
    /// </summary>
    public class CircuitGraph : MonoBehaviour
    {
        [Header("Circuit Topology (debug view — edit via Add/Remove methods at runtime)")]
        [SerializeField]
        private List<CircuitNode> nodes = new List<CircuitNode>();

        [SerializeField]
        private List<CircuitEdge> edges = new List<CircuitEdge>();

        /// <summary>Read-only view of all nodes currently in the graph.</summary>
        public IReadOnlyList<CircuitNode> Nodes => nodes;

        /// <summary>Read-only view of all wire edges currently in the graph.</summary>
        public IReadOnlyList<CircuitEdge> Edges => edges;

        /// <summary>
        /// The node where the most recent <see cref="ValidateCircuit"/> call found a hazard
        /// (short or ground fault), or null if the last result wasn't hazardous. Lets consumers
        /// (e.g. <c>CircuiTrain.FSM.CircuitStateMachine</c>) highlight the faulty component.
        /// </summary>
        public CircuitNode LastFaultNode { get; private set; }

        /// <summary>Human-readable description of the fault behind <see cref="LastFaultNode"/>, or null.</summary>
        public string LastFaultMessage { get; private set; }

        // Runtime-only lookup caches, rebuilt from `nodes`/`edges` whenever they go stale.
        private Dictionary<string, CircuitNode> nodeLookup;
        private Dictionary<string, List<CircuitEdge>> adjacency;
        private bool isDirty = true;

        private void Awake()
        {
            isDirty = true;
        }

        private void OnValidate()
        {
            isDirty = true;
        }

        /// <summary>
        /// Adds a new node to the graph. Returns null and logs a warning if <paramref name="id"/>
        /// is already in use.
        /// </summary>
        public CircuitNode AddNode(string id, NodeType type, bool isPowerSource = false)
        {
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString();
            }

            if (nodes.Exists(n => n.Id == id))
            {
                Debug.LogWarning($"[CircuitGraph] AddNode: a node with id '{id}' already exists. Ignoring.");
                return null;
            }

            var node = new CircuitNode(id, type, isPowerSource);
            nodes.Add(node);
            isDirty = true;

            Debug.Log($"[CircuitGraph] Added node '{id}' ({type}){(isPowerSource ? " [POWER SOURCE]" : string.Empty)}.");
            return node;
        }

        /// <summary>
        /// Adds a wire edge between two existing nodes. Returns null and logs a warning if either
        /// node does not exist.
        /// </summary>
        public CircuitEdge AddEdge(string nodeAId, string nodeBId, WireGauge gauge, InsulationColor insulation, ConductorType conductor)
        {
            EnsureBuilt();

            if (!nodeLookup.ContainsKey(nodeAId) || !nodeLookup.ContainsKey(nodeBId))
            {
                Debug.LogWarning($"[CircuitGraph] AddEdge: node '{nodeAId}' or '{nodeBId}' does not exist. Wire not added.");
                return null;
            }

            var edge = new CircuitEdge(Guid.NewGuid().ToString(), nodeAId, nodeBId, gauge, insulation, conductor);
            edges.Add(edge);
            isDirty = true;

            Debug.Log($"[CircuitGraph] Added {conductor} wire ({gauge}, {insulation}) between '{nodeAId}' and '{nodeBId}'.");
            return edge;
        }

        /// <summary>Removes the edge with the given id. Returns false if no such edge exists.</summary>
        public bool RemoveEdge(string edgeId)
        {
            int removed = edges.RemoveAll(e => e.Id == edgeId);
            if (removed == 0)
            {
                Debug.LogWarning($"[CircuitGraph] RemoveEdge: no edge with id '{edgeId}' found.");
                return false;
            }

            isDirty = true;
            Debug.Log($"[CircuitGraph] Removed edge '{edgeId}'.");
            return true;
        }

        /// <summary>
        /// Removes the first edge found directly connecting the two given nodes (in either
        /// direction). Returns false if no such edge exists.
        /// </summary>
        public bool RemoveEdge(string nodeAId, string nodeBId)
        {
            var match = edges.Find(e =>
                (e.NodeAId == nodeAId && e.NodeBId == nodeBId) ||
                (e.NodeAId == nodeBId && e.NodeBId == nodeAId));

            if (match == null)
            {
                Debug.LogWarning($"[CircuitGraph] RemoveEdge: no wire found between '{nodeAId}' and '{nodeBId}'.");
                return false;
            }

            return RemoveEdge(match.Id);
        }

        /// <summary>Removes every wire edge, leaving nodes intact. Use to reset a training scenario's wiring.</summary>
        public void ClearConnections()
        {
            int count = edges.Count;
            edges.Clear();
            isDirty = true;

            Debug.Log($"[CircuitGraph] Cleared {count} wire connection(s). Nodes were preserved.");
        }

        /// <summary>
        /// Removes every node *and* every wire, leaving an empty graph. Use when a scenario
        /// re-derives its whole topology from scratch rather than editing it incrementally — e.g.
        /// the live wiring demo, which rebuilds the graph from the terminals the learner has
        /// actually wired, so an untouched component (an unwired breaker, say) is genuinely absent
        /// from the circuit rather than present-but-dangling. Use <see cref="ClearConnections"/>
        /// instead to reset only the wiring of a fixed set of nodes.
        /// </summary>
        public void ClearAll()
        {
            int nodeCount = nodes.Count;
            int edgeCount = edges.Count;

            nodes.Clear();
            edges.Clear();
            LastFaultNode = null;
            LastFaultMessage = null;
            isDirty = true;

            Debug.Log($"[CircuitGraph] Cleared the whole graph: {nodeCount} node(s) and {edgeCount} wire(s) removed.");
        }

        /// <summary>
        /// Runs a BFS/DFS-backed validation of the circuit's topology starting from every node
        /// flagged <see cref="CircuitNode.IsPowerSource"/>, and returns the resulting
        /// <see cref="CircuitState"/>. Hazard takes priority over a safe path, which in turn
        /// takes priority over an open circuit, matching how a real fault would dominate
        /// regardless of any correctly wired branch elsewhere on the circuit.
        /// </summary>
        public CircuitState ValidateCircuit()
        {
            EnsureBuilt();

            LastFaultNode = null;
            LastFaultMessage = null;

            var sources = nodes.FindAll(n => n.IsPowerSource);
            if (sources.Count == 0)
            {
                Debug.Log("[CircuitGraph] ValidateCircuit: no power source node found. State = PowerOff.");
                return CircuitState.PowerOff;
            }

            bool anySafe = false;

            foreach (var source in sources)
            {
                var state = EvaluateFromSource(source.Id);
                if (state == CircuitState.LiveHazardous)
                {
                    Debug.LogWarning($"[CircuitGraph] ValidateCircuit: hazard found from source '{source.Id}'. State = LiveHazardous.");
                    return CircuitState.LiveHazardous;
                }

                if (state == CircuitState.LiveSafe)
                {
                    anySafe = true;
                }
            }

            if (anySafe)
            {
                Debug.Log("[CircuitGraph] ValidateCircuit: complete safe path found from source to neutral through a device. State = LiveSafe.");
                return CircuitState.LiveSafe;
            }

            Debug.Log("[CircuitGraph] ValidateCircuit: source present but no return path found (open circuit). State = PowerOff.");
            return CircuitState.PowerOff;
        }

        /// <summary>
        /// BFS out from a single source node along Phase conductor edges. Returns
        /// LiveHazardous as soon as a short or a live ground contact is found, LiveSafe if a
        /// neutral return is reached only after passing through a device, or PowerOff if the
        /// source's phase path dead-ends without ever reaching a neutral or ground edge.
        /// </summary>
        private CircuitState EvaluateFromSource(string sourceId)
        {
            var visited = new HashSet<(string nodeId, bool passedDevice)>();
            var queue = new Queue<(string nodeId, bool passedDevice)>();

            queue.Enqueue((sourceId, false));
            visited.Add((sourceId, false));

            bool foundSafeReturn = false;

            while (queue.Count > 0)
            {
                var (currentId, passedDeviceSoFar) = queue.Dequeue();
                var currentNode = nodeLookup[currentId];
                bool passedDevice = passedDeviceSoFar || currentNode.Type == NodeType.Device;

                if (!adjacency.TryGetValue(currentId, out var currentEdges))
                {
                    continue;
                }

                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (!nodeLookup.TryGetValue(neighborId, out var neighborNode))
                    {
                        continue;
                    }

                    if (edge.Conductor == ConductorType.Ground)
                    {
                        string faultMessage = $"Ground fault: '{currentId}' -> '{neighborId}' carries current on the ground conductor.";
                        Debug.LogWarning($"[CircuitGraph] {faultMessage}");
                        LastFaultNode = neighborNode;
                        LastFaultMessage = faultMessage;
                        return CircuitState.LiveHazardous;
                    }

                    if (edge.Conductor == ConductorType.Neutral)
                    {
                        if (!passedDevice)
                        {
                            string faultMessage = $"Short circuit: phase reaches neutral at '{neighborId}' without passing through a device.";
                            Debug.LogWarning($"[CircuitGraph] {faultMessage}");
                            LastFaultNode = neighborNode;
                            LastFaultMessage = faultMessage;
                            return CircuitState.LiveHazardous;
                        }

                        foundSafeReturn = true;
                        continue;
                    }

                    // Phase conductor: keep exploring outward.
                    var stateKey = (neighborId, passedDevice);
                    if (visited.Contains(stateKey))
                    {
                        continue;
                    }

                    visited.Add(stateKey);
                    queue.Enqueue((neighborId, passedDevice));
                }
            }

            return foundSafeReturn ? CircuitState.LiveSafe : CircuitState.PowerOff;
        }

        /// <summary>
        /// Returns every node reachable from <paramref name="nodeId"/> via any wire, ignoring
        /// conductor type/direction — plain graph connectivity, e.g. for highlighting a wired
        /// cluster in the VR view.
        /// </summary>
        public List<CircuitNode> GetConnectedNodes(string nodeId)
        {
            EnsureBuilt();

            var result = new List<CircuitNode>();
            if (!nodeLookup.ContainsKey(nodeId))
            {
                Debug.LogWarning($"[CircuitGraph] GetConnectedNodes: node '{nodeId}' does not exist.");
                return result;
            }

            var visited = new HashSet<string> { nodeId };
            var queue = new Queue<string>();
            queue.Enqueue(nodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                if (!adjacency.TryGetValue(currentId, out var currentEdges))
                {
                    continue;
                }

                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (visited.Contains(neighborId) || !nodeLookup.ContainsKey(neighborId))
                    {
                        continue;
                    }

                    visited.Add(neighborId);
                    queue.Enqueue(neighborId);
                    result.Add(nodeLookup[neighborId]);
                }
            }

            Debug.Log($"[CircuitGraph] GetConnectedNodes: found {result.Count} node(s) reachable from '{nodeId}'.");
            return result;
        }

        /// <summary>
        /// DFS enumeration of every simple path (no repeated nodes) between
        /// <paramref name="sourceId"/> and <paramref name="destinationId"/>, ignoring conductor
        /// type — useful for showing a learner all the ways two points are wired together.
        /// </summary>
        public List<List<CircuitNode>> FindAllPaths(string sourceId, string destinationId)
        {
            EnsureBuilt();

            var allPaths = new List<List<CircuitNode>>();
            if (!nodeLookup.ContainsKey(sourceId) || !nodeLookup.ContainsKey(destinationId))
            {
                Debug.LogWarning($"[CircuitGraph] FindAllPaths: source '{sourceId}' or destination '{destinationId}' does not exist.");
                return allPaths;
            }

            var visited = new HashSet<string>();
            var currentPath = new List<CircuitNode>();
            DepthFirstSearchPaths(sourceId, destinationId, visited, currentPath, allPaths);

            Debug.Log($"[CircuitGraph] FindAllPaths: found {allPaths.Count} path(s) from '{sourceId}' to '{destinationId}'.");
            return allPaths;
        }

        private void DepthFirstSearchPaths(string currentId, string destinationId, HashSet<string> visited, List<CircuitNode> currentPath, List<List<CircuitNode>> allPaths)
        {
            visited.Add(currentId);
            currentPath.Add(nodeLookup[currentId]);

            if (currentId == destinationId)
            {
                allPaths.Add(new List<CircuitNode>(currentPath));
            }
            else if (adjacency.TryGetValue(currentId, out var currentEdges))
            {
                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (!visited.Contains(neighborId) && nodeLookup.ContainsKey(neighborId))
                    {
                        DepthFirstSearchPaths(neighborId, destinationId, visited, currentPath, allPaths);
                    }
                }
            }

            currentPath.RemoveAt(currentPath.Count - 1);
            visited.Remove(currentId);
        }

        /// <summary>Rebuilds the node lookup and adjacency caches from `nodes`/`edges` if they're stale.</summary>
        private void EnsureBuilt()
        {
            if (!isDirty && nodeLookup != null)
            {
                return;
            }

            nodeLookup = new Dictionary<string, CircuitNode>();
            adjacency = new Dictionary<string, List<CircuitEdge>>();

            foreach (var node in nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.Id))
                {
                    continue;
                }

                nodeLookup[node.Id] = node;
                if (!adjacency.ContainsKey(node.Id))
                {
                    adjacency[node.Id] = new List<CircuitEdge>();
                }
            }

            foreach (var edge in edges)
            {
                if (edge == null)
                {
                    continue;
                }

                if (!adjacency.TryGetValue(edge.NodeAId, out var listA))
                {
                    listA = new List<CircuitEdge>();
                    adjacency[edge.NodeAId] = listA;
                }
                listA.Add(edge);

                if (!adjacency.TryGetValue(edge.NodeBId, out var listB))
                {
                    listB = new List<CircuitEdge>();
                    adjacency[edge.NodeBId] = listB;
                }
                listB.Add(edge);
            }

            isDirty = false;
        }

        /// <summary>Editor context menu hook to run ValidateCircuit() and see the result/logs without entering Play mode logic elsewhere.</summary>
        [ContextMenu("Debug/Validate Circuit")]
        private void DebugValidateCircuit()
        {
            var state = ValidateCircuit();
            Debug.Log($"[CircuitGraph] Debug/Validate Circuit -> {state}");
        }
    }
}
