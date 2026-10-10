using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Preserve the user's actual Main scene; build only the newly authored character motion.</summary>
    [InitializeOnLoad]
    public static class MainShortCircuitSetup
    {
        const string Request="Temp/circuitrain-short-setup.request";
        static MainShortCircuitSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try {
                var main=SceneManager.GetSceneByPath(TrainingShellMigration.MainPath);
                if(!main.IsValid() || !main.isLoaded) throw new InvalidOperationException("Keep the actual Main scene open. No other scene was replaced.");
                Directory.CreateDirectory("Temp/TrainingBackups");
                File.Copy(TrainingShellMigration.MainPath,"Temp/TrainingBackups/Main-before-short-circuit-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity");
                if(main.isDirty && !EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Main scene save did not succeed.");
                MadameShortAnimationBuilder.Build();
                File.WriteAllText("Docs/Validation/MainShortSetup.txt","Saved authored Main without rebuilding. Six character animations built and mesh-validated. "+DateTime.UtcNow.ToString("O"));
            } catch(Exception ex) { File.WriteAllText("Docs/Validation/MainShortSetup.txt","FAILED: "+ex); Debug.LogException(ex); }
        }
    }
}
