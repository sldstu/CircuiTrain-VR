using System;
using System.IO;
using System.Text;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds Location 2's house in the saved Main: Aling Kuryenta's sala, 14 m beside Ohmar's
    /// workshop. It only ever replaces its own root ("Aling Kuryenta's House"); the workshop and
    /// everything else in Main are untouched. Main is backed up before the save. Request file:
    /// Temp/circuitrain-house-setup.request (report in Temp/circuitrain-house-setup.txt, preview
    /// renders in Docs/Validation/House/).
    /// </summary>
    [InitializeOnLoad]
    public static class ResidentialHouseSetup
    {
        const string Request="Temp/circuitrain-house-setup.request";
        const string Report="Temp/circuitrain-house-setup.txt";
        const string RootName="Aling Kuryenta's House";
        const string Art="Assets/_CircuiTrain/Art/Environment/ResidentialHouse/";
        const string Props=Art+"Optimized/";
        const string Materials=Art+"Materials/";
        const string Workshop="Assets/_CircuiTrain/Art/Environment/HubWorkshop/Materials/";
        public static readonly Vector3 Origin=new Vector3(14,0,0);
        // Room interior, in the house's local frame: x across, z away from the camera, y up.
        const float Left=-2.7f, Right=2.7f, Front=-0.9f, Back=3.6f, Height=2.7f, Wall=.1f;

        static ResidentialHouseSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Build(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Location 2/Build Residential House")]
        public static void Build()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save the authored Main before building the house.");
            var scene=room.gameObject.scene;
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-house-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var log=new StringBuilder("SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\n");

            Directory.CreateDirectory(Materials);
            TileTexture(Materials+"House_FloorTiles.png");
            var plaster=Lit("House_Plaster",new Color(.82f,.88f,.80f),.10f,Workshop+"Main_PlasterColor.png",Workshop+"Main_PlasterNormal.png",new Vector2(2.5f,1.4f));
            var ceiling=Lit("House_Ceiling",new Color(.95f,.95f,.93f),.08f,Workshop+"Main_PlasterColor.png",Workshop+"Main_PlasterNormal.png",new Vector2(3,3));
            var floor=Lit("House_Floor",Color.white,.42f,Materials+"House_FloorTiles.png",null,new Vector2((Right-Left)/1.2f,(Back-Front)/1.2f));
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Workshop+"Main_Timber.mat");
            var trim=Lit("House_Trim",new Color(.42f,.27f,.16f),.35f,null,null,Vector2.one);
            var frame=Lit("House_WindowFrame",new Color(.93f,.93f,.90f),.40f,null,null,Vector2.one);
            var glass=Lit("House_JalousieGlass",new Color(.80f,.88f,.92f),.85f,null,null,Vector2.one);
            var sky=Unlit("House_Daylight",new Color(.93f,.96f,1f));

            var old=GameObject.Find(RootName);
            if(old!=null) UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject(RootName).transform;
            SceneManager_Move(root.gameObject,scene);
            root.position=Origin;

            // ---------------------------------------------------------------- shell
            var shell=Group(root,"Sala shell",Vector3.zero);
            float width=Right-Left, depth=Back-Front, cx=(Left+Right)*.5f, cz=(Front+Back)*.5f;
            Cube(shell,"Floor",new Vector3(cx,-.05f,cz),new Vector3(width,.1f,depth),floor);
            Cube(shell,"Ceiling",new Vector3(cx,Height+.05f,cz),new Vector3(width,.1f,depth),ceiling);
            Cube(shell,"Back wall",new Vector3(cx,Height*.5f,Back+Wall*.5f),new Vector3(width+2*Wall,Height,Wall),plaster);
            Cube(shell,"Front wall",new Vector3(cx,Height*.5f,Front-Wall*.5f),new Vector3(width+2*Wall,Height,Wall),plaster);
            // The left wall has a jalousie window, the right wall a door: built around their openings.
            const float windowZ=1.7f, windowW=1.2f, sill=.95f, head=2.05f;
            WallWithOpening(shell,"Left wall",Left-Wall*.5f,windowZ,windowW,sill,head,plaster);
            const float doorZ=2.3f, doorW=.9f;
            WallWithOpening(shell,"Right wall",Right+Wall*.5f,doorZ,doorW,0,2.1f,plaster);
            foreach(var (name,pos,size) in new[]{
                ("Baseboard back",new Vector3(cx,.05f,Back-.008f),new Vector3(width,.1f,.016f)),
                ("Baseboard front",new Vector3(cx,.05f,Front+.008f),new Vector3(width,.1f,.016f)),
                ("Baseboard left",new Vector3(Left+.008f,.05f,cz),new Vector3(.016f,.1f,depth)),
                ("Baseboard right",new Vector3(Right-.008f,.05f,cz),new Vector3(.016f,.1f,depth))})
                Cube(shell,name,pos,size,trim);
            Cube(shell,"Ceiling cornice",new Vector3(cx,Height-.03f,Back-.02f),new Vector3(width,.06f,.04f),frame);

            // Jalousie window: frame, louvres and the daylight behind them.
            var window=Group(shell,"Jalousie window",new Vector3(Left,0,windowZ));
            Cube(window,"Sill",new Vector3(.03f,sill-.02f,0),new Vector3(.16f,.04f,windowW+.12f),frame);
            Cube(window,"Head",new Vector3(.01f,head+.03f,0),new Vector3(.12f,.06f,windowW+.12f),frame);
            Cube(window,"Jamb near",new Vector3(.01f,(sill+head)*.5f,-windowW*.5f-.03f),new Vector3(.12f,head-sill,.06f),frame);
            Cube(window,"Jamb far",new Vector3(.01f,(sill+head)*.5f,windowW*.5f+.03f),new Vector3(.12f,head-sill,.06f),frame);
            Cube(window,"Mullion",new Vector3(-.01f,(sill+head)*.5f,0),new Vector3(.05f,head-sill,.04f),frame);
            int louvres=12;
            for(int i=0;i<louvres;i++) {
                float y=sill+.05f+i*(head-sill-.08f)/(louvres-1);
                foreach(float side in new[]{-1f,1f}) {
                    var slat=Cube(window,"Louvre",new Vector3(-.02f,y,side*windowW*.25f),new Vector3(.006f,.095f,windowW*.48f),glass);
                    slat.localRotation=Quaternion.Euler(0,0,62);
                }
            }
            Cube(window,"Daylight",new Vector3(-Wall-.3f,(sill+head)*.5f,0),new Vector3(.02f,head-sill+.4f,windowW+.4f),sky);

            // Door: a panelled timber leaf in its frame, closed.
            var door=Group(shell,"Door",new Vector3(Right,0,doorZ));
            Cube(door,"Door leaf",new Vector3(-.02f,1.04f,0),new Vector3(.04f,2.08f,doorW-.02f),wood ?? trim);
            foreach(float y in new[]{.5f,1.45f}) Cube(door,"Door panel",new Vector3(-.043f,y,0),new Vector3(.006f,.7f,doorW-.22f),trim);
            Cube(door,"Frame head",new Vector3(-.01f,2.13f,0),new Vector3(.08f,.06f,doorW+.12f),trim);
            Cube(door,"Frame near",new Vector3(-.01f,1.05f,-doorW*.5f-.03f),new Vector3(.08f,2.1f,.06f),trim);
            Cube(door,"Frame far",new Vector3(-.01f,1.05f,doorW*.5f+.03f),new Vector3(.08f,2.1f,.06f),trim);
            var knob=GameObject.CreatePrimitive(PrimitiveType.Sphere); knob.name="Door knob"; UnityEngine.Object.DestroyImmediate(knob.GetComponent<Collider>());
            knob.transform.SetParent(door,false); knob.transform.localPosition=new Vector3(-.06f,1.0f,-doorW*.5f+.08f); knob.transform.localScale=Vector3.one*.055f;
            knob.GetComponent<Renderer>().sharedMaterial=Lit("House_Brass",new Color(.78f,.62f,.30f),.7f,null,null,Vector2.one,.9f);

            // ---------------------------------------------------------------- the work wall
            // Anchors: +Z up the wall, +Y out into the room.
            var wallFrame=Quaternion.LookRotation(Vector3.up,Vector3.back);
            var work=Group(root,"Work wall",new Vector3(0,0,Back)); work.localRotation=wallFrame;
            var panelAnchor=Group(root,"House panel anchor",new Vector3(-.75f,1.55f,Back)); panelAnchor.localRotation=wallFrame;
            var outletA=Group(root,"Sala outlet box",new Vector3(0,.42f,Back)); outletA.localRotation=wallFrame;
            var outletB=Group(root,"Second outlet box",new Vector3(1.0f,.42f,Back)); outletB.localRotation=wallFrame;
            var board=Group(root,"Trainer board anchor",new Vector3(.15f,1.15f,Back)); board.localRotation=wallFrame;
            // The house panel itself: the supplied model, its door open on the branch breakers,
            // hung with its back against the wall and its front to the room.
            Place(root,"breaker_panel",new Vector3(-.75f,1.55f-.225f,Back-.07f),Quaternion.Euler(0,180,0),log);

            // ---------------------------------------------------------------- furniture
            var sala=Group(root,"Sala furniture",Vector3.zero);
            Place(sala,"sala_armchair",new Vector3(-2.1f,0,2.85f),Quaternion.Euler(0,135,0),log);
            Place(sala,"sala_table",new Vector3(-1.75f,0,1.75f),Quaternion.identity,log);
            Place(sala,"monobloc_chair",new Vector3(2.1f,0,3.05f),Quaternion.Euler(0,-135,0),log);
            Place(sala,"monobloc_chair",new Vector3(2.2f,0,1.2f),Quaternion.Euler(0,-75,0),log);
            Place(sala,"outlet_switch",new Vector3(Right-.014f,1.2f,doorZ-doorW*.5f-.3f),Quaternion.Euler(0,-90,0),log,true);
            Place(sala,"light_fixture",new Vector3(0,Height-.30f,1.6f),Quaternion.identity,log);
            WallDecor(root,wood ?? trim,log);

            // ---------------------------------------------------------------- light
            var lights=Group(root,"Sala lights",Vector3.zero);
            var bulb=new GameObject("Ceiling lamp light").AddComponent<Light>(); bulb.transform.SetParent(lights,false);
            bulb.transform.localPosition=new Vector3(0,Height-.45f,1.6f); bulb.type=LightType.Point; bulb.range=7f; bulb.intensity=2.2f;
            bulb.color=new Color(1f,.86f,.66f); bulb.shadows=LightShadows.Soft; bulb.shadowStrength=.6f;
            var day=new GameObject("Window daylight").AddComponent<Light>(); day.transform.SetParent(lights,false);
            day.transform.localPosition=new Vector3(Left+.2f,1.9f,windowZ); day.transform.localRotation=Quaternion.Euler(28,90,0);
            day.type=LightType.Spot; day.spotAngle=95; day.range=8; day.intensity=3.2f; day.color=new Color(.86f,.92f,1f); day.shadows=LightShadows.Soft;
            var fill=new GameObject("Work wall fill").AddComponent<Light>(); fill.transform.SetParent(lights,false);
            fill.transform.localPosition=new Vector3(0,1.7f,1.0f); fill.transform.localRotation=Quaternion.Euler(22,0,0);
            fill.type=LightType.Spot; fill.spotAngle=80; fill.range=6; fill.intensity=1.4f; fill.color=new Color(1f,.95f,.88f); fill.shadows=LightShadows.None;

            // ---------------------------------------------------------------- people and views
            var cameraPose=Group(root,"House camera",new Vector3(0,1.55f,.15f));
            cameraPose.localRotation=Quaternion.LookRotation(new Vector3(0,.95f,Back)-new Vector3(0,1.55f,.15f));
            // Aling Kuryenta stands by the window, clear of every view of the work wall, facing the room.
            var guide=Group(root,"Aling Kuryenta pose",new Vector3(-2.15f,0,1.55f)); guide.localRotation=Quaternion.Euler(0,115,0);
            // Revvy's spot: on the floor left of the panel, clear of the outlets and the armchair, turned to the room.
            var boss=Group(root,"Revvy pose",new Vector3(-1.12f,0,3.18f)); boss.localRotation=Quaternion.Euler(0,150,0);

            // The people: Aling Kuryenta (the homeowner) by the window, Revvy put away until his mission.
            var aling=Character(root,"Assets/_CircuiTrain/Prefabs/Characters/aling_kuryenta.prefab","Aling Kuryenta",guide,log);
            var revvy=Character(root,"Assets/_CircuiTrain/Prefabs/Bosses/revvy.prefab","Revvy",boss,log);
            // "That wiry little thing": smaller than a person, about 86 cm.
            if(revvy!=null) revvy.transform.localScale=Vector3.one*.75f;
            if(revvy!=null) revvy.SetActive(false);
            var house=root.gameObject.AddComponent<ResidentialHouse>();
            house.Configure(cameraPose,work,panelAnchor,outletA,outletB,board,guide,boss,aling,revvy);
            log.AppendLine("Built "+RootName+" at "+Origin+" with "+root.GetComponentsInChildren<Renderer>(true).Length+" renderers.");

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Validation/House");
            Capture(cameraPose.position,cameraPose.rotation,52,"Docs/Validation/House/house-overview.png");
            Capture(root.TransformPoint(new Vector3(-.4f,1.4f,1.9f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-.2f,.9f,Back))-root.TransformPoint(new Vector3(-.4f,1.4f,1.9f))),48,"Docs/Validation/House/house-work-wall.png");
            Capture(root.TransformPoint(new Vector3(1.6f,1.6f,.0f)),Quaternion.LookRotation(root.TransformPoint(new Vector3(-1.6f,.7f,2.4f))-root.TransformPoint(new Vector3(1.6f,1.6f,.0f))),55,"Docs/Validation/House/house-sala.png");
            log.AppendLine("Previews: Docs/Validation/House/");
            File.WriteAllText(Report,log.ToString());
        }

        static void SceneManager_Move(GameObject go,UnityEngine.SceneManagement.Scene scene) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
        static GameObject Character(Transform parent,string path,string name,Transform pose,StringBuilder log)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null) { log.AppendLine("MISSING character "+path); return null; }
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            go.name=name; go.transform.SetPositionAndRotation(pose.position,pose.rotation);
            log.AppendLine("Placed "+name+" at "+pose.localPosition);
            return go;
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
        /// <summary>A side wall (constant x) with a rectangular opening from <paramref name="bottom"/> to <paramref name="top"/>.</summary>
        static void WallWithOpening(Transform parent,string name,float x,float centreZ,float openingWidth,float bottom,float top,Material material)
        {
            float near=centreZ-openingWidth*.5f, far=centreZ+openingWidth*.5f;
            Cube(parent,name+" (near)",new Vector3(x,Height*.5f,(Front+near)*.5f),new Vector3(Wall,Height,near-Front),material);
            Cube(parent,name+" (far)",new Vector3(x,Height*.5f,(far+Back)*.5f),new Vector3(Wall,Height,Back-far),material);
            Cube(parent,name+" (above)",new Vector3(x,(top+Height)*.5f,centreZ),new Vector3(Wall,Height-top,openingWidth),material);
            if(bottom>0) Cube(parent,name+" (below)",new Vector3(x,bottom*.5f,centreZ),new Vector3(Wall,bottom,openingWidth),material);
        }
        static Transform Place(Transform parent,string prop,Vector3 position,Quaternion rotation,StringBuilder log,bool optional=false)
        {
            string path=Props+prop+".glb";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null) { if(!optional) log.AppendLine("MISSING prop "+path); return null; }
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            go.name=prop; go.transform.localPosition=position; go.transform.localRotation=rotation;
            foreach(var collider in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            log.AppendLine("Placed "+prop+" at "+position);
            return go.transform;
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
            EditorUtility.SetDirty(m); return m;
        }
        // ---------------------------------------------------------------- wall decor
        /// <summary>
        /// What hangs on a Filipino sala wall: a wall clock above the trainer board, a paper calendar
        /// on a nail and a framed painting of Mayon over the armchair. Textures are drawn here.
        /// </summary>
        static void WallDecor(Transform root,Material wood,StringBuilder log)
        {
            var decor=Group(root,"Wall decor",Vector3.zero);
            // Wall clock: a dark timber rim, a printed face, black hands at 3:40.
            var clock=Group(decor,"Wall clock",new Vector3(-.15f,2.12f,Back));
            Disc(clock,"Clock rim",new Vector3(0,0,-.022f),.31f,.044f,Lit("House_ClockRim",new Color(.22f,.14f,.09f),.45f,null,null,Vector2.one));
            Picture(clock,"Clock face",new Vector3(0,0,-.0445f),new Vector2(.27f,.27f),"House_ClockFace",ClockFace(Materials+"House_ClockFace.png"),true);
            var ink=Lit("House_ClockHands",new Color(.05f,.05f,.05f),.3f,null,null,Vector2.one);
            Hand(clock,"Hour hand",-.047f,(3+40/60f)/12f*360f,.068f,.008f,ink);
            Hand(clock,"Minute hand",-.048f,40/60f*360f,.105f,.005f,ink);
            Disc(clock,"Centre cap",new Vector3(0,0,-.049f),.014f,.004f,ink);

            // Paper calendar on a nail, beside the second outlet.
            var calendar=Group(decor,"Calendar",new Vector3(1.72f,1.48f,Back));
            var backing=Lit("House_CalendarBack",new Color(.75f,.72f,.66f),.1f,null,null,Vector2.one);
            Picture(calendar,"Calendar sheet",new Vector3(0,0,-.003f),new Vector2(.30f,.45f),"House_Calendar",Calendar(Materials+"House_Calendar.png"),false);
            Cube(calendar,"Calendar backing",new Vector3(0,0,-.0012f),new Vector3(.302f,.452f,.002f),backing);
            Cube(calendar,"Hanging eyelet",new Vector3(0,.215f,-.0045f),new Vector3(.012f,.012f,.002f),Lit("House_Brass",new Color(.78f,.62f,.30f),.7f,null,null,Vector2.one,.9f));
            Disc(calendar,"Nail",new Vector3(0,.215f,-.008f),.006f,.012f,Lit("House_Nail",new Color(.45f,.45f,.47f),.6f,null,null,Vector2.one,.8f));

            // A framed painting of Mayon over the armchair.
            var painting=Group(decor,"Mayon painting",new Vector3(-1.85f,1.62f,Back));
            const float w=.70f, h=.48f, f=.045f, d=.03f;
            Picture(painting,"Canvas",new Vector3(0,0,-.0105f),new Vector2(w,h),"House_Mayon",Mayon(Materials+"House_Mayon.png",512,352,0,0,512,352,null),false);
            Cube(painting,"Frame top",new Vector3(0,h*.5f+f*.5f,-d*.5f),new Vector3(w+2*f,f,d),wood);
            Cube(painting,"Frame bottom",new Vector3(0,-h*.5f-f*.5f,-d*.5f),new Vector3(w+2*f,f,d),wood);
            Cube(painting,"Frame left",new Vector3(-w*.5f-f*.5f,0,-d*.5f),new Vector3(f,h,d),wood);
            Cube(painting,"Frame right",new Vector3(w*.5f+f*.5f,0,-d*.5f),new Vector3(f,h,d),wood);
            Cube(painting,"Canvas backing",new Vector3(0,0,-.005f),new Vector3(w,h,.01f),backing);
            log.AppendLine("Hung a wall clock, a calendar and a Mayon painting.");
        }
        static Transform Disc(Transform parent,string name,Vector3 position,float diameter,float depth,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false); go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.Euler(90,0,0); go.transform.localScale=new Vector3(diameter,depth*.5f,diameter);
            go.GetComponent<Renderer>().sharedMaterial=material;
            return go.transform;
        }
        static void Hand(Transform clock,string name,float z,float degrees,float length,float width,Material material)
        {
            var pivot=Group(clock,name,new Vector3(0,0,z)); pivot.localRotation=Quaternion.Euler(0,0,-degrees);
            Cube(pivot,name+" blade",new Vector3(0,length*.5f-.012f,0),new Vector3(width,length,.0015f),material);
        }
        /// <summary>A quad facing the room (-Z) showing a drawn texture; round ones are alpha-clipped.</summary>
        static Transform Picture(Transform parent,string name,Vector3 position,Vector2 size,string material,string texturePath,bool clip)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=new Vector3(size.x,size.y,1);
            var m=Lit(material,Color.white,.15f,texturePath,null,Vector2.one);
            m.SetFloat("_AlphaClip",clip ? 1:0); m.SetFloat("_Cutoff",.5f);
            if(clip) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            go.GetComponent<Renderer>().sharedMaterial=m;
            return go.transform;
        }
        static string SaveTexture(string path,Texture2D texture,int max)
        {
            File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode=TextureWrapMode.Clamp; importer.maxTextureSize=max; importer.mipmapEnabled=true; importer.alphaIsTransparency=true;
            var mobile=importer.GetPlatformTextureSettings("Android"); mobile.overridden=true; mobile.maxTextureSize=max; mobile.format=TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(mobile); importer.SaveAndReimport();
            return path;
        }
        /// <summary>A cream clock face: minute ticks, heavier hour ticks and a thin printed ring; clear outside the circle.</summary>
        static string ClockFace(string path)
        {
            const int size=256; float c=size*.5f;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float dx=x+.5f-c, dy=y+.5f-c, r=Mathf.Sqrt(dx*dx+dy*dy)/c;
                if(r>1) { pixels[y*size+x]=Color.clear; continue; }
                var col=new Color(.95f,.93f,.86f);
                float a=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg; if(a<0) a+=360;
                float minute=Mathf.Abs(Mathf.DeltaAngle(a,Mathf.Round(a/6)*6));
                float hour=Mathf.Abs(Mathf.DeltaAngle(a,Mathf.Round(a/30)*30));
                bool tick=(r>.84f && r<.92f && minute*r*c*Mathf.Deg2Rad<.9f) || (r>.74f && r<.92f && hour*r*c*Mathf.Deg2Rad<2.2f);
                if(tick || (r>.955f && r<.975f)) col=new Color(.08f,.08f,.08f);
                pixels[y*size+x]=col;
            }
            var t=new Texture2D(size,size,TextureFormat.RGBA32,true); t.SetPixels(pixels); t.Apply();
            return SaveTexture(path,t,256);
        }
        static readonly string[] Digits={"111101101101111","010110010010111","111001111100111","111001111001111","101101111001001","111100111001111","111100111101111","111001001001001","111101111101111","111101111001111"};
        static void Digit(Color[] p,int width,int x0,int y0,int digit,int scale,Color ink)
        {
            for(int row=0;row<5;row++) for(int col=0;col<3;col++) if(Digits[digit][row*3+col]=='1')
                for(int sy=0;sy<scale;sy++) for(int sx=0;sx<scale;sx++) p[(y0+(4-row)*scale+sy)*width+x0+col*scale+sx]=ink;
        }
        /// <summary>A hardware-store calendar: a Mayon picture on top, a red band with the year, then the date grid.</summary>
        static string Calendar(string path)
        {
            const int w=256, h=384;
            var p=new Color[w*h];
            for(int i=0;i<p.Length;i++) p[i]=new Color(.97f,.96f,.93f);
            Mayon(null,w,h,10,h-150,w-20,140,p);
            for(int y=h-182;y<h-158;y++) for(int x=10;x<w-10;x++) p[y*w+x]=new Color(.72f,.10f,.10f);
            int[] year={2,0,2,6}; for(int i=0;i<4;i++) Digit(p,w,w/2-26+i*14,h-178,year[i],3,Color.white);
            int cellW=(w-20)/7, cellH=34, top=h-196;
            var ink=new Color(.12f,.12f,.12f); var sunday=new Color(.72f,.10f,.10f); var rule=new Color(.70f,.68f,.64f);
            for(int day=1, slot=4;day<=31;day++, slot++) {
                int col=slot%7, row=slot/7;
                int x0=10+col*cellW+4, y0=top-(row+1)*cellH+cellH-14;
                var c=col==0 ? sunday:ink;
                if(day>=10) { Digit(p,w,x0,y0,day/10,2,c); Digit(p,w,x0+8,y0,day%10,2,c); }
                else Digit(p,w,x0,y0,day,2,c);
            }
            for(int r=0;r<=5;r++) { int y=top-r*cellH; for(int x=10;x<=10+7*cellW;x++) p[y*w+x]=rule; }
            for(int col=0;col<=7;col++) { int x=10+col*cellW; for(int y=top-5*cellH;y<=top;y++) p[y*w+x]=rule; }
            var t=new Texture2D(w,h,TextureFormat.RGBA32,true); t.SetPixels(p); t.Apply();
            return SaveTexture(path,t,512);
        }
        /// <summary>
        /// Mayon in the late afternoon: a warm sky, the near-perfect cone with a wisp at its summit,
        /// coconut palms and rice paddies in front. Drawn into a rectangle of an existing image, or saved alone.
        /// </summary>
        static string Mayon(string path,int width,int height,int x0,int y0,int w,int h,Color[] into)
        {
            var p=into ?? new Color[width*height];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float u=(x+.5f)/w, v=(y+.5f)/h;
                var col=Color.Lerp(new Color(.98f,.74f,.46f),new Color(.42f,.62f,.86f),Mathf.SmoothStep(0,1,(v-.35f)/.65f));
                col=Color.Lerp(col,Color.white,Mathf.Clamp01(Mathf.PerlinNoise(u*5,v*9)*1.6f-.95f)*.7f);
                // The cone: concave flanks rising to a narrow summit, the sunlit side brighter.
                float peak=.88f-Mathf.Pow(Mathf.Abs(u-.52f)/.5f,.72f)*.62f;
                if(v<peak) {
                    float shade=u<.52f ? .82f:1.05f;
                    col=Color.Lerp(new Color(.36f,.44f,.36f),new Color(.52f,.56f,.60f),Mathf.Clamp01((v-.35f)/.5f))*shade;
                    col*=.95f+Mathf.PerlinNoise(u*40,v*12)*.1f;
                }
                if(v>peak && v<peak+.10f && Mathf.Abs(u-.52f-(v-peak)*.6f)<.025f+(v-peak)*.25f) col=Color.Lerp(col,new Color(.92f,.90f,.88f),.75f);
                // Paddies, the treeline and three coconut palms.
                float field=.30f+Mathf.Sin(u*9)*.012f;
                if(v<field) col=Color.Lerp(new Color(.30f,.52f,.20f),new Color(.56f,.70f,.26f),Mathf.Repeat(v*14+u*1.5f,1)<.5f ? .3f:.7f);
                float trees=field+.03f+Mathf.PerlinNoise(u*30,1.3f)*.05f;
                if(v<trees && v>=field) col=new Color(.13f,.28f,.14f);
                foreach(float px in new[]{.12f,.18f,.84f}) {
                    if(v>.28f && v<.62f && Mathf.Abs(u-px-(v-.3f)*.08f)<.006f) col=new Color(.30f,.22f,.14f);
                    float cx=u-(px+.026f), cy=v-.62f;
                    for(int leaf=0;leaf<6;leaf++) {
                        float ang=leaf*1.05f, lx=Mathf.Cos(ang), ly=Mathf.Sin(ang)*.55f-.25f;
                        float along=cx*lx+cy*ly, across=Mathf.Abs(-cx*ly+cy*lx);
                        if(along>0 && along<.09f && across<.012f*(1-along/.09f)+.003f) col=new Color(.12f,.30f,.12f);
                    }
                }
                if(into!=null) p[(y0+y)*width+x0+x]=col; else p[y*width+x]=col;
            }
            if(into!=null) return null;
            var t=new Texture2D(width,height,TextureFormat.RGBA32,true); t.SetPixels(p); t.Apply();
            return SaveTexture(path,t,512);
        }
        static Material Unlit(string name,Color color)
        {
            string path=Materials+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m,path); }
            m.color=color; EditorUtility.SetDirty(m); return m;
        }
        /// <summary>Glazed 30 cm cream floor tiles with soft mottling and grey grout, four to a texture.</summary>
        static Texture2D TileTexture(string path)
        {
            const int size=512;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(float)x/size*2, v=(float)y/size*2;
                float fu=u-Mathf.Floor(u), fv=v-Mathf.Floor(v);
                float edge=Mathf.Min(Mathf.Min(fu,1-fu),Mathf.Min(fv,1-fv));
                int tile=(int)Mathf.Floor(u)+2*(int)Mathf.Floor(v);
                float mottle=Mathf.PerlinNoise(u*3.1f+tile*7.3f,v*3.1f+tile*3.7f)*.06f+Mathf.PerlinNoise(u*26f,v*26f)*.025f;
                var glaze=new Color(.86f,.81f,.71f)*(.96f+mottle-.03f*(tile%2));
                var grout=new Color(.55f,.53f,.50f);
                float g=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.004f,.010f,edge));
                pixels[y*size+x]=Color.Lerp(grout,glaze,g);
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true); texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode=TextureWrapMode.Repeat; importer.maxTextureSize=512; importer.mipmapEnabled=true;
            var mobile=importer.GetPlatformTextureSettings("Android"); mobile.overridden=true; mobile.maxTextureSize=512; mobile.format=TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(mobile); importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>Renders a view of the saved scene to a PNG, for review without entering Play Mode.</summary>
        static void Capture(Vector3 position,Quaternion rotation,float field,string path)
        {
            var go=new GameObject("House preview camera") {hideFlags=HideFlags.HideAndDontSave};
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
