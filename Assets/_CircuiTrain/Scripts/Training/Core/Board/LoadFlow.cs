using System;
using System.Collections.Generic;
using CircuiTrain.Graph;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4's currents: a board graph solved as a resistive network (every wire 0 Ω, every load
    /// the resistance that draws its rated current at 230 V), so the clamp meter can read any conductor
    /// and the lighting circuit's total can be held against its breaker. A teaching model of a branch
    /// circuit, not a power-flow study: no power factor, no voltage drop in the wire.
    /// </summary>
    public sealed class LoadFlow
    {
        readonly CircuitTopology graph;
        readonly HashSet<string> devices=new HashSet<string>();
        readonly Dictionary<string,(string a,string b,float ohms)> loads=new Dictionary<string,(string,string,float)>();
        readonly Dictionary<string,float> volts=new Dictionary<string,float>();
        Dictionary<string,string> root;
        /// <summary>Line and neutral are joined by wire alone: no load holds the current back.</summary>
        public bool Short { get; private set; }

        LoadFlow(CircuitTopology g) { graph=g; }

        public static LoadFlow Solve(CircuitTopology g,float supplyVolts)
        {
            var flow=new LoadFlow(g);
            foreach(var node in g.Nodes) if(node.Type==NodeType.Device) flow.devices.Add(node.Id);
            flow.root=flow.Components(null);
            foreach(var device in flow.devices) {
                var ends=new List<string>();
                foreach(var edge in g.Edges) {
                    if(edge.NodeAId==device) ends.Add(edge.NodeBId); else if(edge.NodeBId==device) ends.Add(edge.NodeAId);
                }
                var node=g.Node(device);
                // A load whose two leads are not both connected carries nothing.
                if(ends.Count==2 && node.LoadAmps>0) flow.loads[device]=(ends[0],ends[1],supplyVolts/node.LoadAmps);
            }
            string line=flow.Root(WiringBoard.SupplyLine), neutral=flow.Root(WiringBoard.SupplyNeutral);
            if(line==neutral) { flow.Short=true; return flow; }
            // Every joined group of nodes at one voltage: the supply's two sides fixed, the rest found by
            // relaxing each group toward the conductance-weighted average of its neighbours.
            var v=new Dictionary<string,float>();
            foreach(var (a,b,_) in flow.loads.Values) { v[flow.Root(a)]=0; v[flow.Root(b)]=0; }
            v[line]=supplyVolts; v[neutral]=0;
            var free=new List<string>(); foreach(var r in v.Keys) if(r!=line && r!=neutral) free.Add(r);
            for(int pass=0;pass<600;pass++) {
                float change=0;
                foreach(var r in free) {
                    float sumG=0, sumGV=0;
                    foreach(var (a,b,ohms) in flow.loads.Values) {
                        string ra=flow.Root(a), rb=flow.Root(b); if(ra==rb) continue;
                        if(ra==r) { sumG+=1/ohms; sumGV+=v[rb]/ohms; } else if(rb==r) { sumG+=1/ohms; sumGV+=v[ra]/ohms; }
                    }
                    if(sumG<=0) continue;
                    float next=sumGV/sumG; change=Math.Max(change,Math.Abs(next-v[r])); v[r]=next;
                }
                if(change<1e-4f) break;
            }
            foreach(var pair in v) flow.volts[pair.Key]=pair.Value;
            return flow;
        }

        /// <summary>Union of nodes joined by wire (anything but a load's own leads), leaving out one edge if asked.</summary>
        Dictionary<string,string> Components(string without)
        {
            var parent=new Dictionary<string,string>();
            foreach(var node in graph.Nodes) if(!devices.Contains(node.Id)) parent[node.Id]=node.Id;
            string Find(string x) { while(parent[x]!=x) { parent[x]=parent[parent[x]]; x=parent[x]; } return x; }
            foreach(var edge in graph.Edges) {
                if(edge.Id==without || devices.Contains(edge.NodeAId) || devices.Contains(edge.NodeBId)) continue;
                if(!parent.ContainsKey(edge.NodeAId) || !parent.ContainsKey(edge.NodeBId)) continue;
                string a=Find(edge.NodeAId), b=Find(edge.NodeBId); if(a!=b) parent[a]=b;
            }
            var result=new Dictionary<string,string>();
            foreach(var id in new List<string>(parent.Keys)) result[id]=Find(id);
            return result;
        }
        string Root(string node) => root.TryGetValue(node,out var r) ? r:node;
        float Volts(string node) => volts.TryGetValue(Root(node),out var v) ? v:0;

        /// <summary>The voltage across a load (0 when it is not connected).</summary>
        public float DeviceVolts(string device) => loads.TryGetValue(device,out var l) ? Math.Abs(Volts(l.a)-Volts(l.b)):0;
        /// <summary>The current through a load, in amps.</summary>
        public float DeviceAmps(string device) => loads.TryGetValue(device,out var l) ? Math.Abs(Volts(l.a)-Volts(l.b))/l.ohms:0;

        /// <summary>
        /// The current a clamp round this conductor reads: through a load's own lead, the load's current;
        /// through a wire, the net current of every load beyond it. A wire with another path beside it
        /// (not the only way through) shares its current, so it reads 0 here.
        /// </summary>
        public float EdgeAmps(string edgeId) => EdgeCurrent(edgeId,out _);
        /// <summary>
        /// The same current, and which way it runs: <paramref name="forward"/> is from the edge's node A to
        /// node B (out along the line toward the loads, back along the neutral toward the supply).
        /// </summary>
        public float EdgeCurrent(string edgeId,out bool forward)
        {
            forward=true;
            if(Short) return 0;
            CircuitEdge edge=null; foreach(var e in graph.Edges) if(e.Id==edgeId) { edge=e; break; }
            if(edge==null) return 0;
            if(devices.Contains(edge.NodeAId) || devices.Contains(edge.NodeBId)) {
                // A load's own lead: the current goes into the load from its higher side.
                bool deviceAtB=devices.Contains(edge.NodeBId);
                string device=deviceAtB ? edge.NodeBId:edge.NodeAId, lead=deviceAtB ? edge.NodeAId:edge.NodeBId;
                if(!loads.TryGetValue(device,out var l)) return 0;
                string other=l.a==lead ? l.b:l.a;
                bool into=Volts(lead)>=Volts(other);
                forward=deviceAtB ? into:!into;
                return DeviceAmps(device);
            }
            var cut=Components(edgeId);
            if(!cut.ContainsKey(edge.NodeAId) || !cut.ContainsKey(edge.NodeBId) || cut[edge.NodeAId]==cut[edge.NodeBId]) return 0;
            // The far side of the cut, away from the supply.
            string side=cut[edge.NodeBId];
            bool farIsB=true;
            if(cut[WiringBoard.SupplyLine]==side || cut[WiringBoard.SupplyNeutral]==side) { side=cut[edge.NodeAId]; farIsB=false; }
            float net=0;
            foreach(var (a,b,ohms) in loads.Values) {
                bool inA=cut.TryGetValue(a,out var ra) && ra==side, inB=cut.TryGetValue(b,out var rb) && rb==side;
                if(inA==inB) continue;
                float current=(Volts(a)-Volts(b))/ohms;
                net+=inA ? current:-current;
            }
            // Current leaving the far side through its loads came into it across this conductor.
            forward=net>=0 ? farIsB:!farIsB;
            return Math.Abs(net);
        }
    }
}
