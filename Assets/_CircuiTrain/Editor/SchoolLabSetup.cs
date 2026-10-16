using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds Location 3's computer lab in the saved Main: a Filipino public-school lab, 14 m beyond
    /// Aling Kuryenta's house. Two rows of student PCs face the whiteboard; the teacher's table and
    /// unit stand in front of it; the work wall carries the lab panel, junction box and outlet box
    /// that the fixture's EMT run joins at runtime. It only ever replaces its own root ("School
    /// Computer Lab"); everything else in Main is untouched. Main is backed up before the save.
    /// Request file: Temp/circuitrain-lab-setup.request (report in Temp/circuitrain-lab-setup.txt,
    /// preview renders in Docs/Validation/Lab/).
    /// </summary>
    [InitializeOnLoad]
    public static class SchoolLabSetup
    {
        const string Request="Temp/circuitrain-lab-setup.request";
        const string Report="Temp/circuitrain-lab-setup.txt";
        const string RootName="School Computer Lab";
        const string Art="Assets/_CircuiTrain/Art/Environment/SchoolBuilding/";
        const string Props=Art+"Optimized/";
        const string Materials=Art+"Materials/";
        const string HouseMaterials="Assets/_CircuiTrain/Art/Environment/ResidentialHouse/Materials/";
        const string Workshop="Assets/_CircuiTrain/Art/Environment/HubWorkshop/Materials/";
        public static readonly Vector3 Origin=new Vector3(28,0,0);
        // Room interior, in the lab's local frame: x across, z away from the camera, y up.
        const float Left=-4.0f, Right=4.0f, Front=-1.2f, Back=4.6f, Height=3.0f, Wall=.1f, Band=.95f;
        // The work wall: the lab panel, the junction box and the teacher's outlet box on one run.
        const float PanelX=-1.75f, PanelY=1.55f, RunY=1.15f, Box1X=-.95f, Box2X=-.15f;

        static SchoolLabSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Build(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Location 3/Build School Lab")]
        public static void Build()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save the authored Main before building the lab.");
            var scene=room.gameObject.scene;
            // The same chairs every build.
            UnityEngine.Random.InitState(3);
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-lab-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var log=new StringBuilder("SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\n");

            Directory.CreateDirectory(Materials);
            var plaster=Lit("Lab_Plaster",new Color(.93f,.91f,.82f),.10f,Workshop+"Main_PlasterColor.png",Workshop+"Main_PlasterNormal.png",new Vector2(3,1.5f));
            var band=Lit("Lab_WallBand",new Color(.50f,.69f,.56f),.18f,Workshop+"Main_PlasterColor.png",Workshop+"Main_PlasterNormal.png",new Vector2(3,.6f));
            var trim=Lit("Lab_Trim",new Color(.24f,.36f,.28f),.35f,null,null,Vector2.one);
            var ceiling=Lit("Lab_Ceiling",Color.white,.05f,CeilingTexture(Materials+"Lab_CeilingBoards.png"),null,new Vector2((Right-Left)/1.2f,(Back-Front)/1.2f));
            var floor=Lit("Lab_Floor",Color.white,.35f,FloorTexture(Materials+"Lab_FloorTiles.png"),null,new Vector2((Right-Left)/.6f,(Back-Front)/.6f));
            var frame=Lit("Lab_WindowFrame",new Color(.85f,.86f,.84f),.40f,null,null,Vector2.one,.3f);
            var glass=Lit("Lab_JalousieGlass",new Color(.78f,.86f,.90f),.85f,null,null,Vector2.one);
            var grill=Lit("Lab_Grill",new Color(.16f,.17f,.18f),.35f,null,null,Vector2.one,.6f);
            var sky=Unlit("Lab_Daylight",new Color(.93f,.96f,1f));
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Workshop+"Main_Timber.mat") ?? trim;

            var old=GameObject.Find(RootName);
            if(old!=null) UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject(RootName).transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,scene);
            root.position=Origin;

            // ---------------------------------------------------------------- shell
            var shell=Group(root,"Lab shell",Vector3.zero);
            float width=Right-Left, depth=Back-Front, cx=(Left+Right)*.5f, cz=(Front+Back)*.5f;
            Cube(shell,"Floor",new Vector3(cx,-.05f,cz),new Vector3(width,.1f,depth),floor);
            Cube(shell,"Ceiling",new Vector3(cx,Height+.05f,cz),new Vector3(width,.1f,depth),ceiling);
            Cube(shell,"Back wall",new Vector3(cx,Height*.5f,Back+Wall*.5f),new Vector3(width+2*Wall,Height,Wall),plaster);
            Cube(shell,"Front wall",new Vector3(cx,Height*.5f,Front-Wall*.5f),new Vector3(width+2*Wall,Height,Wall),plaster);
            // Jalousie windows on the left wall; a door and a window (with the aircon) on the right.
            float[] leftWindows={.55f,2.85f}; const float windowW=1.2f, sill=1.0f, head=2.15f;
            WallWithOpenings(shell,"Left wall",Left-Wall*.5f,new[]{(leftWindows[0],windowW,sill,head),(leftWindows[1],windowW,sill,head)},plaster);
            const float doorZ=-.25f, doorW=.95f, rightWindowZ=2.85f;
            WallWithOpenings(shell,"Right wall",Right+Wall*.5f,new[]{(doorZ,doorW,0f,2.1f),(rightWindowZ,windowW,sill,head)},plaster);
            // The lower walls are painted a school green, with a dark line on top.
            var bands=Group(shell,"Painted band",Vector3.zero);
            Cube(bands,"Band back",new Vector3(cx,Band*.5f,Back-.003f),new Vector3(width,Band,.006f),band);
            Cube(bands,"Band front",new Vector3(cx,Band*.5f,Front+.003f),new Vector3(width,Band,.006f),band);
            Cube(bands,"Band left",new Vector3(Left+.003f,Band*.5f,cz),new Vector3(.006f,Band,depth),band);
            Cube(bands,"Band right (window)",new Vector3(Right-.003f,Band*.5f,(doorZ+doorW*.5f+Back)*.5f),new Vector3(.006f,Band,Back-(doorZ+doorW*.5f)),band);
            Cube(bands,"Band right (front)",new Vector3(Right-.003f,Band*.5f,(Front+doorZ-doorW*.5f)*.5f),new Vector3(.006f,Band,doorZ-doorW*.5f-Front),band);
            foreach(var (name,pos,size) in new[]{
                ("Band line back",new Vector3(cx,Band,Back-.005f),new Vector3(width,.03f,.01f)),
                ("Band line front",new Vector3(cx,Band,Front+.005f),new Vector3(width,.03f,.01f)),
                ("Band line left",new Vector3(Left+.005f,Band,cz),new Vector3(.01f,.03f,depth)),
                ("Band line right",new Vector3(Right-.005f,Band,(doorZ+doorW*.5f+Back)*.5f),new Vector3(.01f,.03f,Back-(doorZ+doorW*.5f)))})
                Cube(bands,name,pos,size,trim);
            foreach(float z in leftWindows) JalousieWindow(shell,"Jalousie window",new Vector3(Left,0,z),1,windowW,sill,head,frame,glass,grill,sky);
            JalousieWindow(shell,"Jalousie window (right)",new Vector3(Right,0,rightWindowZ),-1,windowW,sill,head,frame,glass,grill,sky);
            Door(shell,new Vector3(Right,0,doorZ),doorW,wood,trim);
            Aircon(shell,new Vector3(Right,2.25f,1.25f));

            // ---------------------------------------------------------------- ceiling lights
            var tube=Emissive("Lab_FluorescentTube",new Color(.96f,.98f,1f),2.2f);
            var housing=Lit("Lab_FixtureHousing",new Color(.94f,.94f,.92f),.45f,null,null,Vector2.one);
            var lights=Group(root,"Lab lights",Vector3.zero);
            foreach(var p in new[]{new Vector3(-1.9f,0,.9f),new Vector3(1.9f,0,.9f),new Vector3(-1.9f,0,3.2f),new Vector3(1.9f,0,3.2f)}) {
                var fixture=Group(lights,"Fluorescent fixture",new Vector3(p.x,Height-.03f,p.z));
                Cube(fixture,"Housing",Vector3.zero,new Vector3(1.24f,.05f,.26f),housing);
                foreach(float side in new[]{-.06f,.06f}) Rod(fixture,"Tube",new Vector3(0,-.04f,side),.026f,1.18f,tube,new Vector3(0,0,90));
                var lamp=new GameObject("Tube light").AddComponent<Light>(); lamp.transform.SetParent(fixture,false);
                lamp.transform.localPosition=new Vector3(0,-.25f,0); lamp.type=LightType.Point; lamp.range=5.5f; lamp.intensity=1.5f;
                lamp.color=new Color(.95f,.97f,1f); lamp.shadows=p.z>2 ? LightShadows.Soft:LightShadows.None; lamp.shadowStrength=.5f;
            }
            foreach(float z in leftWindows) {
                var day=new GameObject("Window daylight").AddComponent<Light>(); day.transform.SetParent(lights,false);
                day.transform.localPosition=new Vector3(Left+.2f,2.0f,z); day.transform.localRotation=Quaternion.Euler(30,90,0);
                day.type=LightType.Spot; day.spotAngle=95; day.range=8; day.intensity=2.4f; day.color=new Color(.86f,.92f,1f); day.shadows=LightShadows.None;
            }
            var fill=new GameObject("Work wall fill").AddComponent<Light>(); fill.transform.SetParent(lights,false);
            fill.transform.localPosition=new Vector3(-.9f,1.9f,2.6f); fill.transform.localRotation=Quaternion.Euler(20,0,0);
            fill.type=LightType.Spot; fill.spotAngle=75; fill.range=5; fill.intensity=1.6f; fill.color=new Color(1f,.97f,.92f); fill.shadows=LightShadows.None;

            // ---------------------------------------------------------------- the work wall
            var wallFrame=Quaternion.LookRotation(Vector3.up,Vector3.back);
            var work=Group(root,"Work wall",new Vector3(0,0,Back)); work.localRotation=wallFrame;
            var panelAnchor=Group(root,"Lab panel anchor",new Vector3(PanelX,PanelY,Back)); panelAnchor.localRotation=wallFrame;
            var box1=Group(root,"Junction box anchor",new Vector3(Box1X,RunY,Back)); box1.localRotation=wallFrame;
            var box2=Group(root,"Teacher's outlet box",new Vector3(Box2X,RunY,Back)); box2.localRotation=wallFrame;
            Whiteboard(root,log);
            WallSigns(root,log);

            // ---------------------------------------------------------------- the PCs
            var screens=new List<Renderer>(); var leds=new List<Renderer>();
            var pcs=Group(root,"Computers",Vector3.zero);
            var mats=new PcMaterials();
            // Two rows of three PCs a side, every student facing the whiteboard (screens toward the room's front).
            foreach(float rowZ in new[]{1.15f,2.45f})
                foreach(float start in new[]{-3.6f,1.0f}) {
                    var table=Group(pcs,"Student table",new Vector3(start+1.3f,0,rowZ+.3f));
                    LabTable(table,2.6f,.6f,.75f,mats);
                    for(int i=0;i<3;i++) {
                        var station=Group(table,"Student PC "+(screens.Count+1),new Vector3(-1.3f+.43f+i*.87f,.75f,.02f));
                        Pc(station,mats,screens,leds,false);
                        var avr=Group(table,"AVR",new Vector3(-1.3f+.43f+i*.87f+.22f,0,.12f)); Avr(avr,mats,leds);
                        Place(table,"lab_monobloc_chair",new Vector3(-1.3f+.43f+i*.87f,0,-.72f),Quaternion.Euler(0,UnityEngine.Random.Range(-8f,8f),0),log);
                    }
                }
            // The teacher's table faces the class; the teacher's unit on it, its tower on the floor by the wall.
            var teacher=Group(pcs,"Teacher's table",new Vector3(1.05f,0,3.55f));
            Place(teacher,"teacher_table",Vector3.zero,Quaternion.Euler(0,180,0),log);
            var teacherStation=Group(teacher,"Teacher's PC",new Vector3(-.15f,.76f,.05f)); teacherStation.localRotation=Quaternion.Euler(0,180,0);
            Pc(teacherStation,mats,screens,leds,true,false);
            var tower=Group(teacher,"Teacher's PC tower",new Vector3(-.78f,0,.42f)); tower.localRotation=Quaternion.Euler(0,180,0);
            Tower(tower,mats,leds);
            var ups=Group(teacher,"UPS",new Vector3(-.78f,0,.05f)); Avr(ups,mats,leds,true);
            Place(teacher,"lab_monobloc_chair",new Vector3(-.1f,0,.62f),Quaternion.Euler(0,180,0),log);
            // Green armchairs for lectures, against the back wall by the rules.
            foreach(float x in new[]{3.0f,3.55f}) Place(root,"student_armchair",new Vector3(x,0,Back-.45f),Quaternion.Euler(0,180,0),log);
            var computers=pcs.gameObject.AddComponent<LabComputers>();
            computers.Configure(screens.ToArray(),leds.ToArray(),mats.ScreenOff,mats.Boot,mats.Desktop,mats.LedOn,mats.LedOff);
            log.AppendLine("Built "+screens.Count+" PCs ("+(screens.Count-1)+" student units and the teacher's).");

            // ---------------------------------------------------------------- people and views
            var cameraPose=Group(root,"Lab camera",new Vector3(.2f,1.65f,.2f));
            cameraPose.localRotation=Quaternion.LookRotation(new Vector3(-.5f,1.05f,Back)-new Vector3(.2f,1.65f,.2f));
            // Ma'am Amparo by the whiteboard, clear of every view of the work wall, facing the room.
            var guide=Group(root,"Ma'am Amparo pose",new Vector3(2.3f,0,3.65f)); guide.localRotation=Quaternion.Euler(0,200,0);
            // The Floater's spot: in the air in the back aisle left of the panel, turned along the wall to
            // the work, so the aisle in front of it stays clear for its shots.
            var boss=Group(root,"The Floater pose",new Vector3(-3.0f,.35f,3.7f)); boss.localRotation=Quaternion.Euler(0,105,0);
            var amparo=Character(root,"Assets/_CircuiTrain/Prefabs/Characters/maam_amparo.prefab","Ma'am Amparo",guide,log);
            var floater=Character(root,"Assets/_CircuiTrain/Prefabs/Bosses/the_floater.prefab","The Floater",boss,log);
            if(floater!=null) floater.SetActive(false);
            var anchors=root.gameObject.AddComponent<ResidentialHouse>();
            anchors.Configure(cameraPose,work,panelAnchor,box2,null,null,guide,boss,amparo,floater);
            root.gameObject.AddComponent<SchoolLab>().Configure(anchors,box1,tower,computers);
            log.AppendLine("Built "+RootName+" at "+Origin+" with "+root.GetComponentsInChildren<Renderer>(true).Length+" renderers.");

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Validation/Lab");
            Capture(cameraPose.position,cameraPose.rotation,55,"Docs/Validation/Lab/lab-overview.png");
            Capture(root.TransformPoint(new Vector3(-.9f,1.45f,2.9f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-.9f,1.2f,Back))-root.TransformPoint(new Vector3(-.9f,1.45f,2.9f))),50,"Docs/Validation/Lab/lab-work-wall.png");
            Capture(root.TransformPoint(new Vector3(3.2f,1.7f,.0f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-1.2f,.8f,2.6f))-root.TransformPoint(new Vector3(3.2f,1.7f,.0f))),58,"Docs/Validation/Lab/lab-rows.png");
            Capture(root.TransformPoint(new Vector3(-2.8f,1.6f,4.0f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(1.2f,.9f,.6f))-root.TransformPoint(new Vector3(-2.8f,1.6f,4.0f))),60,"Docs/Validation/Lab/lab-from-the-wall.png");
            log.AppendLine("Previews: Docs/Validation/Lab/");
            File.WriteAllText(Report,log.ToString());
        }

        // ---------------------------------------------------------------- the PCs
        sealed class PcMaterials
        {
            public readonly Material Case=Lit("Lab_PcCase",new Color(.86f,.85f,.80f),.35f,null,null,Vector2.one);
            public readonly Material Black=Lit("Lab_BlackPlastic",new Color(.05f,.05f,.06f),.45f,null,null,Vector2.one);
            public readonly Material Keys=Lit("Lab_KeyboardGrey",new Color(.14f,.14f,.15f),.3f,null,null,Vector2.one);
            public readonly Material Avr=Lit("Lab_AvrGrey",new Color(.28f,.29f,.30f),.35f,null,null,Vector2.one,.2f);
            public readonly Material Top=Lit("Lab_TableTop",new Color(.80f,.78f,.72f),.35f,null,null,Vector2.one);
            public readonly Material Steel=Lit("Lab_TableSteel",new Color(.20f,.22f,.24f),.4f,null,null,Vector2.one,.6f);
            public readonly Material ScreenOff=Lit("Lab_ScreenOff",new Color(.02f,.02f,.025f),.9f,null,null,Vector2.one);
            public readonly Material Boot=Emissive("Lab_ScreenBoot",Color.white,1f,ScreenTexture(Materials+"Lab_ScreenBoot.png",true));
            public readonly Material Desktop=Emissive("Lab_ScreenDesktop",Color.white,1f,ScreenTexture(Materials+"Lab_ScreenDesktop.png",false));
            public readonly Material LedOn=Emissive("Lab_LedOn",new Color(.2f,1f,.35f),2.5f);
            public readonly Material LedOff=Lit("Lab_LedOff",new Color(.05f,.12f,.06f),.6f,null,null,Vector2.one);
        }
        /// <summary>A long lab table: laminate top, steel legs and a modesty panel at the back.</summary>
        static void LabTable(Transform table,float length,float depth,float height,PcMaterials m)
        {
            Cube(table,"Top",new Vector3(0,height-.015f,0),new Vector3(length,.03f,depth),m.Top);
            foreach(float x in new[]{-length*.5f+.04f,length*.5f-.04f}) foreach(float z in new[]{-depth*.5f+.04f,depth*.5f-.04f})
                Cube(table,"Leg",new Vector3(x,(height-.03f)*.5f,z),new Vector3(.035f,height-.03f,.035f),m.Steel);
            Cube(table,"Modesty panel",new Vector3(0,height-.25f,depth*.5f-.03f),new Vector3(length-.1f,.36f,.015f),m.Steel);
            Cube(table,"Foot rail",new Vector3(0,.12f,depth*.5f-.04f),new Vector3(length-.08f,.03f,.03f),m.Steel);
        }
        /// <summary>
        /// One PC on a table top, facing -Z (the user): a 19-inch LCD on its stand, the tower to its
        /// right (or only the screen, keyboard and mouse when the tower stands elsewhere).
        /// </summary>
        static void Pc(Transform station,PcMaterials m,List<Renderer> screens,List<Renderer> leds,bool teacher,bool withTower=true)
        {
            var monitor=Group(station,"Monitor",new Vector3(0,0,.12f));
            Cube(monitor,"Stand base",new Vector3(0,.006f,0),new Vector3(.22f,.012f,.16f),m.Black);
            Cube(monitor,"Stand neck",new Vector3(0,.07f,.03f),new Vector3(.05f,.13f,.025f),m.Black);
            Cube(monitor,"Bezel",new Vector3(0,.235f,.0f),new Vector3(.46f,.29f,.024f),m.Black);
            Cube(monitor,"Back cover",new Vector3(0,.235f,.025f),new Vector3(.30f,.18f,.03f),m.Black);
            var screen=GameObject.CreatePrimitive(PrimitiveType.Quad); screen.name="Screen";
            UnityEngine.Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.transform.SetParent(monitor,false); screen.transform.localPosition=new Vector3(0,.24f,-.0125f); screen.transform.localScale=new Vector3(.43f,.255f,1);
            var renderer=screen.GetComponent<Renderer>(); renderer.sharedMaterial=m.Desktop; screens.Add(renderer);
            var power=Cube(monitor,"Monitor power light",new Vector3(.205f,.098f,-.0125f),new Vector3(.006f,.004f,.002f),m.LedOn); leds.Add(power.GetComponent<Renderer>());
            Cube(station,"Keyboard",new Vector3(0,.011f,-.13f),new Vector3(.44f,.022f,.14f),m.Keys);
            Cube(station,"Mouse",new Vector3(.30f,.016f,-.12f),new Vector3(.06f,.032f,.10f),m.Black);
            if(withTower) { var tower=Group(station,"Tower",new Vector3(.36f,0,.10f)); Tower(tower,m,leds); }
            if(teacher) Cube(station,"Speakers",new Vector3(-.30f,.07f,.12f),new Vector3(.07f,.14f,.07f),m.Black);
        }
        /// <summary>A mid-tower in school beige, its front (-Z) with a drive bay and a green power light.</summary>
        static void Tower(Transform tower,PcMaterials m,List<Renderer> leds)
        {
            Cube(tower,"Case",new Vector3(0,.20f,0),new Vector3(.18f,.40f,.40f),m.Case);
            Cube(tower,"Drive bay",new Vector3(0,.33f,-.201f),new Vector3(.15f,.04f,.004f),m.Keys);
            Cube(tower,"Front vents",new Vector3(0,.12f,-.201f),new Vector3(.12f,.14f,.003f),m.Keys);
            var light=Cube(tower,"Power light",new Vector3(.05f,.28f,-.203f),new Vector3(.008f,.008f,.003f),m.LedOn); leds.Add(light.GetComponent<Renderer>());
        }
        /// <summary>The AVR (automatic voltage regulator) every Filipino lab PC sits behind, or the teacher's UPS.</summary>
        static void Avr(Transform avr,PcMaterials m,List<Renderer> leds,bool ups=false)
        {
            var size=ups ? new Vector3(.14f,.22f,.32f):new Vector3(.20f,.11f,.15f);
            Cube(avr,ups ? "UPS case":"AVR case",new Vector3(0,size.y*.5f,0),size,m.Avr);
            var light=Cube(avr,"Status light",new Vector3(size.x*.3f,size.y*.75f,-size.z*.5f-.001f),new Vector3(.008f,.008f,.003f),m.LedOn); leds.Add(light.GetComponent<Renderer>());
        }

        // ---------------------------------------------------------------- walls, windows, door, aircon
        static void WallWithOpenings(Transform parent,string name,float x,(float centre,float width,float bottom,float top)[] openings,Material material)
        {
            float z=Front;
            foreach(var o in openings) {
                float near=o.centre-o.width*.5f, far=o.centre+o.width*.5f;
                if(near>z) Cube(parent,name+" (pier)",new Vector3(x,Height*.5f,(z+near)*.5f),new Vector3(Wall,Height,near-z),material);
                Cube(parent,name+" (above)",new Vector3(x,(o.top+Height)*.5f,o.centre),new Vector3(Wall,Height-o.top,o.width),material);
                if(o.bottom>0) Cube(parent,name+" (below)",new Vector3(x,o.bottom*.5f,o.centre),new Vector3(Wall,o.bottom,o.width),material);
                z=far;
            }
            if(Back>z) Cube(parent,name+" (pier)",new Vector3(x,Height*.5f,(z+Back)*.5f),new Vector3(Wall,Height,Back-z),material);
        }
        /// <summary>A jalousie window with its steel security grill; <paramref name="inward"/> is +1 on the left wall, -1 on the right.</summary>
        static void JalousieWindow(Transform parent,string name,Vector3 at,float inward,float width,float sill,float head,Material frame,Material glass,Material grill,Material sky)
        {
            var window=Group(parent,name,at);
            Cube(window,"Sill",new Vector3(.03f*inward,sill-.02f,0),new Vector3(.16f,.04f,width+.12f),frame);
            Cube(window,"Head",new Vector3(.01f*inward,head+.03f,0),new Vector3(.12f,.06f,width+.12f),frame);
            Cube(window,"Jamb near",new Vector3(.01f*inward,(sill+head)*.5f,-width*.5f-.03f),new Vector3(.12f,head-sill,.06f),frame);
            Cube(window,"Jamb far",new Vector3(.01f*inward,(sill+head)*.5f,width*.5f+.03f),new Vector3(.12f,head-sill,.06f),frame);
            Cube(window,"Mullion",new Vector3(-.01f*inward,(sill+head)*.5f,0),new Vector3(.05f,head-sill,.04f),frame);
            const int louvres=12;
            for(int i=0;i<louvres;i++) {
                float y=sill+.05f+i*(head-sill-.08f)/(louvres-1);
                foreach(float side in new[]{-1f,1f}) {
                    var slat=Cube(window,"Louvre",new Vector3(-.02f*inward,y,side*width*.25f),new Vector3(.006f,.095f,width*.48f),glass);
                    slat.localRotation=Quaternion.Euler(0,0,62*inward);
                }
            }
            // The grill: flat bars inside the louvres, a common school security grill.
            for(int i=0;i<=6;i++) Cube(window,"Grill bar",new Vector3(.045f*inward,(sill+head)*.5f,-width*.5f+i*width/6),new Vector3(.012f,head-sill,.012f),grill);
            foreach(float y in new[]{sill+.25f,(sill+head)*.5f,head-.25f}) Cube(window,"Grill rail",new Vector3(.045f*inward,y,0),new Vector3(.012f,.012f,width),grill);
            Cube(window,"Daylight",new Vector3(-(Wall+.3f)*inward,(sill+head)*.5f,0),new Vector3(.02f,head-sill+.4f,width+.4f),sky);
        }
        static void Door(Transform parent,Vector3 at,float width,Material wood,Material trim)
        {
            var door=Group(parent,"Door",at);
            Cube(door,"Door leaf",new Vector3(-.02f,1.04f,0),new Vector3(.04f,2.08f,width-.02f),wood);
            Cube(door,"Door window",new Vector3(-.043f,1.55f,0),new Vector3(.006f,.45f,width-.4f),Lit("Lab_DoorGlass",new Color(.70f,.80f,.85f),.85f,null,null,Vector2.one));
            Cube(door,"Kick plate",new Vector3(-.043f,.15f,0),new Vector3(.006f,.25f,width-.1f),trim);
            Cube(door,"Frame head",new Vector3(-.01f,2.13f,0),new Vector3(.08f,.06f,width+.12f),trim);
            Cube(door,"Frame near",new Vector3(-.01f,1.05f,-width*.5f-.03f),new Vector3(.08f,2.1f,.06f),trim);
            Cube(door,"Frame far",new Vector3(-.01f,1.05f,width*.5f+.03f),new Vector3(.08f,2.1f,.06f),trim);
            Rod(door,"Handle",new Vector3(-.07f,1.0f,-width*.5f+.1f),.022f,.12f,Lit("Lab_Chrome",new Color(.8f,.8f,.82f),.8f,null,null,Vector2.one,.9f),Vector3.zero);
        }
        /// <summary>A window-type aircon through the right wall, its grille to the room.</summary>
        static void Aircon(Transform parent,Vector3 at)
        {
            var unit=Group(parent,"Window-type aircon",at);
            var body=Lit("Lab_AirconBody",new Color(.90f,.88f,.82f),.4f,null,null,Vector2.one);
            var dark=Lit("Lab_AirconGrille",new Color(.55f,.55f,.52f),.3f,null,null,Vector2.one);
            Cube(unit,"Body",new Vector3(-.12f,0,0),new Vector3(.30f,.38f,.62f),body);
            for(int i=0;i<9;i++) Cube(unit,"Grille slat",new Vector3(-.272f,-.13f+i*.03f,-.08f),new Vector3(.004f,.012f,.40f),dark);
            Cube(unit,"Control panel",new Vector3(-.272f,0,.22f),new Vector3(.004f,.25f,.12f),dark);
            Cube(unit,"Wall sleeve",new Vector3(.02f,0,0),new Vector3(.06f,.42f,.66f),dark);
        }
        static void Whiteboard(Transform root,StringBuilder log)
        {
            var board=Group(root,"Whiteboard",new Vector3(1.75f,1.55f,Back));
            var aluminium=Lit("Lab_Aluminium",new Color(.78f,.79f,.80f),.6f,null,null,Vector2.one,.8f);
            Cube(board,"Board",new Vector3(0,0,-.012f),new Vector3(2.3f,1.1f,.012f),Lit("Lab_Whiteboard",new Color(.97f,.97f,.96f),.85f,null,null,Vector2.one));
            foreach(var (pos,size) in new[]{(new Vector3(0,.56f,-.016f),new Vector3(2.34f,.025f,.02f)),(new Vector3(0,-.56f,-.016f),new Vector3(2.34f,.025f,.02f)),
                (new Vector3(-1.165f,0,-.016f),new Vector3(.025f,1.14f,.02f)),(new Vector3(1.165f,0,-.016f),new Vector3(.025f,1.14f,.02f))}) Cube(board,"Frame",pos,size,aluminium);
            Cube(board,"Marker tray",new Vector3(0,-.58f,-.04f),new Vector3(1.2f,.02f,.06f),aluminium);
            var blue=new Color(.10f,.20f,.55f);
            Text(board,"ICT 10 · Spreadsheets",new Vector3(-.55f,.36f,-.02f),.0062f,blue,TextAnchor.MiddleCenter);
            Text(board,"=SUM(B2:B9)",new Vector3(-.55f,.16f,-.02f),.0048f,blue,TextAnchor.MiddleCenter);
            Text(board,"Mag-log off bago umalis!",new Vector3(.45f,-.36f,-.02f),.0045f,new Color(.65f,.12f,.10f),TextAnchor.MiddleCenter);
            log.AppendLine("Hung the whiteboard.");
        }
        static void WallSigns(Transform root,StringBuilder log)
        {
            var wood=Lit("Lab_PlaqueWood",new Color(.42f,.26f,.14f),.4f,null,null,Vector2.one);
            var plaque=Group(root,"Lab plaque",new Vector3(1.75f,2.45f,Back));
            Cube(plaque,"Plaque",new Vector3(0,0,-.012f),new Vector3(1.5f,.22f,.024f),wood);
            Text(plaque,"COMPUTER LABORATORY",new Vector3(0,0,-.026f),.0070f,new Color(.98f,.88f,.55f),TextAnchor.MiddleCenter);
            var rules=Group(root,"Lab rules",new Vector3(3.3f,1.6f,Back));
            Cube(rules,"Poster",new Vector3(0,0,-.004f),new Vector3(.62f,.78f,.008f),Lit("Lab_Poster",new Color(.99f,.97f,.88f),.2f,null,null,Vector2.one));
            var ink=new Color(.12f,.12f,.14f);
            Text(rules,"MGA PATAKARAN",new Vector3(0,.30f,-.009f),.0042f,new Color(.70f,.10f,.10f),TextAnchor.MiddleCenter);
            string[] lines={"1. Bawal ang pagkain","   at inumin.","2. Mag-log in sa sariling","   account.","3. I-shut down nang","   maayos ang PC.","4. Huwag galawin ang","   mga saksakan."};
            for(int i=0;i<lines.Length;i++) Text(rules,lines[i],new Vector3(-.27f,.20f-i*.065f,-.009f),.0030f,ink,TextAnchor.MiddleLeft);
            // A wall clock over the panel, the same one as in the sala.
            var clock=Group(root,"Wall clock",new Vector3(-.95f,2.45f,Back));
            var face=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockFace.mat");
            var rim=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockRim.mat");
            var hands=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockHands.mat");
            if(rim!=null) Disc(clock,"Clock rim",new Vector3(0,0,-.022f),.31f,.044f,rim);
            if(face!=null) { var q=GameObject.CreatePrimitive(PrimitiveType.Quad); q.name="Clock face"; UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(clock,false); q.transform.localPosition=new Vector3(0,0,-.0445f); q.transform.localScale=new Vector3(.27f,.27f,1); q.GetComponent<Renderer>().sharedMaterial=face; }
            if(hands!=null) {
                foreach(var (name,deg,len,w) in new[]{("Hour hand",(9+50/60f)/12f*360f,.068f,.008f),("Minute hand",50/60f*360f,.105f,.005f)}) {
                    var pivot=Group(clock,name,new Vector3(0,0,-.047f)); pivot.localRotation=Quaternion.Euler(0,0,-deg);
                    Cube(pivot,name+" blade",new Vector3(0,len*.5f-.012f,0),new Vector3(w,len,.0015f),hands);
                }
            }
            log.AppendLine("Hung the plaque, the rules poster and the clock.");
        }

        // ---------------------------------------------------------------- textures
        /// <summary>Vinyl floor tiles, 30 cm, two shades of grey in a checker with fine speckle.</summary>
        static string FloorTexture(string path)
        {
            const int size=512;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(float)x/size*2, v=(float)y/size*2;
                float fu=u-Mathf.Floor(u), fv=v-Mathf.Floor(v);
                float edge=Mathf.Min(Mathf.Min(fu,1-fu),Mathf.Min(fv,1-fv));
                int tile=(int)Mathf.Floor(u)+(int)Mathf.Floor(v);
                var baseColor=tile%2==0 ? new Color(.78f,.77f,.73f):new Color(.66f,.66f,.64f);
                float speckle=Mathf.PerlinNoise(x*.35f,y*.35f)*.06f+(Mathf.PerlinNoise(x*1.7f,y*1.7f)>.72f ? -.08f:0);
                var c=baseColor*(.97f+speckle);
                float g=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.002f,.006f,edge));
                pixels[y*size+x]=Color.Lerp(baseColor*.82f,c,g);
            }
            return SaveTexture(path,pixels,size,size,512,true);
        }
        /// <summary>White acoustic ceiling boards in a 60 cm grid of thin T-bars.</summary>
        static string CeilingTexture(string path)
        {
            const int size=256;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(float)x/size, v=(float)y/size;
                float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                var board=new Color(.95f,.95f,.93f)*(.97f+Mathf.PerlinNoise(x*.9f,y*.9f)*.05f);
                pixels[y*size+x]=edge<.012f ? new Color(.82f,.82f,.80f):board;
            }
            return SaveTexture(path,pixels,size,size,256,true);
        }
        /// <summary>
        /// A screen picture: a school desktop (a blue sky wallpaper, a column of icons, the taskbar
        /// and a clock), or the start-up screen (dark, a loading bar). No product logo of any kind.
        /// </summary>
        static string ScreenTexture(string path,bool boot)
        {
            const int w=256, h=160;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float u=(x+.5f)/w, v=(y+.5f)/h;
                Color c;
                if(boot) {
                    c=new Color(.03f,.04f,.06f);
                    if(v>.30f && v<.34f && u>.30f && u<.70f) c=u<.52f ? new Color(.30f,.62f,1f):new Color(.18f,.20f,.24f);
                    float dx=u-.5f, dy=(v-.58f)*h/w;
                    if(Mathf.Abs(Mathf.Sqrt(dx*dx+dy*dy)-.07f)<.008f && Mathf.Atan2(dy,dx)>-1.2f) c=new Color(.30f,.62f,1f);
                } else {
                    c=Color.Lerp(new Color(.10f,.32f,.66f),new Color(.45f,.70f,.95f),v);
                    c=Color.Lerp(c,Color.white,Mathf.Clamp01(Mathf.PerlinNoise(u*4,v*6)*1.4f-.8f)*.6f);
                    if(v<.09f) c=new Color(.08f,.10f,.14f);
                    if(v<.09f && u<.07f) c=new Color(.25f,.55f,.95f);
                    if(v<.09f && u>.86f && v>.03f && v<.06f && ((int)(u*w))%3!=0) c=new Color(.85f,.88f,.92f);
                    for(int i=0;i<4;i++) {
                        float iy=.86f-i*.17f;
                        if(u>.03f && u<.09f && v>iy-.045f && v<iy+.045f) c=i==0 ? new Color(.95f,.80f,.30f):i==1 ? new Color(.35f,.80f,.45f):i==2 ? new Color(.95f,.95f,.95f):new Color(.90f,.40f,.30f);
                    }
                }
                p[y*w+x]=c;
            }
            return SaveTexture(path,p,w,h,256,false);
        }
        static string SaveTexture(string path,Color[] pixels,int w,int h,int max,bool repeat)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true); texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode=repeat ? TextureWrapMode.Repeat:TextureWrapMode.Clamp; importer.maxTextureSize=max; importer.mipmapEnabled=true;
            var mobile=importer.GetPlatformTextureSettings("Android"); mobile.overridden=true; mobile.maxTextureSize=max; mobile.format=TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(mobile); importer.SaveAndReimport();
            return path;
        }

        // ---------------------------------------------------------------- helpers
        static GameObject Character(Transform parent,string path,string name,Transform pose,StringBuilder log)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null) { log.AppendLine("MISSING character "+path); return null; }
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            go.name=name; go.transform.SetPositionAndRotation(pose.position,pose.rotation);
            log.AppendLine("Placed "+name+" at "+pose.localPosition);
            return go;
        }
        static Transform Place(Transform parent,string prop,Vector3 position,Quaternion rotation,StringBuilder log)
        {
            string path=Props+prop+".glb";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null) { log.AppendLine("MISSING prop "+path); return null; }
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            go.name=prop; go.transform.localPosition=position; go.transform.localRotation=rotation;
            foreach(var collider in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            return go.transform;
        }
        static Transform Group(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=position; return t;
        }
        static Transform Cube(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
            return go.transform;
        }
        static Transform Rod(Transform parent,string name,Vector3 position,float diameter,float length,Material material,Vector3 euler)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            go.transform.localScale=new Vector3(diameter,length*.5f,diameter);
            go.GetComponent<Renderer>().sharedMaterial=material;
            return go.transform;
        }
        static Transform Disc(Transform parent,string name,Vector3 position,float diameter,float depth,Material material) =>
            Rod(parent,name,position,diameter,depth,material,new Vector3(90,0,0));
        /// <summary>Lettering on a wall item, facing the room (-Z).</summary>
        static void Text(Transform parent,string text,Vector3 position,float size,Color color,TextAnchor anchor)
        {
            var go=new GameObject("Text "+text); go.transform.SetParent(parent,false); go.transform.localPosition=position;
            var mesh=go.AddComponent<TextMesh>(); mesh.text=text; mesh.fontSize=64; mesh.characterSize=size; mesh.anchor=anchor;
            mesh.alignment=anchor==TextAnchor.MiddleLeft ? TextAlignment.Left:TextAlignment.Center; mesh.color=color;
            mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=mesh.font.material;
        }
        static Material Lit(string name,Color color,float smoothness,string baseMap,string normalMap,Vector2 tiling,float metallic=0)
        {
            string path=Materials+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
            m.color=color; m.SetFloat("_Smoothness",smoothness); m.SetFloat("_Metallic",metallic);
            var tex=baseMap!=null ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap):null;
            m.SetTexture("_BaseMap",tex); m.SetTexture("_MainTex",tex);
            m.SetTextureScale("_BaseMap",tiling); m.SetTextureScale("_MainTex",tiling);
            var normal=normalMap!=null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalMap):null;
            m.SetTexture("_BumpMap",normal); m.SetTextureScale("_BumpMap",tiling);
            if(normal!=null) { m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale",.6f); } else m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor",Color.black);
            EditorUtility.SetDirty(m); return m;
        }
        /// <summary>A lit surface that glows: screens, tubes and power lights.</summary>
        static Material Emissive(string name,Color color,float intensity,string map=null)
        {
            var m=Lit(name,map!=null ? Color.white:color,.85f,map,null,Vector2.one);
            var tex=map!=null ? AssetDatabase.LoadAssetAtPath<Texture2D>(map):null;
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",(map!=null ? Color.white:color)*intensity);
            m.SetTexture("_EmissionMap",tex);
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m); return m;
        }
        static Material Unlit(string name,Color color)
        {
            string path=Materials+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m,path); }
            m.color=color; EditorUtility.SetDirty(m); return m;
        }
        /// <summary>Renders a view of the saved scene to a PNG, for review without entering Play Mode.</summary>
        static void Capture(Vector3 position,Quaternion rotation,float field,string path)
        {
            var go=new GameObject("Lab preview camera") {hideFlags=HideFlags.HideAndDontSave};
            try {
                var camera=go.AddComponent<Camera>(); camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=field;
                camera.nearClipPlane=.03f; camera.farClipPlane=40; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.2f,.22f,.25f);
                var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32) {antiAliasing=4};
                camera.targetTexture=target; camera.Render();
                var previous=RenderTexture.active; RenderTexture.active=target;
                var image=new Texture2D(1600,900,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1600,900),0,0); image.Apply();
                RenderTexture.active=previous; camera.targetTexture=null;
                File.WriteAllBytes(path,image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image); target.Release(); UnityEngine.Object.DestroyImmediate(target);
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
