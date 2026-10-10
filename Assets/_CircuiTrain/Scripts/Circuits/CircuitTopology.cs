using System;
using System.Collections.Generic;

namespace CircuiTrain.Graph
{
    /// <summary>Read-only wiring topology shared by the scene graph and the replayable training fixtures.</summary>
    public interface ICircuitTopology
    {
        IReadOnlyList<CircuitNode> Nodes { get; }
        IReadOnlyList<CircuitEdge> Edges { get; }
    }

    /// <summary>Result of one BFS validation pass, including the node where a hazard was found.</summary>
    public readonly struct TopologyVerdict
    {
        public readonly CircuitState State;
        public readonly CircuitNode FaultNode;
        public readonly string FaultMessage;

        public TopologyVerdict(CircuitState state, CircuitNode faultNode, string faultMessage)
        {
            State = state;
            FaultNode = faultNode;
            FaultMessage = faultMessage;
        }
    }

    /// <summary>
    /// Plain, engine-free circuit graph plus the BFS/DFS algorithms that
    /// <c>CircuiTrain.Graph.CircuitGraph</c> exposes on its MonoBehaviour. Training missions
    /// rebuild one of these from their recorded fixture state, so scoring and the live scene
    /// share exactly the same traversal rules.
    ///
    /// Simplified electrical model: current originates at nodes flagged
    /// <see cref="CircuitNode.IsPowerSource"/> and travels along Phase conductor edges. Passing
    /// through a <see cref="NodeType.Device"/> counts as passing through a load. Reaching a
    /// Neutral edge before any device is a short circuit; reaching it after a device closes a
    /// safe loop; touching a Ground edge while energized is a hazard (ground fault).
    /// </summary>
    public sealed class CircuitTopology : ICircuitTopology
    {
        readonly List<CircuitNode> nodes = new List<CircuitNode>();
        readonly List<CircuitEdge> edges = new List<CircuitEdge>();
        public IReadOnlyList<CircuitNode> Nodes => nodes;
        public IReadOnlyList<CircuitEdge> Edges => edges;

        public CircuitNode AddNode(string id, NodeType type, bool isPowerSource = false, TerminalPolarity polarity = TerminalPolarity.Unspecified)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A circuit node needs an id.", nameof(id));
            if (Node(id) != null) throw new InvalidOperationException("Duplicate circuit node '" + id + "'.");
            var node = new CircuitNode(id, type, isPowerSource) { ExpectedPolarity = polarity };
            nodes.Add(node);
            return node;
        }

        public CircuitEdge AddEdge(string id, string nodeAId, string nodeBId, WireGauge gauge, InsulationColor insulation, ConductorType conductor)
        {
            if (Node(nodeAId) == null || Node(nodeBId) == null) throw new InvalidOperationException("Edge '" + id + "' joins a missing node.");
            var edge = new CircuitEdge(id, nodeAId, nodeBId, gauge, insulation, conductor);
            edges.Add(edge);
            return edge;
        }

        public CircuitNode Node(string id)
        {
            foreach (var node in nodes) if (node.Id == id) return node;
            return null;
        }

        /// <summary>Node lookup and adjacency, rebuilt from the topology's lists exactly as the scene graph caches them.</summary>
        public sealed class Index
        {
            public readonly Dictionary<string, CircuitNode> NodeLookup = new Dictionary<string, CircuitNode>();
            public readonly Dictionary<string, List<CircuitEdge>> Adjacency = new Dictionary<string, List<CircuitEdge>>();

            public Index(IReadOnlyList<CircuitNode> nodes, IReadOnlyList<CircuitEdge> edges)
            {
                foreach (var node in nodes)
                {
                    if (node == null || string.IsNullOrEmpty(node.Id)) continue;
                    NodeLookup[node.Id] = node;
                    if (!Adjacency.ContainsKey(node.Id)) Adjacency[node.Id] = new List<CircuitEdge>();
                }
                foreach (var edge in edges)
                {
                    if (edge == null) continue;
                    Add(edge.NodeAId, edge);
                    Add(edge.NodeBId, edge);
                }
            }

            void Add(string nodeId, CircuitEdge edge)
            {
                if (nodeId == null) return;
                if (!Adjacency.TryGetValue(nodeId, out var list)) { list = new List<CircuitEdge>(); Adjacency[nodeId] = list; }
                list.Add(edge);
            }
        }

        /// <summary>
        /// BFS validation from every power source. A hazard takes priority over a safe path,
        /// which takes priority over an open circuit, matching how a real fault dominates
        /// regardless of any correctly wired branch elsewhere.
        /// </summary>
        public static TopologyVerdict Validate(ICircuitTopology graph) => Validate(graph.Nodes, graph.Edges);

        public static TopologyVerdict Validate(IReadOnlyList<CircuitNode> nodes, IReadOnlyList<CircuitEdge> edges)
        {
            var index = new Index(nodes, edges);
            bool anySafe = false;
            bool anySource = false;
            foreach (var source in nodes)
            {
                if (source == null || !source.IsPowerSource || string.IsNullOrEmpty(source.Id)) continue;
                anySource = true;
                var verdict = EvaluateFromSource(index, source.Id);
                if (verdict.State == CircuitState.LiveHazardous) return verdict;
                if (verdict.State == CircuitState.LiveSafe) anySafe = true;
            }
            if (!anySource) return new TopologyVerdict(CircuitState.PowerOff, null, null);
            return new TopologyVerdict(anySafe ? CircuitState.LiveSafe : CircuitState.PowerOff, null, null);
        }

        static TopologyVerdict EvaluateFromSource(Index index, string sourceId)
        {
            var visited = new HashSet<(string nodeId, bool passedDevice)>();
            var queue = new Queue<(string nodeId, bool passedDevice)>();
            queue.Enqueue((sourceId, false));
            visited.Add((sourceId, false));
            bool foundSafeReturn = false;

            while (queue.Count > 0)
            {
                var (currentId, passedDeviceSoFar) = queue.Dequeue();
                var currentNode = index.NodeLookup[currentId];
                bool passedDevice = passedDeviceSoFar || currentNode.Type == NodeType.Device;
                if (!index.Adjacency.TryGetValue(currentId, out var currentEdges)) continue;

                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (neighborId == null || !index.NodeLookup.TryGetValue(neighborId, out var neighborNode)) continue;

                    if (edge.Conductor == ConductorType.Ground)
                        return new TopologyVerdict(CircuitState.LiveHazardous, neighborNode,
                            $"Ground fault: '{currentId}' -> '{neighborId}' carries current on the ground conductor.");

                    if (edge.Conductor == ConductorType.Neutral)
                    {
                        if (!passedDevice)
                            return new TopologyVerdict(CircuitState.LiveHazardous, neighborNode,
                                $"Short circuit: phase reaches neutral at '{neighborId}' without passing through a device.");
                        foundSafeReturn = true;
                        continue;
                    }

                    var stateKey = (neighborId, passedDevice);
                    if (!visited.Add(stateKey)) continue;
                    queue.Enqueue((neighborId, passedDevice));
                }
            }
            return new TopologyVerdict(foundSafeReturn ? CircuitState.LiveSafe : CircuitState.PowerOff, null, null);
        }

        /// <summary>Every node reachable from <paramref name="nodeId"/> along any wire, ignoring conductor type.</summary>
        public static List<CircuitNode> ConnectedNodes(ICircuitTopology graph, string nodeId) => ConnectedNodes(graph.Nodes, graph.Edges, nodeId);

        public static List<CircuitNode> ConnectedNodes(IReadOnlyList<CircuitNode> nodes, IReadOnlyList<CircuitEdge> edges, string nodeId)
        {
            var index = new Index(nodes, edges);
            var result = new List<CircuitNode>();
            if (nodeId == null || !index.NodeLookup.ContainsKey(nodeId)) return result;
            var visited = new HashSet<string> { nodeId };
            var queue = new Queue<string>();
            queue.Enqueue(nodeId);
            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                if (!index.Adjacency.TryGetValue(currentId, out var currentEdges)) continue;
                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (neighborId == null || visited.Contains(neighborId) || !index.NodeLookup.ContainsKey(neighborId)) continue;
                    visited.Add(neighborId);
                    queue.Enqueue(neighborId);
                    result.Add(index.NodeLookup[neighborId]);
                }
            }
            return result;
        }

        /// <summary>DFS enumeration of every simple path between two nodes, ignoring conductor type.</summary>
        public static List<List<CircuitNode>> AllPaths(ICircuitTopology graph, string sourceId, string destinationId) => AllPaths(graph.Nodes, graph.Edges, sourceId, destinationId);

        public static List<List<CircuitNode>> AllPaths(IReadOnlyList<CircuitNode> nodes, IReadOnlyList<CircuitEdge> edges, string sourceId, string destinationId)
        {
            var index = new Index(nodes, edges);
            var allPaths = new List<List<CircuitNode>>();
            if (sourceId == null || destinationId == null || !index.NodeLookup.ContainsKey(sourceId) || !index.NodeLookup.ContainsKey(destinationId)) return allPaths;
            DepthFirst(index, sourceId, destinationId, new HashSet<string>(), new List<CircuitNode>(), allPaths);
            return allPaths;
        }

        static void DepthFirst(Index index, string currentId, string destinationId, HashSet<string> visited, List<CircuitNode> currentPath, List<List<CircuitNode>> allPaths)
        {
            visited.Add(currentId);
            currentPath.Add(index.NodeLookup[currentId]);
            if (currentId == destinationId) allPaths.Add(new List<CircuitNode>(currentPath));
            else if (index.Adjacency.TryGetValue(currentId, out var currentEdges))
            {
                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (neighborId != null && !visited.Contains(neighborId) && index.NodeLookup.ContainsKey(neighborId))
                        DepthFirst(index, neighborId, destinationId, visited, currentPath, allPaths);
                }
            }
            currentPath.RemoveAt(currentPath.Count - 1);
            visited.Remove(currentId);
        }

        /// <summary>
        /// Breadth-first reachability that never expands out of a <see cref="NodeType.Device"/>
        /// unless <paramref name="throughDevices"/> is set. A device that is the start or goal is
        /// still reachable; only passing through it is blocked.
        /// </summary>
        public static HashSet<string> Reachable(ICircuitTopology graph, string startId, bool throughDevices, Func<CircuitEdge, bool> edgeFilter = null)
        {
            var index = new Index(graph.Nodes, graph.Edges);
            var result = new HashSet<string>();
            if (startId == null || !index.NodeLookup.ContainsKey(startId)) return result;
            var queue = new Queue<string>();
            result.Add(startId);
            queue.Enqueue(startId);
            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                var current = index.NodeLookup[currentId];
                if (!throughDevices && current.Type == NodeType.Device && currentId != startId) continue;
                if (!index.Adjacency.TryGetValue(currentId, out var currentEdges)) continue;
                foreach (var edge in currentEdges)
                {
                    if (edgeFilter != null && !edgeFilter(edge)) continue;
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (neighborId == null || !index.NodeLookup.ContainsKey(neighborId) || !result.Add(neighborId)) continue;
                    queue.Enqueue(neighborId);
                }
            }
            return result;
        }

        /// <summary>Fewest devices crossed on any path between two nodes, or -1 when no path exists.</summary>
        public static int DevicesBetween(ICircuitTopology graph, string startId, string goalId)
        {
            var index = new Index(graph.Nodes, graph.Edges);
            if (startId == null || goalId == null || !index.NodeLookup.ContainsKey(startId) || !index.NodeLookup.ContainsKey(goalId)) return -1;
            if (startId == goalId) return 0;
            // 0-1 BFS: entering a device costs one, wires cost nothing.
            var cost = new Dictionary<string, int> { [startId] = 0 };
            var deque = new LinkedList<string>();
            deque.AddFirst(startId);
            while (deque.Count > 0)
            {
                string currentId = deque.First.Value;
                deque.RemoveFirst();
                int currentCost = cost[currentId];
                if (!index.Adjacency.TryGetValue(currentId, out var currentEdges)) continue;
                foreach (var edge in currentEdges)
                {
                    string neighborId = edge.NodeAId == currentId ? edge.NodeBId : edge.NodeAId;
                    if (neighborId == null || !index.NodeLookup.TryGetValue(neighborId, out var neighbor)) continue;
                    int step = neighbor.Type == NodeType.Device && neighborId != goalId ? 1 : 0;
                    int next = currentCost + step;
                    if (cost.TryGetValue(neighborId, out int known) && known <= next) continue;
                    cost[neighborId] = next;
                    if (step == 0) deque.AddFirst(neighborId); else deque.AddLast(neighborId);
                }
            }
            return cost.TryGetValue(goalId, out int total) ? total : -1;
        }
    }
}
