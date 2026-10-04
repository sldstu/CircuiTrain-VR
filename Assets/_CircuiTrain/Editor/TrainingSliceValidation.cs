using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>Editor Test Runner entry point, including an explicit local request when MCP is unavailable.</summary>
    [InitializeOnLoad]
    public static class TrainingSliceValidation
    {
        const string Request="Temp/circuitrain-training-validation.request";
        public const string Report="Docs/Validation/TrainingTests.xml";
        static TestRunnerApi runner;
        const string Pending="CircuiTrain.TrainingValidation.Pending";
        public static bool IsRunning => SessionState.GetBool(Pending,false);
        static TrainingSliceValidation()
        {
            EditorApplication.update+=PollRequest;
            // Keep result reporting attached when Test Runner reloads the scripting domain.
            TestRunnerApi.RegisterTestCallback(new Results());
        }
        static void PollRequest()
        {
            const string stopMain="Temp/circuitrain-stop-main-preview.request";
            if(File.Exists(stopMain) && !EditorApplication.isCompiling && !EditorApplication.isUpdating) {
                File.Delete(stopMain);
                if(SceneManager.GetActiveScene().path=="Assets/_CircuiTrain/Scenes/Main.unity" && EditorApplication.isPlaying)
                    EditorApplication.ExitPlaymode();
                return;
            }
            const string save="Temp/circuitrain-save-main-with-backup.request";
            if(File.Exists(save) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(save);
                try {
                    var scene=SceneManager.GetActiveScene();
                    const string path="Assets/_CircuiTrain/Scenes/Main.unity";
                    if(SceneManager.sceneCount!=1 || scene.path!=path) throw new InvalidOperationException("Expected only the Main scene. No other scene was saved.");
                    Directory.CreateDirectory("Temp/TrainingBackups");
                    string backup="Temp/TrainingBackups/Main-before-validation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")+".unity";
                    File.Copy(path,backup,false);
                    if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)) throw new IOException("Main could not be saved. Original disk copy retained at "+backup);
                    File.WriteAllText("Temp/circuitrain-main-save.txt","Saved Main with original disk backup: "+backup);
                } catch(Exception ex) { File.WriteAllText("Temp/circuitrain-main-save.txt",ex.ToString()); Debug.LogException(ex); }
                return;
            }
            const string inspect="Temp/circuitrain-training-inspect.request";
            if(File.Exists(inspect) && !EditorApplication.isCompiling && !EditorApplication.isUpdating) {
                File.Delete(inspect);
                var scenes=new System.Text.StringBuilder();
                scenes.AppendLine(DateTime.UtcNow.ToString("O")+" | playing="+EditorApplication.isPlaying);
                for(int i=0;i<SceneManager.sceneCount;i++) {
                    var scene=SceneManager.GetSceneAt(i);
                    scenes.AppendLine(scene.path+" | name="+scene.name+" | dirty="+scene.isDirty+" | loaded="+scene.isLoaded);
                }
                File.WriteAllText("Temp/circuitrain-training-scenes.txt",scenes.ToString());
            }
            const string refresh="Temp/circuitrain-training-refresh.request";
            if(File.Exists(refresh) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(refresh);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                return;
            }
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try {
                Run();
            } catch(Exception ex) { Debug.LogException(ex); Directory.CreateDirectory("Docs/Validation"); File.WriteAllText("Docs/Validation/TrainingValidationError.txt",ex.ToString()); }
        }
        [MenuItem("CircuiTrain/Training/Run EditMode Validation")]
        public static void Run()
        {
            if(runner!=null) throw new InvalidOperationException("Training tests are already running.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or resolve modified scenes before running training validation. No scene edits were discarded.");
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            runner=ScriptableObject.CreateInstance<TestRunnerApi>();
            SessionState.SetBool(Pending,true);
            runner.Execute(new ExecutionSettings(new Filter {testMode=TestMode.EditMode,assemblyNames=new[]{"CircuiTrain.Training.Tests"}}));
        }
        sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                if(SessionState.GetBool(Pending,false)) File.WriteAllText("Docs/Validation/TrainingTestProgress.txt","Started " + DateTime.UtcNow.ToString("O") + "\n");
            }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
            {
                if(SessionState.GetBool(Pending,false)) File.AppendAllText("Docs/Validation/TrainingTestProgress.txt",result.FullName+": "+result.TestStatus+"\n");
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                if(!SessionState.GetBool(Pending,false)) return;
                TestRunnerApi.SaveResultToFile(result,Report);
                SessionState.SetBool(Pending,false);
                Debug.Log("Training EditMode validation: " + result.TestStatus + " (" + result.PassCount + " passed, " + result.FailCount + " failed). " + Report);
                UnityEngine.Object.DestroyImmediate(runner); runner=null;
            }
        }
    }
}
