using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        int lastTurn=-1, demoTurn, cancelFrame=-1;
        bool gripArmed, meterNavigation=true, pointerAimPending;
        public bool ToolCancelConsumesEscape => Controlling || cancelFrame==Time.frameCount;
        public int MeterFocusedChoice => meterFocusedChoice;

        void Update()
        {
            if(!InLesson || inputSuspended || session.Paused || session.SavePending) return;
            if(session.Stage==TrainingStage.Demonstration) {
                if(Time.unscaledTime>=nextDemo && !DemoComplete) { nextDemo=Time.unscaledTime+.12f; Demonstrate(); }
                return;
            }
            if(!Controlling) { UpdateLampSelection(); inputArmed=false; gripArmed=false; lastTurn=-1; return; }
            if(cancel.WasPressedThisFrame()) { CancelControlledTool(); return; }
            var p=State;
            if(!p.Controlled) { Send(ToolPracticeAction.BeginControl); p=State; }
            bool pressed=engage.IsPressed();
            if(!inputArmed) {
                if(p.Tool>=2 && grip.WasReleasedThisFrame() && p.Grip>.8f) Send(ToolPracticeAction.GripRelease);
                if(!pressed) inputArmed=true;
                return;
            }
            if(!grip.IsPressed()) gripArmed=true;
            var cursor=pointer.ReadValue<Vector2>();
            bool overUi=(EventSystem.current?.IsPointerOverGameObject() ?? false) || RailContains(cursor);
            bool pointerMoved=(cursor-lastPointer).sqrMagnitude>1;
            if(pointerMoved && !overUi && PointerCanAim(cursor)) { pointerActive=true; pointerAimPending=true; }
            if(!PointerCanAim(cursor) || overUi) pointerAimPending=false;
            lastPointer=cursor;
            var movement=aim.ReadValue<Vector2>();
            if(movement.sqrMagnitude>.01f) { pointerActive=false; pointerAimPending=false; }
            if(p.Tool==1) { UpdateControlledMeterInput(cursor,movement,overUi,pointerMoved); return; }
            if(p.Tool==0 && p.Locked) {
                pointerAimPending=false;
                var rotation=turn.ReadValue<Vector2>();
                int quadrant=rotation.sqrMagnitude<.25f ? -1 : Mathf.Abs(rotation.x)>Mathf.Abs(rotation.y) ? rotation.x<0 ? 0:2:rotation.y>0 ? 1:3;
                if(quadrant<0) lastTurn=-1;
                else if(quadrant!=lastTurn) { Send((ToolPracticeAction)((int)ToolPracticeAction.RotateLeft+quadrant)); lastTurn=quadrant; }
                return;
            }
            if(!overUi && (Time.unscaledTime>=nextInput || engage.WasPressedThisFrame() || grip.WasPressedThisFrame())) {
                nextInput=Time.unscaledTime+.045f;
                // A camera blend must not move a held wire underneath a stationary cursor.
                if(pointerActive) { if(PointerCanAim(cursor) && (pointerAimPending || engage.WasPressedThisFrame() || grip.WasPressedThisFrame())) { AimAtPointer(cursor); pointerAimPending=false; } }
                else MoveAim(movement);
            }
            if(p.Tool>=2 && grip.WasPressedThisFrame() && gripArmed && !overUi) {
                Send(ToolPracticeAction.GripHold); gripArmed=false;
            }
            if(p.Tool>=2 && grip.WasReleasedThisFrame() && State.Grip>.8f) Send(ToolPracticeAction.GripRelease);
            if(engage.WasPressedThisFrame() && !overUi && State?.Completed!=true) {
                Send(ToolPracticeAction.LockTarget); inputArmed=false; lastTurn=-1;
            }
        }
        void MoveAim(Vector2 movement)
        {
            if(Mathf.Abs(movement.x)>.08f) Send(ToolPracticeAction.AimX,movement.x*.06f);
            if(Mathf.Abs(movement.y)>.08f) Send(ToolPracticeAction.AimY,movement.y*.06f);
        }
        void CancelControlledTool()
        {
            cancelFrame=Time.frameCount; Send(ToolPracticeAction.CancelSelection);
            ResetControlledMeter(); ArrangeLampTools(); inputArmed=false; gripArmed=false; lastTurn=-1;
            pointerAimPending=false;
            UiSoundDirector.PlayGlobal(UiSoundKit.Cue.Press); PresentationChanged?.Invoke();
        }
        void UpdateControlledMeterInput(Vector2 cursor,Vector2 movement,bool overUi,bool pointerMoved)
        {
            bool next=Keyboard.current?.rightArrowKey.wasPressedThisFrame==true || Keyboard.current?.upArrowKey.wasPressedThisFrame==true ||
                Gamepad.current?.dpad.right.wasPressedThisFrame==true || Gamepad.current?.dpad.up.wasPressedThisFrame==true;
            bool previous=Keyboard.current?.leftArrowKey.wasPressedThisFrame==true || Keyboard.current?.downArrowKey.wasPressedThisFrame==true ||
                Gamepad.current?.dpad.left.wasPressedThisFrame==true || Gamepad.current?.dpad.down.wasPressedThisFrame==true;
            if(next || previous) {
                meterFocusedChoice=(meterFocusedChoice+(next ? 1:3))%4; meterNavigation=true;
                pointerActive=false; UiSoundDirector.PlayGlobal(UiSoundKit.Cue.Toggle); PresentationChanged?.Invoke();
            }
            int choice=-1;
            bool foreground=!overUi && MeterSelectionAtPointer(cursor,out choice);
            if(foreground && pointerActive) meterFocusedChoice=choice;
            bool confirm=engage.WasPressedThisFrame() && !overUi;
            if(confirm && (foreground || !pointerActive && meterNavigation)) {
                ConfirmMeterChoice(); inputArmed=false; return;
            }
            if(State.MeterChoice==0) {
                if(confirm) { ConfirmMeterChoice(); inputArmed=false; }
                return;
            }
            if(!foreground && !overUi && (Time.unscaledTime>=nextInput || confirm)) {
                nextInput=Time.unscaledTime+.045f;
                if(pointerActive) { if(PointerCanAim(cursor) && (pointerAimPending || confirm)) { AimAtPointer(cursor); pointerAimPending=false; meterNavigation=false; } }
                else if(movement.sqrMagnitude>.01f) { MoveAim(movement); meterNavigation=false; }
            }
            if(confirm && !meterNavigation && !foreground) { Send(ToolPracticeAction.AttachClip); inputArmed=false; }
        }
        void ConfirmMeterChoice()
        {
            if(meterFocusedChoice==3) { CancelControlledTool(); return; }
            Send(meterFocusedChoice==0 ? ToolPracticeAction.ChooseMeter:meterFocusedChoice==1 ? ToolPracticeAction.ChooseBlackClip:ToolPracticeAction.ChooseRedClip);
            if(meterFocusedChoice==0) Send(ToolPracticeAction.ActivateMeter);
            meterNavigation=false;
        }
        void AimAtPointer(Vector2 cursor)
        {
            var point=PointerPoint(cursor)-OperationOrigin;
            float x=Mathf.Clamp(point.x/AimWidth,-1,1),y=Mathf.Clamp(point.z/.24f,-1,1);
            for(int i=0;i<22 && Mathf.Abs(State.X-x)>.001f;i++) if(!Send(ToolPracticeAction.AimX,Mathf.Clamp(x-State.X,-.1f,.1f))) break;
            for(int i=0;i<22 && Mathf.Abs(State.Y-y)>.001f;i++) if(!Send(ToolPracticeAction.AimY,Mathf.Clamp(y-State.Y,-.1f,.1f))) break;
        }
        bool PointerCanAim(Vector2 cursor)
        {
            var point=view.ScreenToViewportPoint(cursor);
            return point.x>=.04f && point.x<=.86f && point.y>=.22f && point.y<=.98f;
        }
        void BeginToolMovement(Vector2 cursor)
        {
            lastPointer=cursor; pointerActive=false; pointerAimPending=false;
            inputArmed=false; gripArmed=false; lastTurn=-1;
        }
        void Demonstrate()
        {
            var p=demonstration;
            if(Time.unscaledTime<demoPause) return;
            if(p.Tool==0 && p.Locked) {
                p.Apply((ToolPracticeAction)((int)ToolPracticeAction.RotateLeft+demoTurn%4)); demoTurn++; return;
            }
            if(p.Tool==1) {
                if(p.MeterChoice==0 && !p.BlackAttached) { p.Apply(ToolPracticeAction.ChooseBlackClip); return; }
                if(p.BlackAttached && !p.RedAttached && p.MeterChoice!=2) { p.Apply(ToolPracticeAction.ChooseRedClip); return; }
                if(p.BlackAttached && p.RedAttached) { p.Apply(ToolPracticeAction.ChooseMeter); p.Apply(ToolPracticeAction.ActivateMeter); return; }
            }
            float targetX=p.Tool==2 && p.Grip>.8f ? .65f:p.TargetX;
            float targetY=p.Tool==3 && p.Grip>.8f ? .40f:0;
            float dx=targetX-p.X,dy=targetY-p.Y;
            if(Mathf.Abs(dx)>.025f) p.Apply(ToolPracticeAction.AimX,Mathf.Clamp(dx,-.1f,.1f));
            else if(Mathf.Abs(dy)>.025f) p.Apply(ToolPracticeAction.AimY,Mathf.Clamp(dy,-.1f,.1f));
            else if(p.Tool==1) p.Apply(ToolPracticeAction.AttachClip);
            else if(p.Tool>=2 && p.Grip<.8f) p.Apply(ToolPracticeAction.GripHold);
            else if(p.Tool>=2 && p.PlacedLocked) p.Apply(ToolPracticeAction.GripRelease);
            else { p.Apply(ToolPracticeAction.LockTarget); if(p.Tool==0) demoTurn=0; }
            PresentationChanged?.Invoke();
        }
        static string ControlledInstruction(ToolUsePractice p)
        {
            if(p.Tool==0) return p.Locked ? "Turn clockwise: ← ↑ → ↓. Repeat.":p.Phase==1 ? "Move to the next screw. Confirm to lock.":"Move onto the screw. Confirm to lock.";
            if(p.Tool==1) return p.BlackAttached && p.RedAttached ? "Select the meter to check the contacts.":p.MeterChoice==0 ? "Choose a clip, then attach it to its contact.":"Move the clip onto its contact. Confirm to attach.";
            if(p.Grip<.8f) return "Move onto the wire. Hold grip to close the jaws.";
            if(p.PlacedLocked) return "Locked. Release grip.";
            return p.Tool==2 ? "Keep holding. Move to the terminal, then confirm to lock.":"Keep holding. Pull the sleeve forward, then confirm.";
        }
        static string ControlledHint(ToolUsePractice p)
        {
            if(p.Tool==1) return "Choose: arrows / D-pad · Confirm: click / A · Cancel: Esc / B";
            if(p.Tool==0 && p.Locked) return "Turn: arrows / rotate stick clockwise · Cancel: Esc / B";
            return p.Tool>=2 ? "Move: mouse / stick · Grip: hold right click / RT · Lock: click / A · Cancel: Esc / B":"Move: mouse / stick · Lock: click / A · Cancel: Esc / B";
        }
        public void ArrangePracticeTools() { if(State?.Selected!=true) ArrangeLampTools(); }
    }
}
