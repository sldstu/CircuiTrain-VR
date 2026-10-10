using System;
using System.IO;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>Small serialized changes in the authored Main, without rebuilding its contents.</summary>
    [InitializeOnLoad]
    public static class MainLocationOneSetup
    {
        const string Request="Temp/circuitrain-main-location-one.request";
        static MainLocationOneSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(Request);
            try { Apply(); } catch(Exception ex) { File.WriteAllText("Temp/circuitrain-main-location-one.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Configure Main Location One")]
        public static void Apply()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Save the authored Main before configuring location one. No scene was rebuilt or discarded.");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CircuiTrain/Prefabs/Bosses/madame_short.prefab");
            if(prefab==null) throw new InvalidOperationException("Reviewed Madame Short prefab is missing.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-location-one-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var serialized=new SerializedObject(room); serialized.FindProperty("madameShortPrefab").objectReferenceValue=prefab; serialized.ApplyModifiedPropertiesWithoutUndo();
            var board=room.transform.Find("Disconnected practice board"); if(board!=null) board.gameObject.SetActive(false);
            var slots=serialized.FindProperty("destinations");
            for(int i=0;i<slots.arraySize;i++) {
                var slot=slots.GetArrayElementAtIndex(i).objectReferenceValue as Transform; if(slot!=null) slot.gameObject.SetActive(false);
            }
            EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
            if(!EditorSceneManager.SaveScene(room.gameObject.scene)) throw new IOException("Main save failed; original retained at "+backup);
            File.WriteAllText("Temp/circuitrain-main-location-one.txt","SAVED "+DateTime.UtcNow.ToString("O")+"\nReviewed boss prefab assigned; retired board and slips hidden.\nBackup: "+backup);
        }
    }
}
