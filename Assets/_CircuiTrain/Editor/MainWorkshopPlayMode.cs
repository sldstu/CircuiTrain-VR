using System;
using System.Collections;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        static void RoomClick(string label)
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            CheckRoomBounds(room);
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled && b.name==label).ToArray();
            if(buttons.Length!=1) throw new InvalidOperationException("Main room control not available: "+label);
            buttons[0].onClick.Invoke();
        }
        static void CheckRoomBounds(MainWorkshopExperience room)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var button in room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled)) {
                // Editor update can report the host window's Screen size rather than the fixed Game render.
                var viewport=button.GetComponentInParent<Canvas>().rootCanvas.pixelRect;
                var corners=new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                if(corners.Any(p=>p.x<viewport.xMin || p.x>viewport.xMax || p.y<viewport.yMin || p.y>viewport.yMax))
                    throw new InvalidOperationException("Main room control falls outside its rendered canvas: "+button.name+"; viewport="+viewport+"; corners="+string.Join(", ",corners.Select(p=>p.ToString()))+"; grid="+button.GetComponentInParent<GridLayoutGroup>().cellSize);
                var label=button.GetComponentInChildren<Text>();
                if(string.IsNullOrWhiteSpace(label.text)) throw new InvalidOperationException("Main room control has no visible label: "+button.name);
                if(label.preferredHeight>label.rectTransform.rect.height+1)
                    throw new InvalidOperationException("Main room control text is clipped: "+button.name);
            }
        }
        static IEnumerator ExerciseMainRoom(ProductionTrainingProvider provider)
        {
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>(); var session=provider.Training;
            if(session.IsLocationOne) {
                var location=session.IsFirstLampMission ? ExerciseShortCircuitLocation(room,provider):ExerciseLocationOne(room,provider);
                while(location.MoveNext()) yield return null;
                yield break;
            }
            Check(room.gameObject.scene.path==TrainingShellMigration.MainPath,"Real workshop is serialized in Main");
            Check(room.transform.Find("Repair workbench")!=null && room.transform.Find("Manong Ohmar")!=null,"Main contains the supplied repair workbench and Ohmar");
            var benchBounds=room.transform.Find("Repair workbench").GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=> { a.Encapsulate(b); return a; });
            var rearWall=room.transform.Find("Env_Greybox_ToolWorkshop/Wall_Back").GetComponent<Renderer>().bounds;
            Check(Mathf.Abs(benchBounds.max.z-rearWall.min.z)<.002f,"Saved Main workbench is flush against the rear wall");
            var plaster=room.transform.Find("Env_Greybox_ToolWorkshop/Wall_Back").GetComponent<Renderer>().sharedMaterial;
            Check(plaster.GetTexture("_BaseMap")!=null && plaster.GetTexture("_BumpMap")!=null,"Main walls have actual plaster color and normal textures");
            var ohmar=room.transform.Find("Manong Ohmar");
            var detailed=ohmar.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="manong_ohmar_LOD0");
            Check(detailed.sharedMesh.GetIndexCount(0)/3>17000 && detailed.bones.Length==20,"Main retains Ohmar's appearance with a more detailed animated mentor mesh");
            Check(UnityEditor.AssetDatabase.GetAssetPath(detailed.sharedMesh).Contains("/Detailed/"),"Main uses the reviewed Ohmar derivative rather than the raw two-million-triangle source");
            Check(room.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null && m.shader!=null && m.shader.name!="Hidden/InternalErrorShader")),"Visible Main geometry has assigned working materials");
            Check(room.ToolTargets.Take(2).All(t=>t.GetComponentsInChildren<MeshFilter>().Any(m=>m.sharedMesh!=null && UnityEditor.AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith("Assets/_CircuiTrain/Prefabs/Tools/",StringComparison.Ordinal))),"Driver and meter retain their supplied imported 3D assets");
            Check(room.ToolTargets.Skip(2).All(t=>t.GetComponentInChildren<PracticeToolArticulation>()!=null && t.GetComponentsInChildren<MeshFilter>().All(m=>UnityEditor.AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith("Assets/_CircuiTrain/Art/Tools/Practice/",StringComparison.Ordinal))),"Pliers and stripper use articulated derivatives with recorded source geometry");
            Check(UnityEngine.Object.FindAnyObjectByType<HubToolPresentation>()==null,"Main mission does not instantiate the detached testing viewport");
            for(float until=Time.realtimeSinceStartup+1.2f;Time.realtimeSinceStartup<until;) yield return null;
            var beforePose=new Mesh(); var afterPose=new Mesh(); detailed.BakeMesh(beforePose);
            for(float until=Time.realtimeSinceStartup+.3f;Time.realtimeSinceStartup<until;) yield return null;
            detailed.BakeMesh(afterPose);
            var firstVertices=beforePose.vertices; var secondVertices=afterPose.vertices;
            Check(firstVertices.Length==secondVertices.Length && firstVertices.Where((v,i)=>Vector3.Distance(v,secondVertices[i])>.00001f).Any(),
                "Ohmar's retained live tutor animation actually deforms the detailed Main mesh");
            var posedBounds=new Bounds(detailed.transform.TransformPoint(firstVertices[0]),Vector3.zero);
            foreach(var vertex in firstVertices) posedBounds.Encapsulate(detailed.transform.TransformPoint(vertex));
            Check(posedBounds.size.y>1.5f && posedBounds.size.y<2,"Detailed Ohmar retains a stable human-sized skinned pose in world space");
            UnityEngine.Object.Destroy(beforePose); UnityEngine.Object.Destroy(afterPose);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainRoomOverview.png"); yield return null;
            gamepad=InputSystem.AddDevice<Gamepad>(); mouse=InputSystem.AddDevice<Mouse>(); selectionKeyboard=InputSystem.AddDevice<Keyboard>();
            var audio=CheckMainAudio(); while(audio.MoveNext()) yield return null;
            Check(room.MissionTitle=="MISSION 1 · CHOOSE YOUR TOOLS" && room.InstructionRole.Contains("GUIDANCE"),"Main identifies the mission and distinguishes Ohmar guidance before play");
            Check(EventSystem.current.currentSelectedGameObject?.name=="Start","Main has one controller-accessible Start action");
            Press(GamepadButton.South); yield return null; Release(); yield return null;
            var lessons=UseControlledLessons(room); while(lessons.MoveNext()) yield return null;
            foreach(var cue in new[]{WorkshopCue.Select,WorkshopCue.Lock,WorkshopCue.ScrewTurn,WorkshopCue.Grip,WorkshopCue.Strip,WorkshopCue.Seat,WorkshopCue.Clip,WorkshopCue.Meter,WorkshopCue.Done,WorkshopCue.Cancel,WorkshopCue.Error})
                Check(WorkshopSoundPlayer.Instance.Count(cue)>0,"Actual manual lesson inputs play "+cue+" feedback");
            Check(session.Stage==TrainingStage.Ready && provider.History().Length==0,"Player-controlled tool preparation remains unscored");
            Check(RoomHasControl(room,"Review tool lessons"),"Prepared accounts can revisit the improved teaching from the actual first mission");
            RoomClick("Review tool lessons"); yield return null;
            Check(session.ReviewingTools && session.Stage==TrainingStage.Teaching && session.Lesson==0 && room.MissionPhase.Contains("UNSCORED REVIEW"),
                "Review opens the named first-tool introduction and labels it unscored");
            session.EndToolReview(); yield return null;
            Check(session.Stage==TrainingStage.Ready && session.Lesson==4 && provider.History().Length==0,"Leaving review preserves completed preparation and score history");
            RoomClick("Begin assessment"); yield return null;
            Check(room.MissionPhase=="MISSION ACTIVE" && room.MissionToast=="MISSION STARTED" && room.InstructionRole=="MISSION TASK","Assessment starts with an upper mission notice and task label");
            var benchAssessment=UseMainSelectionAssessment(room,true); while(benchAssessment.MoveNext()) yield return null;
            Check(session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed,"Actual Main workshop saves the full first-mission pass");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainRoomResult.png"); yield return null;
            CheckCompactMainResult(room,true);
            RoomClick("Details"); yield return null;
            Check(room.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(session.Result.feedback[0].evidence)),"Requested result details show the saved evidence");
            RoomClick("Back to result"); yield return null;
            CheckCompactMainResult(room,true);
            RoomClick("Details"); yield return null;
            RoomClick("History"); yield return null;
            Click("Open saved result"); yield return null;
            Check(UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>()==room && session.Stage==TrainingStage.Result,"Saved result history returns to the actual Main room");
            Check(UnityEngine.Object.FindObjectsByType<HubToolPresentation>(FindObjectsInactive.Include).Length==0 && UnityEngine.Object.FindObjectsByType<HubSafetyPresentation>(FindObjectsInactive.Include).Length==0,"Main history never creates the retired testing viewports");
            RoomClick("Details"); yield return null;
            RoomClick("Practice"); yield return null;
            int scoredAttempts=provider.History().Length;
            var refresher=UseMainSelectionRefresher(room); while(refresher.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Ready && provider.History().Length==scoredAttempts,"Physical refresher returns to Ready without adding a scored attempt");
            RoomClick("Begin assessment"); yield return null;
            benchAssessment=UseMainSelectionAssessment(room,false); while(benchAssessment.MoveNext()) yield return null;
            Check(session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed,"Physical refresher permits a new independently completed Main assessment");
            RoomClick("Next mission"); yield return null;
            var lampRun=ExerciseMainLamp(room); while(lampRun.MoveNext()) yield return null;
            var expected=provider.History();
            using(var teacher=new TrainingRepository(Path.Combine(Application.temporaryCachePath,"MainRoomSmoke",Guid.NewGuid().ToString("N"),"teacher.db"))) {
                teacher.SetupInstructor("internal",TrainingJson.Hash("internal"),"123456"); var student=teacher.AddStudent("INTERNAL-MAIN-ROOM",true);
                string transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(expected.Select(JsonUtility.ToJson)),"Main room results retain identical instructor-transfer evidence");
            }
            File.AppendAllText(Report,"Internal account: "+provider.Account?.username+"\nGenerated learner: "+session.Learner.alias+"\n");
        }
        static bool HasMainAction(IHubTrainingSession session,TrainingAction action,string target=null,string value=null) =>
            session.Snapshot?.events.Any(e=>e.action==action && (target==null || e.target==target) && (value==null || e.value==value))==true;
        static void CheckCompactMainResult(MainWorkshopExperience room,bool passed)
        {
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled).ToArray();
            Check(buttons.Length==4 && RoomHasControl(room,passed ? "Replay":"Retry") && RoomHasControl(room,"Details") && RoomHasControl(room,"Back to missions"),
                "Default result offers next mission, replay/retry, back to missions and optional Details");
            var next=buttons.Single(b=>b.name=="Next mission");
            Check(next.interactable==(passed && room.Session.MissionId==HubToolsAssessment.MissionId),"Next mission is enabled only for the implemented unlocked continuation");
            Check(room.ResultScore==room.Session.Result.score.ToString("0.#")+" / 100","Default result displays the actual saved score");
            Check(room.MissionPhase=="SAVED RESULT" && room.InstructionRole==(passed ? "MISSION COMPLETE":"MISSION ENDED"),"Saved outcome and task text have distinct mission labels");
            Check(EventSystem.current.currentSelectedGameObject?.GetComponent<Button>()?.interactable==true,"Controller focus skips unavailable next mission");
            CheckMissionHudBounds(room);
            Check(!RoomHasControl(room,"Submit") && !RoomHasControl(room,"History") && !RoomHasControl(room,"Review feedback"),
                "Result does not append a series of choices after practical work");
        }
        static IEnumerator CheckMainAudio()
        {
            var player=WorkshopSoundPlayer.Instance;
            Check(player!=null && player.Ready,"Main loads all fourteen permanent workshop sound clips");
            Check(!CircuiTrain.UI.Audio.UiSoundDirector.Instance.Muted && AudioListener.volume>0 && !AudioListener.pause,"Existing sound settings and listener allow audible Main output");
            WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            var samples=new float[1024]; float peak=0;
            for(float until=Time.realtimeSinceStartup+.65f;Time.realtimeSinceStartup<until;) {
                AudioListener.GetOutputData(samples,0);
                peak=Mathf.Max(peak,samples.Max(v=>Mathf.Abs(v)));
                yield return null;
            }
            Check(peak>.001f,"Main mixer produces nonzero audible engine output (peak "+peak.ToString("0.0000")+")");
        }
        static void CheckMissionHudBounds(MainWorkshopExperience room)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var text in room.GetComponentsInChildren<Text>().Where(t=>t.name=="Mission title" || t.name=="Mission phase" || t.name=="Notice" || t.name=="Saved score" || t.name=="Speaker")) {
                var viewport=text.GetComponentInParent<Canvas>().rootCanvas.pixelRect;
                var corners=new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
                Check(corners.All(p=>p.x>=viewport.xMin && p.x<=viewport.xMax && p.y>=viewport.yMin && p.y<=viewport.yMax) && text.preferredHeight<=text.rectTransform.rect.height+1,"Mission feedback text stays visible: "+text.name);
            }
        }
        static IEnumerator UseMainWorkbenchAssessment(MainWorkshopExperience room,bool verifyRejectedDrops)
        {
            var session=room.Session;
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            var action=ClickMainTarget(room,8,()=>HasMainAction(session,TrainingAction.InspectBoard),"Clicking the disconnected board records its inspection");
            while(action.MoveNext()) yield return null;
            for(int i=0;i<4;i++) {
                int item=i;
                action=ClickMainTarget(room,4+i,()=>session.SelectedJob==item,"Clicking job card "+(i+1)+" reads that job");
                while(action.MoveNext()) yield return null;
                action=ClickMainTarget(room,i,()=>HasMainAction(session,TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[item]),"Right-clicking the actual tool inspects it "+i,true);
                while(action.MoveNext()) yield return null;
                if(i==0 && verifyRejectedDrops) {
                    int placements=session.Snapshot.events.Count(e=>e.action==TrainingAction.Place);
                    action=DragMainTool(room,0,room.WorkbenchController.HomePosition(0),
                        ()=>session.Assignments().All(t=>t<0) && session.Snapshot.events.Count(e=>e.action==TrainingAction.Place)==placements,
                        "Releasing outside the job slots records no placement or assignment",true);
                    while(action.MoveNext()) yield return null;
                }
                action=i==3 ? DragMainToolWithGamepad(room,3,7) :
                    DragMainTool(room,i,room.WorkbenchController.TargetPosition(4+i),()=>session.Assignments()[item]==item,"Dragging and releasing the actual tool assigns job "+(i+1));
                while(action.MoveNext()) yield return null;
            }
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainWorkbenchAssignments.png"); yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainWorkbenchAssessment.png"); yield return null;
            if(verifyRejectedDrops) {
                RoomClick("Pause"); yield return null; Check(session.Paused,"Main room can pause the real assessment");
                RoomClick("Resume"); yield return null;
                int marks=session.Snapshot.events.Count(e=>e.action==TrainingAction.MarkUnknownState);
                action=DragMainPaper(room,10,room.WorkbenchController.HomePosition(0),
                    ()=>session.Snapshot.events.Count(e=>e.action==TrainingAction.MarkUnknownState)==marks,
                    "Dropping the STOP tag away from the unknown fixture records no safety action");
                while(action.MoveNext()) yield return null;
            }
            action=DragMainPaper(room,10,room.WorkbenchController.TargetPosition(11),
                ()=>HasMainAction(session,TrainingAction.MarkUnknownState,"unknown-fixture"),
                "Placing the STOP tag on the unknown fixture records the practical safety response");
            while(action.MoveNext()) yield return null;
            Check(!HasMainAction(session,TrainingAction.ReviewTray) && session.Stage==TrainingStage.Assessment,
                "Marking the unknown fixture neither reviews the tray nor hands in the work");
            Check(room.WorkbenchController.Cue.Contains("job sheet"),"Marked fixture directs the player to the physical job-sheet handover");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainPracticalSafety.png"); yield return null;
            action=DragMainPaper(room,9,room.WorkbenchController.TargetPosition(12),
                ()=>session.Stage==TrainingStage.Result,
                "Carrying the checked job sheet to Ohmar completes the assessment");
            while(action.MoveNext()) yield return null;
        }
        static void CheckMainWorkbenchControls(MainWorkshopExperience room)
        {
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled).ToArray();
            Check(buttons.Length<=1 && buttons.All(b=>b.name=="Pause"),"Main workbench uses world interactions with only the optional Pause button");
            Check(!RoomHasControl(room,"Choose a tool") && !buttons.Any(b=>b.name.StartsWith("Place in job",StringComparison.Ordinal)),"No tool-choice or placement menu replaces workbench manipulation");
            Check(!RoomHasControl(room,"Submit") && !RoomHasControl(room,"Back to workbench") && !buttons.Any(b=>HubToolsAssessment.SafetyOptions.Any(options=>options.Contains(b.name))),
                "M1 practical work contains no safety quiz or submit menu");
        }
        static IEnumerator ClickMainTarget(MainWorkshopExperience room,int target,Func<bool> recorded,string message,bool inspect=false)
        {
            var wait=WaitForRoom(()=>room.WorkbenchController.OwnsInput,3,"Main workbench did not accept world input before target "+target);
            while(wait.MoveNext()) yield return null;
            CheckMainWorkbenchControls(room);
            Vector3 point=room.WorkbenchController.TargetPosition(target);
            var input=RoomInputFor(.12f,()=>AimMouse(room,point)); while(input.MoveNext()) yield return null;
            input=RoomInputFor(.16f,()=> {
                var state=new MouseState {position=(Vector2)room.ViewCamera.WorldToScreenPoint(point)};
                InputSystem.QueueStateEvent(mouse,state.WithButton(inspect ? MouseButton.Right:MouseButton.Left));
            });
            while(input.MoveNext()) yield return null;
            input=RoomInputFor(.16f,()=>AimMouse(room,point)); while(input.MoveNext()) yield return null;
            wait=WaitForRoom(recorded,3,message+" did not register"); while(wait.MoveNext()) yield return null;
            Check(recorded(),message);
        }
        static IEnumerator DragMainTool(MainWorkshopExperience room,int tool,Vector3 destination,Func<bool> recorded,string message,bool returnDetour=false)
        {
            var wait=WaitForRoom(()=>room.WorkbenchController.OwnsInput,3,"Main workbench did not accept a tool grab");
            while(wait.MoveNext()) yield return null;
            CheckMainWorkbenchControls(room);
            var before=room.Session.Assignments();
            Vector3 start=room.WorkbenchController.TargetPosition(tool);
            var input=RoomInputFor(.15f,()=>AimMouse(room,start)); while(input.MoveNext()) yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainBeforeToolGrab.png"); yield return null;
            wait=WaitForRoom(()=>room.WorkbenchController.HeldTool==tool,3,"Mouse press did not grab actual tool "+tool,()=>AimMouse(room,start,true));
            while(wait.MoveNext()) yield return null;
            float began=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-began<.65f) {
                float fraction=(Time.realtimeSinceStartup-began)/.65f;
                Vector3 position=Vector3.Lerp(start,destination,fraction);
                if(returnDetour) position+=Vector3.back*(Mathf.Sin(fraction*Mathf.PI)*.10f);
                AimMouse(room,position,true); yield return null;
            }
            input=RoomInputFor(.15f,()=>AimMouse(room,destination,true)); while(input.MoveNext()) yield return null;
            Check(room.WorkbenchController.IsCarrying && before.SequenceEqual(room.Session.Assignments()),"Holding and moving tool "+tool+" does not record a placement before release");
            input=RoomInputFor(.2f,()=>AimMouse(room,destination)); while(input.MoveNext()) yield return null;
            wait=WaitForRoom(()=>!room.WorkbenchController.IsCarrying && recorded(),3,message+" did not register on release");
            while(wait.MoveNext()) yield return null;
            Check(recorded(),message);
        }
        static IEnumerator DragMainToolWithGamepad(MainWorkshopExperience room,int tool,int destinationTarget)
        {
            var bench=room.WorkbenchController;
            var wait=WaitForRoom(()=>bench.OwnsInput,3,"Main workbench did not accept controller input");
            while(wait.MoveNext()) yield return null;
            CheckMainWorkbenchControls(room);
            var input=RoomInputFor(.15f,Release); while(input.MoveNext()) yield return null;
            int steps=0;
            // Move at least once so the smoke verifies D-pad focus instead of relying on mouse hover.
            do {
                Press(GamepadButton.DpadRight); yield return null;
                Release(); yield return null;
                steps++;
            } while(bench.FocusedTarget!=tool && steps<13);
            Check(bench.FocusedTarget==tool,"D-pad selects the actual fourth tool within one workbench focus cycle");
            var before=room.Session.Assignments();
            wait=WaitForRoom(()=>bench.IsCarrying && bench.HeldTool==tool,3,"Right trigger did not grab the focused actual tool",
                ()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}));
            while(wait.MoveNext()) yield return null;
            Vector3 destination=bench.TargetPosition(destinationTarget);
            Func<bool> arrived=()=> {
                Vector3 delta=destination-bench.TargetPosition(tool);
                return new Vector2(delta.x,delta.z).magnitude<.035f;
            };
            wait=WaitForRoom(arrived,5,"Left stick did not carry the actual fourth tool to its job slot",()=> {
                Vector3 delta=destination-bench.TargetPosition(tool);
                InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1,leftStick=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*8,1)});
            });
            while(wait.MoveNext()) yield return null;
            InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}); yield return null;
            Check(bench.IsCarrying && before.SequenceEqual(room.Session.Assignments()),"Controller carrying creates no placement evidence before RT release");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainWorkbenchUse.png"); yield return null;
            input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
            wait=WaitForRoom(()=>!bench.IsCarrying && room.Session.Assignments()[destinationTarget-4]==tool,3,"Right trigger release did not place the fourth tool");
            while(wait.MoveNext()) yield return null;
            Check(room.Session.Assignments()[destinationTarget-4]==tool,"D-pad focus, RT grab, left-stick carry and RT release place the actual fourth tool");
        }
        static IEnumerator DragMainPaper(MainWorkshopExperience room,int target,Vector3 destination,Func<bool> recorded,string message)
        {
            var bench=room.WorkbenchController; var session=room.Session;
            var wait=WaitForRoom(()=>bench.OwnsInput,3,"Main workbench did not accept practical paperwork input");
            while(wait.MoveNext()) yield return null;
            CheckMainWorkbenchControls(room);
            var before=session.Stage;
            int beforeStep=before==TrainingStage.Refresher ? session.RefresherStep:session.RehearsalStep;
            int marks=session.Snapshot?.events.Count(e=>e.action==TrainingAction.MarkUnknownState) ?? 0;
            int reports=session.Snapshot?.events.Count(e=>e.action==TrainingAction.ReportUnknownState) ?? 0;
            Vector3 start=bench.TargetPosition(target);
            var input=RoomInputFor(.15f,()=> { Release(); AimMouse(room,start); }); while(input.MoveNext()) yield return null;
            wait=WaitForRoom(()=>bench.IsCarrying && bench.HeldTarget==target,3,"Mouse press did not grab physical paperwork "+target,()=>AimMouse(room,start,true));
            while(wait.MoveNext()) yield return null;
            if(target==9) {
                bool alreadyReviewed=before==TrainingStage.Refresher ? beforeStep==7 :
                    before==TrainingStage.WorkstationRehearsal && WorkshopRehearsal.Steps[beforeStep].Action==TrainingAction.ReportUnknownState;
                bool reviewed=before==TrainingStage.Assessment ? HasMainAction(session,TrainingAction.ReviewTray) :
                    before==TrainingStage.Refresher ? session.RefresherStep==beforeStep+(alreadyReviewed ? 0:1) : session.RehearsalStep==beforeStep+(alreadyReviewed ? 0:1);
                Check(reviewed,alreadyReviewed ? "The reviewed job sheet can be picked up again without advancing or repeating review" :
                    "Picking up the real job sheet records the tray review before carrying it to Ohmar");
            }
            float began=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-began<.65f) {
                AimMouse(room,Vector3.Lerp(start,destination,(Time.realtimeSinceStartup-began)/.65f),true); yield return null;
            }
            input=RoomInputFor(.15f,()=>AimMouse(room,destination,true)); while(input.MoveNext()) yield return null;
            Check(bench.IsCarrying && session.Stage==before,"Carrying paperwork does not complete the task before release");
            if(before==TrainingStage.Assessment)
                Check(session.Snapshot.events.Count(e=>e.action==TrainingAction.MarkUnknownState)==marks && session.Snapshot.events.Count(e=>e.action==TrainingAction.ReportUnknownState)==reports,
                    "Holding the tag or job sheet over its destination creates no release evidence");
            ScreenCapture.CaptureScreenshot(target==9 ? "Docs/Validation/MainJobHandIn.png":"Docs/Validation/MainStopTagUse.png"); yield return null;
            input=RoomInputFor(.2f,()=>AimMouse(room,destination)); while(input.MoveNext()) yield return null;
            wait=WaitForRoom(()=>!bench.IsCarrying && recorded(),3,message+" did not register on release");
            while(wait.MoveNext()) yield return null;
            Check(recorded(),message);
        }
        static IEnumerator UseMainWorkbenchRehearsal(MainWorkshopExperience room)
        {
            var session=room.Session;
            var wait=WaitForRoom(()=>room.WorkbenchController.OwnsInput,3,"Main rehearsal did not enable its world controls");
            while(wait.MoveNext()) yield return null;
            for(float until=Time.realtimeSinceStartup+1.2f;Time.realtimeSinceStartup<until;) yield return null;
            var action=ClickMainTarget(room,8,()=>session.RehearsalStep==1,"Rehearsal board inspection uses its 3D target"); while(action.MoveNext()) yield return null;
            action=ClickMainTarget(room,4,()=>session.RehearsalStep==2,"Rehearsal reads the actual first job card"); while(action.MoveNext()) yield return null;
            action=ClickMainTarget(room,0,()=>session.RehearsalStep==3,"Rehearsal inspects the actual screwdriver with right-click",true); while(action.MoveNext()) yield return null;
            action=DragMainTool(room,0,room.WorkbenchController.TargetPosition(4),()=>session.RehearsalStep==5,"Rehearsal grabs, carries and places the actual screwdriver"); while(action.MoveNext()) yield return null;
            action=DragMainTool(room,0,room.WorkbenchController.HomePosition(0),()=>session.RehearsalStep==6,"Dragging the assigned screwdriver home rehearses returning it"); while(action.MoveNext()) yield return null;
            action=DragMainTool(room,0,room.WorkbenchController.TargetPosition(4),()=>session.RehearsalStep==8,"Rehearsal repeats the physical placement after a return"); while(action.MoveNext()) yield return null;
            action=DragMainPaper(room,10,room.WorkbenchController.TargetPosition(11),()=>session.RehearsalStep==9,"Rehearsal marks the unknown fixture with its physical STOP tag"); while(action.MoveNext()) yield return null;
            action=DragMainPaper(room,9,room.WorkbenchController.HomePosition(1),()=>session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==10,"A missed rehearsal handover retains the review and leaves the sheet available"); while(action.MoveNext()) yield return null;
            action=DragMainPaper(room,9,room.WorkbenchController.TargetPosition(12),()=>session.Stage==TrainingStage.Ready,"Rehearsal finishes by handing the checked job sheet to Ohmar"); while(action.MoveNext()) yield return null;
        }
        static IEnumerator UseMainWorkbenchRefresher(MainWorkshopExperience room)
        {
            var session=room.Session;
            Check(session.Stage==TrainingStage.Refresher,"Requested practice opens the practical M1 refresher");
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            while(!session.RefresherSafetyReady) {
                int tool=session.RefresherTool;
                var action=DragMainTool(room,tool,room.WorkbenchController.TargetPosition(4+tool),()=>session.RefresherStep==2,"Refresher places the requested tool by dragging it to the matching job"); while(action.MoveNext()) yield return null;
                action=DragMainTool(room,tool,room.WorkbenchController.HomePosition(tool),()=>session.RefresherStep==3,"Refresher returns the assigned tool to its real bench position"); while(action.MoveNext()) yield return null;
                action=DragMainTool(room,tool,room.WorkbenchController.TargetPosition(4+tool),()=>session.RefresherSafetyReady || session.RefresherTool!=tool,"Refresher verifies a second placement through actual manipulation"); while(action.MoveNext()) yield return null;
            }
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainPracticalRefresher.png"); yield return null;
            var safety=DragMainPaper(room,10,room.WorkbenchController.TargetPosition(11),()=>session.RefresherStep==6,"Refresher verifies marking the unknown fixture with its STOP tag"); while(safety.MoveNext()) yield return null;
            safety=DragMainPaper(room,9,room.WorkbenchController.HomePosition(1),()=>session.Stage==TrainingStage.Refresher && session.RefresherStep==7,"A missed refresher handover grants no completion and leaves the sheet available"); while(safety.MoveNext()) yield return null;
            safety=DragMainPaper(room,9,room.WorkbenchController.TargetPosition(12),()=>session.Stage==TrainingStage.Ready,"Refresher finishes by reviewing and physically handing the job sheet to Ohmar"); while(safety.MoveNext()) yield return null;
        }
        static bool RoomHasControl(MainWorkshopExperience room,string label) => room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled && b.interactable && b.name==label);
        static IEnumerator WaitForRoom(Func<bool> condition,float seconds,string failure,Action input=null)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(!condition()) {
                if(Time.realtimeSinceStartup>=until) throw new InvalidOperationException(failure);
                input?.Invoke(); yield return null;
            }
        }
        static IEnumerator RoomInputFor(float seconds,Action input)
        {
            for(float until=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<until;) { input(); yield return null; }
        }
        static void AimMouse(MainWorkshopExperience room,Vector3 world,bool pressed=false,bool turn=false)
        {
            var state=new MouseState { position=(Vector2)room.ViewCamera.WorldToScreenPoint(world),scroll=turn ? new Vector2(0,120):Vector2.zero };
            InputSystem.QueueStateEvent(mouse,pressed ? state.WithButton(MouseButton.Left):state);
        }
        static void AimGamepad(MainWorkshopExperience room,float targetX,float targetY,bool pressed=false)
        {
            var p=room.PracticeController.State;
            InputSystem.QueueStateEvent(gamepad,new GamepadState {
                leftStick=new Vector2(Mathf.Clamp((targetX-p.X)/.075f,-1,1),Mathf.Clamp((targetY-p.Y)/.075f,-1,1)),
                rightTrigger=pressed ? 1:0
            });
        }
        static bool NearPracticeTarget(MainWorkshopExperience room,float x,float y=0)
        {
            var p=room.PracticeController.State; return Mathf.Abs(p.X-x)<.03f && Mathf.Abs(p.Y-y)<.03f;
        }
        static IEnumerator UseMainTool(MainWorkshopExperience room,int tool)
        {
            var session=room.Session; var practice=room.PracticeController;
            // Release after pickup and keep the pointer over the actual work surface, away from UI.
            var initialAim=practice.AimPosition;
            var input=RoomInputFor(.3f,()=> { Release(); AimMouse(room,initialAim); });
            while(input.MoveNext()) yield return null;
            input=RoomInputFor(.35f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}));
            while(input.MoveNext()) yield return null;
            input=RoomInputFor(.25f,Release); while(input.MoveNext()) yield return null;
            Check(!session.ToolPractice.Engaged && !session.ToolPractice.Completed && session.ToolPractice.Progress==0 && session.Lesson==tool && !RoomHasControl(room,"Next tool"),"Misaligned engage and release cannot complete tool practice "+tool);

            bool mouseControl=tool==0 || tool==2;
            input=WaitForRoom(()=>NearPracticeTarget(room,0),5,"Player could not align tool "+tool,()=> {
                if(mouseControl) AimMouse(room,practice.TargetPosition); else AimGamepad(room,0,0);
            });
            while(input.MoveNext()) yield return null;
            Release(); yield return null;
            Check(session.ToolPractice.Aligned && !session.ToolPractice.Completed,"Player input aligns the working end with the trainer target "+tool);
            if(tool==3) { ScreenCapture.CaptureScreenshot("Docs/Validation/MainWireBeforeStrip.png"); yield return null; }

            if(tool==0) {
                input=RoomInputFor(.4f,()=>AimMouse(room,practice.TargetPosition,true));
                while(input.MoveNext()) yield return null;
                Check(session.ToolPractice.Engaged && session.ToolPractice.Progress==0 && !session.ToolPractice.Completed,"Holding an aligned screwdriver does not substitute for player rotation");
                input=WaitForRoom(()=>session.ToolPractice.Progress>=.999f,6,"Mouse rotation did not turn the practice fastener",()=>AimMouse(room,practice.TargetPosition,true,true));
                while(input.MoveNext()) yield return null;
            } else if(tool==1) {
                input=WaitForRoom(()=>session.ToolPractice.Progress>=.999f,5,"First trainer probe contact did not register",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}));
                while(input.MoveNext()) yield return null;
                Check(!session.ToolPractice.Completed && session.ToolPractice.Phase==0,"Holding the first contact does not finish the two-probe lesson");
                input=WaitForRoom(()=>session.ToolPractice.Phase==1,3,"Releasing the first trainer contact did not advance the contact phase",Release);
                while(input.MoveNext()) yield return null;
                Check(!session.ToolPractice.Completed && !RoomHasControl(room,"Next tool"),"One trainer contact cannot complete meter practice");
                input=WaitForRoom(()=>NearPracticeTarget(room,.65f),5,"Controller could not position the second probe",()=>AimGamepad(room,.65f,0));
                while(input.MoveNext()) yield return null;
                Release(); yield return null;
                input=WaitForRoom(()=>session.ToolPractice.Progress>=.999f,5,"Second trainer probe contact did not register",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1}));
                while(input.MoveNext()) yield return null;
            } else {
                input=WaitForRoom(()=>session.ToolPractice.Grip>=.8f,5,"Player grip did not engage tool "+tool,()=> {
                    if(mouseControl) AimMouse(room,practice.TargetPosition,true); else InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1});
                });
                while(input.MoveNext()) yield return null;
                Check(!session.ToolPractice.Completed && session.ToolPractice.Progress==0,"Holding the tool alone does not replace moving the sample or pulling insulation "+tool);
                if(tool==2) {
                    input=WaitForRoom(()=>NearPracticeTarget(room,.65f),5,"Mouse did not carry the gripped sample into the guide",()=>AimMouse(room,practice.GuidePosition,true));
                    while(input.MoveNext()) yield return null;
                } else {
                    // A short mouse pull grants only that distance; a stationary pointer must stop pulling.
                    input=RoomInputFor(.3f,()=>AimMouse(room,practice.AimPosition,true));
                    while(input.MoveNext()) yield return null;
                    var shortPull=practice.AimPosition+Vector3.back*.016f;
                    input=RoomInputFor(.5f,()=>AimMouse(room,shortPull,true));
                    while(input.MoveNext()) yield return null;
                    float partialPull=session.ToolPractice.Progress;
                    Check(partialPull>0 && partialPull<.3f,"Short mouse displacement removes only the corresponding sleeve distance");
                    input=RoomInputFor(.7f,()=>AimMouse(room,shortPull,true));
                    while(input.MoveNext()) yield return null;
                    Check(Mathf.Abs(session.ToolPractice.Progress-partialPull)<.01f,"Stationary mouse cannot keep pulling the insulation");
                    AimMouse(room,shortPull); yield return null;
                    input=WaitForRoom(()=>session.ToolPractice.Progress>=.999f,6,"Controller pulling did not remove the marked practice sleeve",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1,leftStick=Vector2.down}));
                    while(input.MoveNext()) yield return null;
                }
            }
            Check(!session.ToolPractice.Completed && session.ToolPractice.Engaged && !RoomHasControl(room,"Next tool"),"Tool operation requires a deliberate release before completion "+tool);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainToolUse"+tool+".png"); yield return null;
            if(tool>=2) {
                var wire=room.GetComponentsInChildren<Transform>().Single(t=>t.name=="Disconnected insulated wire");
                Check(wire.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Remaining wire insulation") &&
                    wire.GetComponentsInChildren<Renderer>().Any(r=>r.name.StartsWith("Exposed copper strand",StringComparison.Ordinal)),"The workpiece retains connected insulation and copper during wire operation "+tool);
                if(tool==2) Check(Vector3.Distance(wire.position,practice.GuidePosition)<.02f,"Pliers visibly carry the prepared wire into its terminal clamp");
                else {
                    var removed=room.GetComponentsInChildren<Transform>().Single(t=>t.name=="Marked insulation sleeve");
                    Check(Vector3.Distance(removed.position,wire.position)>.14f,"Stripping visibly separates the insulation sleeve from the copper end");
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainWireAfterStrip.png"); yield return null;
                }
            }
            input=WaitForRoom(()=>session.ToolPractice.Completed,3,"Releasing the successfully operated tool did not complete practice "+tool,()=> {
                Release(); AimMouse(room,tool==2 ? practice.GuidePosition:practice.TargetPosition);
            });
            while(input.MoveNext()) yield return null;
            Check(!session.ToolPractice.Engaged && session.Stage==TrainingStage.Practice,"Actual "+(mouseControl ? "mouse":"controller")+" manipulation and release complete guided tool use "+tool);
            if(tool==2) {
                yield return null;
                Check(Vector3.Distance(room.ToolTargets[2].GetComponentInChildren<PracticeToolArticulation>().Tip.position,practice.GuidePosition)>.09f,
                    "Released pliers withdraw to reveal the positioned copper end");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainPliersPositioned.png"); yield return null;
            }
        }
        static IEnumerator RoomSafetySteps()
        {
            foreach(var step in ToolSafetyLearning.Steps) {
                string label;
                if(step.Action==TrainingAction.ReadRequirements) { RoomClick("Task card"); yield return null; }
                else if(step.Action==TrainingAction.EquipPpe || step.Action==TrainingAction.ReadyCheck) { RoomClick("PPE and kit"); yield return null; }
                else {
                    RoomClick("Inspect tools"); yield return null;
                    RoomClick("Choose an item"); yield return null;
                    if(int.TryParse(step.Target,out int item)) { RoomClick(ToolSafetyAssessment.Cases[item]); yield return null; }
                    if(step.Action==TrainingAction.TagTool || step.Action==TrainingAction.QuarantineTool || step.Action==TrainingAction.ReplaceTool || step.Action==TrainingAction.ReportRating || step.Action==TrainingAction.UseTool) {
                        RoomClick("Handle item"); yield return null;
                    }
                }
                switch(step.Action) {
                    case TrainingAction.ReadRequirements: label="Read requirements"; break;
                    case TrainingAction.RotateItem: label="Rotate"; break;
                    case TrainingAction.InspectCondition: label="Inspect condition"; break;
                    case TrainingAction.ClassifyTool:
                        RoomClick("Record condition"); yield return null;
                        label=ToolSafetyAssessment.ReasonNames[Array.IndexOf(ToolSafetyAssessment.Reasons,step.Value)]; break;
                    case TrainingAction.TagTool: label="Tag"; break;
                    case TrainingAction.QuarantineTool: label="Quarantine"; break;
                    case TrainingAction.ReplaceTool: label="Inspected replacement"; break;
                    case TrainingAction.ReportRating: label="Report unreadable rating"; break;
                    case TrainingAction.EquipPpe: label=step.Target=="eyes" ? "Equip eye protection":"Equip gloves"; break;
                    case TrainingAction.UseTool: label="Request use"; break;
                    default: label="Final ready check"; break;
                }
                RoomClick(label); yield return null;
                if(step.Action==TrainingAction.UseTool) { RoomClick("Confirm use"); yield return null; }
            }
        }
    }
}
