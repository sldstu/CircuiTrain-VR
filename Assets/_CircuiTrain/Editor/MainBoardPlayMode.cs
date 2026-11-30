using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.HUD;
using CircuiTrain.Vr;
using CircuiTrain.UI.Style;
using CircuiTrain.UI.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Opt-in walkthrough of Location 1's four board missions in the real Main scene. Creates a
    /// labelled internal account, uses synthetic mouse input for the hands-on board gestures and
    /// the recorded board API for the remaining steps, and saves screenshots for review.
    /// </summary>
    [InitializeOnLoad]
    public static partial class MainBoardPlayMode
    {
        const string Request="Temp/circuitrain-board-playmode.request";
        const string StopRequest="Temp/circuitrain-board-stop.request";
        const string ClearSettingsRequest="Temp/circuitrain-clear-settings.request";
        const string RoomDumpRequest="Temp/circuitrain-room-dump.request";
        // Location 1's walkthrough, or Location 2's (MainBoardPlayMode.House.cs) while its run is on.
        static string Report => PowerRun ? "Docs/Validation/PowerPlayMode.txt":FactoryRun ? "Docs/Validation/FactoryPlayMode.txt":LabRun ? "Docs/Validation/LabPlayMode.txt":HouseRun ? "Docs/Validation/HousePlayMode.txt":"Docs/Validation/BoardPlayMode.txt";
        static string Folder => PowerRun ? "Docs/Validation/PowerPlayMode":FactoryRun ? "Docs/Validation/FactoryPlayMode":LabRun ? "Docs/Validation/LabPlayMode":HouseRun ? "Docs/Validation/HousePlayMode":"Docs/Validation/BoardPlayMode";
        const string Pending="CircuiTrain.BoardSmoke.Pending", Running="CircuiTrain.BoardSmoke.Running";
        static IEnumerator routine;
        static bool ticking, completed;
        static int nextFrame;
        static double deadline;
        static Mouse mouse;
        static Keyboard keyboard;
        static Gamepad gamepad;
        static InputSettings originalSettings, smokeSettings;
        static InputDevice[] nativeDevices=Array.Empty<InputDevice>();

        static MainBoardPlayMode()
        {
            EditorApplication.update+=Update;
            EditorApplication.playModeStateChanged+=ModeChanged;
            if(SessionState.GetBool(Running,false)) EditorApplication.delayCall+=()=> {
                File.AppendAllText(Report,"INTERRUPTED: scripts reloaded during the walkthrough.\n");
                SessionState.SetBool(Running,false);
                if(EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            };
        }
        [MenuItem("CircuiTrain/Training/Run Location 1 Board Walkthrough")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Main has unsaved edits. Nothing was run.");
            if(SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().path!=TrainingShellMigration.MainPath) throw new InvalidOperationException("Open only Main.");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Report,"Started "+DateTime.UtcNow.ToString("O")+"\n");
            SessionState.SetBool(Pending,true);
            EditorApplication.EnterPlaymode();
        }
        static void ModeChanged(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Pending,false)) return;
            if(state==PlayModeStateChange.EnteredPlayMode) {
                SessionState.SetBool(Running,true); Application.runInBackground=true;
                nativeDevices=InputSystem.devices.Where(d=>d.enabled && (d is Mouse || d is Keyboard || d is Gamepad)).ToArray();
                foreach(var device in nativeDevices) InputSystem.DisableDevice(device);
                originalSettings=InputSystem.settings;
                smokeSettings=UnityEngine.Object.Instantiate(originalSettings); smokeSettings.hideFlags=HideFlags.HideAndDontSave;
                smokeSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                smokeSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings=smokeSettings;
                mouse=InputSystem.AddDevice<Mouse>(); keyboard=InputSystem.AddDevice<Keyboard>(); gamepad=InputSystem.AddDevice<Gamepad>();
                completed=false; routine=PowerRun ? ExercisePower():FactoryRun ? ExerciseFactory():LabRun ? ExerciseLab():HouseRun ? ExerciseHouse():Exercise(); nextFrame=Time.frameCount+5; deadline=EditorApplication.timeSinceStartup+900;
                try { EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView",true)).Focus(); } catch { }
            }
            if(state==PlayModeStateChange.ExitingPlayMode) Cleanup();
            if(state==PlayModeStateChange.EnteredEditMode) { SessionState.SetBool(Pending,false); SessionState.SetBool(HouseFlag,false); SessionState.SetBool(LabFlag,false); SessionState.SetBool(FactoryFlag,false); SessionState.SetBool(PowerFlag,false); }
        }
        static void Update()
        {
            if(ticking) return;
            ticking=true;
            try { Tick(); } finally { ticking=false; }
        }
        static void Tick()
        {
            if(File.Exists(StopRequest)) {
                File.Delete(StopRequest);
                if(EditorApplication.isPlaying && SessionState.GetBool(Pending,false)) { File.AppendAllText(Report,"INTERRUPTED: stop requested.\n"); Cleanup(); EditorApplication.ExitPlaymode(); }
                return;
            }
            // Lists the room's pieces and their world bounds, for staging cinematics.
            if(File.Exists(RoomDumpRequest) && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(RoomDumpRequest);
                File.WriteAllText("Temp/circuitrain-room-dump.txt",RoomDump());
            }
            // Clears the pause menu's stored volume through Unity, which caches PlayerPrefs.
            if(File.Exists(ClearSettingsRequest) && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(ClearSettingsRequest);
                PlayerPrefs.DeleteKey(GameSettings.VolumeKey); PlayerPrefs.Save();
                File.WriteAllText("Temp/circuitrain-clear-settings.txt","stored="+PlayerPrefs.HasKey(GameSettings.VolumeKey));
            }
            if(File.Exists(Request) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(Request);
                try { Run(); } catch(Exception ex) { File.WriteAllText(Report,"FAILED TO START: "+ex); }
            }
            if(File.Exists(HouseRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(HouseRequest);
                try { RunHouse(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/HousePlayMode.txt","FAILED TO START: "+ex); }
            }
            if(File.Exists(LabRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(LabRequest);
                try { RunLab(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/LabPlayMode.txt","FAILED TO START: "+ex); }
            }
            if(File.Exists(FactoryRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(FactoryRequest);
                try { RunFactory(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/FactoryPlayMode.txt","FAILED TO START: "+ex); }
            }
            if(File.Exists(PowerRequest) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode) {
                File.Delete(PowerRequest);
                try { RunPower(); } catch(Exception ex) { File.WriteAllText("Docs/Validation/PowerPlayMode.txt","FAILED TO START: "+ex); }
            }
            if(routine==null || !EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            try {
                if(EditorApplication.timeSinceStartup>deadline) throw new TimeoutException("Board walkthrough exceeded 900 seconds.");
                if(Time.frameCount<nextFrame) return;
                KeepFocused();
                if(routine.MoveNext()) { nextFrame=Time.frameCount+1; return; }
                if(!completed) throw new InvalidOperationException("The walkthrough ended before its completion sentinel.");
                File.AppendAllText(Report,"PASSED "+DateTime.UtcNow.ToString("O")+"\n");
            } catch(Exception ex) { Fail(ex); }
            Cleanup(); EditorApplication.ExitPlaymode();
        }
        /// <summary>
        /// The walkthrough must not stall when the Editor loses focus: Main correctly suspends
        /// tool input and pauses an assessment then, so the synthetic player resumes them.
        /// </summary>
        static void KeepFocused()
        {
            if(Application.isFocused) return;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            if(room==null) return;
            room.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
            var session=room.Session;
            if(session!=null && session.Paused && session.Stage==TrainingStage.Assessment && !session.SavePending) session.SetPaused(false);
        }
        static void Fail(Exception ex)
        {
            var text=new StringBuilder("FAILED: ").Append(ex).AppendLine();
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var session=room?.Session;
            if(session!=null) {
                text.Append("Session: mission=").Append(session.MissionId).Append(" stage=").Append(session.Stage).Append(" paused=").Append(session.Paused).AppendLine();
                var state=session.BoardState;
                if(state!=null) text.Append("Board: breaker=").Append(state.Board.BreakerState).Append(" switch=").Append(state.Board.SwitchOn).Append(" HP=").Append(state.HP)
                    .Append(" isolated=").Append(state.IsolationVerified).Append(" next=").Append(BoardCoach.Next(state)).AppendLine();
                var station=room.BoardStation;
                if(station!=null) text.Append("Station: active=").Append(station.Active).Append(" tool=").Append(station.SelectedTool).Append(" pad=").Append(station.PadMode)
                    .Append(" target=").Append(station.PadTargetName).Append(" zone=").Append(station.Zone).Append(" hint=").Append(station.ControlsHint)
                    .Append(" rail=").Append(room.PracticeController.ToolRailVisible).Append(" devices=").Append(string.Join(",",InputSystem.devices.Where(d=>d.enabled).Select(d=>d.layout))).AppendLine();
                text.Append("Pause: menu=").Append(room.PauseMenuOpen).Append(" page=").Append(room.PausePage).Append(" timeScale=").Append(Time.timeScale)
                    .Append(" focused=").Append(Application.isFocused).Append(" results=").Append(room.ResultsCardVisible).Append(" cinematic=").Append(room.BoardCinematic.Active).AppendLine();
            }
            File.AppendAllText(Report,text.ToString());
            try { ScreenCapture.CaptureScreenshot(Folder+"/FAILURE.png"); } catch { }
        }
        static string RoomDump()
        {
            var text=new StringBuilder();
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()) {
                text.Append("ROOT ").Append(root.name).Append(" active=").Append(root.activeSelf).AppendLine();
                foreach(Transform child in root.transform) Bounds(text,child,"  ");
                if(root.name.Contains("House")) foreach(Transform child in root.transform) foreach(Transform grand in child) Bounds(text,grand,"    ");
            }
            var camera=Camera.main;
            if(camera!=null) text.Append("MAIN CAMERA ").Append(camera.transform.position.ToString("F3")).Append(" rot ").Append(camera.transform.eulerAngles.ToString("F1")).AppendLine();
            return text.ToString();
        }
        static void Bounds(StringBuilder text,Transform node,string indent)
        {
            var renderers=node.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0) { text.Append(indent).Append(node.name).Append(" (no renderers) pos ").Append(node.position.ToString("F3")).AppendLine(); return; }
            var bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            text.Append(indent).Append(node.name).Append(" min ").Append(bounds.min.ToString("F3")).Append(" max ").Append(bounds.max.ToString("F3"))
                .Append(" renderers ").Append(renderers.Length).Append(" active=").Append(node.gameObject.activeInHierarchy).AppendLine();
        }
        static void Cleanup()
        {
            SessionState.SetBool(Running,false);
            (routine as IDisposable)?.Dispose(); routine=null;
            if(originalSettings!=null) InputSystem.settings=originalSettings;
            if(smokeSettings!=null) UnityEngine.Object.DestroyImmediate(smokeSettings);
            originalSettings=null; smokeSettings=null;
            if(mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
            if(keyboard!=null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if(gamepad!=null && gamepad.added) InputSystem.RemoveDevice(gamepad);
            mouse=null; keyboard=null; gamepad=null;
            foreach(var device in nativeDevices) if(device.added && !device.enabled) InputSystem.EnableDevice(device);
            nativeDevices=Array.Empty<InputDevice>();
        }
        static void Check(bool condition,string message)
        {
            if(!condition) throw new InvalidOperationException(message);
            File.AppendAllText(Report,"PASS "+message+"\n");
        }
        static void Log(string message) => File.AppendAllText(Report,"LOG "+message+"\n");
        static IEnumerator Shot(string name)
        {
            yield return null;
            ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");
            yield return null; yield return null;
        }
        static IEnumerator Frames(int count) { for(int i=0;i<count;i++) yield return null; }
        /// <summary>
        /// Waits <paramref name="seconds"/>. During a cinematic it counts the cinematic's own clock, which stops
        /// while a voice line finishes, so a step meant for a moment of the cinematic still lands on that moment.
        /// </summary>
        static IEnumerator Seconds(float seconds)
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var cinematic=room!=null ? room.BoardCinematic:null;
            if(cinematic!=null && cinematic.Active) {
                float target=cinematic.Elapsed+seconds, cap=Time.unscaledTime+seconds+45f;
                while(cinematic.Active && cinematic.Elapsed<target && Time.unscaledTime<cap) { ReadDemo(); yield return null; }
                // The cinematic ended first: the rest of the wait is ordinary time.
                seconds=cinematic.Active ? 0:Mathf.Max(0,target-cinematic.Elapsed);
            }
            float end=Time.unscaledTime+seconds; while(Time.unscaledTime<end) { ReadDemo(); yield return null; }
        }
        static MainWorkshopExperience readingRoom;
        /// <summary>Presses a demonstration's Next as soon as its line has played, as a reader who keeps up would.</summary>
        static void ReadDemo()
        {
            if(readingRoom==null) readingRoom=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            if(readingRoom==null || !readingRoom.DemoWaitingForNext) return;
            FindButton(readingRoom,"Next")?.onClick.Invoke();
        }

        // ---------------------------------------------------------------- synthetic mouse
        static void Pointer(Vector2 position,bool left=false,bool right=false)
        {
            var state=new MouseState {position=position};
            if(left) state=state.WithButton(MouseButton.Left);
            if(right) state=state.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse,state);
        }
        /// <summary>
        /// The Game view must have focus for synthetic pointer input to reach the game, so it is
        /// focused again and the pointer moved into place a couple of frames before any press.
        /// </summary>
        static IEnumerator Settle(Vector2 position)
        {
            FocusGameView();
            for(int i=0;i<3;i++) { Pointer(position); yield return null; }
        }
        static void FocusGameView()
        {
            try { var game=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView",true),false,null,false); if(EditorWindow.focusedWindow!=game) game.Focus(); } catch { }
        }
        /// <summary>Repeats a whole gesture if its effect did not happen (synthetic input can be lost).</summary>
        static IEnumerator Until(Func<IEnumerator> act,Func<bool> done,string what,int attempts=3)
        {
            for(int attempt=0;attempt<attempts && !done();attempt++) {
                if(attempt>0) Log("Gesture repeated: "+what);
                var e=act(); while(e.MoveNext()) yield return null;
                e=Frames(3); while(e.MoveNext()) yield return null;
            }
            if(!done()) throw new InvalidOperationException(what);
            File.AppendAllText(Report,"PASS "+what+"\n");
        }
        /// <summary>Clicks, and clicks again if the expected effect did not happen (synthetic input can be lost).</summary>
        static IEnumerator ClickUntil(Func<Vector2> position,Func<bool> done,string what,bool right=false)
        {
            for(int attempt=0;attempt<4 && !done();attempt++) {
                if(attempt>0) Log("Click repeated: "+what);
                var e=Click(position(),right); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            if(!done()) throw new InvalidOperationException(what);
            File.AppendAllText(Report,"PASS "+what+"\n");
        }
        static IEnumerator Click(Vector2 position,bool right=false)
        {
            var settle=Settle(position); while(settle.MoveNext()) yield return null;
            Pointer(position); yield return null;
            Pointer(position,!right,right); yield return null; yield return null;
            Pointer(position); yield return null; yield return null;
        }
        static Vector2 Screen(Camera camera,Vector3 world) => camera.WorldToScreenPoint(world);
        static IEnumerator Drag(Vector2 from,Vector2 to,int steps,string midShot=null)
        {
            var settle=Settle(from); while(settle.MoveNext()) yield return null;
            Pointer(from); yield return null;
            Pointer(from,true); yield return null; yield return null;
            for(int i=1;i<=steps;i++) {
                Pointer(Vector2.Lerp(from,to,i/(float)steps),true); yield return null;
                if(midShot!=null && i==steps*3/4) { var e=Shot(midShot); while(e.MoveNext()) { Pointer(Vector2.Lerp(from,to,i/(float)steps),true); yield return null; } }
            }
            yield return null;
            Pointer(to); yield return null; yield return null;
        }
        /// <summary>A screwdriver circle a little past the station's full turn, in steps under its 60° limit.</summary>
        const float ScrewCircle=MainBoardStation.TurnDegrees+40;
        const int ScrewSteps=(int)(ScrewCircle/18), ScrewPadSteps=(int)(ScrewCircle/16);
        static IEnumerator Circle(Vector2 centre,float radius,float degrees,int steps,string midShot=null) => Circle(()=>centre,radius,degrees,steps,midShot);
        /// <summary>The same circle around a centre that may move on screen (the camera still easing in): it follows it.</summary>
        static IEnumerator Circle(Func<Vector2> centre,float radius,float degrees,int steps,string midShot=null)
        {
            // Clockwise on screen is a decreasing angle; the board's camera looks down at the screws.
            float start=180;
            // Radii are for a 1080-pixel-tall view, like the station's own pick distances.
            radius*=Mathf.Max(.4f,UnityEngine.Screen.height/1080f);
            Vector2 At(float a) => centre()+new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad))*radius;
            var settle=Settle(At(start)); while(settle.MoveNext()) yield return null;
            Pointer(At(start)); yield return null;
            Pointer(At(start),true); yield return null; yield return null;
            for(int i=1;i<=steps;i++) {
                Pointer(At(start-degrees*i/steps),true); yield return null;
                if(midShot!=null && i==steps*2/3) { var e=Shot(midShot); while(e.MoveNext()) { Pointer(At(start-degrees*i/steps),true); yield return null; } }
            }
            yield return null;
            Pointer(At(start-degrees)); yield return null; yield return null;
        }

        // ---------------------------------------------------------------- synthetic controller (stick and a few buttons)
        static void Pad(Vector2 stick,params GamepadButton[] buttons)
        {
            var state=new GamepadState {leftStick=stick};
            foreach(var button in buttons) state=state.WithButton(button);
            InputSystem.QueueStateEvent(gamepad,state);
        }
        static IEnumerator PadPress(GamepadButton button)
        {
            FocusGameView();
            Pad(Vector2.zero); yield return null;
            Pad(Vector2.zero,button); yield return null; yield return null;
            Pad(Vector2.zero); yield return null; yield return null;
        }
        /// <summary>Presses a controller button, again if its effect did not happen.</summary>
        static IEnumerator PadPressUntil(GamepadButton button,Func<bool> done,string what)
        {
            for(int attempt=0;attempt<4 && !done();attempt++) {
                if(attempt>0) Log("Controller press repeated: "+what);
                var e=PadPress(button); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            if(!done()) throw new InvalidOperationException(what);
            File.AppendAllText(Report,"PASS "+what+"\n");
        }
        static IEnumerator PadPush(Vector2 direction)
        {
            FocusGameView();
            Pad(direction); yield return null; yield return null;
            Pad(Vector2.zero); yield return null; yield return null;
        }
        /// <summary>Holds A and circles the stick clockwise, as seen on screen, through the given angle.</summary>
        /// <summary>What the controller on screen showed lit while ✕ was held for the last circling picture.</summary>
        static string litWhileHeld="";
        static float brightWhileHeld;
        static IEnumerator PadCircle(float degrees,int steps,string midShot=null)
        {
            Vector2 At(float a) => new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
            FocusGameView();
            Pad(Vector2.zero); yield return null;
            Pad(Vector2.zero,GamepadButton.South); yield return null; yield return null;
            for(int i=0;i<=steps;i++) {
                Pad(At(90-degrees*i/steps),GamepadButton.South); yield return null;
                if(midShot!=null && i==steps*2/3) { litWhileHeld=ControllerOverlay.Lit; brightWhileHeld=ControllerOverlay.Brightness; var e=Shot(midShot); while(e.MoveNext()) { Pad(At(90-degrees*i/steps),GamepadButton.South); yield return null; } }
            }
            Pad(Vector2.zero); yield return null; yield return null;
        }
        /// <summary>
        /// Renders a mission card picture from the room camera, without the interface, into
        /// Resources/MissionArt (imported as a sprite by MissionArtImporter).
        /// </summary>
        /// <summary>
        /// The dashboard's Continue card picture for a location: its opening view, wide, without any
        /// of the game's interface (the camera alone is rendered).
        /// </summary>
        static void CaptureRoom(Camera camera,int location)
        {
            const int width=1680, height=720;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=camera.targetTexture;
            camera.targetTexture=target; camera.Render(); camera.targetTexture=previous; camera.ResetAspect();
            var active=RenderTexture.active; RenderTexture.active=target;
            var picture=new Texture2D(width,height,TextureFormat.RGB24,false);
            picture.ReadPixels(new Rect(0,0,width,height),0,0); picture.Apply();
            RenderTexture.active=active; RenderTexture.ReleaseTemporary(target);
            const string folder="Assets/_CircuiTrain/Resources/Dashboard/Rooms";
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(folder+"/"+location+".png",picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            Log("Dashboard room picture rendered for location "+location);
        }
        static void CaptureArt(Camera camera,string missionId)
        {
            const int width=560, height=800;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var previous=camera.targetTexture;
            camera.targetTexture=target; camera.Render(); camera.targetTexture=previous; camera.ResetAspect();
            var active=RenderTexture.active; RenderTexture.active=target;
            var picture=new Texture2D(width,height,TextureFormat.RGB24,false);
            picture.ReadPixels(new Rect(0,0,width,height),0,0); picture.Apply();
            RenderTexture.active=active; RenderTexture.ReleaseTemporary(target);
            Directory.CreateDirectory(MissionArtImporter.Folder);
            // The picture on disk can be held open (Win32 error 1224) while the game shows it; the old one then stays.
            try { File.WriteAllBytes(MissionArtImporter.Folder+"/"+missionId+".png",picture.EncodeToPNG()); Log("Mission card picture rendered for "+missionId); }
            catch(IOException ex) { Log("Mission card picture for "+missionId+" kept as it was: "+ex.Message); }
            UnityEngine.Object.DestroyImmediate(picture);
        }
        /// <summary>Holds a controller button down for a while: the hold-to-skip gesture.</summary>
        static IEnumerator HoldPad(GamepadButton button,float seconds)
        {
            FocusGameView();
            Pad(Vector2.zero); yield return null;
            for(float end=Time.unscaledTime+seconds;Time.unscaledTime<end;) { Pad(Vector2.zero,button); yield return null; }
            Pad(Vector2.zero); yield return null; yield return null;
        }
        static IEnumerator Tap(Key key)
        {
            FocusGameView();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null; yield return null;
        }
        static IEnumerator WaitStarted(MainWorkshopExperience room)
        {
            for(float until=Time.unscaledTime+6;Time.unscaledTime<until && !room.BoardCinematic.Active;) yield return null;
        }
        /// <summary>The first time through, holding A does not skip; the prompt is not even shown.</summary>
        static IEnumerator ExpectUnskippable(MainWorkshopExperience room,string what)
        {
            var e=WaitStarted(room); while(e.MoveNext()) yield return null;
            Check(room.BoardCinematic.Active,what+" plays");
            e=HoldPad(GamepadButton.South,1.0f); while(e.MoveNext()) yield return null;
            Check(room.BoardCinematic.Active && !room.BoardCinematic.SkipPromptVisible,what+" cannot be skipped the first time");
        }
        /// <summary>A replay: the hold-to-skip prompt shows, and holding A ends the cinematic.</summary>
        static IEnumerator SkipReplay(MainWorkshopExperience room,string what,string shot=null)
        {
            var e=WaitStarted(room); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(room.BoardCinematic.Active && room.BoardCinematic.SkipPromptVisible,what+" shows a hold-to-skip prompt on a replay");
            if(shot!=null) { e=Shot(shot); while(e.MoveNext()) yield return null; }
            e=HoldPad(GamepadButton.South,1.1f); while(e.MoveNext()) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(!room.BoardCinematic.Active,"Holding A skips "+what.ToLowerInvariant()+" on a replay");
        }
        /// <summary>Ohmar's introduction runs into his demonstration; a picture is taken part-way through it.</summary>
        static IEnumerator WatchBasics(IHubTrainingSession session,string shot,float shotAt)
        {
            // The meter's WHYs are read beat by beat: Next, then Show me.
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            int beats=0; bool coveredProbes=false;
            for(float until=Time.unscaledTime+40;Time.unscaledTime<until && session.Stage==TrainingStage.BasicsTeaching;) {
                var next=FindButton(room,"Next") ?? FindButton(room,"Show me");
                if(next!=null) {
                    if(room.DialogueLine.Contains("COM")) coveredProbes=true;
                    if(beats==1) Check(UnityEngine.Object.FindAnyObjectByType<MainBoardStation>().MeterInsetVisible,"While the dial is explained, the meter is shown big on screen");
                    if(beats==1 || beats==3) { var s=Shot(beats==1 ? "02f-m1-meter-why-dial":"02g-m1-meter-why-probes"); while(s.MoveNext()) yield return null; }
                    beats++; next.onClick.Invoke();
                    var w=Seconds(1.1f); while(w.MoveNext()) yield return null;
                } else yield return null;
            }
            if(session.BasicsLesson.Lesson==3) Check(beats==4 && coveredProbes,"Before the meter is shown: why we measure, V~, Ω and OFF, and why black goes in COM and red in VΩ ("+beats+" beats)");
            string tool=BoardBasicsProgress.Names[Mathf.Clamp(session.BasicsLesson.Lesson,0,3)].ToLowerInvariant();
            Check(session.Stage==TrainingStage.BasicsDemonstration,"Ohmar demonstrates the "+tool+" on his own end");
            float start=Time.unscaledTime; bool taken=false;
            for(float until=start+20;Time.unscaledTime<until && session.Stage==TrainingStage.BasicsDemonstration;) {
                if(!taken && Time.unscaledTime-start>=shotAt) { taken=true; var e=Shot(shot); while(e.MoveNext()) yield return null; }
                yield return null;
            }
            Check(session.Stage==TrainingStage.BasicsPractice,"Then it is the learner's turn with the "+tool);
        }

        // ---------------------------------------------------------------- recorded API driver
        /// <summary>Completes the board by following Ohmar's advice through the same recorded actions the mouse makes.</summary>
        static IEnumerator Solve(MainBoardStation station,IHubTrainingSession session,Func<bool> done,int limit=90)
        {
            for(int i=0;i<limit && !done();i++) {
                var state=station.State; var step=BoardCoach.Next(state);
                switch(step.Kind) {
                    case BoardStepKind.BreakerOff: station.ToggleBreaker(); break;
                    case BoardStepKind.BreakerOn: station.SelectTool(-1); station.ToggleBreaker(); break;
                    case BoardStepKind.SwitchOn: station.ToggleSwitch(); break;
                    case BoardStepKind.ProveDead: case BoardStepKind.TestCircuit:
                        station.SelectTool((int)BoardTool.Meter);
                        station.SetMeterMode(step.Kind==BoardStepKind.ProveDead ? MeterMode.AcVolts:MeterMode.Ohms);
                        station.PlaceProbe(false,BoardPoint.OutN); station.PlaceProbe(true,BoardPoint.OutL);
                        Log(step.Kind+" reading "+station.MeterDisplay+" ("+station.MeterMode+")");
                        break;
                    case BoardStepKind.Strip: station.SelectTool((int)BoardTool.Stripper); station.Strip(step.Point,.55f); break;
                    case BoardStepKind.Hook: station.SelectTool((int)BoardTool.Pliers); station.Hook(step.Point,true); break;
                    case BoardStepKind.Tighten: station.SelectTool((int)BoardTool.Screwdriver); station.Turn(step.Point,true); break;
                    case BoardStepKind.Loosen: station.SelectTool((int)BoardTool.Screwdriver); station.Turn(step.Point,false); break;
                    case BoardStepKind.Unhook: station.SelectTool((int)BoardTool.Pliers); station.Unhook(step.Point); break;
                    default: break;
                }
                yield return null;
            }
            station.SelectTool(-1);
        }
        static void Aim(Func<ToolUsePractice> read,Func<ToolPracticeAction,float,bool> input,float x,float y)
        {
            for(int i=0;i<30 && Math.Abs(read().X-x)>.0001f;i++) input(ToolPracticeAction.AimX,Math.Clamp(x-read().X,-.1f,.1f));
            for(int i=0;i<30 && Math.Abs(read().Y-y)>.0001f;i++) input(ToolPracticeAction.AimY,Math.Clamp(y-read().Y,-.1f,.1f));
        }
        static void CompleteTool(IHubTrainingSession session)
        {
            Func<ToolUsePractice> read=()=>session.ToolPractice; Func<ToolPracticeAction,float,bool> input=(a,n)=>session.PracticeInput(a,n);
            input(ToolPracticeAction.BeginControl,0); int tool=read().Tool;
            if(tool==0) {
                while(!read().Completed) {
                    Aim(read,input,read().TargetX,0); input(ToolPracticeAction.LockTarget,0);
                    input(ToolPracticeAction.RotateLeft,0);
                    for(int i=0;i<2;i++) foreach(var d in new[]{ToolPracticeAction.RotateUp,ToolPracticeAction.RotateRight,ToolPracticeAction.RotateDown,ToolPracticeAction.RotateLeft}) input(d,0);
                }
            } else if(tool==1) {
                input(ToolPracticeAction.ChooseBlackClip,0); Aim(read,input,0,0); input(ToolPracticeAction.AttachClip,0);
                input(ToolPracticeAction.ChooseRedClip,0); Aim(read,input,.65f,0); input(ToolPracticeAction.AttachClip,0);
                input(ToolPracticeAction.ChooseMeter,0); input(ToolPracticeAction.ActivateMeter,0);
            } else {
                Aim(read,input,0,0); input(ToolPracticeAction.GripHold,0);
                Aim(read,input,tool==2 ? .65f:0,tool==3 ? .4f:0);
                input(ToolPracticeAction.LockTarget,0); input(ToolPracticeAction.GripRelease,0);
            }
        }
        static BoardZone ZoneOf(BoardPoint point) => point==BoardPoint.OutL || point==BoardPoint.OutN ? BoardZone.Supply
            : point==BoardPoint.SwIn || point==BoardPoint.SwOut ? BoardZone.Switch:BoardZone.Lamp;
        static Button FindButton(MainWorkshopExperience room,string label) =>
            room.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==label && b.IsInteractable() && b.gameObject.activeInHierarchy);
        /// <summary>The "now remember" card after the explanation: the job's steps in order, then Got it.</summary>
        static IEnumerator Remember(MainWorkshopExperience room,string shot)
        {
            for(int i=0;i<120 && !room.StepsCardVisible;i++) yield return null;
            var session=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>().Training;
            var steps=JobSteps.For(session.MissionId);
            Check(room.StepsCardVisible && steps!=null && room.ResultsHeadline==JobSteps.Title(session.MissionId) && room.ResultsRows.SequenceEqual(steps.Select(s=>s.Do)),
                "After the explanation, the job's steps in order: "+room.ResultsHeadline+" ("+room.ResultsRows.Length+" steps)");
            var e=Shot(shot); while(e.MoveNext()) yield return null;
            Check(FindButton(room,"Start")==null,"Nothing starts until the steps are read");
            e=Press(room,"Got it"); while(e.MoveNext()) yield return null;
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            Check(!room.StepsCardVisible,"Got it puts the steps away");
        }
        /// <summary>
        /// A box put between the camera and the work in a close-up turns part-transparent, keeps its
        /// place, and gets its own material back once it is gone from in front.
        /// </summary>
        static IEnumerator SeeThrough(MainBoardStation station,MainWorkshopExperience room,string shot)
        {
            // Once the camera has moved on to the next step and settled.
            for(float until=Time.unscaledTime+4;Time.unscaledTime<until && station.CameraHolding;) yield return null;
            var settle=Seconds(1.2f); while(settle.MoveNext()) yield return null;
            Check(station.SeeThroughPoint!=null,"The camera is zoomed in on the work");
            var work=station.SeeThroughPoint ?? Vector3.zero;
            var cam=room.ViewCamera; var eye=cam.transform.position; var to=work-eye;
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube); box.name="See-through test box";
            UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.position=eye+to*.5f; box.transform.localScale=Vector3.one*Mathf.Clamp(to.magnitude*.15f,.03f,.3f);
            var renderer=box.GetComponent<Renderer>(); var own=renderer.sharedMaterial;
            var e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.IsSeeThrough(renderer) && renderer.sharedMaterial!=own && renderer.sharedMaterial.shader.name=="Hidden/CircuiTrain/SeeThrough",
                "Something between the camera and the work turns part-transparent ("+station.SeeThroughCount+" faded; "+station.SeeThroughReport+")");
            e=Shot(shot); while(e.MoveNext()) yield return null;
            box.transform.position=work+(work-eye).normalized*3f;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(!station.IsSeeThrough(renderer) && renderer.sharedMaterial==own,"Out of the way, it has its own material back");
            UnityEngine.Object.Destroy(box);
        }
        /// <summary>
        /// Phone play, with a touchscreen plugged in: the on-screen Back appears with a tool in hand and
        /// puts it down, and a finger's tap on the tool rack picks a tool up, as the mouse would.
        /// </summary>
        static IEnumerator TouchPlay(MainBoardStation station,MainWorkshopExperience room,string shot)
        {
            var touch=InputSystem.AddDevice<Touchscreen>();
            try {
                station.SelectTool((int)BoardTool.Screwdriver);
                var e=Frames(4); while(e.MoveNext()) yield return null;
                var back=station.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name=="Back");
                Check(back!=null && back.gameObject.activeInHierarchy,"On a touchscreen, an on-screen Back shows while a tool is in hand");
                e=Shot(shot); while(e.MoveNext()) yield return null;
                back?.onClick.Invoke();
                e=Frames(3); while(e.MoveNext()) yield return null;
                Check(station.SelectedTool==-1,"Touch Back puts the tool down, as right click does");
                var slot=room.PracticeController.ToolRailSlotPosition((int)BoardTool.Stripper);
                InputSystem.QueueStateEvent(touch,new TouchState {touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Began,position=slot});
                e=Frames(3); while(e.MoveNext()) yield return null;
                InputSystem.QueueStateEvent(touch,new TouchState {touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Ended,position=slot});
                e=Frames(3); while(e.MoveNext()) yield return null;
                Check(station.SelectedTool==(int)BoardTool.Stripper,"A finger's tap on the tool rack picks up the wire stripper");
            } finally { InputSystem.RemoveDevice(touch); }
            station.SelectTool(-1);
            var settle=Frames(3); while(settle.MoveNext()) yield return null;
        }
        static IEnumerator Press(MainWorkshopExperience room,string label)
        {
            Button button=null;
            for(int i=0;i<60 && button==null;i++) { button=FindButton(room,label); if(button==null) yield return null; }
            if(button==null) throw new InvalidOperationException("Button not found: "+label);
            button.onClick.Invoke(); yield return null;
        }
        static float floorGapMin, floorGapMax;
        /// <summary>What the drawn current showed at each shot of the last cinematic ("none", "flow", "short"...).</summary>
        static readonly System.Collections.Generic.List<string> cinematicCurrent=new System.Collections.Generic.List<string>();
        static IEnumerator WaitCinematic(MainWorkshopExperience room,string prefix,params float[] shots)
        {
            cinematicCurrent.Clear();
            for(int i=0;i<200 && !room.BoardCinematic.Active;i++) yield return null;
            Check(room.BoardCinematic.Active,prefix+" cinematic started");
            int next=0;
            floorGapMin=float.MaxValue; floorGapMax=float.MinValue;
            while(room.BoardCinematic.Active) {
                // While she lies on the floor in her defeat, her lowest point should be on it.
                float at=room.BoardCinematic.Elapsed;
                if(room.BoardCinematic.Current==MainBoardCinematic.Kind.Victory && at>=6.4f && at<=7.8f) {
                    float gap=room.BoardCinematic.BossFloorGap;
                    floorGapMin=Mathf.Min(floorGapMin,gap); floorGapMax=Mathf.Max(floorGapMax,gap);
                }
                if(next<shots.Length && room.BoardCinematic.Elapsed>=shots[next]) {
                    var e=Shot(prefix+"-"+(next+1)); while(e.MoveNext()) yield return null;
                    cinematicCurrent.Add(room.BoardStation.CurrentState);
                    Log(prefix+" shot "+(next+1)+" at "+room.BoardCinematic.Elapsed.ToString("0.0")+"s: "+room.BoardCinematic.Caption+" | "+room.BoardCinematic.Title+" | current: "+room.BoardStation.CurrentState);
                    next++;
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- walkthrough
        static IEnumerator Exercise()
        {
            // Automated runs keep accounts on this device: nothing reaches the class's Supabase project.
            CloudSettings.LocalOnly=true;
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Main's durable training provider started");
            var session=provider.Training;
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            while(flow.IsTransitioning) yield return null;
            string code="BOARD-SMOKE-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            provider.RegisterAccount("Internal","Board",code,code+"@example.invalid","internal-smoke-password");
            Check(provider.LoginAccount(code,"internal-smoke-password"),"Internal account signs in");
            Check(session.IsBoardCampaign,"Main runs the wiring-board campaign");
            Check(provider.GetAllMissions().Count==16,"Catalog has 16 missions: Location 1 four, the rest three each");
            Check(provider.GetLockState(BoardAssessment.BasicsMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.ConnectMissionId)==MissionLockState.Locked
                && provider.GetLockState(BoardAssessment.MadameMissionId)==MissionLockState.Locked && provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Locked,
                "A new learner can open only Tool basics");
            Log("Locked message: "+provider.GetUnlockRequirement(BoardAssessment.ConnectMissionId));
            // Testing and showcase: a mission the teacher opens on the dashboard can be played out of order, and closes again.
            provider.SetTeacherUnlocks(BoardAssessment.RevengeMissionId);
            Check(provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.ConnectMissionId)==MissionLockState.Locked,
                "A mission the teacher unlocked on the dashboard opens, and only that one");
            provider.SetTeacherUnlocks();
            Check(provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Locked,"Back to normal locks it again");

            // ------------------------------------------------ Mission 1: Tool basics
            session.SelectMission(BoardAssessment.BasicsMissionId);
            flow.GoTo(ScreenId.Training,ScreenContext.ForMission(BoardAssessment.BasicsMissionId,"loc-training-academy"));
            while(flow.IsTransitioning) yield return null;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            Check(room!=null && room.isActiveAndEnabled,"The real Main workshop opened");
            var station=room.BoardStation;
            var e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Orientation && room.MissionTitle.Contains("TOOL BASICS") && station.Active && station.Board.Built,"Mission 1 opens on the wiring board with Ohmar's welcome");
            Check(VoiceOver.Holding,"Ohmar's welcome is spoken in his voice");
            e=Shot("01-m1-orientation"); while(e.MoveNext()) yield return null;
            CaptureRoom(room.ViewCamera,1);
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            for(int i=0;i<120 && !room.ControlsCardVisible;i++) yield return null;
            Check(room.ControlsCardVisible && room.ResultsHeadline=="YOUR CONTROLLER","With a controller connected, the introduction shows a map of it: "+string.Join(" | ",room.ResultsRows));
            // The drawing in the corner starts off; the card's button turns it on. The Editor's own choice is put back after the controller checks.
            bool controllerWasSet=PlayerPrefs.HasKey(GameSettings.ControllerOnScreenKey), controllerWas=GameSettings.ControllerOnScreen;
            PlayerPrefs.DeleteKey(GameSettings.ControllerOnScreenKey); PlayerPrefs.Save();
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(!GameSettings.ControllerOnScreen && !ControllerOverlay.Visible,"The controller drawing in the corner is off until the player turns it on");
            e=Press(room,"Controller on screen"); while(e.MoveNext()) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(GameSettings.ControllerOnScreen && ControllerOverlay.Visible,"The card's Controller on screen button turns the drawing on");
            e=Shot("01a-m1-your-controller"); while(e.MoveNext()) yield return null;
            e=Press(room,"Got it"); while(e.MoveNext()) yield return null;
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            e=Remember(room,"01b-m1-remember"); while(e.MoveNext()) yield return null;
            var startButton=(RectTransform)FindButton(room,"Start").transform;
            var dialogueBox=startButton.parent.parent as RectTransform;
            var buttonCorners=new Vector3[4]; var boxCorners=new Vector3[4];
            startButton.GetWorldCorners(buttonCorners); dialogueBox.GetWorldCorners(boxCorners);
            Check(buttonCorners[0].x>=boxCorners[0].x && buttonCorners[2].x<=boxCorners[2].x && startButton.rect.width<=341f,
                "The Start button stays inside Ohmar's dialogue box ("+startButton.rect.width.ToString("0")+" px wide)");
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BasicsTeaching && session.BasicsLesson.Tool==BoardTool.Stripper,"The first tool is the wire stripper");
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            e=Shot("02a-m1-meet-stripper"); while(e.MoveNext()) yield return null;
            Check(!room.GuideSkipVisible,"The first time through, Ohmar's explanation shows no skip prompt");
            e=Tap(Key.Space); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BasicsTeaching,"and pressing Space does not skip it"); 
            float full=MainBoardStation.StripScreenFraction*UnityEngine.Screen.height;
            var mine=BoardBasicsProgress.LearnerEnd; var ohmars=BoardBasicsProgress.OhmarEnd;
            // 1. Stripper, by mouse: Ohmar strips his end of the lamp holder, then the learner drags on theirs.
            e=WatchBasics(session,"02b-m1-ohmar-strips",2.0f); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.End(ohmars).Strip==StripLength.Good,"Ohmar's end is stripped");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(3),()=>station.SelectedTool==(int)BoardTool.Stripper,"The learner picks up the stripper from the rack"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            var end=Screen(room.ViewCamera,station.Board.WireEndPosition(mine));
            e=Until(()=> { end=Screen(room.ViewCamera,station.Board.WireEndPosition(mine)); return Drag(end,end+Vector2.up*full*.55f,10,"02c-m1-strip-drag"); },
                ()=>session.BasicsLesson.Lesson==1,"Stripping about 2 cm finishes the stripper lesson"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.End(mine).Strip==StripLength.Good && station.Confirmation.StartsWith("✓ Stripped 2.2 cm"),"The stripper confirms the strip: "+station.Confirmation);
            CaptureArt(room.ViewCamera,BoardAssessment.BasicsMissionId);
            // 2. Pliers, by mouse.
            e=WatchBasics(session,"02d-m1-ohmar-hooks",2.6f); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.End(ohmars).Seated,"Ohmar's end is hooked");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(2),()=>station.SelectedTool==(int)BoardTool.Pliers,"The learner picks up the pliers from the rack"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            var screw=Screen(room.ViewCamera,station.Board.TerminalPosition(mine));
            e=Until(()=>Circle(screw,40,320,18,"02e-m1-hook-circle"),()=>session.BasicsLesson.Lesson==2,"Circling the screw with the pliers finishes the pliers lesson"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.End(mine).Wrap==WireWrap.Clockwise,"The wire is hooked clockwise");
            // 3. Screwdriver, with a controller: Y picks the tool, the stick moves the highlight, A held while circling the stick tightens.
            e=WatchBasics(session,"02f-m1-ohmar-tightens",2.8f); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.Tight(ohmars),"Ohmar's screw is tight");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=PadPressUntil(GamepadButton.North,()=>station.PadMode && station.SelectedTool==(int)BoardTool.Screwdriver,"Controller: Y picks up the screwdriver"); while(e.MoveNext()) yield return null;
            Check(ControllerOverlay.Echoing && ControllerOverlay.LastEcho.StartsWith("△"),"Pressing △ names it on the controller drawing ("+ControllerOverlay.LastEcho+")");
            e=Shot("02f2-m1-button-echo"); while(e.MoveNext()) yield return null;
            e=Frames(6); while(e.MoveNext()) yield return null;
            Check(station.PadPoint==mine,"The controller highlight starts on the learner's screw, where Ohmar points");
            Check(station.MarkedPart!=null,"Amber corners frame the part the controller is on");
            Check(station.ControllerPrompt.StartsWith("✕ Hold"),"Beside the corners a big prompt says what ✕ and the stick do there: "+station.ControllerPrompt);
            e=Shot("02g0-m1-controller-target"); while(e.MoveNext()) yield return null;
            // The same moment in the VR glasses view: the guide, the corners and the controller drawing must all show in both eyes.
            {
                int preview=PlayerPrefs.GetInt(VrSession.EditorPreviewKey,0); bool preferred=VrSession.Preferred;
                PlayerPrefs.SetInt(VrSession.EditorPreviewKey,1);
                try {
                    VrSession.Enter();
                    e=Frames(4); while(e.MoveNext()) yield return null;
                    // A click of the left stick (it does nothing on the board) lights the drawing up.
                    for(int i=0;i<6;i++) { Pad(Vector2.zero,GamepadButton.LeftStick); yield return null; }
                    e=Frames(2); while(e.MoveNext()) yield return null;
                    Check(VrSession.Running,"The glasses view is on in the mission");
                    Check(station.GuideShowing,"In the glasses view, Ohmar's blue guide glow shows on the part to work on");
                    Check(station.MarkedPart!=null && station.ControllerPrompt.Length>0,"In the glasses view, the amber corners and the big prompt show: "+station.ControllerPrompt);
                    Check(ControllerOverlay.LeftReserve>=8+70+400,"In the glasses view, the controller drawing moves in from the corner, where the lenses still show it");
                    Check(ControllerOverlay.Visible && ControllerOverlay.Brightness>.9f,"In the glasses view, the controller drawing shows and lights up when a button is pressed ("+ControllerOverlay.Brightness.ToString("0.00")+")");
                    e=Shot("02g1-m1-vr-guide-and-controller"); while(e.MoveNext()) { Pad(Vector2.zero,GamepadButton.LeftStick); yield return null; }
                    Pad(Vector2.zero); yield return null;
                } finally { VrSession.Exit(); PlayerPrefs.SetInt(VrSession.EditorPreviewKey,preview); VrSession.Preferred=preferred; }
                e=Frames(4); while(e.MoveNext()) yield return null;
            }
            Check(ControllerOverlay.Visible,"A copy of the controller is on the screen while one is connected");
            var box=room.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r=>r.name=="Dialogue");
            Check(box!=null && box.offsetMin.x>0,"The dialogue box moves right, clear of the controller drawing");
            var hud=room.GetComponentsInChildren<CanvasScaler>(true).FirstOrDefault(scaler=>scaler.uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize);
            Check(hud!=null && Mathf.Abs(hud.referenceResolution.y-1080f*100/GameSettings.TextSize)<1,
                "Text size "+GameSettings.TextSize+"%: the mission's screens are drawn that much bigger");
            e=Until(()=>PadPush(Vector2.right),()=>station.PadPoint==ohmars,"Pushing the stick right moves the highlight to the next screw"); while(e.MoveNext()) yield return null;
            e=Until(()=>PadPush(Vector2.left),()=>station.PadPoint==mine,"Pushing it left moves it back"); while(e.MoveNext()) yield return null;
            e=Until(()=>PadCircle(ScrewCircle,ScrewPadSteps,"02g-m1-controller-tighten"),()=>session.BasicsLesson.Lesson==3,"Controller: holding A and circling the stick clockwise tightens the screw"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.Tight(mine),"The learner's screw is tight");
            Check(litWhileHeld.Split(',').Contains("Cross") && brightWhileHeld>.95f,"Holding ✕ lights ✕ on the controller drawing at full brightness (lit: "+litWhileHeld+", brightness "+brightWhileHeld.ToString("0.00")+")");
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            Check(ControllerOverlay.Brightness<.35f,"A moment after the last press the drawing fades back to faint ("+ControllerOverlay.Brightness.ToString("0.00")+")");
            if(controllerWasSet) GameSettings.ControllerOnScreen=controllerWas; else { PlayerPrefs.DeleteKey(GameSettings.ControllerOnScreenKey); PlayerPrefs.Save(); }
            // 4. Multimeter, with the controller: Y on to the meter, X turns the dial, A places each probe.
            e=WatchBasics(session,"02h-m1-ohmar-tests",4.0f); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=PadPressUntil(GamepadButton.North,()=>station.SelectedTool==(int)BoardTool.Screwdriver,"Controller: Y picks up the first tool in the rack"); while(e.MoveNext()) yield return null;
            e=PadPressUntil(GamepadButton.North,()=>station.SelectedTool==(int)BoardTool.Meter,"Controller: Y again moves on to the meter"); while(e.MoveNext()) yield return null;
            e=PadPressUntil(GamepadButton.West,()=>station.MeterMode==MeterMode.AcVolts,"Controller: X turns the dial to V~"); while(e.MoveNext()) yield return null;
            e=PadPressUntil(GamepadButton.West,()=>station.MeterMode==MeterMode.Ohms,"Controller: X again turns it to Ω"); while(e.MoveNext()) yield return null;
            e=Frames(4); while(e.MoveNext()) yield return null;
            Check(station.PadPoint==BoardPoint.OutN,"The highlight goes to N for the black probe");
            e=PadPressUntil(GamepadButton.South,()=>station.BlackProbe==BoardPoint.OutN,"Controller: A puts the black probe on N"); while(e.MoveNext()) yield return null;
            e=Frames(4); while(e.MoveNext()) yield return null;
            Check(station.PadPoint==BoardPoint.OutL,"Then the highlight follows Ohmar's advice to L");
            e=PadPressUntil(GamepadButton.South,()=>session.Stage==TrainingStage.IntroductionComplete,"Controller: A puts the red probe on L"); while(e.MoveNext()) yield return null;
            var test=session.BoardState;
            Check(test.HasTest && test.LastTest.IsLamp && station.MeterDisplay=="176","Controller: A puts the red probe on L and the meter reads 176 Ω, the lamp");
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            e=Shot("02i-m1-controller-meter"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.BasicsComplete,"Mission 1 completes after the four tools on the board");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Shot("03-m1-complete"); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="TOOL BASICS COMPLETE","Tool basics ends on its completion card");
            Check(provider.GetLockState(BoardAssessment.BasicsMissionId)==MissionLockState.Completed && provider.GetLockState(BoardAssessment.ConnectMissionId)==MissionLockState.Unlocked
                && provider.GetLockState(BoardAssessment.MadameMissionId)==MissionLockState.Locked,"Finishing Tool basics opens only First connection");
            // Play again: now Ohmar's explanations can be skipped by holding A.
            int lessonRecords=provider.LearningHistory().Length;
            e=Press(room,"Play again"); while(e.MoveNext()) yield return null;
            Check(session.ReplayingBasics && session.Stage==TrainingStage.BasicsTeaching,"Play again replays Tool basics");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(room.GuideSkipVisible,"On a replay, Ohmar's explanation shows a hold-to-skip prompt");
            e=Shot("03b-m1-replay-skip-prompt"); while(e.MoveNext()) yield return null;
            e=HoldPad(GamepadButton.South,1.1f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BasicsPractice,"Holding A skips the explanation and the demonstration on a replay");
            // The pause menu, as in any game.
            e=Tap(Key.Escape); while(e.MoveNext()) yield return null;
            Check(room.PauseMenuOpen && Time.timeScale==0,"Esc opens the pause menu and stops the world");
            Check(new[]{"Resume","Retry","Controls","Settings","Mission select","Main menu"}.All(label=>FindButton(room,label)!=null),
                "The pause menu offers Resume, Retry, Controls, Settings, Mission select and Main menu");
            e=Shot("03c-pause-menu"); while(e.MoveNext()) yield return null;
            e=Press(room,"Controls"); while(e.MoveNext()) yield return null;
            Check(room.PausePage=="controls","Controls lists the controller and the mouse controls");
            Check(room.GetComponentsInChildren<RectTransform>(true).Any(r=>r.name=="Controller map" && r.gameObject.activeInHierarchy),"With a controller, the Controls page shows the controller's map");
            e=Shot("03d-pause-controls"); while(e.MoveNext()) yield return null;
            e=PadPress(GamepadButton.East); while(e.MoveNext()) yield return null;
            Check(room.PauseMenuOpen && room.PausePage=="main","B steps back to the pause menu");
            e=Press(room,"Settings"); while(e.MoveNext()) yield return null;
            bool volumeWasSet=PlayerPrefs.HasKey(GameSettings.VolumeKey);
            int volume=GameSettings.Volume;
            Log("Volume setting before the test: stored="+volumeWasSet+" value="+volume);
            e=Press(room,"Volume down"); while(e.MoveNext()) yield return null;
            Check(GameSettings.Volume==Math.Max(0,volume-1),"Settings change the volume");
            e=Press(room,"Volume up"); while(e.MoveNext()) yield return null;
            Check(GameSettings.Volume==Math.Min(GameSettings.Steps,Math.Max(0,volume-1)+1),"and set it back");
            if(!volumeWasSet) { PlayerPrefs.DeleteKey(GameSettings.VolumeKey); PlayerPrefs.Save(); GameSettings.Apply(); }
            e=Shot("03e-pause-settings"); while(e.MoveNext()) yield return null;
            e=PadPress(GamepadButton.East); while(e.MoveNext()) yield return null;
            e=PadPress(GamepadButton.East); while(e.MoveNext()) yield return null;
            Check(!room.PauseMenuOpen && Time.timeScale==1,"B closes the menu and the world runs again");
            session.SelectMission(BoardAssessment.BasicsMissionId);
            e=Frames(4); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && !session.ReplayingBasics && provider.LearningHistory().Length==lessonRecords,
                "Leaving the replay returns to the finished lesson; nothing was recorded");

            // ------------------------------------------------ Mission 2: First connection
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            Check(session.IsConnectMission && session.Stage==TrainingStage.Orientation,"Next mission opens First connection");
            e=Seconds(1.5f); while(e.MoveNext()) yield return null;
            Check(station.Active && station.Board.Built && station.Meter.Built,"The wiring board, panel and multimeter stand on Main's bench");
            // How the circuit works, on a finished and powered board with its current shown.
            Check(station.CurrentState=="flow" && room.DialogueLine.Contains("must come back on N"),"First connection opens on a finished circuit with its current shown: out on L, back on N");
            e=Shot("04-m2-board-intro"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="flow" && room.DialogueLine.StartsWith("RED is the LINE"),"Red is the line, shown carrying the current");
            e=Shot("04b-m2-red-line"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="live" && station.LampLevel<.3f,"The switch off: the current stops and the lamp goes dark, the red wire still live");
            e=Shot("04c-m2-switch-off"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="flow","The switch on: the current flows again, on through the yellow switch leg");
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="flow" && room.DialogueLine.StartsWith("WHITE is the NEUTRAL"),"White is the neutral, the way back");
            e=Shot("04d-m2-neutral"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"04e-m2-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardSymbolTeaching,"Ohmar starts with the four symbols");
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="none","The finished circuit is put away: the real, half-wired board is back");
            e=Seconds(1.5f); while(e.MoveNext()) yield return null;
            e=Shot("05-m2-symbol-supply"); while(e.MoveNext()) yield return null;
            Check(!room.GuideSkipVisible,"The first time through, the symbols show no skip prompt");
            for(int part=0;part<4;part++) {
                while(session.Stage==TrainingStage.BoardSymbolTeaching) yield return null;
                Check(session.Stage==TrainingStage.BoardSymbolPractice,"Symbol "+(part+1)+" demonstrated, then the learner finds it");
                if(part==1) { e=Shot("06-m2-symbol-find-switch"); while(e.MoveNext()) yield return null; }
                Check(!session.ConfirmBoardSymbol((part+1)%4),"A wrong part does not count");
                // Point at the real part on the board and click it.
                var target=Screen(room.ViewCamera,station.SymbolPosition(part));
                e=Click(target); while(e.MoveNext()) yield return null;
                e=Frames(3); while(e.MoveNext()) yield return null;
                if(session.BoardSymbolIndex<=part) { Log("Pointer click missed symbol "+part+"; confirming directly."); Check(session.ConfirmBoardSymbol(part),"Symbol "+(part+1)+" confirmed"); }
                else Check(true,"Clicking the "+new[]{"supply","switch","lamp","wire"}[part]+" on the board confirms it");
            }
            Check(session.Stage==TrainingStage.BoardGuided,"The guided build follows the symbols");
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            e=Shot("07-m2-guided-start"); while(e.MoveNext()) yield return null;
            Log("Ohmar: "+station.GuideLine);
            Check(station.GuideLine.Contains("Breaker OFF"),"Ohmar's first advice is to switch the breaker off");
            // Real mouse: click the breaker on the wall panel.
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Board.BreakerTarget.position),()=>station.State.Board.BreakerState==BreakerState.Off,"Clicking the breaker switches it OFF"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Shot("08-m2-prove-dead-advice"); while(e.MoveNext()) yield return null;
            // Meter from the tool rack, dial by clicking the meter, probes by clicking terminals.
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(1),()=>station.SelectedTool==(int)BoardTool.Meter,"Clicking the rack picks up the meter"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Meter.BodyBounds.center),()=>station.MeterMode==MeterMode.AcVolts,"Clicking the meter turns its dial to V~"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Board.TerminalPosition(BoardPoint.OutN)),()=>station.BlackProbe==BoardPoint.OutN,"Clicking N places the black probe"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Board.TerminalPosition(BoardPoint.OutL)),()=>station.RedProbe==BoardPoint.OutL,"Clicking L places the red probe"); while(e.MoveNext()) yield return null;
            Check(station.MeterDisplay=="0.0" && station.State.IsolationVerified,"The meter reads 0.0 V and the board is proven dead");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("09-m2-meter-dead-check"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>new Vector2(200,200),()=>station.SelectedTool==-1,"Right click puts the meter down",true); while(e.MoveNext()) yield return null;
            // Stripper: drag the insulation off the switch's line end. First too far, as people do.
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(3),()=>station.SelectedTool==(int)BoardTool.Stripper,"The stripper is picked up from the rack"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Switch);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Until(()=> { end=Screen(room.ViewCamera,station.Board.WireEndPosition(BoardPoint.SwIn)); return Drag(end,end+Vector2.up*full*.95f,10,"10a-m2-strip-too-long-drag"); },
                ()=>station.State.Board.End(BoardPoint.SwIn).Strip!=StripLength.None,"Dragging the stripper cuts the insulation"); while(e.MoveNext()) yield return null;
            Check(station.State.Board.End(BoardPoint.SwIn).Strip==StripLength.Long,"Pulling the stripper too far leaves too much bare copper");
            Check(station.Confirmation.Contains("3.8 cm") && station.Confirmation.Contains("too much bare copper"),"The stripper confirms the cut and its length: "+station.Confirmation);
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            Check(station.GuideLine.Contains("shorter"),"Ohmar asks for a shorter strip: "+station.GuideLine);
            e=Shot("10b-m2-strip-too-long-feedback"); while(e.MoveNext()) yield return null;
            e=Until(()=> { end=Screen(room.ViewCamera,station.Board.WireEndPosition(BoardPoint.SwIn)); return Drag(end,end+Vector2.up*full*.55f,10,"10c-m2-strip-good-drag"); },
                ()=>station.State.Board.End(BoardPoint.SwIn).Strip==StripLength.Good,"Stripping again, about 2 cm, gives a good end"); while(e.MoveNext()) yield return null;
            Check(station.Confirmation.StartsWith("✓ Stripped 2.2 cm"),"The stripper confirms a good strip: "+station.Confirmation);
            e=Shot("10d-m2-stripped"); while(e.MoveNext()) yield return null;
            // Pliers: circle the screw clockwise to hook the copper. Letting go early does nothing.
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(2),()=>station.SelectedTool==(int)BoardTool.Pliers,"The pliers are picked up from the rack"); while(e.MoveNext()) yield return null;
            screw=Screen(room.ViewCamera,station.Board.TerminalPosition(BoardPoint.SwIn));
            e=Until(()=>Circle(screw,40,110,8),()=>station.Confirmation.Contains("Keep circling"),"Letting go of the pliers early says to keep circling"); while(e.MoveNext()) yield return null;
            Check(!station.State.Board.End(BoardPoint.SwIn).Seated,"Letting go early leaves the wire unhooked");
            e=Until(()=>Circle(screw,40,320,18,"10e-m2-hook-circle"),()=>station.State.Board.End(BoardPoint.SwIn).Seated,"Circling the screw with the pliers closes the hook by itself"); while(e.MoveNext()) yield return null;
            var hooked=station.State.Board.End(BoardPoint.SwIn);
            Check(hooked.Wrap==WireWrap.Clockwise,"The hook is clockwise");
            Check(station.Confirmation.Contains("Hooked clockwise"),"The pliers confirm the hook: "+station.Confirmation);
            e=Shot("10f-m2-hooked"); while(e.MoveNext()) yield return null;
            // Screwdriver: the wrong way first, then a full clockwise turn.
            e=ClickUntil(()=>room.PracticeController.ToolRailSlotPosition(0),()=>station.SelectedTool==(int)BoardTool.Screwdriver,"The screwdriver is picked up from the rack"); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(screw,40,-120,8),()=>station.Confirmation.Contains("Already loose"),"Turning a loose screw the wrong way says which way tightens"); while(e.MoveNext()) yield return null;
            Check(!station.State.Board.Tight(BoardPoint.SwIn),"The wrong way does not tighten it");
            e=Until(()=>Circle(screw,40,ScrewCircle,ScrewSteps,"10g-m2-screwdriver-turn"),()=>station.State.Board.Tight(BoardPoint.SwIn),"Circling clockwise with the screwdriver tightens the terminal"); while(e.MoveNext()) yield return null;
            Check(station.State.Board.Contact(BoardPoint.SwIn),"The terminal makes contact");
            Check(station.Confirmation.Contains("Tightened"),"The screwdriver confirms it: "+station.Confirmation);
            e=Shot("11-m2-switch-terminal-done"); while(e.MoveNext()) yield return null;
            // Empty hands: clicking a terminal takes a close look; right click steps back.
            e=ClickUntil(()=>new Vector2(200,200),()=>station.SelectedTool==-1,"Right click puts the screwdriver down",true); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Switch);
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Board.TerminalPosition(BoardPoint.SwIn)),()=>station.Inspecting==BoardPoint.SwIn,"Clicking a terminal with empty hands takes a close look"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Shot("11b-m2-close-look"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>new Vector2(200,200),()=>station.Inspecting==null,"Right click steps back from the close look",true); while(e.MoveNext()) yield return null;
            e=Solve(station,session,()=>session.Stage!=TrainingStage.BoardGuided); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardDemonstration,"The guided lamp works, then Ohmar's demonstration starts");
            Check(session.BoardLesson.Build.Mistakes.Count==0,"The guided build had no mistakes");
            e=ExpectUnskippable(room,"Ohmar's short-circuit demonstration"); while(e.MoveNext()) yield return null;
            e=WaitCinematic(room,"12-m2-short-demo",2.5f,9.5f,11.6f,13.9f,16.8f,20f,23f,25.5f); while(e.MoveNext()) yield return null;
            Check(cinematicCurrent.SequenceEqual(new[]{"flow","none","none","short","none","short","flow","none"}),
                "The short demonstration shows the current: the right path, the shortcut through bare copper, stopped by the trip, again slowly, then the right path ("+string.Join(",",cinematicCurrent)+")");
            Check(session.Stage==TrainingStage.BoardGuidedFix,"After the short-circuit cinematic the learner fixes it");
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Shot("13-m2-fix-start"); while(e.MoveNext()) yield return null;
            Log("Ohmar: "+station.GuideLine);
            e=Solve(station,session,()=>session.Stage!=TrainingStage.BoardGuidedFix); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.BoardLesson.Complete,"First connection completes after the guided fix");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Shot("14-m2-complete"); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="FIRST CONNECTION COMPLETE","First connection ends on its completion card");
            CaptureArt(room.ViewCamera,BoardAssessment.ConnectMissionId);
            lessonRecords=provider.LearningHistory().Length;
            e=Press(room,"Play again"); while(e.MoveNext()) yield return null;
            Check(session.ReplayingConnect && session.Stage==TrainingStage.BoardSymbolTeaching,"Play again replays First connection");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(room.GuideSkipVisible,"On a replay, the symbols show a hold-to-skip prompt");
            e=HoldPad(GamepadButton.South,1.1f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardGuided,"Holding A skips the symbols straight to the wiring on a replay");
            session.SelectMission(BoardAssessment.ConnectMissionId);
            e=Frames(4); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && !session.ReplayingConnect && provider.LearningHistory().Length==lessonRecords,
                "Leaving the replay returns to the finished lesson; nothing was recorded");
            Check(provider.GetLockState(BoardAssessment.ConnectMissionId)==MissionLockState.Completed && provider.GetLockState(BoardAssessment.MadameMissionId)==MissionLockState.Unlocked
                && provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Locked,"First connection opens only Madame Short");
            Check(provider.History().Length==0,"Missions 1 and 2 are recorded but not scored");

            // ------------------------------------------------ Mission 3: Madame Short
            e=Press(room,"Face Madame Short"); while(e.MoveNext()) yield return null;
            Check(session.IsBoardBoss && session.Stage==TrainingStage.Ready,"Madame Short's mission waits for Start");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Shot("15-m3-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"15b-m3-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            e=ExpectUnskippable(room,"Madame Short's entrance"); while(e.MoveNext()) yield return null;
            e=WaitCinematic(room,"16-m3-entrance",1.5f,4.2f,7f); while(e.MoveNext()) yield return null;
            // (The entrance's first shot is the card picture; taken on the replay below.)
            Check(session.Stage==TrainingStage.Assessment,"The entrance cinematic starts the boss fight");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(string.IsNullOrEmpty(station.GuideLine),"No guidance during the boss");
            e=Shot("17-m3-fight-start"); while(e.MoveNext()) yield return null;
            // Probes on a live board, dial turned through Ω and put down before it rests there.
            station.SelectTool((int)BoardTool.Meter);
            station.PlaceProbe(false,BoardPoint.OutN); station.PlaceProbe(true,BoardPoint.OutL);
            station.SetMeterMode(MeterMode.AcVolts); station.SetMeterMode(MeterMode.Ohms);
            station.SelectTool(-1);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(station.State.HP==100,"Turning the dial past Ω on a live board is not a measurement");
            // A dangerous mistake: a screwdriver on a live terminal.
            station.SelectTool((int)BoardTool.Screwdriver);
            Check(!station.Turn(BoardPoint.SwOut,false),"Touching a live terminal is refused");
            Check(station.State.HP==60 && !station.State.GameOver,"Working live costs 40 HP");
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(!station.Confirmation.StartsWith("Zap") && !room.ToastShown.StartsWith("−") && room.PlayerHpShown=="60",
                "In the boss nothing pops up for the mistake, only the HP bar drops to 60 ("+room.ToastShown+" / "+station.Confirmation+")");
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            e=Shot("18-m3-hp-damage"); while(e.MoveNext()) yield return null;
            station.SelectTool(-1);
            e=Solve(station,session,()=>session.Stage!=TrainingStage.Assessment); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.score==60 && session.Result.outcome==AttemptOutcome.Passed,"Finishing with 60 HP passes with a score of 60");
            e=ExpectUnskippable(room,"Madame Short's defeat"); while(e.MoveNext()) yield return null;
            e=WaitCinematic(room,"19-m3-victory",1.4f,2.9f,4.9f,6.4f,8.8f,10.6f); while(e.MoveNext()) yield return null;
            Check(room.BoardCinematic.BossGone && !room.BossVisible,"Madame Short falls, lies fizzing and vanishes in a last discharge");
            Log("Her lowest point while lying: "+floorGapMin.ToString("0.000")+" to "+floorGapMax.ToString("0.000")+" m above the floor");
            Check(floorGapMin>-.04f && floorGapMax<.04f,"She lies on the floor, neither floating nor sunk into it");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("20-m3-result"); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="MADAME SHORT DEFEATED","The result card shows the win with its HP score");
            Log("Madame Short's card: "+string.Join(" / ",room.ResultsRows));
            Check(room.ResultsRows.Length==1 && room.ResultsRows[0].StartsWith("DANGEROUS") && room.ResultsRows[0].Contains("breaker was ON")
                && room.ResultsRows[0].Contains("switch load terminal") && room.ResultsRows[0].EndsWith("−40 HP"),"The end card names the mistake, where it was and what it cost");
            Check(provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Unlocked,"Passing Madame Short opens her revenge");
            e=Press(room,"Replay"); while(e.MoveNext()) yield return null;
            Check(room.BossVisible,"Replay brings Madame Short back for the fight");
            e=WaitStarted(room); while(e.MoveNext()) yield return null;
            for(float until=Time.unscaledTime+3;Time.unscaledTime<until && room.BoardCinematic.Elapsed<2.2f;) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.MadameMissionId);
            e=SkipReplay(room,"Madame Short's entrance","20a-m3-replay-skip-prompt"); while(e.MoveNext()) yield return null;
            for(int i=0;i<30 && session.Stage!=TrainingStage.Assessment;i++) yield return null;
            Check(session.Stage==TrainingStage.Assessment,"Replay starts a fresh attempt after the skipped entrance");
            // Pausing a scored fight: the attempt's clock stops; leaving asks first.
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Log("Before Start: stage="+session.Stage+" paused="+session.Paused+" savePending="+session.SavePending+" cinematic="+room.BoardCinematic.Active
                +" menu="+room.PauseMenuOpen+" timeScale="+Time.timeScale+" pad="+(Gamepad.current!=null ? Gamepad.current.name:"none")+" pads="+Gamepad.all.Count);
            e=PadPressUntil(GamepadButton.Start,()=>room.PauseMenuOpen,"Start opens the pause menu in a fight"); while(e.MoveNext()) yield return null;
            Check(room.PauseMenuOpen && session.Paused,"The fight is paused while the menu is open");
            e=Shot("20b-m3-pause-in-fight"); while(e.MoveNext()) yield return null;
            e=Press(room,"Mission select"); while(e.MoveNext()) yield return null;
            Check(room.PausePage=="confirm","Leaving a scored fight asks first");
            e=Press(room,"Cancel"); while(e.MoveNext()) yield return null;
            Check(room.PausePage=="main","Cancel returns to the pause menu");
            e=PadPressUntil(GamepadButton.East,()=>!room.PauseMenuOpen,"B closes the pause menu"); while(e.MoveNext()) yield return null;
            Check(!session.Paused && session.Stage==TrainingStage.Assessment && Time.timeScale==1,"and the fight goes on");
            // No guidance in the boss, but the hands work the same: strip one end by mouse.
            e=Solve(station,session,()=>session.Stage!=TrainingStage.Assessment || BoardCoach.Next(station.State).Kind==BoardStepKind.Strip); while(e.MoveNext()) yield return null;
            var bossStrip=BoardCoach.Next(station.State);
            Check(session.Stage==TrainingStage.Assessment && bossStrip.Kind==BoardStepKind.Strip,"Madame Short's board needs an end stripped");
            station.SelectTool((int)BoardTool.Stripper); station.Focus(ZoneOf(bossStrip.Point));
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            var bossEnd=Screen(room.ViewCamera,station.Board.WireEndPosition(bossStrip.Point));
            e=Until(()=> { bossEnd=Screen(room.ViewCamera,station.Board.WireEndPosition(bossStrip.Point)); return Drag(bossEnd,bossEnd+Vector2.up*full*.5f,10,"20b-m3-boss-strip-drag"); },
                ()=>station.Confirmation.StartsWith("Stripped"),"The boss strip is cut by mouse"); while(e.MoveNext()) yield return null;
            Check(station.State.Board.End(bossStrip.Point).Strip==StripLength.Good && station.Confirmation=="Stripped 2.0 cm","The boss confirms the cut without judging it: "+station.Confirmation);
            e=Shot("20c-m3-boss-stripped"); while(e.MoveNext()) yield return null;
            station.SelectTool(-1);
            e=Solve(station,session,()=>session.Stage!=TrainingStage.Assessment); while(e.MoveNext()) yield return null;
            Check(session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed,"A clean run keeps all 100 HP");
            e=WaitCinematic(room,"21-m3-clean-victory"); while(e.MoveNext()) yield return null;

            // ------------------------------------------------ Mission 4: Madame Short's revenge
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.RevengeMissionId && session.Stage==TrainingStage.Ready,"Next mission opens Madame Short's revenge");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"22b-m4-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            e=ExpectUnskippable(room,"The revenge's first entrance"); while(e.MoveNext()) yield return null;
            e=WaitCinematic(room,"22-m4-entrance",1.5f,4.8f); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Shot("23-m4-fight-start"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Stripper);
            station.Strip(BoardPoint.SwIn,.55f);
            Check(station.State.HP==60,"First live touch: 60 HP left");
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(!room.ToastShown.StartsWith("−") && !station.Confirmation.StartsWith("Zap") && room.PlayerHpShown=="60","The revenge: the live touch pops up nothing, only the HP bar drops");
            station.Strip(BoardPoint.SwIn,.55f);
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Failed && session.Result.failedGates.Any(g=>g.id=="BOARD-HP"),"Below 60 HP is Game Over and saved as failed");
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(!room.ToastShown.StartsWith("−") && !station.Confirmation.StartsWith("Zap"),"The mistake that ends the fight pops up nothing either ("+room.ToastShown+")");
            // The revenge's card picture: Madame Short laughing over a Game Over, her arcs crackling.
            e=WaitStarted(room); while(e.MoveNext()) yield return null;
            for(float until=Time.unscaledTime+5;Time.unscaledTime<until && room.BoardCinematic.Elapsed<3.2f;) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.RevengeMissionId);
            e=WaitCinematic(room,"24-m4-game-over",3.5f,4.6f); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("25-m4-game-over-result"); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="GAME OVER","The result card shows the Game Over");
            Log("Game Over card: "+string.Join(" / ",room.ResultsRows));
            Check(room.ResultsRows.Length>=1 && !room.ResultsRows[0].StartsWith("CLEAN"),"The Game Over card lists what went wrong");
            Check(provider.GetLockState(BoardAssessment.RevengeMissionId)==MissionLockState.Unlocked && FindButton(room,"Next mission")==null,"Game Over keeps the next mission locked until a pass");
            e=Press(room,"Retry"); while(e.MoveNext()) yield return null;
            e=SkipReplay(room,"The revenge's entrance"); while(e.MoveNext()) yield return null;
            for(int i=0;i<30 && session.Stage!=TrainingStage.Assessment;i++) yield return null;
            e=Solve(station,session,()=>session.Stage!=TrainingStage.Assessment,120); while(e.MoveNext()) yield return null;
            Check(session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"Retrying the revenge cleanly passes with 100");
            e=WaitCinematic(room,"26-m4-victory",3f,7f); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("27-m4-result"); while(e.MoveNext()) yield return null;
            foreach(var id in new[]{BoardAssessment.BasicsMissionId,BoardAssessment.ConnectMissionId,BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId})
                Check(provider.GetLockState(id)==MissionLockState.Completed,id+" shows as completed");
            // The progress page, from the result's details.
            e=Press(room,"History"); while(e.MoveNext()) yield return null;
            var workflow=UnityEngine.Object.FindAnyObjectByType<TrainingWorkflowScreen>();
            for(float until=Time.unscaledTime+3;Time.unscaledTime<until && (workflow==null || workflow.Page!="history");) { yield return null; workflow=UnityEngine.Object.FindAnyObjectByType<TrainingWorkflowScreen>(); }
            Check(workflow!=null && workflow.Page=="history","The result card's History opens the progress page");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(workflow.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Open saved result",StringComparison.Ordinal))==4,"The progress page lists the four boss attempts");
            e=Shot("29-history"); while(e.MoveNext()) yield return null;
            workflow.GetComponentsInChildren<Button>().First(b=>b.name=="Back").onClick.Invoke();
            for(float until=Time.unscaledTime+3;Time.unscaledTime<until && !room.isActiveAndEnabled;) yield return null;
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            // Back to the map: Location 2 opens with its reveal.
            e=Press(room,"Back to missions"); while(e.MoveNext()) yield return null;
            var map=UnityEngine.Object.FindAnyObjectByType<MissionMapScreen>();
            for(float until=Time.unscaledTime+4;Time.unscaledTime<until && !map.RevealPlaying;) yield return null;
            Check(map.RevealPlaying,"Back on the map, the new location's reveal plays");
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            e=Shot("28-l2-reveal-1"); while(e.MoveNext()) yield return null;
            e=Seconds(4.4f); while(e.MoveNext()) yield return null;
            e=Shot("28-l2-reveal-2"); while(e.MoveNext()) yield return null;
            for(float until=Time.unscaledTime+15;Time.unscaledTime<until && map.RevealPlaying;) yield return null;
            Check(!map.RevealPlaying && map.LastRevealedLocation=="loc-residential-house","The reveal opens Location 2");
            var world=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.Map.MapWorldController>();
            Check(world.NodeFor("loc-residential-house").State!=CircuiTrain.UI.Map.MapLocationNode.NodeState.Locked
                && world.NodeFor("loc-training-academy").State==CircuiTrain.UI.Map.MapLocationNode.NodeState.Completed,"Location 1 shows as cleared and Location 2 as open");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            e=Shot("28-l2-unlocked-map"); while(e.MoveNext()) yield return null;
            var history=provider.History();
            Check(history.Length==4,"Four scored attempts saved: 60, 100, game over, 100");
            Log("Scores: "+string.Join(", ",history.Select(a=>a.missionId+"="+a.score+" "+a.outcome)));
            // An instructor import re-checks every score against its replayed evidence.
            string path=Path.Combine(Application.temporaryCachePath,"BoardSmoke",Guid.NewGuid().ToString("N"),"instructor.db");
            using(var teacher=new TrainingRepository(path)) {
                teacher.SetupInstructor("internal-smoke",TrainingJson.Hash("internal-smoke"),"738291");
                var student=teacher.AddStudent("INTERNAL-BOARD-IMPORT",true);
                var transfer=provider.Export(); teacher.Import(transfer,student.id);
                Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(history.Select(JsonUtility.ToJson)),"Instructor import replays and accepts every board attempt and lesson");
            }
            Log("Retained internal learner: "+code);
            completed=true;
        }
    }
}
