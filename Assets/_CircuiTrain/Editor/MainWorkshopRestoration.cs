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
    /// <summary>Restores the authored room and imported assets directly into Main.</summary>
    [InitializeOnLoad] public static class MainWorkshopRestoration
    {
        const string Request="Temp/circuitrain-main-workshop.request";
        const string InspectRequest="Temp/circuitrain-main-room-inspect.request";
        const string LayoutRequest="Temp/circuitrain-main-room-layout.request";
        static MainWorkshopRestoration() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(File.Exists(LayoutRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(LayoutRequest);
                try { CorrectLayout(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/MainRoomLayout.txt","FAILED: "+ex); Debug.LogException(ex); }
            }
            if(File.Exists(InspectRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating) {
                File.Delete(InspectRequest);
                var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
                var report=new System.Text.StringBuilder();
                if(room!=null) foreach(Transform child in room.transform) {
                    if(child.GetComponentsInChildren<Renderer>(true).Length==0) continue;
                    var renderers=child.GetComponentsInChildren<Renderer>(true);
                    var bounds=renderers[0].bounds; foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                    report.AppendLine(child.name+" pos="+child.position+" rot="+child.eulerAngles+" scale="+child.localScale+" bounds="+bounds);
                }
                if(room!=null) foreach(var tool in room.GetComponentsInChildren<FocusTarget>(true)) {
                    var renderers=tool.GetComponentsInChildren<Renderer>(true);
                    var bounds=renderers[0].bounds; foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                    report.AppendLine(tool.name+" pos="+tool.transform.position+" rot="+tool.transform.eulerAngles+" bounds="+bounds);
                }
                File.WriteAllText("Temp/circuitrain-main-room-bounds.txt",report.ToString());
            }
            if(!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(Request);
            try { Restore(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/MainWorkshopRestoration.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Restore In-Location Main Workshop")]
        public static void Restore()
        {
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save current scene edits before restoring the workshop.");
            var main=SceneManager.GetSceneByPath(TrainingShellMigration.MainPath);
            if(!main.IsValid() || !main.isLoaded) main=EditorSceneManager.OpenScene(TrainingShellMigration.MainPath);
            Directory.CreateDirectory("Temp/TrainingBackups");
            File.Copy(TrainingShellMigration.MainPath,"Temp/TrainingBackups/Main-before-room-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",false);
            var components=main.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            if(components.OfType<MainWorkshopExperience>().Any()) throw new InvalidOperationException("Main workshop already exists; adjust its scene objects directly.");
            var provider=components.OfType<ProductionTrainingProvider>().Single();
            var shell=components.OfType<TrainingShellScreen>().Single();
            var root=new GameObject("Ohmar's House and Garage"); SceneManager.MoveGameObjectToScene(root,main);
            var room=root.AddComponent<MainWorkshopExperience>();
            var environment=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CircuiTrain/Prefabs/Environments/Env_Greybox_ToolWorkshop.prefab");
            var env=(GameObject)PrefabUtility.InstantiatePrefab(environment,root.transform);
            env.transform.Find("Workbench")?.gameObject.SetActive(false);
            var bench=Import("Assets/_CircuiTrain/Art/Environment/HubWorkshop/Filipino repair workbench.glb",root.transform,"Repair workbench");
            Fit(bench,2.45f,new Vector3(0,.5f,1.9f));
            var shelf=Import("Assets/_CircuiTrain/Art/Environment/HubWorkshop/Parts-bin shelf.glb",root.transform,"Parts-bin shelf");
            Fit(shelf,1.5f,new Vector3(1.75f,.85f,2.6f));
            var board=Import("Assets/_CircuiTrain/Art/Environment/HubWorkshop/Basic circuit practice board.glb",root.transform,"Disconnected practice board");
            Fit(board,.75f,new Vector3(0,1.5f,2.83f));
            GameObject toolsObject;
            // Reuse the user's authored tool instances, including their imported materials.
            var source=EditorSceneManager.OpenScene("Assets/_CircuiTrain/Scenes/Modules/Mission_ToolWorkshop.unity",OpenSceneMode.Additive);
            try {
                toolsObject=UnityEngine.Object.Instantiate(source.GetRootGameObjects().Single(g=>g.name=="Tools"));
                toolsObject.name="Workbench tools"; SceneManager.MoveGameObjectToScene(toolsObject,main); toolsObject.transform.SetParent(root.transform,false);
            } finally { EditorSceneManager.CloseScene(source,true); }
            foreach(var hover in toolsObject.GetComponentsInChildren<ToolHover>(true)) UnityEngine.Object.DestroyImmediate(hover);
            var targets=toolsObject.GetComponentsInChildren<FocusTarget>().OrderBy(t=>t.transform.localPosition.x).ToArray();
            if(targets.Length!=4) throw new InvalidOperationException("Expected the four original imported tools.");
            var cameraObject=new GameObject("Workshop camera",typeof(Camera)); cameraObject.transform.SetParent(root.transform,false);
            var camera=cameraObject.GetComponent<Camera>(); camera.fieldOfView=62; camera.depth=10; camera.nearClipPlane=.03f; camera.farClipPlane=30;
            camera.transform.position=new Vector3(0,1.65f,-.65f); camera.transform.LookAt(new Vector3(0,1.0f,1.95f));
            var rig=cameraObject.AddComponent<FocusRig>(); Set(rig,"cam",camera); Number(rig,"vignetteStrength",0); Number(rig,"moveSeconds",1.1f);
            var destinations=new Transform[4];
            for(int i=0;i<4;i++) {
                Vector3 place=new Vector3(-.81f+i*.54f,1.10f,1.55f);
                Fit(targets[i].gameObject,.34f,place);
                var look=new GameObject("Tool focus "+i).transform; look.SetParent(root.transform,false); look.position=place;
                var data=new SerializedObject(targets[i]); data.FindProperty("lookAtOffset").vector3Value=place-targets[i].transform.position; data.ApplyModifiedPropertiesWithoutUndo();
                Pose(targets[i],root.transform,place+new Vector3(0,.4f,-.75f),place);
                foreach(var c in targets[i].GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                var collider=targets[i].gameObject.AddComponent<BoxCollider>(); var bounds=Bounds(targets[i].gameObject);
                collider.center=targets[i].transform.InverseTransformPoint(bounds.center); collider.size=new Vector3(bounds.size.x/targets[i].transform.lossyScale.x,bounds.size.y/targets[i].transform.lossyScale.y,bounds.size.z/targets[i].transform.lossyScale.z)*1.2f;
                targets[i].GetComponentInChildren<GhostDemo>()?.SetMotion(GhostDemo.MotionType.Bob);
                destinations[i]=new GameObject("Job "+(i+1)).transform; destinations[i].SetParent(root.transform,false); destinations[i].position=new Vector3(place.x,1.12f,2.07f);
            }
            var ohmar=Import("Assets/_CircuiTrain/Prefabs/Characters/manong_ohmar.prefab",root.transform,"Manong Ohmar");
            ohmar.transform.localPosition=new Vector3(-1.65f,0,2.0f); ohmar.transform.localRotation=Quaternion.Euler(0,180,0);
            var tutor=ohmar.AddComponent<FocusTarget>(); var tutorData=new SerializedObject(tutor); tutorData.FindProperty("label").stringValue="Manong Ohmar"; tutorData.FindProperty("lookAtOffset").vector3Value=new Vector3(0,1.45f,0); tutorData.ApplyModifiedPropertiesWithoutUndo();
            Pose(tutor,root.transform,new Vector3(-.65f,1.6f,.2f),ohmar.transform.position+Vector3.up*1.4f);
            var lightObject=new GameObject("Warm workshop light",typeof(Light)); lightObject.transform.SetParent(root.transform,false); lightObject.transform.position=new Vector3(0,2.4f,.9f);
            var light=lightObject.GetComponent<Light>(); light.type=LightType.Point; light.range=7; light.intensity=5; light.color=new Color(1,.88f,.72f); light.shadows=LightShadows.Soft;
            Set(room,"providerSource",provider); Set(room,"roomCamera",camera); Set(room,"focusRig",rig); Set(room,"tutor",tutor); Set(room,"tutorAnimator",ohmar.GetComponentInChildren<Animator>());
            var safetyTargets=new FocusTarget[4];
            for(int i=0;i<4;i++) {
                safetyTargets[i]=UnityEngine.Object.Instantiate(targets[new[]{0,0,1,2}[i]],toolsObject.transform);
                safetyTargets[i].name=ToolSafetyAssessment.Cases[i];
                var position=new Vector3(-.81f+i*.54f,1.10f,1.55f); Fit(safetyTargets[i].gameObject,.34f,position);
                var targetData=new SerializedObject(safetyTargets[i]); targetData.FindProperty("label").stringValue=ToolSafetyAssessment.Cases[i]; targetData.FindProperty("lookAtOffset").vector3Value=position-safetyTargets[i].transform.position; targetData.ApplyModifiedPropertiesWithoutUndo();
                Pose(safetyTargets[i],root.transform,position+new Vector3(0,.4f,-.75f),position);
                safetyTargets[i].gameObject.SetActive(false);
            }
            Array(room,"tools",targets); Array(room,"safetyTools",safetyTargets); Array(room,"destinations",destinations); Set(shell,"workshop",room);
            root.SetActive(true); EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main); AssetDatabase.SaveAssets();
            CorrectLayout();
            File.WriteAllText("Docs/Validation/MainWorkshopRestoration.txt","SAVED "+DateTime.UtcNow.ToString("O")+"\nMain now contains the room, supplied workbench/shelf/board, original four imported tools, Ohmar and focus camera. Test this Main route.\n");
        }
        static GameObject Import(string path,Transform parent,string name) { var source=AssetDatabase.LoadAssetAtPath<GameObject>(path); if(source==null) throw new InvalidOperationException("Missing supplied asset: "+path); var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent); go.name=name; return go; }
        static Bounds Bounds(GameObject go) { var renderers=go.GetComponentsInChildren<Renderer>(true); if(renderers.Length==0) throw new InvalidOperationException("Asset has no renderers: "+go.name); var b=renderers[0].bounds; foreach(var r in renderers.Skip(1)) b.Encapsulate(r.bounds); return b; }
        [MenuItem("CircuiTrain/Training/Correct Main Workshop Layout")]
        public static void CorrectLayout()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save Main before adjusting its workshop.");
            File.Copy(TrainingShellMigration.MainPath,"Temp/TrainingBackups/Main-before-layout-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",false);
            var root=room.transform;
            var environment=root.Find("Env_Greybox_ToolWorkshop");
            foreach(var renderer in environment.GetComponentsInChildren<Renderer>(true)) {
                string name=renderer.name;
                string material=name.StartsWith("Wall") || name=="Ceiling" ? "Plaster":name=="Floor" ? "Concrete":name.StartsWith("Window") ? "Window":name=="Pegboard" ? "Pegboard":"Timber";
                var color=material=="Plaster" ? new Color(.69f,.68f,.61f):material=="Concrete" ? new Color(.27f,.31f,.32f):material=="Window" ? new Color(.36f,.58f,.65f):material=="Pegboard" ? new Color(.34f,.39f,.35f):new Color(.23f,.16f,.10f);
                renderer.sharedMaterials=Enumerable.Repeat(RoomMaterial(material,color),Math.Max(1,renderer.sharedMaterials.Length)).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            var bench=root.Find("Repair workbench").gameObject;
            bench.transform.rotation=Quaternion.Euler(0,90,0);
            var size=Bounds(bench).size;
            bench.transform.localScale=Vector3.Scale(bench.transform.localScale,new Vector3(2.45f/size.x,1.0f/size.y,2.45f/size.x));
            var b=Bounds(bench); bench.transform.position+=new Vector3(0,.54f,1.9f)-b.center;
            b=Bounds(bench);
            var board=root.Find("Disconnected practice board").gameObject;
            board.transform.rotation=Quaternion.LookRotation(Vector3.left,Vector3.back);
            Fit(board,.75f,new Vector3(0,1.73f,2.80f));
            var shelf=root.Find("Parts-bin shelf").gameObject;
            var shelfBounds=Bounds(shelf); shelf.transform.position+=new Vector3(1.72f,shelfBounds.extents.y+.04f,2.61f)-shelfBounds.center;
            var data=new SerializedObject(room);
            foreach(string field in new[]{"tools","safetyTools"}) {
                var array=data.FindProperty(field);
                for(int i=0;i<array.arraySize;i++) {
                    var tool=(FocusTarget)array.GetArrayElementAtIndex(i).objectReferenceValue;
                    tool.transform.rotation=Quaternion.Euler(-90,180,0);
                    var bounds=Bounds(tool.gameObject);
                    Vector3 center=new Vector3(-.81f+i*.54f,b.max.y+bounds.extents.y+.015f,1.58f);
                    tool.transform.position+=center-bounds.center;
                    var targetData=new SerializedObject(tool);
                    targetData.FindProperty("lookAtOffset").vector3Value=center-tool.transform.position;
                    var pose=(Transform)targetData.FindProperty("framingPose").objectReferenceValue;
                    pose.position=center+new Vector3(0,.60f,-.48f); pose.LookAt(center);
                    targetData.ApplyModifiedPropertiesWithoutUndo();
                    if(field=="tools") { var destination=(Transform)data.FindProperty("destinations").GetArrayElementAtIndex(i).objectReferenceValue; destination.position=tool.transform.position+Vector3.forward*.57f; }
                }
            }
            var camera=(Camera)data.FindProperty("roomCamera").objectReferenceValue;
            camera.transform.position=new Vector3(0,1.90f,-.70f); camera.transform.LookAt(new Vector3(0,1.08f,1.9f));
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.18f,.22f,.24f);
            var tutor=(FocusTarget)data.FindProperty("tutor").objectReferenceValue;
            tutor.transform.position=new Vector3(-1.78f,0,1.94f);
            var tutorData=new SerializedObject(tutor); var tutorPose=(Transform)tutorData.FindProperty("framingPose").objectReferenceValue;
            tutorPose.position=new Vector3(-.68f,1.65f,.27f); tutorPose.LookAt(tutor.transform.position+Vector3.up*1.38f);
            foreach(var item in new[]{bench.transform,board.transform,shelf.transform,tutor.transform}) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            foreach(var text in room.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UnityEngine.UI.Text>(true)))
                if(text.name=="Note" && text.text.Contains("Local profile only"))
                    text.text="Your account and progress are saved on this device. Sign in with your username or email and password.";
            EditorSceneManager.MarkSceneDirty(room.gameObject.scene); EditorSceneManager.SaveScene(room.gameObject.scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/Validation/MainRoomLayout.txt","SAVED "+DateTime.UtcNow.ToString("O")+"\nAssigned URP room materials, grounded/widened the supplied bench, laid existing tools on its surface, mounted the supplied practice board and updated real Main camera poses.\n");
        }
        static Material RoomMaterial(string name,Color color)
        {
            const string folder="Assets/_CircuiTrain/Art/Environment/HubWorkshop/Materials";
            Directory.CreateDirectory(folder);
            string path=folder+"/Main_"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,path); }
            material.SetColor("_BaseColor",color); material.SetFloat("_Smoothness",.18f); EditorUtility.SetDirty(material); return material;
        }
        static void Fit(GameObject go,float maximum,Vector3 center) { var b=Bounds(go); go.transform.localScale*=maximum/Mathf.Max(b.size.x,b.size.y,b.size.z); b=Bounds(go); go.transform.position+=center-b.center; }
        static void Pose(FocusTarget target,Transform root,Vector3 position,Vector3 look) { var pose=new GameObject(target.name+" camera pose").transform; pose.SetParent(root,false); pose.position=position; pose.LookAt(look); Set(target,"framingPose",pose); }
        static void Set(UnityEngine.Object o,string field,UnityEngine.Object value) { var s=new SerializedObject(o); s.FindProperty(field).objectReferenceValue=value; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Number(UnityEngine.Object o,string field,float value) { var s=new SerializedObject(o); s.FindProperty(field).floatValue=value; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Array(UnityEngine.Object o,string field,UnityEngine.Object[] values) { var s=new SerializedObject(o); var a=s.FindProperty(field); a.arraySize=values.Length; for(int i=0;i<values.Length;i++) a.GetArrayElementAtIndex(i).objectReferenceValue=values[i]; s.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
