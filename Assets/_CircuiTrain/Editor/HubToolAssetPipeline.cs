using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Publishes explicitly reviewed tool roles, never raw source meshes.</summary>
    [InitializeOnLoad]
    public static class HubToolAssetPipeline
    {
        const string Root="Assets/_CircuiTrain/Art/Tools/Multimeter";
        public const string VisualPath="Assets/_CircuiTrain/Training/HubToolVisuals.asset";
        public const string PrefabPath="Assets/_CircuiTrain/Prefabs/Tools/Training/Multimeter_Identification.prefab";
        const string Request="Temp/circuitrain-tool-assets.request";
        static HubToolAssetPipeline() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Publish(); }
            catch(Exception ex) { Directory.CreateDirectory("Docs/Validation"); File.WriteAllText("Docs/Validation/ToolAssetIntegration.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Publish Reviewed Tool Visuals")]
        public static void Publish()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before publishing assets.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Resolve unsaved scene changes first. No scene edits were discarded.");
            string modelPath=Root+"/Multimeter_Identification.fbx", texturePath=Root+"/Multimeter_BaseColor.png";
            AssetDatabase.Refresh();
            var importer=AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if(importer==null) throw new InvalidOperationException("Run Tools/ToolPipeline/prepare_multimeter.py first.");
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.importAnimation=false; importer.addCollider=false; importer.isReadable=false;
            importer.SaveAndReimport();
            var textureImporter=(TextureImporter)AssetImporter.GetAtPath(texturePath);
            textureImporter.maxTextureSize=1024; textureImporter.mipmapEnabled=true; textureImporter.isReadable=false;
            textureImporter.SetPlatformTextureSettings(new TextureImporterPlatformSettings {name="Android",overridden=true,maxTextureSize=1024,format=TextureImporterFormat.ASTC_6x6});
            textureImporter.SaveAndReimport();
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) throw new InvalidOperationException("URP Lit shader missing.");
            var body=Material(Root+"/Multimeter.mat",shader,Color.white);
            body.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            var blank=Material(Root+"/BlankDisplay.mat",shader,new Color(.25f,.34f,.29f));
            EditorUtility.SetDirty(body);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var instance=UnityEngine.Object.Instantiate(source);
            int triangles=0;
            try {
                instance.name="Multimeter - identification only";
                foreach(var filter in instance.GetComponentsInChildren<MeshFilter>(true)) {
                    var mesh=filter.sharedMesh;
                    for(int s=0;s<mesh.subMeshCount;s++) triangles+=(int)mesh.GetIndexCount(s)/3;
                    var renderer=filter.GetComponent<MeshRenderer>();
                    renderer.sharedMaterials=Enumerable.Repeat(filter.name=="BlankDisplay" ? blank : body,mesh.subMeshCount).ToArray();
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
                if(triangles>500 || triangles==0) throw new InvalidOperationException("Unexpected multimeter triangle count: "+triangles);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(instance,PrefabPath);
            } finally { UnityEngine.Object.DestroyImmediate(instance); }
            var visuals=AssetDatabase.LoadAssetAtPath<HubToolVisualSet>(VisualPath);
            if(visuals==null) { visuals=ScriptableObject.CreateInstance<HubToolVisualSet>(); AssetDatabase.CreateAsset(visuals,VisualPath); }
            // Preserve any subsequent owner-approved mappings for the other three roles.
            var entries=(visuals.entries ?? Array.Empty<HubToolVisualSet.Entry>()).Where(e=>e!=null && e.toolId!="tester").ToList();
            entries.Add(new HubToolVisualSet.Entry {toolId="tester",prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),displayEuler=new Vector3(0,180,0),displayScale=2.5f});
            visuals.entries=entries.ToArray(); EditorUtility.SetDirty(visuals); AssetDatabase.SaveAssets();
            foreach(var path in new[]{TrainingShellMigration.MainPath,TrainingSliceBuilder.WorkshopScenePath,TrainingSliceBuilder.ScenePath}) Bind(path,visuals);
            Directory.CreateDirectory("Docs/Validation");
            File.WriteAllText("Docs/Validation/ToolAssetIntegration.txt","Published "+DateTime.UtcNow.ToString("O")+"\nMultimeter triangles: "+triangles+"\nMain, HubToolsWorkshop and HubToolsSlice use serialized visual set.\nOnly tester role mapped; three correct tool models still required.\nPlay Mode and visual review required.\n");
        }
        static Material Material(string path,Shader shader,Color color)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null) { material=new Material(shader); AssetDatabase.CreateAsset(material,path); }
            material.shader=shader; material.color=color; material.SetFloat("_Metallic",0); material.SetFloat("_Smoothness",.2f);
            EditorUtility.SetDirty(material); return material;
        }
        static void Bind(string path,HubToolVisualSet visuals)
        {
            if(!File.Exists(path)) return;
            var scene=SceneManager.GetSceneByPath(path); bool opened=!scene.IsValid() || !scene.isLoaded;
            if(opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try {
                foreach(var screen in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TrainingWorkflowScreen>(true))) {
                    var data=new SerializedObject(screen); data.FindProperty("toolVisuals").objectReferenceValue=visuals; data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save tool visuals in "+path);
            } finally { if(opened) EditorSceneManager.CloseScene(scene,true); }
        }
    }
}
