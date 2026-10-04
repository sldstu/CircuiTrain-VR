using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    public static class TrainingSliceBuilder
    {
        public const string ScenePath="Assets/_CircuiTrain/Scenes/HubToolsSlice.unity";
        public const string WorkshopScenePath="Assets/_CircuiTrain/Scenes/HubToolsWorkshop.unity";
        const string CatalogPath="Assets/_CircuiTrain/Training/TrainingCatalog.asset";

        [MenuItem("CircuiTrain/Training/Create HUB-TOOLS-01 Development Scene")]
        public static void Build()
        {
            BuildScene(ScenePath,false);
        }
        [MenuItem("CircuiTrain/Training/Create Interactive HUB-TOOLS-01 Workshop")]
        public static void BuildWorkshop()
        {
            BuildScene(WorkshopScenePath,true);
        }
        static void BuildScene(string destination,bool workshop)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before building.");
            if(File.Exists(destination)) throw new InvalidOperationException("Development scene already exists. Open it; the builder never overwrites an edited scene.");
            var ohmar=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CircuiTrain/Prefabs/Characters/manong_ohmar.prefab");
            if(workshop && ohmar==null) throw new InvalidOperationException("Import Ohmar's reviewed prefab before building the workshop.");
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            AssetDatabase.Refresh();
            var catalog=AssetDatabase.LoadAssetAtPath<TrainingCatalog>(CatalogPath);
            if(catalog==null) {
                catalog=ScriptableObject.CreateInstance<TrainingCatalog>();
                catalog.instructorSetupCodeHash=TrainingJson.Hash("CIRCUITRAIN-DEV");
                var ids=new[]{"HUB-TOOLS-01","HUB-TOOLS-02","HUB-TOOLS-03","HUB-TOOLS-B01","HUB-DRAW-01","HUB-DRAW-02","HUB-DRAW-03","HUB-DRAW-B01","RES-TERM-01","RES-TERM-02","RES-TERM-03","RES-TERM-B01","SCH-ROUGH-01","SCH-ROUGH-02","SCH-ROUGH-03","SCH-ROUGH-B01","FAC-LIGHT-01","FAC-LIGHT-02","FAC-LIGHT-03","FAC-LIGHT-B01","PWR-PROT-01","PWR-PROT-02","PWR-PROT-03","PWR-REF-01","PWR-PROT-B01"};
                var titles=new[]{"Tool identification and selection","Light the bulb","Tool use and maintenance","Madame Short","Symbol identification","Diagram interpretation","Schematic sketch","The Phantom Phase","Sari-sari store outlet and tap wiring","Bedroom switch-loop wiring","Garage junction-box wiring","Revvy","Hallway EMT conduit run","Classroom PVC conduit run","Laboratory conduit installation and grounding bond","The Floater","Control-room track lighting installation","Warehouse perimeter or floodlighting installation","Machine-floor task lighting installation","Lord Overload","Main-panel-room breaker installation","Wet-utility-room GFCI installation","Substation-yard grounding and lightning-protection inspection","Qualification Refresher","Archibald the Arc"};
                var modules=new[]{"Basic Tools","Electrical Symbols","Wire Termination","Conduit Installation","Lighting Circuit","Protective Devices"};
                var units=new[]{"ELC311205","ELC311202","ELC311206","ELC741301","ELC741303","ELC741302"};
                catalog.missions=ids.Select((id,i)=>new TrainingMissionDefinition {
                    id=id,title=titles[i],moduleId=i<20 ? ids[i].Substring(0,ids[i].LastIndexOf('-')) : "PWR-PROT",
                    moduleTitle=modules[Math.Min(i/4,5)],competency=units[Math.Min(i/4,5)],
                    nextMission=i<24 ? ids[i+1] : null,implemented=i<=1,
                    briefing=i==0 ? "Choose a tool for each job. Select it on the bench, then confirm." : i==1 ? "Connect one battery-powered bulb using the tools you just learned. Prepare both wires, tighten the terminals, check the contacts and switch it on.":"Planned GDD content; gameplay not implemented in this slice."
                }).ToArray();
                AssetDatabase.CreateAsset(catalog,CatalogPath);
            }
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try {
                SceneManager.SetActiveScene(scene);
                var camera=UiBuildKit.CreateMainCamera(); camera.transform.position=new Vector3(0,1.7f,-4);
                camera.transform.rotation=Quaternion.Euler(8,0,0);
                var light=new GameObject("Workshop light",typeof(Light)).GetComponent<Light>(); light.type=LightType.Directional; light.intensity=1.2f; light.transform.rotation=Quaternion.Euler(50,-30,0);
                Box("Floor 8 x 6 m",new Vector3(0,-.1f,0),new Vector3(8,.2f,6));
                Box("Rear wall",new Vector3(0,1.5f,3),new Vector3(8,3,.15f));
                Box("Practice bench",new Vector3(workshop ? .8f : 1.5f,.85f,.4f),new Vector3(3.2f,.12f,1));
                if(!workshop) Box("Disconnected practice board",new Vector3(1.5f,1.25f,.6f),new Vector3(2,.65f,.08f));
                for(int i=0;i<(workshop ? 0 : 4);i++) {
                    Box("Tool proxy - " + HubToolsAssessment.ToolNames[i],new Vector3(.65f+i*.55f,1.05f,.1f),new Vector3(.12f,.25f,.12f));
                    var label=new GameObject("Tool label",typeof(TextMesh)).GetComponent<TextMesh>();
                    label.text=(i+1)+". "+HubToolsAssessment.ToolNames[i]; label.fontSize=32; label.characterSize=.017f; label.anchor=TextAnchor.MiddleCenter;
                    label.transform.position=new Vector3(.65f+i*.55f,1.4f,.1f);
                }
                var system=UiBuildKit.CreateEventSystem();
                system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                var provider=new GameObject("Training providers").AddComponent<ProductionTrainingProvider>();
                var providerData=new SerializedObject(provider); providerData.FindProperty("catalog").objectReferenceValue=catalog; providerData.ApplyModifiedPropertiesWithoutUndo();
                var canvas=UiBuildKit.CreateCanvasRoot();
                var panel=new GameObject("Training workflow",typeof(RectTransform),typeof(TrainingWorkflowScreen));
                panel.transform.SetParent(canvas.transform,false);
                var rect=panel.GetComponent<RectTransform>(); UiBuildKit.StretchFull(rect); rect.anchorMax=new Vector2(workshop ? .45f : .60f,1);
                var screen=new SerializedObject(panel.GetComponent<TrainingWorkflowScreen>());
                screen.FindProperty("providerSource").objectReferenceValue=provider;
                screen.FindProperty("style").objectReferenceValue=AssetDatabase.LoadAssetAtPath<UIStyleKit>("Assets/_CircuiTrain/UI/UIStyleKit.asset");
                screen.FindProperty("interactiveWorkshop").boolValue=workshop;
                screen.FindProperty("ohmarPrefab").objectReferenceValue=workshop ? ohmar : null;
                screen.FindProperty("toolVisuals").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HubToolVisualSet>(HubToolAssetPipeline.VisualPath);
                screen.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene,destination);
                AssetDatabase.SaveAssets();
            } finally {
                if(previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
            Debug.Log("Created " + destination + ". Open it and press Play. Development setup code: CIRCUITRAIN-DEV.");
        }
        static void Box(string name,Vector3 position,Vector3 size)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=size;
        }
    }
}
