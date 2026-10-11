using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        int lastTurn=-1, cancelFrame=-1;
        bool gripArmed, meterNavigation=true, pointerAimPending;
        public bool ToolCancelConsumesEscape => Controlling || cancelFrame==Time.frameCount;
        public int MeterFocusedChoice => meterFocusedChoice;

        void Update()
        {
            if(CinematicInputBlocked || !InLesson || inputSuspended || session.Paused || session.SavePending) return;
            if(session.Stage==TrainingStage.Teaching) return;
            if(session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.BridgeDemonstration) {
                UpdateDemonstration();
                return;
            }
            if(!Controlling) { if(!UpdateShortSelection()) UpdateLampSelection(); inputArmed=false; gripArmed=false; lastTurn=-1; return; }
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
            bool controllerConfirm=engage.WasPressedThisFrame() && engage.activeControl!=null && !(engage.activeControl.device is Mouse);
            bool controllerGrip=grip.IsPressed() && grip.activeControl!=null && !(grip.activeControl.device is Mouse);
            if(movement.sqrMagnitude>.01f || controllerConfirm || controllerGrip) {
                pointerActive=false; pointerAimPending=false;
                // Mouse hover must not block keyboard/stick movement or controller grip/lock.
                overUi=false;
            }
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
            WorkshopSoundPlayer.Play(WorkshopCue.Cancel); PresentationChanged?.Invoke();
        }
        void UpdateControlledMeterInput(Vector2 cursor,Vector2 movement,bool overUi,bool pointerMoved)
        {
            bool next=Keyboard.current?.rightArrowKey.wasPressedThisFrame==true || Keyboard.current?.upArrowKey.wasPressedThisFrame==true ||
                Gamepad.current?.dpad.right.wasPressedThisFrame==true || Gamepad.current?.dpad.up.wasPressedThisFrame==true;
            bool previous=Keyboard.current?.leftArrowKey.wasPressedThisFrame==true || Keyboard.current?.downArrowKey.wasPressedThisFrame==true ||
                Gamepad.current?.dpad.left.wasPressedThisFrame==true || Gamepad.current?.dpad.down.wasPressedThisFrame==true;
            if(next || previous) {
                meterFocusedChoice=(meterFocusedChoice+(next ? 1:3))%4; meterNavigation=true;
                pointerActive=false; WorkshopSoundPlayer.Play(WorkshopCue.Select); PresentationChanged?.Invoke();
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
            float x=Mathf.Clamp(point.x/AimWidth*(IsolationMeterActive ? -1:1),-1,1),y=Mathf.Clamp((point.z-(BridgeVisible && !IsolationMeterActive ? x*.43f:0))/.24f,-1,1);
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
            if(p.Tool==1) return p.MeterChoice==0 ? "Choose: arrows / D-pad · Confirm: click / Enter / ✕ · Cancel: Esc / ○":
                "Choose: arrows / D-pad · Move clip: mouse / WASD / stick · Attach: click / Enter / ✕ · Cancel: Esc / ○";
            if(p.Tool==0 && p.Locked) return "Turn: arrows / rotate stick clockwise · Cancel: Esc / ○";
            return p.Tool>=2 ? p.PlacedLocked ? "Release: let go of right click / R2 · Cancel: Esc / ○":
                p.Grip>.8f ? "Keep holding right click / R2 · Move: mouse / WASD / stick · Lock: click / Enter / ✕ · Cancel: Esc / ○":
                "Move: mouse / WASD / stick · Grip: hold right click / R2 · Cancel: Esc / ○":
                "Move: mouse / WASD / stick · Lock: click / Enter / ✕ · Cancel: Esc / ○";
        }
        public void ArrangePracticeTools() { if(State?.Selected!=true) ArrangeLampTools(); }
    }
}
