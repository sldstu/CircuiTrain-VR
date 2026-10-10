using System;
using System.IO;
using System.Linq;
using System.Text;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>Polishes the authored Main and mentor prefab without rebuilding the room.</summary>
    [InitializeOnLoad]
    public static class MainPresentationPolish
    {
        const string Request="Temp/circuitrain-main-presentation.request";
        const string Report="Temp/circuitrain-main-presentation.txt";
        const string Detail="Assets/_CircuiTrain/Art/Characters/manong_ohmar/Detailed/";
        const string Materials="Assets/_CircuiTrain/Art/Environment/HubWorkshop/Materials/";
        static MainPresentationPolish() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Apply(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Training/Polish Main Mentor and Walls")]
        public static void Apply()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save the authored Main before polishing its presentation.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-presentation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            foreach(string path in new[]{"WorkshopPresentation/PartGlow","WorkshopPresentation/BackgroundBlur"}) {
                var shader=Resources.Load<Shader>(path);
                if(shader==null || ShaderUtil.GetShaderMessages(shader).Any(m=>m.severity.ToString()=="Error"))
                    throw new InvalidOperationException("Presentation shader failed to import: "+path);
            }
            var log=new StringBuilder("SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+"\n");
            string modelPath=Detail+"manong_ohmar_Detailed.fbx";
            AssetDatabase.ImportAsset(modelPath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.animationType=ModelImporterAnimationType.Generic; importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true; importer.optimizeGameObjects=false; importer.isReadable=false; importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var source=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(source.Length!=3) throw new InvalidOperationException("Ohmar requires three detailed skinned LODs.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(Detail+"manong_ohmar_Detailed_URP.mat");
            if(material==null) {
                material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_CircuiTrain/Art/Characters/manong_ohmar/Mobile/manong_ohmar_URP.mat"));
                material.name="manong_ohmar_Detailed_URP"; AssetDatabase.CreateAsset(material,Detail+"manong_ohmar_Detailed_URP.mat");
            }
            ConfigureTexture(Detail+"manong_ohmar_BaseColor.png",false,2048);
            ConfigureTexture(Detail+"manong_ohmar_Normal.png",true,2048);
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Detail+"manong_ohmar_BaseColor.png"));
            material.SetTexture("_MainTex",material.GetTexture("_BaseMap"));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Detail+"manong_ohmar_Normal.png"));
            EditorUtility.SetDirty(material);
            string prefabPath="Assets/_CircuiTrain/Prefabs/Characters/manong_ohmar.prefab";
            File.Copy(prefabPath,"Temp/TrainingBackups/Ohmar-before-presentation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".prefab",false);
            var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try { ReplaceMeshes(prefab,source,material,log); PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            // Preserve Main's transform, FocusTarget, camera poses and all authored overrides.
            ReplaceMeshes(room.transform.Find("Manong Ohmar").gameObject,source,material,log);

            CreatePlasterTextures();
            var plaster=AssetDatabase.LoadAssetAtPath<Material>(Materials+"Main_Plaster.mat");
            plaster.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Materials+"Main_PlasterColor.png"));
            plaster.SetTexture("_MainTex",plaster.GetTexture("_BaseMap"));
            plaster.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Materials+"Main_PlasterNormal.png"));
            plaster.EnableKeyword("_NORMALMAP"); plaster.SetFloat("_BumpScale",.65f); plaster.SetFloat("_Smoothness",.10f);
            EditorUtility.SetDirty(plaster);
            int walls=0;
            foreach(var renderer in room.transform.Find("Env_Greybox_ToolWorkshop").GetComponentsInChildren<Renderer>(true)) {
                if(!renderer.name.StartsWith("Wall",StringComparison.Ordinal) && renderer.name!="Ceiling") continue;
                renderer.sharedMaterial=plaster; PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); walls++;
            }
            log.AppendLine("Textured plaster and normal maps assigned to "+walls+" wall/ceiling pieces.");
            EditorSceneManager.MarkSceneDirty(room.gameObject.scene); EditorSceneManager.SaveScene(room.gameObject.scene);
            AssetDatabase.SaveAssets(); File.WriteAllText(Report,log.ToString());
        }
        static void ReplaceMeshes(GameObject host,SkinnedMeshRenderer[] source,Material material,StringBuilder log)
        {
            var bones=host.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var renderer in host.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                var replacement=source.Single(s=>s.name==renderer.name);
                renderer.sharedMesh=replacement.sharedMesh;
                renderer.bones=replacement.bones.Select(b=>bones[b.name]).ToArray();
                renderer.rootBone=bones[replacement.rootBone.name]; renderer.localBounds=replacement.localBounds;
                renderer.sharedMaterial=material; EditorUtility.SetDirty(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                log.AppendLine(renderer.name+": "+renderer.sharedMesh.GetIndexCount(0)/3+" triangles, "+renderer.bones.Length+" bones.");
            }
            var group=host.GetComponentInChildren<LODGroup>();
            var lods=group.GetLODs();
            for(int i=0;i<lods.Length;i++) lods[i].screenRelativeTransitionHeight=i==0 ? .28f:i==1 ? .12f:.025f;
            group.SetLODs(lods); group.RecalculateBounds(); PrefabUtility.RecordPrefabInstancePropertyModifications(group);
            if(host.GetComponentInChildren<Animator>().runtimeAnimatorController==null)
                throw new InvalidOperationException("Ohmar's authored animator controller is required.");
        }
        static void ConfigureTexture(string path,bool normal,int size)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal ? TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.maxTextureSize=size; importer.mipmapEnabled=true; importer.isReadable=false;
            importer.wrapMode=TextureWrapMode.Repeat;
            var mobile=importer.GetPlatformTextureSettings("Android"); mobile.overridden=true; mobile.maxTextureSize=Mathf.Min(1024,size);
            mobile.format=normal ? TextureImporterFormat.ASTC_4x4:TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(mobile); importer.SaveAndReimport();
        }
        static void CreatePlasterTextures()
        {
            const int size=512;
            var heights=new float[size*size]; var colors=new Color[size*size]; var normals=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(float)x/size,v=(float)y/size;
                float large=TileNoise(u,v,5,13),grain=TileNoise(u,v,90,37),pores=TileNoise(u,v,180,67);
                float shade=.89f+(large-.5f)*.15f+(grain-.5f)*.055f;
                if(pores<.30f) shade-=.04f;
                colors[y*size+x]=new Color(shade*1.02f,shade,shade*.965f,1);
                heights[y*size+x]=grain*.6f+pores*.4f;
            }
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float dx=heights[y*size+(x+1)%size]-heights[y*size+(x+size-1)%size];
                float dy=heights[((y+1)%size)*size+x]-heights[((y+size-1)%size)*size+x];
                var n=new Vector3(-dx*1.1f,-dy*1.1f,1).normalized;
                normals[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
            SaveTexture(Materials+"Main_PlasterColor.png",colors,size); SaveTexture(Materials+"Main_PlasterNormal.png",normals,size);
            ConfigureTexture(Materials+"Main_PlasterColor.png",false,size); ConfigureTexture(Materials+"Main_PlasterNormal.png",true,size);
        }
        static float TileNoise(float u,float v,float frequency,float seed)
        {
            float a=Mathf.PerlinNoise(u*frequency+seed,v*frequency+seed);
            float b=Mathf.PerlinNoise((u-1)*frequency+seed,v*frequency+seed);
            float c=Mathf.PerlinNoise(u*frequency+seed,(v-1)*frequency+seed);
            float d=Mathf.PerlinNoise((u-1)*frequency+seed,(v-1)*frequency+seed);
            return Mathf.Lerp(Mathf.Lerp(a,b,u),Mathf.Lerp(c,d,u),v);
        }
        static void SaveTexture(string path,Color[] pixels,int size)
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true); texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
