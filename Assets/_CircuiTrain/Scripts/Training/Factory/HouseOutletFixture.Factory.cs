using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4's work wall on the same fixture: lights A and B, two LED T8 battens on the wall over
    /// the machine table, each with its terminal block (L, ground, N) under a hinged end cover and its
    /// three tails coming down the flexible drop from the cable tray; circuit 9's terminal box for the
    /// machines, with the machines' cable rising to it from the table; the bay's lighting panel (door
    /// open on circuit 7, the lights, and circuit 9, the machines, and the learner's lock and tag when
    /// it is locked out); and the row's wall switch. Geometry follows the replayed
    /// <see cref="WiringBoard"/>: nothing here decides anything. What is lit and what runs comes from
    /// the board's own load flow.
    /// </summary>
    public sealed partial class HouseOutletFixture
    {
        // A batten's anchor frame: +X along the wall (the batten runs right from its terminal end), +Y out, +Z up.
        const float BattenLength=1.20f, ChannelDepth=.045f, ChannelHeight=.07f, CoverW=.16f, TubeRadius=.014f;
        /// <summary>Terminal block screws along the block: L, ground, N (the ground between them, as on the outlets).</summary>
        static float BlockX(BoardRole role) => role==BoardRole.Line ? -.02f:role==BoardRole.Ground ? 0:.02f;
        const float BlockTop=.0165f, FacPanelW=.40f, FacPanelH=.56f, FacPanelD=.12f;
        bool factory;
        FactoryBay bay;
        Material battenWhite, tubeLit, tubeDark, blockGrey, heavySheath, lockRed, tagWhite, panelBeige;
        Transform machineHandle, lockout, switchRocker, switchTarget, machineBreakerTarget, lockoutTarget;
        readonly Dictionary<char,Renderer> tubes=new Dictionary<char,Renderer>();
        readonly Dictionary<char,Light> battenLamps=new Dictionary<char,Light>();
        readonly List<Vector3> machineCable=new List<Vector3>();
        /// <summary>Lord Overload's tap: the cable he ran from circuit 9's box to a light (shown only while it is there).</summary>
        MeshFilter tapCable;
        // The tap cable's sheath, and the bends it and its conductors take along the wall.
        const float TapSheath=.0068f, TapBend=.02f;
        Vector3 homeRunLow, homeRunHigh, machineRunLow, machineRunHigh, mainBreaker, neutralBar, groundBarPoint, switchPoint;
        bool flickerA, flickerB, litA, litB;

        public bool IsFactory => factory;
        /// <summary>Circuit 9's breaker in the lighting panel, the machines' own.</summary>
        public Transform MachineBreakerTarget => machineBreakerTarget;
        public Vector3 MachineBreakerPosition => machineBreakerTarget!=null ? machineBreakerTarget.position:BreakerPosition;
        /// <summary>The learner's lock and tag on circuit 7's breaker (shown while it is locked out); clicking it takes them off.</summary>
        public Transform LockTarget => lockout;
        /// <summary>The red lockout station on the wall: clicking it puts the learner's lock and tag on circuit 7.</summary>
        public Transform LockoutStationTarget => lockoutTarget;
        public Vector3 LockoutStationPosition => lockoutTarget!=null ? lockoutTarget.position:BreakerPosition;
        public Transform SwitchTarget => switchTarget;
        public Vector3 SwitchPosition => switchPoint;
        /// <summary>Where the clamp closes round the lighting circuit's red home run, in the open panel.</summary>
        public Vector3 HomeRunPosition => Vector3.Lerp(homeRunLow,homeRunHigh,.55f);
        public Vector3 HomeRunDirection => (homeRunHigh-homeRunLow).normalized;
        /// <summary>A light's terminal end (its block), and the whole batten's middle.</summary>
        public Vector3 BattenCentre(char light) { var u=Find(light); return u==null ? transform.position:u.Anchor.TransformPoint(new Vector3(BattenLength*.5f-.07f,ChannelDepth*.5f,0)); }
        public bool LightLit(char light) => light=='B' ? litB:litA;

        // ---------------------------------------------------------------- build
        void CreateFactoryMaterials()
        {
            battenWhite=Lit("Batten enamel",new Color(.94f,.94f,.92f),.5f,.2f);
            tubeLit=Lit("LED tube lit",new Color(.97f,.99f,1f),.85f); tubeLit.EnableKeyword("_EMISSION"); tubeLit.SetColor("_EmissionColor",new Color(.97f,.99f,1f)*1.4f);
            tubeDark=Lit("LED tube dark",new Color(.84f,.85f,.84f),.7f);
            blockGrey=Lit("Terminal block",new Color(.74f,.74f,.71f),.35f);
            heavySheath=Lit("Machines' cable",new Color(.08f,.08f,.09f),.35f);
            lockRed=Lit("Lockout red",new Color(.80f,.07f,.06f),.5f);
            tagWhite=Lit("Danger tag",new Color(.97f,.96f,.92f),.25f);
            panelBeige=Lit("Panel enamel",new Color(.80f,.79f,.74f),.45f,.3f);
            galvanized=Lit("Galvanized box steel",new Color(.70f,.72f,.73f),.55f,.75f);
        }

        /// <summary>An LED batten on the wall at its anchor: channel, driver, tube, the terminal block at its left end and the end cover.</summary>
        Unit BuildBattenUnit(char light,Transform anchor)
        {
            var u=new Unit {Outlet=light,Anchor=anchor,Surface=true};
            u.Box=Group(anchor,"Batten channel",Vector3.zero);
            float left=-.07f, mid=left+BattenLength*.5f;
            Box(u.Box,"Channel back",new Vector3(mid,.001f,0),new Vector3(BattenLength,.002f,ChannelHeight),battenWhite);
            foreach(float z in new[]{-ChannelHeight*.5f,ChannelHeight*.5f}) Box(u.Box,"Channel lip",new Vector3(mid,ChannelDepth*.5f,z),new Vector3(BattenLength,ChannelDepth,.002f),battenWhite);
            foreach(float x in new[]{left,left+BattenLength}) Box(u.Box,"End cap",new Vector3(x,ChannelDepth*.5f,0),new Vector3(.003f,ChannelDepth,ChannelHeight),battenWhite);
            Box(u.Box,"Partition",new Vector3(.09f,ChannelDepth*.5f,0),new Vector3(.003f,ChannelDepth,ChannelHeight),battenWhite);
            Box(u.Box,"LED driver",new Vector3(.19f,.012f,0),new Vector3(.17f,.022f,.034f),Lit("LED driver case",new Color(.30f,.31f,.32f),.4f));
            foreach(float x in new[]{.10f,BattenLength-.09f}) Box(u.Box,"Tube holder",new Vector3(x,.045f,0),new Vector3(.018f,.03f,.03f),battenWhite);
            var tube=Cylinder(u.Box,"LED tube",new Vector3(.10f+(BattenLength-.19f)*.5f,.055f,0),TubeRadius,BattenLength-.21f,tubeDark,new Vector3(0,0,90));
            tubes[light]=tube.GetComponent<Renderer>();
            var lamp=new GameObject("Batten light").AddComponent<Light>(); lamp.transform.SetParent(u.Box,false);
            lamp.transform.localPosition=new Vector3(mid,.60f,-.15f); lamp.type=LightType.Point; lamp.range=2.8f; lamp.intensity=.3f;
            lamp.color=new Color(.96f,.98f,1f); lamp.shadows=LightShadows.None; lamp.enabled=false; battenLamps[light]=lamp;
            Label(u.Box,"LIGHT "+light,new Vector3(.55f,.0025f,.026f),.0013f,new Color(.35f,.35f,.36f),FaceText);
            // The terminal block on the tray at the terminal end.
            u.Device=Group(anchor,"Terminal block "+light,new Vector3(0,.006f,0));
            BuildTerminalBlock(u,"L   ⏚   N");
            // The end cover, hinged at the channel's lower lip; its screw goes into the lip's hole.
            u.Plate=Group(anchor,"End cover hinge",new Vector3(.01f,ChannelDepth+.004f,-ChannelHeight*.5f));
            Box(u.Plate,"End cover",new Vector3(0,0,ChannelHeight*.5f),new Vector3(CoverW,.003f,ChannelHeight+.004f),battenWhite);
            u.PlateScrew[0]=Group(u.Plate,"Cover screw",new Vector3(.055f,.0022f,ChannelHeight*.5f));
            MeshPart(u.PlateScrew[0],"Slotted head",slottedHead,zinc,Vector3.zero);
            var coverHit=u.Plate.gameObject.AddComponent<BoxCollider>(); coverHit.center=new Vector3(0,0,ChannelHeight*.5f); coverHit.size=new Vector3(CoverW,.006f,ChannelHeight);
            u.YokeScrew=Group(anchor,"Cover screw hole",new Vector3(.065f,ChannelDepth+.001f,0));
            Cylinder(u.YokeScrew,"Screw boss",Vector3.zero,.0035f,.002f,zinc,Vector3.zero);
            MakeTails(u,false);
            return u;
        }
        /// <summary>Circuit 9's terminal box: a galvanized surface box, lid off, a three-way block whose own feed comes from above.</summary>
        Unit BuildMachineUnit(Transform anchor)
        {
            var u=new Unit {Outlet='M',Anchor=anchor,Surface=true};
            u.Box=Group(anchor,"Circuit 9 box",Vector3.zero);
            const float w=.13f, h=.13f, d=.06f, t=.0015f;
            Box(u.Box,"Box back",new Vector3(0,t*.5f,0),new Vector3(w,t,h),galvanized);
            Box(u.Box,"Box side L",new Vector3(-w*.5f,d*.5f,0),new Vector3(t,d,h),galvanized);
            Box(u.Box,"Box side R",new Vector3(w*.5f,d*.5f,0),new Vector3(t,d,h),galvanized);
            Box(u.Box,"Box top",new Vector3(0,d*.5f,h*.5f),new Vector3(w,d,t),galvanized);
            Box(u.Box,"Box bottom",new Vector3(0,d*.5f,-h*.5f),new Vector3(w,d,t),galvanized);
            Cylinder(u.Box,"Cable gland",new Vector3(.035f,.03f,-h*.5f-.008f),.010f,.016f,blackPlastic,Vector3.zero);
            Label(u.Box,"CKT 9 · MACHINES · 30 A",new Vector3(0,.002f,h*.5f+.018f),.0011f,new Color(.12f,.12f,.14f),FaceText);
            u.Device=Group(anchor,"Circuit 9 terminal block",new Vector3(0,.014f,0));
            BuildTerminalBlock(u,"L   ⏚   N");
            // Circuit 9's own wires come down the drop into the top of the block, one under each clamp.
            foreach(var role in Roles) {
                var feed=MeshObject(anchor,"Circuit 9 feed "+role,role==BoardRole.Line ? redInsulation:role==BoardRole.Neutral ? whiteInsulation:greenInsulation);
                float x=BlockX(role);
                CableMesh.Build(feed.sharedMesh,new List<Vector3>{new Vector3(x*.4f,.045f,h*.5f+.03f),new Vector3(x*.6f,.04f,.04f),new Vector3(x,.026f,.016f),new Vector3(x,.024f,.010f)},WireRadius*1.25f,.01f,10);
            }
            // The machines' cable from the table, clipped flat to the wall the way it is run: straight up,
            // across under the box, and up into the gland.
            machineCable.Clear();
            var feedAt=bay!=null && bay.MachineFeed!=null ? bay.MachineFeed.position:anchor.TransformPoint(new Vector3(.2f,.03f,-1f));
            var start=anchor.InverseTransformPoint(feedAt);
            var gland=new Vector3(.035f,.03f,-h*.5f-.014f);
            float across=gland.z-.16f;
            machineCable.AddRange(new[]{start+new Vector3(0,.01f,0),new Vector3(start.x,.02f,start.z+.08f),new Vector3(start.x,.02f,across),
                new Vector3(gland.x,.02f,across),new Vector3(gland.x,.03f,gland.z-.05f),gland});
            var cable=MeshObject(anchor,"Machines' cable",heavySheath);
            CableMesh.Build(cable.sharedMesh,machineCable,.0075f,.04f,12);
            ClipAlong(anchor,machineCable[1],machineCable[2]); ClipAlong(anchor,machineCable[2],machineCable[3]);
            tapCable=MeshObject(anchor,"Tap cable",heavySheath);
            MakeTails(u,true);
            return u;
        }
        /// <summary>Saddle clips about every 30 cm along a straight run of cable on the wall (anchor space).</summary>
        void ClipAlong(Transform anchor,Vector3 from,Vector3 to)
        {
            var along=to-from; int count=Mathf.Max(1,Mathf.FloorToInt(along.magnitude/.3f));
            bool across=Mathf.Abs(along.x)>Mathf.Abs(along.z);
            for(int i=1;i<=count;i++) {
                var clip=Box(anchor,"Cable clip",Vector3.Lerp(from,to,i/(count+1f)),across ? new Vector3(.008f,.016f,.02f):new Vector3(.02f,.016f,.008f),zinc);
                clip.localPosition=new Vector3(clip.localPosition.x,.018f,clip.localPosition.z);
            }
        }
        /// <summary>The light whose block a machines' tail is hooked on, or being hooked onto: Lord Overload's tap.</summary>
        char TapLight(WiringBoard state,BoardPoint tail)
        {
            var end=state.End(tail);
            bool wrapping=wrapDegrees!=0 && wrapEnd==tail && !end.Seated && end.Strip!=StripLength.None;
            if(!end.Seated && !wrapping) return '\0';
            var screw=wrapping ? wrapScrew:end.Terminal;
            if(WiringBoard.IsMachineScrew(screw)) return '\0';
            char light=WiringBoard.OutletOf(screw);
            return (light=='A' || light=='B') && Find(light)!=null ? light:'\0';
        }
        /// <summary>
        /// The tap's run, circuit 9's box to a light, in the box's anchor space: out of the top knockout on
        /// the light's side, up the wall, along it above the light and down into the batten's channel
        /// beside its drop. <paramref name="lift"/> sets a conductor off the cable's middle, out from the
        /// wall, so the three run inside the sheath.
        /// </summary>
        List<Vector3> TapRun(Unit box,char light,float lift)
        {
            var batten=Find(light);
            Vector3 FromBatten(Vector3 p) => box.Anchor.InverseTransformPoint(batten.Anchor.TransformPoint(p));
            const float boxTop=.065f, wall=.016f;
            var entry=FromBatten(new Vector3(-.035f,.024f,ChannelHeight*.5f+.012f));
            float above=FromBatten(new Vector3(0,0,ChannelHeight*.5f+.09f)).z;
            float x=entry.x>=0 ? .045f:-.045f;
            return new List<Vector3>{
                new Vector3(x,.03f+lift,boxTop-.012f),new Vector3(x,.03f+lift,boxTop+.012f),new Vector3(x,wall+lift,boxTop+.05f),
                new Vector3(x,wall+lift,above),new Vector3(entry.x,wall+lift,above),new Vector3(entry.x,entry.y+lift,entry.z+.03f),new Vector3(entry.x,entry.y+lift,entry.z)};
        }
        static float TapLift(int r) => Roles[r]==BoardRole.Line ? -.0034f:Roles[r]==BoardRole.Neutral ? .0034f:0;
        void ApplyTapCable(WiringBoard state,Unit u)
        {
            if(tapCable==null) return;
            char light='\0';
            for(int r=0;r<3 && light=='\0';r++) light=TapLight(state,WiringBoard.Tail(u.Outlet,Roles[r]));
            if(light=='\0') { tapCable.sharedMesh.Clear(); return; }
            CableMesh.Build(tapCable.sharedMesh,TapRun(u,light,0),TapSheath,TapBend,12);
        }
        void BuildTerminalBlock(Unit u,string marks)
        {
            Box(u.Device,"Block body",new Vector3(0,.008f,0),new Vector3(.066f,.016f,.024f),blockGrey);
            foreach(float x in new[]{-.01f,.01f}) Box(u.Device,"Block barrier",new Vector3(x,.0175f,0),new Vector3(.002f,.004f,.024f),blockGrey);
            Label(u.Device,marks,new Vector3(0,.0163f,-.0105f),.0008f,new Color(.12f,.12f,.14f),FaceText);
            for(int r=0;r<3;r++) {
                var role=Roles[r];
                var frame=FactoryScrewFrame(u,role);
                var root=Group(u.Device,"Terminal screw "+WiringBoard.Screw(u.Outlet,role),Vector3.zero);
                root.localPosition=frame.position; root.localRotation=frame.rotation;
                var metal=role==BoardRole.Line ? brass:role==BoardRole.Neutral ? zinc:greenScrew;
                MeshPart(root,"Washer",washerMesh,metal,new Vector3(0,.0004f,0));
                var turn=Group(root,"Turning screw",new Vector3(0,.0009f+.0035f*ScrewScale,0));
                MeshPart(turn,"Slotted head",slottedHead,metal,Vector3.zero);
                MeshPart(turn,"Thread",threadMesh,metal,Vector3.zero);
                u.ScrewRoot[r]=root; u.ScrewTurn[r]=turn;
                var hit=root.gameObject.AddComponent<SphereCollider>(); hit.radius=.008f;
            }
        }
        void MakeTails(Unit u,bool heavy)
        {
            for(int r=0;r<3;r++) {
                u.Tail[r]=MeshObject(u.Anchor,(heavy ? "Machines' tail ":"Tail ")+Roles[r],Roles[r]==BoardRole.Line ? redInsulation:Roles[r]==BoardRole.Neutral ? whiteInsulation:greenInsulation);
                u.Copper[r]=MeshObject(u.Anchor,"Copper "+Roles[r],copperMat);
                u.Strays[r]=MeshObject(u.Anchor,"Loose strands "+Roles[r],copperMat);
            }
        }
        /// <summary>
        /// A screw's working frame on a terminal block (device-local): +Y out of its head (out of the
        /// wall), +Z the way its wire comes to it: down from the drop on a light, up from the machines'
        /// cable on circuit 9's block.
        /// </summary>
        static Pose FactoryScrewFrame(Unit u,BoardRole role) =>
            new Pose(new Vector3(BlockX(role),BlockTop,0),Quaternion.LookRotation(u.Outlet=='M' ? Vector3.forward:Vector3.back,Vector3.up));

        /// <summary>The bay's lighting panel: enclosure, open door, the main breaker, circuits 7 and 9, the bars and the home runs.</summary>
        void BuildFactoryPanel(Transform anchor)
        {
            var panel=Group(transform,"Bay lighting panel",Vector3.zero,anchor);
            const float t=.0015f, W=FacPanelW, H=FacPanelH, D=FacPanelD;
            Box(panel,"Back plate",new Vector3(0,t*.5f,0),new Vector3(W,t,H),Lit("Panel back plate",new Color(.88f,.88f,.86f),.35f));
            Box(panel,"Side left",new Vector3(-W*.5f,D*.5f,0),new Vector3(t*2,D,H),panelBeige);
            Box(panel,"Side right",new Vector3(W*.5f,D*.5f,0),new Vector3(t*2,D,H),panelBeige);
            Box(panel,"Top",new Vector3(0,D*.5f,H*.5f),new Vector3(W,D,t*2),panelBeige);
            Box(panel,"Bottom",new Vector3(0,D*.5f,-H*.5f),new Vector3(W,D,t*2),panelBeige);
            var door=Group(panel,"Door hinge",new Vector3(-W*.5f,D,0)); door.localRotation=Quaternion.Euler(0,0,108);
            Box(door,"Door",new Vector3(W*.5f,.006f,0),new Vector3(W,t*2,H),panelBeige);
            Box(door,"Directory card",new Vector3(W*.5f,-.001f,.08f),new Vector3(W*.62f,.001f,.22f),tagWhite);
            Label(door,"5  OFFICE        7  BAY 2 LIGHTS",new Vector3(W*.5f,-.002f,.15f),.0008f,new Color(.1f,.1f,.12f),new Vector3(-90,0,180));
            Label(door,"9  BAY 2 MACHINES   11  SPARE",new Vector3(W*.5f,-.002f,.12f),.0008f,new Color(.1f,.1f,.12f),new Vector3(-90,0,180));
            // The main breaker at the top, the branch row below it, the bars at the bottom.
            Box(panel,"DIN rail main",new Vector3(0,.012f,.17f),new Vector3(.12f,.008f,.035f),zinc);
            var main=Box(panel,"Main breaker 60A 2P",new Vector3(0,.036f,.17f),new Vector3(.072f,.040f,.085f),breakerWhite);
            Box(main,"Handle",new Vector3(0,.55f,.12f),new Vector3(.8f,.4f,.13f),blackPlastic);
            Label(panel,"MAIN 60 A",new Vector3(0,.0565f,.125f),.0008f,new Color(.1f,.1f,.1f),FaceText);
            mainBreaker=panel.TransformPoint(new Vector3(0,.03f,.17f));
            Box(panel,"DIN rail branch",new Vector3(0,.012f,0),new Vector3(W-.06f,.008f,.035f),zinc);
            breakerHandle=BuildBranch(panel,new Vector3(-.06f,.016f,0),"7","BAY 2 LIGHTS","C20",out var lights);
            BreakerTarget=lights;
            machineHandle=BuildBranch(panel,new Vector3(.06f,.016f,0),"9","BAY 2 MACHINES","C30",out var machines);
            machineBreakerTarget=machines;
            foreach(var (x,n) in new[]{(-.12f,"5"),(.12f,"11")}) {
                var body=Box(panel,"Breaker "+n,new Vector3(x,.036f,0),new Vector3(.036f,.040f,.080f),breakerWhite);
                Box(body,"Handle",new Vector3(0,.55f,.12f),new Vector3(.75f,.4f,.13f),blackPlastic);
                Label(panel,n,new Vector3(x,.0565f,-.034f),.0009f,new Color(.1f,.1f,.1f),FaceText);
            }
            // The home runs: each branch's red wire up out of the top, into its conduit to the tray.
            homeRunLow=panel.TransformPoint(new Vector3(-.06f,.042f,.045f)); homeRunHigh=panel.TransformPoint(new Vector3(-.06f,.042f,H*.5f+.01f));
            machineRunLow=panel.TransformPoint(new Vector3(.06f,.042f,.045f)); machineRunHigh=panel.TransformPoint(new Vector3(.06f,.042f,H*.5f+.01f));
            foreach(var (name,a,b,radius) in new[]{("Circuit 7 home run",homeRunLow,homeRunHigh,WireRadius*1.2f),("Circuit 9 home run",machineRunLow,machineRunHigh,WireRadius*1.4f)}) {
                var wire=MeshObject(transform,name,redInsulation);
                CableMesh.Build(wire.sharedMesh,new List<Vector3>{transform.InverseTransformPoint(a),transform.InverseTransformPoint(Vector3.Lerp(a,b,.5f)+anchor.up*.004f),transform.InverseTransformPoint(b)},radius,.01f,10);
            }
            Label(panel,"CKT 7",new Vector3(-.085f,.003f,.11f),.0010f,new Color(.55f,.08f,.06f),FaceText);
            Box(panel,"Neutral bar",new Vector3(-.04f,.018f,-.19f),new Vector3(.20f,.010f,.012f),Lit("Panel bar copper",new Color(.84f,.52f,.30f),.6f,.8f));
            Box(panel,"Ground bar",new Vector3(-.04f,.018f,-.23f),new Vector3(.20f,.010f,.012f),Lit("Panel bar copper",new Color(.84f,.52f,.30f),.6f,.8f));
            Label(panel,"N",new Vector3(-.16f,.012f,-.19f),.0012f,new Color(.1f,.1f,.1f),FaceText);
            Label(panel,"G",new Vector3(-.16f,.012f,-.23f),.0012f,new Color(.1f,.45f,.15f),FaceText);
            neutralBar=panel.TransformPoint(new Vector3(-.04f,.024f,-.19f)); groundBarPoint=panel.TransformPoint(new Vector3(-.04f,.024f,-.23f));
            Label(panel,"LP-2 · BAY 2 · 230 V",new Vector3(0,.003f,H*.5f+.04f),.0016f,new Color(.15f,.15f,.15f),FaceText);
            // The learner's lock and tag, on circuit 7's handle while it is locked out.
            lockout=Group(lights,"Lock and tag",new Vector3(0,.046f,-.01f));
            Box(lockout,"Breaker lockout clamp",new Vector3(0,.004f,0),new Vector3(.034f,.012f,.03f),lockRed);
            var hasp=Group(lockout,"Padlock",new Vector3(0,.012f,-.03f));
            Box(hasp,"Padlock body",new Vector3(0,0,-.012f),new Vector3(.03f,.014f,.026f),lockRed);
            Cylinder(hasp,"Shackle",new Vector3(0,0,.008f),.009f,.016f,zinc,new Vector3(90,0,0));
            var tag=Group(hasp,"Danger tag",new Vector3(0,.004f,-.03f)); tag.localRotation=Quaternion.Euler(-8,0,4);
            Box(tag,"Tag",new Vector3(0,0,-.04f),new Vector3(.05f,.0012f,.08f),tagWhite);
            Box(tag,"Tag header",new Vector3(0,.0008f,-.011f),new Vector3(.05f,.0006f,.018f),lockRed);
            Label(tag,"DANGER",new Vector3(0,.0013f,-.011f),.0008f,Color.white,FaceText);
            Label(tag,"DO NOT",new Vector3(0,.0010f,-.035f),.00075f,new Color(.1f,.1f,.1f),FaceText);
            Label(tag,"OPERATE",new Vector3(0,.0010f,-.047f),.00075f,new Color(.1f,.1f,.1f),FaceText);
            Label(tag,"Locked by: you",new Vector3(0,.0010f,-.064f),.0006f,new Color(.55f,.08f,.06f),FaceText);
            var lockHit=lockout.gameObject.AddComponent<BoxCollider>(); lockHit.center=new Vector3(0,.01f,-.04f); lockHit.size=new Vector3(.06f,.03f,.11f);
            lockout.gameObject.SetActive(false);
        }
        /// <summary>One branch breaker on the rail: its handle up for ON, its number and circuit tag.</summary>
        Transform BuildBranch(Transform panel,Vector3 at,string number,string circuit,string rating,out Transform target)
        {
            var breaker=Group(panel,"Circuit "+number+" breaker",at);
            Box(breaker,"Breaker body",new Vector3(0,.020f,0),new Vector3(.036f,.040f,.082f),breakerWhite);
            Box(breaker,"Pole divider",new Vector3(0,.0405f,0),new Vector3(.0012f,.002f,.05f),steel);
            var handle=Group(breaker,"Tied handle pivot",new Vector3(0,.040f,0));
            Box(handle,"Handle",new Vector3(0,.012f,0),new Vector3(.030f,.024f,.011f),blackPlastic);
            Box(handle,"Handle tie bar",new Vector3(0,.0245f,0),new Vector3(.033f,.003f,.006f),blackPlastic);
            Label(breaker,rating+"  2P",new Vector3(0,.0408f,-.032f),.0007f,new Color(.1f,.1f,.1f),FaceText);
            Box(breaker,"Circuit tag",new Vector3(0,.0408f,.050f),new Vector3(.05f,.0006f,.014f),breakerWhite);
            Label(breaker,number+" · "+circuit,new Vector3(0,.0415f,.050f),.00058f,new Color(.55f,.08f,.06f),FaceText);
            Label(breaker,"ON",new Vector3(.024f,.0408f,.030f),.0006f,new Color(.1f,.45f,.15f),FaceText);
            Label(breaker,"OFF",new Vector3(.024f,.0408f,-.022f),.0006f,new Color(.6f,.08f,.06f),FaceText);
            var hit=breaker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.04f,0); hit.size=new Vector3(.05f,.04f,.095f);
            target=breaker; return handle;
        }
        /// <summary>The row's switch on the wall: a one-gang plate with a big rocker, up for ON.</summary>
        void BuildRowSwitch(Transform anchor)
        {
            var plate=Group(transform,"Row switch",Vector3.zero,anchor);
            Box(plate,"Switch box",new Vector3(0,.012f,0),new Vector3(.075f,.024f,.12f),galvanized);
            Box(plate,"Plate",new Vector3(0,.026f,0),new Vector3(.072f,.004f,.118f),ivory);
            switchRocker=Group(plate,"Rocker pivot",new Vector3(0,.028f,0));
            Box(switchRocker,"Rocker",new Vector3(0,.004f,0),new Vector3(.03f,.008f,.05f),ivory);
            Box(switchRocker,"ON mark",new Vector3(0,.0085f,.018f),new Vector3(.012f,.001f,.004f),Lit("Rocker mark",new Color(.8f,.15f,.1f),.4f));
            Label(plate,"BAY 2 LIGHTS",new Vector3(0,.0285f,.075f),.0009f,new Color(.15f,.15f,.15f),FaceText);
            switchTarget=plate; switchPoint=plate.TransformPoint(new Vector3(0,.032f,0));
            var hit=plate.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.02f,0); hit.size=new Vector3(.08f,.04f,.13f);
        }
        void BuildFactoryWall()
        {
            wallOut=house.WorkWall.up; runRight=house.WorkWall.right;
            BuildFactoryPanel(house.Panel);
            if(bay!=null && bay.WallSwitch!=null) BuildRowSwitch(bay.WallSwitch);
            if(bay!=null && bay.MachineBox!=null) units.Add(BuildMachineUnit(bay.MachineBox));
            if(bay!=null && bay.LockoutStation!=null) {
                // A click target over the lockout station prop (props carry no colliders).
                lockoutTarget=Group(transform,"Lockout station target",Vector3.zero,bay.LockoutStation);
                lockoutTarget.position=bay.LockoutStation.position+Vector3.up*.24f+wallOut*.04f; lockoutTarget.rotation=house.WorkWall.rotation;
                var hit=lockoutTarget.gameObject.AddComponent<BoxCollider>(); hit.size=new Vector3(.6f,.1f,.48f);
            }
        }

        // ---------------------------------------------------------------- state
        void ApplyBattenUnit(WiringBoard state,Unit u)
        {
            bool fitted=u.Outlet!='M' && state.Fitted(u.Outlet);
            u.FittedShown=fitted;
            // A light's end cover swings shut when it is fitted; circuit 9's box has its lid off throughout.
            if(u.Plate!=null) {
                u.Plate.localRotation=fitted ? Quaternion.identity:Quaternion.Euler(-104,0,0);
                u.Plate.gameObject.SetActive(!u.Cutaway);
                TurnMount(u,0);
            }
            for(int r=0;r<3;r++) { var screw=WiringBoard.Screw(u.Outlet,Roles[r]); SetScrew(screw,0,state.Tight(screw) ? 0:1); }
            for(int r=0;r<3;r++) BuildFactoryTail(state,u,r);
            if(u.Outlet=='M') ApplyTapCable(state,u);
        }
        /// <summary>Breakers, the lock, the switch, and what is lit and running, from the board's own load flow.</summary>
        void ApplyFactory(WiringBoard state)
        {
            if(!factory) return;
            if(machineHandle!=null) machineHandle.localRotation=Quaternion.Euler(state.MachineBreakerOn ? -38:38,0,0);
            if(lockout!=null) lockout.gameObject.SetActive(state.LockedOut);
            if(switchRocker!=null) switchRocker.localRotation=Quaternion.Euler(state.SwitchOn ? -12:12,0,0);
            var flow=state.LiveFlow();
            bool Bright(string device) => flow.DeviceVolts(device)>=WiringBoard.LitVolts;
            litA=Bright("LUM-A"); litB=Bright("LUM-B");
            // A line hooked the wrong way and pushed out under its screw: the light flickers instead of going dark.
            flickerA=!litA && PushedOut(state,'A') && state.Energized && state.SwitchOn;
            flickerB=!litB && PushedOut(state,'B') && state.Energized && state.SwitchOn;
            ShowBatten('A',litA); ShowBatten('B',litB);
            if(bay!=null) { bay.ShowRow(Bright("BATTEN-1")); bay.RunMachines(Bright(WiringBoard.Machines)); }
        }
        static bool PushedOut(WiringBoard state,char light)
        {
            foreach(var tail in WiringBoard.TailsOf(light)) {
                var end=state.End(tail);
                if(end.Seated && end.Wrap==WireWrap.CounterClockwise && state.Tight(end.Terminal)) return true;
            }
            return false;
        }
        void ShowBatten(char light,bool lit)
        {
            if(tubes.TryGetValue(light,out var tube) && tube!=null) tube.sharedMaterial=lit ? tubeLit:tubeDark;
            if(battenLamps.TryGetValue(light,out var lamp) && lamp!=null) lamp.enabled=lit;
        }
        void UpdateFlicker()
        {
            if(!factory || !(flickerA || flickerB)) return;
            // A bad contact: mostly dark, catching for a moment now and then.
            foreach(var (light,on) in new[]{('A',flickerA),('B',flickerB)}) {
                if(!on) continue;
                float n=Mathf.PerlinNoise(Time.unscaledTime*7f,light=='A' ? .3f:4.1f);
                ShowBatten(light,n>.62f);
            }
        }

        // ---------------------------------------------------------------- the wires
        /// <summary>Where a tail leaves its drop (a light) or the machines' cable (circuit 9's tails), anchor space.</summary>
        Vector3 FactoryTailExit(Unit u,int r)
        {
            float side=Roles[r]==BoardRole.Line ? -.005f:Roles[r]==BoardRole.Neutral ? .005f:0;
            if(u.Outlet=='M') { var gland=machineCable.Count>0 ? machineCable[machineCable.Count-1]:new Vector3(.035f,.03f,-.08f); return gland+new Vector3(side,0,.012f); }
            return new Vector3(side,.050f,ChannelHeight*.5f+.02f);
        }
        /// <summary>A loose tail hangs: a light's down past its block, in front of the cover; the machines' up out of the gland.</summary>
        Vector3 FactoryTailRest(Unit u,int r)
        {
            float x=BlockX(Roles[r])*1.6f;
            return u.Outlet=='M' ? new Vector3(.035f+x,.075f,-.02f+(r==2 ? .008f:0)) : new Vector3(x,.085f,-.050f-(r==2 ? .010f:0));
        }
        Vector3 FactoryRestDirection(Unit u,int r)
        {
            float x=Roles[r]==BoardRole.Line ? -.2f:Roles[r]==BoardRole.Neutral ? .2f:0;
            return u.Outlet=='M' ? new Vector3(x,.35f,1f).normalized:new Vector3(x,.35f,-1f).normalized;
        }
        void BuildFactoryTail(WiringBoard state,Unit u,int r)
        {
            var tail=WiringBoard.Tail(u.Outlet,Roles[r]);
            var exit=FactoryTailExit(u,r);
            var shape=Shape(state,u,tail,FactoryTailRest(u,r),FactoryRestDirection(u,r));
            bool machine=u.Outlet=='M';
            var inside=exit+new Vector3(0,0,machine ? -.025f:.025f);
            var route=new List<Vector3>{inside,exit};
            char tapped=machine ? TapLight(state,tail):'\0';
            if(tapped!='\0') {
                // Lord Overload's tap: up through the open box and away in the tap cable, out of it only
                // inside the light's channel, then onto the block.
                route.AddRange(TapRun(u,tapped,TapLift(r)));
                route.AddRange(shape.Approach);
            } else {
                var first=shape.Approach[0];
                // The wire bows out from the wall between where it leaves and where it lands.
                var bow=Vector3.Lerp(exit,first,.5f)+new Vector3(0,.018f+.02f*Mathf.Clamp01(Vector3.Distance(exit,first)/.3f),machine ? .01f:-.004f);
                if(Vector3.Distance(exit,first)>.02f) route.Add(bow);
                route.AddRange(shape.Approach);
            }
            u.Grab[r]=shape.Grab;
            CableMesh.Build(u.Tail[r].sharedMesh,route,machine ? WireRadius*1.25f:WireRadius,tapped!='\0' ? TapBend*.5f:BendRadius,10);
            u.TailRoute[r].Clear(); u.TailRoute[r].AddRange(route);
            u.CopperRoute[r].Clear(); u.CopperRoute[r].AddRange(shape.Copper);
            u.Copper[r].GetComponent<MeshRenderer>().sharedMaterial=state.End(tail).Old ? oldCopper:copperMat;
            if(shape.Copper.Count>=2) CableMesh.Build(u.Copper[r].sharedMesh,shape.Copper,machine ? CopperRadius*1.2f:CopperRadius,.001f,8); else u.Copper[r].sharedMesh.Clear();
            BuildStrays(u.Strays[r].sharedMesh,shape.Strays);
        }
        bool SetFactoryScrew(BoardPoint point,float degrees,float loose)
        {
            if(!WiringBoard.IsOutletScrew(point) && !WiringBoard.IsMachineScrew(point)) return false;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return true;
            int r=(int)WiringBoard.RoleOf(point)-1;
            var frame=FactoryScrewFrame(u,Roles[r]);
            u.ScrewRoot[r].localPosition=frame.position+frame.rotation*Vector3.up*(LooseLift*Mathf.Clamp01(loose));
            u.ScrewTurn[r].localRotation=Quaternion.Euler(0,degrees,0);
            return true;
        }

        // ---------------------------------------------------------------- positions
        /// <summary>Where a probe or tool meets a factory point that is not a wire end: a block's screw head, or the home run in the panel.</summary>
        Vector3 FactoryTerminal(BoardPoint point)
        {
            if(point==BoardPoint.HomeRun) return HomeRunPosition;
            var frame=ScrewWorldFrame(point);
            return frame.position+frame.rotation*Vector3.up*.003f;
        }
        /// <summary>Where the clamp closes round a conductor: the home run in the panel, or partway along a tail between its drop and its block.</summary>
        public Vector3 ClampPosition(BoardPoint point)
        {
            if(power) return PowerClampPosition(point);
            if(point==BoardPoint.HomeRun || !WiringBoard.Lands(point)) return HomeRunPosition;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return transform.position;
            int r=(int)WiringBoard.RoleOf(point)-1; var route=u.TailRoute[r];
            if(route.Count<2) return WireEndPosition(point);
            return u.Anchor.TransformPoint(Vector3.Lerp(route[1],route[Mathf.Min(2,route.Count-1)],.5f));
        }
        /// <summary>Along the conductor at the clamp, for closing the jaw square round it.</summary>
        public Vector3 ClampDirection(BoardPoint point)
        {
            if(power) return panelRoot!=null ? panelRoot.forward:Vector3.up;
            if(point==BoardPoint.HomeRun || !WiringBoard.Lands(point)) return HomeRunDirection;
            var u=Find(WiringBoard.OutletOf(point)); if(u==null) return Vector3.up;
            int r=(int)WiringBoard.RoleOf(point)-1; var route=u.TailRoute[r];
            if(route.Count<2) return Vector3.up;
            return u.Anchor.TransformDirection((route[Mathf.Min(2,route.Count-1)]-route[1]).normalized);
        }

        // ---------------------------------------------------------------- the current
        /// <summary>On the tray directly above a wall point.</summary>
        Vector3 TrayAbove(Vector3 wallPoint) { if(bay==null) return wallPoint+Vector3.up*.5f; var a=bay.TrayStart; var b=bay.TrayEnd; float t=Mathf.Clamp01(Vector3.Dot(wallPoint-a,(b-a).normalized)/(b-a).magnitude); return Vector3.Lerp(a,b,t); }
        Vector3 Lane(Vector3 p,float offset) => p+Vector3.up*offset*.4f+wallOut*offset;
        /// <summary>From the panel up a home run and its conduit onto the tray (one lane per conductor).</summary>
        void PanelToTray(Vector3 low,Vector3 high,float lane,List<Vector3> world)
        {
            world.Add(low); world.Add(high);
            var tray=TrayAbove(high);
            world.Add(Lane(new Vector3(high.x,tray.y-.04f,high.z),lane)); world.Add(Lane(tray,lane));
        }
        /// <summary>Along the tray to above a wall point, then down its drop to just above it.</summary>
        void TrayTo(Vector3 from,Vector3 wallPoint,float lane,float stopAbove,List<Vector3> world)
        {
            world.Add(Lane(TrayAbove(wallPoint),lane));
            world.Add(wallPoint+Vector3.up*stopAbove+wallOut*.05f);
        }
        Vector3 SwitchTop => switchPoint+Vector3.up*.07f;
        /// <summary>A circuit's neutral: along the neutral bar to below its home run, then up beside it and on to the tray.</summary>
        void NeutralUp(Vector3 low,Vector3 high,List<Vector3> world)
        {
            var beside=runRight*.014f;
            var foot=new Vector3(low.x,neutralBar.y,low.z)+beside;
            world.Add(neutralBar); world.Add(foot); world.Add(low-Vector3.up*.02f+beside);
            PanelToTray(low+beside,high+beside,-.012f,world);
        }
        bool FactoryRoute(CircuitEdge edge,List<Vector3> world)
        {
            world.Clear();
            string id=edge.Id;
            var row=bay!=null ? bay.RowFeed:new Vector3[0];
            switch(id) {
                case "cb-line": world.Add(mainBreaker); world.Add(BreakerPosition); return true;
                case "cbm-line": world.Add(mainBreaker); world.Add(MachineBreakerPosition); return true;
                case "home-run":
                    // Circuit 7's red home run up to the tray, along it to the switch leg, down to the switch.
                    PanelToTray(homeRunLow,homeRunHigh,0,world);
                    world.Add(TrayAbove(SwitchTop)); world.Add(SwitchTop+wallOut*.02f); world.Add(switchPoint);
                    return true;
                case "light-switch": {
                    // Through the switch and back up its leg to the tray: the switched line.
                    world.Add(switchPoint); world.Add(SwitchTop+wallOut*.035f); world.Add(Lane(TrayAbove(SwitchTop),.012f));
                    return true;
                }
                case "cb-neutral": NeutralUp(homeRunLow,homeRunHigh,world); return true;
                case "cbm-neutral": NeutralUp(machineRunLow,machineRunHigh,world); return true;
                case "service-bond": world.Add(neutralBar); world.Add(groundBarPoint); return true;
                case "machine-run": {
                    PanelToTray(machineRunLow,machineRunHigh,.02f,world);
                    var box=Find('M'); if(box!=null) TrayTo(world[world.Count-1],box.Anchor.position,.02f,.08f,world);
                    return true;
                }
                case "m-feed-l": case "m-feed-n": case "m-feed-g": {
                    var box=Find('M'); if(box==null) return false;
                    var role=id.EndsWith("l") ? BoardRole.Line:id.EndsWith("n") ? BoardRole.Neutral:BoardRole.Ground;
                    var top=box.Anchor.TransformPoint(new Vector3(BlockX(role)*.4f,.045f,.095f)); var screw=ScrewPosition(WiringBoard.Screw('M',role));
                    if(role==BoardRole.Line) { world.Add(top); world.Add(screw); } else { world.Add(screw); world.Add(top); }
                    return true;
                }
                case "machines-l": case "machines-n": {
                    // Along the machines' tail to the gland, down the cable to the table.
                    var tail=id=="machines-l" ? BoardPoint.TapLine:BoardPoint.TapNeutral;
                    var box=Find('M'); if(box==null) return false;
                    int r=(int)WiringBoard.RoleOf(tail)-1; var route=box.TailRoute[r];
                    var points=new List<Vector3>();
                    if(shown!=null && shown.End(tail).Seated) points.Add(ScrewPosition(shown.End(tail).Terminal));
                    for(int i=route.Count-1;i>=0;i--) points.Add(box.Anchor.TransformPoint(route[i]));
                    for(int i=machineCable.Count-1;i>=0;i--) points.Add(box.Anchor.TransformPoint(machineCable[i])+wallOut*.006f+runRight*(r==0 ? -.003f:.003f));
                    if(bay!=null && bay.MachineFeed!=null) points.Add(bay.MachineFeed.position+wallOut*.12f);
                    if(id=="machines-n") points.Reverse();
                    world.AddRange(points);
                    return true;
                }
            }
            if(id.StartsWith("BATTEN-") && row.Length>=4) {
                // Out along the tray to the row's feed, up the wall and the truss, along the row to this batten.
                bool line=id.EndsWith("-l"); float lane=line ? .01f:-.01f;
                int index=int.Parse(id.Substring(7,1))-1;
                var tubesOfRow=bay.RowTubes; if(index<0 || index>=tubesOfRow.Length || tubesOfRow[index]==null) return false;
                var root=bay.transform; var batten=tubesOfRow[index].transform.position;
                var points=new List<Vector3>{Lane(TrayAbove(SwitchTop),line ? .012f:-.012f)};
                foreach(var p in row) points.Add(root.TransformPoint(p)+Vector3.forward*lane+Vector3.up*lane*.3f);
                points[points.Count-1]=new Vector3(batten.x,points[points.Count-1].y,points[points.Count-1].z);
                points.Add(batten+Vector3.up*.02f+Vector3.right*lane*4);
                if(!line) points.Reverse();
                world.AddRange(points);
                return true;
            }
            if(id.StartsWith("LUM-")) {
                // Through the light: from its L screw along to the driver and the tube, back to its N screw.
                char light=id[4]; var u=Find(light); if(u==null) return false;
                var driver=u.Anchor.TransformPoint(new Vector3(.19f,.03f,0)); var tube=u.Anchor.TransformPoint(new Vector3(.6f,.058f,0));
                if(id.EndsWith("-l")) { world.Add(ScrewPosition(WiringBoard.Screw(light,BoardRole.Line))); world.Add(driver); world.Add(tube); }
                else { world.Add(tube); world.Add(driver+Vector3.down*.006f); world.Add(ScrewPosition(WiringBoard.Screw(light,BoardRole.Neutral))); }
                return true;
            }
            if(id.StartsWith("run-") && WiringBoard.TryPointOfNode(edge.NodeBId,out var tailPoint)) {
                // From the tray down this light's drop and along its tail.
                var u=Find(WiringBoard.OutletOf(tailPoint)); if(u==null) return false;
                int r=(int)WiringBoard.RoleOf(tailPoint)-1;
                float lane=r==0 ? .012f:r==1 ? -.012f:0;
                var start=r==2 ? TrayAbove(homeRunHigh):TrayAbove(SwitchTop);
                world.Add(Lane(start,lane));
                var exit=u.Anchor.TransformPoint(u.TailRoute[r].Count>0 ? u.TailRoute[r][0]:FactoryTailExit(u,r));
                world.Add(Lane(TrayAbove(exit),lane)); world.Add(exit+Vector3.up*.03f);
                foreach(var p in u.TailRoute[r]) world.Add(u.Anchor.TransformPoint(p));
                foreach(var p in u.CopperRoute[r]) if(shown!=null && !shown.End(tailPoint).Seated) world.Add(u.Anchor.TransformPoint(p));
                return world.Count>=2;
            }
            if(id.StartsWith("landed-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var landed) && WiringBoard.TryPointOfNode(edge.NodeBId,out var onScrew)) {
                var u=Find(WiringBoard.OutletOf(landed)); if(u==null) return false;
                int r=(int)WiringBoard.RoleOf(landed)-1;
                if(u.TailRoute[r].Count>0) world.Add(u.Anchor.TransformPoint(u.TailRoute[r][u.TailRoute[r].Count-1]));
                foreach(var p in u.CopperRoute[r]) world.Add(u.Anchor.TransformPoint(p));
                world.Add(ScrewPosition(onScrew));
                return world.Count>=2;
            }
            if(id.StartsWith("bare-copper-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var a) && WiringBoard.TryPointOfNode(edge.NodeBId,out var b)) {
                world.Add(ScrewPosition(a)); world.Add(ScrewPosition(b));
                return true;
            }
            return false;
        }
    }
}
