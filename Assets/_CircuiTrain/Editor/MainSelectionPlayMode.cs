using System;
using System.Collections;
using System.Linq;
using CircuiTrain.Training;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        static IEnumerator UseMainSelectionRehearsal(MainWorkshopExperience room)
        {
            var session=room.Session;
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            var action=ConfirmMainTarget(room,8,()=>session.RehearsalStep==1,"Confirmed board inspection begins M1 selection rehearsal");
            while(action.MoveNext()) yield return null;
            action=ConfirmMainTarget(room,4,()=>session.RehearsalStep==2,"Confirmed Job 1 becomes the selection destination");
            while(action.MoveNext()) yield return null;
            action=InspectMainSelection(room,0,()=>session.RehearsalStep==3); while(action.MoveNext()) yield return null;
            action=ConfirmMainTarget(room,0,()=>session.RehearsalStep==5,"One Confirm chooses and places the selected screwdriver");
            while(action.MoveNext()) yield return null;
            action=ConfirmMainTarget(room,0,()=>session.RehearsalStep==6,"Confirming the assigned tool returns it to the tray");
            while(action.MoveNext()) yield return null;
            action=ConfirmMainTarget(room,0,()=>session.RehearsalStep==8,"The corrected selection is confirmed without dragging");
            while(action.MoveNext()) yield return null;
            action=ConfirmMainTarget(room,11,()=>session.RehearsalStep==9,"Confirmed unverified item is left aside without dragging");
            while(action.MoveNext()) yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainSelectionRehearsal.png"); yield return null;
            action=ConfirmMainTarget(room,9,()=>session.Stage==TrainingStage.Ready,"One job-sheet confirmation reviews and hands in the rehearsal");
            while(action.MoveNext()) yield return null;
        }

        static IEnumerator UseMainSelectionAssessment(MainWorkshopExperience room,bool verifySelection)
        {
            var session=room.Session;
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            var action=ConfirmMainTarget(room,8,()=>HasMainAction(session,TrainingAction.InspectBoard),"Board confirmation records inspection");
            while(action.MoveNext()) yield return null;
            for(int i=0;i<4;i++) {
                int tool=i;
                Check(room.WorkbenchController.CurrentJob==i,"One short prompt presents the next tool purpose "+i);
                action=InspectMainSelection(room,i,()=>HasMainAction(session,TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[tool]));
                while(action.MoveNext()) yield return null;
                if(i==0 && verifySelection) {
                    Check(Vector3.Dot(room.ViewCamera.transform.forward,Vector3.down)>.98f,"Tool identification uses the overhead camera");
                    var leads=room.ToolTargets[1].GetComponent<MeterTestLeads>();
                    Check(leads.Complete && leads.NegativeWire.enabled && leads.PositiveWire.enabled,"Detector displays permanently attached black COM and red positive leads during selection");
                    for(int t=1;t<4;t++) Check(Mathf.Abs(room.WorkbenchController.HomePosition(t).x-room.WorkbenchController.HomePosition(t-1).x-.52f)<.02f,"Displayed tools are evenly spread, slot "+t);
                    Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.isActiveAndEnabled)==1,"Main has one active audio listener");
                    Check(!room.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Job sheet" || t.name=="Ohmar handover tray" || t.name.Contains("placement outline")),"Identification has no paper-card grid, handover stand or labelled placement outlines");
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainOverheadToolSelection.png"); yield return null;
                }
                if(i==0 && verifySelection) {
                    int evidence=session.Snapshot.events.Count;
                    Vector3 origin=room.ToolTargets[0].transform.position;
                    var input=RoomInputFor(.16f,()=>AimMouse(room,room.WorkbenchController.TargetPosition(0),true));
                    while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.2f,()=>AimMouse(room,room.WorkbenchController.TargetPosition(4),true));
                    while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.16f,()=>AimMouse(room,room.WorkbenchController.TargetPosition(4)));
                    while(input.MoveNext()) yield return null;
                    Check(!room.WorkbenchController.IsCarrying && Vector3.Distance(origin,room.ToolTargets[0].transform.position)<.001f &&
                        session.Snapshot.events.Count==evidence && session.Assignments().All(t=>t<0),
                        "Holding and dragging a selected tool moves nothing and records no assessment choice");
                }
                action=ConfirmMainTarget(room,i,()=>session.Assignments()[tool]==tool,"Explicit confirmation assigns Job "+(i+1),i==3);
                while(action.MoveNext()) yield return null;
                Check(Vector3.Distance(room.WorkbenchController.HomePosition(i),room.WorkbenchController.TargetPosition(i))<.002f,"Confirmed tool remains in its display position "+i);
                if(i==0 && verifySelection) {
                    var clear=RoomInputFor(.15f,()=>Press(GamepadButton.East)); while(clear.MoveNext()) yield return null;
                    clear=RoomInputFor(.15f,Release); while(clear.MoveNext()) yield return null;
                    Check(session.Assignments()[0]<0 && room.WorkbenchController.CurrentJob==0,"B clears the last choice for correction without dragging");
                    action=ConfirmMainTarget(room,0,()=>session.Assignments()[0]==0,"The corrected choice is confirmed in the fixed tool row"); while(action.MoveNext()) yield return null;
                }
            }
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainSelectionAssignments.png"); yield return null;
            if(verifySelection) {
                RoomClick("Pause"); yield return null;
                Check(session.Paused,"Selection assessment can pause");
                RoomClick("Resume"); yield return null;
            }
            action=SelectMainTarget(room,11); while(action.MoveNext()) yield return null;
            Check(room.WorkbenchController.Cue.Contains("box") && room.WorkbenchController.Cue.Contains("safety check") && room.WorkbenchController.Cue.Contains("disconnected") && room.WorkbenchController.Cue.Contains("Ohmar"),"Unknown box explains the missing check, disconnected state and report to Ohmar");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainUnknownBoxFeedback.png"); yield return null;
            action=ConfirmMainTarget(room,11,()=>HasMainAction(session,session.UnknownStateAction,"unknown-fixture"),"Confirming the unverified item records the decision to leave it aside");
            while(action.MoveNext()) yield return null;
            Check(!HasMainAction(session,TrainingAction.ReviewTray) && session.Stage==TrainingStage.Assessment,
                "Leaving the unverified item aside neither submits nor reviews the choice tray");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainSelectionSafety.png"); yield return null;
            action=ConfirmMainTarget(room,9,()=>session.Stage==TrainingStage.Result,"Confirmed job sheet hands in the chosen tools");
            while(action.MoveNext()) yield return null;
        }

        static IEnumerator UseMainSelectionRefresher(MainWorkshopExperience room)
        {
            var session=room.Session;
            Check(session.Stage==TrainingStage.Refresher,"Requested practice opens M1 selection refresher");
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            while(!session.RefresherSafetyReady) {
                int tool=session.RefresherTool;
                var action=ConfirmMainTarget(room,tool,()=>session.RefresherStep==2,"Refresher confirms the requested tool");
                while(action.MoveNext()) yield return null;
                action=ConfirmMainTarget(room,tool,()=>session.RefresherStep==3,"Refresher returns the assigned choice");
                while(action.MoveNext()) yield return null;
                action=ConfirmMainTarget(room,tool,()=>session.RefresherSafetyReady || session.RefresherTool!=tool,"Refresher confirms the tool again");
                while(action.MoveNext()) yield return null;
            }
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainSelectionRefresher.png"); yield return null;
            var handIn=ConfirmMainTarget(room,11,()=>session.RefresherStep==6,"Refresher leaves the unverified item aside");
            while(handIn.MoveNext()) yield return null;
            handIn=ConfirmMainTarget(room,9,()=>session.Stage==TrainingStage.Ready,"Confirmed review and hand-in finish retry preparation");
            while(handIn.MoveNext()) yield return null;
        }

        static void CheckMainSelectionControls(MainWorkshopExperience room)
        {
            CheckRoomBounds(room);
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled).ToArray();
            Check(buttons.Length<=2 && buttons.Count(b=>b.name=="Confirm")==1 && buttons.All(b=>b.name=="Confirm" || b.name=="Pause"),
                "M1 selection has one Confirm action and optional Pause");
        }

        static IEnumerator SelectMainTarget(MainWorkshopExperience room,int target,bool controller=false,int focusRetries=0)
        {
            if(room.Session.Paused && room.Session.Stage==TrainingStage.Assessment) {
                RoomClick("Resume"); yield return null;
            }
            var bench=room.WorkbenchController;
            var wait=WaitForRoom(()=>bench.OwnsInput,3,"Selection workbench did not accept input");
            while(wait.MoveNext()) yield return null;
            CheckMainSelectionControls(room);
            if(target<4) {
                wait=WaitForRoom(()=>Vector3.Dot(room.ViewCamera.transform.forward,Vector3.down)>.999f,3,"Overhead view did not settle before tool input");
                while(wait.MoveNext()) yield return null;
            }
            int observations=room.Session.Snapshot?.events.Count ?? 0;
            var point=bench.TargetPosition(target);
            var input=RoomInputFor(.15f,()=> { Release(); AimMouse(room,point); });
            while(input.MoveNext()) yield return null;
            int soundBefore=WorkshopSoundPlayer.Instance.PlaybackCount;
            if(target<4) {
                for(int step=0;bench.SelectedTarget!=target && step<5;step++) {
                    input=RoomInputFor(.1f,()=> {
                        if(controller) InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.right});
                        else InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState(Key.RightArrow));
                    }); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.1f,()=> { Release(); InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState()); }); while(input.MoveNext()) yield return null;
                }
            }
            if(WorkshopSoundPlayer.Instance.PlaybackCount>soundBefore) Check(WorkshopSoundPlayer.Instance.LastClip!=null,"Selection feedback plays an assigned SFX clip");
            if(room.Session.Paused && room.Session.Stage==TrainingStage.Assessment) {
                if(focusRetries>=2) throw new InvalidOperationException("Repeated external focus interruptions prevented Main selection.");
                System.IO.File.AppendAllText(Report,"RECOVERY: normal Resume after external focus pause; repeating the unconfirmed selection.\n");
                RoomClick("Resume"); yield return null;
                var retry=SelectMainTarget(room,target,controller,focusRetries+1); while(retry.MoveNext()) yield return null;
                yield break;
            }
            Check(bench.SelectedTarget==target && bench.CanConfirm && !bench.IsCarrying,"World selection highlights target "+target+" before confirmation");
            Check((room.Session.Snapshot?.events.Count ?? 0)==observations,"Selecting target "+target+" alone records no scored action");
            var outline=room.GetComponentsInChildren<LineRenderer>().Single(l=>l.name=="Selected world choice");
            if(target<4 || target==8 || target==10 || target==11) Check(outline.enabled && outline.startWidth>=.007f,"Current selection has a visible gold outline");
            if(target<4) {
                var corners=new Vector3[outline.positionCount]; outline.GetPositions(corners);
                var projected=corners.Select(room.ViewCamera.WorldToViewportPoint).ToArray();
                var center=room.ViewCamera.WorldToViewportPoint(bench.TargetPosition(target));
                Check(center.x>=projected.Min(p=>p.x) && center.x<=projected.Max(p=>p.x) && center.y>=projected.Min(p=>p.y) && center.y<=projected.Max(p=>p.y),
                    "Gold outline encloses the actual selected tool, including off-center overhead choices "+target);
            }
            if(target==10 || target==11) {
                var points=new Vector3[outline.positionCount]; outline.GetPositions(points);
                Check(points.Select(room.ViewCamera.WorldToViewportPoint).All(p=>p.x>0 && p.x<1 && p.y>0 && p.y<1 && p.z>0),
                    "The unverified item selection outline remains entirely inside the closer view");
            }
        }

        static IEnumerator ConfirmMainTarget(MainWorkshopExperience room,int target,Func<bool> recorded,string message,bool controller=false)
        {
            var select=SelectMainTarget(room,target,controller); while(select.MoveNext()) yield return null;
            int sounds=WorkshopSoundPlayer.Instance.PlaybackCount;
            // The mouse can travel to the HUD without replacing the chosen world target.
            var move=RoomInputFor(.15f,()=>InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(Screen.width*.5f,Screen.height*.08f)}));
            while(move.MoveNext()) yield return null;
            Check(room.WorkbenchController.SelectedTarget==target,"World choice remains selected while moving to Confirm");
            if(controller) {
                var press=RoomInputFor(.15f,()=>Press(GamepadButton.South)); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.15f,Release); while(press.MoveNext()) yield return null;
            } else if(target==0 && room.Session.Stage==TrainingStage.Assessment) {
                var press=RoomInputFor(.15f,()=>InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState(Key.Enter))); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.15f,()=>InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState())); while(press.MoveNext()) yield return null;
            } else { RoomClick("Confirm"); yield return null; }
            var wait=WaitForRoom(recorded,3,message+" did not register"); while(wait.MoveNext()) yield return null;
            Check(recorded(),message);
            Check(WorkshopSoundPlayer.Instance.PlaybackCount>sounds && WorkshopSoundPlayer.Instance.LastClip!=null,"Confirmed world action plays its mechanical SFX");
        }

        static IEnumerator InspectMainSelection(MainWorkshopExperience room,int tool,Func<bool> recorded)
        {
            var select=SelectMainTarget(room,tool); while(select.MoveNext()) yield return null;
            Vector3 point=room.WorkbenchController.TargetPosition(tool);
            bool mouseInspect=tool==0 && room.Session.Stage==TrainingStage.Assessment;
            var input=RoomInputFor(.15f,()=> {
                if(mouseInspect) InputSystem.QueueStateEvent(mouse,new MouseState {position=(Vector2)room.ViewCamera.WorldToScreenPoint(point)}.WithButton(MouseButton.Right));
                else Press(GamepadButton.North);
            });
            while(input.MoveNext()) yield return null;
            input=RoomInputFor(.15f,()=> { Release(); AimMouse(room,point); }); while(input.MoveNext()) yield return null;
            var wait=WaitForRoom(recorded,3,"Tool inspection did not register: "+tool); while(wait.MoveNext()) yield return null;
            Check(recorded(),"Actual tool inspection is separate from its confirmed assignment "+tool);
        }
    }
}
