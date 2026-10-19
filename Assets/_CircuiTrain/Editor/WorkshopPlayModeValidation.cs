using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Components;
using CircuiTrain.Vr;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>Opt-in, real-frame desktop input smoke. Creates a labeled internal learner.
    /// Never opens over dirty scenes or uses participant data. Hardware acceptance is separate.</summary>
    [InitializeOnLoad]
    public static partial class WorkshopPlayModeValidation
    {
        const string Pending="CircuiTrain.WorkshopSmoke.Pending", Previous="CircuiTrain.WorkshopSmoke.Previous";
        const string Request="Temp/circuitrain-workshop-playmode.request";
        const string ShellRequest="Temp/circuitrain-shell-playmode.request";
        const string ShellMode="CircuiTrain.WorkshopSmoke.ShellMode";
        const string Running="CircuiTrain.WorkshopSmoke.Running";
        const string RestoreUsername="CircuiTrain.WorkshopSmoke.RestoreUsername";
        const string RememberedUsername="CircuiTrain.LastAccountUsername";
        const string StopRequest="Temp/circuitrain-workshop-stop.request";
        static string Report => SessionState.GetBool(ShellMode,false) ? "Docs/Validation/TrainingShellPlayMode.txt" : "Docs/Validation/WorkshopPlayMode.txt";
        static IEnumerator routine;
        static bool ticking, exerciseCompleted;
        static int nextFrame;
        static double deadline;
        static Gamepad gamepad;
        static Mouse mouse;
        static Keyboard selectionKeyboard;
        static InputSettings originalInputSettings, smokeInputSettings;
        static InputDevice[] nativeInputDevices=Array.Empty<InputDevice>();
        static WorkshopPlayModeValidation()
        {
            EditorApplication.update+=Update;
            EditorApplication.playModeStateChanged+=ModeChanged;
            if(SessionState.GetBool(Running,false)) EditorApplication.delayCall+=()=> {
                File.AppendAllText(Report,"INTERRUPTED: scripts reloaded during the smoke test; rerun after compilation.\n");
                SessionState.SetBool(Running,false);
                if(EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            };
        }
        [MenuItem("CircuiTrain/Training/Run Workshop Play Mode Smoke")]
        public static void Run()
        {
            RunScene(false);
        }
        [MenuItem("CircuiTrain/Training/Run Main Shell Play Mode Smoke")]
        public static void RunShell()
        {
            RunScene(true);
        }
        static void RunScene(bool shell)
        {
            if(TrainingSliceValidation.IsRunning) throw new InvalidOperationException("Wait for EditMode validation to finish before starting Play Mode smoke.");
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before running smoke validation.");
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Resolve modified scenes before validation. No edits were discarded.");
            if(SceneManager.sceneCount!=1) throw new InvalidOperationException("Open a single saved scene before this smoke test.");
            if(!shell && !File.Exists(TrainingSliceBuilder.WorkshopScenePath)) TrainingSliceBuilder.BuildWorkshop();
            SessionState.SetString(Previous,SceneManager.GetActiveScene().path);
            SessionState.SetBool(ShellMode,shell);
            if(shell) {
                SessionState.SetBool(RestoreUsername,true);
                SessionState.SetBool(RestoreUsername+".Existed",PlayerPrefs.HasKey(RememberedUsername));
                SessionState.SetString(RestoreUsername+".Value",PlayerPrefs.GetString(RememberedUsername,""));
            }
            Directory.CreateDirectory("Docs/Validation"); File.WriteAllText(Report,"Started " + DateTime.UtcNow.ToString("O") + "\n");
            SessionState.SetBool(Pending,true);
            EditorSceneManager.OpenScene(shell ? TrainingShellMigration.MainPath : TrainingSliceBuilder.WorkshopScenePath);
            EditorApplication.EnterPlaymode();
        }
        static void ModeChanged(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Pending,false)) return;
            if(state==PlayModeStateChange.EnteredPlayMode) {
                SessionState.SetBool(Running,true);
                Application.runInBackground=true;
                if(SessionState.GetBool(ShellMode,false)) {
                    // Physical mouse motion must not overwrite the opt-in walkthrough's
                    // queued pointer samples. Restore every previously enabled device on exit.
                    nativeInputDevices=InputSystem.devices.Where(d=>d.enabled && (d is Mouse || d is Keyboard || d is Gamepad)).ToArray();
                    foreach(var device in nativeInputDevices) InputSystem.DisableDevice(device);
                    // Synthetic devices drive the actual Main actions without editing
                    // the project's input asset or requiring exclusive Editor focus.
                    // Main's MonoBehaviour focus/pause cancellation remains active.
                    originalInputSettings=InputSystem.settings;
                    smokeInputSettings=UnityEngine.Object.Instantiate(originalInputSettings);
                    smokeInputSettings.hideFlags=HideFlags.HideAndDontSave;
                    smokeInputSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    smokeInputSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    InputSystem.settings=smokeInputSettings;
                    File.AppendAllText(Report,"INPUT: temporary cloned settings route synthetic devices to Main; production settings are preserved.\n");
                    File.AppendAllText(Report,"INPUT: native pointer/controller devices are temporarily suspended for repeatable samples and restored on exit.\n");
                }
                Application.focusChanged+=RecordFocusChange;
                exerciseCompleted=false;
                routine=Exercise(); nextFrame=Time.frameCount+3; deadline=EditorApplication.timeSinceStartup+1200;
                if(SessionState.GetBool(ShellMode,false)) {
                    // One focus request for this explicitly requested smoke, after the Play Mode reload.
                    try {
                        var gameViewType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView",true);
                        EditorWindow.GetWindow(gameViewType).Focus();
                        File.AppendAllText(Report,"FOCUS: requested Main Game view once on entering Play Mode.\n");
                    } catch(Exception ex) { RecordFailure(ex); Cleanup(); EditorApplication.ExitPlaymode(); }
                }
            }
            if(state==PlayModeStateChange.ExitingPlayMode) Cleanup();
            if(state==PlayModeStateChange.EnteredEditMode) {
                SessionState.SetBool(Pending,false);
                string previous=SessionState.GetString(Previous,"");
                if(File.Exists(previous)) EditorSceneManager.OpenScene(previous);
            }
        }
        static void Update()
        {
            // CaptureScreenshot and other synchronous Editor work can pump another update while
            // the iterator's MoveNext is still executing. A reentrant compiler-generated iterator
            // can report false in that state, which must never be mistaken for test completion.
            if(ticking) return;
            ticking=true;
            try { Tick(); }
            finally { ticking=false; }
        }
        static void Tick()
        {
            if(File.Exists(StopRequest)) {
                File.Delete(StopRequest);
                if(SessionState.GetBool(Pending,false) && EditorApplication.isPlaying) {
                    File.AppendAllText(Report,"INTERRUPTED: explicit stop requested.\n");
                    Cleanup(); EditorApplication.ExitPlaymode();
                }
                return;
            }
            if((File.Exists(Request) || File.Exists(ShellRequest)) && !TrainingSliceValidation.IsRunning && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                bool shell=File.Exists(ShellRequest);
                File.Delete(shell ? ShellRequest : Request);
                try { RunScene(shell); } catch(Exception ex) { File.WriteAllText(Report,"FAILED TO START: " + ex); }
            }
            if(routine==null || !EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            try {
                if(EditorApplication.timeSinceStartup>deadline) throw new TimeoutException("Workshop smoke exceeded 1200 seconds.");
                if(Time.frameCount<nextFrame) return;
                // Main's pointer controller must observe each frame, particularly
                // when replay/storage lowers the frame rate during retry practice.
                // Holding a stale steering sample for three frames can overshoot.
                if(routine.MoveNext()) { nextFrame=Time.frameCount+(SessionState.GetBool(ShellMode,false) ? 1:3); return; }
                AssertFullRouteCompleted();
                File.AppendAllText(Report,"PASSED " + DateTime.UtcNow.ToString("O") + "\n");
            } catch(Exception ex) { RecordFailure(ex); }
            Cleanup(); EditorApplication.ExitPlaymode();
        }
        static void AssertFullRouteCompleted()
        {
            Check(exerciseCompleted,"The entire requested walkthrough reached its final completion sentinel");
            if(!SessionState.GetBool(ShellMode,false)) return;
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            var session=provider?.Training;
            // The shell smoke covers access, dashboard, map and briefing; the four board missions
            // are played by MainBoardPlayMode (CircuiTrain/Training/Run Location 1 Board Walkthrough).
            Check(session!=null && session.IsBoardCampaign && session.IsBasicsMission && session.Stage==TrainingStage.Orientation
                && session.Snapshot==null && provider.History().Length==0,
                "Main shell route reached Tool basics' welcome without creating assessment evidence");
        }
        static void RecordFailure(Exception exception)
        {
            var diagnostic=new StringBuilder("FAILED: ").Append(exception).AppendLine();
            diagnostic.Append("Focus/state: Application.isFocused=").Append(Application.isFocused)
                .Append("; EditorApplication.isPaused=").Append(EditorApplication.isPaused)
                .Append("; focusedWindow=").Append(EditorWindow.focusedWindow?.GetType().FullName ?? "none")
                .Append("; frame=").Append(Time.frameCount).Append("; deltaTime=").Append(Time.deltaTime)
                .Append("; unscaledDeltaTime=").Append(Time.unscaledDeltaTime)
                .Append("; approximateFps=").Append(Time.unscaledDeltaTime>0 ? (1f/Time.unscaledDeltaTime).ToString("0.##") : "unavailable")
                .Append("; timeScale=").Append(Time.timeScale).AppendLine();
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var session=room?.Session;
            if(session!=null) diagnostic.Append("Room session: mission=").Append(session.MissionId).Append("; stage=").Append(session.Stage)
                .Append("; lesson=").Append(session.Lesson).Append("; paused=").Append(session.Paused).Append("; savePending=").Append(session.SavePending).AppendLine();
            else diagnostic.AppendLine("Room session: unavailable");
            var practice=room?.PracticeController;
            if(practice!=null) {
                diagnostic.Append("Practice: enabled=").Append(practice.isActiveAndEnabled).Append("; inLesson=").Append(practice.InLesson)
                    .Append("; controlling=").Append(practice.Controlling).Append("; demoComplete=").Append(practice.DemoComplete)
                    .Append("; inputSuspended=").Append(DiagnosticPrivateFlag(practice,"inputSuspended")).AppendLine();
                var state=practice.State;
                if(state!=null) diagnostic.Append("Practice state: tool=").Append(state.Tool).Append("; selected=").Append(state.Selected)
                    .Append("; engaged=").Append(state.Engaged).Append("; aligned=").Append(state.Aligned)
                    .Append("; completed=").Append(state.Completed).Append("; phase=").Append(state.Phase)
                    .Append("; x=").Append(state.X).Append("; y=").Append(state.Y)
                    .Append("; progress=").Append(state.Progress).Append("; grip=").Append(state.Grip).AppendLine();
                else diagnostic.AppendLine("Practice state: unavailable");
                var destination=practice.OperationPoint(.65f,0);
                diagnostic.Append("Carry destination: screen=").Append(practice.WorkScreenPoint(destination))
                    .Append("; viewport=").Append(room.ViewCamera.WorldToViewportPoint(destination))
                    .Append("; camera active=").Append(room.OperationCamera.Active)
                    .Append("; detail=").Append(room.OperationCamera.DetailView).Append("; settled=").Append(room.OperationCamera.IsSettled)
                    .Append("; pointerActive=").Append(DiagnosticPrivateFlag(practice,"pointerActive"))
                    .Append("; pending=").Append(DiagnosticPrivateFlag(practice,"pointerAimPending"))
                    .Append("; nextInput=").Append(DiagnosticPrivateFlag(practice,"nextInput"))
                    .Append("; now=").Append(Time.unscaledTime).AppendLine();
            } else diagnostic.AppendLine("Practice controller: unavailable");
            var workbench=room?.WorkbenchController;
            diagnostic.Append("Workbench focusedWindow=").Append(DiagnosticPrivateFlag(workbench,"focusedWindow")).AppendLine();
            if(workbench!=null) {
                diagnostic.Append("Workbench input: owns=").Append(workbench.OwnsInput).Append("; armed=").Append(DiagnosticPrivateFlag(workbench,"armed"))
                    .Append("; inputHeld=").Append(DiagnosticPrivateFlag(workbench,"inputHeld")).Append("; pointerMode=").Append(DiagnosticPrivateFlag(workbench,"pointerMode"))
                    .Append("; focused=").Append(workbench.FocusedTarget).Append("; held=").Append(workbench.HeldTarget)
                    .Append("; overUI=").Append(EventSystem.current?.IsPointerOverGameObject()).Append("; cue=").Append(workbench.Cue).AppendLine();
                diagnostic.Append("Session selection: tool=").Append(session?.SelectedTool).Append("; job=").Append(session?.SelectedJob)
                    .Append("; mouse=").Append(mouse?.position.ReadValue()).Append("; pressed=").Append(mouse?.leftButton.isPressed).AppendLine();
                for(int i=0;i<4;i++) diagnostic.Append("Tool ").Append(i).Append(" screen=").Append(room.ViewCamera.WorldToScreenPoint(
                    session?.IsLocationOne==true ? room.ToolTargets[i].transform.position:workbench.TargetPosition(i))).AppendLine();
                if(session?.Snapshot!=null) diagnostic.Append("Recent actions: ").Append(string.Join(", ",session.Snapshot.events.TakeLast(8).Select(e=>e.action+":"+e.target+":"+e.value))).AppendLine();
            }
            File.AppendAllText(Report,diagnostic.ToString());
            string screenshot="Docs/Validation/"+(SessionState.GetBool(ShellMode,false) ? "Main" : "Workshop")+"SmokeFailure-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".png";
            Texture2D captured=null;
            try {
                captured=ScreenCapture.CaptureScreenshotAsTexture();
                if(captured==null) throw new InvalidOperationException("No Game view screenshot texture was available.");
                File.WriteAllBytes(screenshot,captured.EncodeToPNG());
                File.AppendAllText(Report,"Failure screenshot: "+screenshot+"\n");
            } catch(Exception captureException) { File.AppendAllText(Report,"Failure screenshot unavailable: "+captureException+"\n"); }
            finally { if(captured!=null) UnityEngine.Object.DestroyImmediate(captured); }
        }
        static string DiagnosticPrivateFlag(object target,string field) => target==null ? "unavailable" :
            target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(target)?.ToString() ?? "field unavailable";
        static void RecordFocusChange(bool focused)
        {
            File.AppendAllText(Report,"FOCUS: "+focused+" at "+DateTime.UtcNow.ToString("O")+"; frame="+Time.frameCount+"\n");
        }
        static void Cleanup()
        {
            Application.focusChanged-=RecordFocusChange;
            if(originalInputSettings!=null) InputSystem.settings=originalInputSettings;
            if(smokeInputSettings!=null) UnityEngine.Object.DestroyImmediate(smokeInputSettings);
            originalInputSettings=null; smokeInputSettings=null;
            if(SessionState.GetBool(RestoreUsername,false)) {
                if(SessionState.GetBool(RestoreUsername+".Existed",false)) PlayerPrefs.SetString(RememberedUsername,SessionState.GetString(RestoreUsername+".Value",""));
                else PlayerPrefs.DeleteKey(RememberedUsername);
                PlayerPrefs.Save(); SessionState.SetBool(RestoreUsername,false);
            }
            SessionState.SetBool(Running,false);
            (routine as IDisposable)?.Dispose(); routine=null;
            if(gamepad!=null && gamepad.added) InputSystem.RemoveDevice(gamepad);
            if(mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
            if(selectionKeyboard!=null && selectionKeyboard.added) InputSystem.RemoveDevice(selectionKeyboard);
            foreach(var device in nativeInputDevices) if(device.added && !device.enabled) InputSystem.EnableDevice(device);
            nativeInputDevices=Array.Empty<InputDevice>();
            gamepad=null; mouse=null;
        }
        static void Check(bool condition,string message)
        {
            if(!condition) throw new InvalidOperationException(message);
            File.AppendAllText(Report,"PASS " + message + "\n");
        }
        static void Click(string startsWith)
        {
            var workflow=UnityEngine.Object.FindAnyObjectByType<TrainingWorkflowScreen>();
            var button=workflow.GetComponentsInChildren<Button>().Single(b=>b.IsInteractable() && b.name.StartsWith(startsWith,StringComparison.Ordinal));
            button.onClick.Invoke();
        }
        /// <summary>A button on the VR setup card that a login opens.</summary>
        static Button VrButton(string name) => GameObject.Find("VR setup").GetComponentsInChildren<Button>().Single(b=>b.name==name);
        static void Press(GamepadButton button) => InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(button));
        static void Release() => InputSystem.QueueStateEvent(gamepad,new GamepadState());
        static IEnumerator Exercise()
        {
            // Automated runs keep accounts on this device: nothing reaches the class's Supabase project.
            CloudSettings.LocalOnly=true;
            bool shell=SessionState.GetBool(ShellMode,false);
            var flow=shell ? UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>() : null;
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Workshop provider started");
            var session=provider.Training;
            if(shell) {
                Check(flow!=null && flow.CurrentScreenId==ScreenId.Login,"Main starts at its original designed access screen");
                Check(!UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).Any(c=>c!=null && c.GetType().Namespace=="CircuiTrain.UI.Mock"),"Main contains no mock components");
                var services=UnityEngine.Object.FindAnyObjectByType<UiServices>();
                Check(ReferenceEquals(services.Training,provider) && ReferenceEquals(services.Progress,provider) && ReferenceEquals(services.Session,provider),"Shell providers resolve to durable training");
            }
            string testCode="WORKSHOP-SMOKE-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            if(shell) {
                var access=UnityEngine.Object.FindAnyObjectByType<LoginScreen>();
                Check(access!=null && access.IsShown,"Original branded login is visible");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainDesignedAccess.png"); yield return null;
                var data=new SerializedObject(access);
                ((Button)data.FindProperty("toRegisterLink").objectReferenceValue).onClick.Invoke(); yield return null;
                AccessFieldView Field(string name)=>(AccessFieldView)data.FindProperty(name).objectReferenceValue;
                foreach(string name in new[]{"firstNameField","lastNameField","usernameField","emailField","passwordField","confirmPasswordField"})
                    Check(Field(name).gameObject.activeInHierarchy,"Original registration field visible: "+name);
                int profilesBefore=provider.Profiles().Length;
                ((Button)data.FindProperty("registerSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                Check(provider.Profiles().Length==profilesBefore,"Incomplete registration cannot create a learner");
                Field("firstNameField").SetValue("Internal"); Field("lastNameField").SetValue("Smoke");
                Field("usernameField").SetValue(testCode); Field("emailField").SetValue(testCode+"@example.invalid");
                Field("passwordField").SetValue("internal-smoke-password"); Field("confirmPasswordField").SetValue("mismatch");
                ((Button)data.FindProperty("registerSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                Check(provider.Profiles().Length==profilesBefore,"Mismatched confirmation cannot create an account");
                Field("confirmPasswordField").SetValue("internal-smoke-password");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainRestoredRegistration.png"); yield return null;
                ((Button)data.FindProperty("registerSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                while(!((GameObject)data.FindProperty("loginView").objectReferenceValue).activeSelf) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Login && session.LearnerId==null,"Registration returns to login without signing in automatically");
                Check(Field("loginPasswordField").gameObject.activeInHierarchy,"Original login password field remains visible");
                Check(Field("loginIdField").Value==testCode,"Registration prefills the username for login");
                Field("loginPasswordField").SetValue("wrong-password");
                ((Button)data.FindProperty("loginSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                Check(session.LearnerId==null && flow.CurrentScreenId==ScreenId.Login,"Wrong password cannot enter training");
                Field("loginIdField").SetValue(testCode+"@example.invalid"); Field("loginPasswordField").SetValue("internal-smoke-password");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainRestoredLogin.png"); yield return null;
                ((Button)data.FindProperty("loginSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                // The login stays flat; the VR setup card comes before the home screen.
                for(float until=Time.realtimeSinceStartup+5;!VrSetupPanel.IsOpen && Time.realtimeSinceStartup<until;) yield return null;
                Check(VrSetupPanel.IsOpen && flow.CurrentScreenId==ScreenId.Login,"A successful login opens the card that asks how to play");
                Check(VrButton("Play on phone").IsInteractable() && VrButton("Play with VR glasses").IsInteractable()==VrSession.Supported,
                    "The phone is always a choice; in the Editor the VR glasses are off unless their preview is on");
                for(int i=0;i<3;i++) yield return null;
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainVrSetup.png"); yield return null;
                VrButton("Back").onClick.Invoke(); yield return null;
                Check(!VrSetupPanel.IsOpen && flow.CurrentScreenId==ScreenId.Login,"BACK on the card stays on the login");
                ((Button)data.FindProperty("loginSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                for(float until=Time.realtimeSinceStartup+5;!VrSetupPanel.IsOpen && Time.realtimeSinceStartup<until;) yield return null;
                Check(VrSetupPanel.IsOpen,"Logging in again opens the card again");
                // The glasses view, as on the phone (the Editor's preview switch is on for this part only).
                bool preferred=VrSession.Preferred; int preview=PlayerPrefs.GetInt(VrSession.EditorPreviewKey,0);
                PlayerPrefs.SetInt(VrSession.EditorPreviewKey,1); yield return null;
                try {
                    VrButton("Play with VR glasses").onClick.Invoke(); yield return null;
                    Check(VrSession.Running && VrSetupPanel.Fitting && flow.CurrentScreenId==ScreenId.Login && VrSession.Preferred,
                        "PLAY WITH VR GLASSES turns on the glasses view, asks to fit the picture and is remembered");
                    float size=VrSession.Size;
                    VrSession.Size=size+.1f; Check(Mathf.Abs(VrSession.Size-Mathf.Min(VrSession.MaxSize,size+.1f))<.001f,"The picture size can be changed and stays in range");
                    VrSession.Size=size;
                    for(int i=0;i<4;i++) yield return null;
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainVrFit.png"); yield return null; yield return null;
                    VrButton("Leave VR").onClick.Invoke(); yield return null;
                    Check(!VrSession.Running && VrSetupPanel.IsOpen && !VrSetupPanel.Fitting,"LEAVE VR on the fit page goes back to the choice, flat");
                    VrButton("Play with VR glasses").onClick.Invoke(); yield return null;
                    VrButton("Continue").onClick.Invoke(); yield return null;
                    for(float until=Time.realtimeSinceStartup+10;(flow.CurrentScreenId==ScreenId.Login || flow.IsTransitioning) && Time.realtimeSinceStartup<until;) yield return null;
                    Check(!VrSetupPanel.IsOpen && flow.CurrentScreenId==ScreenId.Dashboard && VrSession.Running,"CONTINUE goes on to the home screen in the glasses view");
                    for(int i=0;i<10;i++) yield return null;
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainVrDashboard.png"); yield return null; yield return null;
                } finally { PlayerPrefs.SetInt(VrSession.EditorPreviewKey,preview); VrSession.Preferred=preferred; }
                // The rest of this walkthrough checks the flat screen.
                VrSession.Exit(); yield return null;
                Check(!VrSession.Running,"The glasses view turns off");
                Check(provider.Account.username==testCode && provider.Account.learnerId==session.LearnerId && session.Learner.alias.StartsWith("LRN-",StringComparison.Ordinal),"Email/password login selects the account's automatically assigned learner record");
                // With class accounts on (the real setting), an account registered on this device still signs in,
                // here and with no network call, and the instructor link stays. Nothing is sent to Supabase.
                string deviceLearner=session.LearnerId;
                CloudSettings.LocalOnly=false;
                try {
                    flow.GoTo(ScreenId.Login); yield return null;
                    while(flow.IsTransitioning) yield return null;
                    var classLogin=UnityEngine.Object.FindAnyObjectByType<LoginScreen>(); var classData=new SerializedObject(classLogin);
                    Check(provider.CloudAccounts && !((Button)classData.FindProperty("toRegisterLink").objectReferenceValue).gameObject.activeInHierarchy,"With class accounts on, the game has no register link");
                    Check(!classLogin.GetComponentsInChildren<Button>(true).Any(b=>b.name=="InstructorAccess" && b.gameObject.activeInHierarchy),"The game has no instructor access link");
                    var registerRow=((Button)classData.FindProperty("toRegisterLink").objectReferenceValue).transform.parent;
                    Check(registerRow==null || !registerRow.gameObject.activeInHierarchy,"The game has no \"Don't have a profile?\" prompt");
                    {
                        var passwordBox=(AccessFieldView)classData.FindProperty("loginPasswordField").objectReferenceValue;
                        var reveal=passwordBox.Input.transform.Find(PasswordReveal.ButtonName)?.GetComponent<Button>();
                        Check(reveal!=null && reveal.gameObject.activeInHierarchy,"The password box has a SHOW button");
                        passwordBox.SetValue("secret-123");
                        reveal?.onClick.Invoke(); yield return null;
                        Check(passwordBox.Input.contentType==InputField.ContentType.Standard,"SHOW reveals the typed password");
                        ScreenCapture.CaptureScreenshot("Docs/Validation/MainLoginShowPassword.png"); yield return null; yield return null;
                        reveal?.onClick.Invoke(); yield return null;
                        Check(passwordBox.Input.contentType==InputField.ContentType.Password,"HIDE hides it again");
                        passwordBox.SetValue("");
                        // The step after a temporary password, as the student sees it.
                        typeof(LoginScreen).GetMethod("ShowNewPassword",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(classLogin,null);
                        for(int i=0;i<4;i++) yield return null;
                        Check(classLogin.NewPasswordShown,"A temporary password leads to \"Create a new password\"");
                        ScreenCapture.CaptureScreenshot("Docs/Validation/MainLoginNewPassword.png"); yield return null; yield return null;
                        classLogin.transform.Find("New password")?.gameObject.SetActive(false); yield return null;
                    }
                    Check(provider.DeviceAccount(testCode),"An account registered on this device is a device account, not a class-list student's");
                    ((AccessFieldView)classData.FindProperty("loginIdField").objectReferenceValue).SetValue(testCode);
                    ((AccessFieldView)classData.FindProperty("loginPasswordField").objectReferenceValue).SetValue("internal-smoke-password");
                    ((Button)classData.FindProperty("loginSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                    for(float until=Time.realtimeSinceStartup+10;!VrSetupPanel.IsOpen && Time.realtimeSinceStartup<until;) yield return null;
                    if(VrSetupPanel.IsOpen) VrButton("Play on phone").onClick.Invoke();
                    for(float until=Time.realtimeSinceStartup+10;(flow.CurrentScreenId==ScreenId.Login || flow.IsTransitioning) && Time.realtimeSinceStartup<until;) yield return null;
                    Check(flow.CurrentScreenId==ScreenId.Dashboard && session.LearnerId==deviceLearner && !provider.Cloud.SignedIn,
                        "With class accounts on, this device's own account still signs in to its progress, without Supabase");
                    Check(!VrSession.Running,"PLAY ON PHONE goes on with the flat screen");
                } finally { CloudSettings.LocalOnly=true; }
            } else {
                Click("Learner"); yield return null;
                var field=UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsInactive.Exclude).Single(f=>f.name=="Participant code");
                field.text=testCode;
                Click("Create learner"); yield return null;
            }
            if(shell) {
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Dashboard,"Local learner enters original dashboard");
                Check(provider.GetAllMissions().Count==16 && provider.GetLockState(BoardAssessment.BasicsMissionId)==CircuiTrain.UI.Data.MissionLockState.Unlocked &&
                    provider.GetLockState(BoardAssessment.ConnectMissionId)==CircuiTrain.UI.Data.MissionLockState.Locked && provider.GetLockState(BoardAssessment.MadameMissionId)==CircuiTrain.UI.Data.MissionLockState.Locked,
                    "The sixteen-part campaign opens Tool basics while later missions wait for their prerequisites");
                // A controller: the first push of the stick selects the dashboard's main button.
                gamepad=InputSystem.AddDevice<Gamepad>();
                for(int i=0;i<20;i++) yield return null;
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainDesignedDashboard.png"); yield return null;
                var dashboard=UnityEngine.Object.FindAnyObjectByType<DashboardScreen>();
                Check(dashboard.ContinueMissionId==BoardAssessment.BasicsMissionId && dashboard.ContinueKicker.StartsWith("LOCATION 1",StringComparison.Ordinal),
                    "The home screen's Continue card offers Location 1's Tool basics: "+dashboard.ContinueKicker);
                Check(dashboard.LogoPlaying,"The animated logo loops in the upper middle of the home screen");
                for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until && MusicPlayer.Level<.02f;) yield return null;
                Check(MusicPlayer.Track=="home" && MusicPlayer.Level>0 && MusicPlayer.Level<=MusicPlayer.Ceiling,"The home screen plays the home music, quietly: "+MusicPlayer.Track+" at "+MusicPlayer.Level.ToString("0.00"));
                foreach(var (panel,shot) in new[]{("Handbook","MainDashboardHandbook"),("Settings","MainDashboardSettings")}) {
                    var open=dashboard.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==panel);
                    Check(open!=null,"The home screen's menu has "+panel);
                    open?.onClick.Invoke(); for(int i=0;i<6;i++) yield return null;
                    Check(dashboard.OpenPanel==panel.ToLowerInvariant(),panel+" opens over the home screen");
                    ScreenCapture.CaptureScreenshot("Docs/Validation/"+shot+".png"); yield return null; yield return null;
                    dashboard.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Close")?.onClick.Invoke(); yield return null;
                    Check(dashboard.OpenPanel=="",panel+" closes again");
                }
                InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.down}); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad,new GamepadState()); yield return null; yield return null;
                var dashboardSelection=EventSystem.current.currentSelectedGameObject;
                Check(dashboardSelection!=null && dashboardSelection.transform.IsChildOf(dashboard.transform),"A controller selects a dashboard button as soon as it is used: "+(dashboardSelection!=null ? dashboardSelection.name:"none"));
                dashboard.OnMissionsPressed(); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.MissionSelect,"Dashboard Missions opens the original map");
                for(int i=0;i<45;i++) yield return null;
                var world=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.Map.MapWorldController>();
                var firstNode=world.NodeFor("loc-training-academy");
                Check(firstNode!=null && firstNode.State==CircuiTrain.UI.Map.MapLocationNode.NodeState.Available && firstNode.IsRecommended && firstNode.Marker!=null && firstNode.Marker.Plate.gameObject.activeInHierarchy,
                    "Location 1 is open, marked as the place to start, and has its name plate");
                Check(world.NodeFor("loc-residential-house").State==CircuiTrain.UI.Map.MapLocationNode.NodeState.Locked,"Location 2 stays locked for a new learner");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainDesignedMap.png"); yield return null;
                // The stick highlights locations; A opens one; B closes its mission list.
                Check(world.PadFocused==firstNode,"With a controller in use, the map opens with Location 1 highlighted, the next place to play");
                InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.right}); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad,new GamepadState()); yield return null; yield return null;
                Check(world.PadFocused!=null && world.PadFocused!=firstNode,"Pushing the stick again moves the highlight to another location: "+world.PadFocused?.LocationId);
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainMapControllerLocked.png"); yield return null;
                InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.left}); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad,new GamepadState()); yield return null; yield return null;
                Check(world.PadFocused==firstNode,"Pushing it back returns to Location 1");
                Press(GamepadButton.South); yield return null; Release(); yield return null;
                for(float until=Time.unscaledTime+4;Time.unscaledTime<until && UnityEngine.Object.FindAnyObjectByType<MissionMapScreen>().GetComponentsInChildren<ModuleListItemView>().Length==0;) yield return null;
                var popupRows=UnityEngine.Object.FindAnyObjectByType<MissionMapScreen>().GetComponentsInChildren<ModuleListItemView>();
                Check(popupRows.Length==4,"A opens Location 1's four missions");
                for(int i=0;i<4;i++) yield return null;
                var chosen=EventSystem.current.currentSelectedGameObject;
                Check(chosen!=null && chosen.GetComponentInParent<ModuleListItemView>()?.MissionId==BoardAssessment.BasicsMissionId,"The controller lands on Tool basics, the next mission");
                Check(popupRows.All(r=>r.GetComponentsInChildren<StarRatingView>(true).All(v=>!v.gameObject.activeInHierarchy)),"Mission cards show no stars");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainMissionCardsController.png"); yield return null;
                Press(GamepadButton.East); yield return null; Release(); yield return null; yield return null;
                Check(UnityEngine.Object.FindAnyObjectByType<MissionMapScreen>().GetComponentsInChildren<ModuleListItemView>().Length==0,"B closes the mission list");
                for(float until=Time.unscaledTime+1;Time.unscaledTime<until;) yield return null;
                flow.GoTo(ScreenId.MissionSelect,ScreenContext.ForLocation("loc-training-academy")); yield return null;
                while(flow.IsTransitioning) yield return null;
                var map=UnityEngine.Object.FindAnyObjectByType<MissionMapScreen>();
                var rows=map.GetComponentsInChildren<ModuleListItemView>();
                Check(rows.Count(r=>r.name.StartsWith("PopupMissionRow_",StringComparison.Ordinal))==4,"Location one shows exactly its four missions");
                Check(!rows.Any(r=>r.name.StartsWith("PopupModuleRow_",StringComparison.Ordinal)),"One location group opens directly without another module menu");
                var mission=rows.Single(r=>r.name=="PopupMissionRow_"+BoardAssessment.BasicsMissionId);
                Check(mission.GetComponentInChildren<Button>().interactable,"Tool basics can be selected from its real mission row");
                Check(!rows.Single(r=>r.name=="PopupMissionRow_"+BoardAssessment.ConnectMissionId).GetComponentInChildren<Button>().interactable,
                    "First connection stays locked before Tool basics");
                Check(!rows.Single(r=>r.name=="PopupMissionRow_"+BoardAssessment.MadameMissionId).GetComponentInChildren<Button>().interactable,
                    "Madame Short stays locked before First connection");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainDesignedMissionList.png"); yield return null;
                mission.GetComponentInChildren<Button>().onClick.Invoke(); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Briefing,"Mission row opens original briefing");
                for(int i=0;i<10;i++) yield return null;
                var briefing=UnityEngine.Object.FindAnyObjectByType<BriefingScreen>();
                Check(briefing.GetComponentsInChildren<ObjectiveRowView>().Length==4,"The briefing lists Tool basics' four steps");
                Check(!briefing.GetComponentsInChildren<Mask>().Any(m=>m.enabled && m.GetComponentInChildren<ObjectiveRowView>()!=null),"The objective rows are clipped by a rectangle mask, so they show");
                Check(!briefing.GetComponentsInChildren<Text>().Any(t=>t.name=="DifficultyLabel" && t.gameObject.activeInHierarchy),"The briefing shows no difficulty rating");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainDesignedBriefing.png"); yield return null;
                UnityEngine.Object.FindAnyObjectByType<BriefingScreen>().OnStartMissionPressed(); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Training && session.IsBasicsMission && session.Stage==TrainingStage.Orientation && session.Snapshot==null,
                    "Original briefing enters Tool basics' Ohmar welcome without assessment evidence");
            }
            if(shell) {
                var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
                Check(room!=null && room.isActiveAndEnabled,"Main must contain its real playable workshop");
                for(int i=0;i<90;i++) yield return null;
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainShellToolBasics.png"); yield return null;
                exerciseCompleted=true;
                yield break;
            }
            var station=UnityEngine.Object.FindAnyObjectByType<HubWorkshopInteraction>();
            var presentation=UnityEngine.Object.FindAnyObjectByType<HubToolPresentation>();
            Check(station!=null && presentation!=null,"Interactive scene wiring exists");
            Check(presentation.SuppliedVisualCount>0 && presentation.DisplayRoot.Find("tester/Supplied tool visual")!=null,"Supplied multimeter is bound through the visual set");
            Check(session.Stage==TrainingStage.Orientation,"Fresh profile begins orientation");
            Click("I have tried the controls"); yield return null;
            Check(presentation.DisplayRoot.Find("Manong Ohmar - workshop tutor")!=null,"Ohmar reviewed prefab present");
            var animator=presentation.DisplayRoot.Find("Manong Ohmar - workshop tutor").GetComponentInChildren<Animator>();
            Check(animator.GetBool("Talk"),"Ohmar talks during teaching");
            Click("Show demonstration"); yield return null;
            while(ShaderUtil.anythingCompiling) yield return null;
            yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/"+(shell ? "TrainingShell" : "Workshop")+"Teaching.png"); yield return null;
            Click("My turn"); yield return null;
            mouse=InputSystem.AddDevice<Mouse>(); gamepad=InputSystem.AddDevice<Gamepad>();
            var position=(Vector2)presentation.ViewCamera.WorldToScreenPoint(presentation.DisplayRoot.Find("pliers").position);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left)); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}); yield return null;
            Check(session.Stage==TrainingStage.Practice && session.Lesson==0 && session.Snapshot==null,"Pointer wrong practice retries without assessment");
            position=presentation.ViewCamera.WorldToScreenPoint(presentation.DisplayRoot.Find("screwdriver").position);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left)); yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=Vector2.zero}); yield return null;
            Check(session.Stage==TrainingStage.Teaching && session.Lesson==1,"Pointer correct practice advances");
            for(int i=1;i<4;i++) {
                Click("Show demonstration"); yield return null;
                if(i==1) {
                    while(ShaderUtil.anythingCompiling) yield return null;
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MultimeterTeaching.png"); yield return null;
                }
                Click("My turn"); yield return null;
                Press(GamepadButton.LeftShoulder); yield return null; Release(); yield return null;
                Check(station.OwnsNavigation && EventSystem.current.currentSelectedGameObject==null,"Controller owns workstation focus");
                for(int step=0;step<i;step++) { Press(GamepadButton.DpadRight); yield return null; Release(); yield return null; }
                Check(station.Commands.FocusedTarget==i,"D-pad moves between targets");
                Press(GamepadButton.South); yield return null; Release(); yield return null;
                Check(session.Lesson==i+1,"Controller practice advances once");
            }
            Check(session.Stage==TrainingStage.WorkstationRehearsal && provider.History().Length==0,"Tool introductions lead to unscored workstation rehearsal");
            Press(GamepadButton.LeftShoulder); yield return null; Release(); yield return null;
            station.Commands.Focus(9); Press(GamepadButton.South); yield return null; Release(); yield return null;
            Check(session.RehearsalStep==0 && session.Snapshot==null,"Premature review cannot skip rehearsal or create an attempt");
            station.Commands.Focus(8); Press(GamepadButton.South); yield return null; Release(); yield return null;
            station.Commands.Focus(4); Press(GamepadButton.South); yield return null; Release(); yield return null;
            station.Commands.Focus(0); Press(GamepadButton.North); yield return null; Release(); yield return null;
            Press(GamepadButton.South); yield return null; Release(); yield return null;
            InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}); yield return null; Release(); yield return null;
            Check(session.RehearsalStep==5 && session.Assignments()[0]==0,"Controller rehearses inspection, reading, selection and placement");
            InputSystem.QueueStateEvent(gamepad,new GamepadState {leftTrigger=1}); yield return null; Release(); yield return null;
            Check(session.RehearsalStep==6 && session.Assignments()[0]==-1,"Controller rehearses returning a placed tool");
            station.Commands.Focus(0); Press(GamepadButton.South); yield return null; Release(); yield return null;
            InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}); yield return null; Release(); yield return null;
            Press(GamepadButton.LeftShoulder); yield return null; Release(); yield return null;
            Click(HubToolsAssessment.SafetyOptions[0][1]); yield return null;
            Check(session.RehearsalStep==8 && session.Snapshot==null,"Incorrect safety practice stays unscored and requires correction");
            ScreenCapture.CaptureScreenshot("Docs/Validation/WorkshopRehearsalSafety.png"); yield return null;
            for(int q=0;q<4;q++) { Click(HubToolsAssessment.SafetyOptions[q][0]); yield return null; }
            Click("Review completed tray"); yield return null;
            Check(session.Stage==TrainingStage.Ready && provider.History().Length==0,"Completed workstation and safety rehearsal remains unscored");
            Click("Ready"); yield return null;
            Check(session.Snapshot.events.Count==0 && session.Assignments().All(i=>i<0),"Independent check starts with an empty tray and no rehearsal evidence");
            Press(GamepadButton.LeftShoulder); yield return null; Release(); yield return null;
            station.Commands.Focus(8); Press(GamepadButton.South); yield return null; Release(); yield return null;
            for(int i=0;i<4;i++) {
                station.Commands.Focus(4+i); Press(GamepadButton.South); yield return null; Release(); yield return null;
                station.Commands.Focus(i); Press(GamepadButton.North); yield return null; Release(); yield return null;
                Press(GamepadButton.South); yield return null; Release(); yield return null;
                InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}); yield return null; Release(); yield return null;
                Check(session.Assignments()[i]==i,"Controller confirms placement " + i);
            }
            int events=session.Snapshot.events.Count;
            Press(GamepadButton.Start); yield return null; Release(); yield return null;
            Check(session.Paused && !station.OwnsNavigation,"Start pauses and restores task controls");
            InputSystem.QueueStateEvent(gamepad,new GamepadState {leftTrigger=1}); yield return null; Release(); yield return null;
            Check(session.Snapshot.events.Count==events,"Paused trigger cannot change evidence");
            Click("Resume"); yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/WorkshopToolControls.png"); yield return null;
            int beforeTab=session.Snapshot.events.Count;
            Click("Safety / limits"); yield return null;
            Check(session.Snapshot.events.Count==beforeTab,"Switching task sections creates no assessed evidence");
            for(int i=0;i<4;i++) { Click(HubToolsAssessment.SafetyOptions[i][0]); yield return null; }
            Click("Review and submit"); yield return null;
            Click("Review completed tray"); yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/"+(shell ? "TrainingShell" : "Workshop")+"Assessment.png"); yield return null;
            Click("Submit and save result"); yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed,"UI submits saved 100-point pass");
            Check(!animator.GetBool("Talk"),"Ohmar is idle during assessment/result");
            var result=session.Result;
            string path=Path.Combine(Application.temporaryCachePath,"WorkshopSmoke",Guid.NewGuid().ToString("N"),"instructor.db");
            using(var teacher=new TrainingRepository(path)) {
                teacher.SetupInstructor("internal-smoke",TrainingJson.Hash("internal-smoke"),"738291");
                var student=teacher.AddStudent("INTERNAL-WORKSHOP-IMPORT",true);
                string transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                Check(teacher.StudentHistory(student.id).Length==1 && JsonUtility.ToJson(teacher.StudentHistory(student.id)[0])==JsonUtility.ToJson(result),"Instructor duplicate import retains identical saved evidence");
            }
            File.AppendAllText(Report,"Retained internal learner: " + session.Learner.alias + "\nSaved attempt: " + result.id + "\n");
            ScreenCapture.CaptureScreenshot("Docs/Validation/"+(shell ? "TrainingShell" : "Workshop")+"Result.png"); yield return null;
            if(shell) {
                Check(flow.CurrentScreenId==ScreenId.Training,"Saved result stays in reflective training screen");
                Click("Return to hub"); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Dashboard && !presentation.DisplayRoot.gameObject.activeInHierarchy && !station.OwnsNavigation,"Hub hides workshop rendering and input");
                Check(provider.GetRating(HubToolsAssessment.MissionId)==CircuiTrain.Missions.CompetencyRating.Competent,"Dashboard progress uses saved competent result");
                ScreenCapture.CaptureScreenshot("Docs/Validation/TrainingShellDashboard.png"); yield return null;
                flow.GoTo(ScreenId.MissionSelect,ScreenContext.ForLocation("loc-training-academy")); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.MissionSelect,"Canonical hub modules open on original map");
                ScreenCapture.CaptureScreenshot("Docs/Validation/TrainingShellMap.png"); yield return null;
                flow.GoTo(ScreenId.Briefing,ScreenContext.ForMission(HubToolsAssessment.MissionId,"loc-training-academy")); yield return null;
                while(flow.IsTransitioning) yield return null;
                UnityEngine.Object.FindAnyObjectByType<BriefingScreen>().OnStartMissionPressed(); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(flow.CurrentScreenId==ScreenId.Training && session.Stage==TrainingStage.Result && session.Result.id==result.id,"Briefing returns to saved workflow without a duplicate attempt");
                Click("My history / Share progress"); yield return null;
                Check(provider.History().Length==1,"Main history contains the single durable attempt");
                Click("Back"); yield return null;
                Click("Retry"); yield return null;
                Click("Review and submit"); yield return null;
                Click("Submit and save result"); yield return null;
                Check(session.Result.outcome==AttemptOutcome.Failed && provider.History().Length==2,"Intentional incomplete submission saves a failure");
                Check(provider.GetRating(HubToolsAssessment.MissionId)==CircuiTrain.Missions.CompetencyRating.Competent,"Later failure preserves the prior pass");
                Click("Retry"); yield return null;
                Click("Inspect disconnected practice board"); yield return null;
                for(int i=0;i<4;i++) {
                    Click("Read job "+(i+1)); yield return null;
                    Click("Inspect label · "+HubToolsAssessment.ToolNames[i]); yield return null;
                    Click("Choose · "+HubToolsAssessment.ToolNames[i]); yield return null;
                    Click("Confirm placement"); yield return null;
                }
                Click("Safety / limits"); yield return null;
                for(int i=0;i<4;i++) { Click(HubToolsAssessment.SafetyOptions[i][0]); yield return null; }
                Click("Review and submit"); yield return null;
                Click("Review completed tray"); yield return null;
                Click("Submit and save result"); yield return null;
                Check(session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed && provider.History().Length==3,"Retry through task controls saves a new pass");
                var expected=provider.History();
                using(var reopened=new TrainingRepository(Path.Combine(Application.persistentDataPath,"InternalDevelopment","circuitrain-v1.sqlite3")))
                    Check(reopened.History(session.LearnerId).Select(JsonUtility.ToJson).SequenceEqual(expected.Select(JsonUtility.ToJson)),"Reopened database retains pass, failure and retry evidence");
                using(var teacher=new TrainingRepository(Path.Combine(Path.GetDirectoryName(path),"retry-instructor.db"))) {
                    teacher.SetupInstructor("internal-smoke",TrainingJson.Hash("internal-smoke"),"738291");
                    var student=teacher.AddStudent("INTERNAL-SHELL-IMPORT",true);
                    var transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                    Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(expected.Select(JsonUtility.ToJson)),"Instructor repeated import retains all three exact attempts");
                }
                Check(provider.GetLockState(ToolSafetyAssessment.MissionId)==CircuiTrain.UI.Data.MissionLockState.Unlocked,"Saved first-mission pass unlocks Tool Safety Check");
                Click("Return to hub"); yield return null;
                while(flow.IsTransitioning) yield return null;
                flow.GoTo(ScreenId.Briefing,ScreenContext.ForMission(ToolSafetyAssessment.MissionId,"loc-training-academy")); yield return null;
                while(flow.IsTransitioning) yield return null;
                UnityEngine.Object.FindAnyObjectByType<BriefingScreen>().OnStartMissionPressed(); yield return null;
                while(flow.IsTransitioning) yield return null;
                Check(session.MissionId==ToolSafetyAssessment.MissionId && session.Stage==TrainingStage.SafetyPractice,"Second briefing enters saved unscored inspection practice");
                Check(!station.Commands.CanInteract && !presentation.DisplayRoot.gameObject.activeInHierarchy,"Mission-one workstation cannot emit evidence in mission two");
                var safetyPractice=SafetyUiSteps(); while(safetyPractice.MoveNext()) yield return null;
                Check(session.Stage==TrainingStage.Ready && provider.History().Length==3,"Thirty inspection practice actions create no scored attempt");
                Click("Ready"); yield return null;
                Check(session.Snapshot.events.Count==0 && !session.SafetyState.eyes,"Tool-safety assessment starts unchecked with PPE off");
                var safetyAssessment=SafetyUiSteps(); while(safetyAssessment.MoveNext()) yield return null;
                ScreenCapture.CaptureScreenshot("Docs/Validation/ToolSafetyAssessment.png"); yield return null;
                Click("Submit and save result"); yield return null;
                Check(session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed,"Tool-safety task controls save a twenty-item 100-point pass");
                ScreenCapture.CaptureScreenshot("Docs/Validation/ToolSafetyResult.png"); yield return null;
                Click("Retry"); yield return null;
                Click("Inspection cases"); yield return null;
                Click("View Screwdriver B"); yield return null;
                Click("Inspect condition"); yield return null;
                Click("Request simulated use"); yield return null;
                Check(session.Stage==TrainingStage.Assessment,"Use request alone cannot fail an attempt");
                Click("Confirm simulated use"); yield return null;
                Check(session.Stage==TrainingStage.Result && session.Result.reason==EndReason.SafetyStop && session.Result.failedGates.Single().id=="G2","Explicit unsafe-use confirmation freezes and saves G2 failure");
                Check(provider.GetRating(ToolSafetyAssessment.MissionId)==CircuiTrain.Missions.CompetencyRating.Competent,"Tool-safety failure retains earlier competence");
                using(var teacher=new TrainingRepository(Path.Combine(Path.GetDirectoryName(path),"safety-instructor.db"))) {
                    teacher.SetupInstructor("internal-smoke",TrainingJson.Hash("internal-smoke"),"738291");
                    var student=teacher.AddStudent("INTERNAL-SAFETY-IMPORT",true);
                    string transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                    Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(provider.History().Select(JsonUtility.ToJson)),"Mixed-mission instructor transfer retains all five exact attempts including G2");
                }
                string linkedLearner=session.LearnerId;
                flow.GoTo(ScreenId.Login); yield return null;
                while(flow.IsTransitioning) yield return null;
                var returning=UnityEngine.Object.FindAnyObjectByType<LoginScreen>(); var loginData=new SerializedObject(returning);
                ((AccessFieldView)loginData.FindProperty("loginIdField").objectReferenceValue).SetValue(testCode);
                ((AccessFieldView)loginData.FindProperty("loginPasswordField").objectReferenceValue).SetValue("internal-smoke-password");
                ((Button)loginData.FindProperty("loginSubmit").objectReferenceValue).onClick.Invoke(); yield return null;
                while(flow.CurrentScreenId==ScreenId.Login || flow.IsTransitioning) yield return null;
                Check(session.LearnerId==linkedLearner && provider.History().Length==5,"Username/password login returns to the same learner and all five saved attempts");
                var dashboardData=new SerializedObject(UnityEngine.Object.FindAnyObjectByType<DashboardScreen>());
                Check(((Text)dashboardData.FindProperty("sidebarFullNameValue").objectReferenceValue).text=="Internal Smoke" && ((Text)dashboardData.FindProperty("sidebarUsernameValue").objectReferenceValue).text=="@"+testCode,"Dashboard displays the account name and username");
            }
            exerciseCompleted=true;
        }
        static IEnumerator SafetyUiSteps()
        {
            foreach(var step in ToolSafetyLearning.Steps) {
                string tab=step.Action==TrainingAction.ReadRequirements ? "Task and PPE card":step.Action==TrainingAction.EquipPpe || step.Action==TrainingAction.ReadyCheck ? "Kit and final check":"Inspection cases";
                Click(tab); yield return null;
                if(int.TryParse(step.Target,out int item)) { Click("View "+ToolSafetyAssessment.Cases[item]); yield return null; }
                string caption;
                switch(step.Action) {
                    case TrainingAction.ReadRequirements: caption="Read task requirements"; break;
                    case TrainingAction.RotateItem: caption="Rotate inspection item"; break;
                    case TrainingAction.InspectCondition: caption="Inspect condition"; break;
                    case TrainingAction.ClassifyTool: caption=ToolSafetyAssessment.ReasonNames[Array.IndexOf(ToolSafetyAssessment.Reasons,step.Value)]; break;
                    case TrainingAction.TagTool: caption="Tag out of service"; break;
                    case TrainingAction.QuarantineTool: caption="Move to quarantine"; break;
                    case TrainingAction.ReplaceTool: caption="Select inspected replacement"; break;
                    case TrainingAction.ReportRating: caption="Report unreadable rating"; break;
                    case TrainingAction.EquipPpe: caption=step.Target=="eyes" ? "Equip eye protection":"Equip work gloves"; break;
                    case TrainingAction.UseTool: caption="Request simulated use"; break;
                    case TrainingAction.ReadyCheck: caption="Run final ready check"; break;
                    default: throw new InvalidOperationException("Unsupported safety smoke action.");
                }
                Click(caption); yield return null;
                if(step.Action==TrainingAction.UseTool) { Click("Confirm simulated use"); yield return null; }
                if(step.Id=="inspect-1") { ScreenCapture.CaptureScreenshot("Docs/Validation/ToolSafetyInspection.png"); yield return null; }
            }
        }
    }
}
