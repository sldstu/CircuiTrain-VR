using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5's work wall on the same fixture: distribution panel DP-1, door open, with its main
    /// breaker (where the learner's lock and tag go), the line bus, the branch row (circuit 1 for the
    /// room's lights, slot B for circuit 3 and slot A for circuit 5, a spare), the neutral bar and the
    /// ground bar with the enclosure's bonding screw, and the removable dead-front over it all; the
    /// wireway beside it, where each circuit's three wires pass from their conduit into the panel and
    /// where the clamp closes round one of them; the parts tray of spare breakers (15, 20 and 40 A);
    /// and outlet C in its surface box, the dehumidifier's plug in it. Circuit 5's three wires come
    /// down the wireway from the exhaust fan; circuit 3's come up it from outlet C. Geometry follows the
    /// replayed <see cref="WiringBoard"/>: nothing here decides anything. What runs comes from the
    /// board's own load flow.
    /// </summary>
    public sealed partial class HouseOutletFixture
    {
        // Panel frame (the panel anchor): +X along the wall, +Y out of it, +Z up. The panel's opening is W x H, D deep.
        const float PW=.46f, PH=.66f, PD=.12f, Pan=.006f;
        const float MainZ=.225f, RowZ=.04f, BarZ=-.20f, GutterX=.205f, NippleZ=-.02f;
        const float WaLeft=.25f, WaRight=.37f, WaDepth=.10f, WaHalf=.25f;
        /// <summary>The branch row, left to right: circuit 1 (the room's lights), slot B (circuit 3), slot A (circuit 5), a spare.</summary>
        static float SlotX(char slot) => slot=='B' ? -.035f:.035f;
        const float LightsX=-.105f, SpareX=.105f;
        static float NeutralX(char slot) => slot=='B' ? -.145f:-.105f;
        static float GroundX(char slot) => slot=='B' ? .065f:.105f;
        const float NeutralProbeX=-.065f, GroundProbeX=.185f;
        static readonly Vector3 BondScrewAt=new Vector3(.215f,Pan+.002f,-.262f), CanSpot=new Vector3(-.19f,Pan+.0005f,-.275f), BusLug=new Vector3(0,.024f,.13f);

        bool power;
        PowerRoom plant;
        Transform panelRoot, deadFront, mainHandle, panelBondRoot, panelBondTurn;
        readonly Transform[] slotBreaker=new Transform[2], slotHandle=new Transform[2], slotFiller=new Transform[2];
        readonly TextMesh[] slotRating=new TextMesh[2];
        readonly Transform[] trayBreaker=new Transform[3];
        MeshFilter plugCord;
        Transform plugBody;
        Material panelGreyP, panInside, busCopper, scheduleCard, hexGreen, cordBlack, fillerGrey;
        Transform busTarget, neutralTarget, groundTarget, canTarget;

        public bool IsPower => power;
        /// <summary>A slot's breaker (its body has a collider): for switching its handle, or taking it out of its slot.</summary>
        public Transform SlotTarget(char slot) => slotBreaker[WiringBoard.SlotIndex(slot)];
        public Vector3 SlotPosition(char slot) => panelRoot!=null ? panelRoot.TransformPoint(new Vector3(SlotX(slot),.03f,RowZ)):transform.position;
        /// <summary>Where a branch breaker's handle is, for the arrow.</summary>
        public Vector3 HandlePosition(char slot) => panelRoot!=null ? panelRoot.TransformPoint(new Vector3(SlotX(slot),.064f,RowZ+.012f)):transform.position;
        /// <summary>The spare breaker of this rating on the parts tray.</summary>
        public Transform TrayTarget(int amps) { int i=System.Array.IndexOf(WiringBoard.BreakerSizes,amps); return i<0 ? null:trayBreaker[i]; }
        public Vector3 TrayPosition(int amps) { var t=TrayTarget(amps); return t!=null ? t.position:transform.position; }
        /// <summary>The middle of the open panel, its branch row, its bars, the wireway and the tray.</summary>
        public Vector3 PanelCentre => panelRoot!=null ? panelRoot.position+panelRoot.up*.06f:transform.position;
        public Vector3 BreakerRowCentre => panelRoot!=null ? panelRoot.TransformPoint(new Vector3(0,.04f,.11f)):transform.position;
        public Vector3 BarsCentre => panelRoot!=null ? panelRoot.TransformPoint(new Vector3(.02f,.03f,-.22f)):transform.position;
        public Vector3 WirewayCentre => panelRoot!=null ? panelRoot.TransformPoint(new Vector3((WaLeft+WaRight)*.5f,.05f,0)):transform.position;
        public Vector3 TrayCentre => plant!=null && plant.Tray!=null ? plant.Tray.TransformPoint(new Vector3(0,.08f,.05f)):transform.position;
        /// <summary>The dead-front, wherever it is (on the panel, or leaning on the wall under it).</summary>
        public Transform DeadFront => deadFront;
        public Vector3 FanCentre => plant!=null && plant.FanRotor!=null ? plant.FanRotor.position:transform.position;
        public Vector3 DehumidifierCentre => plant!=null && plant.Dehumidifier!=null ? plant.Dehumidifier.TransformPoint(new Vector3(0,.4f,0)):transform.position;
        /// <summary>A part of the panel by name, for the guide's arrow: "schedule" is the card inside the door.</summary>
        Transform scheduleTarget;
        /// <summary>The panel schedule card inside the door (it has a collider).</summary>
        public Transform ScheduleTarget => scheduleTarget;
        public Vector3 SchedulePosition => panelRoot!=null ? panelRoot.TransformPoint(new Vector3(-PW*.5f-.22f,PD+.10f,.06f)):transform.position;

        // ---------------------------------------------------------------- build
        void CreatePowerMaterials()
        {
            galvanized=Lit("Galvanized box steel",new Color(.70f,.72f,.73f),.55f,.75f);
            panelGreyP=Lit("Panel grey enamel",new Color(.62f,.65f,.66f),.45f,.3f);
            panInside=Lit("Panel mounting pan",new Color(.86f,.86f,.84f),.35f,.2f);
            busCopper=Lit("Panel bus copper",new Color(.84f,.52f,.30f),.6f,.8f);
            scheduleCard=Lit("Panel schedule card",new Color(.97f,.96f,.92f),.25f);
            hexGreen=Lit("Green bonding screw",new Color(.10f,.48f,.18f),.55f,.6f);
            cordBlack=Lit("Appliance cord",new Color(.06f,.06f,.07f),.35f);
            fillerGrey=Lit("Dead-front filler",new Color(.55f,.58f,.60f),.4f,.3f);
            lockRed=Lit("Lockout red",new Color(.80f,.07f,.06f),.5f);
            tagWhite=Lit("Danger tag",new Color(.97f,.96f,.92f),.25f);
        }
        /// <summary>The panel's enclosure, door, pan, main breaker, bus, branch row, bars and dead-front, made once.</summary>
        void EnsurePanel()
        {
            if(panelRoot!=null) return;
            wallOut=house.WorkWall.up; runRight=house.WorkWall.right;
            panelRoot=Group(transform,"Panel DP-1",Vector3.zero,house.Panel);
            var p=panelRoot; const float t=.0015f;
            Box(p,"Mounting pan",new Vector3(0,Pan*.5f,0),new Vector3(PW-.01f,Pan,PH-.01f),panInside);
            Box(p,"Side left",new Vector3(-PW*.5f,PD*.5f,0),new Vector3(t*2,PD,PH),panelGreyP);
            Box(p,"Side right",new Vector3(PW*.5f,PD*.5f,0),new Vector3(t*2,PD,PH),panelGreyP);
            Box(p,"Top",new Vector3(0,PD*.5f,PH*.5f),new Vector3(PW,PD,t*2),panelGreyP);
            Box(p,"Bottom",new Vector3(0,PD*.5f,-PH*.5f),new Vector3(PW,PD,t*2),panelGreyP);
            foreach(float x in new[]{-PW*.5f,PW*.5f}) Box(p,"Front flange",new Vector3(x-Mathf.Sign(x)*.008f,PD-.001f,0),new Vector3(.016f,.002f,PH),panelGreyP);
            // The door, open to the left, the panel schedule on its inside.
            var door=Group(p,"Door hinge",new Vector3(-PW*.5f,PD,0)); door.localRotation=Quaternion.Euler(0,0,112);
            Box(door,"Door",new Vector3(PW*.5f,.006f,0),new Vector3(PW,t*2,PH),panelGreyP);
            Box(door,"Schedule card",new Vector3(PW*.5f,-.001f,.06f),new Vector3(PW*.78f,.001f,.30f),scheduleCard);
            var rows=new[]{"PANEL SCHEDULE · DP-1 · 230 V","MAIN 60 A 2P","CKT  LOAD           BRKR  WIRE","1    ROOM LIGHTS    15 A  2.0 mm²","3    OUTLET C       20 A  3.5 mm²","5    EXHAUST FAN    20 A  3.5 mm²","7    SPARE"};
            for(int i=0;i<rows.Length;i++) Label(door,rows[i],new Vector3(PW*.5f,-.0018f,.19f-i*.04f),i==0 ? .00085f:.00072f,new Color(.1f,.1f,.12f),new Vector3(-90,0,180));
            var schedule=Group(door,"Schedule",new Vector3(PW*.5f,-.002f,.06f)); scheduleTarget=schedule;
            var scheduleHit=schedule.gameObject.AddComponent<BoxCollider>(); scheduleHit.size=new Vector3(PW*.78f,.004f,.30f);
            // The main breaker and its handle, the line bus down the middle.
            var main=Group(p,"Main breaker 60A 2P",new Vector3(0,0,MainZ));
            Box(main,"Breaker body",new Vector3(0,.03f,0),new Vector3(.08f,.045f,.095f),breakerWhite);
            Box(main,"Pole divider",new Vector3(0,.0528f,0),new Vector3(.0012f,.002f,.06f),steel);
            var mainHit=main.gameObject.AddComponent<BoxCollider>(); mainHit.center=new Vector3(0,.03f,0); mainHit.size=new Vector3(.09f,.05f,.10f);
            mainHandle=Group(main,"Main handle pivot",new Vector3(0,.053f,.006f));
            Box(mainHandle,"Handle",new Vector3(0,.012f,0),new Vector3(.034f,.024f,.012f),blackPlastic);
            Box(mainHandle,"Handle tie bar",new Vector3(0,.0245f,0),new Vector3(.038f,.003f,.007f),blackPlastic);
            breakerHandle=mainHandle;
            Label(p,"MAIN 60 A",new Vector3(0,.0528f,MainZ-.034f),.00075f,new Color(.1f,.1f,.1f),FaceText);
            Label(p,"ON",new Vector3(.03f,.0528f,MainZ+.03f),.0006f,new Color(.1f,.45f,.15f),FaceText);
            Label(p,"OFF",new Vector3(.03f,.0528f,MainZ-.012f),.0006f,new Color(.6f,.08f,.06f),FaceText);
            BreakerTarget=main;
            Box(p,"Line bus",new Vector3(0,.016f,.055f),new Vector3(.022f,.008f,.30f),busCopper);
            busTarget=Box(p,"Bus lug",BusLug,new Vector3(.03f,.012f,.022f),busCopper);
            Label(p,"BUS",new Vector3(.03f,.0075f,BusLug.z),.0007f,new Color(.35f,.1f,.06f),FaceText);
            // Circuit 1, the room's lights: always there; and the spare's blank.
            BuildBranch(p,LightsX,"1","LIGHTS","C15",out _);
            Box(p,"Spare blank",new Vector3(SpareX,.028f,RowZ),new Vector3(.036f,.044f,.085f),fillerGrey);
            Label(p,"7 SPARE",new Vector3(SpareX,.0068f,RowZ-.058f),.0006f,new Color(.2f,.2f,.22f),FaceText);
            foreach(var slot in WiringBoard.Slots) {
                int i=WiringBoard.SlotIndex(slot);
                slotBreaker[i]=BuildBranch(p,SlotX(slot),slot=='A' ? "5":"3",slot=='A' ? "FAN":"OUTLET C","C20",out slotHandle[i]);
                slotRating[i]=slotBreaker[i].Find("Rating")?.GetComponent<TextMesh>();
                Box(p,"Bus stab",new Vector3(SlotX(slot),.012f,RowZ+.03f),new Vector3(.012f,.006f,.016f),busCopper);
                Label(p,slot=='A' ? "5":"3",new Vector3(SlotX(slot),.0068f,RowZ-.058f),.0008f,new Color(.2f,.2f,.22f),FaceText);
            }
            // The neutral bar (on insulators) and the ground bar, each with circuit 1's wire already on.
            BuildBar(p,"Neutral bar",-.12f,whiteInsulation,"N",true);
            BuildBar(p,"Ground bar",.12f,greenInsulation,"G",false);
            neutralTarget=Group(p,"Neutral bar spare screw",new Vector3(NeutralProbeX,BarScrewY,BarZ)); Spare(neutralTarget,zinc);
            groundTarget=Group(p,"Ground bar spare screw",new Vector3(GroundProbeX,BarScrewY,BarZ)); Spare(groundTarget,greenScrew);
            // The ground bar's bonding strap down to the enclosure, held by the green bonding screw.
            Box(p,"Bonding strap",new Vector3(.21f,Pan+.0015f,(BarZ+BondScrewAt.z)*.5f),new Vector3(.012f,.002f,BarZ-BondScrewAt.z+.012f),busCopper);
            panelBondRoot=Group(p,"Bonding screw",Vector3.zero); panelBondRoot.localPosition=BondScrewAt; panelBondRoot.localRotation=Quaternion.LookRotation(Vector3.forward,Vector3.up);
            MeshPart(panelBondRoot,"Washer",washerMesh,hexGreen,new Vector3(0,.0004f,0));
            panelBondTurn=Group(panelBondRoot,"Turning screw",new Vector3(0,.0009f+.0035f*ScrewScale,0));
            MeshPart(panelBondTurn,"Slotted head",slottedHead,hexGreen,Vector3.zero); MeshPart(panelBondTurn,"Thread",threadMesh,hexGreen,Vector3.zero);
            var bondHit=panelBondRoot.gameObject.AddComponent<SphereCollider>(); bondHit.radius=.008f;
            Label(p,"BOND",new Vector3(.19f,Pan+.0005f,-.285f),.0006f,new Color(.08f,.42f,.20f),FaceText);
            // A spot of bare enclosure metal, scraped clean for testing.
            canTarget=Box(p,"Bare enclosure metal",CanSpot,new Vector3(.03f,.001f,.02f),Lit("Bare steel",new Color(.80f,.81f,.82f),.6f,.85f));
            Label(p,"BARE METAL",new Vector3(CanSpot.x,Pan+.0008f,CanSpot.z-.018f),.0005f,new Color(.3f,.3f,.32f),FaceText);
            BuildDeadFront(p);
            BuildWireway(p);
            BuildLock();
        }
        const float BarScrewY=.029f;
        void BuildBar(Transform p,string name,float x,Material wire,string mark,bool neutral)
        {
            // Both bars stand on insulators: only the bonding strap joins the ground bar to the enclosure.
            Box(p,name,new Vector3(x,.022f,BarZ),new Vector3(.17f,.012f,.016f),busCopper);
            foreach(float s in new[]{x-.075f,x+.075f}) Box(p,name+" insulator",new Vector3(s,.011f,BarZ),new Vector3(.014f,.012f,.014f),blackPlastic);
            Label(p,mark,new Vector3(x-.1f,.0068f,BarZ),.0012f,neutral ? new Color(.1f,.1f,.1f):new Color(.1f,.45f,.15f),FaceText);
            // Circuit 1's wire on its screw, the room's lights' own, never part of a job.
            float screwX=neutral ? -.185f:.145f;
            var screw=Group(p,name+" circuit 1 screw",new Vector3(screwX,BarScrewY,BarZ)); Spare(screw,neutral ? zinc:greenScrew);
            var w=MeshObject(p,name+" circuit 1 wire",wire);
            CableMesh.Build(w.sharedMesh,new List<Vector3>{new Vector3(screwX,.03f,BarZ-.004f),new Vector3(screwX,.03f,BarZ-.04f),new Vector3(screwX,.04f,PH*.5f-.03f),new Vector3(screwX*.2f+.04f,.04f,PH*.5f+.01f)},WireRadius,.01f,8);
        }
        void Spare(Transform at,Material metal)
        {
            at.localRotation=Quaternion.LookRotation(Vector3.forward,Vector3.up);
            MeshPart(at,"Washer",washerMesh,metal,new Vector3(0,.0004f,0));
            MeshPart(at,"Slotted head",slottedHead,metal,new Vector3(0,.0009f+.0035f*ScrewScale,0));
        }
        /// <summary>One branch breaker on the bus: its body, handle (up for ON), rating and circuit, its load screw at the bottom.</summary>
        Transform BuildBranch(Transform p,float x,string number,string circuit,string rating,out Transform handle)
        {
            var breaker=Group(p,"Circuit "+number+" breaker",new Vector3(x,0,RowZ));
            Box(breaker,"Breaker body",new Vector3(0,.028f,0),new Vector3(.036f,.044f,.085f),breakerWhite);
            handle=Group(breaker,"Handle pivot",new Vector3(0,.05f,.012f));
            Box(handle,"Handle",new Vector3(0,.009f,0),new Vector3(.014f,.018f,.010f),blackPlastic);
            var label=Label(breaker,rating,new Vector3(0,.0505f,.034f),.0008f,new Color(.1f,.1f,.1f),FaceText); label.gameObject.name="Rating";
            Label(breaker,number+" · "+circuit,new Vector3(0,.0505f,-.02f),.00048f,new Color(.55f,.08f,.06f),FaceText);
            var hit=breaker.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,.03f,0); hit.size=new Vector3(.04f,.05f,.09f);
            return breaker;
        }
        /// <summary>The dead-front: a plate over the panel's inside with a window for the handles, held by two screws; a filler blanks an empty slot.</summary>
        void BuildDeadFront(Transform p)
        {
            deadFront=Group(p,"Dead-front",Vector3.zero);
            const float t=.002f, y=PD-.004f, wl=-.13f, wr=.13f, wb=.02f, wt=.27f, w=PW-.012f, h=PH-.012f;
            Box(deadFront,"Plate left",new Vector3((-w*.5f+wl)*.5f,y,0),new Vector3(wl+w*.5f,t,h),panelGreyP);
            Box(deadFront,"Plate right",new Vector3((w*.5f+wr)*.5f,y,0),new Vector3(w*.5f-wr,t,h),panelGreyP);
            Box(deadFront,"Plate top",new Vector3(0,y,(h*.5f+wt)*.5f),new Vector3(wr-wl,t,h*.5f-wt),panelGreyP);
            Box(deadFront,"Plate bottom",new Vector3(0,y,(-h*.5f+wb)*.5f),new Vector3(wr-wl,t,wb+h*.5f),panelGreyP);
            Label(deadFront,"DANGER · 230 V · DO NOT REMOVE WHILE LIVE",new Vector3(0,y+.0012f,-.08f),.00075f,new Color(.6f,.08f,.06f),FaceText);
            foreach(var slot in WiringBoard.Slots) slotFiller[WiringBoard.SlotIndex(slot)]=Box(deadFront,"Filler "+slot,new Vector3(SlotX(slot),y,RowZ),new Vector3(.038f,t*1.2f,.088f),fillerGrey);
            var hit=deadFront.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,y,0); hit.size=new Vector3(w,.008f,h);
            foreach(var s in new[]{0,1}) {
                var screw=Group(deadFront,s==0 ? "Dead-front screw top":"Dead-front screw bottom",new Vector3(-w*.5f+.02f,y+t*.5f+.0006f,(s==0 ? 1:-1)*(h*.5f-.02f)));
                MeshPart(screw,"Slotted head",slottedHead,zinc,Vector3.zero);
                deadFrontScrews[s]=screw;
            }
        }
        readonly Transform[] deadFrontScrews=new Transform[2];
        /// <summary>The wireway right of the panel: a galvanized trough, its cover hinged open, the nipple into the panel.</summary>
        void BuildWireway(Transform p)
        {
            var w=Group(p,"Wireway",Vector3.zero);
            const float t=.0015f, cx=(WaLeft+WaRight)*.5f, width=WaRight-WaLeft;
            Box(w,"Back",new Vector3(cx,t*.5f,0),new Vector3(width,t,WaHalf*2),galvanized);
            Box(w,"Side left",new Vector3(WaLeft,WaDepth*.5f,0),new Vector3(t,WaDepth,WaHalf*2),galvanized);
            Box(w,"Side right",new Vector3(WaRight,WaDepth*.5f,0),new Vector3(t,WaDepth,WaHalf*2),galvanized);
            Box(w,"End top",new Vector3(cx,WaDepth*.5f,WaHalf),new Vector3(width,WaDepth,t),galvanized);
            Box(w,"End bottom",new Vector3(cx,WaDepth*.5f,-WaHalf),new Vector3(width,WaDepth,t),galvanized);
            var cover=Group(w,"Cover hinge",new Vector3(WaRight,WaDepth,0)); cover.localRotation=Quaternion.Euler(0,0,-100);
            Box(cover,"Cover",new Vector3(-width*.5f,.002f,0),new Vector3(width,t,WaHalf*2),galvanized);
            Cylinder(p,"Nipple",new Vector3((PW*.5f+WaLeft)*.5f,.045f,NippleZ),.016f,WaLeft-PW*.5f+.006f,galvanized,new Vector3(0,0,90));
            Label(p,"WIREWAY",new Vector3(cx,.0025f,WaHalf-.03f),.0007f,new Color(.2f,.2f,.22f),FaceText);
        }
        /// <summary>The learner's lock and tag, on the main breaker's handle while it is locked out; and the click target on the lockout station.</summary>
        void BuildLock()
        {
            // On the handle's left end, its tag swung out to the left, clear of the branch row.
            lockout=Group(BreakerTarget,"Lock and tag",new Vector3(-.03f,.066f,-.004f));
            var l=lockout;
            Box(l,"Breaker lockout clamp",new Vector3(0,.004f,0),new Vector3(.034f,.012f,.03f),lockRed);
            var hasp=Group(l,"Padlock",new Vector3(0,.012f,-.03f));
            Box(hasp,"Padlock body",new Vector3(0,0,-.012f),new Vector3(.03f,.014f,.026f),lockRed);
            Cylinder(hasp,"Shackle",new Vector3(0,0,.008f),.009f,.016f,zinc,new Vector3(90,0,0));
            var tag=Group(hasp,"Danger tag",new Vector3(0,.004f,-.03f)); tag.localRotation=Quaternion.Euler(-8,48,0);
            Box(tag,"Tag",new Vector3(0,0,-.04f),new Vector3(.05f,.0012f,.08f),tagWhite);
            Box(tag,"Tag header",new Vector3(0,.0008f,-.011f),new Vector3(.05f,.0006f,.018f),lockRed);
            Label(tag,"DANGER",new Vector3(0,.0013f,-.011f),.0008f,Color.white,FaceText);
            Label(tag,"DO NOT",new Vector3(0,.0010f,-.035f),.00075f,new Color(.1f,.1f,.1f),FaceText);
            Label(tag,"OPERATE",new Vector3(0,.0010f,-.047f),.00075f,new Color(.1f,.1f,.1f),FaceText);
            Label(tag,"Locked by: you",new Vector3(0,.0010f,-.064f),.0006f,new Color(.55f,.08f,.06f),FaceText);
            var lockHit=l.gameObject.AddComponent<BoxCollider>(); lockHit.center=new Vector3(0,.01f,-.04f); lockHit.size=new Vector3(.06f,.03f,.11f);
            lockout.gameObject.SetActive(false);
            if(plant!=null && plant.LockoutStation!=null) {
                // A click target over the lockout station prop (props carry no colliders).
                lockoutTarget=Group(transform,"Lockout station target",Vector3.zero,plant.LockoutStation);
                lockoutTarget.position=plant.LockoutStation.position+Vector3.up*.24f+wallOut*.04f; lockoutTarget.rotation=house.WorkWall.rotation;
                var hit=lockoutTarget.gameObject.AddComponent<BoxCollider>(); hit.size=new Vector3(.6f,.1f,.48f);
            }
        }
        /// <summary>The parts tray: a 15, a 20 and a 40 A breaker standing on the shelf, each with its rating card on the lip.</summary>
        void BuildTray()
        {
            if(plant==null || plant.Tray==null) return;
            var tray=Group(transform,"Parts tray",Vector3.zero,plant.Tray);
            for(int i=0;i<WiringBoard.BreakerSizes.Length;i++) {
                int amps=WiringBoard.BreakerSizes[i]; float x=-.11f+i*.11f;
                var b=Group(tray,"Spare breaker "+amps+" A",new Vector3(x,.08f,0));
                Box(b,"Breaker body",new Vector3(0,0,.0425f),new Vector3(.036f,.044f,.085f),breakerWhite);
                Box(b,"Handle",new Vector3(0,.031f,.06f),new Vector3(.014f,.018f,.010f),blackPlastic);
                Label(b,"C"+amps,new Vector3(0,.0225f,.075f),.0008f,new Color(.1f,.1f,.1f),FaceText);
                var hit=b.gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,0,.0425f); hit.size=new Vector3(.05f,.06f,.10f);
                // The card on the lip, readable from the room.
                Label(tray,amps+" A",new Vector3(x,.165f,.006f),.0018f,amps==WiringBoard.ScheduleAmps ? new Color(.1f,.40f,.16f):new Color(.15f,.15f,.18f),FaceText);
                trayBreaker[i]=b;
            }
        }
        /// <summary>The dehumidifier's cord from its back up to outlet C, and its plug.</summary>
        void BuildPlug()
        {
            if(plant==null || plant.Dehumidifier==null) return;
            plugCord=MeshObject(transform,"Dehumidifier cord",cordBlack);
            plugBody=Group(transform,"Dehumidifier plug",Vector3.zero);
            Box(plugBody,"Plug body",new Vector3(0,.012f,0),new Vector3(.03f,.024f,.036f),cordBlack);
        }
        void BuildPowerWall()
        {
            EnsurePanel(); BuildTray(); BuildPlug();
        }

        // ---------------------------------------------------------------- the panel's two circuits as units
        /// <summary>A circuit's three wires in the panel: red on its slot's breaker, white on the neutral bar, green on the ground bar.</summary>
        Unit BuildPanelUnit(char slot,Transform anchor)
        {
            EnsurePanel();
            var u=new Unit {Outlet=slot,Anchor=panelRoot,Surface=true};
            u.Box=Group(panelRoot,"Circuit "+slot+" (no box)",Vector3.zero);
            u.Device=deadFront; u.Plate=deadFront;
            u.PlateScrew[0]=deadFrontScrews[0]; u.PlateScrew[1]=deadFrontScrews[1]; u.YokeScrew=deadFrontScrews[0];
            for(int r=0;r<3;r++) {
                var role=Roles[r];
                var frame=PanelScrewFrame(slot,role);
                var parent=role==BoardRole.Line ? slotBreaker[WiringBoard.SlotIndex(slot)]:panelRoot;
                var root=Group(parent,"Terminal screw "+WiringBoard.Screw(slot,role),Vector3.zero);
                root.position=panelRoot.TransformPoint(frame.position); root.rotation=panelRoot.rotation*frame.rotation;
                var metal=role==BoardRole.Line ? brass:role==BoardRole.Neutral ? zinc:greenScrew;
                MeshPart(root,"Washer",washerMesh,metal,new Vector3(0,.0004f,0));
                var turn=Group(root,"Turning screw",new Vector3(0,.0009f+.0035f*ScrewScale,0));
                MeshPart(turn,"Slotted head",slottedHead,metal,Vector3.zero);
                MeshPart(turn,"Thread",threadMesh,metal,Vector3.zero);
                u.ScrewRoot[r]=root; u.ScrewTurn[r]=turn;
                var hit=root.gameObject.AddComponent<SphereCollider>(); hit.radius=.008f;
                u.Tail[r]=MeshObject(panelRoot,"Circuit "+slot+" tail "+role,role==BoardRole.Line ? redInsulation:role==BoardRole.Neutral ? whiteInsulation:greenInsulation);
                u.Copper[r]=MeshObject(panelRoot,"Copper "+slot+" "+role,copperMat);
                u.Strays[r]=MeshObject(panelRoot,"Loose strands "+slot+" "+role,copperMat);
            }
            return u;
        }
        /// <summary>A panel screw's working frame (panel space): +Y out of its head, +Z up (every wire comes to it from below).</summary>
        static Pose PanelScrewFrame(char slot,BoardRole role)
        {
            var up=Quaternion.LookRotation(Vector3.forward,Vector3.up);
            switch(role) {
                case BoardRole.Line: return new Pose(new Vector3(SlotX(slot),.044f,RowZ-.032f),up);
                case BoardRole.Neutral: return new Pose(new Vector3(NeutralX(slot),BarScrewY,BarZ),up);
                default: return new Pose(new Vector3(GroundX(slot),BarScrewY,BarZ),up);
            }
        }
        /// <summary>A screw on the panel or the bonding screw, if <paramref name="screw"/> is one.</summary>
        bool PowerScrewFrame(BoardPoint screw,out Pose pose)
        {
            pose=default;
            if(panelRoot==null) return false;
            if(screw==BoardPoint.PanelBond) { pose=new Pose(panelBondRoot.position,panelBondRoot.rotation); return true; }
            char slot=WiringBoard.OutletOf(screw);
            if(!(slot=='A' || slot=='B') || WiringBoard.Lands(screw)) return false;
            var local=PanelScrewFrame(slot,WiringBoard.RoleOf(screw));
            pose=new Pose(panelRoot.TransformPoint(local.position),panelRoot.rotation*local.rotation);
            return true;
        }
        /// <summary>Where a probe meets a panel point that is not a wire end: a screw head, the bus lug, a bar's spare screw, the bare metal.</summary>
        bool PowerTerminal(BoardPoint point,out Vector3 at)
        {
            at=default;
            if(!power || panelRoot==null) return false;
            switch(point) {
                case BoardPoint.Bus: at=busTarget.position+panelRoot.up*.007f; return true;
                case BoardPoint.NeutralBar: at=neutralTarget.position+panelRoot.up*.003f; return true;
                case BoardPoint.GroundBar: at=groundTarget.position+panelRoot.up*.003f; return true;
                case BoardPoint.PanelCan: at=canTarget.position+panelRoot.up*.001f; return true;
            }
            if(WiringBoard.Lands(point)) return false;
            if(!PowerScrewFrame(point,out var pose)) return false;
            at=pose.position+pose.rotation*Vector3.up*.003f; return true;
        }
        Transform PowerTarget(BoardPoint point) => point switch {
            BoardPoint.Bus => busTarget, BoardPoint.NeutralBar => neutralTarget, BoardPoint.GroundBar => groundTarget, BoardPoint.PanelCan => canTarget,
            BoardPoint.PanelBond => panelBondRoot, _ => null };
        static bool PanelUnit(char outlet) => outlet=='A' || outlet=='B';

        // ---------------------------------------------------------------- the wires
        /// <summary>The wireway lane of a circuit's wire (panel space): circuit 5 comes down from the top, circuit 3 up from the bottom.</summary>
        static float Lane(char slot,int r) => (slot=='A' ? .29f:.295f)+r*.02f;
        /// <summary>A circuit's wire from its conduit through the wireway and the nipple into the panel's right gutter (panel space).</summary>
        static List<Vector3> WirewayRun(char slot,int r)
        {
            float x=Lane(slot,r), y=.05f-r*.004f, side=(r-1)*.006f;
            bool fromTop=slot=='A';
            float enter=fromTop ? WaHalf+.06f:-WaHalf-.06f, along=fromTop ? .16f:-.16f, turn=fromTop ? .02f+r*.008f:-.05f-r*.008f;
            return new List<Vector3>{new Vector3(x,y,enter),new Vector3(x,y,along),new Vector3(x,y,turn),new Vector3(WaLeft-.004f,.045f,NippleZ+side),new Vector3(GutterX,.045f,NippleZ+side)};
        }
        /// <summary>A loose wire hangs in the panel's right gutter, below the nipple, its end toward the bars.</summary>
        static Vector3 PanelTailRest(char slot,int r) => new Vector3(.175f-r*.022f,.05f,(slot=='A' ? -.075f:-.13f)-r*.006f);
        static Vector3 PanelRestDirection(int r) => new Vector3(-.35f-r*.05f,.15f,-1f).normalized;
        void ApplyPanelUnit(WiringBoard state,Unit u)
        {
            u.FittedShown=state.DeadFrontOn;
            for(int r=0;r<3;r++) { var screw=WiringBoard.Screw(u.Outlet,Roles[r]); SetScrew(screw,0,state.Tight(screw) ? 0:1); }
            for(int r=0;r<3;r++) BuildPanelTail(state,u,r);
        }
        void BuildPanelTail(WiringBoard state,Unit u,int r)
        {
            var tail=WiringBoard.Tail(u.Outlet,Roles[r]);
            var shape=Shape(state,u,tail,PanelTailRest(u.Outlet,r),PanelRestDirection(r));
            var route=WirewayRun(u.Outlet,r);
            var first=shape.Approach[0];
            if(shape.Landed) {
                // Down the gutter to below its screw, then along under it and up into the hook.
                float below=Mathf.Min(first.z-.025f,NippleZ-.03f);
                route.Add(new Vector3(GutterX,.045f,below));
                route.Add(new Vector3(first.x,.042f,below));
            } else route.Add(Vector3.Lerp(route[route.Count-1],first,.5f)+new Vector3(0,.01f,0));
            route.AddRange(shape.Approach);
            u.Grab[r]=shape.Grab;
            CableMesh.Build(u.Tail[r].sharedMesh,route,WireRadius,BendRadius,10);
            u.TailRoute[r].Clear(); u.TailRoute[r].AddRange(route);
            u.CopperRoute[r].Clear(); u.CopperRoute[r].AddRange(shape.Copper);
            u.Copper[r].GetComponent<MeshRenderer>().sharedMaterial=state.End(tail).Old ? oldCopper:copperMat;
            if(shape.Copper.Count>=2) CableMesh.Build(u.Copper[r].sharedMesh,shape.Copper,CopperRadius,.001f,8); else u.Copper[r].sharedMesh.Clear();
            BuildStrays(u.Strays[r].sharedMesh,shape.Strays);
        }
        /// <summary>Where too much bare copper at a panel screw reaches: the pan (the enclosure's metal) under a breaker, the bar beside a bar screw.</summary>
        Vector3 PowerNeighbour(BoardPoint screw)
        {
            var role=WiringBoard.RoleOf(screw);
            if(role==BoardRole.Line) return panelRoot.TransformPoint(new Vector3(SlotX(WiringBoard.OutletOf(screw))-.012f,Pan+.002f,RowZ-.05f));
            return (role==BoardRole.Neutral ? neutralTarget:groundTarget).position;
        }
        bool SetPowerScrew(BoardPoint point,float degrees,float loose)
        {
            if(point==BoardPoint.PanelBond) {
                if(panelBondRoot==null) return true;
                panelBondRoot.localPosition=BondScrewAt+Vector3.up*(LooseLift*Mathf.Clamp01(loose));
                panelBondTurn.localRotation=Quaternion.Euler(0,degrees,0);
                return true;
            }
            char slot=WiringBoard.OutletOf(point);
            if(!PanelUnit(slot) || WiringBoard.Lands(point)) return false;
            var u=Find(slot); if(u==null) return true;
            int r=(int)WiringBoard.RoleOf(point)-1;
            var frame=PanelScrewFrame(slot,Roles[r]);
            var root=u.ScrewRoot[r];
            root.position=panelRoot.TransformPoint(frame.position+frame.rotation*Vector3.up*(LooseLift*Mathf.Clamp01(loose)));
            u.ScrewTurn[r].localRotation=Quaternion.Euler(0,degrees,0);
            return true;
        }

        // ---------------------------------------------------------------- state
        /// <summary>The breakers, the lock, the dead-front, the plug, and what runs, from the board's own load flow.</summary>
        void ApplyPower(WiringBoard state)
        {
            if(!power || panelRoot==null) return;
            if(mainHandle!=null) mainHandle.localRotation=Quaternion.Euler(state.BreakerState==BreakerState.On ? -38:state.BreakerState==BreakerState.Off ? 38:6,0,0);
            if(lockout!=null) lockout.gameObject.SetActive(state.LockedOut);
            foreach(var slot in WiringBoard.Slots) {
                int i=WiringBoard.SlotIndex(slot), amps=state.SlotRating(slot);
                slotBreaker[i].gameObject.SetActive(amps>0);
                if(slotRating[i]!=null) slotRating[i].text="C"+amps;
                if(slotHandle[i]!=null) slotHandle[i].localRotation=Quaternion.Euler(state.BranchOn(slot) ? -38:38,0,0);
                slotFiller[i].gameObject.SetActive(amps==0);
            }
            // The dead-front on the panel, or leaning on the wall under it.
            var a=Find('A'); bool cut=a!=null && a.Cutaway;
            if(state.DeadFrontOn) { deadFront.localPosition=Vector3.zero; deadFront.localRotation=Quaternion.identity; }
            else { deadFront.localPosition=new Vector3(-.02f,-.035f,-1.12f); deadFront.localRotation=Quaternion.Euler(-7,0,0); }
            deadFront.gameObject.SetActive(!(cut && state.DeadFrontOn));
            ApplyPlug(state.Fitted('C'));
            if(plant==null) return;
            var flow=state.LiveFlow();
            bool Running(string device) => flow.DeviceVolts(device)>=WiringBoard.LitVolts;
            plant.ShowLights(Running(WiringBoard.RoomLights));
            plant.RunFan(Running(WiringBoard.Fan));
            plant.RunDehumidifier(Running(WiringBoard.OutletLoad));
        }
        /// <summary>The plug in outlet C's lower socket while it is fitted; lying on the dehumidifier while the outlet is out of its box.</summary>
        void ApplyPlug(bool fitted)
        {
            if(plugBody==null || plant==null) return;
            var c=Find('C'); if(c==null) return;
            // Fitted: in the lower socket, sticking out of the plate; otherwise on top of the unit, pulled out first.
            var at=fitted ? c.Anchor.TransformPoint(new Vector3(0,BoxD+.0065f,-ModuleH*.5f)):plant.PlugRest.position;
            var facing=fitted ? c.Anchor.rotation:plant.PlugRest.rotation*Quaternion.Euler(-90,0,0);
            plugBody.SetPositionAndRotation(at,facing);
            var back=plant.Dehumidifier.TransformPoint(new Vector3(0,.5f,.15f));
            var tip=plugBody.TransformPoint(new Vector3(0,.024f,0));
            var route=fitted
                ? new List<Vector3>{back,back+Vector3.up*.06f,Vector3.Lerp(back,tip,.5f)+Vector3.down*.12f,tip+plugBody.up*.03f+Vector3.down*.02f,tip}
                : new List<Vector3>{back,back+Vector3.up*.05f,tip+plugBody.up*.03f,tip};
            for(int i=0;i<route.Count;i++) route[i]=transform.InverseTransformPoint(route[i]);
            CableMesh.Build(plugCord.sharedMesh,route,.0032f,.04f,8);
        }

        // ---------------------------------------------------------------- the clamp
        /// <summary>Where the clamp closes round a circuit's red wire: in the open wireway, on its way to the panel.</summary>
        Vector3 PowerClampPosition(BoardPoint point)
        {
            char slot=point==BoardPoint.BL || point==BoardPoint.BLine ? 'B':'A';
            return panelRoot.TransformPoint(new Vector3(Lane(slot,0),.05f,slot=='A' ? .10f:-.10f));
        }

        // ---------------------------------------------------------------- the current
        Vector3 P(Vector3 local) => panelRoot.TransformPoint(local);
        Vector3 RoomPoint(Vector3 local) => plant.transform.TransformPoint(local);
        /// <summary>A circuit's wire from its far end (the fan, outlet C's tail) to its end in the panel, as the current would go into the panel.</summary>
        void FarToPanel(char slot,int r,List<Vector3> world)
        {
            var u=Find(slot); if(u==null) return;
            float lane=(r-1)*.008f;
            if(slot=='A') {
                // From the fan along its cord to its box, back along the conduit to the wireway's top.
                var fan=FanCentre; world.Add(fan+wallOut*.06f+Vector3.up*lane);
                var run=plant.FanRun;
                for(int i=run.Length-1;i>=0;i--) world.Add(RoomPoint(run[i])+Vector3.up*lane+runRight*(i==0 ? lane:0));
            } else {
                // From outlet C's tail end back down into its box, along the conduit to the wireway's bottom.
                var c=Find('C');
                if(c!=null) {
                    var tailRoute=c.TailRoute[r];
                    for(int i=tailRoute.Count-1;i>=0;i--) world.Add(c.Anchor.TransformPoint(tailRoute[i]));
                }
                var run=plant.OutletRun;
                for(int i=run.Length-1;i>=0;i--) world.Add(RoomPoint(run[i])+Vector3.up*lane+runRight*lane);
            }
            foreach(var p in u.TailRoute[r]) world.Add(panelRoot.TransformPoint(p));
            var tail=WiringBoard.Tail(slot,Roles[r]);
            foreach(var p in u.CopperRoute[r]) if(shown!=null && !shown.End(tail).Seated) world.Add(panelRoot.TransformPoint(p));
        }
        bool PowerRoute(CircuitEdge edge,List<Vector3> world)
        {
            world.Clear();
            if(panelRoot==null) return false;
            string id=edge.Id;
            var feeder=P(new Vector3(-.12f,.05f,PH*.5f+.12f));
            var main=P(new Vector3(0,.03f,MainZ)); var busTop=P(new Vector3(0,.02f,.19f)); var busRow=P(new Vector3(0,.02f,RowZ+.03f));
            var nBarEnd=P(new Vector3(-.205f,.03f,BarZ)); var gBarEnd=P(new Vector3(.205f,.03f,BarZ));
            switch(id) {
                case "cb-line": world.Add(feeder); world.Add(P(new Vector3(-.12f,.05f,MainZ+.05f))); world.Add(main); return true;
                case "cb-neutral": world.Add(feeder+runRight*.01f); world.Add(P(new Vector3(-.205f,.05f,MainZ))); world.Add(nBarEnd); return true;
                case "main-out": world.Add(main); world.Add(busTop); world.Add(busRow); return true;
                case "service-bond": world.Add(nBarEnd); world.Add(P(new Vector3(-.205f,.03f,BarZ-.04f))); world.Add(P(new Vector3(.205f,.03f,BarZ-.04f))); world.Add(gBarEnd); return true;
                case "can-bond": world.Add(gBarEnd); world.Add(panelBondRoot.position); world.Add(canTarget.position); return true;
                case "cb1-in": world.Add(busRow); world.Add(P(new Vector3(LightsX,.03f,RowZ))); return true;
                case "cb1-out": case "cb1-n": {
                    // Up circuit 1's conduit to the ceiling and along to the first batten.
                    var batten=plant!=null && plant.RoomTubes.Length>0 && plant.RoomTubes[0]!=null ? plant.RoomTubes[0].transform.position:P(new Vector3(0,0,1));
                    var top=P(new Vector3(.05f,.05f,PH*.5f+.05f)); var ceiling=new Vector3(top.x,batten.y+.06f,top.z);
                    var points=new List<Vector3>{P(new Vector3(LightsX,.045f,RowZ-.03f)),P(new Vector3(.05f,.045f,PH*.5f-.04f)),top,ceiling,new Vector3(batten.x,batten.y+.06f,batten.z),batten};
                    if(id=="cb1-n") { points[0]=P(new Vector3(-.185f,.03f,BarZ)); points.Reverse(); }
                    world.AddRange(points); return true;
                }
                case "cba-in": case "cbb-in": world.Add(busRow); world.Add(P(new Vector3(SlotX(id[2]=='a' ? 'A':'B'),.03f,RowZ+.02f))); return true;
                case "cba-out": case "cbb-out": { char slot=id[2]=='a' ? 'A':'B'; world.Add(P(new Vector3(SlotX(slot),.03f,RowZ))); world.Add(ScrewPosition(WiringBoard.SlotScrew(slot))); return true; }
                case "nbar-A": case "nbar-B": world.Add(nBarEnd); world.Add(ScrewPosition(WiringBoard.Screw(id[5],BoardRole.Neutral))); return true;
                case "gbar-A": case "gbar-B": world.Add(gBarEnd); world.Add(ScrewPosition(WiringBoard.Screw(id[5],BoardRole.Ground))); return true;
                case "plug-l": case "plug-n": {
                    if(plugBody==null || plugCord==null) return false;
                    var screw=ScrewPosition(id=="plug-l" ? BoardPoint.CL:BoardPoint.CN);
                    var points=new List<Vector3>{screw,plugBody.position};
                    var mesh=plugCord.sharedMesh; var dryer=DehumidifierCentre;
                    points.Add(Vector3.Lerp(plugBody.position,dryer,.5f)+Vector3.down*.1f); points.Add(dryer);
                    if(id=="plug-n") points.Reverse();
                    world.AddRange(points); return true;
                }
            }
            if(id.StartsWith("run-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var start)) {
                // A circuit's wire: circuit 5's from its end in the panel to the fan, circuit 3's from the panel to outlet C's tail.
                char slot=WiringBoard.OutletOf(start); if(!PanelUnit(slot)) { if(!WiringBoard.TryPointOfNode(edge.NodeBId,out start)) return false; slot=WiringBoard.OutletOf(start); }
                if(!PanelUnit(slot)) return false;
                int r=(int)WiringBoard.RoleOf(start)-1;
                FarToPanel(slot,r,world);
                // The run's node A is the panel end (line, ground, circuit 3's wires) unless it is the fan (circuit 5's neutral).
                if(WiringBoard.TryPointOfNode(edge.NodeAId,out var a) && PanelUnit(WiringBoard.OutletOf(a))) world.Reverse();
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
            if(id.StartsWith("bare-copper-") && WiringBoard.TryPointOfNode(edge.NodeAId,out var b1) && WiringBoard.TryPointOfNode(edge.NodeBId,out var b2)) {
                world.Add(PowerTerminal(b1,out var p1) ? p1:ScrewPosition(b1)); world.Add(PowerTerminal(b2,out var p2) ? p2:ScrewPosition(b2));
                return true;
            }
            return false;
        }
    }
}
