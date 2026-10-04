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
    /// <summary>Derives rack thumbnails from Main's supplied meshes; never changes the gameplay scene.</summary>
    [InitializeOnLoad]
    public static class MainToolRailIcons
    {
        const string Request="Temp/circuitrain-main-tool-icons.request";
        const string Folder="Assets/_CircuiTrain/Resources/WorkshopToolIcons";
        static readonly string[] Names={"Screwdriver","Meter","Pliers","Stripper"};
        static MainToolRailIcons() { EditorApplication.update+=Poll; }
        static void Poll()
        {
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
            for(int i=0;i<4;i++) Render(((FocusTarget)tools.GetArrayElementAtIndex(i).objectReferenceValue).gameObject,i);
            AssetDatabase.Refresh();
            for(int i=0;i<4;i++) {
                var importer=AssetImporter.GetAtPath(Folder+"/"+Names[i]+".png") as TextureImporter;
                if(importer==null) continue;
                importer.textureType=TextureImporterType.Default; importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp; importer.maxTextureSize=256; importer.SaveAndReimport();
            }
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
