using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>Updates Main's existing decorative mount without rebuilding the authored room.</summary>
    [InitializeOnLoad]
    public static class MainWallDecorationPolish
    {
        const string Request="Temp/circuitrain-main-wall-decoration.request";
        const string Report="Temp/circuitrain-main-wall-decoration.txt";
        const string Folder="Assets/_CircuiTrain/Art/Environment/HubWorkshop/Materials";
        static MainWallDecorationPolish() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Apply(); }
            catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Training/Polish Main Decorative Wall Mount")]
        public static void Apply()
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(FindObjectsInactive.Include);
            if(room==null || room.gameObject.scene.path!=TrainingShellMigration.MainPath || room.gameObject.scene.isDirty)
                throw new InvalidOperationException("Open and save Main before applying the decorative wall mount.");
            var panel=room.transform.Find("Env_Greybox_ToolWorkshop/Pegboard");
            var circuit=room.transform.Find("Disconnected practice board");
            if(panel==null || circuit==null) throw new InvalidOperationException("Main's supplied wall circuit and existing mounting panel are required.");
            var renderer=panel.GetComponent<Renderer>();
            var timber=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Main_Timber.mat");
            if(renderer==null || timber==null) throw new InvalidOperationException("Main's existing timber material or mounting renderer is missing.");
            Directory.CreateDirectory("Temp/TrainingBackups");
            string backup="Temp/TrainingBackups/Main-before-wall-decoration-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".unity";
            File.Copy(TrainingShellMigration.MainPath,backup,false);
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Main_WallCircuitTimber.mat");
            if(wood==null) { wood=new Material(timber) { name="Main_WallCircuitTimber" }; AssetDatabase.CreateAsset(wood,Folder+"/Main_WallCircuitTimber.mat"); }
            wood.SetColor("_BaseColor",new Color(.53f,.32f,.17f));
            wood.SetColor("_Color",new Color(.53f,.32f,.17f));
            wood.SetFloat("_Smoothness",.17f);
            wood.SetTexture("_BaseMap",WoodGrain());
            EditorUtility.SetDirty(wood);
            renderer.sharedMaterial=wood;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);

            // Keep the supplied circuit model, including its original timber patches. Its native
            // back face sits immediately in front of the mount; the rest of the room is untouched.
            var circuitRenderers=circuit.GetComponentsInChildren<Renderer>(true);
            if(circuitRenderers.Length==0) throw new InvalidOperationException("The supplied wall circuit has no renderer.");
            var bounds=circuitRenderers[0].bounds;
            foreach(var part in circuitRenderers.Skip(1)) bounds.Encapsulate(part.bounds);
            float panelFace=renderer.bounds.min.z;
            circuit.position+=Vector3.forward*(panelFace-.002f-bounds.max.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(circuit);
            foreach(var collider in circuit.GetComponentsInChildren<Collider>(true).Concat(panel.GetComponentsInChildren<Collider>(true))) {
                collider.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
            EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
            EditorSceneManager.SaveScene(room.gameObject.scene); AssetDatabase.SaveAssets();
            File.WriteAllText(Report,"SAVED "+DateTime.UtcNow.ToString("O")+"\nBackup: "+backup+
                "\nExisting panel uses brown timber with subtle grain; supplied circuit retained in front of it.\nWall circuit and mount colliders disabled; no wall focus or inspection target is created.\n");
        }

        static Texture2D WoodGrain()
        {
            string path=Folder+"/Main_WallCircuitGrain.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture!=null) return texture;
            const int width=512,height=256;
            texture=new Texture2D(width,height,TextureFormat.RGBA32,true) { name="Main_WallCircuitGrain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear };
            var pixels=new Color[width*height];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) {
                float u=(float)x/width,v=(float)y/height;
                float warp=Mathf.PerlinNoise(u*2.8f+7,v*5.2f+11)*1.7f;
                float bands=Mathf.Sin(v*185+warp*3.4f+u*2.1f);
                float fine=Mathf.PerlinNoise(u*3+31,v*110+17);
                float grain=Mathf.Clamp01(.78f+bands*.045f+(fine-.5f)*.13f);
                // A few subdued join lines read as narrow timber boards rather than a flat green sheet.
                float join=Mathf.Repeat(v*4,1); if(join<.006f) grain*=.8f;
                pixels[y*width+x]=new Color(grain,grain,grain,1);
            }
            texture.SetPixels(pixels); texture.Apply(true,true);
            AssetDatabase.CreateAsset(texture,path); return texture;
        }
    }
}
