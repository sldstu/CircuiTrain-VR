using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 1's TESDA-style wiring bench: a wall-mounted 230 V trainer supply panel with a
    /// two-pole breaker and pilot light, and a plywood board carrying the output terminal block,
    /// a one-way switch and a lamp holder joined by solid red, yellow and white runs. Geometry is
    /// static and rebuilt only when <see cref="Apply"/> receives a changed <see cref="WiringBoard"/>.
    /// </summary>
    public sealed class WorkshopWiringBoard : MonoBehaviour, IBoardFixture
    {
        public const float BoardWidth=.92f, BoardDepth=.50f, BoardThickness=.018f;
        public const float PlateTop=.016f, WireRadius=.0028f, CopperRadius=.0012f, LoopRadius=.0086f;
        // The workshop's original slotted terminal screw, scaled to the trainer's 36 mm terminal pitch.
        const float ScrewScale=.62f, HeadRadius=.011f*ScrewScale, WasherRadius=.013f*ScrewScale, HeadHalfHeight=.0035f*ScrewScale;
        const float WasherBase=CopperRadius*2, LooseLift=.0055f, RestOffset=.040f, BendRadius=.012f;
        const float BulbLightIntensity=.045f;
        // Board-local terminal screw centres (x,z). Paired screws sit 36 mm apart.
        static readonly Vector2[] PointXZ={
            new Vector2(-.322f,.175f), new Vector2(-.358f,.175f),  // OutL, OutN
            new Vector2(-.038f,0f), new Vector2(-.002f,0f),        // SwIn, SwOut
            new Vector2(.252f,.012f), new Vector2(.288f,.012f) };  // LampL, LampN
        static readonly float[] LaneZ={-.080f,-.110f,-.140f}; // red, yellow, white

        Material plywood, plywoodEdge, steel, enclosure, whitePlastic, blackPlastic, bakelite, brass, zinc, copperMat;
        Material redInsulation, yellowInsulation, whiteInsulation, conduitGray, porcelain, glass, pilotMaterial, ink, lcdInk;
        readonly List<Object> owned=new List<Object>();
        readonly Transform[] screwHeads=new Transform[6];
        readonly Transform[] screwTurns=new Transform[6];
        readonly bool[] tightShown=new bool[6];
        readonly MeshFilter[] copper=new MeshFilter[6];
        readonly MeshFilter[] strays=new MeshFilter[6];
        readonly MeshFilter[] runs=new MeshFilter[3];
        readonly Vector3[] endGrab=new Vector3[6];
        readonly List<Vector3> scratch=new List<Vector3>();
        // The routes the cables were last built along (board space), for showing the current on them.
        readonly List<Vector3>[] runRoutes={new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
        readonly List<Vector3> conduitRoute=new List<Vector3>();
        Transform breakerHandle, switchRocker;
        Light bulbLight, pilotLight;
        Renderer plywoodRenderer;
        /// <summary>World bounds of the plywood itself (not the wall panel), for things that rest on it.</summary>
        public Bounds PlywoodBounds => plywoodRenderer.bounds;
        string appliedKey;
        float wallLocalZ;

        public Transform BreakerTarget { get; private set; }
        public Transform SwitchTarget { get; private set; }
        public Transform LampTarget { get; private set; }
        public Transform SupplyPanel { get; private set; }
        public Transform SwitchBody { get; private set; }
        public Transform LampHolder { get; private set; }
        public Transform RunTarget(BoardWire wire) => runs[(int)wire].transform;
        /// <summary>A point along a run's straight lane, between its two terminals.</summary>
        public Vector3 RunMidpoint(BoardWire wire)
        {
            var a=LocalPoint(wire==BoardWire.Red ? BoardPoint.OutL:wire==BoardWire.Yellow ? BoardPoint.SwOut:BoardPoint.LampN);
            var b=LocalPoint(wire==BoardWire.Red ? BoardPoint.SwIn:wire==BoardWire.Yellow ? BoardPoint.LampL:BoardPoint.OutN);
            return transform.TransformPoint(new Vector3((a.x+b.x)*.5f,WireRadius,LaneZ[(int)wire]));
        }
        public Transform PointTarget(BoardPoint point) => screwHeads[(int)point];
        public bool Built { get; private set; }

        public static Vector3 LocalPoint(BoardPoint point) { var p=PointXZ[(int)point]; return new Vector3(p.x,PlateTop,p.y); }
        public Vector3 TerminalPosition(BoardPoint point) => transform.TransformPoint(LocalPoint(point)+Vector3.up*.004f);
        /// <summary>Where a tool grips this wire end right now (insulation for stripping, copper tip when seated).</summary>
        public Vector3 WireEndPosition(BoardPoint point) => transform.TransformPoint(endGrab[(int)point]);
        public Vector3 RestPosition(BoardPoint point) { var p=LocalPoint(point); return transform.TransformPoint(new Vector3(p.x,WireRadius,p.z-RestOffset)); }
        public Vector3 BreakerPosition => BreakerTarget.position;
        // IBoardFixture: the lamp trainer lies flat, so every screw works straight up and wires are pulled toward the wall.
        public Transform Root => transform;
        public Vector3 WireDirection(BoardPoint point) => transform.TransformDirection(Vector3.forward);
        public Quaternion WorkFrame(BoardPoint point) => transform.rotation;
        public Vector3 ProbeApproach(BoardPoint point) => Vector3.up;
        public Bounds SupportBounds => PlywoodBounds;
        public void PreviewWrap(WiringBoard state,BoardPoint end,BoardPoint screw,float degrees) => PreviewWrap(state,end,degrees);
        public Vector3 SwitchPosition => SwitchTarget.position;
        public Vector3 BulbPosition => LampTarget.position;

        /// <summary>Builds every part under this transform. Its origin is the plywood's top-centre.</summary>
        public void Build(float wallDistance)
        {
            if(Built) return;
            wallLocalZ=wallDistance;
            CreateMaterials();
            BuildPlywood();
            BuildSupplyPanel();
            BuildOutputBlock();
            BuildSwitch();
            BuildLampHolder();
            for(int i=0;i<6;i++) BuildTerminal((BoardPoint)i);
            for(int i=0;i<3;i++) runs[i]=MeshObject(transform,"Wire run "+(BoardWire)i,i==0 ? redInsulation:i==1 ? yellowInsulation:whiteInsulation);
            for(int i=0;i<6;i++) {
                copper[i]=MeshObject(transform,"Copper end "+(BoardPoint)i,copperMat);
                strays[i]=MeshObject(transform,"Loose strands "+(BoardPoint)i,copperMat);
            }
            BuildClips();
            Built=true;
            Apply(DefaultBoard(),true);
        }

        static WiringBoard DefaultBoard() => WiringBoard.Completed();

        // ---------------------------------------------------------------- state
        /// <summary>Shows a board state. Cable meshes rebuild only when a termination changed.</summary>
        public void Apply(WiringBoard state,bool force=false)
        {
            if(!Built || state==null) return;
            string key=Key(state);
            if(force || key!=appliedKey) {
                appliedKey=key;
                for(int i=0;i<6;i++) BuildEnd(state,(BoardPoint)i);
                BuildRun(state,BoardWire.Red,BoardPoint.OutL,BoardPoint.SwIn);
                BuildRun(state,BoardWire.Yellow,BoardPoint.SwOut,BoardPoint.LampL);
                BuildRun(state,BoardWire.White,BoardPoint.LampN,BoardPoint.OutN);
                for(int i=0;i<6;i++) {
                    tightShown[i]=state.Tight((BoardPoint)i);
                    SetScrew((BoardPoint)i,0,tightShown[i] ? 0:1);
                }
            }
            bool energized=state.BreakerState==BreakerState.On;
            // Handle up is ON, down is OFF; a trip leaves it in the middle.
            breakerHandle.localRotation=Quaternion.Euler(state.BreakerState==BreakerState.On ? 38:state.BreakerState==BreakerState.Off ? -38:-6,0,0);
            pilotMaterial.SetColor("_EmissionColor",energized ? new Color(1f,.12f,.06f)*1.6f:Color.black);
            pilotMaterial.color=energized ? new Color(1f,.35f,.25f):new Color(.32f,.06f,.05f);
            pilotLight.enabled=energized;
            switchRocker.localRotation=Quaternion.Euler(state.SwitchOn ? 9:-9,0,0);
        }

        BoardPoint wrapPoint;
        float wrapDegrees;
        /// <summary>
        /// Shows an unseated, stripped end being wrapped around its screw while the pliers circle it:
        /// positive degrees clockwise, negative counter-clockwise, 0 shows <paramref name="state"/> as it is.
        /// </summary>
        public void PreviewWrap(WiringBoard state,BoardPoint point,float degrees)
        {
            if(!Built || state==null) return;
            wrapPoint=point; wrapDegrees=degrees;
            Apply(state,true);
        }
        bool Wrapping(WiringBoard state,BoardPoint point)
        {
            if(wrapDegrees==0 || point!=wrapPoint) return false;
            var end=state.End(point);
            return !end.Seated && end.Strip!=StripLength.None;
        }

        MeshFilter stripCopper, stripSlug;
        /// <summary>
        /// Shows insulation being pulled off an unseated end: <paramref name="pull"/> 0..1 slides the
        /// cut insulation slug toward the terminal and exposes copper behind it. Negative hides it.
        /// </summary>
        public void PreviewStrip(BoardPoint point,float pull)
        {
            if(!Built) return;
            if(stripCopper==null) { stripCopper=MeshObject(transform,"Strip preview copper",copperMat); stripSlug=MeshObject(transform,"Strip preview insulation",whiteInsulation); }
            bool show=pull>=0;
            stripCopper.gameObject.SetActive(show); stripSlug.gameObject.SetActive(show);
            if(!show) return;
            var wire=WiringBoard.WireAt(point);
            stripSlug.GetComponent<MeshRenderer>().sharedMaterial=wire==BoardWire.Red ? redInsulation:wire==BoardWire.Yellow ? yellowInsulation:whiteInsulation;
            var t=LocalPoint(point); var rest=new Vector3(t.x,WireRadius,t.z-RestOffset);
            float exposed=Mathf.Clamp01(pull)*WiringBoard.StripCentimetresPerPull*.01f;
            copper[(int)point].sharedMesh.Clear(); strays[(int)point].sharedMesh.Clear();
            BuildTube(stripCopper.sharedMesh,new List<Vector3>{rest,rest+Vector3.forward*Mathf.Max(.0005f,exposed)},CopperRadius,.001f,8);
            BuildTube(stripSlug.sharedMesh,new List<Vector3>{rest+Vector3.forward*exposed,rest+Vector3.forward*(exposed+.014f)},WireRadius,.001f,10);
        }
        /// <summary>Lamp glow is driven separately so a flicker or trip can override it.</summary>
        public void SetLamp(float brightness)
        {
            brightness=Mathf.Clamp01(brightness);
            bulbLight.enabled=brightness>.01f; bulbLight.intensity=BulbLightIntensity*brightness;
            glass.SetColor("_EmissionColor",new Color(1f,.70f,.32f)*(1.5f*brightness));
            glass.color=Color.Lerp(new Color(.86f,.87f,.84f),new Color(1f,.94f,.76f),brightness);
        }

        static string Key(WiringBoard state)
        {
            var sb=new System.Text.StringBuilder(64);
            foreach(var point in WiringBoard.Points) {
                var e=state.End(point);
                sb.Append((int)e.Strip).Append((int)e.Wrap).Append(e.Seated ? 1:0).Append(e.StrayStrands ? 1:0).Append(state.Tight(point) ? 1:0).Append('|');
            }
            return sb.ToString();
        }

        void BuildEnd(WiringBoard state,BoardPoint point)
        {
            var end=state.End(point); int i=(int)point;
            var t=LocalPoint(point); var n=LocalPoint(WiringBoard.Neighbour(point));
            float side=Mathf.Sign(n.x-t.x);
            float h=PlateTop+CopperRadius;
            scratch.Clear();
            var strayRoutes=new List<List<Vector3>>();
            if(Wrapping(state,point)) {
                // Part-way through the pliers' circle: the copper bends round the screw as far as it has been turned.
                bool ccw=wrapDegrees<0;
                float sweep=Mathf.Min(Mathf.Abs(wrapDegrees),ccw || end.Strip==StripLength.Long ? 270:235);
                float back=end.Strip==StripLength.Long ? .032f:.011f;
                var centre=new Vector3(t.x,h,t.z);
                if(ccw) { scratch.Add(new Vector3(t.x+LoopRadius,h,t.z-back)); scratch.Add(new Vector3(t.x+LoopRadius,h,t.z)); Arc(centre,LoopRadius,h,90,90-sweep,scratch); }
                else { scratch.Add(new Vector3(t.x-LoopRadius,h,t.z-back)); scratch.Add(new Vector3(t.x-LoopRadius,h,t.z-.0015f)); Arc(centre,LoopRadius,h,270,270+sweep,scratch); }
                if(end.StrayStrands) strayRoutes.AddRange(Splay(new Vector3(t.x+side*LoopRadius,h,t.z-.002f),new Vector3(side,0,-.15f).normalized,Mathf.Abs(n.x-t.x)-HeadRadius*.6f,h));
                endGrab[i]=scratch[0]+Vector3.forward*.004f;
            } else if(!end.Seated) {
                var rest=new Vector3(t.x,WireRadius,t.z-RestOffset);
                endGrab[i]=rest;
                if(end.Strip!=StripLength.None) {
                    float length=end.Strip==StripLength.Long ? .034f:.016f;
                    scratch.Add(rest); scratch.Add(rest+Vector3.forward*length);
                    endGrab[i]=rest+Vector3.forward*(length*.6f);
                    if(end.StrayStrands) strayRoutes.AddRange(Splay(rest+Vector3.forward*length,new Vector3(side,0,.6f).normalized,.010f,WireRadius));
                }
            } else {
                bool pushedOut=end.Wrap==WireWrap.CounterClockwise && state.Tight(point);
                if(end.Wrap==WireWrap.CounterClockwise) {
                    // Wrapped against the screw's tightening direction: tightening squeezes it out.
                    var centre=pushedOut ? new Vector3(t.x+.0015f,h,t.z-.0065f):new Vector3(t.x,h,t.z);
                    float r=pushedOut ? LoopRadius*1.7f:LoopRadius;
                    var start=new Vector3(centre.x+r,h,t.z-(end.Strip==StripLength.Long ? .032f:.011f));
                    scratch.Add(start); scratch.Add(new Vector3(centre.x+r,h,centre.z));
                    Arc(centre,r,h,90,pushedOut ? -110:-180,scratch);
                } else {
                    float insulationBack=end.Strip==StripLength.Long ? .032f:.011f;
                    scratch.Add(new Vector3(t.x-LoopRadius,h,t.z-insulationBack));
                    scratch.Add(new Vector3(t.x-LoopRadius,h,t.z-.0015f));
                    Arc(new Vector3(t.x,h,t.z),LoopRadius,h,270,end.Strip==StripLength.Long ? 540:505,scratch);
                    if(end.Strip==StripLength.Long) {
                        // The excess bare copper runs on and touches the neighbouring screw.
                        scratch.Add(new Vector3(n.x-side*(HeadRadius*.55f),h,n.z-.0018f));
                    }
                    if(end.StrayStrands) strayRoutes.AddRange(Splay(new Vector3(t.x+side*LoopRadius,h,t.z-.002f),new Vector3(side,0,-.15f).normalized,Mathf.Abs(n.x-t.x)-HeadRadius*.6f,h));
                }
                endGrab[i]=scratch.Count>0 ? scratch[0]+Vector3.forward*.004f:t;
            }
            BuildTube(copper[i].sharedMesh,scratch,CopperRadius,.0012f,8);
            BuildStrays(strays[i].sharedMesh,strayRoutes);
        }

        internal static List<List<Vector3>> Splay(Vector3 from,Vector3 direction,float length,float height)
        {
            var result=new List<List<Vector3>>();
            for(int s=-1;s<=1;s++) {
                var dir=(Quaternion.Euler(0,s*9f,0)*direction).normalized;
                var mid=from+dir*(length*.55f)+new Vector3(0,.0008f*(s+1),0);
                var tip=from+dir*length; tip.y=height+.0004f*s;
                result.Add(new List<Vector3>{from,mid,tip});
            }
            return result;
        }

        void BuildStrays(Mesh mesh,List<List<Vector3>> routes)
        {
            if(routes.Count==0) { mesh.Clear(); return; }
            var combine=new CombineInstance[routes.Count];
            var temp=new Mesh[routes.Count];
            for(int i=0;i<routes.Count;i++) {
                temp[i]=new Mesh(); CableMesh.Build(temp[i],routes[i],.00038f,.002f,5);
                combine[i]=new CombineInstance {mesh=temp[i],transform=Matrix4x4.identity};
            }
            mesh.Clear(); mesh.CombineMeshes(combine,true,true);
            foreach(var m in temp) Kill(m);
        }

        internal static void Arc(Vector3 centre,float radius,float height,float fromDegrees,float toDegrees,List<Vector3> output)
        {
            int steps=Mathf.Max(4,Mathf.CeilToInt(Mathf.Abs(toDegrees-fromDegrees)/12f));
            for(int s=1;s<=steps;s++) {
                float a=Mathf.Lerp(fromDegrees,toDegrees,(float)s/steps)*Mathf.Deg2Rad;
                // Clock angle: 0° points to +z (toward the wall), 90° to +x. Increasing is clockwise from above.
                output.Add(new Vector3(centre.x+radius*Mathf.Sin(a),height,centre.z+radius*Mathf.Cos(a)));
            }
        }

        void BuildRun(WiringBoard state,BoardWire wire,BoardPoint a,BoardPoint b)
        {
            float lane=LaneZ[(int)wire];
            var route=new List<Vector3>();
            AppendApproach(state,a,lane,route,false);
            var tail=new List<Vector3>();
            AppendApproach(state,b,lane,tail,true);
            route.AddRange(tail);
            BuildTube(runs[(int)wire].sharedMesh,route,WireRadius,BendRadius,10);
            runRoutes[(int)wire].Clear(); runRoutes[(int)wire].AddRange(route);
        }

        // ---------------------------------------------------------------- the current
        /// <summary>
        /// A graph wire as points from its node A to node B: the runs along their own cables, the
        /// supply from the breaker down the conduit, the switch across its contacts, the lamp up through
        /// its filament, and bare copper from screw to screw.
        /// </summary>
        public bool CurrentRoute(CircuiTrain.Graph.CircuitEdge edge,List<Vector3> world)
        {
            world.Clear();
            switch(edge.Id) {
                case "wire-Red": return RunRoute(BoardWire.Red,BoardPoint.OutL,BoardPoint.SwIn,world);
                case "wire-Yellow": return RunRoute(BoardWire.Yellow,BoardPoint.SwOut,BoardPoint.LampL,world);
                case "wire-White": return RunRoute(BoardWire.White,BoardPoint.LampN,BoardPoint.OutN,world);
                case "switch-contacts": {
                    var up=transform.up*.014f;
                    world.Add(TerminalPosition(BoardPoint.SwIn)); world.Add(TerminalPosition(BoardPoint.SwIn)+up);
                    world.Add(TerminalPosition(BoardPoint.SwOut)+up); world.Add(TerminalPosition(BoardPoint.SwOut));
                    return true;
                }
                case "lamp-centre":
                    world.Add(TerminalPosition(BoardPoint.LampL)); world.Add(LampHolder.TransformPoint(new Vector3(-.006f,.035f,-.01f)));
                    world.Add(LampHolder.TransformPoint(new Vector3(-.004f,.07f,0))); world.Add(LampTarget.position);
                    return true;
                case "lamp-shell":
                    world.Add(LampTarget.position); world.Add(LampHolder.TransformPoint(new Vector3(.004f,.07f,0)));
                    world.Add(LampHolder.TransformPoint(new Vector3(.006f,.035f,-.01f))); world.Add(TerminalPosition(BoardPoint.LampN));
                    return true;
                case "cb-out": return SupplyRoute(BoardPoint.OutL,.0032f,world);
                case "cb-neutral": return SupplyRoute(BoardPoint.OutN,-.0032f,world);
            }
            if(edge.Id.StartsWith("bare-copper-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var a) && WiringBoard.TryPointOfNode(edge.NodeBId,out var b)) {
                world.Add(TerminalPosition(a)); world.Add(Vector3.Lerp(TerminalPosition(a),TerminalPosition(b),.5f)+transform.up*.002f); world.Add(TerminalPosition(b));
                return true;
            }
            return false;
        }
        bool RunRoute(BoardWire wire,BoardPoint a,BoardPoint b,List<Vector3> world)
        {
            var route=runRoutes[(int)wire]; if(route.Count<2) return false;
            world.Add(TerminalPosition(a));
            foreach(var p in route) world.Add(transform.TransformPoint(p));
            world.Add(TerminalPosition(b));
            return true;
        }
        /// <summary>From the breaker down the conduit to the output block, line and neutral side by side.</summary>
        bool SupplyRoute(BoardPoint terminal,float side,List<Vector3> world)
        {
            if(conduitRoute.Count<2) return false;
            world.Add(BreakerTarget.position);
            foreach(var p in conduitRoute) world.Add(transform.TransformPoint(p+new Vector3(side,0,0)));
            world.Add(TerminalPosition(terminal));
            return true;
        }

        void AppendApproach(WiringBoard state,BoardPoint point,float lane,List<Vector3> route,bool reverse)
        {
            var end=state.End(point); var t=LocalPoint(point);
            var points=new List<Vector3>();
            bool wrapping=Wrapping(state,point);
            if(!end.Seated && !wrapping) {
                var rest=new Vector3(t.x,WireRadius,t.z-RestOffset);
                points.Add(rest); points.Add(new Vector3(t.x,WireRadius,lane));
            } else {
                bool ccw=wrapping ? wrapDegrees<0:end.Wrap==WireWrap.CounterClockwise;
                bool pushedOut=!wrapping && ccw && state.Tight(point);
                float x=ccw ? t.x+(pushedOut ? .0015f+LoopRadius*1.7f:LoopRadius):t.x-LoopRadius;
                float back=end.Strip==StripLength.Long ? .032f:.011f;
                float h=PlateTop+CopperRadius;
                points.Add(new Vector3(x,h,t.z-back));
                points.Add(new Vector3(x,h,t.z-back-.012f));
                points.Add(new Vector3(x,WireRadius,t.z-back-.040f));
                points.Add(new Vector3(x,WireRadius,lane));
            }
            if(reverse) points.Reverse();
            route.AddRange(points);
        }

        void BuildTube(Mesh mesh,List<Vector3> route,float radius,float bend,int sides)
        {
            if(route.Count<2) { mesh.Clear(); return; }
            CableMesh.Build(mesh,route,radius,bend,sides);
        }

        // ---------------------------------------------------------------- construction
        void CreateMaterials()
        {
            plywood=Lit("Plywood board",new Color(.80f,.66f,.47f),.18f); plywood.mainTexture=Track(PlywoodTexture());
            plywoodEdge=Lit("Plywood edge",new Color(.62f,.48f,.32f),.12f);
            enclosure=Lit("Panel powder coat",new Color(.60f,.63f,.65f),.42f); enclosure.SetFloat("_Metallic",.25f);
            steel=Lit("Panel steel",new Color(.70f,.72f,.74f),.55f); steel.SetFloat("_Metallic",.7f);
            whitePlastic=Lit("Device white",new Color(.92f,.92f,.90f),.45f);
            blackPlastic=Lit("Handle black",new Color(.05f,.055f,.06f),.35f);
            bakelite=Lit("Terminal block bakelite",new Color(.18f,.17f,.16f),.32f);
            brass=Lit("Brass screw",new Color(.80f,.63f,.30f),.62f); brass.SetFloat("_Metallic",.9f);
            zinc=Lit("Zinc screw",new Color(.74f,.76f,.78f),.62f); zinc.SetFloat("_Metallic",.9f);
            copperMat=Lit("Bare copper",new Color(.96f,.56f,.30f),.55f); copperMat.SetFloat("_Metallic",.55f);
            redInsulation=Lit("Line red THHN",new Color(.74f,.06f,.05f),.48f);
            yellowInsulation=Lit("Switch-leg yellow THHN",new Color(.93f,.74f,.08f),.48f);
            whiteInsulation=Lit("Return white THHN",new Color(.93f,.93f,.90f),.48f);
            conduitGray=Lit("Flexible conduit",new Color(.42f,.44f,.46f),.30f);
            porcelain=Lit("Lamp holder porcelain",new Color(.95f,.94f,.90f),.70f);
            glass=Lit("Frosted bulb",new Color(.86f,.87f,.84f),.85f); glass.EnableKeyword("_EMISSION");
            pilotMaterial=Lit("Pilot lens",new Color(.32f,.06f,.05f),.9f); pilotMaterial.EnableKeyword("_EMISSION");
            ink=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="Label ink",color=new Color(.08f,.08f,.08f)}; Track(ink);
            lcdInk=ink;
        }
        Material Lit(string name,Color color,float smoothness)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=name,color=color};
            m.SetFloat("_Smoothness",smoothness); Track(m); return m;
        }
        T Track<T>(T item) where T:Object { owned.Add(item); return item; }
        static void Kill(Object item) { if(item==null) return; if(Application.isPlaying) Destroy(item); else DestroyImmediate(item); }

        static Texture2D PlywoodTexture()
        {
            const int w=256,h=128;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true) {name="Plywood grain",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float u=x/(float)w, v=y/(float)h;
                // Fine, mostly straight face-veneer grain.
                float grain=Mathf.Sin((v*96f+Mathf.PerlinNoise(u*1.5f,v*3f)*2.2f)*Mathf.PI)*.5f+.5f;
                float speck=Mathf.PerlinNoise(u*60f,v*60f);
                float k=.93f+.05f*grain-.03f*speck;
                pixels[y*w+x]=new Color(k,k*.97f,k*.92f,1);
            }
            texture.SetPixels32(pixels); texture.Apply(true); return texture;
        }

        Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider) Kill(go.GetComponent<Collider>());
            return go.transform;
        }
        Transform Cylinder(Transform parent,string name,Vector3 position,float radius,float height,Material material,Vector3 euler=default)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            go.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=material; Kill(go.GetComponent<Collider>());
            return go.transform;
        }
        Transform Sphere(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material; Kill(go.GetComponent<Collider>());
            return go.transform;
        }
        Transform Group(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=position; return t;
        }
        MeshFilter MeshObject(Transform parent,string name,Material material)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false);
            var filter=go.AddComponent<MeshFilter>(); var mesh=Track(new Mesh {name=name}); mesh.MarkDynamic(); filter.sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=material; return filter;
        }
        TextMesh Label(Transform parent,string name,string text,Vector3 position,float size,Color color,Vector3 euler)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            var label=go.AddComponent<TextMesh>(); label.text=text; label.fontSize=64; label.characterSize=size; label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center; label.color=color; label.fontStyle=FontStyle.Bold;
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
            return label;
        }
        static readonly Vector3 FlatLabel=new Vector3(90,0,0);

        void BuildPlywood()
        {
            var board=Box(transform,"Plywood wiring board",new Vector3(0,-BoardThickness*.5f,0),new Vector3(BoardWidth,BoardThickness,BoardDepth),plywood);
            plywoodRenderer=board.GetComponent<Renderer>();
            board.GetComponent<Renderer>().sharedMaterial.mainTextureScale=new Vector2(2.2f,1.3f);
            // Thin darker veneer bands make the plywood edge read as a laminated board.
            for(int band=0;band<3;band++) {
                float y=-BoardThickness*(.2f+band*.3f);
                Box(transform,"Front ply line "+band,new Vector3(0,y,-BoardDepth*.5f-.0003f),new Vector3(BoardWidth*.999f,.0016f,.0006f),plywoodEdge);
            }
        }

        void BuildSupplyPanel()
        {
            // The panel hangs on the wall behind the bench, like a booth's trainer supply.
            float panelDepth=.085f, panelZ=wallLocalZ-panelDepth*.5f;
            SupplyPanel=Group(transform,"Wall trainer supply panel",new Vector3(-.33f,.215f,panelZ));
            Box(SupplyPanel,"Enclosure",Vector3.zero,new Vector3(.24f,.30f,panelDepth),enclosure);
            Box(SupplyPanel,"Front cover",new Vector3(0,0,-panelDepth*.5f-.002f),new Vector3(.226f,.286f,.004f),enclosure);
            Box(SupplyPanel,"Breaker window",new Vector3(-.035f,-.01f,-panelDepth*.5f-.0045f),new Vector3(.072f,.11f,.002f),blackPlastic);
            Box(SupplyPanel,"Label plate",new Vector3(0,.112f,-panelDepth*.5f-.0045f),new Vector3(.20f,.042f,.0015f),whitePlastic);
            Label(SupplyPanel,"Panel title","TRAINER SUPPLY",new Vector3(0,.119f,-panelDepth*.5f-.0058f),.0016f,new Color(.1f,.1f,.1f),Vector3.zero);
            Label(SupplyPanel,"Panel rating","230 V AC · 60 Hz",new Vector3(0,.103f,-panelDepth*.5f-.0058f),.0011f,new Color(.15f,.15f,.15f),Vector3.zero);
            // Two-pole breaker: two white modules with one tied handle.
            var breaker=Group(SupplyPanel,"Two-pole breaker 15 A",new Vector3(-.035f,-.01f,-panelDepth*.5f-.006f));
            Box(breaker,"Breaker body",new Vector3(0,0,-.006f),new Vector3(.064f,.095f,.016f),whitePlastic);
            Box(breaker,"Pole divider",new Vector3(0,0,-.0145f),new Vector3(.0012f,.06f,.002f),Lit("Breaker divider",new Color(.78f,.78f,.76f),.4f));
            Label(breaker,"Breaker rating","C15  2P",new Vector3(0,-.036f,-.0146f),.0010f,new Color(.1f,.1f,.1f),Vector3.zero);
            Label(breaker,"ON mark","ON",new Vector3(.025f,.034f,-.0146f),.0009f,new Color(.1f,.45f,.15f),Vector3.zero);
            Label(breaker,"OFF mark","OFF",new Vector3(.025f,-.026f,-.0146f),.0009f,new Color(.6f,.08f,.06f),Vector3.zero);
            breakerHandle=Group(breaker,"Tied handle pivot",new Vector3(0,0,-.008f));
            Box(breakerHandle,"Handle",new Vector3(0,0,-.015f),new Vector3(.050f,.014f,.026f),blackPlastic);
            Box(breakerHandle,"Handle tie bar",new Vector3(0,0,-.0285f),new Vector3(.054f,.007f,.003f),blackPlastic);
            BreakerTarget=breaker;
            var hit=breaker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,0,-.012f); hit.size=new Vector3(.07f,.10f,.04f);
            // Pilot light shows when the output is energized.
            var pilot=Group(SupplyPanel,"Pilot light",new Vector3(.065f,-.005f,-panelDepth*.5f-.004f));
            Cylinder(pilot,"Pilot bezel",new Vector3(0,0,-.002f),.012f,.004f,steel,new Vector3(90,0,0));
            Sphere(pilot,"Pilot lens",new Vector3(0,0,-.006f),new Vector3(.016f,.016f,.010f),pilotMaterial);
            Label(SupplyPanel,"Pilot label","POWER",new Vector3(.065f,-.030f,-panelDepth*.5f-.0045f),.0010f,new Color(.12f,.12f,.12f),Vector3.zero);
            var pilotGlow=new GameObject("Pilot glow"); pilotGlow.transform.SetParent(pilot,false); pilotGlow.transform.localPosition=new Vector3(0,0,-.035f);
            pilotLight=pilotGlow.AddComponent<Light>(); pilotLight.type=LightType.Point; pilotLight.range=.09f; pilotLight.intensity=.0008f;
            pilotLight.color=new Color(1,.25f,.15f); pilotLight.shadows=LightShadows.None; pilotLight.enabled=false;
            // Mounting screws on the cover corners.
            foreach(var corner in new[]{new Vector2(-.1f,.13f),new Vector2(.1f,.13f),new Vector2(-.1f,-.13f),new Vector2(.1f,-.13f)})
                Cylinder(SupplyPanel,"Cover screw",new Vector3(corner.x,corner.y,-panelDepth*.5f-.0045f),.0035f,.002f,zinc,new Vector3(90,0,0));
            // Flexible conduit from the panel down to the board's output terminal block.
            var conduit=MeshObject(transform,"Supply flexible conduit",conduitGray);
            var bottom=new Vector3(-.33f,.215f-.15f,panelZ);
            var route=new List<Vector3>{bottom,new Vector3(-.33f,-BoardThickness+.0085f,panelZ),new Vector3(-.33f,-BoardThickness+.0085f,BoardDepth*.5f+.02f),
                new Vector3(-.336f,.009f,BoardDepth*.5f-.02f),new Vector3(-.34f,.009f,.215f)};
            CableMesh.Build(conduit.sharedMesh,route,.0085f,.03f,12);
            conduitRoute.Clear(); conduitRoute.AddRange(route);
            Cylinder(SupplyPanel,"Conduit connector",new Vector3(0,-.153f,0),.011f,.012f,steel);
        }

        void BuildOutputBlock()
        {
            var block=Group(transform,"Supply output terminal block",new Vector3(-.34f,0,.19f));
            Box(block,"Block body",new Vector3(0,PlateTop*.5f,0),new Vector3(.088f,PlateTop,.05f),bakelite);
            Box(block,"Barrier",new Vector3(0,PlateTop+.004f,-.008f),new Vector3(.003f,.008f,.032f),bakelite);
            Label(block,"N mark","N",new Vector3(-.018f,PlateTop+.0002f,.017f),.0016f,new Color(.92f,.92f,.92f),FlatLabel);
            Label(block,"L mark","L",new Vector3(.018f,PlateTop+.0002f,.017f),.0016f,new Color(1f,.55f,.45f),FlatLabel);
        }

        void BuildSwitch()
        {
            var sw=Group(transform,"One-way switch",new Vector3(-.02f,0,.055f));
            Box(sw,"Switch box",new Vector3(0,.015f,0),new Vector3(.075f,.03f,.052f),whitePlastic);
            Box(sw,"Terminal plate",new Vector3(0,PlateTop*.5f,-.05f),new Vector3(.075f,PlateTop,.045f),whitePlastic);
            switchRocker=Group(sw,"Rocker pivot",new Vector3(0,.031f,.002f));
            Box(switchRocker,"Rocker",new Vector3(0,.003f,0),new Vector3(.036f,.007f,.040f),whitePlastic);
            Label(switchRocker,"Rocker on mark","I",new Vector3(0,.0068f,-.012f),.0012f,new Color(.2f,.2f,.2f),FlatLabel);
            Label(switchRocker,"Rocker off mark","O",new Vector3(0,.0068f,.012f),.0012f,new Color(.2f,.2f,.2f),FlatLabel);
            Label(sw,"Line mark","L",new Vector3(-.018f,PlateTop+.0002f,-.068f),.0013f,new Color(.25f,.25f,.25f),FlatLabel);
            Label(sw,"Load mark","1",new Vector3(.018f,PlateTop+.0002f,-.068f),.0013f,new Color(.25f,.25f,.25f),FlatLabel);
            SwitchTarget=switchRocker; SwitchBody=sw;
            var hit=switchRocker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.004f,0); hit.size=new Vector3(.05f,.02f,.05f);
        }

        void BuildLampHolder()
        {
            var holder=Group(transform,"Lamp holder",new Vector3(.27f,0,.075f));
            Cylinder(holder,"Holder base",new Vector3(0,.011f,0),.045f,.022f,porcelain);
            Cylinder(holder,"Holder collar",new Vector3(0,.030f,0),.022f,.016f,porcelain);
            Cylinder(holder,"Lamp base E27",new Vector3(0,.045f,0),.0135f,.016f,zinc);
            Cylinder(holder,"Bulb neck",new Vector3(0,.060f,0),.016f,.014f,glass);
            Sphere(holder,"Bulb",new Vector3(0,.095f,0),new Vector3(.060f,.064f,.060f),glass);
            Box(holder,"Terminal plate",new Vector3(0,PlateTop*.5f,-.063f),new Vector3(.075f,PlateTop,.03f),porcelain);
            Label(holder,"L mark","L",new Vector3(-.018f,PlateTop+.0002f,-.075f),.0013f,new Color(.55f,.38f,.10f),FlatLabel);
            Label(holder,"N mark","N",new Vector3(.018f,PlateTop+.0002f,-.075f),.0013f,new Color(.35f,.35f,.35f),FlatLabel);
            // Point lights fall off with distance squared: a light right at the bulb burns out
            // everything a few centimetres away, so the glow comes from higher up and stays soft.
            var glow=new GameObject("Bulb light"); glow.transform.SetParent(holder,false); glow.transform.localPosition=new Vector3(0,.24f,0);
            bulbLight=glow.AddComponent<Light>(); bulbLight.type=LightType.Point; bulbLight.range=1.2f; bulbLight.intensity=0;
            bulbLight.color=new Color(1,.80f,.48f); bulbLight.shadows=LightShadows.None; bulbLight.enabled=false;
            LampTarget=holder.Find("Bulb"); LampHolder=holder;
            var hit=holder.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.06f,0); hit.size=new Vector3(.09f,.12f,.09f);
        }

        Mesh slottedHead, washerMesh, threadMesh;
        /// <summary>
        /// The original workshop terminal screw: a bevelled head with a real recessed slot, an
        /// annular washer and a helical thread that shows when the screw is backed out.
        /// </summary>
        void BuildTerminal(BoardPoint point)
        {
            var p=LocalPoint(point);
            var metal=point==BoardPoint.LampL || point==BoardPoint.SwIn || point==BoardPoint.OutL ? brass:zinc;
            slottedHead??=Track(SlottedHead(ScrewScale));
            washerMesh??=Track(Revolve("Bevelled annular terminal washer",ScrewScale,
                new Vector2(.0055f,-.001f),new Vector2(.012f,-.001f),new Vector2(.013f,0),new Vector2(.012f,.0015f),new Vector2(.0055f,.0015f),new Vector2(.0055f,-.001f)));
            threadMesh??=Track(Thread(ScrewScale));
            var root=Group(transform,"Terminal screw "+point,p);
            MeshPart(root,"Terminal washer",washerMesh,metal,new Vector3(0,WasherBase+.001f*ScrewScale,0));
            var turn=Group(root,"Turning screw",new Vector3(0,WasherBase+.0015f*ScrewScale+.0004f+HeadHalfHeight,0));
            MeshPart(turn,"Bevelled slotted screw head",slottedHead,metal,Vector3.zero);
            MeshPart(turn,"Helical screw thread",threadMesh,metal,Vector3.zero);
            Cylinder(turn,"Steel screw shank",new Vector3(0,-.016f*ScrewScale,0),.0045f*ScrewScale,.025f*ScrewScale,metal);
            Box(turn,"Recess floor",new Vector3(0,-.0012f*ScrewScale,0),new Vector3(.020f*ScrewScale,.001f*ScrewScale,.0024f*ScrewScale),blackPlastic);
            screwHeads[(int)point]=root; screwTurns[(int)point]=turn;
            var hit=root.gameObject.AddComponent<SphereCollider>(); hit.radius=.011f; hit.center=new Vector3(0,.004f,0);
        }
        /// <summary>Turns a screw head (degrees, clockwise from above) and sets how far it is backed out (0 tight, 1 loose).</summary>
        public void SetScrew(BoardPoint point,float degrees,float loose)
        {
            var root=screwHeads[(int)point]; var p=LocalPoint(point);
            root.localPosition=new Vector3(p.x,PlateTop+LooseLift*Mathf.Clamp01(loose),p.z);
            screwTurns[(int)point].localRotation=Quaternion.Euler(0,degrees,0);
        }
        public bool ScrewShownTight(BoardPoint point) => tightShown[(int)point];
        Transform MeshPart(Transform parent,string name,Mesh mesh,Material material,Vector3 position)
        {
            var part=Group(parent,name,position);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material; return part;
        }
        internal static Mesh Geometry(string name,List<Vector3> vertices,List<int> indices)
        {
            var mesh=new Mesh {name=name}; mesh.SetVertices(vertices); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        internal static Mesh Revolve(string name,float scale,params Vector2[] profile)
        {
            const int segments=40;
            var vertices=new List<Vector3>(); var indices=new List<int>();
            for(int ring=0;ring<profile.Length;ring++) for(int j=0;j<=segments;j++) {
                float a=j*2*Mathf.PI/segments;
                vertices.Add(new Vector3(Mathf.Cos(a)*profile[ring].x,profile[ring].y,Mathf.Sin(a)*profile[ring].x)*scale);
            }
            for(int ring=0;ring<profile.Length-1;ring++) for(int j=0;j<segments;j++) {
                int a=ring*(segments+1)+j,b=a+segments+1;
                indices.AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
            return Geometry(name,vertices,indices);
        }
        internal static Mesh SlottedHead(float scale)
        {
            const int segments=24;
            const float halfSlot=.0012f;
            var profile=new[]{new Vector2(.0095f,-.0035f),new Vector2(.011f,-.0015f),new Vector2(.011f,.001f),new Vector2(.010f,.0035f)};
            var vertices=new List<Vector3>(); var indices=new List<int>();
            // Two bevelled circular segments, separated by a real recess across the head.
            foreach(int side in new[]{1,-1}) {
                int start=vertices.Count;
                foreach(var layer in profile) {
                    float angle=Mathf.Asin(halfSlot/layer.x);
                    for(int j=0;j<=segments;j++) {
                        float a=Mathf.Lerp(angle,Mathf.PI-angle,(float)j/segments);
                        vertices.Add(new Vector3(layer.x*Mathf.Cos(a),layer.y,side*layer.x*Mathf.Sin(a))*scale);
                    }
                }
                for(int layer=0;layer<profile.Length-1;layer++) for(int j=0;j<=segments;j++) {
                    int a=start+layer*(segments+1)+j,b=start+layer*(segments+1)+(j+1)%(segments+1),c=a+segments+1,d=b+segments+1;
                    if(side==1) indices.AddRange(new[]{a,c,b,b,c,d}); else indices.AddRange(new[]{a,b,c,b,d,c});
                }
                int top=start+(profile.Length-1)*(segments+1),center=vertices.Count;
                vertices.Add(new Vector3(0,.0035f,side*.005f)*scale);
                for(int j=0;j<=segments;j++) {
                    int a=top+j,b=top+(j+1)%(segments+1);
                    if(side==1) indices.AddRange(new[]{center,b,a}); else indices.AddRange(new[]{center,a,b});
                }
            }
            return Geometry("Bevelled head with recessed straight slot",vertices,indices);
        }
        internal static Mesh Thread(float scale)
        {
            const int steps=168,sides=5;
            var vertices=new List<Vector3>(); var indices=new List<int>();
            for(int i=0;i<=steps;i++) {
                float t=(float)i/steps,a=t*Mathf.PI*28;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var center=radial*.0048f+Vector3.up*Mathf.Lerp(-.028f,-.0045f,t);
                for(int j=0;j<sides;j++) {
                    float b=j*Mathf.PI*2/sides;
                    vertices.Add((center+(radial*Mathf.Cos(b)+Vector3.up*Mathf.Sin(b))*.00045f)*scale);
                }
            }
            for(int i=0;i<steps;i++) for(int j=0;j<sides;j++) {
                int a=i*sides+j,b=i*sides+(j+1)%sides;
                indices.AddRange(new[]{a,b,a+sides,b,b+sides,a+sides});
            }
            return Geometry("Continuous helical screw thread",vertices,indices);
        }

        void BuildClips()
        {
            // Plastic cable clips hold each run flat along its lane.
            float[][] stops={new[]{-.25f,-.16f,-.08f},new[]{.06f,.13f,.20f},new[]{-.25f,-.08f,.10f,.22f}};
            for(int wire=0;wire<3;wire++) foreach(float x in stops[wire]) {
                var clip=Group(transform,"Cable clip",new Vector3(x,0,LaneZ[wire]));
                Box(clip,"Saddle",new Vector3(0,WireRadius*1.6f,0),new Vector3(.006f,.0018f,.011f),whitePlastic);
                Box(clip,"Saddle leg front",new Vector3(0,WireRadius*.8f,-.0055f),new Vector3(.006f,WireRadius*1.6f,.0018f),whitePlastic);
                Box(clip,"Saddle leg back",new Vector3(0,WireRadius*.8f,.0055f),new Vector3(.006f,WireRadius*1.6f,.0018f),whitePlastic);
                Cylinder(clip,"Steel pin",new Vector3(0,WireRadius*2.6f,-.0055f),.0011f,.0012f,steel);
            }
        }

        void OnDestroy()
        {
            foreach(var item in owned) if(item!=null) Kill(item);
        }
    }
}
