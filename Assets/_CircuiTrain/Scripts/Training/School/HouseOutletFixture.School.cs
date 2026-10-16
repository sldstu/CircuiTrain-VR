using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3's lab wall on the same fixture: the lab panel (door open on its breakers and its
    /// ground bar), an EMT conduit run from the panel through two couplings and a junction box to the
    /// teacher's outlet box, held by two straps, and inside the outlet box its green bonding screw and
    /// the green jumper from the outlet's green screw. The conduit is the ground path; a coupling's
    /// setscrew that does not bite breaks it. Geometry follows the replayed <see cref="WiringBoard"/>:
    /// nothing here decides anything.
    /// </summary>
    public sealed partial class HouseOutletFixture
    {
        const float PipeRadius=.0089f, CouplingRadius=.0118f, CouplingLength=.046f, Standoff=BoxD*.5f, ElbowRadius=.07f;
        const float JunctionW=.104f, JunctionD=BoxD, PanelW=.34f, PanelH=.46f, PanelD=.11f;
        /// <summary>The outlet hangs lower on its wires in the lab, so the box's green screw shows above it.</summary>
        const float LabHangDrop=.06f;
        static readonly Vector3 BondScrewLocal=new Vector3(-.010f,.0028f,.012f);
        bool school;
        SchoolLab lab;
        Material galvanized, emt, greenHex, copperBar, panelGrey, panelInside, labelWhite;
        readonly Transform[] fittingRoot=new Transform[4], fittingTurn=new Transform[4], strapBody=new Transform[2], couplingBody=new Transform[2];
        readonly Vector3[] fittingAxis=new Vector3[4];
        /// <summary>The four lengths of conduit, world space, panel first.</summary>
        readonly List<Vector3>[] sections={new List<Vector3>(),new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
        Vector3 runRight, wallOut, panelKnockout, groundBarCentre, groundBarProbe, box1Centre, box2Centre, box1Probe;
        Transform junction, bondRoot, bondTurn, groundBar, panelDoor;
        MeshFilter jumperCopper, jumperStrays;
        readonly List<Vector3> jumperCopperRoute=new List<Vector3>();
        Vector3 jumperGrab;
        bool pcsShown;

        public bool IsLab => school;
        /// <summary>A point that belongs to the lab's metal, not to an outlet: fittings, the box's green screw, the bar and the boxes.</summary>
        static bool LabPoint(BoardPoint point) => point>=BoardPoint.GroundBar && point!=BoardPoint.BondJumper;
        static int FittingIndex(BoardPoint point) => point switch {
            BoardPoint.Coupling1=>0, BoardPoint.Coupling2=>1, BoardPoint.Strap1=>2, _=>3 };

        // ---------------------------------------------------------------- build
        void CreateSchoolMaterials()
        {
            galvanized=Lit("Galvanized box steel",new Color(.70f,.72f,.73f),.55f,.75f);
            emt=Lit("EMT conduit steel",new Color(.76f,.78f,.79f),.62f,.85f);
            greenHex=Lit("Green bonding screw",new Color(.12f,.50f,.20f),.55f,.6f);
            copperBar=Lit("Ground bar copper",new Color(.84f,.52f,.30f),.6f,.8f);
            panelGrey=Lit("Lab panel enamel",new Color(.62f,.64f,.62f),.5f,.3f);
            panelInside=Lit("Lab panel back plate",new Color(.86f,.86f,.84f),.35f);
            labelWhite=Lit("Panel label",new Color(.95f,.95f,.92f),.2f);
        }
        /// <summary>The lab panel at its anchor: enclosure, open door, breakers on the rail, the neutral bar and the ground bar.</summary>
        void BuildLabPanel(Transform anchor)
        {
            var panel=Group(transform,"Lab panel",Vector3.zero,anchor);
            float t=.0015f;
            // Anchor frame: +X along the wall, +Y out of the wall, +Z up.
            Box(panel,"Back plate",new Vector3(0,t*.5f,0),new Vector3(PanelW,t,PanelH),panelInside);
            Box(panel,"Side left",new Vector3(-PanelW*.5f,PanelD*.5f,0),new Vector3(t*2,PanelD,PanelH),panelGrey);
            Box(panel,"Side right",new Vector3(PanelW*.5f,PanelD*.5f,0),new Vector3(t*2,PanelD,PanelH),panelGrey);
            Box(panel,"Top",new Vector3(0,PanelD*.5f,PanelH*.5f),new Vector3(PanelW,PanelD,t*2),panelGrey);
            Box(panel,"Bottom",new Vector3(0,PanelD*.5f,-PanelH*.5f),new Vector3(PanelW,PanelD,t*2),panelGrey);
            Box(panel,"Dead front lip",new Vector3(0,PanelD-.002f,PanelH*.5f-.012f),new Vector3(PanelW,.004f,.024f),panelGrey);
            // The door stands open to the left, its circuit directory inside.
            panelDoor=Group(panel,"Door hinge",new Vector3(-PanelW*.5f,PanelD,0));
            panelDoor.localRotation=Quaternion.Euler(0,0,105);
            Box(panelDoor,"Door",new Vector3(PanelW*.5f,.006f,0),new Vector3(PanelW,t*2,PanelH),panelGrey);
            Box(panelDoor,"Directory card",new Vector3(PanelW*.5f,-.001f,.06f),new Vector3(PanelW*.6f,.001f,.18f),labelWhite);
            // DIN rail with the main and branch breakers; the lab outlets' breaker is the one to work.
            Box(panel,"DIN rail",new Vector3(0,.012f,.07f),new Vector3(PanelW-.05f,.008f,.035f),zinc);
            float x=-.115f;
            foreach(var (name,width,lab) in new[]{("MAIN 30A 2P",.036f,false),("LIGHTS",.018f,false),("AIRCON",.036f,false),("LAB OUTLETS",.036f,true)}) {
                if(lab) { x+=.006f; BuildLabBreaker(panel,new Vector3(x+width*.5f,.016f,.07f)); x+=width; continue; }
                var body=Box(panel,"Breaker "+name,new Vector3(x+width*.5f,.036f,.07f),new Vector3(width,.040f,.080f),breakerWhite);
                Box(body,"Handle",new Vector3(0,.55f,.12f),new Vector3(.75f,.4f,.13f),blackPlastic);
                x+=width+.002f;
            }
            // Neutral bar above, ground bar at the bottom by the knockout: a copper bar with screws, bonded to the can.
            var neutralBar=Box(panel,"Neutral bar",new Vector3(-.03f,.018f,.17f),new Vector3(.17f,.010f,.012f),copperBar);
            Label(panel,"N",new Vector3(-.13f,.012f,.17f),.0012f,new Color(.1f,.1f,.1f),FaceText);
            groundBar=Box(panel,"Ground bar",new Vector3(-.03f,.018f,-.175f),new Vector3(.17f,.010f,.012f),copperBar);
            Label(panel,"G",new Vector3(-.13f,.012f,-.175f),.0012f,new Color(.1f,.45f,.15f),FaceText);
            Box(panel,"Bonding strap to can",new Vector3(-.13f,.008f,-.175f),new Vector3(.03f,.004f,.010f),copperBar);
            for(int i=0;i<6;i++) {
                foreach(var (bar,z) in new[]{(neutralBar,.17f),(groundBar,-.175f)}) {
                    var screw=Group(panel,"Bar screw",new Vector3(-.10f+i*.028f,.0235f,z));
                    MeshPart(screw,"Slotted head",slottedHead,zinc,Vector3.zero);
                    screw.localRotation=Quaternion.Euler(0,i*37,0);
                }
            }
            groundBarCentre=panel.TransformPoint(new Vector3(-.03f,.024f,-.175f));
            groundBarProbe=panel.TransformPoint(new Vector3(.04f,.027f,-.175f));
            panelKnockout=panel.TransformPoint(new Vector3(.09f,Standoff,-PanelH*.5f));
            Label(panel,"LAB PANEL · LP-CL1",new Vector3(0,.003f,PanelH*.5f+.035f),.0016f,new Color(.15f,.15f,.15f),FaceText);
        }
        /// <summary>The lab outlets' two-pole breaker: the one the learner switches, its handle up for ON.</summary>
        void BuildLabBreaker(Transform panel,Vector3 at)
        {
            var breaker=Group(panel,"Lab outlets breaker",at);
            Box(breaker,"Breaker body",new Vector3(0,.020f,0),new Vector3(.036f,.040f,.082f),breakerWhite);
            Box(breaker,"Pole divider",new Vector3(0,.0405f,0),new Vector3(.0012f,.002f,.05f),steel);
            breakerHandle=Group(breaker,"Tied handle pivot",new Vector3(0,.040f,0));
            Box(breakerHandle,"Handle",new Vector3(0,.012f,0),new Vector3(.030f,.024f,.011f),blackPlastic);
            Box(breakerHandle,"Handle tie bar",new Vector3(0,.0245f,0),new Vector3(.033f,.003f,.006f),blackPlastic);
            Label(breaker,"C16  2P",new Vector3(0,.0408f,-.032f),.0007f,new Color(.1f,.1f,.1f),FaceText);
            Box(breaker,"Circuit tag",new Vector3(0,.0408f,.050f),new Vector3(.05f,.0006f,.012f),breakerWhite);
            Label(breaker,"LAB OUTLETS",new Vector3(0,.0415f,.050f),.00062f,new Color(.55f,.08f,.06f),FaceText);
            Label(breaker,"ON",new Vector3(.024f,.0408f,.030f),.0006f,new Color(.1f,.45f,.15f),FaceText);
            Label(breaker,"OFF",new Vector3(.024f,.0408f,-.022f),.0006f,new Color(.6f,.08f,.06f),FaceText);
            BreakerTarget=breaker;
            var hit=breaker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.04f,0); hit.size=new Vector3(.05f,.04f,.095f);
        }

        /// <summary>
        /// The EMT run along the work wall: down out of the panel's knockout, a bend, then across past
        /// coupling 1 and strap 1 to the junction box, on past coupling 2 and strap 2 into the outlet box.
        /// </summary>
        void BuildConduitRun()
        {
            var a=Find('A'); var box1=lab.JunctionBox;
            wallOut=house.WorkWall.up; runRight=house.WorkWall.right;
            var runY=a.Anchor.position.y;
            Vector3 OnRun(Vector3 wallPoint) { var p=wallPoint+wallOut*Standoff; p.y=runY; return p; }
            var box2Left=OnRun(a.Anchor.position)-runRight*(BoxW*.5f+.004f);
            var junctionCentre=OnRun(box1.position);
            var box1Left=junctionCentre-runRight*(JunctionW*.5f+.004f); var box1Right=junctionCentre+runRight*(JunctionW*.5f+.004f);
            var down=panelKnockout; var corner=new Vector3(down.x,runY,down.z);
            var c1=corner+runRight*.34f; var c2=box1Right+runRight*.24f;
            float half=CouplingLength*.5f;
            sections[0].Clear(); sections[0].AddRange(new[]{down,corner,c1-runRight*half});
            sections[1].Clear(); sections[1].AddRange(new[]{c1+runRight*half,box1Left});
            sections[2].Clear(); sections[2].AddRange(new[]{box1Right,c2-runRight*half});
            sections[3].Clear(); sections[3].AddRange(new[]{c2+runRight*half,box2Left});
            // The run is built in world space: its own frame is the world's.
            var run=new GameObject("EMT conduit run").transform; run.SetParent(transform,true);
            run.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            for(int i=0;i<4;i++) {
                var pipe=MeshObject(run,"Conduit "+(i+1),emt);
                pipe.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                // Each length runs into its fitting, so the joints show.
                var route=new List<Vector3>(sections[i]);
                if(i==0) route[0]-=Vector3.up*.01f;
                CableMesh.Build(pipe.sharedMesh,route,PipeRadius,ElbowRadius,14);
            }
            // Couplings with their setscrews facing the room, slightly up, where a screwdriver reaches them.
            var setscrewAxis=(wallOut*.8f+Vector3.up*.6f).normalized;
            foreach(var (index,centre) in new[]{(0,c1),(1,c2)}) {
                var body=Group(run,"Coupling "+(index+1),centre);
                body.rotation=Quaternion.LookRotation(runRight,Vector3.up);
                Cylinder(body,"Coupling sleeve",Vector3.zero,CouplingRadius,CouplingLength,galvanized,new Vector3(90,0,0));
                Cylinder(body,"Coupling stop ring",Vector3.zero,CouplingRadius+.0006f,.003f,steel,new Vector3(90,0,0));
                couplingBody[index]=body;
                var root=Group(run,"Coupling "+(index+1)+" setscrew",centre+setscrewAxis*CouplingRadius+runRight*.012f);
                root.rotation=Quaternion.LookRotation(runRight,setscrewAxis);
                FittingScrew(index,root,setscrewAxis,zinc);
            }
            // One-hole straps on standoff blocks: a saddle over the pipe, a foot above it screwed to the wall.
            foreach(var (index,x) in new[]{(0,c1+runRight*.15f),(1,c2+runRight*.15f)}) {
                var strap=Group(run,"Strap "+(index+1),x);
                strap.rotation=Quaternion.LookRotation(runRight,wallOut);
                // Strap frame: +Z along the run, +Y out of the wall, +X down the wall.
                Box(strap,"Standoff block",new Vector3(0,-Standoff+.006f,0),new Vector3(.03f,.012f,.03f),galvanized);
                Box(strap,"Saddle front",new Vector3(0,PipeRadius+.0008f,0),new Vector3(PipeRadius*2,.0016f,.016f),galvanized);
                Box(strap,"Saddle top leg",new Vector3(-PipeRadius-.0008f,(-Standoff+PipeRadius)*.5f+.0004f,0),new Vector3(.0016f,Standoff+PipeRadius,.016f),galvanized);
                Box(strap,"Saddle bottom leg",new Vector3(PipeRadius+.0008f,(-Standoff+PipeRadius)*.5f+.0004f,0),new Vector3(.0016f,Standoff+PipeRadius,.016f),galvanized);
                Box(strap,"Foot",new Vector3(-PipeRadius-.014f,-Standoff+.0008f,0),new Vector3(.026f,.0016f,.018f),galvanized);
                strapBody[index]=strap;
                var screwAt=strap.TransformPoint(new Vector3(-PipeRadius-.018f,-Standoff+.0016f,0));
                var root=Group(run,"Strap "+(index+1)+" screw",screwAt);
                root.rotation=Quaternion.LookRotation(Vector3.up,wallOut);
                FittingScrew(2+index,root,wallOut,zinc);
            }
            // The junction box: a 4-inch square box with a blank cover, the run in one side and out the other.
            junction=Group(run,"Junction box",box1.position);
            junction.rotation=box1.rotation;
            float w=.0015f;
            Box(junction,"Box back",new Vector3(0,w*.5f,0),new Vector3(JunctionW,w,JunctionW),galvanized);
            foreach(var (name,pos,size) in new[]{("Box side L",new Vector3(-JunctionW*.5f,JunctionD*.5f,0),new Vector3(w,JunctionD,JunctionW)),
                ("Box side R",new Vector3(JunctionW*.5f,JunctionD*.5f,0),new Vector3(w,JunctionD,JunctionW)),
                ("Box top",new Vector3(0,JunctionD*.5f,JunctionW*.5f),new Vector3(JunctionW,JunctionD,w)),
                ("Box bottom",new Vector3(0,JunctionD*.5f,-JunctionW*.5f),new Vector3(JunctionW,JunctionD,w))}) Box(junction,name,pos,size,galvanized);
            Box(junction,"Blank cover",new Vector3(0,JunctionD+.0008f,0),new Vector3(JunctionW+.004f,.0016f,JunctionW+.004f),galvanized);
            foreach(var at in new[]{new Vector2(-.038f,.038f),new Vector2(.038f,-.038f)}) {
                var screw=Group(junction,"Cover screw",new Vector3(at.x,JunctionD+.0016f,at.y));
                MeshPart(screw,"Slotted head",slottedHead,zinc,Vector3.zero);
            }
            box1Centre=junction.TransformPoint(new Vector3(0,JunctionD*.5f,0));
            box1Probe=junction.TransformPoint(new Vector3(.026f,JunctionD+.0018f,.026f));
            // Connectors where the run enters each box, with their locknuts.
            foreach(var (name,at,dir) in new[]{("Junction connector in",box1Left,runRight),("Junction connector out",box1Right,-runRight),("Outlet box connector",box2Left,runRight)}) {
                var c=Group(run,name,at-dir*.008f); c.rotation=Quaternion.LookRotation(dir,Vector3.up);
                Cylinder(c,"Connector body",Vector3.zero,PipeRadius+.0022f,.022f,galvanized,new Vector3(90,0,0));
                Cylinder(c,"Locknut",new Vector3(0,0,.011f),PipeRadius+.0042f,.004f,steel,new Vector3(90,0,0));
            }
            var panelConnector=Group(run,"Panel connector",panelKnockout-Vector3.up*.010f); panelConnector.rotation=Quaternion.LookRotation(Vector3.up,wallOut);
            Cylinder(panelConnector,"Connector body",Vector3.zero,PipeRadius+.0022f,.022f,galvanized,new Vector3(90,0,0));
            Cylinder(panelConnector,"Locknut",new Vector3(0,0,.010f),PipeRadius+.0042f,.004f,steel,new Vector3(90,0,0));
            box2Centre=a.Anchor.TransformPoint(new Vector3(0,BoxD*.5f,0));
        }
        /// <summary>A fitting's screw: a slotted head that turns (and backs out when loose) about its own axis.</summary>
        void FittingScrew(int index,Transform root,Vector3 axis,Material metal)
        {
            // The turning part spins about the root's local Y, the screw's own axis.
            var align=Group(root,"Screw axis",Vector3.zero);
            align.rotation=Quaternion.FromToRotation(Vector3.up,axis)*Quaternion.identity;
            var turn=Group(align,"Turning screw",Vector3.zero);
            MeshPart(turn,"Slotted head",slottedHead,metal,new Vector3(0,.0035f*ScrewScale,0));
            MeshPart(turn,"Thread",threadMesh,metal,new Vector3(0,.0035f*ScrewScale,0));
            var hit=align.gameObject.AddComponent<SphereCollider>(); hit.radius=.008f;
            fittingRoot[index]=align; fittingTurn[index]=turn; fittingAxis[index]=axis;
        }
        /// <summary>Inside the outlet box: the green bonding screw in its back and the jumper's own meshes.</summary>
        void BuildSchoolUnit(Unit u)
        {
            bondRoot=Group(u.Anchor,"Box green bonding screw",BondScrewLocal);
            bondRoot.localRotation=Quaternion.LookRotation(Vector3.forward,Vector3.up);
            MeshPart(bondRoot,"Washer",washerMesh,greenHex,new Vector3(0,.0004f,0));
            bondTurn=Group(bondRoot,"Turning screw",new Vector3(0,.0009f+.0035f*ScrewScale,0));
            MeshPart(bondTurn,"Slotted head",slottedHead,greenHex,Vector3.zero);
            MeshPart(bondTurn,"Thread",threadMesh,greenHex,Vector3.zero);
            var hit=bondRoot.gameObject.AddComponent<SphereCollider>(); hit.radius=.008f;
            jumperCopper=MeshObject(u.Anchor,"Jumper box end copper",copperMat);
            jumperStrays=MeshObject(u.Anchor,"Jumper box end strands",copperMat);
        }

        // ---------------------------------------------------------------- state
        void ApplySchool(WiringBoard state)
        {
            if(!school) return;
            foreach(var fitting in WiringBoard.FittingsOf(BoardLayout.SchoolBond)) SetScrew(fitting,0,state.Tight(fitting) ? 0:1);
            SetScrew(BoardPoint.BondScrew,0,state.Tight(BoardPoint.BondScrew) ? 0:1);
            // A loose strap leans off its standoff; a loose coupling sits a hair off true.
            for(int i=0;i<2;i++) {
                bool strapTight=state.Tight(i==0 ? BoardPoint.Strap1:BoardPoint.Strap2);
                if(strapBody[i]!=null) strapBody[i].rotation=Quaternion.LookRotation(runRight,wallOut)*Quaternion.Euler(0,0,strapTight ? 0:9);
            }
        }
        /// <summary>Every PC in the lab is on this breaker: dark while it is off, booting when it comes back.</summary>
        void ApplyLabPower(WiringBoard state)
        {
            if(!school || lab==null || lab.Computers==null) return;
            lab.Computers.SetPowered(state.BreakerState==BreakerState.On,!pcsShown); pcsShown=true;
        }
        /// <summary>The PCs show their real state again (after a demonstration that powered them).</summary>
        public void ResetComputers() => pcsShown=false;

        // ---------------------------------------------------------------- the green jumper
        /// <summary>Where the jumper's box end lies when it is not on a screw: at the bottom of the box mouth, pointing up.</summary>
        static Vector3 JumperRest(Unit u) => new Vector3(-.014f,BoxD-.006f,-BoxH*.5f+.020f);
        static readonly Vector3 JumperDirection=new Vector3(.25f,.25f,1f).normalized;
        /// <summary>
        /// The green jumper as one wire: from its box end (on the box's green screw, on a wrong screw,
        /// or lying in the box) up and out to its outlet end on the outlet's green screw.
        /// </summary>
        void BuildJumper(WiringBoard state,Unit u)
        {
            var outlet=Shape(state,u,BoardPoint.AGround,TailRest(u,2),RestDirection(2));
            var box=Shape(state,u,BoardPoint.BondJumper,JumperRest(u),JumperDirection);
            var route=new List<Vector3>();
            for(int i=box.Approach.Count-1;i>=0;i--) route.Add(box.Approach[i]);
            route.Add(Vector3.Lerp(box.Approach[0],outlet.Approach[0],.5f)+new Vector3(0,.016f,-.008f));
            route.AddRange(outlet.Approach);
            CableMesh.Build(u.Tail[2].sharedMesh,route,WireRadius,BendRadius,10);
            u.TailRoute[2].Clear(); u.TailRoute[2].AddRange(route);
            u.CopperRoute[2].Clear(); u.CopperRoute[2].AddRange(outlet.Copper);
            jumperCopperRoute.Clear(); jumperCopperRoute.AddRange(box.Copper);
            u.Grab[2]=outlet.Grab; jumperGrab=box.Grab;
            var oldOutlet=state.End(BoardPoint.AGround).Old; var oldBox=state.End(BoardPoint.BondJumper).Old;
            u.Copper[2].GetComponent<MeshRenderer>().sharedMaterial=oldOutlet ? oldCopper:copperMat;
            jumperCopper.GetComponent<MeshRenderer>().sharedMaterial=oldBox ? oldCopper:copperMat;
            if(outlet.Copper.Count>=2) CableMesh.Build(u.Copper[2].sharedMesh,outlet.Copper,CopperRadius,.001f,8); else u.Copper[2].sharedMesh.Clear();
            if(box.Copper.Count>=2) CableMesh.Build(jumperCopper.sharedMesh,box.Copper,CopperRadius,.001f,8); else jumperCopper.sharedMesh.Clear();
            BuildStrays(u.Strays[2].sharedMesh,outlet.Strays);
            BuildStrays(jumperStrays.sharedMesh,box.Strays);
        }

        // ---------------------------------------------------------------- positions
        /// <summary>The working frame of the box's green screw: like the outlet's own green screw, facing the room.</summary>
        Pose BondScrewFrame(Unit u) => new Pose(u.Anchor.TransformPoint(BondScrewLocal),u.Anchor.rotation*Quaternion.LookRotation(Vector3.forward,Vector3.up));
        Vector3 LabTerminal(BoardPoint point)
        {
            switch(point) {
                case BoardPoint.GroundBar: return groundBarProbe;
                case BoardPoint.Box1: return box1Probe;
                case BoardPoint.Box2: { var u=Find('A'); return u.Anchor.TransformPoint(new Vector3(.012f,BoxD*.62f,BoxH*.5f+.0012f)); }
                case BoardPoint.BondScrew: { var frame=BondScrewFrame(Find('A')); return frame.position+frame.rotation*Vector3.up*.003f; }
                default: { int i=FittingIndex(point); return fittingRoot[i]!=null ? fittingRoot[i].position+fittingAxis[i]*.0035f:transform.position; }
            }
        }
        Quaternion LabWorkFrame(BoardPoint point)
        {
            if(point==BoardPoint.BondScrew) return BondScrewFrame(Find('A')).rotation;
            if(WiringBoard.IsFitting(point)) {
                // +Y out of the screw head, +Z along the run.
                int i=FittingIndex(point);
                return Quaternion.LookRotation(Vector3.ProjectOnPlane(runRight,fittingAxis[i]).normalized,fittingAxis[i]);
            }
            return Quaternion.LookRotation(Vector3.up,wallOut);
        }
        Vector3 LabProbeApproach(BoardPoint point) => point==BoardPoint.Box2 ? Vector3.up:point==BoardPoint.BondScrew ? Find('A').Anchor.up
            : WiringBoard.IsFitting(point) ? fittingAxis[FittingIndex(point)]:wallOut;
        Transform LabTarget(BoardPoint point) => point switch {
            BoardPoint.GroundBar => groundBar, BoardPoint.Box1 => junction, BoardPoint.Box2 => Find('A').Box,
            BoardPoint.BondScrew => bondRoot, _ => fittingRoot[FittingIndex(point)] };
        void SetLabScrew(BoardPoint point,float degrees,float loose)
        {
            if(point==BoardPoint.BondScrew) {
                if(bondRoot==null) return;
                bondRoot.localPosition=BondScrewLocal+Vector3.up*(LooseLift*Mathf.Clamp01(loose));
                bondTurn.localRotation=Quaternion.Euler(0,degrees,0);
                return;
            }
            if(!WiringBoard.IsFitting(point)) return;
            int i=FittingIndex(point);
            if(fittingTurn[i]==null) return;
            // A coupling's setscrew backs out only a little: it can look tight and not bite.
            float lift=WiringBoard.IsCoupling(point) ? .0012f:LooseLift;
            fittingTurn[i].localPosition=Vector3.up*(lift*Mathf.Clamp01(loose));
            fittingTurn[i].localRotation=Quaternion.Euler(0,degrees,0);
        }
        /// <summary>A screw on the work wall seen from the room: the box's green screw, a fitting's screw.</summary>
        public Vector3 LabPartCentre(BoardPoint point) => point==BoardPoint.Box1 ? box1Centre:point==BoardPoint.Box2 ? box2Centre:LabTerminal(point);
        /// <summary>The middle of one length of conduit (0 nearest the panel).</summary>
        public Vector3 ConduitMiddle(int index) => Along(sections[index],.5f);
        public Vector3 GroundBarCentre => groundBarCentre;
        public Vector3 JunctionCentre => box1Centre;
        public Vector3 OutletBoxCentre => box2Centre;
        public Vector3 WallOut => wallOut;
        public Vector3 RunRight => runRight;
        static Vector3 Along(List<Vector3> line,float fraction)
        {
            float total=0; for(int i=1;i<line.Count;i++) total+=Vector3.Distance(line[i-1],line[i]);
            float want=total*fraction;
            for(int i=1;i<line.Count;i++) {
                float d=Vector3.Distance(line[i-1],line[i]);
                if(want<=d) return Vector3.Lerp(line[i-1],line[i],d<=0 ? 0:want/d);
                want-=d;
            }
            return line[line.Count-1];
        }
        /// <summary>The metal's own lane on a length of conduit: along its top and room side, outside the wires it carries.</summary>
        void Lane(List<Vector3> line,float from,float to,List<Vector3> into)
        {
            int start=into.Count; Part(line,from,to,into);
            var lane=Vector3.up*(PipeRadius+.0015f)+runRight*.004f;
            for(int i=start;i<into.Count;i++) into[i]+=lane;
        }
        /// <summary>A length of conduit from <paramref name="from"/> to <paramref name="to"/> (fractions of its length), in order.</summary>
        static void Part(List<Vector3> line,float from,float to,List<Vector3> into)
        {
            float total=0; var at=new List<float>{0};
            for(int i=1;i<line.Count;i++) { total+=Vector3.Distance(line[i-1],line[i]); at.Add(total); }
            bool forward=to>=from; float a=Mathf.Min(from,to)*total, b=Mathf.Max(from,to)*total;
            var part=new List<Vector3>{Along(line,a/Mathf.Max(total,1e-5f))};
            for(int i=1;i<line.Count-1;i++) if(at[i]>a && at[i]<b) part.Add(line[i]);
            part.Add(Along(line,b/Mathf.Max(total,1e-5f)));
            if(!forward) part.Reverse();
            into.AddRange(part);
        }

        // ---------------------------------------------------------------- the current through the metal
        /// <summary>
        /// The lab's own wires as world points from node A to node B: the panel bonding with all of
        /// conduit 1, each coupling as the short joint it is, each connector with the whole length of
        /// conduit it ends, the box's green screw, the green jumper, and a nicked line wire touching the
        /// box. Current in the metal runs along the pipe's top, clear of the wires inside it.
        /// </summary>
        bool LabRoute(CircuitEdge edge,List<Vector3> world)
        {
            switch(edge.Id) {
                case "panel-connector": world.Add(groundBarCentre); world.Add(panelKnockout+Vector3.up*.012f); Lane(sections[0],0,1,world); return true;
                case "coupling-1": Lane(sections[0],.98f,1,world); Lane(sections[1],0,.02f,world); return true;
                case "connector-1": Lane(sections[1],0,1,world); world.Add(box1Centre); return true;
                case "connector-2": world.Add(box1Centre); Lane(sections[2],0,1,world); return true;
                case "coupling-2": Lane(sections[2],.98f,1,world); Lane(sections[3],0,.02f,world); return true;
                case "connector-3": Lane(sections[3],0,1,world); world.Add(box2Centre); return true;
                case "box-screw": world.Add(box2Centre); world.Add(BondScrewFrame(Find('A')).position); return true;
                case "jumper": {
                    // Along the green wire from its outlet end (on the green screw) back to its box end.
                    var u=Find('A'); var route=u.TailRoute[2];
                    for(int i=route.Count-1;i>=0;i--) world.Add(u.Anchor.TransformPoint(route[i]));
                    if(shown!=null && !shown.End(BoardPoint.BondJumper).Seated) foreach(var p in jumperCopperRoute) world.Add(u.Anchor.TransformPoint(p));
                    return world.Count>=2;
                }
                case "landed-BondJumper": {
                    var u=Find('A'); var route=u.TailRoute[2];
                    if(route.Count>0) world.Add(u.Anchor.TransformPoint(route[0]));
                    foreach(var p in jumperCopperRoute) world.Add(u.Anchor.TransformPoint(p));
                    if(WiringBoard.TryPointOfNode(edge.NodeBId,out var screw)) world.Add(ScrewPosition(screw));
                    return world.Count>=2;
                }
                // A hand on the box, and through the person to the floor (no fan in the picture).
                case "hand":
                    if(!HandShown || ApplianceShown) return false;
                    world.Add(handTarget); world.Add(hand.TransformPoint(new Vector3(0,0,-.08f))); world.Add(hand.TransformPoint(new Vector3(.02f,-.012f,-.17f)));
                    return true;
                case "feet": {
                    if(!HandShown || ApplianceShown) return false;
                    var wrist=hand.TransformPoint(new Vector3(.02f,-.012f,-.17f)); var elbow=hand.TransformPoint(new Vector3(.02f,-.015f,-.42f));
                    world.Add(wrist); world.Add(elbow); world.Add(new Vector3(elbow.x,house.WorkWall.position.y+.01f,elbow.z));
                    return true;
                }
                case "nick": {
                    // The red wire's insulation scraped on the connector's edge where it enters the box.
                    var u=Find('A'); var start=u.TailRoute[0].Count>0 ? u.Anchor.TransformPoint(u.TailRoute[0][0]):box2Centre;
                    world.Add(start); world.Add(start+runRight*.006f-Vector3.up*.006f); world.Add(box2Centre-runRight*BoxW*.45f);
                    return true;
                }
            }
            return false;
        }
        /// <summary>A tail's run in the lab: from the breaker down the panel, out its knockout and along the conduit into the outlet box.</summary>
        void FromLabPanel(Unit u,int r,List<Vector3> world)
        {
            var side=runRight*(r==0 ? .003f:-.003f)+Vector3.up*(r==0 ? .002f:-.002f);
            world.Add(BreakerPosition); world.Add(BreakerPosition-wallOut*.03f);
            world.Add(panelKnockout+Vector3.up*.03f+side);
            foreach(var section in sections) foreach(var p in section) world.Add(p+side);
        }
    }
}
