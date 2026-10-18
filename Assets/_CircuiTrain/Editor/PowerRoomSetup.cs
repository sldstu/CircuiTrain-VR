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
    /// Builds Location 5's low-voltage distribution room in the power plant, in the saved Main, beyond
    /// the factory bay: a block-walled room with switchgear along one wall and, on the work wall,
    /// distribution panel DP-1 with its wireway, the parts tray of spare breakers, the lockout station,
    /// outlet C over the dehumidifier and the exhaust fan high on the wall, with their conduits. Through
    /// the barred window, the transformer yard behind its fence and the plant beyond. The fixture builds
    /// the panel's inside, outlet C and the wires at runtime. It only ever replaces its own root
    /// ("Power Plant Distribution Room"); everything else in Main is untouched. Main is backed up before
    /// the save. Request file: Temp/circuitrain-power-setup.request (report in
    /// Temp/circuitrain-power-setup.txt, preview renders in Docs/Validation/Power/).
    /// </summary>
    [InitializeOnLoad]
    public static class PowerRoomSetup
    {
        const string Request="Temp/circuitrain-power-setup.request";
        const string Report="Temp/circuitrain-power-setup.txt";
        const string RootName="Power Plant Distribution Room";
        const string Art="Assets/_CircuiTrain/Art/Environment/PowerPlant/";
        const string Props=Art+"Optimized/";
        const string FactoryProps="Assets/_CircuiTrain/Art/Environment/IndustrialFactory/Optimized/";
        const string FactoryMaterials="Assets/_CircuiTrain/Art/Environment/IndustrialFactory/Materials/";
        const string Materials=Art+"Materials/";
        const string HouseMaterials="Assets/_CircuiTrain/Art/Environment/ResidentialHouse/Materials/";
        public static readonly Vector3 Origin=new Vector3(70,0,0);
        // Room interior, in the room's local frame: x across, z away from the camera, y up.
        const float Left=-4.0f, Right=4.0f, Front=-1.2f, Back=4.6f, Height=3.4f, Wall=.15f, Dado=1.1f;
        // The work wall: panel DP-1 and its wireway, the tray, the lockout station, outlet C and the exhaust fan.
        const float PanelX=-1.6f, PanelY=1.45f, WirewayX=PanelX+.31f, WirewayTop=PanelY+.25f, WirewayBottom=PanelY-.25f;
        const float TrayX=-.95f, TrayY=1.02f, LockoutX=-2.62f, LockoutY=1.0f;
        const float OutletX=.35f, OutletY=1.0f, FanX=1.55f, FanY=2.55f, FanBoxX=.92f, RunHigh=2.55f, RunLow=.72f;
        const float WindowFrom=2.35f, WindowTo=3.65f, Sill=1.05f, Head=2.30f;
        /// <summary>The optimized lockout station's board faces the prop's -X; this turns it to the room.</summary>
        const float LockoutYaw=-90;

        static PowerRoomSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Build(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Location 5/Build Power Room")]
        public static void Build()
        {
            var host=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(host==null || host.gameObject.scene.path!=TrainingShellMigration.MainPath || host.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save the authored Main before building the power room.");
            var scene=host.gameObject.scene;
            UnityEngine.Random.InitState(5);
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-power-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var log=new StringBuilder("SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\n");

            Directory.CreateDirectory(Materials);
            float width=Right-Left, depth=Back-Front, cx=(Left+Right)*.5f, cz=(Front+Back)*.5f;
            string blockTexture=FactoryMaterials+"Fac_HollowBlock.png", floorTexture=FactoryMaterials+"Fac_EpoxyFloor.png", skyTexture=FactoryMaterials+"Fac_Sky.png";
            var block=Lit("Pwr_PaintedBlock",new Color(.88f,.87f,.82f),.12f,blockTexture,new Vector2(width/1.6f,Height/.8f));
            var dado=Lit("Pwr_DadoGrey",new Color(.40f,.46f,.53f),.20f,blockTexture,new Vector2(width/1.6f,Dado/.8f));
            var floor=Lit("Pwr_Floor",new Color(.78f,.80f,.84f),.40f,floorTexture,new Vector2(width/2.5f,depth/2.5f));
            var ceiling=Lit("Pwr_Ceiling",new Color(.80f,.80f,.78f),.10f,null,Vector2.one);
            var steel=Lit("Pwr_StructuralSteel",new Color(.24f,.30f,.36f),.35f,null,Vector2.one,.5f);
            var galvanized=Lit("Pwr_Galvanized",new Color(.72f,.74f,.75f),.55f,null,Vector2.one,.75f);
            var emt=Lit("Pwr_EmtConduit",new Color(.78f,.80f,.81f),.62f,null,Vector2.one,.85f);
            var yellow=Lit("Pwr_SafetyYellow",new Color(.98f,.78f,.08f),.4f,null,Vector2.one);
            var black=Lit("Pwr_BlackPlastic",new Color(.05f,.05f,.06f),.40f,null,Vector2.one);
            var rubber=Lit("Pwr_RubberMat",new Color(.07f,.07f,.08f),.15f,null,Vector2.one);
            var chrome=Lit("Pwr_Chrome",new Color(.80f,.81f,.83f),.85f,null,Vector2.one,.9f);
            var cream=Lit("Pwr_ApplianceCream",new Color(.90f,.89f,.84f),.45f,null,Vector2.one);
            var sky=Unlit("Pwr_Sky",Color.white,skyTexture,Vector2.one);

            var old=GameObject.Find(RootName);
            if(old!=null) UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject(RootName).transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,scene);
            root.position=Origin;

            // ---------------------------------------------------------------- shell
            var shell=Group(root,"Room shell",Vector3.zero);
            Cube(shell,"Floor",new Vector3(cx,-.05f,cz),new Vector3(width,.1f,depth),floor);
            Cube(shell,"Ceiling",new Vector3(cx,Height+.05f,cz),new Vector3(width+2*Wall,.1f,depth+2*Wall),ceiling);
            Cube(shell,"Front wall",new Vector3(cx,Height*.5f,Front-Wall*.5f),new Vector3(width+2*Wall,Height,Wall),block);
            Cube(shell,"Left wall",new Vector3(Left-Wall*.5f,Height*.5f,cz),new Vector3(Wall,Height,depth),block);
            Cube(shell,"Right wall",new Vector3(Right+Wall*.5f,Height*.5f,cz),new Vector3(Wall,Height,depth),block);
            // The work wall, with the barred window toward its right end.
            float wz=Back+Wall*.5f;
            Cube(shell,"Back wall (left)",new Vector3((Left-Wall+WindowFrom)*.5f,Height*.5f,wz),new Vector3(WindowFrom-Left+Wall,Height,Wall),block);
            Cube(shell,"Back wall (right)",new Vector3((WindowTo+Right+Wall)*.5f,Height*.5f,wz),new Vector3(Right+Wall-WindowTo,Height,Wall),block);
            Cube(shell,"Back wall (below window)",new Vector3((WindowFrom+WindowTo)*.5f,Sill*.5f,wz),new Vector3(WindowTo-WindowFrom,Sill,Wall),block);
            Cube(shell,"Back wall (above window)",new Vector3((WindowFrom+WindowTo)*.5f,(Head+Height)*.5f,wz),new Vector3(WindowTo-WindowFrom,Height-Head,Wall),block);
            var bands=Group(shell,"Painted dado",Vector3.zero);
            Cube(bands,"Dado back (left)",new Vector3((Left+WindowFrom)*.5f,Dado*.5f,Back-.004f),new Vector3(WindowFrom-Left,Dado,.008f),dado);
            Cube(bands,"Dado back (under window)",new Vector3((WindowFrom+WindowTo)*.5f,Dado*.5f,Back-.004f),new Vector3(WindowTo-WindowFrom,Dado,.008f),dado);
            Cube(bands,"Dado back (right)",new Vector3((WindowTo+Right)*.5f,Dado*.5f,Back-.004f),new Vector3(Right-WindowTo,Dado,.008f),dado);
            Cube(bands,"Dado left",new Vector3(Left+.004f,Dado*.5f,cz),new Vector3(.008f,Dado,depth),dado);
            Cube(bands,"Dado right",new Vector3(Right-.004f,Dado*.5f,cz),new Vector3(.008f,Dado,depth),dado);
            Cube(bands,"Dado front",new Vector3(cx,Dado*.5f,Front+.004f),new Vector3(width,Dado,.008f),dado);
            Cube(bands,"Dado line",new Vector3((Left+WindowFrom)*.5f,Dado,Back-.006f),new Vector3(WindowFrom-Left,.035f,.012f),yellow);
            Cube(bands,"Dado line (right)",new Vector3((WindowTo+Right)*.5f,Dado,Back-.006f),new Vector3(Right-WindowTo,.035f,.012f),yellow);
            // A steel door in the right wall, shut: the way in from the turbine hall.
            var door=Group(shell,"Steel door",new Vector3(Right-.006f,0,.6f)); door.localRotation=Quaternion.Euler(0,-90,0);
            Cube(door,"Door leaf",new Vector3(0,1.05f,0),new Vector3(.95f,2.1f,.01f),Lit("Pwr_DoorGrey",new Color(.46f,.52f,.56f),.35f,null,Vector2.one,.4f));
            Cube(door,"Frame top",new Vector3(0,2.13f,-.006f),new Vector3(1.05f,.06f,.012f),steel);
            foreach(float x in new[]{-.5f,.5f}) Cube(door,"Frame side",new Vector3(x,1.07f,-.006f),new Vector3(.05f,2.14f,.012f),steel);
            Cube(door,"Push bar",new Vector3(0,1.0f,-.03f),new Vector3(.7f,.04f,.04f),chrome);
            var notice=Group(door,"Door notice",new Vector3(0,1.55f,-.012f));
            Cube(notice,"Board",Vector3.zero,new Vector3(.42f,.28f,.004f),Lit("Pwr_SignWhite",new Color(.97f,.96f,.92f),.25f,null,Vector2.one));
            Cube(notice,"Header",new Vector3(0,.09f,-.003f),new Vector3(.42f,.08f,.002f),Lit("Pwr_SignRed",new Color(.78f,.10f,.08f),.25f,null,Vector2.one));
            Text(notice,"DANGER",new Vector3(0,.09f,-.005f),.0034f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(notice,"AUTHORIZED PERSONNEL ONLY",new Vector3(0,.0f,-.004f),.0019f,new Color(.1f,.1f,.12f),TextAnchor.MiddleCenter);
            Text(notice,"Bawal pumasok ang hindi awtorisado",new Vector3(0,-.07f,-.004f),.0016f,new Color(.78f,.10f,.08f),TextAnchor.MiddleCenter);
            log.AppendLine("Built the shell: "+width+" x "+depth+" m, "+Height+" m high.");

            // ---------------------------------------------------------------- the window and the yard beyond it
            Window(shell,galvanized,steel);
            Yard(root,sky,galvanized,log);

            // ---------------------------------------------------------------- lights
            var tubeOn=Emissive("Pwr_BattenTubeOn",new Color(.97f,.99f,1f),1.5f);
            var tubeOff=Lit("Pwr_BattenTubeOff",new Color(.86f,.87f,.86f),.70f,null,Vector2.one);
            var battenWhite=Lit("Pwr_BattenBody",new Color(.93f,.93f,.91f),.50f,null,Vector2.one,.2f);
            var lights=Group(root,"Room lights",Vector3.zero);
            var tubes=new List<Renderer>(); var lamps=new List<Light>();
            foreach(float x in new[]{-1.6f,1.6f}) {
                var batten=Group(lights,"Ceiling batten",new Vector3(x,Height-.04f,2.0f));
                Cube(batten,"Channel",new Vector3(0,.0f,0),new Vector3(1.24f,.05f,.10f),battenWhite);
                var tube=Rod(batten,"Tube",new Vector3(0,-.035f,0),.032f,1.18f,tubeOn,new Vector3(0,0,90)); tubes.Add(tube.GetComponent<Renderer>());
                var lamp=new GameObject("Batten light").AddComponent<Light>(); lamp.transform.SetParent(batten,false);
                lamp.transform.localPosition=new Vector3(0,-.3f,0); lamp.type=LightType.Point; lamp.range=6.5f; lamp.intensity=1.0f;
                lamp.color=new Color(.96f,.98f,1f); lamp.shadows=x<0 ? LightShadows.Soft:LightShadows.None; lamp.shadowStrength=.45f; lamps.Add(lamp);
            }
            // The battery emergency light over the door: it comes on when circuit 1 goes dark.
            var emergency=Group(lights,"Emergency light",new Vector3(Right-.03f,2.45f,.6f)); emergency.localRotation=Quaternion.Euler(0,-90,0);
            Cube(emergency,"Body",new Vector3(0,0,-.05f),new Vector3(.36f,.14f,.10f),Lit("Pwr_EmergencyWhite",new Color(.92f,.92f,.90f),.4f,null,Vector2.one));
            var lens=Cube(emergency,"Indicator lens",new Vector3(0,.02f,-.101f),new Vector3(.12f,.03f,.004f),tubeOff);
            foreach(float x in new[]{-.12f,.12f}) {
                var head=Group(emergency,"Lamp head",new Vector3(x,-.08f,-.10f)); head.localRotation=Quaternion.Euler(30,x<0 ? -20:20,0);
                Rod(head,"Head",new Vector3(0,0,-.03f),.07f,.06f,yellow,new Vector3(90,0,0));
            }
            var emergencyLamp=new GameObject("Emergency beam").AddComponent<Light>(); emergencyLamp.transform.SetParent(emergency,false);
            emergencyLamp.transform.localPosition=new Vector3(0,-.15f,-.4f); emergencyLamp.transform.localRotation=Quaternion.Euler(28,0,0);
            emergencyLamp.type=LightType.Spot; emergencyLamp.spotAngle=110; emergencyLamp.range=9; emergencyLamp.intensity=1.6f; emergencyLamp.color=new Color(1f,.96f,.88f);
            emergencyLamp.shadows=LightShadows.None; emergencyLamp.enabled=false;
            var day=new GameObject("Window daylight").AddComponent<Light>(); day.transform.SetParent(lights,false);
            day.transform.localPosition=new Vector3((WindowFrom+WindowTo)*.5f,2.1f,Back+.3f); day.transform.localRotation=Quaternion.Euler(30,190,0);
            day.type=LightType.Spot; day.spotAngle=95; day.range=9; day.intensity=2.4f; day.color=new Color(1f,.95f,.86f); day.shadows=LightShadows.Soft; day.shadowStrength=.4f;
            log.AppendLine("Hung two ceiling battens on circuit 1, the emergency light and the window's daylight.");

            // ---------------------------------------------------------------- the work wall
            var wallFrame=Quaternion.LookRotation(Vector3.up,Vector3.back);
            var work=Group(root,"Work wall",new Vector3(-.6f,0,Back)); work.localRotation=wallFrame;
            var panelAnchor=Group(root,"Panel DP-1 anchor",new Vector3(PanelX,PanelY,Back)); panelAnchor.localRotation=wallFrame;
            var outletC=Group(root,"Outlet C anchor",new Vector3(OutletX,OutletY,Back)); outletC.localRotation=wallFrame;
            var tray=Group(root,"Parts tray anchor",new Vector3(TrayX,TrayY,Back)); tray.localRotation=wallFrame;
            var fanBox=Group(root,"Fan box anchor",new Vector3(FanBoxX,FanY,Back)); fanBox.localRotation=wallFrame;
            // Conduit: the incoming feeder and circuit 1 up from the panel's top; circuit 5 from the wireway's
            // top up and along to the fan's box; circuit 3 from the wireway's bottom down, along and up into outlet C.
            const float off=.035f;
            var fanRun=new[]{new Vector3(WirewayX,WirewayTop,Back-off),new Vector3(WirewayX,RunHigh,Back-off),new Vector3(FanBoxX-.07f,RunHigh,Back-off)};
            var outletRun=new[]{new Vector3(WirewayX,WirewayBottom,Back-off),new Vector3(WirewayX,RunLow,Back-off),new Vector3(OutletX,RunLow,Back-off),new Vector3(OutletX,OutletY-.06f,Back-off)};
            ConduitRun(root,"Circuit 5 conduit (to the fan)",fanRun,emt);
            ConduitRun(root,"Circuit 3 conduit (to outlet C)",outletRun,emt);
            ConduitRun(root,"Incoming feeder",new[]{new Vector3(PanelX-.12f,PanelY+.33f,Back-.045f),new Vector3(PanelX-.12f,Height,Back-.045f)},emt,.05f);
            ConduitRun(root,"Circuit 1 conduit (to the lights)",new[]{new Vector3(PanelX+.05f,PanelY+.33f,Back-off),new Vector3(PanelX+.05f,Height-.02f,Back-off),new Vector3(PanelX+.05f,Height-.02f,2.0f),new Vector3(-1.6f,Height-.02f,2.0f)},emt);
            // The fan's terminal box and the exhaust fan through the wall.
            var fanTerminal=Group(fanBox,"Fan terminal box",Vector3.zero);
            Cube(fanTerminal,"Box",new Vector3(0,.03f,0),new Vector3(.11f,.06f,.11f),galvanized);
            Cube(fanTerminal,"Lid",new Vector3(0,.061f,0),new Vector3(.115f,.003f,.115f),galvanized);
            var rotor=ExhaustFan(root,new Vector3(FanX,FanY,Back),galvanized,steel,black,log);
            // Flexible cord from the fan's box into the fan's motor.
            Rod(root,"Fan cord",new Vector3((FanBoxX+FanX-.3f)*.5f+.03f,FanY,Back-.04f),.012f,FanX-.3f-FanBoxX-.02f,black,new Vector3(0,0,90));
            // The parts tray: a small steel shelf; the spare breakers on it are the fixture's.
            var shelf=Group(root,"Parts tray shelf",new Vector3(TrayX,TrayY,Back));
            Cube(shelf,"Shelf",new Vector3(0,-.01f,-.08f),new Vector3(.36f,.02f,.16f),galvanized);
            Cube(shelf,"Lip",new Vector3(0,.02f,-.158f),new Vector3(.36f,.05f,.006f),galvanized);
            foreach(float x in new[]{-.15f,.15f}) Cube(shelf,"Bracket",new Vector3(x,-.06f,-.05f),new Vector3(.02f,.10f,.10f),steel);
            Text(shelf,"SPARE BREAKERS",new Vector3(0,.022f,-.162f),.0022f,new Color(.1f,.1f,.12f),TextAnchor.MiddleCenter);
            var lockout=PlaceAt(root,FactoryProps+"lockout_station.glb","lockout_station",new Vector3(LockoutX,LockoutY,Back-.045f),Quaternion.Euler(0,LockoutYaw,0),1,log);
            // The rubber insulating mat in front of the panel and the keep-clear lines round it.
            Cube(root,"Insulating mat",new Vector3(PanelX+.15f,.006f,Back-.55f),new Vector3(1.3f,.012f,.9f),rubber);
            Cube(root,"Mat edge",new Vector3(PanelX+.15f,.013f,Back-1.0f),new Vector3(1.3f,.002f,.03f),yellow);
            Signs(root,yellow,log);

            // ---------------------------------------------------------------- the dehumidifier on outlet C
            var dryer=Group(root,"Dehumidifier",new Vector3(OutletX+.42f,0,Back-.30f)); dryer.localRotation=Quaternion.Euler(0,-12,0);
            Cube(dryer,"Body",new Vector3(0,.33f,0),new Vector3(.40f,.62f,.30f),cream);
            Cube(dryer,"Top grille",new Vector3(0,.645f,.02f),new Vector3(.34f,.01f,.20f),Lit("Pwr_Grille",new Color(.30f,.31f,.32f),.3f,null,Vector2.one));
            Cube(dryer,"Water tank",new Vector3(0,.16f,-.151f),new Vector3(.32f,.22f,.004f),Lit("Pwr_TankBlue",new Color(.55f,.68f,.80f),.6f,null,Vector2.one));
            Cube(dryer,"Control strip",new Vector3(0,.56f,-.151f),new Vector3(.30f,.06f,.004f),Lit("Pwr_ControlGrey",new Color(.20f,.21f,.22f),.5f,null,Vector2.one));
            var pilotOn=Emissive("Pwr_PilotOn",new Color(.20f,1f,.35f),3f);
            var pilotOff=Lit("Pwr_PilotOff",new Color(.06f,.14f,.07f),.6f,null,Vector2.one);
            var pilot=Cube(dryer,"Pilot light",new Vector3(.10f,.56f,-.154f),new Vector3(.016f,.016f,.004f),pilotOn);
            Text(dryer,"DRY 1",new Vector3(-.06f,.56f,-.155f),.0018f,new Color(.85f,.88f,.9f),TextAnchor.MiddleCenter);
            foreach(float x in new[]{-.15f,.15f}) foreach(float z in new[]{-.11f,.11f}) Rod(dryer,"Castor",new Vector3(x,.02f,z),.04f,.04f,black,new Vector3(0,0,90));
            var plugRest=Group(dryer,"Plug rest",new Vector3(.08f,.66f,.05f));
            log.AppendLine("Stood the dehumidifier under outlet C.");

            // ---------------------------------------------------------------- the room's other gear
            foreach(float z in new[]{1.15f,2.55f}) PlaceAt(root,FactoryProps+"motor_control_cabinet.glb","motor_control_cabinet",new Vector3(Left+.50f,.42f,z),Quaternion.Euler(0,90,0),1,log);
            var display=Group(root,"Training display table",new Vector3(Right-.55f,0,2.6f));
            SteelTable(display,.95f,.65f,.82f,Lit("Pwr_TableTop",new Color(.30f,.31f,.32f),.35f,null,Vector2.one,.5f),steel);
            PlaceAt(display,Props+"grounding_display.glb","grounding_display",new Vector3(0,.82f,0),Quaternion.Euler(0,-90,0),1,log);
            Extinguisher(root,new Vector3(Right-.06f,0,1.6f),black,log);
            Clock(root,new Vector3(-.15f,2.85f,Back),log);
            log.AppendLine("Lined up the switchgear, the training display, the extinguisher and the clock.");

            // ---------------------------------------------------------------- people and views
            var cameraPose=Group(root,"Room camera",new Vector3(-.5f,1.68f,.7f));
            cameraPose.localRotation=Quaternion.LookRotation(new Vector3(-.5f,1.55f,Back)-new Vector3(-.5f,1.68f,.7f));
            // Engr. Volt by the training display, clear of every view of the work wall, facing the room.
            var guide=Group(root,"Engr. Volt pose",new Vector3(2.45f,0,2.65f)); guide.localRotation=Quaternion.Euler(0,218,0);
            // Archibald's spot: on the floor in front of outlet C, below the fan, turned to the panel and the room.
            var boss=Group(root,"Archibald pose",new Vector3(.9f,0,3.55f)); boss.localRotation=Quaternion.Euler(0,206,0);
            var volt=Character(root,"Assets/_CircuiTrain/Prefabs/Characters/engr_volt.prefab","Engr. Volt",guide,log);
            var archibald=Character(root,"Assets/_CircuiTrain/Prefabs/Bosses/archibald_the_arc.prefab","Archibald the Arc",boss,log);
            if(archibald!=null) archibald.SetActive(false);
            var anchors=root.gameObject.AddComponent<ResidentialHouse>();
            anchors.Configure(cameraPose,work,panelAnchor,outletC,null,tray,guide,boss,volt,archibald);
            root.gameObject.AddComponent<PowerRoom>().Configure(anchors,outletC,tray,lockout,fanBox,rotor,dryer,plugRest,fanRun,outletRun,
                tubes.ToArray(),lamps.ToArray(),emergencyLamp,lens.GetComponent<Renderer>(),pilot.GetComponent<Renderer>(),tubeOn,tubeOff,pilotOn,pilotOff);
            log.AppendLine("Built "+RootName+" at "+Origin+" with "+root.GetComponentsInChildren<Renderer>(true).Length+" renderers.");
            Overlaps(root,scene,log);

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Validation/Power");
            Capture(cameraPose.position,cameraPose.rotation,55,"Docs/Validation/Power/power-overview.png");
            Capture(root.TransformPoint(new Vector3(-1.2f,1.6f,3.4f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-1.3f,1.4f,Back))-root.TransformPoint(new Vector3(-1.2f,1.6f,3.4f))),55,"Docs/Validation/Power/power-panel-corner.png");
            Capture(root.TransformPoint(new Vector3(1.6f,1.7f,2.6f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(2.9f,1.7f,Back+4f))-root.TransformPoint(new Vector3(1.6f,1.7f,2.6f))),60,"Docs/Validation/Power/power-window.png");
            Capture(root.TransformPoint(new Vector3(3.2f,1.7f,-.6f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-1.5f,1.3f,3.6f))-root.TransformPoint(new Vector3(3.2f,1.7f,-.6f))),62,"Docs/Validation/Power/power-from-the-door.png");
            log.AppendLine("Previews: Docs/Validation/Power/");
            File.WriteAllText(Report,log.ToString());
        }

        /// <summary>Warns about anything else in Main whose renderers reach into the room or its view out of the window.</summary>
        static void Overlaps(Transform root,UnityEngine.SceneManagement.Scene scene,StringBuilder log)
        {
            var room=new Bounds(root.TransformPoint(new Vector3((Left+Right)*.5f,(Height+.4f)*.5f,(Front+Back)*.5f)),new Vector3(Right-Left+1,Height+.4f,Back-Front+1));
            int found=0;
            foreach(var other in scene.GetRootGameObjects()) {
                if(other.transform==root) continue;
                foreach(var r in other.GetComponentsInChildren<Renderer>(true))
                    if(r.bounds.Intersects(room)) { if(found++<8) log.AppendLine("OVERLAP: "+other.name+" / "+r.name+" "+r.bounds.center); }
            }
            log.AppendLine(found==0 ? "Nothing else in Main reaches into the room.":"OVERLAPS: "+found);
        }

        // ---------------------------------------------------------------- the window and the yard
        /// <summary>The barred window in the work wall: a steel frame and a security grille, no glass, the yard beyond.</summary>
        static void Window(Transform parent,Material galvanized,Material steel)
        {
            var window=Group(parent,"Barred window",new Vector3((WindowFrom+WindowTo)*.5f,0,Back));
            float w=WindowTo-WindowFrom;
            Cube(window,"Sill",new Vector3(0,Sill-.02f,-.02f),new Vector3(w+.08f,.04f,Wall+.08f),steel);
            Cube(window,"Head",new Vector3(0,Head+.02f,0),new Vector3(w+.08f,.04f,Wall+.02f),steel);
            foreach(float x in new[]{-w*.5f,w*.5f}) Cube(window,"Jamb",new Vector3(x,(Sill+Head)*.5f,0),new Vector3(.04f,Head-Sill,Wall+.02f),steel);
            for(float x=-w*.5f+.12f;x<w*.5f-.05f;x+=.12f) Rod(window,"Grille bar",new Vector3(x,(Sill+Head)*.5f,-.01f),.014f,Head-Sill,galvanized,Vector3.zero);
            foreach(float y in new[]{Sill+.4f,Head-.4f}) Cube(window,"Grille rail",new Vector3(0,y,-.01f),new Vector3(w,.025f,.012f),galvanized);
        }
        /// <summary>
        /// Out of the window: the gravel transformer yard behind a chain-link fence with its warning sign,
        /// the transformer on its pad, two floodlight poles, and beyond them the plant's boiler house
        /// and its stack under the sky.
        /// </summary>
        static void Yard(Transform root,Material sky,Material galvanized,StringBuilder log)
        {
            var yard=Group(root,"Transformer yard",new Vector3(0,0,Back));
            var gravel=Unlit("Pwr_Gravel",Color.white,GravelTexture(Materials+"Pwr_Gravel.png"),new Vector2(6,4));
            Cube(yard,"Gravel",new Vector3(3.0f,-.03f,8.2f),new Vector3(16f,.06f,16f),gravel);
            Cube(yard,"Walkway",new Vector3(3.0f,-.02f,.9f),new Vector3(16f,.06f,1.4f),Unlit("Pwr_DaylitConcrete",new Color(.70f,.69f,.66f)));
            // The fence: posts, rails and chain-link, its gate sign facing the window.
            var post=Unlit("Pwr_DaylitGalvanized",new Color(.66f,.68f,.70f));
            var mesh=Cutout("Pwr_ChainLink",ChainLinkTexture(Materials+"Pwr_ChainLink.png"),new Vector2(20,2.4f));
            var fence=Group(yard,"Fence",new Vector3(0,0,2.4f));
            for(float x=-2f;x<=9f;x+=2.2f) Rod(fence,"Fence post",new Vector3(x,1.15f,0),.06f,2.3f,post,Vector3.zero);
            Rod(fence,"Top rail",new Vector3(3.5f,2.25f,0),.04f,11.2f,post,new Vector3(0,0,90));
            var link=GameObject.CreatePrimitive(PrimitiveType.Quad); link.name="Chain-link"; UnityEngine.Object.DestroyImmediate(link.GetComponent<Collider>());
            link.transform.SetParent(fence,false); link.transform.localPosition=new Vector3(3.5f,1.12f,0); link.transform.localRotation=Quaternion.Euler(0,180,0);
            link.transform.localScale=new Vector3(11.2f,2.24f,1); link.GetComponent<Renderer>().sharedMaterial=mesh;
            var sign=Group(fence,"Yard sign",new Vector3(2.95f,1.35f,-.03f)); sign.localRotation=Quaternion.identity;
            Cube(sign,"Board",Vector3.zero,new Vector3(.9f,.62f,.01f),Unlit("Pwr_DaylitSignWhite",new Color(.96f,.95f,.91f)));
            Cube(sign,"Header",new Vector3(0,.21f,-.006f),new Vector3(.9f,.18f,.002f),Unlit("Pwr_DaylitSignRed",new Color(.80f,.10f,.08f)));
            Text(sign,"DANGER",new Vector3(0,.21f,-.009f),.0075f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(sign,"HIGH VOLTAGE · KEEP OUT",new Vector3(0,.04f,-.008f),.0042f,new Color(.1f,.1f,.12f),TextAnchor.MiddleCenter);
            Text(sign,"BAWAL PUMASOK",new Vector3(0,-.13f,-.008f),.0050f,new Color(.80f,.10f,.08f),TextAnchor.MiddleCenter);
            // The transformer on its pad, and the floodlight poles.
            Cube(yard,"Transformer pad",new Vector3(3.2f,.08f,5.4f),new Vector3(3.8f,.16f,3.0f),Unlit("Pwr_DaylitPad",new Color(.62f,.62f,.60f)));
            PlaceAt(yard,Props+"plant_transformer.glb","plant_transformer",new Vector3(3.2f,.16f,5.4f),Quaternion.Euler(0,200,0),1,log);
            foreach(var (x,z) in new[]{(.4f,4.2f),(6.4f,6.8f)}) {
                var pole=Group(yard,"Floodlight pole",new Vector3(x,0,z));
                Rod(pole,"Pole",new Vector3(0,3.2f,0),.14f,6.4f,post,Vector3.zero);
                Cube(pole,"Cross arm",new Vector3(0,6.25f,0),new Vector3(.9f,.06f,.06f),post);
                foreach(float side in new[]{-.32f,.32f}) PlaceAt(pole,Props+"yard_floodlight.glb","yard_floodlight",new Vector3(side,5.8f,-.12f),Quaternion.Euler(-30,180,0),2.2f,log);
            }
            // The plant beyond: the boiler house and its striped stack, flat in the haze.
            var plant=Group(yard,"Plant beyond",new Vector3(0,0,15f));
            var haze=Unlit("Pwr_PlantHaze",new Color(.58f,.64f,.72f));
            Cube(plant,"Boiler house",new Vector3(4.5f,6f,0),new Vector3(14f,12f,6f),haze);
            Cube(plant,"Boiler house roof",new Vector3(4.5f,12.3f,0),new Vector3(14.4f,.6f,6.4f),Unlit("Pwr_PlantRoof",new Color(.50f,.56f,.64f)));
            for(int i=0;i<4;i++) Cube(plant,"Window band",new Vector3(4.5f,2.5f+i*2.6f,-3.02f),new Vector3(13f,.5f,.04f),Unlit("Pwr_PlantGlass",new Color(.46f,.54f,.64f)));
            var stack=Group(plant,"Stack",new Vector3(10.5f,0,4f));
            for(int i=0;i<8;i++) Rod(stack,"Stack band",new Vector3(0,i*3.5f+1.75f,0),2.2f-i*.08f,3.5f,Unlit(i%2==0 ? "Pwr_StackWhite":"Pwr_StackRed",i%2==0 ? new Color(.86f,.87f,.88f):new Color(.78f,.32f,.28f)),Vector3.zero);
            Cube(yard,"Sky",new Vector3(3f,9f,26f),new Vector3(60f,30f,.02f),sky);
            log.AppendLine("Laid out the transformer yard, its fence and sign, two floodlight poles and the plant beyond.");
        }

        // ---------------------------------------------------------------- the work wall's parts
        /// <summary>EMT conduit along a run of points (room space), with a coupling at each bend and a strap between.</summary>
        static void ConduitRun(Transform root,string name,Vector3[] points,Material emt,float diameter=.022f)
        {
            var run=Group(root,name,Vector3.zero);
            for(int i=0;i+1<points.Length;i++) {
                var a=points[i]; var b=points[i+1]; var along=b-a; float length=along.magnitude; if(length<.01f) continue;
                var rod=Rod(run,"Conduit",(a+b)*.5f,diameter,length,emt,Vector3.zero);
                rod.localRotation=Quaternion.FromToRotation(Vector3.up,along/length);
                if(i>0) { var elbow=GameObject.CreatePrimitive(PrimitiveType.Sphere); elbow.name="Elbow"; UnityEngine.Object.DestroyImmediate(elbow.GetComponent<Collider>());
                    elbow.transform.SetParent(run,false); elbow.transform.localPosition=a; elbow.transform.localScale=Vector3.one*diameter*1.25f; elbow.GetComponent<Renderer>().sharedMaterial=emt; }
                for(float s=.4f;s<length-.1f;s+=.9f) {
                    var strap=Cube(run,"Strap",a+along/length*s,new Vector3(diameter*1.6f,diameter*1.6f,diameter*1.6f),emt);
                    strap.localScale=Mathf.Abs(along.y)>Mathf.Abs(along.x) ? new Vector3(diameter*2.2f,.012f,diameter*1.2f):new Vector3(.012f,diameter*2.2f,diameter*1.2f);
                }
            }
        }
        /// <summary>The exhaust fan in the work wall: a square galvanized frame, its round shroud, the guard and a five-blade rotor (returned, to spin).</summary>
        static Transform ExhaustFan(Transform root,Vector3 at,Material galvanized,Material steel,Material black,StringBuilder log)
        {
            var fan=Group(root,"Exhaust fan",at);
            const float side=.62f, ring=.50f;
            Cube(fan,"Frame top",new Vector3(0,side*.5f-.03f,-.03f),new Vector3(side,.06f,.06f),galvanized);
            Cube(fan,"Frame bottom",new Vector3(0,-side*.5f+.03f,-.03f),new Vector3(side,.06f,.06f),galvanized);
            Cube(fan,"Frame left",new Vector3(-side*.5f+.03f,0,-.03f),new Vector3(.06f,side,.06f),galvanized);
            Cube(fan,"Frame right",new Vector3(side*.5f-.03f,0,-.03f),new Vector3(.06f,side,.06f),galvanized);
            // The dark opening through the wall behind the blades.
            Disc(fan,"Opening",new Vector3(0,0,-.003f),ring,.004f,Lit("Pwr_FanDark",new Color(.06f,.065f,.07f),.2f,null,Vector2.one));
            var shroud=Rod(fan,"Shroud",new Vector3(0,0,-.005f),ring,.10f,galvanized,new Vector3(90,0,0));
            shroud.localScale=new Vector3(ring,.05f,ring);
            Cube(fan,"Motor strut",new Vector3(0,0,-.02f),new Vector3(ring,.025f,.012f),steel);
            Rod(fan,"Motor",new Vector3(0,0,.02f),.12f,.10f,black,new Vector3(90,0,0));
            var rotor=Group(fan,"Rotor",new Vector3(0,0,-.04f)); rotor.localRotation=Quaternion.Euler(-90,0,0);
            var blade=Lit("Pwr_FanBlade",new Color(.70f,.72f,.74f),.55f,null,Vector2.one,.6f);
            Rod(rotor,"Hub",Vector3.zero,.08f,.04f,steel,Vector3.zero);
            for(int i=0;i<5;i++) {
                var arm=Group(rotor,"Blade",Vector3.zero); arm.localRotation=Quaternion.Euler(0,i*72,0);
                var b=Cube(arm,"Blade plate",new Vector3(0,0,.13f),new Vector3(.10f,.006f,.19f),blade); b.localRotation=Quaternion.Euler(0,0,24);
            }
            // The guard: rings and spokes over the front.
            foreach(float r in new[]{.10f,.18f,.245f}) {
                int n=Mathf.CeilToInt(r*60);
                for(int i=0;i<n;i++) {
                    float a=i*Mathf.PI*2/n, a2=(i+1)*Mathf.PI*2/n;
                    var p=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-.075f); var q=new Vector3(Mathf.Cos(a2)*r,Mathf.Sin(a2)*r,-.075f);
                    var wire=Rod(fan,"Guard ring",(p+q)*.5f,.004f,(q-p).magnitude,steel,Vector3.zero);
                    wire.localRotation=Quaternion.FromToRotation(Vector3.up,(q-p).normalized);
                }
            }
            for(int i=0;i<4;i++) { var spoke=Cube(fan,"Guard spoke",new Vector3(0,0,-.075f),new Vector3(.004f,ring,.004f),steel); spoke.localRotation=Quaternion.Euler(0,0,i*45); }
            log.AppendLine("Set the exhaust fan in the work wall at "+at);
            return rotor;
        }
        static void Signs(Transform root,Material yellow,StringBuilder log)
        {
            var white=Lit("Pwr_SignWhite",new Color(.97f,.96f,.92f),.25f,null,Vector2.one);
            var red=new Color(.78f,.10f,.08f); var ink=new Color(.10f,.10f,.12f);
            // The panel's name over it.
            var name=Group(root,"Panel name",new Vector3(PanelX,PanelY+.47f,Back));
            Cube(name,"Board",new Vector3(0,0,-.004f),new Vector3(.40f,.10f,.008f),Lit("Pwr_SignNavy",new Color(.10f,.16f,.30f),.25f,null,Vector2.one));
            Text(name,"DP-1  ·  230 V",new Vector3(0,0,-.010f),.0036f,new Color(.97f,.96f,.92f),TextAnchor.MiddleCenter);
            // Over the lockout station.
            var loto=Group(root,"Lockout sign",new Vector3(LockoutX,1.62f,Back));
            Cube(loto,"Board",new Vector3(0,0,-.004f),new Vector3(.46f,.24f,.008f),white);
            Cube(loto,"Header",new Vector3(0,.08f,-.009f),new Vector3(.46f,.08f,.002f),yellow);
            Text(loto,"LOCKOUT / TAGOUT",new Vector3(0,.08f,-.011f),.0036f,ink,TextAnchor.MiddleCenter);
            Text(loto,"Patayin. Ikandado. Subukan.",new Vector3(0,.0f,-.009f),.0025f,ink,TextAnchor.MiddleCenter);
            Text(loto,"Switch off. Lock it. Prove it dead.",new Vector3(0,-.065f,-.009f),.0022f,new Color(.78f,.10f,.08f),TextAnchor.MiddleCenter);
            // A danger sticker beside the panel.
            var danger=Group(root,"Danger sign",new Vector3(PanelX-.40f,1.68f,Back));
            Cube(danger,"Board",new Vector3(0,0,-.003f),new Vector3(.20f,.28f,.006f),white);
            Cube(danger,"Header",new Vector3(0,.095f,-.007f),new Vector3(.20f,.075f,.002f),Lit("Pwr_SignRed",red,.25f,null,Vector2.one));
            Text(danger,"DANGER",new Vector3(0,.095f,-.009f),.0028f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(danger,"230 V",new Vector3(0,.01f,-.007f),.0040f,ink,TextAnchor.MiddleCenter);
            Text(danger,"Mapanganib",new Vector3(0,-.065f,-.007f),.0020f,red,TextAnchor.MiddleCenter);
            // The room's name and the safety banner high on the work wall.
            var room=Group(root,"Room name",new Vector3(-.3f,3.05f,Back));
            Cube(room,"Board",new Vector3(0,0,-.004f),new Vector3(2.1f,.26f,.008f),Lit("Pwr_SignNavy",new Color(.10f,.16f,.30f),.25f,null,Vector2.one));
            Text(room,"LOW-VOLTAGE DISTRIBUTION ROOM",new Vector3(0,0,-.010f),.0105f,new Color(.97f,.96f,.92f),TextAnchor.MiddleCenter);
            var banner=Group(root,"Safety banner",new Vector3(-3.0f,2.75f,Back));
            Cube(banner,"Banner",new Vector3(0,0,-.004f),new Vector3(1.6f,.36f,.008f),Lit("Pwr_BannerGreen",new Color(.10f,.45f,.24f),.2f,null,Vector2.one));
            Text(banner,"KALIGTASAN MUNA",new Vector3(0,.05f,-.010f),.017f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(banner,"ZERO ACCIDENT",new Vector3(0,-.10f,-.010f),.009f,new Color(.98f,.88f,.40f),TextAnchor.MiddleCenter);
            // The training display's title on the right wall.
            var title=Group(root,"Display title",new Vector3(Right,1.75f,2.6f)); title.localRotation=Quaternion.Euler(0,90,0);
            Cube(title,"Board",new Vector3(0,0,-.004f),new Vector3(.9f,.18f,.008f),white);
            Text(title,"GROUNDING & BONDING",new Vector3(0,0,-.010f),.0050f,new Color(.08f,.42f,.20f),TextAnchor.MiddleCenter);
            log.AppendLine("Put up the panel's name, the lockout sign, the danger sign, the room's name, the safety banner and the display's title.");
        }
        static void SteelTable(Transform table,float length,float depth,float height,Material top,Material frame)
        {
            Cube(table,"Top",new Vector3(0,height-.02f,0),new Vector3(length,.04f,depth),top);
            foreach(float x in new[]{-length*.5f+.05f,length*.5f-.05f}) foreach(float z in new[]{-depth*.5f+.05f,depth*.5f-.05f})
                Cube(table,"Leg",new Vector3(x,(height-.04f)*.5f,z),new Vector3(.05f,height-.04f,.05f),frame);
            Cube(table,"Shelf",new Vector3(0,.18f,0),new Vector3(length-.06f,.025f,depth-.06f),top);
        }
        static void Extinguisher(Transform root,Vector3 at,Material black,StringBuilder log)
        {
            var ext=Group(root,"CO2 extinguisher",at); ext.localRotation=Quaternion.Euler(0,90,0);
            var red=Lit("Pwr_ExtinguisherRed",new Color(.80f,.08f,.06f),.6f,null,Vector2.one,.2f);
            Rod(ext,"Cylinder",new Vector3(0,.60f,-.10f),.16f,.60f,red,Vector3.zero);
            Rod(ext,"Valve",new Vector3(0,.94f,-.10f),.04f,.08f,black,Vector3.zero);
            Cube(ext,"Handle",new Vector3(0,.99f,-.10f),new Vector3(.03f,.015f,.12f),black);
            Rod(ext,"Horn",new Vector3(.08f,.72f,-.10f),.05f,.22f,black,new Vector3(0,0,10));
            Cube(ext,"Sign",new Vector3(0,1.35f,-.004f),new Vector3(.26f,.26f,.008f),red);
            Text(ext,"CO2",new Vector3(0,1.38f,-.01f),.0036f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            Text(ext,"FOR ELECTRICAL FIRES",new Vector3(0,1.30f,-.01f),.0017f,new Color(.98f,.97f,.92f),TextAnchor.MiddleCenter);
            log.AppendLine("Hung the CO2 extinguisher by the door.");
        }
        static void Clock(Transform root,Vector3 at,StringBuilder log)
        {
            var clock=Group(root,"Wall clock",at);
            var face=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockFace.mat");
            var rim=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockRim.mat");
            var hands=AssetDatabase.LoadAssetAtPath<Material>(HouseMaterials+"House_ClockHands.mat");
            if(rim!=null) Disc(clock,"Clock rim",new Vector3(0,0,-.022f),.32f,.044f,rim);
            if(face!=null) { var q=GameObject.CreatePrimitive(PrimitiveType.Quad); q.name="Clock face"; UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(clock,false); q.transform.localPosition=new Vector3(0,0,-.0445f); q.transform.localScale=new Vector3(.28f,.28f,1); q.GetComponent<Renderer>().sharedMaterial=face; }
            if(hands!=null)
                // Ten to five: the end of the day shift.
                foreach(var (name,deg,len,w) in new[]{("Hour hand",(4+50/60f)/12f*360f,.07f,.008f),("Minute hand",50/60f*360f,.11f,.005f)}) {
                    var pivot=Group(clock,name,new Vector3(0,0,-.047f)); pivot.localRotation=Quaternion.Euler(0,0,-deg);
                    Cube(pivot,name+" blade",new Vector3(0,len*.5f-.012f,0),new Vector3(w,len,.0015f),hands);
                }
            log.AppendLine("Hung the wall clock.");
        }

        // ---------------------------------------------------------------- textures
        /// <summary>Grey crushed-stone gravel, speckled.</summary>
        static string GravelTexture(string path)
        {
            const int size=256;
            var p=new Color[size*size];
            var random=new System.Random(5);
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float n=Mathf.PerlinNoise(x*.35f,y*.35f)*.18f+Mathf.PerlinNoise(x*.08f+4,y*.08f+9)*.08f+(float)random.NextDouble()*.08f;
                float shade=.50f+n;
                p[y*size+x]=new Color(shade,shade*.98f,shade*.95f);
            }
            return SaveTexture(path,p,size,size,256,true);
        }
        /// <summary>Chain-link: diamond wires on transparent ground (alpha cut out).</summary>
        static string ChainLinkTexture(string path)
        {
            const int size=64;
            var p=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                int a=(x+y)%32, b=(x-y+size*4)%32;
                bool wire=a<3 || b<3;
                p[y*size+x]=wire ? new Color(.62f,.64f,.66f,1):new Color(0,0,0,0);
            }
            return SaveTexture(path,p,size,size,64,true);
        }
        static string SaveTexture(string path,Color[] pixels,int w,int h,int max,bool repeat)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true); texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode=repeat ? TextureWrapMode.Repeat:TextureWrapMode.Clamp; importer.maxTextureSize=max; importer.mipmapEnabled=true;
            importer.alphaIsTransparency=true;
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
        /// <summary>An optimized prop at a local pose and scale; its colliders are removed, its size reported.</summary>
        static Transform PlaceAt(Transform parent,string path,string name,Vector3 position,Quaternion rotation,float scale,StringBuilder log)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null) { log.AppendLine("MISSING prop "+path); return null; }
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            go.name=name; go.transform.localPosition=position; go.transform.localRotation=rotation; go.transform.localScale=Vector3.one*scale;
            foreach(var collider in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            var bounds=new Bounds(go.transform.position,Vector3.zero);
            foreach(var r in go.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
            log.AppendLine("Placed "+name+": size "+bounds.size.ToString("F2")+", centre "+parent.InverseTransformPoint(bounds.center).ToString("F2"));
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
        /// <summary>A lit surface that glows: battens, pilot lights and the emergency light's lens.</summary>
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
        /// <summary>An unlit, alpha-tested surface (the chain-link), double-sided.</summary>
        static Material Cutout(string name,string baseMap,Vector2 tiling)
        {
            var m=Unlit(name,Color.white,baseMap,tiling);
            m.SetFloat("_AlphaClip",1); m.SetFloat("_Cutoff",.5f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull",0); m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m); return m;
        }
        /// <summary>Renders a view of the saved scene to a PNG, for review without entering Play Mode.</summary>
        static void Capture(Vector3 position,Quaternion rotation,float field,string path)
        {
            var go=new GameObject("Room preview camera") {hideFlags=HideFlags.HideAndDontSave};
            try {
                var camera=go.AddComponent<Camera>(); camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=field;
                camera.nearClipPlane=.03f; camera.farClipPlane=80; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.2f,.22f,.25f);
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
