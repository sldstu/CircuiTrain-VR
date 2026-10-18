using System.Collections.Generic;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>The symbols on a job's wiring plan that the guide points at.</summary>
    public enum PlanMark { OutletA, OutletB, Panel, HomeRun, Wires, Ground, Conduit, JunctionBox, BondDetail,
        /// <summary>Location 4: lights A and B, the row's switch, the machines' motor symbol and circuit 9's home run.</summary>
        LightA, LightB, Switch, Machines, MachineRun,
        /// <summary>Location 5: outlet C, the exhaust fan, the room's lights, the panel schedule and the wire-size table.</summary>
        OutletC, Fan, RoomLights, Schedule, WireTable }

    /// <summary>
    /// The job's wiring plan, taped to the work wall, drawn with the standard Philippine plan symbols
    /// (Philippine Electrical Code Part 1, Appendix A, as read in TESDA EIM and on DPWH school plans):
    /// the duplex convenience outlet (grounding type), the panelboard, the home run with its circuit
    /// number and wire marks, the raceway, the junction box and ground, each in the legend. The sala's
    /// is a floor plan of circuit 3; the lab's is an elevation of the EMT run with its bonding detail;
    /// the bay's is a lighting layout: the lighting fixtures with their switch letter, the switch, the
    /// home runs of circuits 7 and 9, the junction box and the machines' motor symbol.
    /// The guide points from a symbol here to the real part; the learner can look at it any time.
    /// Presentation only: nothing here is recorded.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WiringPlan : MonoBehaviour
    {
        const float Units=2000;
        static readonly Color Paper=new Color(.90f,.91f,.88f), Ink=new Color(.08f,.09f,.12f), Faint=new Color(.38f,.40f,.44f),
            Green=new Color(.05f,.48f,.20f), Glow=new Color(1f,.66f,.05f);
        static Sprite ring, disc, wedge, arrow;
        RectTransform sheet;
        readonly Dictionary<PlanMark,Vector2> marks=new Dictionary<PlanMark,Vector2>();
        Image glow;
        PlanMark? lit;
        Vector2 size;

        public bool IsLab { get; private set; }
        public bool IsFactory { get; private set; }
        public bool IsPlant { get; private set; }
        public Vector3 Centre => transform.position;
        /// <summary>Out of the wall, toward the room.</summary>
        public Vector3 Out => -transform.forward;
        public Vector2 Size => size;
        public PlanMark? Highlighted => lit;
        public bool Has(PlanMark mark) => marks.ContainsKey(mark);
        /// <summary>Where a symbol is on the sheet, in the world (for the guide's arrow).</summary>
        public Vector3 MarkPosition(PlanMark mark) => marks.TryGetValue(mark,out var at) ? Local(at):Centre;
        Vector3 Local(Vector2 at) => sheet.TransformPoint(at-sheet.sizeDelta*.5f);

        /// <summary>The plan's root faces into the room from the wall; its sheet is drawn in front of <paramref name="paperSize"/> metres of backing.</summary>
        public void Draw(bool lab,Vector2 paperSize,bool factory=false,bool plant=false)
        {
            IsLab=lab; IsFactory=factory; IsPlant=plant; size=paperSize;
            var canvasObject=new GameObject("Sheet",typeof(RectTransform));
            sheet=canvasObject.GetComponent<RectTransform>(); sheet.SetParent(transform,false);
            var canvas=canvasObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace;
            sheet.sizeDelta=new Vector2(Units,Units*size.y/size.x); sheet.pivot=new Vector2(.5f,.5f);
            sheet.localPosition=new Vector3(0,0,-.0006f); sheet.localRotation=Quaternion.identity; sheet.localScale=Vector3.one*(size.x/Units);
            Img("Paper",null,Paper,sheet.sizeDelta*.5f,sheet.sizeDelta);
            if(plant) DrawPlant(); else if(factory) DrawBay(); else if(lab) DrawLab(); else DrawSala();
            glow=Img("Glow",RingShape,Glow,Vector2.zero,Vector2.one*150); glow.enabled=false;
        }

        /// <summary>A glow on one symbol (null: none).</summary>
        public void Highlight(PlanMark? mark)
        {
            lit=mark!=null && marks.ContainsKey(mark.Value) ? mark:null;
            if(glow==null) return;
            glow.enabled=lit!=null;
            if(lit!=null) { glow.rectTransform.anchoredPosition=marks[lit.Value]; glow.rectTransform.SetAsLastSibling(); }
        }
        void Update()
        {
            if(glow==null || !glow.enabled) return;
            float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*5f);
            glow.color=new Color(Glow.r,Glow.g,Glow.b,.55f+.45f*pulse);
            glow.rectTransform.localScale=Vector3.one*(1f+.08f*pulse);
        }

        // ---------------------------------------------------------------- the sala: a floor plan of circuit 3
        void DrawSala()
        {
            float h=sheet.sizeDelta.y;
            Write("ELECTRICAL PLAN · POWER LAYOUT",new Vector2(70,h-80),48,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Write("ALING KURYENTA'S HOUSE · SALA",new Vector2(70,h-140),32,Faint);
            Frame(new Vector2(40,40),new Vector2(Units-40,h-40),4,Ink);
            Line(new Vector2(40,210),new Vector2(Units-40,210),4,Ink);
            Write("SHEET E-1   ·   CKT 3: SALA OUTLETS · 16 A, 2P · 230 V",new Vector2(70,125),30,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            // The room: four walls, the door in front, the work wall at the back (top).
            float left=140, right=1160, bottom=330, top=1060;
            Line(new Vector2(left,top),new Vector2(right,top),16,Ink); Line(new Vector2(left,bottom),new Vector2(left,top),16,Ink);
            Line(new Vector2(right,bottom),new Vector2(right,top),16,Ink);
            Line(new Vector2(left,bottom),new Vector2(560,bottom),16,Ink); Line(new Vector2(720,bottom),new Vector2(right,bottom),16,Ink);
            Write("DOOR",new Vector2(640,bottom-42),30,Faint,TextAnchor.MiddleCenter);
            Write("SALA",new Vector2(650,560),64,new Color(.62f,.64f,.66f),TextAnchor.MiddleCenter,FontStyle.Bold);
            // On the work wall: the panelboard, outlet A, outlet B.
            var panel=new Vector2(330,top-30); Panelboard(panel,new Vector2(130,46)); Write("LP",new Vector2(330,top-95),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var a=new Vector2(660,top-44); Outlet(a,28,true); Write("A",new Vector2(660,top-130),38,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var b=new Vector2(980,top-44); Outlet(b,28,true); Write("B",new Vector2(980,top-130),38,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            marks[PlanMark.Panel]=panel; marks[PlanMark.OutletA]=a; marks[PlanMark.OutletB]=b;
            // Outlet A to B in the wall: the branch; A to the panel: the home run, circuit 3, three wires.
            var ab=new Vector2(820,top-190);
            Line(a+new Vector2(20,-22),ab,6,Ink); Line(ab,b+new Vector2(-20,-22),6,Ink);
            var bend=new Vector2(500,top-200); var end=panel+new Vector2(60,-34);
            Line(a+new Vector2(-20,-22),bend,6,Ink); Line(bend,end+new Vector2(18,-12),6,Ink);
            Arrow(end,(end-bend).normalized,44);
            Write("3",new Vector2(492,top-112),38,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var mid=Vector2.Lerp(a+new Vector2(-20,-22),bend,.5f); WireMarks(mid,(bend-a).normalized,3);
            marks[PlanMark.HomeRun]=end; marks[PlanMark.Wires]=mid;
            // The service ground at the panel.
            var ground=new Vector2(210,top-170);
            Line(panel+new Vector2(-65,0),new Vector2(210,panel.y),5,Ink); Line(new Vector2(210,panel.y),ground,5,Ink); Ground(ground,60);
            marks[PlanMark.Ground]=ground+new Vector2(0,-14);
            // The legend.
            Legend(new[]{
                ("Duplex convenience outlet, grounding type",(System.Action<Vector2>)(p=>Outlet(p,24,false))),
                ("Panelboard (LP)",p=>Panelboard(p,new Vector2(110,40))),
                ("Homerun direct to panelboard; the number is the circuit",p=> { Line(p+new Vector2(-55,0),p+new Vector2(30,0),6,Ink); Arrow(p+new Vector2(50,0),Vector2.right,40); }),
                ("Raceway concealed in wall; each mark is one wire: line, neutral, ground",p=> { Line(p+new Vector2(-60,0),p+new Vector2(60,0),6,Ink); WireMarks(p,Vector2.right,3); }),
                ("Ground",p=>Ground(p+new Vector2(0,14),56)),
            },h);
        }

        // ---------------------------------------------------------------- the lab: the work wall, its EMT run and the bonding detail
        void DrawLab()
        {
            float h=sheet.sizeDelta.y;
            Write("ELECTRICAL PLAN · WALL ELEVATION",new Vector2(70,h-80),48,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Write("COMPUTER LABORATORY · TEACHER'S OUTLET",new Vector2(70,h-140),32,Faint);
            Frame(new Vector2(40,40),new Vector2(Units-40,h-40),4,Ink);
            Line(new Vector2(40,210),new Vector2(Units-40,210),4,Ink);
            Write("SHEET E-2   ·   LAB OUTLETS · 16 A, 2P · 230 V · EMT IS THE GROUND PATH",new Vector2(70,125),30,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Line(new Vector2(110,300),new Vector2(1230,300),10,Ink); Write("FLOOR",new Vector2(120,262),28,Faint);
            // The panelboard and its ground bar.
            var panel=new Vector2(240,930); Panelboard(panel,new Vector2(170,120)); Write("LP-CL1",new Vector2(222,840),32,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var ground=new Vector2(140,730);
            Line(panel+new Vector2(-85,-30),new Vector2(140,panel.y-30),5,Ink); Line(new Vector2(140,panel.y-30),ground,5,Ink); Ground(ground,60);
            Write("GROUND BAR",new Vector2(150,655),30,Faint,TextAnchor.MiddleCenter);
            marks[PlanMark.Panel]=panel; marks[PlanMark.Ground]=ground+new Vector2(0,-14);
            // The EMT run: down out of the panel, along the wall, through the junction box to the outlet box.
            float run=600; var j=new Vector2(640,run); var o=new Vector2(1030,run);
            Line(new Vector2(300,panel.y-60),new Vector2(300,run),14,Ink); Line(new Vector2(300,run),j+new Vector2(-40,0),14,Ink);
            Line(j+new Vector2(40,0),o+new Vector2(-34,0),14,Ink);
            Ring(j,40,Ink); Write("J",j,44,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            Outlet(o,30,false);
            Write("EMT 20 mm, ON THE WALL",new Vector2(600,run+75),30,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            Write("TEACHER'S OUTLET",new Vector2(1030,run+85),30,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            marks[PlanMark.Conduit]=new Vector2(460,run); marks[PlanMark.JunctionBox]=j; marks[PlanMark.OutletA]=o;
            // Detail A: inside the outlet box, the green jumper from the outlet's green screw to the box's.
            var d0=new Vector2(700,330); var d1=new Vector2(1180,500);
            Frame(d0,d1,4,Ink);
            Write("DETAIL A · BONDING JUMPER",new Vector2(720,d1.y-28),28,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Frame(new Vector2(730,345),new Vector2(830,445),5,Faint);
            Img("Outlet body",null,new Color(.80f,.80f,.76f),new Vector2(780,388),new Vector2(48,66));
            var screwBox=new Vector2(752,428); var screwOutlet=new Vector2(796,366);
            Img("Box green screw",DiscShape,Green,screwBox,Vector2.one*18); Img("Outlet green screw",DiscShape,Green,screwOutlet,Vector2.one*16);
            Line(screwOutlet,new Vector2(818,398),6,Green); Line(new Vector2(818,398),screwBox,6,Green);
            var note=Write("Green jumper: the outlet's green screw to the box's green screw",new Vector2(850,395),26,Ink,TextAnchor.MiddleLeft);
            note.rectTransform.sizeDelta=new Vector2(d1.x-865,110); note.horizontalOverflow=HorizontalWrapMode.Wrap;
            marks[PlanMark.BondDetail]=new Vector2(785,395);
            // The callout beside the outlet: see Detail A.
            var bubble=o+new Vector2(110,-70);
            Line(o+new Vector2(24,-20),bubble+new Vector2(-17,10),3,Faint); Ring(bubble,22,Faint); Write("A",bubble,26,Faint,TextAnchor.MiddleCenter,FontStyle.Bold);
            Legend(new[]{
                ("Panelboard (LP-CL1)",(System.Action<Vector2>)(p=>Panelboard(p,new Vector2(110,40)))),
                ("Ground (the panel's ground bar)",p=>Ground(p+new Vector2(0,14),56)),
                ("EMT conduit, exposed: also the ground path",p=>Line(p+new Vector2(-60,0),p+new Vector2(60,0),14,Ink)),
                ("Junction box",p=> { Ring(p,32,Ink); Write("J",p,36,Ink,TextAnchor.MiddleCenter,FontStyle.Bold); }),
                ("Duplex convenience outlet, grounding type",p=>Outlet(p,24,false)),
                ("Bonding jumper (green)",p=>Line(p+new Vector2(-60,0),p+new Vector2(60,0),6,Green)),
            },h);
        }

        // ---------------------------------------------------------------- the bay: a lighting layout of circuits 7 and 9
        void DrawBay()
        {
            float h=sheet.sizeDelta.y;
            Write("ELECTRICAL PLAN · LIGHTING LAYOUT",new Vector2(70,h-80),48,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Write("FACTORY MAINTENANCE BAY 2",new Vector2(70,h-140),32,Faint);
            Frame(new Vector2(40,40),new Vector2(Units-40,h-40),4,Ink);
            Line(new Vector2(40,210),new Vector2(Units-40,210),4,Ink);
            Write("SHEET E-3   ·   CKT 7: BAY 2 LIGHTS · 20 A   ·   CKT 9: MACHINES · 30 A   ·   230 V",new Vector2(70,125),30,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            // The bay from above: the work wall at the back (top), the roll-up door on the right.
            float left=140, right=1160, bottom=330, top=1060;
            Line(new Vector2(left,top),new Vector2(right,top),16,Ink); Line(new Vector2(left,bottom),new Vector2(left,top),16,Ink);
            Line(new Vector2(left,bottom),new Vector2(right,bottom),16,Ink);
            Line(new Vector2(right,bottom),new Vector2(right,420),16,Ink); Line(new Vector2(right,620),new Vector2(right,top),16,Ink);
            Write("ROLL-UP DOOR",new Vector2(1090,520),26,Faint,TextAnchor.MiddleRight);
            // On the work wall, left to right as on the real wall: the panelboard, the switch, circuit 9's box, lights A and B.
            var panel=new Vector2(250,top-40); Panelboard(panel,new Vector2(120,44)); Write("LP-2",new Vector2(250,top-100),32,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var sw=new Vector2(430,top-66); Switch(sw);
            var j=new Vector2(600,top-62); Ring(j,30,Ink); Write("J",j,36,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var a=new Vector2(800,top-34); Fixture(a,170); Write("A",a+new Vector2(0,-46),32,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var b=new Vector2(1010,top-34); Fixture(b,170); Write("B",b+new Vector2(0,-46),32,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            // The machine table under the lights, its machines one motor symbol, fed from circuit 9's box.
            Frame(new Vector2(700,top-250),new Vector2(1110,top-130),3,Faint); Write("MACHINE TABLE",new Vector2(1100,top-230),24,Faint,TextAnchor.MiddleRight);
            var motor=new Vector2(770,top-190); Motor(motor,30);
            Line(j+new Vector2(16,-26),motor+new Vector2(-20,22),6,Ink);
            marks[PlanMark.Panel]=panel; marks[PlanMark.Switch]=sw; marks[PlanMark.JunctionBox]=j; marks[PlanMark.LightA]=a; marks[PlanMark.LightB]=b; marks[PlanMark.Machines]=motor;
            // Home runs, drawn the plan's way: a short line from the switch and from the box, its arrow toward the panelboard, its circuit number.
            var tip7=new Vector2(326,top-66);
            Line(sw+new Vector2(-28,0),tip7+new Vector2(14,0),6,Ink); Arrow(tip7,Vector2.left,34); Write("7",new Vector2(372,top-30),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var tip9=new Vector2(540,top-150);
            Line(j+new Vector2(-18,-24),tip9+new Vector2(10,10),6,Ink); Arrow(tip9,new Vector2(-.7f,-.7f),34); Write("9",new Vector2(520,top-110),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            marks[PlanMark.HomeRun]=tip7; marks[PlanMark.MachineRun]=tip9;
            // The switch's lights: down to the hung row across the bay, along it, and up the far side to lights B and A.
            float rowY=640, feed=700;
            var row=new[]{300f,520f,740f,960f};
            foreach(float x in row) { Fixture(new Vector2(x,rowY),160); Write("a",new Vector2(x+92,rowY+20),26,Ink,TextAnchor.MiddleLeft); Line(new Vector2(x,feed),new Vector2(x,rowY+14),4,Ink); }
            Line(new Vector2(sw.x,sw.y-30),new Vector2(sw.x,feed),5,Ink);
            Line(new Vector2(row[0],feed),new Vector2(1125,feed),5,Ink); Line(new Vector2(1125,feed),new Vector2(1125,top-34),5,Ink); Line(new Vector2(1125,top-34),b+new Vector2(85,0),5,Ink);
            Line(a+new Vector2(85,0),b+new Vector2(-85,0),5,Ink);
            foreach(var at in new[]{a,b}) Write("a",at+new Vector2(-12,24),26,Ink,TextAnchor.MiddleLeft);
            Legend(new[]{
                ("Lighting fixture (LED batten); the letter is its switch",(System.Action<Vector2>)(p=> { Fixture(p,120); Write("a",p+new Vector2(68,18),24,Ink,TextAnchor.MiddleLeft); })),
                ("Single-pole switch",p=>Switch(p)),
                ("Panelboard (LP-2)",p=>Panelboard(p,new Vector2(110,40))),
                ("Homerun to panelboard; the number is the circuit",p=> { Line(p+new Vector2(-55,0),p+new Vector2(30,0),6,Ink); Arrow(p+new Vector2(50,0),Vector2.right,40); }),
                ("Junction box",p=> { Ring(p,30,Ink); Write("J",p,34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold); }),
                ("Motor (the machines)",p=>Motor(p,28)),
            },h);
        }

        // ---------------------------------------------------------------- the power room: the floor plan and DP-1's schedule
        void DrawPlant()
        {
            float h=sheet.sizeDelta.y;
            Write("ELECTRICAL PLAN · POWER AND PANEL SCHEDULE",new Vector2(70,h-80),48,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Write("PLANT LOW-VOLTAGE DISTRIBUTION ROOM",new Vector2(70,h-140),32,Faint);
            Frame(new Vector2(40,40),new Vector2(Units-40,h-40),4,Ink);
            Line(new Vector2(40,210),new Vector2(Units-40,210),4,Ink);
            Write("SHEET E-5   ·   DP-1 · 230 V · MAIN 60 A, 2P",new Vector2(70,125),30,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            // The room from above: the work wall at the back (top), the door on the right.
            float left=140, right=1160, bottom=720, top=h-230;
            Line(new Vector2(left,top),new Vector2(right,top),16,Ink); Line(new Vector2(left,bottom),new Vector2(left,top),16,Ink);
            Line(new Vector2(left,bottom),new Vector2(right,bottom),16,Ink);
            Line(new Vector2(right,bottom),new Vector2(right,bottom+70),16,Ink); Line(new Vector2(right,bottom+190),new Vector2(right,top),16,Ink);
            Write("DOOR",new Vector2(1110,bottom+130),24,Faint,TextAnchor.MiddleRight);
            // On the work wall: the panelboard, outlet C, the exhaust fan.
            var panel=new Vector2(320,top-40); Panelboard(panel,new Vector2(120,44)); Write("DP-1",new Vector2(320,top-100),32,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var c=new Vector2(720,top-44); Outlet(c,28,true); Write("C",new Vector2(720,top-130),36,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            var fan=new Vector2(980,top-60); Ring(fan,34,Ink); Write("EF",fan,30,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            marks[PlanMark.Panel]=panel; marks[PlanMark.OutletC]=c; marks[PlanMark.Fan]=fan;
            // Home runs, the plan's way: from each load a short line and an arrow toward the panelboard, with its circuit number.
            var tip3=new Vector2(560,top-120); Line(c+new Vector2(-20,-26),tip3+new Vector2(14,10),6,Ink); Arrow(tip3,new Vector2(-.8f,-.6f),34);
            Write("3",new Vector2(600,top-150),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold); WireMarks(Vector2.Lerp(c+new Vector2(-20,-26),tip3,.5f),new Vector2(-.8f,-.6f),3);
            var tip5=new Vector2(860,top-150); Line(fan+new Vector2(-24,-24),tip5+new Vector2(14,10),6,Ink); Arrow(tip5,new Vector2(-.75f,-.66f),34);
            Write("5",new Vector2(900,top-180),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold); WireMarks(Vector2.Lerp(fan+new Vector2(-24,-24),tip5,.5f),new Vector2(-.75f,-.66f),3);
            // The room's lights on circuit 1.
            var lights=new Vector2(480,bottom+170); Fixture(lights,170); Fixture(new Vector2(840,bottom+170),170);
            Line(lights+new Vector2(85,0),new Vector2(755,bottom+170),5,Ink);
            var tip1=new Vector2(330,bottom+240); Line(lights+new Vector2(-85,0),tip1+new Vector2(10,-10),6,Ink); Arrow(tip1,new Vector2(-.7f,.7f),34);
            Write("1",new Vector2(300,bottom+200),34,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            marks[PlanMark.RoomLights]=lights; marks[PlanMark.HomeRun]=tip3; marks[PlanMark.MachineRun]=tip5;
            // The panel schedule.
            float sx=80, sw=780, st=650, row=72;
            Write("PANEL SCHEDULE · DP-1",new Vector2(sx,st+36),32,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            string[][] cells={new[]{"CKT","LOAD","BREAKER","WIRE"},new[]{"1","Room lights","15 A","2.0 mm²"},new[]{"3","Outlet C","20 A","3.5 mm²"},new[]{"5","Exhaust fan","20 A","3.5 mm²"}};
            float[] cols={sx,sx+110,sx+430,sx+610};
            for(int r=0;r<cells.Length;r++) {
                float y=st-row*(r+.5f);
                for(int k=0;k<4;k++) Write(cells[r][k],new Vector2(cols[k]+18,y),r==0 ? 26:30,r==0 ? Faint:Ink,TextAnchor.MiddleLeft,r==0 || k==2 ? FontStyle.Bold:FontStyle.Normal);
                Line(new Vector2(sx,st-row*(r+1)),new Vector2(sx+sw,st-row*(r+1)),r==0 ? 4:2,r==0 ? Ink:Faint);
            }
            Frame(new Vector2(sx,st-row*cells.Length),new Vector2(sx+sw,st),4,Ink);
            marks[PlanMark.Schedule]=new Vector2(sx+sw*.5f,st-row*2);
            // The breaker protects the wire: each size and its breaker.
            float wx=900, ww=340;
            Write("BREAKER FOR THE WIRE",new Vector2(wx,st+36),28,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            string[] sizes={"2.0 mm² · AWG 14 → 15 A","3.5 mm² · AWG 12 → 20 A","5.5 mm² · AWG 10 → 30 A"};
            for(int r=0;r<sizes.Length;r++) Write(sizes[r],new Vector2(wx+16,st-row*(r+.5f)-20),26,r==1 ? Green:Ink,TextAnchor.MiddleLeft,r==1 ? FontStyle.Bold:FontStyle.Normal);
            Frame(new Vector2(wx,st-row*3.4f),new Vector2(wx+ww,st),3,Ink);
            marks[PlanMark.WireTable]=new Vector2(wx+ww*.5f,st-row*1.5f);
            Legend(new[]{
                ("Panelboard (DP-1)",(System.Action<Vector2>)(p=>Panelboard(p,new Vector2(110,40)))),
                ("Duplex convenience outlet, grounding type",p=>Outlet(p,24,false)),
                ("Exhaust fan",p=> { Ring(p,30,Ink); Write("EF",p,28,Ink,TextAnchor.MiddleCenter,FontStyle.Bold); }),
                ("Lighting fixture (LED batten)",p=>Fixture(p,120)),
                ("Homerun to panelboard; the number is the circuit",p=> { Line(p+new Vector2(-55,0),p+new Vector2(30,0),6,Ink); Arrow(p+new Vector2(50,0),Vector2.right,40); }),
                ("Each mark is one wire: line, neutral, ground",p=> { Line(p+new Vector2(-60,0),p+new Vector2(60,0),6,Ink); WireMarks(p,Vector2.right,3); }),
            },h);
        }

        // ---------------------------------------------------------------- symbols
        /// <summary>A lighting fixture (fluorescent or LED batten): a long rectangle with its tube drawn through it.</summary>
        void Fixture(Vector2 at,float length)
        {
            Frame(at-new Vector2(length*.5f,13),at+new Vector2(length*.5f,13),5,Ink);
            Line(at-new Vector2(length*.5f-14,0),at+new Vector2(length*.5f-14,0),4,Ink);
        }
        /// <summary>The single-pole switch: an S, with the letter of the lights it works.</summary>
        void Switch(Vector2 at)
        {
            Write("S",at,48,Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            Write("a",at+new Vector2(20,-18),26,Ink,TextAnchor.MiddleLeft);
        }
        /// <summary>A motor: a circle with an M.</summary>
        void Motor(Vector2 at,float r)
        {
            Ring(at,r,Ink); Write("M",at,r*1.2f>40 ? 40:(int)(r*1.2f),Ink,TextAnchor.MiddleCenter,FontStyle.Bold);
        }
        /// <summary>The duplex convenience outlet: a circle with two parallel lines through it, on the wall above it when <paramref name="onWall"/>.</summary>
        void Outlet(Vector2 at,float r,bool onWall)
        {
            if(onWall) Line(at+new Vector2(0,r),at+new Vector2(0,r+16),5,Ink);
            Ring(at,r,Ink);
            Line(at+new Vector2(-r*.36f,-r*1.45f),at+new Vector2(-r*.36f,r*1.45f),5,Ink);
            Line(at+new Vector2(r*.36f,-r*1.45f),at+new Vector2(r*.36f,r*1.45f),5,Ink);
        }
        /// <summary>The panelboard: a rectangle half shaded along its diagonal.</summary>
        void Panelboard(Vector2 at,Vector2 box)
        {
            Img("Panel shading",WedgeShape,Ink,at,box);
            Frame(at-box*.5f,at+box*.5f,5,Ink);
        }
        /// <summary>Ground: a stem and three shrinking lines.</summary>
        void Ground(Vector2 at,float width)
        {
            Line(at+new Vector2(-width*.5f,0),at+new Vector2(width*.5f,0),6,Ink);
            Line(at+new Vector2(-width*.32f,-14),at+new Vector2(width*.32f,-14),6,Ink);
            Line(at+new Vector2(-width*.14f,-28),at+new Vector2(width*.14f,-28),6,Ink);
        }
        /// <summary>Short slashes across a run, one per wire.</summary>
        void WireMarks(Vector2 at,Vector2 along,int count)
        {
            var across=new Vector2(-along.y,along.x); var slash=(across+along*.55f).normalized;
            for(int i=0;i<count;i++) { var c=at+along*((i-(count-1)*.5f)*18); Line(c-slash*20,c+slash*20,5,Ink); }
        }
        void Legend((string text,System.Action<Vector2> symbol)[] rows,float h)
        {
            float x0=1290, x1=Units-80, top=h-200, bottom=250;
            Frame(new Vector2(x0,bottom),new Vector2(x1,top),4,Ink);
            Write("LEGEND",new Vector2(x0+30,top-45),36,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            Line(new Vector2(x0,top-85),new Vector2(x1,top-85),3,Ink);
            float step=Mathf.Min(150,(top-120-bottom)/rows.Length);
            for(int i=0;i<rows.Length;i++) {
                float y=top-85-step*(i+.5f);
                rows[i].symbol(new Vector2(x0+95,y));
                var t=Write(rows[i].text,new Vector2(x0+190,y),31,Ink,TextAnchor.MiddleLeft);
                t.rectTransform.sizeDelta=new Vector2(x1-x0-210,step-10); t.horizontalOverflow=HorizontalWrapMode.Wrap;
            }
        }

        // ---------------------------------------------------------------- drawing
        Image Img(string name,Sprite sprite,Color colour,Vector2 at,Vector2 extent,float angle=0)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(sheet,false);
            rect.anchorMin=rect.anchorMax=Vector2.zero; rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=at; rect.sizeDelta=extent; rect.localRotation=Quaternion.Euler(0,0,angle);
            var image=rect.gameObject.AddComponent<Image>(); image.sprite=sprite; image.color=colour; image.raycastTarget=false;
            return image;
        }
        void Line(Vector2 a,Vector2 b,float width,Color colour)
        {
            var d=b-a; Img("Line",null,colour,(a+b)*.5f,new Vector2(d.magnitude+width*.5f,width),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        void Frame(Vector2 min,Vector2 max,float width,Color colour)
        {
            Line(new Vector2(min.x,min.y),new Vector2(max.x,min.y),width,colour); Line(new Vector2(min.x,max.y),new Vector2(max.x,max.y),width,colour);
            Line(new Vector2(min.x,min.y),new Vector2(min.x,max.y),width,colour); Line(new Vector2(max.x,min.y),new Vector2(max.x,max.y),width,colour);
        }
        void Ring(Vector2 at,float r,Color colour) => Img("Ring",RingShape,colour,at,Vector2.one*r*2.1f);
        void Arrow(Vector2 tip,Vector2 direction,float length) =>
            Img("Arrowhead",ArrowShape,Ink,tip-direction*length*.5f,new Vector2(length,length*.8f),Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        Text Write(string value,Vector2 at,int fontSize,Color colour,TextAnchor align=TextAnchor.MiddleLeft,FontStyle style=FontStyle.Normal)
        {
            var text=GameUi.Label(sheet,"Text",value,fontSize,colour,style,align);
            var rect=text.rectTransform; rect.anchorMin=rect.anchorMax=Vector2.zero;
            int column=(int)align%3, row=(int)align/3;
            rect.pivot=new Vector2(column*.5f,1-row*.5f); rect.anchoredPosition=at; rect.sizeDelta=new Vector2(1200,fontSize*2.6f);
            text.horizontalOverflow=HorizontalWrapMode.Overflow; text.verticalOverflow=VerticalWrapMode.Overflow;
            return text;
        }

        // ---------------------------------------------------------------- shapes, drawn once
        static Sprite RingShape => ring ??= Shape("Plan ring",(u,v)=>Mathf.Abs(Mathf.Sqrt(u*u+v*v)-.88f)-.07f);
        static Sprite DiscShape => disc ??= Shape("Plan disc",(u,v)=>Mathf.Sqrt(u*u+v*v)-.95f);
        /// <summary>The lower-right half of a square, for the panelboard's shading.</summary>
        static Sprite WedgeShape => wedge ??= Shape("Plan wedge",(u,v)=>(v-u)*.7071f);
        /// <summary>A filled arrowhead pointing right.</summary>
        static Sprite ArrowShape => arrow ??= Shape("Plan arrowhead",(u,v)=>Mathf.Max((Mathf.Abs(v)-.95f*(1-u)*.5f)*.9f,-u-1));
        /// <summary>A white shape from a signed distance (negative inside), anti-aliased, in a 128 px square.</summary>
        static Sprite Shape(string name,System.Func<float,float,float> distance)
        {
            const int n=128; float aa=3f/n;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false) {name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                float u=(x+.5f)/n*2-1, v=(y+.5f)/n*2-1;
                pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(.5f-distance(u,v)/aa)*255));
            }
            texture.SetPixels32(pixels); texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);
        }
    }
}
