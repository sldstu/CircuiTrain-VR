using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Derives rack thumbnails from Main's supplied meshes; never changes the gameplay scene.</summary>
    [InitializeOnLoad]
    public static class MainToolRailIcons
    {
        const string Request="Temp/circuitrain-main-tool-icons.request";
        const string MeterRequest="Temp/circuitrain-meter-icon.request";
        const string Folder="Assets/_CircuiTrain/Resources/WorkshopToolIcons";
        static readonly string[] Names={"Screwdriver","Meter","Pliers","Stripper"};
        static MainToolRailIcons() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(File.Exists(MeterRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(MeterRequest);
                try { BuildBoardMeterIcon(); File.WriteAllText("Temp/circuitrain-meter-icon.txt","Built the board multimeter rack icon "+DateTime.UtcNow.ToString("O")); }
                catch(Exception ex) { File.WriteAllText("Temp/circuitrain-meter-icon.txt",ex.ToString()); Debug.LogException(ex); }
                return;
            }
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Build(); File.WriteAllText("Temp/circuitrain-main-tool-icons.txt","Built supplied-tool thumbnails "+DateTime.UtcNow.ToString("O")); }
            catch(Exception ex) { File.WriteAllText("Temp/circuitrain-main-tool-icons.txt",ex.ToString()); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Build Main Tool Rack Icons")]
        public static void Build()
        {
            if(SceneManager.GetActiveScene().path!="Assets/_CircuiTrain/Scenes/Main.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved Main scene outside Play Mode to derive its icons.");
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null) throw new InvalidOperationException("Main workshop is missing.");
            var data=new SerializedObject(room); var tools=data.FindProperty("tools");
            Directory.CreateDirectory(Folder);
            // The Meter slot comes from the board multimeter (BuildBoardMeterIcon), not the older imported meter.
            for(int i=0;i<4;i++) if(i!=1) Render(((FocusTarget)tools.GetArrayElementAtIndex(i).objectReferenceValue).gameObject,i);
            AssetDatabase.Refresh();
            for(int i=0;i<4;i++) {
                var importer=AssetImporter.GetAtPath(Folder+"/"+Names[i]+".png") as TextureImporter;
                if(importer==null) continue;
                importer.textureType=TextureImporterType.Default; importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp; importer.maxTextureSize=256; importer.SaveAndReimport();
            }
        }
        /// <summary>
        /// The rack's Meter slot shows the multimeter Location 1's board and Tool basics use. It is
        /// rendered from a temporary, unsaved copy far above the room; Main itself is not changed.
        /// </summary>
        [MenuItem("CircuiTrain/Training/Build Board Meter Rack Icon")]
        public static void BuildBoardMeterIcon()
        {
            const string mainPath="Assets/_CircuiTrain/Scenes/Main.unity";
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=mainPath || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Open the saved Main scene outside Play Mode.");
            if(scene.isDirty) throw new InvalidOperationException("Main has unsaved edits. Nothing was rendered.");
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null) throw new InvalidOperationException("Main workshop is missing.");
            var camera=(Camera)new SerializedObject(room).FindProperty("roomCamera").objectReferenceValue;
            var data=camera.GetComponent<UniversalAdditionalCameraData>();
            var pose=(camera.transform.position,camera.transform.rotation);
            bool orthographic=camera.orthographic, post=data!=null && data.renderPostProcessing;
            float size=camera.orthographicSize, near=camera.nearClipPlane, far=camera.farClipPlane;
            var clear=camera.clearFlags; var background=camera.backgroundColor;
            GameObject root=null;
            const int width=256, height=192;
            try {
                root=new GameObject("Board multimeter icon") {hideFlags=HideFlags.DontSave};
                root.transform.position=new Vector3(0,60,0);
                var meter=root.AddComponent<WorkshopMultimeter>(); meter.Build();
                foreach(var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags=HideFlags.DontSave;
                meter.SetMode(MeterMode.Ohms); meter.Show("0.2",false);
                // A key and a fill light for the capture only, matching the other rack thumbnails.
                foreach(var (euler,intensity) in new[]{(new Vector3(65,-25,0),1.7f),(new Vector3(50,150,0),.55f)}) {
                    var lamp=new GameObject("Icon light") {hideFlags=HideFlags.DontSave}; lamp.transform.SetParent(root.transform,false);
                    lamp.transform.rotation=Quaternion.Euler(euler);
                    var light=lamp.AddComponent<Light>(); light.type=LightType.Directional; light.intensity=intensity; light.shadows=LightShadows.None;
                }
                var renderers=root.GetComponentsInChildren<Renderer>();
                var bounds=renderers[0].bounds; foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                camera.orthographic=true; camera.orthographicSize=Mathf.Max(bounds.size.z*.54f,bounds.size.x*.54f/(width/(float)height));
                camera.nearClipPlane=.01f; camera.farClipPlane=3; camera.aspect=width/(float)height;
                camera.transform.SetPositionAndRotation(bounds.center+Vector3.up*1.2f,Quaternion.LookRotation(Vector3.down,Vector3.forward));
                camera.clearFlags=CameraClearFlags.SolidColor;
                if(data!=null) data.renderPostProcessing=false;
                // Two backgrounds give each pixel's coverage, so the icon keeps soft, transparent edges.
                var onBlack=Capture(camera,Color.black,width,height); var onWhite=Capture(camera,Color.white,width,height);
                var pixels=new Color32[width*height];
                for(int i=0;i<pixels.Length;i++) {
                    Color b=onBlack[i], w=onWhite[i];
                    float alpha=Mathf.Clamp01(1-((w.r-b.r)+(w.g-b.g)+(w.b-b.b))/3f);
                    pixels[i]=alpha<.004f ? new Color32(0,0,0,0):(Color32)new Color(Mathf.Clamp01(b.r/alpha),Mathf.Clamp01(b.g/alpha),Mathf.Clamp01(b.b/alpha),alpha);
                }
                if(pixels.All(p=>p.a==0)) throw new InvalidOperationException("The board multimeter icon rendered empty.");
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
                texture.SetPixels32(pixels); texture.Apply();
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Folder+"/Meter.png",texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            } finally {
                camera.transform.SetPositionAndRotation(pose.Item1,pose.Item2);
                camera.orthographic=orthographic; camera.orthographicSize=size; camera.nearClipPlane=near; camera.farClipPlane=far;
                camera.clearFlags=clear; camera.backgroundColor=background; camera.ResetAspect();
                if(data!=null) data.renderPostProcessing=post;
                if(root!=null) UnityEngine.Object.DestroyImmediate(root);
                // Nothing temporary may reach disk: reload the saved scene if anything was marked.
                if(SceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(mainPath,OpenSceneMode.Single);
            }
            AssetDatabase.ImportAsset(Folder+"/Meter.png",ImportAssetOptions.ForceUpdate);
            if(AssetImporter.GetAtPath(Folder+"/Meter.png") is TextureImporter importer) {
                importer.textureType=TextureImporterType.Default; importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp; importer.maxTextureSize=256; importer.SaveAndReimport();
            }
        }
        static Color[] Capture(Camera camera,Color background,int width,int height)
        {
            camera.backgroundColor=background;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32) {antiAliasing=8};
            target.Create(); var previous=RenderTexture.active;
            try {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=target});
                RenderTexture.active=target;
                var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
                image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
                var pixels=image.GetPixels(); UnityEngine.Object.DestroyImmediate(image);
                return pixels;
            } finally { RenderTexture.active=previous; target.Release(); UnityEngine.Object.DestroyImmediate(target); }
        }
        static void Render(GameObject source,int index)
        {
            var preview=new PreviewRenderUtility(); RenderTexture target=null; Texture2D texture=null;
            var previous=RenderTexture.active;
            try {
                var clone=UnityEngine.Object.Instantiate(source); preview.AddSingleGO(clone);
                clone.SetActive(true); clone.transform.position=Vector3.zero;
                foreach(var behaviour in clone.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled=false;
                var leads=clone.GetComponent<MeterTestLeads>();
                if(index==1 && leads!=null) {
                    // Show the recognizable supplied body at rack scale; operating cables appear in-world.
                    var accessories=leads.NegativeSocket!=null ? leads.NegativeSocket.parent:null;
                    if(accessories!=null) accessories.gameObject.SetActive(false);
                }
                var renderers=clone.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                var bounds=renderers[0].bounds; foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
                var camera=preview.camera; camera.orthographic=true;
                camera.orthographicSize=Mathf.Max(bounds.size.z*.61f,bounds.size.x*.61f/(256f/192f));
                camera.nearClipPlane=.01f; camera.farClipPlane=5; camera.cullingMask=-1;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.035f,.12f,.13f,0);
                camera.transform.position=bounds.center+Vector3.up*1.5f; camera.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
                var light=preview.lights[0]; light.type=LightType.Directional; light.intensity=1.7f;
                light.transform.rotation=Quaternion.Euler(65,-25,0);
                var fill=preview.lights[1]; fill.type=LightType.Directional; fill.intensity=.55f;
                fill.transform.rotation=Quaternion.Euler(50,150,0);
                preview.ambientColor=new Color(.25f,.25f,.25f);
                preview.BeginPreview(new Rect(0,0,256,192),GUIStyle.none);
                foreach(var filter in clone.GetComponentsInChildren<MeshFilter>()) {
                    var renderer=filter.GetComponent<MeshRenderer>();
                    if(renderer==null || !renderer.enabled || filter.sharedMesh==null) continue;
                    var materials=renderer.sharedMaterials;
                    for(int part=0;part<filter.sharedMesh.subMeshCount;part++)
                        preview.DrawMesh(filter.sharedMesh,filter.transform.localToWorldMatrix,materials[Mathf.Min(part,materials.Length-1)],part);
                    renderer.enabled=false;
                }
                preview.Render(true);
                var rendered=preview.EndPreview();
                target=new RenderTexture(256,192,0,RenderTextureFormat.ARGB32); target.Create(); Graphics.Blit(rendered,target); RenderTexture.active=target;
                texture=new Texture2D(256,192,TextureFormat.RGBA32,false); texture.ReadPixels(new Rect(0,0,256,192),0,0); texture.Apply();
                var pixels=texture.GetPixels32();
                if(pixels.All(p=>p.Equals(pixels[0]))) throw new InvalidOperationException("The supplied "+Names[index]+" thumbnail rendered empty.");
                File.WriteAllBytes(Folder+"/"+Names[index]+".png",texture.EncodeToPNG());
            } finally {
                RenderTexture.active=previous;
                if(target!=null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
                if(texture!=null) UnityEngine.Object.DestroyImmediate(texture);
                preview.Cleanup();
            }
        }
    }
}
