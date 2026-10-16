using System.Collections.Generic;
using System.Linq;
using CircuiTrain.Graph;

namespace CircuiTrain.Training
{
    /// <summary>What a person is touching while the current is shown (for the shock demonstrations).</summary>
    public enum TouchPoint { None, ApplianceCase, ApplianceMotor, OutletBox }

    /// <summary>
    /// Something plugged into an outlet for a demonstration: an electric fan with its own switch on
    /// the narrow-slot (line) side, a metal case wired to the round ground pin, and optionally a
    /// fault inside it (its line touching the case) and a hand touching it.
    /// </summary>
    public sealed class PluggedAppliance
    {
        public char Outlet='A';
        public bool SwitchOn=true;
        /// <summary>A worn wire inside touches the metal case (the fault a ground is there for).</summary>
        public bool CaseFault;
        public TouchPoint Touch;
    }

    /// <summary>
    /// Damage shown only in the lab's explanations, never part of a job: the red line wire nicked
    /// by a sharp conduit edge, its copper touching the metal outlet box, and a hand on that box.
    /// </summary>
    public sealed class BoxFault
    {
        public bool NickedLine=true;
        public bool HandOnBox;
    }

    /// <summary>
    /// Where current really goes in a board right now, read from the same circuit graph the scoring
    /// uses: the path from the supply's line back to its neutral, which way it runs along each wire,
    /// whether that path has no load (a short) or runs through a person, and which conductors are live.
    /// </summary>
    public sealed class CurrentPath
    {
        /// <summary>The main path's wires in order; <c>forward</c> means the current runs from the edge's node A to node B.</summary>
        public readonly List<(CircuitEdge edge,bool forward)> Edges=new List<(CircuitEdge,bool)>();
        /// <summary>A second path through a person touching live metal, alongside whatever else flows.</summary>
        public readonly List<(CircuitEdge edge,bool forward)> ShockEdges=new List<(CircuitEdge,bool)>();
        /// <summary>Every edge of the graph, for drawing live conductors that carry nothing.</summary>
        public readonly List<CircuitEdge> AllEdges=new List<CircuitEdge>();
        /// <summary>Nodes at line potential: touching them is dangerous even where no current flows.</summary>
        public readonly HashSet<string> LiveNodes=new HashSet<string>();
        public bool Flowing => Edges.Count>0 || ShockEdges.Count>0;
        /// <summary>The main path crosses no load: everything the supply can give, until the breaker trips.</summary>
        public bool Short;
        public bool ThroughPerson => ShockEdges.Count>0;
        public bool Carries(string edgeId) => Edges.Any(e=>e.edge.Id==edgeId) || ShockEdges.Any(e=>e.edge.Id==edgeId);
        /// <summary>Location 4: the current in each conductor drawn, in amps (empty elsewhere: one path, one current).</summary>
        public readonly Dictionary<string,float> Amps=new Dictionary<string,float>();
        /// <summary>Location 4: conductors carrying more current than their size allows (the overload), drawn hot.</summary>
        public readonly HashSet<string> Hot=new HashSet<string>();
        public bool Live(CircuitEdge edge) => LiveNodes.Contains(edge.NodeAId) && LiveNodes.Contains(edge.NodeBId);
    }

    public static class CurrentFlow
    {
        /// <summary>
        /// Location 4: every conductor carrying current, as the load flow has it: a row of lights draws
        /// its current through one home run, so the home run carries all of it. A short is drawn as one.
        /// </summary>
        public static CurrentPath OfLoads(WiringBoard board,float minimumAmps=.05f)
        {
            var g=board.LiveTopology();
            var path=new CurrentPath();
            path.AllEdges.AddRange(g.Edges);
            if(!board.Energized && !board.MachineBreakerOn) return path;
            foreach(var node in CircuitTopology.Reachable(g,WiringBoard.SupplyLine,false,e=>!PersonEdge(e))) path.LiveNodes.Add(node);
            var flow=LoadFlow.Solve(g,WiringBoard.SupplyVolts);
            if(flow.Short) {
                var index=new CircuitTopology.Index(g.Nodes,g.Edges);
                var (main,_)=Route(index,WiringBoard.SupplyLine,WiringBoard.SupplyNeutral,e=>!PersonEdge(e),true);
                if(main!=null) path.Edges.AddRange(main);
                path.Short=true; return path;
            }
            foreach(var edge in g.Edges) {
                float amps=flow.EdgeCurrent(edge.Id,out bool forward);
                if(amps<minimumAmps) continue;
                path.Edges.Add((edge,forward)); path.Amps[edge.Id]=amps;
                // 3.5 mm² (AWG 12) carries 20 A, 5.5 mm² (AWG 10) 30 A: more than that heats the wire.
                float ampacity=edge.Gauge==CircuiTrain.Graph.WireGauge.Awg10 ? 30:edge.Gauge==CircuiTrain.Graph.WireGauge.Awg14 ? 15:20;
                if(amps>ampacity) path.Hot.Add(edge.Id);
            }
            return path;
        }
        public const string Appliance="APPLIANCE", ApplianceSwitch="APPLIANCE-SW", ApplianceCase="APPLIANCE-CASE", Person="PERSON";
        static bool PersonEdge(CircuitEdge edge) => edge.Id=="hand" || edge.Id=="feet";

        /// <summary>
        /// The current through <paramref name="board"/> as it is powered now, with an optional appliance
        /// plugged in and, on the lab wall, an optional nick touching the outlet box.
        /// </summary>
        public static CurrentPath Of(WiringBoard board,PluggedAppliance appliance=null,BoxFault box=null)
        {
            if(board.Layout==BoardLayout.FactoryLighting && appliance==null && box==null) return OfLoads(board);
            var g=board.LiveTopology();
            if(appliance!=null && board.Layout!=BoardLayout.LampTrainer) Plug(g,appliance);
            if(box!=null && board.Layout==BoardLayout.SchoolBond) Nick(g,box,appliance!=null && appliance.Touch!=TouchPoint.None);
            var path=new CurrentPath();
            path.AllEdges.AddRange(g.Edges);
            if(!board.Energized) return path;
            foreach(var node in CircuitTopology.Reachable(g,WiringBoard.SupplyLine,false,e=>!PersonEdge(e))) path.LiveNodes.Add(node);
            var index=new CircuitTopology.Index(g.Nodes,g.Edges);

            // The main path has the fewest loads between line and neutral: one with none is a short and takes the current.
            var (main,loads)=Route(index,WiringBoard.SupplyLine,WiringBoard.SupplyNeutral,e=>!PersonEdge(e),true);
            if(main!=null) { path.Edges.AddRange(main); path.Short=loads==0; }
            // A short trips the breaker at once; otherwise a hand on live metal is a path of its own, to the floor.
            if(!path.Short && index.NodeLookup.ContainsKey(Person)) {
                var (toHand,_)=Route(index,WiringBoard.SupplyLine,Person,e=>e.Id!="feet",false);
                var (toFloor,_)=toHand!=null ? Route(index,Person,WiringBoard.SupplyNeutral,e=>e.Id!="hand",false):(null,0);
                if(toHand!=null && toFloor!=null) { path.ShockEdges.AddRange(toHand); path.ShockEdges.AddRange(toFloor); }
            }
            return path;
        }

        /// <summary>
        /// A path between two nodes over the allowed edges, never out past the supply's neutral. With
        /// <paramref name="countLoads"/> it is the path through the fewest loads (0-1 BFS) and returns
        /// how many; otherwise any path, passing through loads freely (a hand on a motor's live winding).
        /// </summary>
        static (List<(CircuitEdge,bool)> edges,int loads) Route(CircuitTopology.Index index,string from,string to,System.Func<CircuitEdge,bool> allowed,bool countLoads)
        {
            var cost=new Dictionary<string,int> {[from]=0};
            var came=new Dictionary<string,(CircuitEdge edge,string from)>();
            var open=new LinkedList<string>(); open.AddFirst(from);
            while(open.Count>0) {
                string at=open.First.Value; open.RemoveFirst();
                if(at==to || at==WiringBoard.SupplyNeutral && at!=from) continue;
                if(!index.Adjacency.TryGetValue(at,out var edges)) continue;
                foreach(var edge in edges) {
                    if(!allowed(edge)) continue;
                    string next=edge.NodeAId==at ? edge.NodeBId:edge.NodeAId;
                    if(next==null || !index.NodeLookup.TryGetValue(next,out var node)) continue;
                    int step=countLoads && node.Type==NodeType.Device ? 1:0, total=cost[at]+step;
                    if(cost.TryGetValue(next,out int known) && known<=total) continue;
                    cost[next]=total; came[next]=(edge,at);
                    if(step==0) open.AddFirst(next); else open.AddLast(next);
                }
            }
            if(!cost.TryGetValue(to,out int loads)) return (null,0);
            var result=new List<(CircuitEdge,bool)>();
            for(string at=to;at!=from;) { var (edge,previous)=came[at]; result.Add((edge,edge.NodeAId==previous)); at=previous; }
            result.Reverse();
            return (result,loads);
        }
        /// <summary>
        /// The nick in the graph: bare copper of the red line wire against the outlet box. A bonded box
        /// carries it straight down the conduit to the ground bar (a short: the breaker trips); a
        /// floating box just sits at 230 V until a hand on it gives the current a way to the floor.
        /// </summary>
        static void Nick(CircuitTopology g,BoxFault box,bool someoneElseTouches)
        {
            string boxNode=WiringBoard.NodeId(BoardPoint.Box2);
            if(box.NickedLine) g.AddEdge("nick",WiringBoard.NodeId(BoardPoint.ALine),boxNode,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            if(box.HandOnBox && !someoneElseTouches) {
                g.AddNode(Person,NodeType.Device).LoadAmps=.03f;
                g.AddEdge("hand",boxNode,Person,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
                g.AddEdge("feet",Person,WiringBoard.Earth,WireGauge.Awg14,InsulationColor.Other,ConductorType.Ground);
            }
        }
        /// <summary>
        /// The appliance in the graph: line slot → its switch → motor (a load) → neutral slot, the
        /// ground pin to its metal case, the optional inside fault, and a hand down to the floor.
        /// </summary>
        static void Plug(CircuitTopology g,PluggedAppliance a)
        {
            string line=WiringBoard.NodeId(WiringBoard.Screw(a.Outlet,BoardRole.Line)), neutral=WiringBoard.NodeId(WiringBoard.Screw(a.Outlet,BoardRole.Neutral));
            string ground=WiringBoard.NodeId(WiringBoard.Screw(a.Outlet,BoardRole.Ground));
            g.AddNode(ApplianceSwitch,NodeType.Terminal); g.AddNode(Appliance,NodeType.Device).LoadAmps=.3f; g.AddNode(ApplianceCase,NodeType.Terminal);
            g.AddEdge("cord-L",line,ApplianceSwitch,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            if(a.SwitchOn) g.AddEdge("fan-switch",ApplianceSwitch,Appliance,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            g.AddEdge("cord-N",Appliance,neutral,WireGauge.Awg14,InsulationColor.Other,ConductorType.Neutral);
            g.AddEdge("cord-G",ApplianceCase,ground,WireGauge.Awg14,InsulationColor.Green,ConductorType.Ground);
            if(a.CaseFault) g.AddEdge("case-fault",ApplianceSwitch,ApplianceCase,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
            if(a.Touch!=TouchPoint.None) {
                g.AddNode(Person,NodeType.Device).LoadAmps=.03f;
                g.AddEdge("hand",a.Touch==TouchPoint.ApplianceCase ? ApplianceCase:Appliance,Person,WireGauge.Awg14,InsulationColor.Other,ConductorType.Phase);
                g.AddEdge("feet",Person,WiringBoard.Earth,WireGauge.Awg14,InsulationColor.Other,ConductorType.Ground);
            }
        }
    }
}
