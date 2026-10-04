using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    [InitializeOnLoad]
    public static class MainWorkbenchPolish
    {
        const string Request="Temp/circuitrain-main-bench-polish.request";
        static MainWorkbenchPolish() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Apply(); } catch(Exception ex) { File.WriteAllText("Temp/circuitrain-main-bench-polish.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Apply Main Bench Spacing and Meter Leads")]
        public static void Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(SceneManager.sceneCount!=1 || scene.path!=TrainingShellMigration.MainPath || scene.isDirty)
                throw new InvalidOperationException("Open only saved Main before applying this layout.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-bench-polish-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")+".unity";
            File.Copy(scene.path,backup,false);
            var room=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MainWorkshopExperience>(true)).Single();
            var wall=room.transform.Find("Env_Greybox_ToolWorkshop/Wall_Back").GetComponent<Renderer>().bounds;
            var bench=room.transform.Find("Repair workbench");
            var old=Bounds(bench);
            // Imported bench axes are rotated 90 degrees; its local Z controls the room's width.
            bench.localScale=Vector3.Scale(bench.localScale,new Vector3(1.20f/old.size.z,.94f/old.size.y,2.15f/old.size.x));
            var bounds=Bounds(bench);
            bench.position+=new Vector3(0,bounds.extents.y+.03f,wall.min.z-bounds.extents.z)-bounds.center;
            bounds=Bounds(bench);
            var data=new SerializedObject(room);
            foreach(string field in new[]{"tools","safetyTools"}) {
                var array=data.FindProperty(field);
                for(int i=0;i<array.arraySize;i++) {
                    var tool=(FocusTarget)array.GetArrayElementAtIndex(i).objectReferenceValue;
                    tool.transform.rotation=Quaternion.Euler(-90,180,0);
                    var body=Bounds(tool.transform); float max=Mathf.Max(body.size.x,body.size.y,body.size.z);
                    tool.transform.localScale*=.29f/max; body=Bounds(tool.transform);
                    var center=new Vector3(-.78f+i*.52f,bounds.max.y+body.extents.y+.018f,bounds.center.z-.10f);
                    tool.transform.position+=center-body.center;
                    var toolData=new SerializedObject(tool); toolData.FindProperty("lookAtOffset").vector3Value=center-tool.transform.position;
                    var pose=(Transform)toolData.FindProperty("framingPose").objectReferenceValue;
                    pose.position=center+new Vector3(0,.60f,-.48f); pose.LookAt(center); toolData.ApplyModifiedPropertiesWithoutUndo();
                    if(field=="tools") {
                        var destination=(Transform)data.FindProperty("destinations").GetArrayElementAtIndex(i).objectReferenceValue;
                        destination.position=tool.transform.position;
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tool.transform);
                }
            }
            var meter=(FocusTarget)data.FindProperty("tools").GetArrayElementAtIndex(1).objectReferenceValue;
            var leads=meter.GetComponent<MeterTestLeads>() ?? meter.gameObject.AddComponent<MeterTestLeads>();
            leads.Build(Material("Lead_Red",new Color(.66f,.025f,.015f)),Material("Lead_Black",new Color(.018f,.022f,.027f)),Material("Lead_Metal",new Color(.55f,.58f,.61f)));
            var visual=UnityEngine.Object.Instantiate(meter.gameObject);
            try {
                visual.name="Multimeter with permanent COM and V-ohm leads";
                foreach(var focus in visual.GetComponentsInChildren<FocusTarget>(true)) UnityEngine.Object.DestroyImmediate(focus);
                foreach(var ghost in visual.GetComponentsInChildren<GhostDemo>(true)) UnityEngine.Object.DestroyImmediate(ghost);
                foreach(var collider in visual.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                visual.transform.position=Vector3.zero; visual.transform.rotation=Quaternion.identity;
                PrefabUtility.SaveAsPrefabAsset(visual,"Assets/_CircuiTrain/Prefabs/Tools/Training/Multimeter_WithLeads.prefab");
            } finally { UnityEngine.Object.DestroyImmediate(visual); }
            var tutor=(FocusTarget)data.FindProperty("tutor").objectReferenceValue;
            tutor.transform.position=new Vector3(-1.58f,0,bounds.center.z-.03f);
            var tutorData=new SerializedObject(tutor); var tutorPose=(Transform)tutorData.FindProperty("framingPose").objectReferenceValue;
            tutorPose.position=new Vector3(-.65f,1.55f,bounds.center.z-1.55f); tutorPose.LookAt(tutor.transform.position+Vector3.up*1.35f);
            var camera=(Camera)data.FindProperty("roomCamera").objectReferenceValue;
            camera.transform.position=new Vector3(0,1.8f,bounds.center.z-2.5f); camera.transform.LookAt(new Vector3(0,1.0f,bounds.center.z+.05f));
            foreach(var item in new[]{bench,tutor.transform}) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/circuitrain-main-bench-polish.txt","SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\nBench: "+bounds+"\nRear wall clearance: "+(wall.min.z-bounds.max.z).ToString("0.00")+"m\nTool spacing: 0.52m; tool length: 0.29m\nPermanent red/black meter leads and reusable complete prefab saved.\n");
        }
        static Bounds Bounds(Transform root)
        {
            var leads=root.GetComponent<MeterTestLeads>(); if(leads!=null) return leads.BodyBounds;
            var renderers=root.GetComponentsInChildren<Renderer>(true); var b=renderers[0].bounds;
            foreach(var renderer in renderers.Skip(1)) b.Encapsulate(renderer.bounds); return b;
        }
        static Material Material(string name,Color color)
        {
            const string folder="Assets/_CircuiTrain/Art/Tools/Multimeter";
            string path=folder+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,path); }
            material.color=color; material.SetFloat("_Smoothness",.22f); EditorUtility.SetDirty(material); return material;
        }
    }
}
