using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2's outlets on the house's work wall: one or two duplex receptacles, each in its
    /// box with a red line, white neutral and green ground tail coming out of the wall, and the
    /// house panel's two-pole breaker. The receptacle has brass L screws on its right side, silver
    /// N screws on its left and a green ground screw on its yoke; an unfitted receptacle hangs out
    /// of its box on its wires so both sides can be reached, and a fitted one sits behind its
    /// cover plate, where the meter probes go into its slots. Geometry follows the replayed
    /// <see cref="WiringBoard"/> exactly as Location 1's board does: nothing here decides anything.
    /// </summary>
    public sealed partial class HouseOutletFixture : MonoBehaviour, IBoardFixture
    {
        // Device-local frame (each outlet anchor): +X along the wall (brass side), +Z up, +Y out of the wall.
        const float BodyW=.034f, BodyH=.074f, BodyD=.028f, YokeW=.046f, YokeH=.118f, PlateW=.072f, PlateH=.118f, BoxW=.058f, BoxH=.094f, BoxD=.062f;
        /// <summary>One Wide-series outlet module: two stack in the plate's window.</summary>
        const float ModuleW=.046f, ModuleH=.0465f;
        const float PulledOut=.088f, WireRadius=.0024f, CopperRadius=.00105f, LoopRadius=.0052f, LooseLift=.0035f, BendRadius=.008f;
        const float ScrewScale=.34f, ScrewZ=.020f;
        static readonly BoardRole[] Roles={BoardRole.Line,BoardRole.Neutral,BoardRole.Ground};

        sealed class Unit
        {
            public char Outlet;
            public bool Surface;
            public Transform Anchor, Device, Plate, Face, Box;
            /// <summary>The top face's slots: narrow (L), wide (N) and the round ground hole.</summary>
            public readonly Transform[] Slot=new Transform[3];
            public readonly Transform[] ScrewRoot=new Transform[3], ScrewTurn=new Transform[3];
            public readonly MeshFilter[] Tail=new MeshFilter[3], Copper=new MeshFilter[3], Strays=new MeshFilter[3];
            public readonly Vector3[] Grab=new Vector3[3];
            /// <summary>The cover plate's two screws (top, bottom) and the receptacle's own top mounting screw.</summary>
            public readonly Transform[] PlateScrew=new Transform[2];
            public Transform YokeScrew;
            /// <summary>The routes the cable and tails were last built along (anchor space), for showing the current.</summary>
            public readonly List<Vector3> CableRoute=new List<Vector3>();
            public readonly List<Vector3>[] TailRoute={new List<Vector3>(),new List<Vector3>(),new List<Vector3>()}, CopperRoute={new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
            public bool FittedShown;
            /// <summary>The plate and box walls are taken away for an explanation.</summary>
            public bool Cutaway;
        }
        readonly List<Unit> units=new List<Unit>();
        readonly List<Object> owned=new List<Object>();
        readonly List<Vector3> scratch=new List<Vector3>();
        Material moduleSeam, ivory, brass, zinc, greenScrew, steel, boxBlue, blackPlastic, copperMat, redInsulation, whiteInsulation, greenInsulation, sheath, plywood, slotInk, breakerWhite, oldCopper;
        Mesh slottedHead, washerMesh, threadMesh;
        Transform breakerHandle;
        string appliedKey;
        WiringBoard shown;
        BoardPoint wrapEnd, wrapScrew;
        float wrapDegrees;
        Renderer support;

        public bool Built { get; private set; }
        public BoardLayout Layout { get; private set; }
        public Transform Root => transform;
        public Transform BreakerTarget { get; private set; }
        public Vector3 BreakerPosition => BreakerTarget.position;
        public Bounds SupportBounds => support!=null ? support.bounds:new Bounds(transform.position,Vector3.one*.1f);
        /// <summary>The receptacle body of an outlet, for highlighting and for fitting it with the screwdriver.</summary>
        public Transform DeviceTarget(char outlet) => Find(outlet)?.Device;
        /// <summary>The fitted outlet's cover plate (it has a collider, so a click on it finds the outlet).</summary>
        public Transform PlateTarget(char outlet) => Find(outlet)?.Plate;
        public bool HasOutlet(char outlet) => Find(outlet)!=null;

        // ---------------------------------------------------------------- build
        /// <summary>
        /// Builds the outlets of a layout at the house's anchors. <paramref name="trainer"/> mounts
        /// them on a plywood trainer board on the wall (the introduction) instead of in wall boxes.
        /// </summary>
        ResidentialHouse house;
        public void Build(ResidentialHouse house,BoardLayout layout,bool trainer)
        {
            if(Built) return;
            this.house=house;
            Layout=layout;
            school=layout==BoardLayout.SchoolBond; lab=house!=null ? house.GetComponent<SchoolLab>():null;
            factory=layout==BoardLayout.FactoryLighting; bay=house!=null ? house.GetComponent<FactoryBay>():null;
            power=layout==BoardLayout.PowerPanel; plant=house!=null ? house.GetComponent<PowerRoom>():null;
            CreateMaterials();
            if(school) CreateSchoolMaterials();
            if(factory) CreateFactoryMaterials();
            if(power) CreatePowerMaterials();
            slottedHead=Track(WorkshopWiringBoard.SlottedHead(ScrewScale));
            washerMesh=Track(WorkshopWiringBoard.Revolve("Terminal washer",ScrewScale,new Vector2(.0055f,-.001f),new Vector2(.012f,-.001f),new Vector2(.013f,0),new Vector2(.012f,.0015f),new Vector2(.0055f,.0015f),new Vector2(.0055f,-.001f)));
            threadMesh=Track(WorkshopWiringBoard.Thread(ScrewScale));
            Transform boardFrame=null;
            if(trainer) boardFrame=BuildTrainerBoard(house.TrainerBoard);
            // On the trainer board Aling Kuryenta's own outlet hangs beside the learner's, for her polarity lesson.
            foreach(var outlet in trainer ? new[]{'A','B'}:WiringBoard.OutletsOf(layout)) {
                Transform anchor;
                if(trainer) {
                    anchor=new GameObject("Outlet "+outlet+" on trainer board").transform; anchor.SetParent(boardFrame,false);
                    anchor.localPosition=new Vector3(outlet=='A' ? -.13f:.20f,.020f,.0f);
                } else if(power) anchor=outlet=='C' ? Group(transform,"Outlet C",Vector3.zero,house.OutletA):house.Panel;
                else anchor=Group(transform,(factory ? "Light ":"Outlet ")+outlet,Vector3.zero,outlet=='A' ? house.OutletA:house.OutletB);
                // The lab's outlet box is a galvanized surface box on the wall, like the trainer board's; the bay's lights are LED battens.
                // In the power room A and B are the panel's two circuits, and C the outlet in its surface box.
                units.Add(power ? outlet=='C' ? BuildUnit(outlet,anchor,true):BuildPanelUnit(outlet,anchor)
                    : factory ? BuildBattenUnit(outlet,anchor):BuildUnit(outlet,anchor,trainer || school));
            }
            if(school) { BuildLabPanel(house.Panel); BuildSchoolUnit(Find('A')); BuildConduitRun(); }
            else if(factory) BuildFactoryWall();
            else if(power) BuildPowerWall();
            else BuildBreaker(house.Panel);
            BuildPlan();
            Built=true;
            Apply(WiringBoard.Completed(layout),true);
        }

        Transform Group(Transform parent,string name,Vector3 localPosition,Transform align=null)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false);
            if(align!=null) t.SetPositionAndRotation(align.position,align.rotation); else t.localPosition=localPosition;
            return t;
        }
        Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider) Kill(go.GetComponent<Collider>());
            return go.transform;
        }
        Transform Cylinder(Transform parent,string name,Vector3 position,float radius,float height,Material material,Vector3 euler)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            go.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=material; Kill(go.GetComponent<Collider>());
            return go.transform;
        }
        MeshFilter MeshObject(Transform parent,string name,Material material)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false);
            var filter=go.AddComponent<MeshFilter>(); var mesh=Track(new Mesh {name=name}); mesh.MarkDynamic(); filter.sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=material; return filter;
        }
        TextMesh Label(Transform parent,string text,Vector3 position,float size,Color color,Vector3 euler)
        {
            var go=new GameObject("Label "+text); go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            var label=go.AddComponent<TextMesh>(); label.text=text; label.fontSize=64; label.characterSize=size; label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center; label.color=color; label.fontStyle=FontStyle.Bold;
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Depth-tested, so a label behind a cover or the panel's dead-front stays hidden.
            go.GetComponent<MeshRenderer>().sharedMaterial=WorldText.For(label.font);
            return label;
        }
        /// <summary>Text lying on a wall-frame face (+Y out), readable from the room.</summary>
        static readonly Vector3 FaceText=new Vector3(90,0,0);

        Transform BuildTrainerBoard(Transform anchor)
        {
            var frame=Group(transform,"Trainer board",Vector3.zero,anchor);
            // Plywood on two battens, a ledge for the meter, and labelled outlet positions.
            var ply=Box(frame,"Plywood",new Vector3(.035f,.009f,0),new Vector3(.72f,.018f,.46f),plywood);
            ply.GetComponent<Renderer>().sharedMaterial.mainTextureScale=new Vector2(1.6f,1f);
            Box(frame,"Batten top",new Vector3(.035f,-.006f,.17f),new Vector3(.66f,.012f,.04f),plywood);
            Box(frame,"Batten bottom",new Vector3(.035f,-.006f,-.17f),new Vector3(.66f,.012f,.04f),plywood);
            var ledge=Box(frame,"Meter ledge",new Vector3(.035f,.075f,-.245f),new Vector3(.66f,.13f,.016f),plywood);
            support=ledge.GetComponent<Renderer>();
            Label(frame,"YOUR OUTLET",new Vector3(-.13f,.0185f,.105f),.0016f,new Color(.15f,.15f,.15f),FaceText);
            Label(frame,"PRACTICE OUTLET",new Vector3(.20f,.0185f,.105f),.0016f,new Color(.15f,.15f,.15f),FaceText);
            Label(frame,"230 V · FROM PANEL CIRCUIT 3",new Vector3(.035f,.0185f,.205f),.0012f,new Color(.35f,.1f,.08f),FaceText);
            return frame;
        }

        Unit BuildUnit(char outlet,Transform anchor,bool surface)
        {
            var u=new Unit {Outlet=outlet,Anchor=anchor,Surface=surface};
            // The box: flush in the wall, or a surface box on the trainer board.
            u.Box=Group(anchor,"Outlet box",new Vector3(0,surface ? BoxD*.5f:-BoxD*.5f,0));
            float wall=.002f;
            var boxMetal=school || power ? galvanized:boxBlue;
            Box(u.Box,"Box back",new Vector3(0,-BoxD*.5f+wall*.5f,0),new Vector3(BoxW,wall,BoxH),boxMetal);
            Box(u.Box,"Box side L",new Vector3(BoxW*.5f-wall*.5f,0,0),new Vector3(wall,BoxD,BoxH),boxMetal);
            Box(u.Box,"Box side R",new Vector3(-BoxW*.5f+wall*.5f,0,0),new Vector3(wall,BoxD,BoxH),boxMetal);
            Box(u.Box,"Box top",new Vector3(0,0,BoxH*.5f-wall*.5f),new Vector3(BoxW,BoxD,wall),boxMetal);
            Box(u.Box,"Box bottom",new Vector3(0,0,-BoxH*.5f+wall*.5f),new Vector3(BoxW,BoxD,wall),boxMetal);
            foreach(float z in new[]{.052f,-.052f}) Box(u.Box,"Mounting ear",new Vector3(0,BoxD*.5f-.001f,z),new Vector3(.012f,.002f,.012f),boxMetal);
            if(!school && !power) {
                // The cable enters the box from inside the wall.
                var cable=MeshObject(anchor,"Cable sheath",sheath);
                float back=surface ? .002f:-BoxD+.004f;
                u.CableRoute.AddRange(new[]{new Vector3(0,back-.05f,.10f),new Vector3(0,back-.01f,.07f),new Vector3(0,back+.004f,.030f)});
                CableMesh.Build(cable.sharedMesh,u.CableRoute,.0058f,.02f,12);
            }

            // The receptacle: body, yoke with its mounting screws, two faces with slots, terminal screws.
            u.Device=Group(anchor,"Duplex receptacle "+outlet,Vector3.zero);
            Box(u.Device,"Body",Vector3.zero,new Vector3(BodyW,BodyD,BodyH),ivory,true);
            Box(u.Device,"Yoke",new Vector3(0,BodyD*.5f-.0005f,0),new Vector3(YokeW*.42f,.0012f,YokeH),steel);
            foreach(float z in new[]{YokeH*.5f-.006f,-YokeH*.5f+.006f}) {
                Box(u.Device,"Yoke ear",new Vector3(0,BodyD*.5f-.0005f,z),new Vector3(YokeW,.0012f,.012f),steel);
                var mounting=Group(u.Device,"Mounting screw",new Vector3(0,BodyD*.5f+.0012f,z));
                MeshPart(mounting,"Slotted head",slottedHead,zinc,Vector3.zero);
                if(z>0) u.YokeScrew=mounting;
            }
            u.Face=Group(u.Device,"Faces",new Vector3(0,BodyD*.5f,0));
            // A Wide-series (Panasonic WIDE / Royu) duplex: two flat rectangular modules that exactly fill
            // the plate's window, each with two universal holes (a flat slot crossed by a round pin hole:
            // narrow for line, wider for neutral) and a round ground hole below.
            foreach(float z in new[]{ModuleH*.5f,-ModuleH*.5f}) {
                Box(u.Face,"Outlet module",new Vector3(0,.0024f,z),new Vector3(ModuleW,.0048f,ModuleH-.0004f),ivory);
                if(z<0) Box(u.Face,"Module seam",new Vector3(0,.0047f,z+ModuleH*.5f-.0002f),new Vector3(ModuleW,.0004f,.0004f),moduleSeam);
                var line=Box(u.Face,"Universal hole L",new Vector3(.0064f,.0049f,z+.0035f),new Vector3(.0017f,.0006f,.0074f),slotInk);
                Cylinder(u.Face,"Round pin hole L",new Vector3(.0064f,.00492f,z+.0035f),.0023f,.0006f,slotInk,Vector3.zero);
                var neutral=Box(u.Face,"Universal hole N",new Vector3(-.0064f,.0049f,z+.0035f),new Vector3(.0022f,.0006f,.0088f),slotInk);
                Cylinder(u.Face,"Round pin hole N",new Vector3(-.0064f,.00492f,z+.0035f),.0023f,.0006f,slotInk,Vector3.zero);
                var hole=Cylinder(u.Face,"Ground hole",new Vector3(0,.0049f,z-.0094f),.0022f,.0006f,slotInk,Vector3.zero);
                if(z>0) { u.Slot[0]=line; u.Slot[1]=neutral; u.Slot[2]=hole; }
            }
            // Terminal screws: brass on the right side, silver on the left, green on the yoke's lower ear.
            for(int r=0;r<3;r++) {
                var screw=WiringBoard.Screw(outlet,Roles[r]);
                var frame=ScrewFrameLocal(Roles[r]);
                var root=Group(u.Device,"Terminal screw "+screw,Vector3.zero);
                root.localPosition=frame.position; root.localRotation=frame.rotation;
                var metal=Roles[r]==BoardRole.Line ? brass:Roles[r]==BoardRole.Neutral ? zinc:greenScrew;
                MeshPart(root,"Washer",washerMesh,metal,new Vector3(0,.0004f,0));
                var turn=Group(root,"Turning screw",new Vector3(0,.0009f+.0035f*ScrewScale,0));
                MeshPart(turn,"Slotted head",slottedHead,metal,Vector3.zero);
                MeshPart(turn,"Thread",threadMesh,metal,Vector3.zero);
                u.ScrewRoot[r]=root; u.ScrewTurn[r]=turn;
                var hit=root.gameObject.AddComponent<SphereCollider>(); hit.radius=.008f;
            }
            // The unused feed-through screws below, joined by the brass break-off tab.
            foreach(var role in new[]{BoardRole.Line,BoardRole.Neutral}) {
                var frame=ScrewFrameLocal(role);
                var spare=Group(u.Device,"Feed-through screw",frame.position-new Vector3(0,0,2*ScrewZ));
                spare.localRotation=frame.rotation;
                var metal=role==BoardRole.Line ? brass:zinc;
                MeshPart(spare,"Washer",washerMesh,metal,new Vector3(0,.0004f,0));
                MeshPart(spare,"Slotted head",slottedHead,metal,new Vector3(0,.0009f+.0035f*ScrewScale,0));
                var tab=Box(u.Device,"Break-off tab",(frame.position+spare.localPosition)*.5f,new Vector3(.0008f,.004f,ScrewZ*1.4f),metal);
                tab.localPosition+=new Vector3(role==BoardRole.Line ? -.0006f:.0006f,0,0);
            }
            // The Wide-series cover plate: a flat frame whose window the two modules fill exactly, flush
            // with them, held to the box by two screws above and below the modules. A thin lip at the back meets the wall.
            u.Plate=Group(anchor,"Cover plate",new Vector3(0,surface ? BoxD+.0045f:.0045f,0));
            const float t=.0036f;
            float side=(PlateW-ModuleW)*.5f, end=(PlateH-2*ModuleH)*.5f;
            Box(u.Plate,"Plate left",new Vector3(-(ModuleW+side)*.5f,0,0),new Vector3(side,t,PlateH),ivory);
            Box(u.Plate,"Plate right",new Vector3((ModuleW+side)*.5f,0,0),new Vector3(side,t,PlateH),ivory);
            Box(u.Plate,"Plate top",new Vector3(0,0,ModuleH+end*.5f),new Vector3(ModuleW,t,end),ivory);
            Box(u.Plate,"Plate bottom",new Vector3(0,0,-ModuleH-end*.5f),new Vector3(ModuleW,t,end),ivory);
            Box(u.Plate,"Plate lip",new Vector3(0,-t*.5f+.0005f,0),new Vector3(PlateW+.0016f,.001f,PlateH+.0016f),ivory);
            for(int i=0;i<2;i++) {
                u.PlateScrew[i]=Group(u.Plate,i==0 ? "Plate screw top":"Plate screw bottom",new Vector3(0,t*.5f+.0006f,(i==0 ? 1:-1)*(ModuleH+end*.5f)));
                MeshPart(u.PlateScrew[i],"Slotted head",slottedHead,zinc,Vector3.zero);
            }
            var plateHit=u.Plate.gameObject.AddComponent<BoxCollider>(); plateHit.size=new Vector3(PlateW,t+.002f,PlateH);
            for(int r=0;r<3;r++) {
                u.Tail[r]=MeshObject(anchor,"Tail "+Roles[r],Roles[r]==BoardRole.Line ? redInsulation:Roles[r]==BoardRole.Neutral ? whiteInsulation:greenInsulation);
                u.Copper[r]=MeshObject(anchor,"Copper "+Roles[r],copperMat);
                u.Strays[r]=MeshObject(anchor,"Loose strands "+Roles[r],copperMat);
            }
            return u;
        }
        Transform MeshPart(Transform parent,string name,Mesh mesh,Material material,Vector3 position)
        {
            var part=Group(parent,name,position);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material; return part;
        }

        /// <summary>
        /// A screw's working frame on the receptacle (device-local): +Y out of its head, +Z the way
        /// the wire comes up to it from below. Side screws face sideways; the ground screw faces out.
        /// </summary>
        static Pose ScrewFrameLocal(BoardRole role)
        {
            switch(role) {
                case BoardRole.Line: return new Pose(new Vector3(BodyW*.5f,-.002f,ScrewZ),Quaternion.LookRotation(Vector3.forward,Vector3.right));
                case BoardRole.Neutral: return new Pose(new Vector3(-BodyW*.5f,-.002f,ScrewZ),Quaternion.LookRotation(Vector3.forward,Vector3.left));
                default: return new Pose(new Vector3(-.011f,BodyD*.5f-.0004f,-YokeH*.5f+.0105f),Quaternion.LookRotation(Vector3.forward,Vector3.up));
            }
        }

        void BuildBreaker(Transform panel)
        {
            // The house panel's branch breaker for this circuit: a two-pole module with a tied handle,
            // mounted on the open panel's breaker rail, labelled for the sala outlets.
            var breaker=Group(transform,"Sala outlets breaker",Vector3.zero,panel);
            breaker.position+=panel.up*.072f+panel.forward*.005f+panel.right*.040f;
            Box(breaker,"Breaker body",new Vector3(0,.008f,0),new Vector3(.036f,.016f,.082f),breakerWhite);
            Box(breaker,"Pole divider",new Vector3(0,.0165f,0),new Vector3(.0012f,.002f,.05f),steel);
            breakerHandle=Group(breaker,"Tied handle pivot",new Vector3(0,.016f,0));
            Box(breakerHandle,"Handle",new Vector3(0,.012f,0),new Vector3(.030f,.024f,.011f),blackPlastic);
            Box(breakerHandle,"Handle tie bar",new Vector3(0,.0245f,0),new Vector3(.033f,.003f,.006f),blackPlastic);
            Label(breaker,"C16  2P",new Vector3(0,.0168f,-.032f),.0007f,new Color(.1f,.1f,.1f),FaceText);
            var tag=Box(breaker,"Circuit tag",new Vector3(0,.0168f,.050f),new Vector3(.05f,.0006f,.012f),breakerWhite);
            Label(breaker,"SALA OUTLETS",new Vector3(0,.0175f,.050f),.00062f,new Color(.55f,.08f,.06f),FaceText);
            Label(breaker,"ON",new Vector3(.024f,.0168f,.030f),.0006f,new Color(.1f,.45f,.15f),FaceText);
            Label(breaker,"OFF",new Vector3(.024f,.0168f,-.022f),.0006f,new Color(.6f,.08f,.06f),FaceText);
            BreakerTarget=breaker;
            var hit=breaker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.016f,0); hit.size=new Vector3(.05f,.04f,.095f);
        }

        // ---------------------------------------------------------------- state
        public void Apply(WiringBoard state,bool force=false)
        {
            if(!Built || state==null) return;
            shown=state;
            string key=Key(state);
            if(force || key!=appliedKey) {
                appliedKey=key;
                // An outlet that is not part of this job (her outlet on the trainer board) shows finished and fitted.
                foreach(var u in units) ApplyUnit(factory || System.Array.IndexOf(state.Outlets,u.Outlet)>=0 ? state:FinishedOutlets,u);
                ApplySchool(state);
            }
            // Handle up is ON, down is OFF; a trip leaves it in the middle.
            breakerHandle.localRotation=Quaternion.Euler(state.BreakerState==BreakerState.On ? -38:state.BreakerState==BreakerState.Off ? 38:6,0,0);
            ApplyLabPower(state);
            ApplyFactory(state);
            ApplyPower(state);
        }
        static WiringBoard finished;
        static WiringBoard FinishedOutlets => finished ??= WiringBoard.Completed(BoardLayout.TwoOutlets).Power(BreakerState.On,false);
        static string Key(WiringBoard state)
        {
            var sb=new System.Text.StringBuilder(96);
            foreach(var end in state.Ends) { var e=state.End(end); sb.Append((int)e.Strip).Append((int)e.Wrap).Append(e.Seated ? 1:0).Append(e.StrayStrands ? 1:0).Append(e.Old ? 1:0).Append((int)e.Terminal).Append('|'); }
            foreach(var screw in state.Screws) sb.Append(state.Tight(screw) ? 1:0);
            foreach(var outlet in state.Outlets) sb.Append(state.Fitted(outlet) ? 'F':'o');
            return sb.ToString();
        }
        void ApplyUnit(WiringBoard state,Unit u)
        {
            if(factory) { ApplyBattenUnit(state,u); return; }
            if(power && PanelUnit(u.Outlet)) { ApplyPanelUnit(state,u); return; }
            bool fitted=state.Fitted(u.Outlet);
            u.FittedShown=fitted;
            u.Device.localPosition=fitted ? new Vector3(0,(u.Surface ? BoxD:0)-BodyD*.5f+.0015f,0):new Vector3(0,(u.Surface ? BoxD:0)+PulledOut,-.008f-(school ? LabHangDrop:0));
            u.Device.localRotation=fitted ? Quaternion.identity:Quaternion.Euler(-8,0,0);
            u.Plate.gameObject.SetActive(fitted && !u.Cutaway);
            TurnMount(u,0);
            for(int r=0;r<3;r++) {
                var screw=WiringBoard.Screw(u.Outlet,Roles[r]);
                SetScrew(screw,0,state.Tight(screw) ? 0:1);
            }
            for(int r=0;r<3;r++) BuildTail(state,u,r);
        }

        /// <summary>
        /// Where a tail leaves the cable: out of the box mouth while the outlet hangs out, deep in the
        /// box once it is fitted, so the folded wires stay behind the cover plate.
        /// </summary>
        Vector3 TailExit(Unit u,int r) => u.FittedShown
            ? new Vector3(r==0 ? .006f:r==1 ? -.006f:0,(u.Surface ? BoxD:0)-BoxD+.012f,-.030f)
            : new Vector3(r==0 ? .006f:r==1 ? -.006f:0,(u.Surface ? BoxD:0)+.004f,-.024f);
        Vector3 TailRest(Unit u,int r) => new Vector3(r==0 ? .034f:r==1 ? -.034f:.002f,(u.Surface ? BoxD:0)+.062f,-.090f-(r==2 ? .012f:0));
        static Vector3 RestDirection(int r) => new Vector3(r==0 ? .25f:r==1 ? -.25f:0,.35f,-1f).normalized;

        /// <summary>One wire end: its approach (anchor space, far to near), its bare copper, loose strands and where a tool grips it.</summary>
        struct EndPath { public List<Vector3> Approach, Copper; public List<List<Vector3>> Strays; public Vector3 Grab; public bool Landed; }
        void BuildTail(WiringBoard state,Unit u,int r)
        {
            // In the lab the green wire is the bonding jumper, with an end at each screw.
            if(school && r==2) { BuildJumper(state,u); return; }
            var tail=WiringBoard.Tail(u.Outlet,Roles[r]);
            var exit=TailExit(u,r);
            // A house tail comes out of its cable; in the lab the wires come in through the box's conduit connector.
            // In the power room the wires come up the conduit into the bottom of outlet C's surface box.
            var route=new List<Vector3>{school ? new Vector3(-BoxW*.5f+.004f,Standoff+(r==0 ? .003f:-.003f),.004f)
                : power ? new Vector3(r==0 ? .006f:r==1 ? -.006f:0,BoxD*.5f,-BoxH*.5f+.003f):exit+new Vector3(0,-.03f,0),exit};
            var shape=Shape(state,u,tail,TailRest(u,r),RestDirection(r));
            route.Add(shape.Landed ? Vector3.Lerp(exit,shape.Approach[0],.5f)+new Vector3(0,u.FittedShown ? -.004f:.012f,-.010f)
                : Vector3.Lerp(exit,shape.Approach[shape.Approach.Count-1],.45f)+new Vector3(0,.035f,.01f));
            route.AddRange(shape.Approach);
            u.Grab[r]=shape.Grab;
            CableMesh.Build(u.Tail[r].sharedMesh,route,WireRadius,BendRadius,10);
            u.TailRoute[r].Clear(); u.TailRoute[r].AddRange(route);
            u.CopperRoute[r].Clear(); u.CopperRoute[r].AddRange(shape.Copper);
            // Old copper shows dark from years of heat; fresh copper is bright.
            u.Copper[r].GetComponent<MeshRenderer>().sharedMaterial=state.End(tail).Old ? oldCopper:copperMat;
            if(shape.Copper.Count>=2) CableMesh.Build(u.Copper[r].sharedMesh,shape.Copper,CopperRadius,.001f,8); else u.Copper[r].sharedMesh.Clear();
            BuildStrays(u.Strays[r].sharedMesh,shape.Strays);
        }
        /// <summary>
        /// Where one wire end is: hooked round its screw (or being wrapped round one by the pliers), or
        /// lying loose at <paramref name="rest"/> along <paramref name="dir"/> with whatever copper is bare.
        /// </summary>
        EndPath Shape(WiringBoard state,Unit u,BoardPoint tail,Vector3 rest,Vector3 dir)
        {
            var end=state.End(tail);
            var path=new EndPath {Approach=new List<Vector3>(),Copper=new List<Vector3>(),Strays=new List<List<Vector3>>()};
            var strayRoutes=path.Strays;
            bool wrapping=wrapDegrees!=0 && wrapEnd==tail && !end.Seated && end.Strip!=StripLength.None;
            if(end.Seated || wrapping) {
                path.Landed=true;
                var screw=wrapping ? wrapScrew:end.Terminal;
                var frame=ScrewWorldFrame(screw);
                var toAnchor=Matrix4x4.TRS(u.Anchor.position,u.Anchor.rotation,Vector3.one).inverse*Matrix4x4.TRS(frame.position,frame.rotation,Vector3.one);
                // In the screw's frame: insulation comes up from -Z, the copper loops round the shank.
                var local=new List<Vector3>(); var copper=new List<Vector3>();
                bool ccw=wrapping ? wrapDegrees<0:end.Wrap==WireWrap.CounterClockwise;
                bool pushedOut=!wrapping && ccw && state.Tight(screw);
                float back=end.Strip==StripLength.Long ? .028f:.009f, h=CopperRadius+(factory && WiringBoard.IsTap(tail) && !WiringBoard.IsMachineScrew(screw) ? .0022f:0);
                float x=ccw ? (pushedOut ? .0012f+LoopRadius*1.7f:LoopRadius):-LoopRadius;
                // The ground screw sits low on the yoke: once the outlet is fitted its wire comes to it from
                // inside the box, behind the device, so nothing shows below the cover plate.
                bool tucked=u.FittedShown && WiringBoard.RoleOf(screw)==BoardRole.Ground && !(power && PanelUnit(u.Outlet));
                local.Add(tucked ? new Vector3(x,-.016f,-back-.010f):new Vector3(x,WireRadius*.6f,-back-.03f)); local.Add(new Vector3(x,h,-back-.008f)); local.Add(new Vector3(x,h,-back));
                if(wrapping) {
                    float sweep=Mathf.Min(Mathf.Abs(wrapDegrees),ccw || end.Strip==StripLength.Long ? 270:235);
                    var centre=new Vector3(0,h,0);
                    if(ccw) { copper.Add(new Vector3(LoopRadius,h,-back)); copper.Add(new Vector3(LoopRadius,h,0)); WorkshopWiringBoard.Arc(centre,LoopRadius,h,90,90-sweep,copper); }
                    else { copper.Add(new Vector3(-LoopRadius,h,-back)); copper.Add(new Vector3(-LoopRadius,h,-.0012f)); WorkshopWiringBoard.Arc(centre,LoopRadius,h,270,270+sweep,copper); }
                } else if(ccw) {
                    var centre=pushedOut ? new Vector3(.0012f,h,-.005f):new Vector3(0,h,0);
                    float radius=pushedOut ? LoopRadius*1.7f:LoopRadius;
                    copper.Add(new Vector3(centre.x+radius,h,-back)); copper.Add(new Vector3(centre.x+radius,h,centre.z));
                    WorkshopWiringBoard.Arc(centre,radius,h,90,pushedOut ? -110:-180,copper);
                } else {
                    copper.Add(new Vector3(-LoopRadius,h,-back)); copper.Add(new Vector3(-LoopRadius,h,-.0012f));
                    WorkshopWiringBoard.Arc(new Vector3(0,h,0),LoopRadius,h,270,end.Strip==StripLength.Long ? 540:505,copper);
                    if(end.Strip==StripLength.Long) {
                        // The excess bare copper runs on and touches the neighbouring screw.
                        var neighbour=power && PanelUnit(WiringBoard.OutletOf(screw)) ? PowerNeighbour(screw):ScrewWorldFrame(WiringBoard.Neighbour(screw)).position;
                        var n=Quaternion.Inverse(frame.rotation)*(neighbour-frame.position);
                        copper.Add(Vector3.Lerp(copper[copper.Count-1],n,.85f));
                    }
                }
                if(end.StrayStrands) strayRoutes.AddRange(WorkshopWiringBoard.Splay(new Vector3(LoopRadius,h,-.0015f),new Vector3(1,0,-.2f).normalized,.008f,h));
                for(int i=0;i<local.Count;i++) local[i]=toAnchor.MultiplyPoint3x4(local[i]);
                for(int i=0;i<copper.Count;i++) copper[i]=toAnchor.MultiplyPoint3x4(copper[i]);
                foreach(var s in strayRoutes) for(int i=0;i<s.Count;i++) s[i]=toAnchor.MultiplyPoint3x4(s[i]);
                path.Approach.AddRange(local);
                path.Copper.AddRange(copper);
                path.Grab=copper.Count>0 ? Vector3.Lerp(local[local.Count-1],copper[0],.5f):local[local.Count-1];
            } else {
                path.Approach.Add(rest-dir*.012f); path.Approach.Add(rest);
                path.Grab=rest-dir*.008f;
                if(end.Strip!=StripLength.None) {
                    float length=end.Strip==StripLength.Long ? .024f:.014f;
                    path.Copper.Add(rest); path.Copper.Add(rest+dir*length);
                    path.Grab=rest+dir*(length*.6f);
                    if(end.StrayStrands) strayRoutes.AddRange(Fray(rest+dir*length,dir));
                }
            }
            return path;
        }
        /// <summary>
        /// A frayed end (anchor space): a few loose copper strands, about 8 mm, splaying out from the
        /// tip in every direction around the wire's own line, the way a cut end unravels.
        /// </summary>
        static List<List<Vector3>> Fray(Vector3 tip,Vector3 dir)
        {
            var side=Vector3.Cross(dir,Vector3.up); if(side.sqrMagnitude<.01f) side=Vector3.Cross(dir,Vector3.right); side.Normalize();
            var other=Vector3.Cross(dir,side);
            var result=new List<List<Vector3>>();
            for(int s=0;s<5;s++) {
                float a=s*Mathf.PI*2/5+.4f, spread=.0022f+.0006f*(s%2), length=.0065f+.0012f*((s*3)%4);
                var radial=Mathf.Cos(a)*side+Mathf.Sin(a)*other;
                var mid=tip+dir*length*.5f+radial*spread*.45f;
                var end=tip+dir*length+radial*spread+radial*.0012f*Mathf.Sin(a*3);
                result.Add(new List<Vector3>{tip-dir*.0015f,mid,end});
            }
            return result;
        }
        void BuildStrays(Mesh mesh,List<List<Vector3>> routes)
        {
            if(routes.Count==0) { mesh.Clear(); return; }
            var combine=new CombineInstance[routes.Count]; var temp=new Mesh[routes.Count];
            for(int i=0;i<routes.Count;i++) {
                temp[i]=new Mesh(); CableMesh.Build(temp[i],routes[i],.00034f,.0018f,5);
                combine[i]=new CombineInstance {mesh=temp[i],transform=Matrix4x4.identity};
            }
            mesh.Clear(); mesh.CombineMeshes(combine,true,true);
            foreach(var m in temp) Kill(m);
        }

        // ---------------------------------------------------------------- previews
        public void PreviewWrap(WiringBoard state,BoardPoint end,BoardPoint screw,float degrees)
        {
            if(!Built || state==null) return;
            wrapEnd=end; wrapScrew=screw; wrapDegrees=degrees;
            Apply(state,true);
        }
        MeshFilter stripCopper, stripSlug;
        public void PreviewStrip(BoardPoint point,float pull)
        {
            if(!Built) return;
            if(stripCopper==null) { stripCopper=MeshObject(transform,"Strip preview copper",copperMat); stripSlug=MeshObject(transform,"Strip preview insulation",whiteInsulation); }
            bool show=pull>=0 && WiringBoard.Lands(point) && Find(WiringBoard.OutletOf(point))!=null;
            stripCopper.gameObject.SetActive(show); stripSlug.gameObject.SetActive(show);
            if(!show) return;
            var u=Find(WiringBoard.OutletOf(point)); int r=(int)WiringBoard.RoleOf(point)-1;
            bool jumper=WiringBoard.IsJumper(point);
            stripCopper.transform.SetPositionAndRotation(u.Anchor.position,u.Anchor.rotation);
            stripSlug.transform.SetPositionAndRotation(u.Anchor.position,u.Anchor.rotation);
            stripSlug.GetComponent<MeshRenderer>().sharedMaterial=r==0 ? redInsulation:r==1 ? whiteInsulation:greenInsulation;
            bool panel=power && PanelUnit(u.Outlet);
            var rest=jumper ? JumperRest(u):panel ? PanelTailRest(u.Outlet,r):factory ? FactoryTailRest(u,r):TailRest(u,r);
            var dir=jumper ? JumperDirection:panel ? PanelRestDirection(r):factory ? FactoryRestDirection(u,r):RestDirection(r);
            float exposed=Mathf.Clamp01(pull)*WiringBoard.StripCentimetresPerPull*.01f;
            if(jumper) { jumperCopper.sharedMesh.Clear(); jumperStrays.sharedMesh.Clear(); }
            else { u.Copper[r].sharedMesh.Clear(); u.Strays[r].sharedMesh.Clear(); }
            CableMesh.Build(stripCopper.sharedMesh,new List<Vector3>{rest,rest+dir*Mathf.Max(.0005f,exposed)},CopperRadius,.001f,8);
            CableMesh.Build(stripSlug.sharedMesh,new List<Vector3>{rest+dir*exposed,rest+dir*(exposed+.012f)},WireRadius,.001f,10);
        }
        public void SetScrew(BoardPoint point,float degrees,float loose)
        {
            if(school && LabPoint(point)) { SetLabScrew(point,degrees,loose); return; }
            if(factory) { SetFactoryScrew(point,degrees,loose); return; }
            if(power && SetPowerScrew(point,degrees,loose)) return;
            if(!WiringBoard.IsOutletScrew(point)) return;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return;
            int r=(int)WiringBoard.RoleOf(point)-1;
            var frame=ScrewFrameLocal(Roles[r]);
            u.ScrewRoot[r].localPosition=frame.position+frame.rotation*Vector3.up*(LooseLift*Mathf.Clamp01(loose));
            u.ScrewTurn[r].localRotation=Quaternion.Euler(0,degrees,0);
        }

        // ---------------------------------------------------------------- positions
        Unit Find(char outlet) { foreach(var u in units) if(u.Outlet==outlet) return u; return null; }
        Pose ScrewWorldFrame(BoardPoint screw)
        {
            if(power && PowerScrewFrame(screw,out var panelPose)) return panelPose;
            if(screw==BoardPoint.BondScrew) return BondScrewFrame(Find('A'));
            // Bare copper at the box's green screw reaches the box wall beside it.
            if(screw==BoardPoint.Box2) { var bond=BondScrewFrame(Find('A')); return new Pose(bond.position+bond.rotation*new Vector3(.014f,0,-.010f),bond.rotation); }
            var u=Find(WiringBoard.OutletOf(screw));
            var local=factory ? FactoryScrewFrame(u,WiringBoard.RoleOf(screw)):ScrewFrameLocal(WiringBoard.RoleOf(screw));
            return new Pose(u.Device.TransformPoint(local.position),u.Device.rotation*local.rotation);
        }
        /// <summary>Where a probe or tool meets this point: a screw head, a slot of a fitted outlet, or a wire end.</summary>
        public Vector3 TerminalPosition(BoardPoint point)
        {
            if(WiringBoard.Lands(point)) return WireEndPosition(point);
            if(PowerTerminal(point,out var panelPoint)) return panelPoint;
            if(school && LabPoint(point)) return LabTerminal(point);
            if(factory) return point==BoardPoint.HomeRun || Find(WiringBoard.OutletOf(point))!=null ? FactoryTerminal(point):transform.position;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return transform.position;
            if(u.FittedShown) {
                // A fitted outlet is checked through its top face: narrow slot L, wide slot N, round ground hole.
                return u.Slot[(int)WiringBoard.RoleOf(point)-1].position+u.Anchor.up*.001f;
            }
            var frame=ScrewWorldFrame(point);
            return frame.position+frame.rotation*Vector3.up*.003f;
        }
        public Vector3 WireEndPosition(BoardPoint point)
        {
            if(school && LabPoint(point)) return LabTerminal(point);
            if(factory && point==BoardPoint.HomeRun) return HomeRunPosition;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return transform.position;
            if(WiringBoard.IsJumper(point)) return u.Anchor.TransformPoint(jumperGrab);
            int r=(int)WiringBoard.RoleOf(point)-1;
            return u.Anchor.TransformPoint(u.Grab[r]);
        }
        public Vector3 RestPosition(BoardPoint point)
        {
            if(school && LabPoint(point)) return LabTerminal(point);
            if(factory && point==BoardPoint.HomeRun) return HomeRunPosition;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return transform.position;
            if(WiringBoard.IsJumper(point)) return u.Anchor.TransformPoint(JumperRest(u));
            if(power && PanelUnit(u.Outlet)) return u.Anchor.TransformPoint(PanelTailRest(u.Outlet,(int)WiringBoard.RoleOf(point)-1));
            if(factory) return u.Anchor.TransformPoint(FactoryTailRest(u,(int)WiringBoard.RoleOf(point)-1));
            return u.Anchor.TransformPoint(TailRest(u,(int)WiringBoard.RoleOf(point)-1));
        }
        public Vector3 WireDirection(BoardPoint point)
        {
            if(factory && point==BoardPoint.HomeRun) return HomeRunDirection;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return Vector3.down;
            if(WiringBoard.IsJumper(point)) return u.Anchor.TransformDirection(JumperDirection);
            if(power && PanelUnit(u.Outlet)) return u.Anchor.TransformDirection(PanelRestDirection((int)WiringBoard.RoleOf(point)-1));
            if(factory) return u.Anchor.TransformDirection(FactoryRestDirection(u,(int)WiringBoard.RoleOf(point)-1));
            return u.Anchor.TransformDirection(RestDirection((int)WiringBoard.RoleOf(point)-1));
        }
        public Transform PointTarget(BoardPoint point)
        {
            if(school && LabPoint(point)) return LabTarget(point);
            if(factory && point==BoardPoint.HomeRun) return BreakerTarget;
            if(power && PowerTarget(point)!=null) return PowerTarget(point);
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return null;
            int r=(int)WiringBoard.RoleOf(point)-1;
            return WiringBoard.Lands(point) ? u.Tail[r].transform:factory || power && PanelUnit(u.Outlet) || !u.FittedShown ? u.ScrewRoot[r]:u.Slot[r];
        }
        public Quaternion WorkFrame(BoardPoint point)
        {
            if(WiringBoard.IsOutletScrew(point) || factory && WiringBoard.IsMachineScrew(point) || power && point==BoardPoint.PanelBond) return ScrewWorldFrame(point).rotation;
            if(factory && point==BoardPoint.HomeRun) return Quaternion.LookRotation(HomeRunDirection,house.WorkWall.up);
            if(school && LabPoint(point)) return LabWorkFrame(point);
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return transform.rotation;
            // A loose tail: +Z along the wire toward its tip, +Y toward the room.
            return Quaternion.LookRotation(WireDirection(point),u.Anchor.up);
        }
        /// <summary>The side of a receptacle a point is worked from: its screw's outward normal (the ground screw is reached from the front-left).</summary>
        public Vector3 SideNormal(BoardPoint point)
        {
            if(school && LabPoint(point)) return LabProbeApproach(point);
            if(factory) return point==BoardPoint.HomeRun || WiringBoard.Lands(point) || Find(WiringBoard.OutletOf(point))==null ? house.WorkWall.up:ScrewWorldFrame(point).rotation*Vector3.up;
            if(power && WiringBoard.OutletOf(point)!='C') return house.WorkWall.up;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return Vector3.back;
            var role=WiringBoard.RoleOf(point);
            return role==BoardRole.Line ? u.Device.right:role==BoardRole.Neutral ? -u.Device.right:(u.Device.up-u.Device.right*.6f).normalized;
        }
        public Vector3 OutletCentre(char outlet) { var u=Find(outlet); return u==null ? transform.position:u.Device.position; }
        /// <summary>Where a screwdriver turns to fit or take out the outlet: the plate's top screw when fitted, the receptacle's top mounting screw when it hangs out.</summary>
        public Vector3 MountScrew(char outlet)
        {
            var u=Find(outlet); if(u==null) return transform.position;
            return u.FittedShown ? u.PlateScrew[0].position:u.YokeScrew.position;
        }
        /// <summary>Shows the outlet's screws turning while the screwdriver takes it out (negative, counter-clockwise) or fits it (positive).</summary>
        public void TurnMount(char outlet,float degrees) { var u=Find(outlet); if(u!=null) TurnMount(u,degrees); }
        void TurnMount(Unit u,float degrees)
        {
            // Seen from the room, clockwise is a negative turn about the screw's outward axis.
            var spin=Quaternion.Euler(0,-degrees,0);
            // A batten's end cover has one screw; an outlet's plate has two.
            if(u.FittedShown) foreach(var screw in u.PlateScrew) { if(screw!=null) screw.localRotation=spin; }
            else if(u.YokeScrew!=null) u.YokeScrew.localRotation=spin;
        }
        /// <summary>A probe comes into a fitted outlet's slots from the room, onto a screw head along its axis, onto a wire end from the room.</summary>
        public Vector3 ProbeApproach(BoardPoint point)
        {
            if(school && LabPoint(point)) return LabProbeApproach(point);
            if(factory) return point==BoardPoint.HomeRun || WiringBoard.Lands(point) || Find(WiringBoard.OutletOf(point))==null ? house.WorkWall.up:ScrewWorldFrame(point).rotation*Vector3.up;
            if(power && WiringBoard.OutletOf(point)!='C') return house.WorkWall.up;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return Vector3.up;
            if(WiringBoard.IsOutletScrew(point) && !u.FittedShown) return ScrewWorldFrame(point).rotation*Vector3.up;
            return u.Anchor.up;
        }
        public Vector3 OutletOut(char outlet) { var u=Find(outlet); return u==null ? Vector3.back:u.Anchor.up; }
        /// <summary>Along the wall toward the outlet's brass (line) side.</summary>
        public Vector3 OutletRight(char outlet) { var u=Find(outlet); return u==null ? Vector3.right:u.Anchor.right; }

        // ---------------------------------------------------------------- the current
        /// <summary>
        /// A graph wire as points from its node A to node B: a tail's run from the house panel through
        /// the wall, up its cable into the box and along the tail; its landing round the screw; bare
        /// copper from screw to screw.
        /// </summary>
        public bool CurrentRoute(CircuiTrain.Graph.CircuitEdge edge,List<Vector3> world)
        {
            world.Clear();
            if(power) return PowerRoute(edge,world);
            if(factory) return FactoryRoute(edge,world) || ApplianceRoute(edge,world);
            if(school && LabRoute(edge,world)) return true;
            world.Clear();
            if(edge.Id.StartsWith("run-") && WiringBoard.TryPointOfNode(edge.NodeBId,out var tail)) {
                var u=Find(WiringBoard.OutletOf(tail)); if(u==null) return false;
                int r=(int)WiringBoard.RoleOf(tail)-1;
                if(school) FromLabPanel(u,r,world); else FromPanel(u,r,world);
                foreach(var p in u.TailRoute[r]) world.Add(u.Anchor.TransformPoint(p));
                foreach(var p in u.CopperRoute[r]) if(shown!=null && !shown.End(tail).Seated) world.Add(u.Anchor.TransformPoint(p));
                return world.Count>=2;
            }
            if(edge.Id.StartsWith("landed-") && WiringBoard.TryPointOfNode(edge.NodeAId,out tail) && WiringBoard.TryPointOfNode(edge.NodeBId,out var screw)) {
                var u=Find(WiringBoard.OutletOf(tail)); if(u==null) return false;
                int r=(int)WiringBoard.RoleOf(tail)-1;
                if(u.TailRoute[r].Count>0) world.Add(u.Anchor.TransformPoint(u.TailRoute[r][u.TailRoute[r].Count-1]));
                foreach(var p in u.CopperRoute[r]) world.Add(u.Anchor.TransformPoint(p));
                world.Add(ScrewPosition(screw));
                return world.Count>=2;
            }
            if(edge.Id.StartsWith("bare-copper-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var a) && WiringBoard.TryPointOfNode(edge.NodeBId,out var b)) {
                world.Add(ScrewPosition(a)); world.Add(ScrewPosition(b));
                return true;
            }
            return ApplianceRoute(edge,world);
        }
        /// <summary>A screw's head where it really is (a fitted outlet's <see cref="TerminalPosition"/> is its slot, for the probes).</summary>
        public Vector3 ScrewPosition(BoardPoint screw) => (WiringBoard.IsOutletScrew(screw) || factory && WiringBoard.IsMachineScrew(screw) || power && screw==BoardPoint.PanelBond) && (Find(WiringBoard.OutletOf(screw))!=null || screw==BoardPoint.PanelBond) ? ScrewWorldFrame(screw).position:TerminalPosition(screw);
        /// <summary>From the house panel's breaker into the wall, down to above the box and into its cable (line, neutral and ground side by side).</summary>
        void FromPanel(Unit u,int r,List<Vector3> world)
        {
            var side=u.Anchor.right*(r==0 ? .004f:r==1 ? -.004f:0);
            var start=BreakerPosition+side;
            var inWall=start-u.Anchor.up*.03f;
            var cable=u.Anchor.TransformPoint(u.CableRoute[0])+side;
            world.Add(start); world.Add(inWall);
            world.Add(cable+Vector3.up*(inWall.y-cable.y));
            foreach(var p in u.CableRoute) world.Add(u.Anchor.TransformPoint(p)+side);
        }

        // ---------------------------------------------------------------- materials
        void CreateMaterials()
        {
            ivory=Lit("Receptacle ivory",new Color(.93f,.90f,.82f),.55f);
            brass=Lit("Brass terminal",new Color(.82f,.64f,.30f),.65f,.9f);
            zinc=Lit("Silver terminal",new Color(.78f,.80f,.82f),.65f,.9f);
            greenScrew=Lit("Green ground screw",new Color(.10f,.48f,.18f),.55f,.6f);
            steel=Lit("Yoke steel",new Color(.70f,.71f,.72f),.5f,.8f);
            boxBlue=Lit("PVC box blue",new Color(.16f,.33f,.62f),.35f);
            blackPlastic=Lit("Breaker handle black",new Color(.05f,.055f,.06f),.35f);
            breakerWhite=Lit("Breaker white",new Color(.93f,.93f,.91f),.45f);
            copperMat=Lit("Bare copper",new Color(.96f,.56f,.30f),.55f,.55f);
            redInsulation=Lit("Line red THHN",new Color(.74f,.06f,.05f),.48f);
            whiteInsulation=Lit("Neutral white THHN",new Color(.93f,.93f,.90f),.48f);
            greenInsulation=Lit("Ground green THHN",new Color(.08f,.52f,.20f),.48f);
            sheath=Lit("Cable sheath",new Color(.86f,.85f,.82f),.30f);
            plywood=Lit("Trainer plywood",new Color(.80f,.66f,.47f),.18f);
            moduleSeam=Lit("Module seam",new Color(.80f,.78f,.72f),.3f);
            oldCopper=Lit("Old copper",new Color(.22f,.14f,.10f),.25f,.45f);
            slotInk=Lit("Slot shadow",new Color(.05f,.05f,.05f),.1f);
        }
        Material Lit(string name,Color color,float smoothness,float metallic=0)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=name,color=color};
            m.SetFloat("_Smoothness",smoothness); m.SetFloat("_Metallic",metallic); return Track(m);
        }
        T Track<T>(T item) where T:Object { owned.Add(item); return item; }
        static void Kill(Object item) { if(item==null) return; if(Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
        void OnDestroy() { foreach(var item in owned) if(item!=null) Kill(item); }
    }
}
