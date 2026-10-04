using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Shell;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Explicit, backed-up migration of the authored Main shell. Never rebuilds its layout.</summary>
    [InitializeOnLoad]
    public static class TrainingShellMigration
    {
        public const string MainPath="Assets/_CircuiTrain/Scenes/Main.unity";
        const string Request="Temp/circuitrain-shell-migration.request";
        static TrainingShellMigration() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Migrate(); }
            catch(Exception ex) { File.WriteAllText("Docs/Validation/TrainingShellMigration.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Connect Main to Production Training")]
        public static void Migrate()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Resolve unsaved scene changes first; no edits were discarded.");
            var catalog=AssetDatabase.LoadAssetAtPath<TrainingCatalog>("Assets/_CircuiTrain/Training/TrainingCatalog.asset");
            var ohmar=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CircuiTrain/Prefabs/Characters/manong_ohmar.prefab");
            if(catalog==null || ohmar==null) throw new InvalidOperationException("Import the catalog and Ohmar prefab first.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-training-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity";
            File.Copy(MainPath,backup,false);
            var scene=SceneManager.GetSceneByPath(MainPath);
            bool opened=!scene.IsValid() || !scene.isLoaded;
            if(opened) scene=EditorSceneManager.OpenScene(MainPath,OpenSceneMode.Additive);
            try {
                var components=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var services=components.OfType<UiServices>().Single();
                var flow=components.OfType<ScreenFlowController>().Single();
                if(components.OfType<TrainingShellScreen>().Any()) throw new InvalidOperationException("Main is already connected; migration was not reapplied.");
                var provider=services.gameObject.AddComponent<ProductionTrainingProvider>();
                Set(provider,"catalog",catalog);
                foreach(string field in new[]{"missionDataProviderSource","playerProgressProviderSource","sessionStateProviderSource","dailyDrillProviderSource"}) Set(services,field,provider);
                var dashboard=components.OfType<DashboardScreen>().Single();
                var host=new GameObject("Training Screen",typeof(RectTransform),typeof(TrainingShellScreen));
                host.transform.SetParent(dashboard.transform.parent,false);
                UiBuildKit.StretchFull(host.GetComponent<RectTransform>());
                var panel=new GameObject("Training workflow",typeof(RectTransform),typeof(TrainingWorkflowScreen));
                panel.transform.SetParent(host.transform,false);
                var rect=panel.GetComponent<RectTransform>(); UiBuildKit.StretchFull(rect); rect.anchorMax=new Vector2(.45f,1);
                var workflow=panel.GetComponent<TrainingWorkflowScreen>();
                Set(workflow,"providerSource",provider);
                Set(workflow,"style",AssetDatabase.LoadAssetAtPath<UIStyleKit>("Assets/_CircuiTrain/UI/UIStyleKit.asset"));
                Set(workflow,"ohmarPrefab",ohmar);
                Set(workflow,"toolVisuals",AssetDatabase.LoadAssetAtPath<HubToolVisualSet>(HubToolAssetPipeline.VisualPath));
                var data=new SerializedObject(workflow); data.FindProperty("interactiveWorkshop").boolValue=true; data.ApplyModifiedPropertiesWithoutUndo();
                Set(host.GetComponent<TrainingShellScreen>(),"workflow",workflow);
                var flowData=new SerializedObject(flow);
                flowData.FindProperty("initialScreen").intValue=(int)ScreenId.Login;
                var screens=flowData.FindProperty("screens");
                // LoginScreen adapts to the durable provider while preserving the designed access UI.
                if(screens.arraySize>0) { screens.InsertArrayElementAtIndex(screens.arraySize); screens.GetArrayElementAtIndex(screens.arraySize-1).objectReferenceValue=host.GetComponent<TrainingShellScreen>(); }
                flowData.ApplyModifiedPropertiesWithoutUndo();
                foreach(var access in components.OfType<LoginScreen>()) access.gameObject.SetActive(true);
                foreach(var debug in components.OfType<ShellDebugControls>()) UnityEngine.Object.DestroyImmediate(debug.gameObject);
                foreach(var component in components) if(component!=null && component.GetType().Namespace=="CircuiTrain.UI.Mock") UnityEngine.Object.DestroyImmediate(component);
                foreach(var map in components.OfType<MissionMapScreen>()) {
                    var mapData=new SerializedObject(map); var locations=mapData.FindProperty("locations");
                    var prefixes=new[]{new[]{"HUB-"},new[]{"RES-"},new[]{"SCH-"},new[]{"FAC-"},new[]{"PWR-"}};
                    if(locations.arraySize!=5) throw new InvalidOperationException("Expected the five authored map locations.");
                    for(int i=0;i<5;i++) {
                        // The legacy field is named MissionIds but this map stores module IDs.
                        var ids=catalog.missions.Where(m=>prefixes[i].Any(p=>m.id.StartsWith(p,StringComparison.Ordinal))).Select(m=>m.moduleId).Distinct().ToArray();
                        var list=locations.GetArrayElementAtIndex(i).FindPropertyRelative("MissionIds"); list.arraySize=ids.Length;
                        for(int j=0;j<ids.Length;j++) list.GetArrayElementAtIndex(j).stringValue=ids[j];
                    }
                    mapData.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Main scene save failed; original backup: "+backup);
                File.WriteAllText("Docs/Validation/TrainingShellMigration.txt","Saved Main production-provider integration "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\nPlay Mode validation required.\n");
            } finally { if(opened) EditorSceneManager.CloseScene(scene,true); }
        }
        static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
        {
            var data=new SerializedObject(target); data.FindProperty(field).objectReferenceValue=value; data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
