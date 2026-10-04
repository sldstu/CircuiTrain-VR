using System;
using System.IO;
using System.Linq;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Repairs the development migration without rebuilding the user's Main artwork.</summary>
    [InitializeOnLoad]
    public static class MainUiRestoration
    {
        const string Request="Temp/circuitrain-main-ui.request";
        static MainUiRestoration() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if(EditorApplication.isPlaying) { EditorApplication.ExitPlaymode(); return; }
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Restore(); }
            catch(Exception ex) { File.WriteAllText("Docs/Validation/MainUiRestoration.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Restore Main Designed Access Flow")]
        public static void Restore()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop the preview first.");
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Resolve unsaved scene edits first; no edits were discarded.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            File.Copy(TrainingShellMigration.MainPath,"Temp/TrainingBackups/Main-before-access-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",false);
            var scene=SceneManager.GetSceneByPath(TrainingShellMigration.MainPath);
            bool opened=!scene.IsValid() || !scene.isLoaded;
            if(opened) scene=EditorSceneManager.OpenScene(TrainingShellMigration.MainPath,OpenSceneMode.Additive);
            try {
                var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var login=all.OfType<LoginScreen>().Single(); var flow=all.OfType<ScreenFlowController>().Single();
                login.gameObject.SetActive(true);
                var data=new SerializedObject(flow);
                data.FindProperty("initialScreen").intValue=(int)ScreenId.Login;
                var screens=data.FindProperty("screens");
                bool found=false;
                for(int i=0;i<screens.arraySize;i++) if(screens.GetArrayElementAtIndex(i).objectReferenceValue==login) found=true;
                if(!found) { int index=screens.arraySize; screens.arraySize++; screens.GetArrayElementAtIndex(index).objectReferenceValue=login; }
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save restored Main UI.");
                File.WriteAllText("Docs/Validation/MainUiRestoration.txt","RESTORED "+DateTime.UtcNow.ToString("O")+"\nMain starts at its original LoginScreen connected to the durable provider.\nDashboard -> original map -> Basic Tools -> HUB-TOOLS-01 -> original briefing -> tutorial.\nPlay Mode verification pending.\n");
            } finally { if(opened) EditorSceneManager.CloseScene(scene,true); }
        }
    }
}
