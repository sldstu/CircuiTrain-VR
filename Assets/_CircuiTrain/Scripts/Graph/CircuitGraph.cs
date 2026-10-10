using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Graph
{
    // Node, edge and state types live in CircuiTrain.Circuits (CircuitTypes.cs) so replayed
    // training fixtures share them without referencing this scene assembly.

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
    public class CircuitGraph : MonoBehaviour, ICircuitTopology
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
        /// Runs a BFS-backed validation of the circuit's topology starting from every node
        /// flagged <see cref="CircuitNode.IsPowerSource"/>, and returns the resulting
        /// <see cref="CircuitState"/>. Hazard takes priority over a safe path, which in turn
        /// takes priority over an open circuit, matching how a real fault would dominate
        /// regardless of any correctly wired branch elsewhere on the circuit. The traversal
        /// itself is <see cref="CircuitTopology.Validate(ICircuitTopology)"/>, shared with the
        /// replayed training fixtures.
        /// </summary>
        public CircuitState ValidateCircuit()
        {
            var verdict = CircuitTopology.Validate(nodes, edges);
            LastFaultNode = verdict.FaultNode;
            LastFaultMessage = verdict.FaultMessage;

            if (!nodes.Exists(n => n != null && n.IsPowerSource))
            {
                Debug.Log("[CircuitGraph] ValidateCircuit: no power source node found. State = PowerOff.");
                return CircuitState.PowerOff;
            }

            switch (verdict.State)
            {
                case CircuitState.LiveHazardous:
                    Debug.LogWarning($"[CircuitGraph] {verdict.FaultMessage}");
                    Debug.LogWarning("[CircuitGraph] ValidateCircuit: hazard found. State = LiveHazardous.");
                    break;
                case CircuitState.LiveSafe:
                    Debug.Log("[CircuitGraph] ValidateCircuit: complete safe path found from source to neutral through a device. State = LiveSafe.");
                    break;
                default:
                    Debug.Log("[CircuitGraph] ValidateCircuit: source present but no return path found (open circuit). State = PowerOff.");
                    break;
            }

            return verdict.State;
        }

        /// <summary>
        /// Returns every node reachable from <paramref name="nodeId"/> via any wire, ignoring
        /// conductor type/direction — plain graph connectivity, e.g. for highlighting a wired
        /// cluster in the VR view.
        /// </summary>
        public List<CircuitNode> GetConnectedNodes(string nodeId)
        {
            EnsureBuilt();
            if (!nodeLookup.ContainsKey(nodeId))
            {
                Debug.LogWarning($"[CircuitGraph] GetConnectedNodes: node '{nodeId}' does not exist.");
                return new List<CircuitNode>();
            }

            var result = CircuitTopology.ConnectedNodes(nodes, edges, nodeId);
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
            if (!nodeLookup.ContainsKey(sourceId) || !nodeLookup.ContainsKey(destinationId))
            {
                Debug.LogWarning($"[CircuitGraph] FindAllPaths: source '{sourceId}' or destination '{destinationId}' does not exist.");
                return new List<List<CircuitNode>>();
            }

            var allPaths = CircuitTopology.AllPaths(nodes, edges, sourceId, destinationId);
            Debug.Log($"[CircuitGraph] FindAllPaths: found {allPaths.Count} path(s) from '{sourceId}' to '{destinationId}'.");
            return allPaths;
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
