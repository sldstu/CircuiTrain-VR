using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CircuiTrain.Training;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        // This drives Main's InputActions through real-frame device events. Repository actions
        // are deliberately not invoked directly: the visible controls must perform the work.
        static void ReleaseControlled()
        {
            Release();
            InputSystem.QueueStateEvent(mouse,new MouseState {position=mouse.position.ReadValue()});
            InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState());
        }
        static void ControlledInput(MainWorkshopExperience room,float x,float y,bool useMouse,bool grip=false,bool confirm=false)
        {
            if(useMouse) {
                var state=new MouseState {position=(Vector2)room.PracticeController.WorkScreenPoint(room.PracticeController.OperationPoint(x,y))};
                if(grip) state=state.WithButton(MouseButton.Right);
                if(confirm) state=state.WithButton(MouseButton.Left);
                InputSystem.QueueStateEvent(mouse,state);
                Release();
            } else {
                var p=room.PracticeController.State;
                var state=new GamepadState {leftStick=new Vector2(Mathf.Clamp((x-p.X)/.075f,-1,1),Mathf.Clamp((y-p.Y)/.075f,-1,1)),rightTrigger=grip ? 1:0};
                if(confirm) state=state.WithButton(GamepadButton.South);
                InputSystem.QueueStateEvent(gamepad,state);
            }
        }
        static IEnumerator MoveControlled(MainWorkshopExperience room,float x,float y,bool useMouse,bool grip=false)
        {
            var move=WaitForRoom(()=>NearPracticeTarget(room,x,y),6,"Manual pointer did not reach "+x+","+y,
                ()=>ControlledInput(room,x,y,useMouse,grip));
            while(move.MoveNext()) yield return null;
            move=RoomInputFor(.15f,()=>ControlledInput(room,x,y,useMouse,grip)); while(move.MoveNext()) yield return null;
        }
        static IEnumerator ConfirmControlled(MainWorkshopExperience room,bool useMouse,bool grip=false)
        {
            float x=room.PracticeController.State.X,y=room.PracticeController.State.Y;
            var press=RoomInputFor(.12f,()=> {
                if(useMouse) ControlledInput(room,x,y,true,grip,true);
                else InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=grip ? 1:0}.WithButton(GamepadButton.South));
            }); while(press.MoveNext()) yield return null;
            press=RoomInputFor(.15f,()=> {
                if(useMouse) ControlledInput(room,x,y,true,grip);
                else InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=grip ? 1:0});
            }); while(press.MoveNext()) yield return null;
        }
        static IEnumerator CancelControlled(MainWorkshopExperience room)
        {
            var press=RoomInputFor(.12f,()=>Press(GamepadButton.East)); while(press.MoveNext()) yield return null;
            press=RoomInputFor(.15f,ReleaseControlled); while(press.MoveNext()) yield return null;
            Check(!room.PracticeController.State.Selected && !room.PracticeController.State.Completed,"Back cancels the selected tool without granting use credit");
        }
        static IEnumerator UseControlledLessons(MainWorkshopExperience room)
        {
            var session=room.Session;
            for(int tool=0;tool<4;tool++) {
                var teaching=ObserveToolLesson(room,tool); while(teaching.MoveNext()) yield return null;
                var wait=WaitForRoom(()=>session.Stage==TrainingStage.Practice && session.Lesson==tool,3,"Demonstration did not hand control to the player "+tool);
                while(wait.MoveNext()) yield return null;
                Check(!session.ToolPractice.Selected && !session.ToolPractice.Completed,"Demonstration grants no player operation credit "+tool);
                Check(!room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled),"Tutorial avoids repeated dialogue/action buttons "+tool);
                wait=RoomInputFor(.45f,ReleaseControlled); while(wait.MoveNext()) yield return null;
                CheckToolRack(room,-1);
                CheckContextualSafetyProps(room); CheckPermanentMeterLeads(room);
                if(tool==0) {
                    CheckSmallTerminalHardware(room);
                    var wrong=ClickLampTarget(room,3); while(wrong.MoveNext()) yield return null;
                    Check(!session.ToolPractice.Selected && session.Lesson==0,"A wrong tutorial tool cannot grant progress");
                }
                var select=ClickLampTarget(room,tool,tool==1 || tool==3,tool==3); while(select.MoveNext()) yield return null;
                wait=RoomInputFor(.2f,ReleaseControlled); while(wait.MoveNext()) yield return null;
                Check(session.ToolPractice.Selected && session.ToolPractice.Controlled && !session.ToolPractice.Completed,"Confirm selects a manually controlled tool without doing its work "+tool);
                CheckToolRack(room,tool);
                float idleProgress=session.ToolPractice.Progress;
                wait=RoomInputFor(.25f,ReleaseControlled); while(wait.MoveNext()) yield return null;
                Check(session.ToolPractice.Progress==idleProgress && !session.ToolPractice.Completed,"An idle selected tool performs no automatic operation "+tool);
                if(tool!=1) {
                    CheckVisibleWorkTarget(room,room.PracticeController.AimPosition,"Newly selected tool aim "+tool);
                    CheckVisibleWorkTarget(room,room.PracticeController.VisualToolTip(tool),"Newly selected working end "+tool);
                }
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainControlledSelectedTool"+tool+".png"); yield return null;
                if(tool==1) CheckControlledMeterView(room);
                var use=UseControlledOperation(room,tool,tool==0 || tool==2,false,true);
                while(use.MoveNext()) yield return null;
                Check(session.ToolPractice.Completed && session.Lesson==tool,"Player manipulation completes the demonstrated operation "+tool);
                if(tool==2) CheckSeatedCopperHook(room,"Disconnected insulated wire","Destination clamp screw","Wire destination terminal clamp");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainControlledTool"+tool+".png"); yield return null;
                wait=WaitForRoom(()=>session.Lesson==tool+1,3,"Completed manual lesson did not advance automatically "+tool); while(wait.MoveNext()) yield return null;
            }
            Check(session.Stage==(session.IsLocationOne ? TrainingStage.SymbolTeaching:TrainingStage.Ready),"Four controlled tool lessons finish preparation without a duplicate identification rehearsal");
        }
        static IEnumerator ObserveToolLesson(MainWorkshopExperience room,int tool)
        {
            var session=room.Session; var p=room.PracticeController;
            Check(session.Stage==TrainingStage.Teaching && session.Lesson==tool,"Each tool begins with its introduction before demonstrating "+tool);
            var stageClock=typeof(MainWorkshopExperience).GetField("stageElapsed",BindingFlags.Instance|BindingFlags.NonPublic);
            Check(stageClock!=null,"Tool introduction timing uses the actual visible teaching stage "+tool);
            float introductionAt=Time.unscaledTime-(float)stageClock.GetValue(room);
            var wait=RoomInputFor(1,ReleaseControlled); while(wait.MoveNext()) yield return null;
            var line=room.GetComponentsInChildren<Text>().Single(t=>t.name=="Dialogue line");
            var controls=room.GetComponentsInChildren<Text>().Single(t=>t.name=="Action feedback");
            Check(room.InstructionRole.Contains(MainToolPractice.LessonNames[tool].ToUpperInvariant()) && line.text==MainToolPractice.Explanation[tool],
                "Introduction visibly names the tool and explains its purpose "+tool);
            Check(p.ToolWorldVisible(tool) && Enumerable.Range(0,4).Where(i=>i!=tool).All(i=>!p.ToolWorldVisible(i)),
                "Introduction displays the actual named 3D tool with other full-size tools stowed "+tool);
            var bounds=p.IntroducedToolBounds;
            for(int corner=0;corner<8;corner++) {
                var point=room.ViewCamera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,
                    new Vector3((corner&1)==0 ? -1:1,(corner&2)==0 ? -1:1,(corner&4)==0 ? -1:1)));
                Check(point.z>0 && point.x>.07f && point.x<.84f && point.y>.23f && point.y<.88f,
                    "Entire introduced tool fits between the mission header, rack and cue "+tool+" corner "+corner);
            }
            Check(!room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled),"Introductions add no dialogue choices or Next buttons "+tool);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainToolIntroduction"+tool+".png"); yield return null;
            wait=WaitForRoom(()=>session.Stage==TrainingStage.Demonstration,7,"Tool introduction did not reach its demonstration "+tool);
            while(wait.MoveNext()) yield return null;
            // The product caps a frame's teaching clock at .15 s. Include time visible before
            // this observer started, including the read and capture, with one capped-frame tolerance.
            Check(Time.unscaledTime-introductionAt>=MainToolPractice.IntroductionSeconds-.15f,
                "Purpose remains readable for five seconds before the demo "+tool);
            float started=Time.unscaledTime;
            bool sawMovement=false,sawConfirm=false,sawHold=false,sawRelease=false,sawTurn=false,sawBothClips=false;
            int captured=-1;
            while(session.Stage==TrainingStage.Demonstration) {
                if(Time.unscaledTime-started>45) throw new InvalidOperationException("Tool demonstration stalled "+tool);
                if(!string.IsNullOrEmpty(controls.text)) {
                    sawMovement|=controls.text.Contains("MOVE"); sawConfirm|=controls.text.Contains("CONFIRM");
                    sawHold|=controls.text.Contains("GRIP") && p.State.Grip>.8f;
                    sawRelease|=controls.text.Contains("RELEASE") && p.State.Completed;
                    sawTurn|=controls.text.Contains("TURN") && p.State.ClockwiseSteps>0;
                    sawBothClips|=p.State.BlackAttached && p.State.RedAttached;
                }
                if(p.DemoStep!=captured && p.State.Selected && (p.State.Locked || p.State.Grip>.8f || p.State.BlackAttached)) {
                    captured=p.DemoStep;
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainToolDemonstration"+tool+".png");
                }
                ReleaseControlled(); yield return null;
            }
            Check(Time.unscaledTime-started>=12 && sawMovement && sawConfirm,"Demonstration shows movement and confirmation at a readable pace "+tool);
            if(tool==0) Check(sawTurn && p.DemoComplete,"Screw demonstration visibly pairs ordered rotation controls with actual tightening");
            if(tool==1) Check(sawBothClips && p.DemoComplete,"Meter demonstration independently attaches both clips before the check");
            if(tool>=2) Check(sawHold && sawRelease && p.DemoComplete,"Jaw-tool demonstration shows held grip, separate lock and deliberate release "+tool);
            Check(!session.ToolPractice.Selected && !session.ToolPractice.Completed,"Only the player can earn practice completion after watching "+tool);
        }
        static IEnumerator TurnDriver(MainWorkshopExperience room,bool keyboard)
        {
            Vector2[] directions={Vector2.left,Vector2.up,Vector2.right,Vector2.down};
            Key[] keys={Key.LeftArrow,Key.UpArrow,Key.RightArrow,Key.DownArrow};
            // Initial left seeds the stick direction; eight ordered quarter turns make two turns.
            for(int quarter=0;quarter<=8;quarter++) {
                int index=quarter%4;
                var press=RoomInputFor(.11f,()=> {
                    if(keyboard) InputSystem.QueueStateEvent(selectionKeyboard,new KeyboardState(keys[index]));
                    else InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=directions[index]});
                }); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.12f,ReleaseControlled); while(press.MoveNext()) yield return null;
            }
        }
        static IEnumerator ChooseMeterControl(MainWorkshopExperience room,int choice,bool mouseChoice=false)
        {
            var p=room.PracticeController;
            var press=RoomInputFor(.15f,ReleaseControlled); while(press.MoveNext()) yield return null;
            if(mouseChoice) {
                var position=p.MeterChoicePosition(choice);
                press=RoomInputFor(.14f,()=>AimMouse(room,position)); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.12f,()=>AimMouse(room,position,true)); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.15f,()=>AimMouse(room,position)); while(press.MoveNext()) yield return null;
            } else {
                for(int guard=0;p.MeterFocusedChoice!=choice && guard<5;guard++) {
                    press=RoomInputFor(.11f,()=>Press(GamepadButton.DpadRight)); while(press.MoveNext()) yield return null;
                    press=RoomInputFor(.12f,ReleaseControlled); while(press.MoveNext()) yield return null;
                }
                Check(p.MeterFocusedChoice==choice,"D-pad highlights meter control "+choice);
                press=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(press.MoveNext()) yield return null;
                press=RoomInputFor(.15f,ReleaseControlled); while(press.MoveNext()) yield return null;
            }
        }
        static IEnumerator UseControlledOperation(MainWorkshopExperience room,int tool,bool useMouse,bool lamp,bool verifyMistakes=false,bool pauseOnce=false)
        {
            var p=room.PracticeController;
            int beforeStep=lamp ? room.Session.LampState.Step:0;
            var input=RoomInputFor(.2f,()=> { ReleaseControlled(); AimMouse(room,p.AimPosition); }); while(input.MoveNext()) yield return null;
            if(tool==0) {
                if(verifyMistakes) {
                    input=ConfirmControlled(room,false); while(input.MoveNext()) yield return null;
                    Check(!p.State.Locked && !p.State.Completed,"Clicking away from a screw cannot lock or tighten it");
                    input=CancelControlled(room); while(input.MoveNext()) yield return null;
                    input=ClickLampTarget(room,0); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                }
                int screws=lamp ? 1:2;
                for(int screw=0;screw<screws;screw++) {
                    input=MoveControlled(room,screw==0 ? 0:.65f,0,useMouse); while(input.MoveNext()) yield return null;
                    input=ConfirmControlled(room,useMouse); while(input.MoveNext()) yield return null;
                    Check(p.State.Locked && p.State.Progress==0,"Confirm locks the screwdriver into screw "+screw+" without tightening it");
                    input=WaitForRoom(()=>room.OperationCamera.IsSettled,3,"Locked screw camera did not settle",ReleaseControlled); while(input.MoveNext()) yield return null;
                    Check(room.OperationCamera.DetailView && room.OperationCamera.VerticalSpan<.30f,"Locked screw has a close macro view of its head and washer");
                    Check(p.Guidance.Visible && p.Guidance.TargetPart=="Bevelled slotted screw head" && p.Guidance.Movement=="Clockwise",
                        "The actual screw head glows blue with a clockwise movement arrow");
                    CheckVisibleWorkTarget(room,p.TargetPosition,"Locked screw");
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainOperationScrew"+(lamp ? "Lamp"+beforeStep:"Tutorial"+screw)+".png"); yield return null;
                    input=RoomInputFor(.25f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                    Check(p.State.Progress==0,"Holding a button cannot substitute for clockwise screw rotation");
                    if(verifyMistakes && screw==0) {
                        input=RoomInputFor(.11f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.left})); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.12f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.11f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.down})); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.12f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        Check(p.State.Progress==0,"Counterclockwise motion cannot earn tightening credit");
                        input=RoomInputFor(.2f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.down})); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.12f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        Check(p.State.Progress==0,"Repeating the same stick quadrant cannot turn the screw");
                    }
                    input=TurnDriver(room,useMouse && screw==0); while(input.MoveNext()) yield return null;
                    if((!lamp || room.Session.LampState.Step==beforeStep) && p.State?.Tool==0 && !p.State.Selected && !p.State.Completed) {
                        System.IO.File.AppendAllText(Report,"RECOVERY: driver selection was cancelled; reselecting and repeating unfinished turns.\n");
                        input=ClickLampTarget(room,0); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        input=MoveControlled(room,screw==0 ? 0:.65f,0,useMouse); while(input.MoveNext()) yield return null;
                        input=ConfirmControlled(room,useMouse); while(input.MoveNext()) yield return null;
                        input=TurnDriver(room,useMouse && screw==0); while(input.MoveNext()) yield return null;
                    }
                    if(!lamp && screw==0) Check(p.State.Selected && p.State.Phase==1 && !p.State.Completed && !p.State.Locked,
                        "The screwdriver remains selected and reusable for the second screw");
                }
            } else if(tool==1) {
                if(verifyMistakes) {
                    input=ChooseMeterControl(room,0); while(input.MoveNext()) yield return null;
                    Check(!p.State.Completed && !p.State.BlackAttached && !p.State.RedAttached,"Activating the meter without both clips cannot finish the check");
                }
                input=ChooseMeterControl(room,1); while(input.MoveNext()) yield return null;
                input=MoveControlled(room,0,0,false); while(input.MoveNext()) yield return null;
                input=ConfirmControlled(room,false); while(input.MoveNext()) yield return null;
                Check(p.State.BlackAttached && !p.State.RedAttached && !p.State.Completed,"Attaching black leaves red and explicit meter activation outstanding");
                if(verifyMistakes) {
                    input=ChooseMeterControl(room,3); while(input.MoveNext()) yield return null;
                    Check(!p.State.Selected && !p.State.BlackAttached && !p.State.RedAttached && !p.State.Completed,"Meter Exit removes working clips and grants no check credit");
                    Check(!p.ControlledMeterVisible && !HardwareTransform(room,"Black COM working clip").gameObject.activeInHierarchy &&
                        !HardwareTransform(room,"Red positive working clip").gameObject.activeInHierarchy,"Exiting removes both visible working clips from the actual Main view");
                    CheckPermanentMeterLeads(room);
                    input=ClickLampTarget(room,1,true); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                    input=ChooseMeterControl(room,1); while(input.MoveNext()) yield return null;
                    input=MoveControlled(room,0,0,false); while(input.MoveNext()) yield return null;
                    input=ConfirmControlled(room,false); while(input.MoveNext()) yield return null;
                }
                input=ChooseMeterControl(room,2,verifyMistakes); while(input.MoveNext()) yield return null;
                if(verifyMistakes) {
                    input=MoveControlled(room,0,0,false); while(input.MoveNext()) yield return null;
                    input=ConfirmControlled(room,false); while(input.MoveNext()) yield return null;
                    Check(p.State.BlackAttached && !p.State.RedAttached && !p.State.Completed,"Putting red on the black contact cannot substitute for its own connection");
                }
                input=MoveControlled(room,.65f,0,true); while(input.MoveNext()) yield return null;
                input=ConfirmControlled(room,true); while(input.MoveNext()) yield return null;
                Check(p.State.BlackAttached && p.State.RedAttached && !p.State.Completed,"Both independently attached clips wait for explicit meter activation");
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainControlledMeterClips"+(lamp ? "Lamp":"Tutorial")+".png"); yield return null;
                input=ChooseMeterControl(room,0); while(input.MoveNext()) yield return null;
            } else {
                input=MoveControlled(room,0,0,useMouse); while(input.MoveNext()) yield return null;
                if(verifyMistakes || pauseOnce) {
                    input=RoomInputFor(.16f,()=>ControlledInput(room,0,0,useMouse,true)); while(input.MoveNext()) yield return null;
                    Check(p.State.Grip>=.8f && p.State.Engaged && !p.State.Completed,"A held grip closes the jaws without completing tool "+tool);
                    if(pauseOnce) {
                        Press(GamepadButton.Start); yield return null; ReleaseControlled(); yield return null;
                        Check(room.Session.Paused && !p.State.Engaged && !p.State.Selected && !p.State.Completed,"Pause cancels a held tool without granting release credit");
                        input=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        Check(!room.Session.Paused,"A resumes the actual Main lamp task");
                        input=ClickLampTarget(room,tool,true); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                    } else {
                        input=MoveControlled(room,tool==2 ? .65f:0,tool==3 ? .45f:0,useMouse,true); while(input.MoveNext()) yield return null;
                        input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        Check(!p.State.Completed && !p.State.PlacedLocked && p.State.Grip==0,"Releasing before a separate lock cannot complete positioning or stripping "+tool);
                        if(tool==2) {
                            input=MoveControlled(room,0,0,useMouse); while(input.MoveNext()) yield return null;
                            input=RoomInputFor(.15f,()=>ControlledInput(room,0,0,useMouse,true)); while(input.MoveNext()) yield return null;
                            p.SendMessage("OnApplicationFocus",false);
                            Check(!p.State.Selected && p.State.Grip==0 && !p.State.Completed,"A Main focus-loss callback safely cancels the held wire without completion");
                            p.SendMessage("OnApplicationFocus",true);
                            input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                            input=ClickLampTarget(room,tool,true); while(input.MoveNext()) yield return null;
                            input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                        }
                    }
                    input=MoveControlled(room,0,0,useMouse); while(input.MoveNext()) yield return null;
                }
                input=RoomInputFor(.16f,()=>ControlledInput(room,0,0,useMouse,true)); while(input.MoveNext()) yield return null;
                Check(p.State.Grip>=.8f && !p.State.Completed,"Grip must remain held during the player's movement "+tool);
                input=WaitForRoom(()=>room.OperationCamera.IsSettled,3,"Held wire camera did not settle",()=>ControlledInput(room,0,0,useMouse,true)); while(input.MoveNext()) yield return null;
                Check(tool==3 ? p.StrippingFocus.Active && p.StrippingFocus.BackgroundBlurred && !room.OperationCamera.DetailView
                    : room.OperationCamera.DetailView && room.OperationCamera.VerticalSpan<.45f,
                    "Held wire uses a readable work view; stripping is magnified over a blurred room without zooming its camera "+tool);
                Check(p.Guidance.Visible && p.Guidance.Movement=="Pull","The held wire has blue part guidance and a movement arrow "+tool);
                float pulse=p.Guidance.Pulse;
                input=RoomInputFor(.25f,()=>ControlledInput(room,0,0,useMouse,true)); while(input.MoveNext()) yield return null;
                Check(Mathf.Abs(p.Guidance.Pulse-pulse)>.005f,"Blue guidance gently pulses while input remains usable "+tool);
                if(tool==3) {
                    var work=p.OperationPoint(.08f,.2f);
                    Check(Vector3.Distance(p.StrippingFocus.ScreenToWorkPoint(p.WorkScreenPoint(work)),work)<.001f,
                        "Magnified pointer coordinates map back to the actual stripping work plane");
                    ScreenCapture.CaptureScreenshot("Docs/Validation/MainBlueStripPull"+(lamp ? "Lamp"+beforeStep:"Tutorial")+".png"); yield return null;
                }
                Vector3 fixedFocus=room.OperationCamera.FocusPoint;
                Vector3 fixedCamera=room.ViewCamera.transform.position;
                input=MoveControlled(room,tool==2 ? .65f:0,tool==3 ? .45f:0,useMouse,true); while(input.MoveNext()) yield return null;
                Check(Vector3.Distance(fixedFocus,room.OperationCamera.FocusPoint)<.001f,"Moving a held wire does not chase or pan the operation camera "+tool);
                if(tool==3) Check(Vector3.Distance(fixedCamera,room.ViewCamera.transform.position)<.003f,"Pulling insulation keeps the room camera stable");
                CheckVisibleWorkTarget(room,tool==2 ? p.GuidePosition:p.OperationPoint(0,0),"Wire destination "+tool);
                Check(p.State.Engaged && !p.State.Completed && !p.State.PlacedLocked,"Moving a held tool still requires the separate lock action "+tool);
                input=ConfirmControlled(room,useMouse,true); while(input.MoveNext()) yield return null;
                Check(p.State.PlacedLocked && p.State.Grip>=.8f && !p.State.Completed,"Confirm locks the operated workpiece while the grip remains held "+tool);
                if(tool==3) {
                    var sleeve=room.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Marked insulation sleeve");
                    var bound=sleeve.sharedMesh.bounds;
                    for(int corner=0;corner<8;corner++) {
                        var point=bound.center+Vector3.Scale(bound.extents,new Vector3((corner&1)==0 ? -1:1,(corner&2)==0 ? -1:1,(corner&4)==0 ? -1:1));
                        CheckVisibleWorkTarget(room,sleeve.transform.TransformPoint(point),"Complete removed sleeve corner "+corner);
                    }
                    Check(!p.Guidance.ArrowRenderer.enabled,"Locking the stripped sleeve clears its movement arrow");
                }
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainControlledLockedTool"+tool+(lamp ? "Lamp"+beforeStep:"Tutorial")+".png"); yield return null;
                input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
            }
            input=WaitForRoom(()=>lamp ? room.Session.LampState.Step==beforeStep+1:p.State.Completed,3,"Manual operation failed to complete tool "+tool,ReleaseControlled);
            while(input.MoveNext()) yield return null;
        }
        static IEnumerator BuildMainLamp(MainWorkshopExperience room,bool verifyInterruption)
        {
            var session=room.Session;
            for(int step=0;step<7;step++) {
                CheckLampControls(room);
                Check(session.LampState.Step==step && !session.LampState.Practice.Selected,"Lamp operation waits for manual tool selection "+step);
                int tool=LampAssemblyAssessment.Tools[step];
                var input=ClickLampTarget(room,tool,step==3); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
                Check(session.LampState.Practice.Selected && session.LampState.Practice.Controlled && session.LampState.Step==step,"Selecting a lamp tool creates no operation credit "+step);
                CheckToolRack(room,tool);
                input=UseControlledOperation(room,tool,step%2==1,true,false,step==0 && verifyInterruption); while(input.MoveNext()) yield return null;
                Check(session.LampState.Step==step+1 && !session.LampState.Lit,"Manual operation completes one lamp stage while battery output stays off "+step);
                CheckPermanentMeterLeads(room); CheckLampWireClearance(room); CheckContextualSafetyProps(room);
                if(step==2 || step==5) {
                    int wire=step==2 ? 0:1;
                    CheckSeatedCopperHook(room,"Prepared wire end "+wire,"Lamp terminal screw "+wire,"Lamp terminal clamp "+wire);
                }
                input=RoomInputFor(.15f,ReleaseControlled); while(input.MoveNext()) yield return null;
            }
        }
        static void CheckToolRack(MainWorkshopExperience room,int selected)
        {
            var practice=room.PracticeController;
            Check(practice.ToolRailVisible,"A compact side rack presents tool selection during practical work");
            for(int i=0;i<4;i++) {
                Check(practice.ToolRailHasImage(i),"Side rack contains the supplied tool thumbnail "+i);
                Check(practice.ToolWorldVisible(i)==(i==selected),"Only the actively operated tool appears in the 3D work view "+i);
                var slot=practice.ToolRailSlotPosition(i);
                Check(slot.x>Screen.width*.83f && slot.x<Screen.width && slot.y>Screen.height*.22f && slot.y<Screen.height*.95f,
                    "Tool rack slot stays beside the work and clear of the instruction "+i);
            }
        }
        static void CheckVisibleWorkTarget(MainWorkshopExperience room,Vector3 target,string label)
        {
            var screen=room.PracticeController.WorkScreenPoint(target);
            var point=new Vector3(screen.x/Screen.width,screen.y/Screen.height,screen.z);
            Check(point.z>0 && point.x>.07f && point.x<.84f && point.y>.25f && point.y<.88f,
                label+" remains visible above the cue and clear of the side tool rack (viewport "+point.ToString("F3")+")");
        }
        static void CheckControlledMeterView(MainWorkshopExperience room)
        {
            var p=room.PracticeController;
            Check(p.ControlledMeterVisible,"Selecting the meter opens its visible working controls");
            var body=room.ToolTargets[1].GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh!=null &&
                UnityEditor.AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith("Assets/_CircuiTrain/Prefabs/Tools/",StringComparison.Ordinal));
            var projected=body.SelectMany(m=>m.sharedMesh.vertices.Select(v=>room.ViewCamera.WorldToViewportPoint(m.transform.TransformPoint(v)))).ToArray();
            System.IO.File.AppendAllText(Report,"Meter projection: meshes="+body.Count()+" x="+projected.Min(v=>v.x)+".."+projected.Max(v=>v.x)+" y="+projected.Min(v=>v.y)+".."+projected.Max(v=>v.y)+"\n");
            Check(projected.Length>0 && projected.All(v=>v.z>0) && projected.Min(v=>v.x)>.01f && projected.Max(v=>v.x)<.47f &&
                projected.Max(v=>v.y)-projected.Min(v=>v.y)>.32f && projected.Max(v=>v.y)-projected.Min(v=>v.y)<.62f,
                "The supplied meter is enlarged on the left while leaving the workpiece visible");
            for(int choice=0;choice<4;choice++) {
                var position=room.ViewCamera.WorldToViewportPoint(p.MeterChoicePosition(choice));
                Check(position.x>0 && position.x<.5f && position.y>0 && position.y<1 && position.z>0,"Meter control is visible in the left view: "+choice);
            }
            var cables=room.GetComponentsInChildren<LineRenderer>().Where(l=>l.name=="Manual black clip cable" || l.name=="Manual red clip cable").ToArray();
            Check(cables.Length==2 && cables.All(l=>l.enabled && l.startWidth>=.006f && l.endWidth>=.006f),"Both working clip cables have visible physical thickness");
        }
    }
}
