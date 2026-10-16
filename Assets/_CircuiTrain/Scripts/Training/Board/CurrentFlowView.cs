using System;
using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Draws a <see cref="CurrentPath"/> on a fixture, seen through whatever covers the wires: glowing
    /// beads along each wire the current takes, moving its way (fast, thick and orange-hot for a short,
    /// pale blue through a person), and a slow red shimmer on live conductors that carry nothing.
    /// It is a teaching x-ray, shown in demonstrations and right after the learner's own action; the
    /// meter stays the way to find out what is live.
    /// </summary>
    public sealed class CurrentFlowView : MonoBehaviour
    {
        public static readonly Color FlowColour=new Color(1f,.80f,.22f), ShortColour=new Color(1f,.36f,.06f), ShockColour=new Color(.35f,.78f,1f), LiveColour=new Color(1f,.12f,.08f), TraceColour=new Color(.22f,.92f,.38f);
        /// <summary>The camera the drawing is seen through: lines keep a readable width on screen, near or far.</summary>
        public Camera ViewCamera;
        /// <summary>Slows the beads with a slow-motion shot (1 is real time for the demonstration).</summary>
        public float TimeScale=1;
        /// <summary>Line width for an ordinary flow, in metres; set per fixture.</summary>
        public float Width=.0045f;
        /// <summary>Fades the whole drawing (the station fades it out at the end of a timed showing).</summary>
        public float Alpha=1;
        enum Kind { Flow, Short, Shock, Live, Trace, Hot }
        readonly List<LineRenderer> lines=new List<LineRenderer>();
        readonly List<Kind> kinds=new List<Kind>();
        readonly List<float> widths=new List<float>();
        /// <summary>Each drawn wire's middle: seen from across the room a wire is drawn wider, close up thinner.</summary>
        readonly List<Vector3> mids=new List<Vector3>();
        Vector3 centre;
        readonly List<Vector3> scratch=new List<Vector3>();
        MaterialPropertyBlock block;
        Material material;
        Func<CircuitEdge,List<Vector3>,bool> route;
        bool showLive;
        ICollection<string> traced;
        int used;
        float travelled, pulse;
        public CurrentPath Path { get; private set; }
        public bool Visible => Path!=null && used>0;
        /// <summary>How many wires are drawn, by what they show (for automated checks).</summary>
        public int Drawn(bool live=false) { int n=0; for(int i=0;i<used;i++) if((kinds[i]==Kind.Live)==live && kinds[i]!=Kind.Trace) n++; return n; }
        public int Traced { get { int n=0; for(int i=0;i<used;i++) if(kinds[i]==Kind.Trace) n++; return n; } }

        /// <summary>Draws <paramref name="current"/>, asking <paramref name="routes"/> for each wire's points from its node A to node B.</summary>
        public void Show(CurrentPath current,Func<CircuitEdge,List<Vector3>,bool> routes,bool live,ICollection<string> trace=null)
        {
            Path=current; route=routes; showLive=live; traced=trace;
            Rebuild();
        }
        /// <summary>Reads the wires' routes again (the fixture rebuilt its meshes).</summary>
        public void Refresh() { if(Path!=null) Rebuild(); }
        public void Hide()
        {
            Path=null; used=0;
            foreach(var line in lines) line.enabled=false;
        }

        void Rebuild()
        {
            used=0;
            centre=Vector3.zero; centreCount=0;
            foreach(var (edge,forward) in Path.Edges) Add(edge,forward,Path.Short ? Kind.Short:Path.Hot.Contains(edge.Id) ? Kind.Hot:Kind.Flow);
            foreach(var (edge,forward) in Path.ShockEdges) Add(edge,forward,Kind.Shock);
            if(showLive) foreach(var edge in Path.AllEdges) if(Path.Live(edge) && !Path.Carries(edge.Id)) Add(edge,true,Kind.Live);
            // A route pointed out (the ground's way to a metal case), drawn steady where no current runs.
            if(traced!=null) foreach(var edge in Path.AllEdges) if(traced.Contains(edge.Id) && !Path.Carries(edge.Id)) Add(edge,true,Kind.Trace);
            for(int i=used;i<lines.Count;i++) lines[i].enabled=false;
            if(centreCount>0) centre/=centreCount;
        }
        int centreCount;
        void Add(CircuitEdge edge,bool forward,Kind kind)
        {
            scratch.Clear();
            if(route==null || !route(edge,scratch) || scratch.Count<2) return;
            if(!forward) scratch.Reverse();
            var line=Line(used); kinds[used]=kind; used++;
            line.positionCount=scratch.Count;
            var mid=Vector3.zero;
            for(int i=0;i<scratch.Count;i++) { line.SetPosition(i,scratch[i]); centre+=scratch[i]; centreCount++; mid+=scratch[i]; }
            mids[used-1]=mid/scratch.Count;
            widths[used-1]=Width*(kind==Kind.Short ? 1.7f:kind==Kind.Shock ? 1.4f:kind==Kind.Live || kind==Kind.Trace ? 1.2f:1f);
            // Where each conductor's current is known (the factory), more amps draw a thicker line.
            if(Path.Amps.TryGetValue(edge.Id,out var amps)) widths[used-1]=Width*Mathf.Lerp(.75f,2.8f,Mathf.Clamp01(amps/22f));
            line.widthMultiplier=widths[used-1];
            line.enabled=true;
        }
        LineRenderer Line(int index)
        {
            while(lines.Count<=index) {
                if(material==null) {
                    var shader=Resources.Load<Shader>("WorkshopPresentation/CurrentFlow");
                    material=new Material(shader!=null ? shader:Shader.Find("Sprites/Default")) {name="Current flow"};
                    block=new MaterialPropertyBlock();
                }
                var go=new GameObject("Current "+lines.Count); go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>();
                line.sharedMaterial=material; line.useWorldSpace=true; line.alignment=LineAlignment.View;
                // Along the line the shader reads metres, so beads keep their spacing on long and short wires alike.
                line.textureMode=LineTextureMode.Tile; line.textureScale=Vector2.one;
                line.numCapVertices=4; line.numCornerVertices=3;
                line.shadowCastingMode=ShadowCastingMode.Off; line.receiveShadows=false; line.lightProbeUsage=LightProbeUsage.Off; line.reflectionProbeUsage=ReflectionProbeUsage.Off;
                line.enabled=false;
                lines.Add(line); kinds.Add(Kind.Flow); widths.Add(Width); mids.Add(Vector3.zero);
            }
            return lines[index];
        }

        void LateUpdate()
        {
            if(used==0) return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f)*TimeScale;
            // Beads move a few centimetres a second: slow enough to follow, quick enough to read as flow.
            travelled+=dt; pulse+=dt;
            for(int i=0;i<used;i++) {
                // Seen from across the room a line widens, so it reads the same as in a close-up: each by its own distance,
                // so a close look at one part of a big wall keeps its lines fine.
                float scale=ViewCamera!=null ? Mathf.Clamp(Vector3.Distance(ViewCamera.transform.position,mids[i])/.30f,1f,3.4f):1f;
                var kind=kinds[i];
                lines[i].widthMultiplier=widths[i]*scale;
                block.SetColor("_Color",kind==Kind.Short || kind==Kind.Hot ? ShortColour:kind==Kind.Shock ? ShockColour:kind==Kind.Live ? LiveColour:kind==Kind.Trace ? TraceColour:FlowColour);
                block.SetFloat("_Phase",travelled*(kind==Kind.Short ? 7f:kind==Kind.Shock ? 2.6f:kind==Kind.Hot ? 3.4f:1.8f));
                block.SetFloat("_Density",(kind==Kind.Short ? 18f:24f)/Mathf.Max(1,scale*.7f));
                block.SetFloat("_Base",kind==Kind.Short ? .7f:kind==Kind.Shock ? .5f:.42f);
                block.SetFloat("_Mode",kind==Kind.Live || kind==Kind.Trace ? 1:0);
                block.SetFloat("_Pulse",.5f+.5f*Mathf.Sin(pulse*4.2f));
                block.SetFloat("_Alpha",Alpha*(kind==Kind.Live ? .85f:1f));
                lines[i].SetPropertyBlock(block);
            }
        }
        void OnDestroy() { if(material!=null) Destroy(material); }
    }
}
