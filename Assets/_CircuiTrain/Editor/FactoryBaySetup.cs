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
    /// Builds Location 4's factory maintenance bay in the saved Main, 14 m beyond the computer lab: a
    /// painted hollow-block bay under a steel roof, with a machine table (a bench grinder and a drill
    /// press) under a row of LED battens. On the work wall the lighting panel feeds the row through a
    /// cable tray; circuit 9's terminal box for the machines, the row's switch and the lockout station
    /// sit beside it, and four more battens hang from the roof trusses. The fixture builds lights A
    /// and B, the panel and the wiring between these anchors at runtime. It only ever replaces its own
    /// root ("Factory Maintenance Bay"); everything else in Main is untouched. Main is backed up
    /// before the save. Request file: Temp/circuitrain-factory-setup.request (report in
    /// Temp/circuitrain-factory-setup.txt, preview renders in Docs/Validation/Factory/).
    /// </summary>
    [InitializeOnLoad]
    public static class FactoryBaySetup
    {
        const string Request="Temp/circuitrain-factory-setup.request";
        const string Report="Temp/circuitrain-factory-setup.txt";
        const string RootName="Factory Maintenance Bay";
        const string Art="Assets/_CircuiTrain/Art/Environment/IndustrialFactory/";
        const string Props=Art+"Optimized/";
        const string Materials=Art+"Materials/";
        const string HouseMaterials="Assets/_CircuiTrain/Art/Environment/ResidentialHouse/Materials/";
        public static readonly Vector3 Origin=new Vector3(42,0,0);
        // Bay interior, in the bay's local frame: x across, z away from the camera, y up.
        const float Left=-5.0f, Right=5.0f, Front=-1.2f, Back=5.6f, Height=4.6f, Wall=.15f, Dado=1.2f;
        // The work wall: the lighting panel, circuit 9's box, lights A and B in a row over the machine table.
        const float PanelX=-3.55f, PanelY=1.45f, SwitchX=-2.95f, SwitchY=1.35f, LockoutX=-4.35f, LockoutY=1.12f;
        const float BoxX=-2.62f, BoxY=2.05f, LightAX=-2.12f, LightBX=-.62f, LightY=2.25f, TrayY=2.78f, TrayFrom=-3.75f, TrayTo=4.75f;
        const float TableX=-1.72f, TableLength=1.9f, TableDepth=.70f, TableHeight=.86f;
        /// <summary>The four battens hung from the trusses, over the bay.</summary>
        static readonly float[] RowX={-3.0f,-1.0f,1.0f,3.0f};
        const float RowY=3.35f, RowZ=2.55f;
        /// <summary>The optimized lockout station's board faces the prop's -X; this turns it to the room.</summary>
        const float LockoutYaw=-90;

        static FactoryBaySetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Build(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Location 4/Build Factory Bay")]
        public static void Build()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save the authored Main before building the factory bay.");
            var scene=room.gameObject.scene;
            // The same scuffs and cartons every build.
            UnityEngine.Random.InitState(4);
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-factory-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var log=new StringBuilder("SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\n");

            Directory.CreateDirectory(Materials);
            float width=Right-Left, depth=Back-Front, cx=(Left+Right)*.5f, cz=(Front+Back)*.5f;
            var blockTexture=BlockTexture(Materials+"Fac_HollowBlock.png");
            var block=Lit("Fac_PaintedBlock",new Color(.82f,.81f,.77f),.12f,blockTexture,new Vector2(width/1.6f,Height/.8f));
            var dado=Lit("Fac_DadoGreen",new Color(.42f,.56f,.48f),.20f,blockTexture,new Vector2(width/1.6f,Dado/.8f));
            var floor=Lit("Fac_EpoxyFloor",Color.white,.45f,FloorTexture(Materials+"Fac_EpoxyFloor.png"),new Vector2(width/2.5f,depth/2.5f));
            var roof=Lit("Fac_RoofSheet",Color.white,.30f,RoofTexture(Materials+"Fac_RoofSheet.png"),new Vector2(width/1.2f,1),.4f);
            var steel=Lit("Fac_StructuralSteel",new Color(.24f,.30f,.36f),.35f,null,Vector2.one,.5f);
            var galvanized=Lit("Fac_Galvanized",new Color(.72f,.74f,.75f),.55f,null,Vector2.one,.75f);
            var emt=Lit("Fac_EmtConduit",new Color(.78f,.80f,.81f),.62f,null,Vector2.one,.85f);
            var flex=Lit("Fac_FlexConduit",new Color(.30f,.31f,.33f),.35f,null,Vector2.one,.3f);
            var yellow=Lit("Fac_SafetyYellow",new Color(.98f,.78f,.08f),.4f,null,Vector2.one);
            var hazard=Lit("Fac_HazardStripes",Color.white,.35f,HazardTexture(Materials+"Fac_HazardStripes.png"),new Vector2(4,1));
            var black=Lit("Fac_BlackPlastic",new Color(.05f,.05f,.06f),.40f,null,Vector2.one);
            var chrome=Lit("Fac_Chrome",new Color(.80f,.81f,.83f),.85f,null,Vector2.one,.9f);
            // Daylight outside the door and the high windows: unlit, so it reads bright whatever lights the bay.
            var sky=Unlit("Fac_Daylight",Color.white,SkyTexture(Materials+"Fac_Sky.png"),Vector2.one);
            var yard=Unlit("Fac_YardConcrete",Color.white,YardTexture(Materials+"Fac_YardConcrete.png"),new Vector2(1.7f,2.7f));
            var glass=Lit("Fac_WindowGlass",new Color(.80f,.88f,.92f),.85f,null,Vector2.one);

            var old=GameObject.Find(RootName);
            if(old!=null) UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject(RootName).transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,scene);
            root.position=Origin;

            // ---------------------------------------------------------------- shell
            var shell=Group(root,"Bay shell",Vector3.zero);
            Cube(shell,"Floor",new Vector3(cx,-.05f,cz),new Vector3(width,.1f,depth),floor);
            Cube(shell,"Back wall",new Vector3(cx,Height*.5f,Back+Wall*.5f),new Vector3(width+2*Wall,Height,Wall),block);
            Cube(shell,"Front wall",new Vector3(cx,Height*.5f,Front-Wall*.5f),new Vector3(width+2*Wall,Height,Wall),block);
            // High windows along the left wall; on the right the roll-up door, half up, onto the yard.
            const float highSill=3.1f, highHead=4.05f, doorZ=.45f, doorW=2.6f, doorH=3.3f, doorOpen=2.3f;
            float[] highWindows={.2f,2.2f,4.2f};
            var leftOpenings=new List<(float,float,float,float)>(); foreach(float z in highWindows) leftOpenings.Add((z,1.5f,highSill,highHead));
            WallWithOpenings(shell,"Left wall",Left-Wall*.5f,leftOpenings,block);
            WallWithOpenings(shell,"Right wall",Right+Wall*.5f,new List<(float,float,float,float)>{(doorZ,doorW,0f,doorH)},block);
            foreach(float z in highWindows) HighWindow(shell,new Vector3(Left,0,z),1.5f,highSill,highHead,steel,glass,sky);
            RollUpDoor(shell,new Vector3(Right,0,doorZ),doorW,doorH,doorOpen,galvanized,steel,yellow,sky,yard);
            // The lower walls painted green, a yellow line on top.
            var bands=Group(shell,"Painted dado",Vector3.zero);
            Cube(bands,"Dado back",new Vector3(cx,Dado*.5f,Back-.004f),new Vector3(width,Dado,.008f),dado);
            Cube(bands,"Dado front",new Vector3(cx,Dado*.5f,Front+.004f),new Vector3(width,Dado,.008f),dado);
            Cube(bands,"Dado left",new Vector3(Left+.004f,Dado*.5f,cz),new Vector3(.008f,Dado,depth),dado);
            Cube(bands,"Dado right (back)",new Vector3(Right-.004f,Dado*.5f,(doorZ+doorW*.5f+Back)*.5f),new Vector3(.008f,Dado,Back-(doorZ+doorW*.5f)),dado);
            Cube(bands,"Dado right (front)",new Vector3(Right-.004f,Dado*.5f,(Front+doorZ-doorW*.5f)*.5f),new Vector3(.008f,Dado,doorZ-doorW*.5f-Front),dado);
            Cube(bands,"Dado line back",new Vector3(cx,Dado,Back-.006f),new Vector3(width,.04f,.012f),yellow);
            Cube(bands,"Dado line left",new Vector3(Left+.006f,Dado,cz),new Vector3(.012f,.04f,depth),yellow);
            Cube(bands,"Dado line right",new Vector3(Right-.006f,Dado,(doorZ+doorW*.5f+Back)*.5f),new Vector3(.012f,.04f,Back-(doorZ+doorW*.5f)),yellow);
            // The roof: corrugated sheets on purlins, over three steel trusses, and steel columns in the corners.
            Cube(shell,"Roof sheets",new Vector3(cx,Height+.36f,cz),new Vector3(width+2*Wall,.02f,depth+2*Wall),roof);
            Cube(shell,"Gable fill back",new Vector3(cx,Height+.18f,Back+Wall*.5f),new Vector3(width+2*Wall,.36f,Wall),block);
            Cube(shell,"Gable fill front",new Vector3(cx,Height+.18f,Front-Wall*.5f),new Vector3(width+2*Wall,.36f,Wall),block);
            Cube(shell,"Gable fill left",new Vector3(Left-Wall*.5f,Height+.18f,cz),new Vector3(Wall,.36f,depth),block);
            Cube(shell,"Gable fill right",new Vector3(Right+Wall*.5f,Height+.18f,cz),new Vector3(Wall,.36f,depth),block);
            foreach(float z in new[]{.35f,2.55f,4.75f}) Truss(shell,z,width,steel);
            for(int i=0;i<6;i++) Cube(shell,"Purlin",new Vector3(Left+.6f+i*(width-1.2f)/5,Height+.30f,cz),new Vector3(.06f,.10f,depth),steel);
            foreach(var (x,z) in new[]{(Left+.12f,Back-.12f),(Right-.12f,Back-.12f),(Left+.12f,Front+.12f),(Right-.12f,Front+.12f)}) Column(shell,new Vector3(x,0,z),Height+.3f,steel);
            log.AppendLine("Built the shell: "+width+" x "+depth+" m, "+Height+" m to the eaves.");

            // ---------------------------------------------------------------- the row and the daylight
            var tubeOn=Emissive("Fac_BattenTubeOn",new Color(.97f,.99f,1f),1.5f);
            var tubeOff=Lit("Fac_BattenTubeOff",new Color(.86f,.87f,.86f),.70f,null,Vector2.one);
            var battenWhite=Lit("Fac_BattenBody",new Color(.93f,.93f,.91f),.50f,null,Vector2.one,.2f);
            var lights=Group(root,"Bay lights",Vector3.zero);
            var tubes=new List<Renderer>(); var lamps=new List<Light>();
            var row=Group(lights,"Row battens",Vector3.zero);
            for(int i=0;i<RowX.Length;i++) {
                var batten=Group(row,"Row batten "+(i+1),new Vector3(RowX[i],RowY,RowZ));
                Cube(batten,"Channel",new Vector3(0,.022f,0),new Vector3(1.24f,.045f,.065f),battenWhite);
                foreach(float x in new[]{-.62f,.62f}) Cube(batten,"End cap",new Vector3(x,.0f,0),new Vector3(.02f,.05f,.07f),battenWhite);
                var tube=Rod(batten,"Tube",new Vector3(0,-.012f,0),.03f,1.2f,tubeOn,new Vector3(0,0,90)); tubes.Add(tube.GetComponent<Renderer>());
                foreach(float x in new[]{-.45f,.45f}) Rod(batten,"Hanging chain",new Vector3(x,(Height-RowY+.02f)*.5f+.045f,0),.006f,Height-RowY-.05f,chrome,Vector3.zero);
                var lamp=new GameObject("Batten light").AddComponent<Light>(); lamp.transform.SetParent(batten,false);
                lamp.transform.localPosition=new Vector3(0,-.25f,0); lamp.type=LightType.Point; lamp.range=7.5f; lamp.intensity=.9f;
                lamp.color=new Color(.96f,.98f,1f); lamp.shadows=i==1 ? LightShadows.Soft:LightShadows.None; lamp.shadowStrength=.5f; lamps.Add(lamp);
            }
            // The row's feed: a cord up the wall from the tray, along under the truss to the first batten, then along the row.
            float cordY=Height-.09f;
            var rowFeed=new[]{new Vector3(RowX[0],TrayY+.04f,Back-.20f),new Vector3(RowX[0],cordY,Back-.05f),new Vector3(RowX[0],cordY,RowZ),new Vector3(RowX[RowX.Length-1],cordY,RowZ)};
            Rod(row,"Row feed up the wall",new Vector3(RowX[0],(TrayY+cordY)*.5f,Back-.05f),.012f,cordY-TrayY,flex,Vector3.zero);
            Rod(row,"Row feed under the truss",new Vector3(RowX[0],cordY,(Back-.05f+RowZ)*.5f),.012f,Back-.05f-RowZ,flex,new Vector3(90,0,0));
            Rod(row,"Row feed cord",new Vector3((RowX[0]+RowX[RowX.Length-1])*.5f,cordY,RowZ),.012f,RowX[RowX.Length-1]-RowX[0],flex,new Vector3(0,0,90));
            foreach(float z in highWindows) {
                var day=new GameObject("High window daylight").AddComponent<Light>(); day.transform.SetParent(lights,false);
                day.transform.localPosition=new Vector3(Left+.3f,3.4f,z); day.transform.localRotation=Quaternion.Euler(48,90,0);
                day.type=LightType.Spot; day.spotAngle=100; day.range=9; day.intensity=2.2f; day.color=new Color(.88f,.93f,1f); day.shadows=LightShadows.None;
            }
            var door=new GameObject("Door daylight").AddComponent<Light>(); door.transform.SetParent(lights,false);
            door.transform.localPosition=new Vector3(Right-.3f,2.0f,doorZ); door.transform.localRotation=Quaternion.Euler(22,-90,0);
            door.type=LightType.Spot; door.spotAngle=110; door.range=11; door.intensity=3.0f; door.color=new Color(1f,.96f,.88f); door.shadows=LightShadows.Soft; door.shadowStrength=.45f;
            // The maintenance crew's battery work light on its tripod: it keeps the wall lit when the row is off.
            // It stands at the far left, clear of the overview and of every shot of Lord Overload by the ladder.
            WorkLight(root,new Vector3(-4.3f,0,Back-2.7f),new Vector3(-1.9f,1.75f,Back),black,yellow,chrome,lights,log);
            log.AppendLine("Hung "+RowX.Length+" row battens; daylight through "+highWindows.Length+" high windows and the roll-up door.");

            // ---------------------------------------------------------------- the work wall
            var wallFrame=Quaternion.LookRotation(Vector3.up,Vector3.back);
            var work=Group(root,"Work wall",new Vector3(-1.6f,0,Back)); work.localRotation=wallFrame;
            var panelAnchor=Group(root,"Lighting panel anchor",new Vector3(PanelX,PanelY,Back)); panelAnchor.localRotation=wallFrame;
            var lightA=Group(root,"Light A anchor",new Vector3(LightAX,LightY,Back)); lightA.localRotation=wallFrame;
            var lightB=Group(root,"Light B anchor",new Vector3(LightBX,LightY,Back)); lightB.localRotation=wallFrame;
            var box9=Group(root,"Circuit 9 box anchor",new Vector3(BoxX,BoxY,Back)); box9.localRotation=wallFrame;
            var switchAt=Group(root,"Row switch anchor",new Vector3(SwitchX,SwitchY,Back)); switchAt.localRotation=wallFrame;
            var feed=Group(root,"Machines' cable feed",new Vector3(TableX-.62f,TableHeight+.06f,Back)); feed.localRotation=wallFrame;
            CableTray(root,galvanized,steel,flex,log);
            var trayFrom=Group(root,"Tray line start",new Vector3(TrayFrom,TrayY+.03f,Back-.21f));
            var trayTo=Group(root,"Tray line end",new Vector3(TrayTo,TrayY+.03f,Back-.21f));
            // The switch leg: conduit from the tray down to the row's switch.
            Rod(root,"Switch leg conduit",new Vector3(SwitchX,(SwitchY+.07f+TrayY)*.5f,Back-.03f),.021f,TrayY-SwitchY-.07f,emt,Vector3.zero);
            // Conduit up from the panel to the tray: circuit 7 (the lights) and circuit 9 (the machines).
            foreach(var (name,x) in new[]{("Circuit 7 conduit",PanelX-.06f),("Circuit 9 conduit",PanelX+.06f)})
                Rod(root,name,new Vector3(x,(PanelY+.25f+TrayY)*.5f,Back-.05f),.021f,TrayY-PanelY-.25f,emt,Vector3.zero);
            // Flexible drops from the tray to circuit 9's box and to the ends of lights A and B.
            foreach(var (name,x,bottom) in new[]{("Drop to circuit 9's box",BoxX,BoxY+.06f),("Drop to light A",LightAX,LightY+.05f),("Drop to light B",LightBX,LightY+.05f)})
                Rod(root,name,new Vector3(x,(TrayY+bottom)*.5f,Back-.05f),.018f,TrayY-bottom,flex,Vector3.zero);
            var lockout=Place(root,"lockout_station",new Vector3(LockoutX,LockoutY,Back-.045f),Quaternion.Euler(0,LockoutYaw,0),log);
            HazardZone(root,new Vector3(PanelX,.002f,Back-.55f),new Vector2(1.3f,1.0f),hazard);
            Signs(root,yellow,log);

            // ---------------------------------------------------------------- the machines and the benches
            var machines=Group(root,"Machine table",new Vector3(TableX,0,Back-TableDepth*.5f-.03f));
            var tableTop=Lit("Fac_TableTop",new Color(.30f,.31f,.32f),.35f,null,Vector2.one,.5f);
            var tableFrame=Lit("Fac_TableFrame",new Color(.33f,.45f,.40f),.35f,null,Vector2.one,.3f);
            SteelTable(machines,TableLength,TableDepth,TableHeight,tableTop,tableFrame);
            var machineGreen=Lit("Fac_MachineGreen",new Color(.29f,.42f,.36f),.45f,null,Vector2.one,.35f);
            var pilotOn=Emissive("Fac_PilotOn",new Color(.20f,1f,.35f),3f);
            var pilotOff=Lit("Fac_PilotOff",new Color(.06f,.14f,.07f),.6f,null,Vector2.one);
            var spinners=new List<Transform>(); var pilots=new List<Renderer>();
            var grinder=Group(machines,"Bench grinder",new Vector3(-.45f,TableHeight,.02f));
            BenchGrinder(grinder,machineGreen,steel,chrome,black,yellow,pilotOn,spinners,pilots);
            var drill=Group(machines,"Drill press",new Vector3(.42f,TableHeight,.05f));
            DrillPress(drill,machineGreen,chrome,black,pilotOn,spinners,pilots);
            // The machines' power strip at the back of the table; their cable goes up the wall from here.
            Cube(machines,"Power strip",new Vector3(-.62f,TableHeight+.03f,TableDepth*.5f-.05f),new Vector3(.32f,.05f,.06f),galvanized);
            Place(root,"maintenance_bench",new Vector3(2.55f,0,Back-.48f),Quaternion.Euler(0,180,0),log);
            StepLadder(root,new Vector3(.32f,0,Back-.62f),chrome,black);
            Place(root,"motor_control_cabinet",new Vector3(Right-.50f,.42f,3.55f),Quaternion.Euler(0,-90,0),log);
            Shelving(root,new Vector3(Left+.32f,0,2.6f),steel,log);
            Pallet(root,new Vector3(4.15f,0,4.85f),log);
            Extinguisher(root,new Vector3(Right-.06f,0,2.3f),black,log);
            Clock(root,new Vector3(.95f,3.35f,Back),log);
            log.AppendLine("Built the machine table (bench grinder, drill press), the maintenance bench, the ladder and the stores.");

            // ---------------------------------------------------------------- people and views
            var cameraPose=Group(root,"Bay camera",new Vector3(-1.0f,1.7f,1.25f));
            cameraPose.localRotation=Quaternion.LookRotation(new Vector3(-1.6f,1.85f,Back)-new Vector3(-1.0f,1.7f,1.25f));
            // Kuya Jouel by the maintenance bench, clear of every view of the work wall, facing the room.
            var guide=Group(root,"Kuya Jouel pose",new Vector3(2.05f,0,3.9f)); guide.localRotation=Quaternion.Euler(0,210,0);
            // Lord Overload's spot: on the floor right of the machine table, by the ladder, turned to the work and the room.
            var boss=Group(root,"Lord Overload pose",new Vector3(.75f,0,3.75f)); boss.localRotation=Quaternion.Euler(0,228,0);
            var jouel=Character(root,"Assets/_CircuiTrain/Prefabs/Characters/kuya_jouel.prefab","Kuya Jouel",guide,log);
            var lord=Character(root,"Assets/_CircuiTrain/Prefabs/Bosses/lord_overload.prefab","Lord Overload",boss,log);
            if(lord!=null) lord.SetActive(false);
            var anchors=root.gameObject.AddComponent<ResidentialHouse>();
            anchors.Configure(cameraPose,work,panelAnchor,lightA,lightB,null,guide,boss,jouel,lord);
            root.gameObject.AddComponent<FactoryBay>().Configure(anchors,box9,switchAt,lockout,feed,trayFrom,trayTo,rowFeed,tubes.ToArray(),lamps.ToArray(),spinners.ToArray(),pilots.ToArray(),tubeOn,tubeOff,pilotOn,pilotOff);
            log.AppendLine("Built "+RootName+" at "+Origin+" with "+root.GetComponentsInChildren<Renderer>(true).Length+" renderers.");
            Overlaps(root,scene,log);

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Validation/Factory");
            Capture(cameraPose.position,cameraPose.rotation,55,"Docs/Validation/Factory/factory-overview.png");
            Capture(root.TransformPoint(new Vector3(-2.0f,2.0f,3.7f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-2.0f,1.75f,Back))-root.TransformPoint(new Vector3(-2.0f,2.0f,3.7f))),55,"Docs/Validation/Factory/factory-work-wall.png");
            Capture(root.TransformPoint(new Vector3(3.6f,1.8f,-.6f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-1.5f,1.5f,3.8f))-root.TransformPoint(new Vector3(3.6f,1.8f,-.6f))),62,"Docs/Validation/Factory/factory-from-the-door.png");
            Capture(root.TransformPoint(new Vector3(-3.8f,1.5f,3.6f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-4.2f,1.3f,Back))-root.TransformPoint(new Vector3(-3.8f,1.5f,3.6f))),50,"Docs/Validation/Factory/factory-panel-corner.png");
            log.AppendLine("Previews: Docs/Validation/Factory/");
            File.WriteAllText(Report,log.ToString());
        }

        /// <summary>Warns about anything else in Main whose renderers reach into the bay.</summary>
        static void Overlaps(Transform root,UnityEngine.SceneManagement.Scene scene,StringBuilder log)
        {
            var bay=new Bounds(root.TransformPoint(new Vector3((Left+Right)*.5f,(Height+.4f)*.5f,(Front+Back)*.5f)),new Vector3(Right-Left+1,Height+.4f,Back-Front+1));
            int found=0;
            foreach(var other in scene.GetRootGameObjects()) {
                if(other.transform==root) continue;
                foreach(var r in other.GetComponentsInChildren<Renderer>(true))
                    if(r.bounds.Intersects(bay)) { if(found++<8) log.AppendLine("OVERLAP: "+other.name+" / "+r.name+" "+r.bounds.center); }
            }
            log.AppendLine(found==0 ? "Nothing else in Main reaches into the bay.":"OVERLAPS: "+found);
        }

        // ---------------------------------------------------------------- the shell's parts
        /// <summary>A side wall (x fixed) with openings along z: (centre, width, bottom, top).</summary>
        static void WallWithOpenings(Transform parent,string name,float x,List<(float centre,float width,float bottom,float top)> openings,Material material)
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
        /// <summary>A high steel-framed window on the left wall, its glass in three tilted panes, the sky beyond.</summary>
        static void HighWindow(Transform parent,Vector3 at,float width,float sill,float head,Material frame,Material glass,Material sky)
        {
            var window=Group(parent,"High window",at);
            Cube(window,"Sill",new Vector3(.05f,sill-.02f,0),new Vector3(.18f,.04f,width+.08f),frame);
            Cube(window,"Head",new Vector3(.0f,head+.02f,0),new Vector3(.16f,.04f,width+.08f),frame);
            foreach(float z in new[]{-width*.5f,0,width*.5f}) Cube(window,"Mullion",new Vector3(0,(sill+head)*.5f,z),new Vector3(.05f,head-sill,.04f),frame);
            for(int i=0;i<3;i++) {
                float y=sill+.16f+i*(head-sill-.2f)/2.5f;
                foreach(float side in new[]{-1f,1f}) {
                    var pane=Cube(window,"Pane",new Vector3(-.01f,y,side*width*.25f),new Vector3(.006f,.26f,width*.48f),glass);
                    pane.localRotation=Quaternion.Euler(0,0,25);
                }
            }
            Cube(window,"Sky",new Vector3(-(Wall+.4f),(sill+head)*.5f,0),new Vector3(.02f,head-sill+.5f,width+.5f),sky);
        }
        /// <summary>The roll-up steel door in the right wall, rolled up to <paramref name="open"/>: the yard and the sky beyond.</summary>
        static void RollUpDoor(Transform parent,Vector3 at,float width,float height,float open,Material slats,Material steel,Material yellow,Material sky,Material yard)
        {
            var door=Group(parent,"Roll-up door",at);
            var shutter=Lit("Fac_ShutterSlats",Color.white,.45f,ShutterTexture(Materials+"Fac_ShutterSlats.png"),new Vector2(1,(height-open)/.08f),.6f);
            Cube(door,"Shutter",new Vector3(.02f,(open+height)*.5f,0),new Vector3(.02f,height-open,width),shutter);
            Cube(door,"Bottom bar",new Vector3(.0f,open+.02f,0),new Vector3(.05f,.04f,width),steel);
            Cube(door,"Roll box",new Vector3(.12f,height+.18f,0),new Vector3(.32f,.32f,width+.2f),steel);
            foreach(float side in new[]{-1f,1f}) {
                Cube(door,"Guide rail",new Vector3(.0f,height*.5f,side*(width*.5f+.04f)),new Vector3(.08f,height,.06f),steel);
                Cube(door,"Bollard stripe",new Vector3(-.04f,.45f,side*(width*.5f+.04f)),new Vector3(.01f,.9f,.065f),yellow);
            }
            // Outside: the yard's concrete with its walkway line, pallets and a drum by the door, and across
            // the yard the next warehouse's corrugated wall with its own loading door, under the sky.
            Cube(door,"Yard",new Vector3(5.0f,-.04f,0),new Vector3(10f,.06f,16f),yard);
            Cube(door,"Walkway line",new Vector3(1.1f,-.006f,0),new Vector3(.10f,.012f,14f),Unlit("Fac_DaylitYellow",new Color(.96f,.78f,.16f)));
            var neighbour=Group(door,"Next warehouse",new Vector3(8.6f,0,0));
            Cube(neighbour,"Corrugated wall",new Vector3(0,3.0f,0),new Vector3(.3f,6f,20f),Unlit("Fac_NeighbourSiding",new Color(.74f,.80f,.86f),SidingTexture(Materials+"Fac_Siding.png"),new Vector2(1,40)));
            Cube(neighbour,"Plinth",new Vector3(-.17f,.45f,0),new Vector3(.06f,.9f,20f),Unlit("Fac_NeighbourPlinth",new Color(.66f,.65f,.62f)));
            var trim=Unlit("Fac_NeighbourTrim",new Color(.42f,.47f,.52f));
            Cube(neighbour,"Gutter",new Vector3(-.2f,5.95f,0),new Vector3(.18f,.14f,20.2f),trim);
            Cube(neighbour,"Loading door",new Vector3(-.16f,1.8f,1.6f),new Vector3(.04f,3.4f,3.0f),Unlit("Fac_NeighbourShutter",new Color(.86f,.86f,.88f),Materials+"Fac_ShutterSlats.png",new Vector2(1,3.4f/.08f)));
            foreach(float z in new[]{.05f,3.15f}) Cube(neighbour,"Door jamb",new Vector3(-.17f,1.8f,z),new Vector3(.05f,3.6f,.12f),trim);
            var glass=Unlit("Fac_NeighbourGlass",new Color(.30f,.38f,.46f));
            foreach(float z in new[]{-2.6f,-5.6f,5.4f}) {
                Cube(neighbour,"Window",new Vector3(-.16f,3.9f,z),new Vector3(.04f,.9f,1.6f),glass);
                Cube(neighbour,"Window sill",new Vector3(-.2f,3.42f,z),new Vector3(.08f,.05f,1.7f),trim);
            }
            var sign=Group(neighbour,"Warehouse sign",new Vector3(-.18f,4.9f,1.6f)); sign.localRotation=Quaternion.Euler(0,90,0);
            Text(sign,"WAREHOUSE 2",Vector3.zero,.06f,new Color(.20f,.26f,.32f),TextAnchor.MiddleCenter);
            var wood=Unlit("Fac_PalletWood",new Color(.66f,.52f,.34f));
            for(int i=0;i<3;i++) Cube(door,"Pallet",new Vector3(1.9f,.07f+i*.15f,-2.3f),new Vector3(1.0f,.13f,1.2f),wood);
            Cube(door,"Cartons on the pallets",new Vector3(1.9f,.7f,-2.3f),new Vector3(.9f,.5f,1.1f),Unlit("Fac_DaylitCarton",new Color(.72f,.58f,.40f)));
            Rod(door,"Drum",new Vector3(1.5f,.45f,2.2f),.58f,.9f,Unlit("Fac_DaylitDrum",new Color(.16f,.36f,.62f)),Vector3.zero);
            Cube(door,"Sky",new Vector3(16f,6f,0),new Vector3(.02f,16f,40f),sky);
        }
        /// <summary>A steel roof truss across the bay at <paramref name="z"/>: top and bottom chords and diagonal webs.</summary>
        static void Truss(Transform parent,float z,float span,Material steel)
        {
            var truss=Group(parent,"Roof truss",new Vector3(0,0,z));
            Cube(truss,"Bottom chord",new Vector3(0,Height-.02f,0),new Vector3(span,.08f,.10f),steel);
            Cube(truss,"Top chord",new Vector3(0,Height+.26f,0),new Vector3(span,.08f,.10f),steel);
            int panels=10; float step=span/panels;
            for(int i=0;i<panels;i++) {
                float x=Left+step*(i+.5f);
                var web=Cube(truss,"Web",new Vector3(x,Height+.12f,0),new Vector3(.04f,Mathf.Sqrt(.28f*.28f+step*step),.06f),steel);
                web.localRotation=Quaternion.Euler(0,0,(i%2==0 ? 1:-1)*Mathf.Atan2(step,.28f)*Mathf.Rad2Deg);
            }
        }
        static void Column(Transform parent,Vector3 at,float height,Material steel)
        {
            var column=Group(parent,"Steel column",at);
            Cube(column,"Flange near",new Vector3(0,height*.5f,-.09f),new Vector3(.20f,height,.02f),steel);
            Cube(column,"Flange far",new Vector3(0,height*.5f,.09f),new Vector3(.20f,height,.02f),steel);
            Cube(column,"Web",new Vector3(0,height*.5f,0),new Vector3(.02f,height,.18f),steel);
            Cube(column,"Base plate",new Vector3(0,.01f,0),new Vector3(.34f,.02f,.34f),steel);
        }

        // ---------------------------------------------------------------- the work wall's parts
        /// <summary>A ladder-type cable tray along the work wall on brackets, a few cables in it.</summary>
        static void CableTray(Transform root,Material galvanized,Material steel,Material flex,StringBuilder log)
        {
            var tray=Group(root,"Cable tray",new Vector3(0,TrayY,Back));
            float length=TrayTo-TrayFrom, mid=(TrayFrom+TrayTo)*.5f;
            const float w=.30f, side=.08f, gap=.06f;
            Cube(tray,"Rail near",new Vector3(mid,side*.5f,-gap-w),new Vector3(length,side,.012f),galvanized);
            Cube(tray,"Rail wall",new Vector3(mid,side*.5f,-gap),new Vector3(length,side,.012f),galvanized);
            for(float x=TrayFrom+.12f;x<TrayTo;x+=.25f) Cube(tray,"Rung",new Vector3(x,.008f,-gap-w*.5f),new Vector3(.03f,.016f,w),galvanized);
            for(float x=TrayFrom+.3f;x<TrayTo;x+=1.2f) {
                Cube(tray,"Bracket arm",new Vector3(x,-.02f,-gap-w*.5f),new Vector3(.04f,.04f,w+.08f),steel);
                Cube(tray,"Bracket post",new Vector3(x,-.08f,-.01f),new Vector3(.05f,.16f,.02f),steel);
            }
            var cable=Lit("Fac_PowerCable",new Color(.12f,.12f,.13f),.30f,null,Vector2.one);
            for(int i=0;i<3;i++) Rod(tray,"Cable",new Vector3(mid,.03f,-gap-.06f-i*.07f),.026f,length-.1f,i==1 ? flex:cable,new Vector3(0,0,90));
            log.AppendLine("Ran the cable tray along the work wall at "+TrayY+" m.");
        }
        /// <summary>The yellow-and-black keep-clear zone on the floor in front of the panel.</summary>
        static void HazardZone(Transform root,Vector3 centre,Vector2 size,Material hazard)
        {
            var zone=Group(root,"Panel keep-clear zone",centre);
            const float band=.08f;
            Cube(zone,"Stripe front",new Vector3(0,0,-size.y*.5f),new Vector3(size.x,.004f,band),hazard);
            Cube(zone,"Stripe left",new Vector3(-size.x*.5f,0,0),new Vector3(band,.004f,size.y),hazard);
            Cube(zone,"Stripe right",new Vector3(size.x*.5f,0,0),new Vector3(band,.004f,size.y),hazard);
        }
        static void Signs(Transform root,Material yellow,StringBuilder log)
        {
            var white=Lit("Fac_SignWhite",new Color(.97f,.96f,.92f),.25f,null,Vector2.one);
            var red=new Color(.78f,.10f,.08f); var ink=new Color(.10f,.10f,.12f); var green=new Color(.08f,.42f,.20f);
            // Over the lockout station.
            var loto=Group(root,"Lockout sign",new Vector3(LockoutX,1.86f,Back));
            Cube(loto,"Board",new Vector3(0,0,-.004f),new Vector3(.50f,.26f,.008f),white);
            Cube(loto,"Header",new Vector3(0,.088f,-.009f),new Vector3(.50f,.084f,.002f),yellow);
            Text(loto,"LOCKOUT / TAGOUT",new Vector3(0,.088f,-.011f),.0040f,ink,TextAnchor.MiddleCenter);
            Text(loto,"Patayin. Ikandado. Subukan.",new Vector3(0,.0f,-.009f),.0027f,ink,TextAnchor.MiddleCenter);
            Text(loto,"Switch off. Lock it. Prove it dead.",new Vector3(0,-.07f,-.009f),.0024f,red,TextAnchor.MiddleCenter);
            // The safety banner over the maintenance bench.
            var banner=Group(root,"Safety banner",new Vector3(2.55f,3.55f,Back));
            Cube(banner,"Banner",new Vector3(0,0,-.004f),new Vector3(2.2f,.42f,.008f),Lit("Fac_BannerGreen",new Color(.10f,.45f,.24f),.2f,null,Vector2.one));
            Text(banner,"KALIGTASAN MUNA",new Vector3(0,.06f,-.010f),.022f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(banner,"SAFETY FIRST · ZERO ACCIDENT",new Vector3(0,-.11f,-.010f),.011f,new Color(.98f,.88f,.40f),TextAnchor.MiddleCenter);
            // A danger sticker beside the panel and the bay's name over the door.
            var danger=Group(root,"Danger sign",new Vector3(PanelX-.42f,1.62f,Back));
            Cube(danger,"Board",new Vector3(0,0,-.003f),new Vector3(.22f,.30f,.006f),white);
            Cube(danger,"Header",new Vector3(0,.10f,-.007f),new Vector3(.22f,.08f,.002f),Lit("Fac_SignRed",red,.25f,null,Vector2.one));
            Text(danger,"DANGER",new Vector3(0,.10f,-.009f),.0030f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(danger,"230 V",new Vector3(0,.01f,-.007f),.0042f,ink,TextAnchor.MiddleCenter);
            Text(danger,"Mapanganib",new Vector3(0,-.07f,-.007f),.0021f,red,TextAnchor.MiddleCenter);
            var bay=Group(root,"Bay name",new Vector3(Right,3.75f,.45f)); bay.localRotation=Quaternion.Euler(0,90,0);
            Cube(bay,"Board",new Vector3(0,0,-.004f),new Vector3(1.6f,.26f,.008f),Lit("Fac_SignNavy",new Color(.10f,.16f,.30f),.25f,null,Vector2.one));
            Text(bay,"MAINTENANCE BAY 2",new Vector3(0,0,-.010f),.013f,new Color(.97f,.96f,.92f),TextAnchor.MiddleCenter);
            var arrow=Group(root,"Exit sign",new Vector3(Right,2.75f,2.05f)); arrow.localRotation=Quaternion.Euler(0,90,0);
            Cube(arrow,"Board",new Vector3(0,0,-.01f),new Vector3(.36f,.14f,.02f),Emissive("Fac_ExitGreen",green,1.4f));
            Text(arrow,"EXIT  →",new Vector3(0,0,-.022f),.0034f,new Color(.97f,.99f,.95f),TextAnchor.MiddleCenter);
            log.AppendLine("Put up the lockout sign, the safety banner, the danger sign, the bay's name and the exit sign.");
        }

        // ---------------------------------------------------------------- machines and furniture
        static void SteelTable(Transform table,float length,float depth,float height,Material top,Material frame)
        {
            Cube(table,"Top",new Vector3(0,height-.02f,0),new Vector3(length,.04f,depth),top);
            Cube(table,"Top edge",new Vector3(0,height-.06f,-depth*.5f+.01f),new Vector3(length,.05f,.02f),frame);
            foreach(float x in new[]{-length*.5f+.05f,length*.5f-.05f}) foreach(float z in new[]{-depth*.5f+.05f,depth*.5f-.05f}) {
                Cube(table,"Leg",new Vector3(x,(height-.04f)*.5f,z),new Vector3(.05f,height-.04f,.05f),frame);
                Cube(table,"Foot",new Vector3(x,.005f,z),new Vector3(.09f,.01f,.09f),frame);
            }
            Cube(table,"Shelf",new Vector3(0,.18f,0),new Vector3(length-.06f,.025f,depth-.06f),top);
            Cube(table,"Back rail",new Vector3(0,height-.22f,depth*.5f-.05f),new Vector3(length-.1f,.05f,.03f),frame);
        }
        /// <summary>A bench grinder: the motor between two wheels under their guards, on its foot, a switch and a pilot light at the front.</summary>
        static void BenchGrinder(Transform g,Material paint,Material steel,Material chrome,Material black,Material yellow,Material pilot,List<Transform> spinners,List<Renderer> pilots)
        {
            Cube(g,"Foot",new Vector3(0,.02f,0),new Vector3(.20f,.04f,.16f),paint);
            Cube(g,"Pedestal",new Vector3(0,.07f,0),new Vector3(.09f,.07f,.09f),paint);
            Rod(g,"Motor",new Vector3(0,.16f,0),.15f,.22f,paint,new Vector3(0,0,90));
            foreach(float side in new[]{-1f,1f}) {
                Rod(g,"Shaft",new Vector3(side*.15f,.16f,0),.018f,.08f,chrome,new Vector3(0,0,90));
                var spin=Group(g,"Wheel spin",new Vector3(side*.19f,.16f,0)); spin.localRotation=Quaternion.Euler(0,0,90);
                Rod(spin,"Wheel",Vector3.zero,.15f,.026f,Lit("Fac_GrindingWheel",side<0 ? new Color(.52f,.50f,.47f):new Color(.36f,.40f,.44f),.15f,null,Vector2.one),Vector3.zero);
                Cube(spin,"Wheel mark",new Vector3(.05f,.0f,0),new Vector3(.03f,.028f,.008f),black);
                spinners.Add(spin);
                Cube(g,"Guard top",new Vector3(side*.19f,.245f,0),new Vector3(.05f,.02f,.17f),paint);
                Cube(g,"Guard back",new Vector3(side*.19f,.17f,.085f),new Vector3(.05f,.17f,.02f),paint);
                Cube(g,"Guard side",new Vector3(side*.215f,.17f,.01f),new Vector3(.004f,.15f,.15f),paint);
                Cube(g,"Eye shield",new Vector3(side*.19f,.26f,-.08f),new Vector3(.08f,.06f,.004f),Lit("Fac_EyeShield",new Color(.78f,.86f,.88f),.9f,null,Vector2.one));
                Cube(g,"Tool rest",new Vector3(side*.19f,.11f,-.09f),new Vector3(.05f,.008f,.04f),steel);
            }
            Cube(g,"Switch plate",new Vector3(0,.05f,-.08f),new Vector3(.07f,.04f,.004f),yellow);
            var light=Cube(g,"Pilot light",new Vector3(.025f,.05f,-.083f),new Vector3(.012f,.012f,.004f),pilot); pilots.Add(light.GetComponent<Renderer>());
        }
        /// <summary>A bench drill press: base, column, table, head with its motor, the chuck under the quill and three feed handles.</summary>
        static void DrillPress(Transform d,Material paint,Material chrome,Material black,Material pilot,List<Transform> spinners,List<Renderer> pilots)
        {
            Cube(d,"Base",new Vector3(0,.02f,0),new Vector3(.24f,.04f,.32f),paint);
            Rod(d,"Column",new Vector3(0,.36f,.10f),.055f,.68f,chrome,Vector3.zero);
            Cube(d,"Table",new Vector3(0,.28f,-.02f),new Vector3(.20f,.02f,.20f),paint);
            Cube(d,"Table arm",new Vector3(0,.28f,.07f),new Vector3(.07f,.05f,.08f),paint);
            Cube(d,"Head",new Vector3(0,.62f,.02f),new Vector3(.16f,.16f,.26f),paint);
            Cube(d,"Belt cover",new Vector3(0,.72f,.04f),new Vector3(.17f,.05f,.32f),paint);
            Rod(d,"Motor",new Vector3(0,.63f,.20f),.12f,.16f,paint,Vector3.zero);
            Rod(d,"Quill",new Vector3(0,.50f,-.06f),.035f,.10f,chrome,Vector3.zero);
            var chuck=Group(d,"Chuck spin",new Vector3(0,.43f,-.06f));
            Rod(chuck,"Chuck",Vector3.zero,.03f,.05f,chrome,Vector3.zero);
            Cube(chuck,"Chuck key flat",new Vector3(.015f,0,0),new Vector3(.006f,.04f,.012f),black);
            Rod(chuck,"Bit",new Vector3(0,-.05f,0),.006f,.06f,chrome,Vector3.zero);
            spinners.Add(chuck);
            for(int i=0;i<3;i++) {
                var handle=Group(d,"Feed handle",new Vector3(.085f,.60f,-.02f)); handle.localRotation=Quaternion.Euler(i*120,0,0);
                Rod(handle,"Handle bar",new Vector3(0,.06f,0),.008f,.12f,chrome,Vector3.zero);
                Rod(handle,"Knob",new Vector3(0,.125f,0),.022f,.02f,black,Vector3.zero);
            }
            var light=Cube(d,"Pilot light",new Vector3(-.05f,.66f,-.111f),new Vector3(.012f,.012f,.004f),pilot); pilots.Add(light.GetComponent<Renderer>());
            Cube(d,"Switch",new Vector3(.03f,.66f,-.111f),new Vector3(.03f,.02f,.004f),black);
        }
        /// <summary>An aluminium A-frame step ladder, opened, for reaching the battens.</summary>
        static void StepLadder(Transform root,Vector3 at,Material aluminium,Material black)
        {
            var ladder=Group(root,"Step ladder",at);
            const float h=1.55f, spread=.30f;
            foreach(float side in new[]{-1f,1f}) {
                foreach(float lean in new[]{-1f,1f}) {
                    var rail=Cube(ladder,"Rail",new Vector3(side*.21f,h*.5f,lean*spread*.5f),new Vector3(.03f,h+.02f,.06f),aluminium);
                    rail.localRotation=Quaternion.Euler(lean*Mathf.Atan2(spread*.5f,h)*Mathf.Rad2Deg*-1,0,0);
                    Cube(ladder,"Foot",new Vector3(side*.21f,.015f,lean*spread),new Vector3(.04f,.03f,.08f),black);
                }
            }
            for(int i=1;i<=5;i++) {
                float y=i*h/6, z=-spread*(1-y/h);
                Cube(ladder,"Step",new Vector3(0,y,z),new Vector3(.40f,.025f,.09f),aluminium);
            }
            Cube(ladder,"Top cap",new Vector3(0,h+.02f,0),new Vector3(.46f,.04f,.14f),black);
        }
        /// <summary>A steel shelving unit against the left wall, with parts bins and spare battens.</summary>
        static void Shelving(Transform root,Vector3 at,Material steel,StringBuilder log)
        {
            var shelf=Group(root,"Parts shelving",at); shelf.localRotation=Quaternion.Euler(0,90,0);
            const float w=1.8f, d=.45f, h=2.0f;
            foreach(float x in new[]{-w*.5f,w*.5f}) foreach(float z in new[]{-d*.5f,d*.5f}) Cube(shelf,"Upright",new Vector3(x,h*.5f,z),new Vector3(.04f,h,.04f),steel);
            var bin=Lit("Fac_PartsBin",new Color(.12f,.32f,.65f),.4f,null,Vector2.one);
            var carton=Lit("Fac_Carton",new Color(.66f,.50f,.32f),.2f,null,Vector2.one);
            foreach(float y in new[]{.12f,.62f,1.12f,1.62f}) {
                Cube(shelf,"Shelf",new Vector3(0,y,0),new Vector3(w,.025f,d),steel);
                for(int i=0;i<5;i++) {
                    if(UnityEngine.Random.value<.25f) continue;
                    bool box=y>1.5f || UnityEngine.Random.value<.3f;
                    var size=box ? new Vector3(.30f,.22f,.32f):new Vector3(.26f,.14f,.36f);
                    Cube(shelf,box ? "Carton":"Parts bin",new Vector3(-w*.5f+.2f+i*.35f,y+.0125f+size.y*.5f,0),size,box ? carton:bin);
                }
            }
            log.AppendLine("Stocked the parts shelving.");
        }
        static void Pallet(Transform root,Vector3 at,StringBuilder log)
        {
            var pallet=Group(root,"Pallet of cartons",at);
            var wood=Lit("Fac_PalletWood",new Color(.62f,.48f,.32f),.2f,null,Vector2.one);
            var carton=Lit("Fac_Carton",new Color(.66f,.50f,.32f),.2f,null,Vector2.one);
            var tape=Lit("Fac_CartonTape",new Color(.82f,.70f,.45f),.4f,null,Vector2.one);
            for(int i=0;i<5;i++) Cube(pallet,"Deck board",new Vector3(-.5f+i*.25f,.13f,0),new Vector3(.14f,.02f,1.2f),wood);
            foreach(float z in new[]{-.55f,0,.55f}) Cube(pallet,"Stringer",new Vector3(0,.06f,z),new Vector3(1.0f,.10f,.10f),wood);
            for(int layer=0;layer<3;layer++) for(int i=0;i<2;i++) for(int j=0;j<3;j++) {
                if(layer==2 && (i+j)%2==1) continue;
                var c=Cube(pallet,"Carton",new Vector3(-.24f+i*.48f,.14f+.16f+layer*.32f,-.38f+j*.38f),new Vector3(.46f,.31f,.36f),carton);
                c.localRotation=Quaternion.Euler(0,UnityEngine.Random.Range(-2f,2f),0);
                Cube(c,"Tape",new Vector3(0,.5f,0),new Vector3(.18f,.01f,1.01f),tape);
            }
            log.AppendLine("Stacked a pallet of cartons.");
        }
        static void Extinguisher(Transform root,Vector3 at,Material black,StringBuilder log)
        {
            var ext=Group(root,"Fire extinguisher",at); ext.localRotation=Quaternion.Euler(0,90,0);
            var red=Lit("Fac_ExtinguisherRed",new Color(.80f,.08f,.06f),.6f,null,Vector2.one,.2f);
            Rod(ext,"Cylinder",new Vector3(0,.58f,-.10f),.15f,.46f,red,Vector3.zero);
            Rod(ext,"Valve",new Vector3(0,.85f,-.10f),.04f,.08f,black,Vector3.zero);
            Cube(ext,"Handle",new Vector3(0,.90f,-.10f),new Vector3(.03f,.015f,.12f),black);
            Rod(ext,"Hose",new Vector3(.06f,.66f,-.10f),.014f,.36f,black,new Vector3(0,0,8));
            Cube(ext,"Bracket",new Vector3(0,.62f,-.015f),new Vector3(.08f,.10f,.03f),black);
            Cube(ext,"Sign",new Vector3(0,1.25f,-.004f),new Vector3(.26f,.26f,.008f),red);
            Text(ext,"FIRE",new Vector3(0,1.28f,-.01f),.0034f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(ext,"EXTINGUISHER",new Vector3(0,1.21f,-.01f),.0020f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            log.AppendLine("Hung the fire extinguisher by the door.");
        }
        static void Clock(Transform root,Vector3 at,StringBuilder log)
        {
            var clock=Group(root,"Wall clock",at);
            var face=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockFace.mat");
            var rim=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockRim.mat");
            var hands=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockHands.mat");
            if(rim!=null) Disc(clock,"Clock rim",new Vector3(0,0,-.022f),.36f,.044f,rim);
            if(face!=null) { var q=GameObject.CreatePrimitive(PrimitiveType.Quad); q.name="Clock face"; UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(clock,false); q.transform.localPosition=new Vector3(0,0,-.0445f); q.transform.localScale=new Vector3(.32f,.32f,1); q.GetComponent<Renderer>().sharedMaterial=face; }
            if(hands!=null)
                // Twenty past three: the afternoon, when the line's lights go dark.
                foreach(var (name,deg,len,w) in new[]{("Hour hand",(3+20/60f)/12f*360f,.08f,.009f),("Minute hand",20/60f*360f,.125f,.006f)}) {
                    var pivot=Group(clock,name,new Vector3(0,0,-.047f)); pivot.localRotation=Quaternion.Euler(0,0,-deg);
                    Cube(pivot,name+" blade",new Vector3(0,len*.5f-.012f,0),new Vector3(w,len,.0015f),hands);
                }
            log.AppendLine("Hung the wall clock.");
        }
        /// <summary>A battery LED work light on a tripod, aimed at <paramref name="aim"/> (bay space).</summary>
        static void WorkLight(Transform root,Vector3 at,Vector3 aim,Material black,Material yellow,Material chrome,Transform lights,StringBuilder log)
        {
            var stand=Group(root,"Work light",at);
            const float h=1.75f;
            for(int i=0;i<3;i++) {
                var leg=Group(stand,"Tripod leg",new Vector3(0,.55f,0)); leg.localRotation=Quaternion.Euler(0,i*120,0);
                var bar=Rod(leg,"Leg",new Vector3(0,-.27f,.13f),.016f,.6f,chrome,Vector3.zero); bar.localRotation=Quaternion.Euler(-26,0,0);
            }
            Rod(stand,"Mast",new Vector3(0,(h+.55f)*.5f,0),.022f,h-.55f,chrome,Vector3.zero);
            var head=Group(stand,"Lamp head",new Vector3(0,h,0));
            var dir=root.TransformPoint(aim)-stand.TransformPoint(new Vector3(0,h,0));
            head.rotation=Quaternion.LookRotation(dir);
            Cube(head,"Housing",new Vector3(0,0,-.02f),new Vector3(.24f,.18f,.06f),yellow);
            Cube(head,"Lens",new Vector3(0,0,.012f),new Vector3(.20f,.14f,.006f),Emissive("Fac_WorkLightLens",new Color(1f,.97f,.90f),1.2f));
            Cube(head,"Battery",new Vector3(0,-.13f,-.03f),new Vector3(.12f,.06f,.08f),black);
            var light=new GameObject("Work light beam").AddComponent<Light>(); light.transform.SetParent(head,false);
            light.transform.localPosition=new Vector3(0,0,.05f); light.type=LightType.Spot; light.spotAngle=80; light.range=7; light.intensity=.8f;
            light.color=new Color(1f,.97f,.92f); light.shadows=LightShadows.Soft; light.shadowStrength=.5f;
            log.AppendLine("Set up the battery work light on its tripod.");
        }

        // ---------------------------------------------------------------- textures
        /// <summary>Painted hollow blocks: 40 x 20 cm in running bond, faint mortar joints under the paint.</summary>
        static string BlockTexture(string path)
        {
            const int w=512, h=512;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                // Two block widths across and four courses up: 0.8 x 0.8 m per tile.
                float v=(float)y/h*4, course=Mathf.Floor(v), fv=v-course;
                float u=(float)x/w*2+(course%2==0 ? 0:.5f), fu=u-Mathf.Floor(u);
                float edge=Mathf.Min(Mathf.Min(fu,1-fu)*2,Mathf.Min(fv,1-fv));
                float joint=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.03f,edge));
                float grain=.96f+Mathf.PerlinNoise(x*.12f,y*.12f)*.05f+(Mathf.PerlinNoise(x*.9f,y*.9f)>.78f ? -.03f:0);
                float shade=Mathf.Lerp(.86f,1f,joint)*grain;
                p[y*w+x]=new Color(shade,shade,shade);
            }
            return SaveTexture(path,p,w,h,512,true);
        }
        /// <summary>Green-grey epoxy floor paint, mottled, with a few tyre scuffs.</summary>
        static string FloorTexture(string path)
        {
            const int size=512;
            var p=new Color[size*size];
            var baseColor=new Color(.47f,.55f,.52f);
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float mottle=Mathf.PerlinNoise(x*.02f,y*.02f)*.08f+Mathf.PerlinNoise(x*.15f,y*.15f)*.04f;
                float scuff=Mathf.Clamp01(Mathf.PerlinNoise(x*.006f+3,y*.06f)*1.6f-1.05f)*.25f;
                var c=baseColor*(.93f+mottle)*(1-scuff);
                c.a=1; p[y*size+x]=c;
            }
            return SaveTexture(path,p,size,size,512,true);
        }
        /// <summary>Corrugated roof sheet from below: soft light-and-shade ribs, every 7.5 cm.</summary>
        static string RoofTexture(string path)
        {
            const int w=256, h=64;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float rib=Mathf.Sin((float)x/w*16*Mathf.PI*2)*.5f+.5f;
                float shade=Mathf.Lerp(.42f,.62f,rib)*(.97f+Mathf.PerlinNoise(x*.3f,y*.3f)*.05f);
                p[y*w+x]=new Color(shade,shade*1.01f,shade*1.03f);
            }
            return SaveTexture(path,p,w,h,256,true);
        }
        static string HazardTexture(string path)
        {
            const int w=256, h=64;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                bool yellowBand=((x+y)/32)%2==0;
                p[y*w+x]=yellowBand ? new Color(.98f,.78f,.08f):new Color(.08f,.08f,.09f);
            }
            return SaveTexture(path,p,w,h,256,true);
        }
        static string ShutterTexture(string path)
        {
            const int w=64, h=64;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float v=(float)y/h;
                float shade=v<.12f ? .55f:v<.2f ? .92f:Mathf.Lerp(.80f,.70f,(v-.2f)/.8f);
                p[y*w+x]=new Color(shade,shade,shade*1.02f);
            }
            return SaveTexture(path,p,w,h,64,true);
        }
        /// <summary>Daylight sky: deep blue overhead fading to a pale haze at the horizon (bottom).</summary>
        static string SkyTexture(string path)
        {
            const int w=4, h=128;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) {
                float v=(float)y/(h-1);
                var c=Color.Lerp(new Color(.88f,.92f,.97f),new Color(.46f,.66f,.92f),Mathf.SmoothStep(0,1,v));
                for(int x=0;x<w;x++) p[y*w+x]=c;
            }
            return SaveTexture(path,p,w,h,128,false);
        }
        /// <summary>Yard concrete: a little mottling and saw-cut joints between the slabs.</summary>
        static string YardTexture(string path)
        {
            const int w=256, h=256;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float n=Mathf.PerlinNoise(x*.06f,y*.06f)*.05f+Mathf.PerlinNoise(x*.31f+7,y*.31f+3)*.03f;
                bool joint=x%128<2 || y%128<2;
                float shade=joint ? .58f:.74f+n;
                p[y*w+x]=new Color(shade,shade*.99f,shade*.96f);
            }
            return SaveTexture(path,p,w,h,256,true);
        }
        /// <summary>Corrugated siding: ribs across the texture's width, lit from one side.</summary>
        static string SidingTexture(string path)
        {
            const int w=4, h=32;
            var p=new Color[w*h];
            for(int y=0;y<h;y++) {
                float shade=.82f+.16f*Mathf.Sin((float)y/h*Mathf.PI*2);
                for(int x=0;x<w;x++) p[y*w+x]=new Color(shade,shade,shade);
            }
            return SaveTexture(path,p,w,h,32,true);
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
            var bounds=new Bounds(go.transform.position,Vector3.zero);
            foreach(var r in go.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
            log.AppendLine("Placed "+prop+": size "+bounds.size.ToString("F2")+", centre "+parent.InverseTransformPoint(bounds.center).ToString("F2"));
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
        static Material Lit(string name,Color color,float smoothness,string baseMap,Vector2 tiling,float metallic=0)
        {
            string path=Materials+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
            m.color=color; m.SetFloat("_Smoothness",smoothness); m.SetFloat("_Metallic",metallic);
            var tex=baseMap!=null ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap):null;
            m.SetTexture("_BaseMap",tex); m.SetTexture("_MainTex",tex);
            m.SetTextureScale("_BaseMap",tiling); m.SetTextureScale("_MainTex",tiling);
            m.SetTexture("_BumpMap",null); m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor",Color.black);
            EditorUtility.SetDirty(m); return m;
        }
        /// <summary>A lit surface that glows: battens, pilot lights, the work light and the exit sign.</summary>
        static Material Emissive(string name,Color color,float intensity)
        {
            var m=Lit(name,color,.85f,null,Vector2.one);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*intensity);
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m); return m;
        }
        static Material Unlit(string name,Color color) => Unlit(name,color,null,Vector2.one);
        static Material Unlit(string name,Color color,string baseMap,Vector2 tiling)
        {
            string path=Materials+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m,path); }
            m.color=color;
            var tex=baseMap!=null ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap):null;
            m.SetTexture("_BaseMap",tex); m.SetTextureScale("_BaseMap",tiling);
            EditorUtility.SetDirty(m); return m;
        }
        /// <summary>Renders a view of the saved scene to a PNG, for review without entering Play Mode.</summary>
        static void Capture(Vector3 position,Quaternion rotation,float field,string path)
        {
            var go=new GameObject("Bay preview camera") {hideFlags=HideFlags.HideAndDontSave};
            try {
                var camera=go.AddComponent<Camera>(); camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=field;
                camera.nearClipPlane=.03f; camera.farClipPlane=60; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.2f,.22f,.25f);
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
