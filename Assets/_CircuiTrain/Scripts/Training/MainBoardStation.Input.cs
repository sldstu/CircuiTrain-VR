using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CircuiTrain.Training
{
    public sealed partial class MainBoardStation
    {
        enum Gesture { None, Strip, Hook, Turn, Unhook, Mount }
        /// <summary>Degrees the pliers circle to close a hook, and the screwdriver turns (three full turns, like a real screw) to tighten or loosen.</summary>
        public const float HookDegrees=240, TurnDegrees=1080;
        /// <summary>A strip drag this fraction of the screen height long pulls the full 4 cm.</summary>
        public const float StripScreenFraction=.30f;
        /// <summary>Dragging the pliers this fraction of the screen height away pulls a loose hook off its screw.</summary>
        public const float UnhookScreenFraction=.10f;
        InputActionMap controls;
        InputAction pointer, press, back, wheel, dialNext, dialPrevious, rotate, pullUp, pullDown, commit;
        readonly InputAction[] toolKeys=new InputAction[4];
        Gesture gesture;
        BoardPoint gesturePoint;
        /// <summary>The wire end being hooked: the point itself on the lamp board, the carried tail on an outlet.</summary>
        BoardPoint gestureEnd;
        float gestureValue, lastAngle, wrongWay, shownWrap;
        Vector2 gestureStart;
        int lastQuadrant=-1;
        bool nextProbeRed, pressArmed, wrongWarned;
        string lastStepKey="";
        public int SymbolHovered { get; private set; } = -1;
        /// <summary>The terminal being looked at closely (clicked with no tool in hand).</summary>
        public BoardPoint? Inspecting { get; private set; }
        /// <summary>
        /// In a job, with a probe on, BACK steps out to the whole wall and keeps the meter and its probes,
        /// so the other probe can go on a part across the room. The introduction moves the camera there
        /// itself, so in it BACK still puts the meter down.
        /// </summary>
        bool BackKeepsProbes => !Guided && SelectedTool==(int)BoardTool.Meter && (BlackProbe!=null || RedProbe!=null) && Zone!=BoardZone.Overview;
        string MeterBack => BackKeepsProbes ? "step back, the probes stay on":"put down";
        /// <summary>The controls line under the dialogue; on a touchscreen it speaks of taps and the on-screen Back.</summary>
        public string ControlsHint => Touchscreen.current!=null && !padMode
            ? PointerHint.Replace("Right click","Back").Replace("Click","Tap").Replace("click","tap") : PointerHint;
        string PointerHint => padMode && SymbolPicking ? "Stick: move between parts · ✕: choose"
            : padMode && Interactive ? PadHint
            : !Interactive ? SymbolPicking ? "Point at the part · Click to choose":""
            : gesture==Gesture.Strip ? "Pull to strip · Release to cut"
            : gesture==Gesture.Hook ? "Keep circling the screw until the ring is full"
            : gesture==Gesture.Turn ? "Keep circling · clockwise tightens, counter-clockwise loosens"
            : gesture==Gesture.Unhook ? "Keep pulling away from the screw"
            : HeldBreaker>0 ? "Holding the "+HeldBreaker+" A breaker · Click an empty slot to snap it in · Right click: put it back"
            : SelectedTool==(int)BoardTool.Meter && HasClamp && MeterMode==MeterMode.Amps ? "Click a wire to close the clamp round it · Dial: click the meter, Q / E or wheel · Right click: "+MeterBack
            : SelectedTool==(int)BoardTool.Meter ? "Click terminals to place probes · Dial: click the meter, Q / E or wheel · Right click: "+MeterBack
            : SelectedTool==(int)BoardTool.Stripper ? "Drag a wire end to strip it · Right click: put down"
            : SelectedTool==(int)BoardTool.Pliers && OnHouse ? (Carried!=null ? "Circle the screw the wire goes on · Right click: let go":"Click a wire end to pick it up · Drag a loose hook away to take it off · Right click: put down")
            : SelectedTool==(int)BoardTool.Pliers ? "Circle a screw to hook the wire · Drag a loose hook away to take it off · Right click: put down"
            : SelectedTool==(int)BoardTool.Screwdriver ? "Circle a screw: clockwise tightens, counter-clockwise loosens · Right click: put down"
            : Inspecting!=null ? "Tools: 1–4 · Right click: step back"
            : Zone==BoardZone.Plan ? "The job's wiring plan · Right click: step back"
            : Zone==BoardZone.Overview ? "Tools: 1–4 · Click a device to work on it · Click the breaker or switch to flip it"
            : "Tools: 1–4 · Click a terminal to look closely · Right click: step back";

        void BuildControls()
        {
            controls=new InputActionMap("WiringBoard");
            // Any pointer: the mouse on a computer, a finger on the phone.
            pointer=controls.AddAction("Pointer",InputActionType.PassThrough,"<Pointer>/position"); pointer.expectedControlType="Vector2";
            press=controls.AddAction("Press",InputActionType.Button,"<Pointer>/press");
            back=controls.AddAction("Back",InputActionType.Button,"<Mouse>/rightButton");
            wheel=controls.AddAction("Dial",InputActionType.PassThrough,"<Mouse>/scroll/y"); wheel.expectedControlType="Axis";
            dialNext=controls.AddAction("DialNext",InputActionType.Button,"<Keyboard>/e");
            dialPrevious=controls.AddAction("DialPrevious",InputActionType.Button,"<Keyboard>/q");
            rotate=controls.AddAction("Rotate",InputActionType.Value); rotate.expectedControlType="Vector2";
            rotate.AddCompositeBinding("2DVector").With("Left","<Keyboard>/leftArrow").With("Up","<Keyboard>/upArrow").With("Right","<Keyboard>/rightArrow").With("Down","<Keyboard>/downArrow");
            pullUp=controls.AddAction("PullMore",InputActionType.Button,"<Keyboard>/w");
            pullDown=controls.AddAction("PullLess",InputActionType.Button,"<Keyboard>/s");
            commit=controls.AddAction("Commit",InputActionType.Button,"<Keyboard>/space");
            for(int i=0;i<4;i++) toolKeys[i]=controls.AddAction("Tool"+(i+1),InputActionType.Button,"<Keyboard>/"+(i+1));
            BuildPadControls();
        }

        void HandleInput()
        {
            DetectPad();
            if(padMode) { HandlePad(); return; }
            var cursor=pointer.ReadValue<Vector2>();
            int rail=practice.RailToolAtScreen(cursor);
            practice.BoardRailHovered=rail;
            bool overUi=rail>=0 || (EventSystem.current?.IsPointerOverGameObject() ?? false);
            if(!pressArmed) { if(!press.IsPressed()) pressArmed=true; return; }
            for(int k=0;k<4;k++) if(toolKeys[k].WasPressedThisFrame()) { SelectTool(SelectedTool==k ? -1:k); return; }
            if(press.WasPressedThisFrame() && rail>=0) { SelectTool(SelectedTool==rail ? -1:rail); return; }
            if(SelectedTool==(int)BoardTool.Meter) {
                float scroll=wheel.ReadValue<float>();
                if(dialNext.WasPressedThisFrame() || scroll>.1f) SetMeterMode(NextDial(1));
                else if(dialPrevious.WasPressedThisFrame() || scroll<-.1f) SetMeterMode(NextDial(-1));
            }
            if(back.WasPressedThisFrame() || ConsumeTouchBack()) {
                if(gesture!=Gesture.None) CancelGesture();
                else if(Carried!=null) { Carried=null; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(HeldBreaker>0) PutBreakerBack();
                else if(Inspecting!=null) { Inspecting=null; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(BackKeepsProbes) { Zone=BoardZone.Overview; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(SelectedTool>=0) SelectTool(-1);
                else if(Zone!=BoardZone.Overview) { Zone=BoardZone.Overview; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                return;
            }
            if(gesture!=Gesture.None) {
                if(keyboardGesture) UpdateKeyboardGesture();
                else {
                    UpdateGesture(cursor);
                    if(gesture!=Gesture.None && !press.IsPressed()) FinishGesture();
                }
                ShowHover();
                return;
            }
            HoveredPoint=overUi ? null:PointAt(cursor);
            ShowHover();
            if(HoveredPoint!=null && SelectedTool>=0 && StartKeyboardGesture(HoveredPoint.Value)) return;
            if(!press.WasPressedThisFrame() || overUi) return;
            if(OnFactory && FactoryClick(cursor)) return;
            if(OnPower && PowerClick(cursor)) return;
            if(Hit(cursor,Fixture.BreakerTarget,48)) { ToggleBreaker(); return; }
            if(!OnHouse && Hit(cursor,Board.SwitchTarget,36)) { ToggleSwitch(); return; }
            if(OnHouse && SelectedTool==(int)BoardTool.Screwdriver && Zone!=BoardZone.Overview) {
                // The outlet's own screw first; a fitted outlet is taken out from anywhere on its plate.
                char outlet=MountScrewAt(cursor);
                if(outlet=='\0' && HoveredPoint==null) outlet=HouseDeviceAt(cursor);
                if(outlet!='\0') { BeginMount(outlet,cursor); return; }
            }
            if(SelectedTool==(int)BoardTool.Meter && (Hit(cursor,Meter.transform,0) || OverMeterInset(cursor))) { SetMeterMode(NextDial(1)); return; }
            int tool=ToolAt(cursor);
            if(tool>=0) { SelectTool(SelectedTool==tool ? -1:tool); return; }
            if(Zone==BoardZone.Overview || HoveredPoint==null) {
                var zone=ZoneAt(cursor);
                if(zone!=BoardZone.Overview && zone!=Zone) { Zone=zone; WorkshopSoundPlayer.Play(WorkshopCue.Select); return; }
            }
            if(HoveredPoint!=null) Begin(HoveredPoint.Value,cursor);
        }

        void Begin(BoardPoint point,Vector2 cursor)
        {
            if(BasicsRefuses(point)) return;
            if(OnHouse) { BeginHouse(point,cursor); return; }
            var board=state.Board; var end=board.End(point);
            switch((BoardTool?)(SelectedTool<0 ? null:(BoardTool?)SelectedTool)) {
                case null:
                    // A close look at the terminal: what is really there decides the next move.
                    if(Inspecting!=point) Inspect(point);
                    Zone=ZoneOf(point); Inspecting=point; WorkshopSoundPlayer.Play(WorkshopCue.Select); return;
                case BoardTool.Meter:
                    PlaceProbe(nextProbeRed,point); nextProbeRed=!nextProbeRed; return;
                case BoardTool.Screwdriver:
                    if(!Touch(BoardTool.Screwdriver,point)) return;
                    StartGesture(Gesture.Turn,point,cursor); return;
                case BoardTool.Pliers:
                    if(!Touch(BoardTool.Pliers,point)) return;
                    if(end.Seated) {
                        if(board.Tight(point)) { Refuse("The screw is tight. Loosen it first.",point); return; }
                        // Pulled off deliberately, so a stray click after hooking never undoes it.
                        StartGesture(Gesture.Unhook,point,cursor); return;
                    }
                    if(end.Strip==StripLength.None) { Refuse("Strip the insulation off first.",point); return; }
                    if(board.Tight(point)) { Refuse("The screw is tight. Loosen it so the hook fits.",point); return; }
                    StartGesture(Gesture.Hook,point,cursor); return;
                case BoardTool.Stripper:
                    if(end.Seated) { Refuse("Take the wire off the screw before stripping it.",point); return; }
                    if(!Touch(BoardTool.Stripper,point)) return;
                    StartGesture(Gesture.Strip,point,cursor); return;
            }
        }
        void Refuse(string message,BoardPoint point) { Say(message,Tone.Warn,point); WorkshopSoundPlayer.Play(WorkshopCue.Error); }
        void Refuse(string message,Vector3 at) { Say(message,Tone.Warn,(Vector3?)at); WorkshopSoundPlayer.Play(WorkshopCue.Error); }
        void StartGesture(Gesture kind,BoardPoint point,Vector2 cursor)
        {
            gesture=kind; gesturePoint=point; gestureEnd=point; gestureValue=0; keyboardGesture=false; lastQuadrant=-1;
            wrongWay=0; wrongWarned=false; shownWrap=0; gestureStart=cursor;
            lastAngle=AngleAround(point,cursor); HideBubble();
            if(kind==Gesture.Strip) Fixture.PreviewStrip(point,0);
            WorkshopSoundPlayer.Play(kind==Gesture.Turn || kind==Gesture.Mount ? WorkshopCue.Lock:WorkshopCue.Grip);
        }
        void UpdateGesture(Vector2 cursor)
        {
            if(gesture==Gesture.Strip) {
                // Screen distance, not board distance, so every zoom gives the same fine control.
                SetStripPull(Mathf.Clamp01((cursor-gestureStart).magnitude/(StripScreenFraction*Mathf.Max(1,Screen.height))));
                return;
            }
            if(gesture==Gesture.Unhook) {
                gestureValue=Mathf.Clamp01((cursor-gestureStart).magnitude/(UnhookScreenFraction*Mathf.Max(1,Screen.height)));
                if(gestureValue>=1) { var point=gesturePoint; EndGesture(); PullOff(point); }
                return;
            }
            float angle=AngleAround(gesturePoint,cursor);
            // Too close to the screw's centre to tell which way the hand is going.
            if(((Vector2)view.WorldToScreenPoint(GestureCentre)-cursor).sqrMagnitude<14*14*ScreenScale) { lastAngle=angle; return; }
            // Screen angles grow counter-clockwise; work in clockwise degrees as seen from above.
            float delta=-Mathf.DeltaAngle(lastAngle,angle); lastAngle=angle;
            if(Mathf.Abs(delta)>60) delta=0;
            ApplyRotation(delta);
        }
        void SetStripPull(float pull)
        {
            if(Mathf.FloorToInt(pull*10)>Mathf.FloorToInt(gestureValue*10)) WorkshopSoundPlayer.Play(WorkshopCue.Strip);
            gestureValue=pull; Fixture.PreviewStrip(gesturePoint,pull);
        }
        void ApplyRotation(float delta)
        {
            if(gesture==Gesture.Hook) {
                gestureValue=Mathf.Clamp(gestureValue+delta,-HookDegrees,HookDegrees);
                PreviewHook();
                // The hook closes by itself once the pliers have gone far enough round.
                if(Mathf.Abs(gestureValue)>=HookDegrees) {
                    var point=gesturePoint; var end=gestureEnd; bool clockwise=gestureValue>0;
                    EndGesture();
                    if(OnHouse) SeatHook(end,clockwise,point); else SeatHook(point,clockwise);
                }
            } else if(gesture==Gesture.Mount) {
                bool fitted=state.Board.Fitted(mountOutlet);
                // Clockwise screws a hanging outlet in; counter-clockwise takes a fitted one out.
                float before=gestureValue;
                gestureValue=fitted ? Mathf.Clamp(gestureValue+delta,-TurnDegrees,25):Mathf.Clamp(gestureValue+delta,-25,TurnDegrees);
                if(houseFixture!=null) houseFixture.TurnMount(mountOutlet,gestureValue);
                if(Mathf.FloorToInt(Mathf.Abs(gestureValue)/30)!=Mathf.FloorToInt(Mathf.Abs(before)/30)) WorkshopSoundPlayer.Play(WorkshopCue.ScrewTurn);
                if(fitted && gestureValue<=-TurnDegrees || !fitted && gestureValue>=TurnDegrees) {
                    var outlet=mountOutlet; EndGesture(); MountOutlet(outlet,!fitted);
                }
            } else if(gesture==Gesture.Turn) {
                bool tight=state.Board.Tight(gesturePoint);
                float before=gestureValue, wanted=gestureValue+delta;
                // A tight screw only turns counter-clockwise; a loose one only clockwise down to its seat.
                gestureValue=tight ? Mathf.Clamp(wanted,-TurnDegrees,25):Mathf.Clamp(wanted,-25,TurnDegrees);
                if(Mathf.Abs(wanted-gestureValue)>.01f) {
                    wrongWay+=Mathf.Abs(wanted-gestureValue);
                    if(wrongWay>45 && !wrongWarned) {
                        wrongWarned=true; WorkshopSoundPlayer.Play(WorkshopCue.Error);
                        Say(tight ? "Already tight. Turn it counter-clockwise to loosen.":"Already loose. Turn it clockwise to tighten.",Tone.Warn,gesturePoint);
                    }
                }
                float loose=tight ? Mathf.Clamp01(-gestureValue/TurnDegrees):1-Mathf.Clamp01(gestureValue/TurnDegrees);
                Fixture.SetScrew(gesturePoint,gestureValue,loose);
                if(Mathf.FloorToInt(Mathf.Abs(gestureValue)/30)!=Mathf.FloorToInt(Mathf.Abs(before)/30)) WorkshopSoundPlayer.Play(WorkshopCue.ScrewTurn);
                if(tight && gestureValue<=-TurnDegrees || !tight && gestureValue>=TurnDegrees) {
                    var point=gesturePoint;
                    EndGesture(); TurnScrew(point,!tight);
                }
            }
        }
        void PreviewHook()
        {
            // The copper follows the pliers round the screw, in 8° steps.
            float wrap=Mathf.Abs(gestureValue)<12 ? 0:Mathf.Round(gestureValue/8)*8;
            if(wrap==shownWrap) return;
            shownWrap=wrap; Fixture.PreviewWrap(state.Board,gestureEnd,gesturePoint,wrap);
        }
        void FinishGesture()
        {
            var kind=gesture; var point=gesturePoint; float value=gestureValue;
            EndGesture();
            switch(kind) {
                case Gesture.Strip:
                    if(value>=WiringBoard.MinimumStripPull) CutStrip(point,value);
                    else { Say(value<.08f ? "Hold and drag along the wire to strip it.":"Only "+Centimetres(value)+". Pull further.",Tone.Warn,point); WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                    break;
                case Gesture.Hook:
                    Say(Mathf.Abs(value)<30 ? "Circle the screw with the pliers to hook the wire.":"Keep circling until the hook closes.",Tone.Warn,point);
                    WorkshopSoundPlayer.Play(WorkshopCue.Cancel);
                    break;
                case Gesture.Turn:
                    if(!wrongWarned) Say(Mathf.Abs(value)<30 ? "Circle the screw to turn it.":"Keep turning: three full turns.",Tone.Warn,point);
                    WorkshopSoundPlayer.Play(WorkshopCue.Cancel);
                    break;
                case Gesture.Unhook:
                    Say("Drag it away from the screw to take the hook off.",Tone.Warn,point);
                    WorkshopSoundPlayer.Play(WorkshopCue.Cancel);
                    break;
                case Gesture.Mount:
                    Say("Keep turning: three full turns.",Tone.Warn,point);
                    WorkshopSoundPlayer.Play(WorkshopCue.Cancel);
                    break;
            }
        }
        void EndGesture()
        {
            var kind=gesture; var point=gesturePoint;
            gesture=Gesture.None; keyboardGesture=false; gestureValue=0; shownWrap=0;
            if(kind==Gesture.Strip) Fixture.PreviewStrip(point,-1);
            if(state==null || kind==Gesture.None) return;
            if(kind==Gesture.Hook) Fixture.PreviewWrap(state.Board,gestureEnd,point,0);
            else Fixture.Apply(state.Board,true);
        }
        void CancelGesture() { if(gesture!=Gesture.None) EndGesture(); keyboardGesture=false; }

        // ---------------------------------------------------------------- keyboard fallback
        bool keyboardGesture;
        bool StartKeyboardGesture(BoardPoint point)
        {
            if(OnHouse) return StartHouseKeyboardGesture(point);
            var move=rotate.ReadValue<Vector2>();
            var end=state.Board.End(point);
            // Keyboard: W with the pliers pulls a loose hook off its screw.
            if(SelectedTool==(int)BoardTool.Pliers && pullUp.WasPressedThisFrame() && end.Seated && !state.Board.Tight(point)) { Unhook(point); return true; }
            bool wantsTurn=move.sqrMagnitude>.25f && (SelectedTool==(int)BoardTool.Screwdriver || SelectedTool==(int)BoardTool.Pliers);
            bool wantsStrip=SelectedTool==(int)BoardTool.Stripper && pullUp.WasPressedThisFrame();
            if(!wantsTurn && !wantsStrip) return false;
            if(wantsStrip && end.Seated) return false;
            if(SelectedTool==(int)BoardTool.Pliers && (end.Seated || end.Strip==StripLength.None || state.Board.Tight(point))) return false;
            var tool=(BoardTool)SelectedTool;
            if(!Touch(tool,point)) return true;
            StartGesture(tool==BoardTool.Screwdriver ? Gesture.Turn:tool==BoardTool.Pliers ? Gesture.Hook:Gesture.Strip,point,Vector2.zero);
            keyboardGesture=true; lastQuadrant=-1;
            if(wantsStrip) SetStripPull(.1f);
            return true;
        }
        void UpdateKeyboardGesture()
        {
            if(commit.WasPressedThisFrame()) { FinishGesture(); return; }
            if(gesture==Gesture.Strip) {
                if(pullUp.WasPressedThisFrame()) SetStripPull(Mathf.Min(1,gestureValue+.1f));
                if(pullDown.WasPressedThisFrame()) SetStripPull(Mathf.Max(0,gestureValue-.1f));
                return;
            }
            var move=rotate.ReadValue<Vector2>();
            int quadrant=move.sqrMagnitude<.25f ? -1:Mathf.Abs(move.x)>Mathf.Abs(move.y) ? move.x<0 ? 0:2:move.y>0 ? 1:3;
            if(quadrant<0) return;
            if(quadrant!=lastQuadrant) {
                // Left, up, right, down is clockwise, as in Tool basics.
                float delta=lastQuadrant<0 ? 0:quadrant==(lastQuadrant+1)%4 ? 90:quadrant==(lastQuadrant+3)%4 ? -90:0;
                lastQuadrant=quadrant; ApplyRotation(delta);
            }
        }

        // ---------------------------------------------------------------- targeting
        BoardPoint? PointAt(Vector2 cursor)
        {
            float best=Zone==BoardZone.Overview ? 26:64; best*=best*ScreenScale; BoardPoint? found=null;
            foreach(var point in TargetPoints) {
                if(!PointInZone(point)) continue;
                // An outlet screw on the far side of the receptacle is hidden behind it: never picked through it.
                if(OnHouse && FacesAway(point)) continue;
                foreach(var world in GrabPoints(point)) {
                    var screen=view.WorldToScreenPoint(world); if(screen.z<=0) continue;
                    float d=((Vector2)screen-cursor).sqrMagnitude;
                    if(d<best) { best=d; found=point; }
                }
            }
            return found;
        }
        bool FacesAway(BoardPoint point)
        {
            // A wire hooked on a screw is hidden with that screw.
            var screw=WiringBoard.Lands(point) && state.Board.End(point).Seated ? state.Board.End(point).Terminal:point;
            if(!WiringBoard.IsOutletScrew(screw) || WiringBoard.RoleOf(screw)==BoardRole.Ground || Fitted(WiringBoard.OutletOf(screw))) return false;
            var at=Fixture.TerminalPosition(screw);
            return Vector3.Dot(houseFixture.SideNormal(screw),(view.transform.position-at).normalized)<-.05f;
        }
        /// <summary>The screw, and for a loose end its tip and the last few centimetres of insulation.</summary>
        IEnumerable<Vector3> GrabPoints(BoardPoint point)
        {
            // In the power room the clamp's only place is the wireway.
            if(OnPower && ClampInHand) { yield return houseFixture.ClampPosition(point); yield break; }
            yield return Fixture.TerminalPosition(point);
            if(OnFactory && MeterMode==MeterMode.Amps && WiringBoard.Lands(point)) yield return houseFixture.ClampPosition(point);
            if(!state.Board.HasEnd(point) || state.Board.End(point).Seated) yield break;
            yield return Fixture.WireEndPosition(point);
            var rest=Fixture.RestPosition(point); var along=-Fixture.WireDirection(point);
            yield return rest+along*.015f; yield return rest+along*.030f;
        }
        Vector3 TerminalScreen(BoardPoint point) => view.WorldToScreenPoint(Fixture.TerminalPosition(point));
        float ScreenScale => Mathf.Max(.4f,Screen.height/1080f)*Mathf.Max(.4f,Screen.height/1080f);
        bool PointInZone(BoardPoint point) => OnHouse ? HousePointInZone(point):Zone==BoardZone.Overview || ZoneOf(point)==Zone;
        BoardZone ZoneOf(BoardPoint point) => OnHouse ? HouseZoneOf(point):LampZoneOf(point);
        static BoardZone LampZoneOf(BoardPoint point) => point==BoardPoint.OutL || point==BoardPoint.OutN ? BoardZone.Supply:point==BoardPoint.SwIn || point==BoardPoint.SwOut ? BoardZone.Switch:BoardZone.Lamp;
        Vector3 ZoneCentre(BoardZone zone) => OnHouse ? HouseZoneCentre(zone) : zone==BoardZone.Supply ? (Board.TerminalPosition(BoardPoint.OutL)+Board.TerminalPosition(BoardPoint.OutN))*.5f
            : zone==BoardZone.Switch ? (Board.TerminalPosition(BoardPoint.SwIn)+Board.TerminalPosition(BoardPoint.SwOut))*.5f+new Vector3(0,0,.03f)
            : zone==BoardZone.Lamp ? (Board.TerminalPosition(BoardPoint.LampL)+Board.TerminalPosition(BoardPoint.LampN))*.5f+new Vector3(0,.01f,.03f)
            : zone==BoardZone.Panel ? Board.SupplyPanel.position:Board.transform.position;
        BoardZone ZoneAt(Vector2 cursor)
        {
            if(OnHouse) return HouseZoneAt(cursor);
            float best=150*150*ScreenScale; var found=BoardZone.Overview;
            foreach(var zone in new[]{BoardZone.Supply,BoardZone.Switch,BoardZone.Lamp}) {
                var screen=view.WorldToScreenPoint(ZoneCentre(zone)); if(screen.z<=0) continue;
                float d=((Vector2)screen-cursor).sqrMagnitude; if(d<best) { best=d; found=zone; }
            }
            return found;
        }
        bool Hit(Vector2 cursor,Transform target,float pixels)
        {
            if(target==null) return false;
            foreach(var hit in Physics.RaycastAll(view.ScreenPointToRay(cursor),6f)) if(hit.collider.transform==target || hit.collider.transform.IsChildOf(target)) return true;
            if(pixels<=0) return false;
            var screen=view.WorldToScreenPoint(target.position);
            return screen.z>0 && ((Vector2)screen-cursor).sqrMagnitude<pixels*pixels*ScreenScale;
        }
        int ToolAt(Vector2 cursor)
        {
            foreach(var hit in Physics.RaycastAll(view.ScreenPointToRay(cursor),6f)) {
                var target=hit.collider.GetComponentInParent<CircuiTrain.Tutorial.FocusTarget>();
                int index=Array.IndexOf(tools,target);
                if(index>=0 && index!=(int)BoardTool.Meter && index!=SelectedTool) return index;
            }
            return -1;
        }
        float AngleAround(BoardPoint point,Vector2 cursor)
        {
            var centre=gesture==Gesture.Mount ? view.WorldToScreenPoint(GestureCentre):TerminalScreen(point);
            return Mathf.Atan2(cursor.y-centre.y,cursor.x-centre.x)*Mathf.Rad2Deg;
        }
        Vector3 PointerOnBoard()
        {
            var ray=view.ScreenPointToRay(PointerScreen);
            var plane=OnHouse ? HousePlane():new Plane(Vector3.up,Board.transform.position+Vector3.up*WorkshopWiringBoard.PlateTop);
            return plane.Raycast(ray,out float distance) ? ray.GetPoint(distance):Fixture.Root.position;
        }
        void ShowHover()
        {
            Transform target=null;
            if(HoveredPoint!=null) target=Fixture.PointTarget(HoveredPoint.Value);
            hoverGlow.NoMovement();
            if(target!=null) hoverGlow.Highlight(target,Vector3.zero); else hoverGlow.Hide();
        }

        // ---------------------------------------------------------------- symbols (First connection)
        public Transform SymbolPart(int part) => part==0 ? Board.SupplyPanel:part==1 ? Board.SwitchBody:part==2 ? Board.LampHolder:Board.RunTarget(BoardWire.Red);
        public Vector3 SymbolPosition(int part) => part==0 ? Board.SupplyPanel.position:part==1 ? Board.SwitchPosition:part==2 ? Board.BulbPosition:Board.RunMidpoint(BoardWire.Red);
        /// <summary>Ohmar's blue glow on one part of the board (null hides it).</summary>
        bool explainHighlight;
        public void Highlight(Transform target)
        {
            explainHighlight=target!=null;
            if(target==null) { guidance.Hide(); return; }
            guidance.NoMovement(); guidance.Highlight(target,Vector3.zero);
        }
        public void ShowSymbol(int part,bool visible)
        {
            if(!visible || part<0) { guidance.Hide(); return; }
            guidance.NoMovement(); guidance.Highlight(SymbolPart(part),Vector3.zero);
        }
        public void HandleSymbolInput(Action<int> choose)
        {
            if(!SymbolPicking) { SymbolHovered=-1; return; }
            if(!controls.enabled) controls.Enable();
            if(PadSymbol(choose)) return;
            var cursor=pointer.ReadValue<Vector2>();
            int found=-1; float best=170*170*ScreenScale;
            for(int i=0;i<4;i++) {
                var screen=view.WorldToScreenPoint(SymbolPosition(i)); if(screen.z<=0) continue;
                float d=((Vector2)screen-cursor).sqrMagnitude; if(d<best) { best=d; found=i; }
            }
            if(found!=SymbolHovered) { SymbolHovered=found; if(found>=0) WorkshopSoundPlayer.Play(WorkshopCue.Select); }
            if(found>=0) { hoverGlow.NoMovement(); hoverGlow.Highlight(SymbolPart(found),Vector3.zero); } else hoverGlow.Hide();
            if(!pressArmed) { if(!press.IsPressed()) pressArmed=true; return; }
            if(found>=0 && press.WasPressedThisFrame() && !(EventSystem.current?.IsPointerOverGameObject() ?? false)) { pressArmed=false; choose(found); }
        }

        // ---------------------------------------------------------------- Ohmar's guidance (First connection only)
        void PresentGuidance()
        {
            if(!pointerExplain) PointAt(null,PointerKind.Tool,"");
            if(!Guided || CinematicOwned || session.Paused || state==null) {
                if(!Guided) { lastStepKey=""; heldZone=null; }
                if(!(session.IsConnectMission && session.Stage==TrainingStage.BoardSymbolTeaching) && !explainHighlight) guidance.Hide();
                GuideLine=""; practice.BoardRailHint=-1; guideTarget=null; return;
            }
            if(OnHouse) { PresentHouseGuidance(); return; }
            var step=session.IsBasicsMission ? session.BasicsLesson.Step:BoardCoach.Next(state);
            string key=step.ToString();
            if(key!=lastStepKey) {
                bool first=lastStepKey=="";
                lastStepKey=key;
                GuideZone(step.UsesPoint ? ZoneOf(step.Point):step.Kind==BoardStepKind.ProveDead || step.Kind==BoardStepKind.TestCircuit ? BoardZone.Supply:BoardZone.Overview,first);
            }
            UpdateGuideZone();
            string line=BoardCoach.Say(step,state);
            Transform target=null; var tool=step.Tool;
            practice.BoardRailHint=tool!=null && SelectedTool!=(int)tool.Value ? (int)tool.Value:-1;
            guidance.NoMovement();
            switch(step.Kind) {
                case BoardStepKind.BreakerOn when MeterMode==MeterMode.Ohms && (BlackProbe!=null || RedProbe!=null):
                    // An ohmmeter left on the wiring is damaged when power returns.
                    target=Meter.transform; line="Put the meter down before the power goes back on. (Right click)"; break;
                case BoardStepKind.BreakerOff: case BoardStepKind.BreakerOn: target=Board.BreakerTarget; PointAt(target.position,PointerKind.Tool,step.Kind==BoardStepKind.BreakerOff ? "BREAKER OFF":"BREAKER ON"); break;
                case BoardStepKind.SwitchOn: target=Board.SwitchTarget; PointAt(target.position,PointerKind.Tool,"SWITCH ON"); break;
                case BoardStepKind.ProveDead: case BoardStepKind.TestCircuit: {
                    var wanted=step.Kind==BoardStepKind.ProveDead ? MeterMode.AcVolts:MeterMode.Ohms;
                    if(SelectedTool!=(int)BoardTool.Meter) line+="\nPick up the meter (2).";
                    else if(MeterMode!=wanted) { target=Meter.Dial; line=DialLine(wanted); PointAt(Meter.Dial.position,PointerKind.Tool,wanted==MeterMode.AcVolts ? "DIAL TO V~":"DIAL TO Ω"); }
                    else if(BlackProbe!=BoardPoint.OutN) { target=Board.PointTarget(BoardPoint.OutN); line=BlackLine("N"); PointAt(Board.TerminalPosition(BoardPoint.OutN),PointerKind.BlackProbe,"BLACK PROBE · N"); }
                    else if(RedProbe!=BoardPoint.OutL) { target=Board.PointTarget(BoardPoint.OutL); line=RedLine("L"); PointAt(Board.TerminalPosition(BoardPoint.OutL),PointerKind.RedProbe,"RED PROBE · L"); }
                    else line=step.Kind==BoardStepKind.ProveDead ? "Read the meter. It must say 0.0 V."
                        : MeterDisplay==WiringBoard.OpenDisplay ? "OL means open: the circuit is not complete."
                        : "Read the meter. About 176 Ω is the lamp.";
                    break;
                }
                default:
                    if(step.UsesPoint) {
                        target=Board.PointTarget(step.Point);
                        if(tool!=null && SelectedTool!=(int)tool.Value) line+="\nPick up the "+ToolName(tool.Value)+" ("+((int)tool.Value+1)+").";
                        else PointAt(step.Kind==BoardStepKind.Strip ? Board.WireEndPosition(step.Point):Board.TerminalPosition(step.Point),PointerKind.Tool,PointerLabel(step.Kind));
                        if(gesture==Gesture.None && SelectedTool==(int)(tool ?? BoardTool.Meter)) {
                            if(step.Kind==BoardStepKind.Strip) { var from=Board.WireEndPosition(step.Point)+Vector3.up*.012f; guidance.PullArrow(from,from+Vector3.forward*.035f); }
                            else if(step.Kind==BoardStepKind.Hook || step.Kind==BoardStepKind.Tighten) guidance.ClockwiseArrow(Board.TerminalPosition(step.Point)+Vector3.up*.006f);
                        }
                    }
                    break;
            }
            if(target!=null) guidance.Highlight(target,Vector3.zero); else if(!step.UsesPoint) guidance.Highlight(null,Vector3.zero);
            // The controller's highlight starts on Ohmar's next target.
            bool probing=(step.Kind==BoardStepKind.ProveDead || step.Kind==BoardStepKind.TestCircuit) && SelectedTool==(int)BoardTool.Meter;
            guideTarget=step.UsesPoint ? step.Point:probing ? BlackProbe!=BoardPoint.OutN ? BoardPoint.OutN:RedProbe!=BoardPoint.OutL ? BoardPoint.OutL:(BoardPoint?)null:(BoardPoint?)null;
            GuideLine=line;
        }
        /// <summary>What the dial setting is for, said when it has to be turned.</summary>
        static string DialLine(MeterMode wanted) => wanted==MeterMode.AcVolts
            ? "Turn the dial to V~: it reads AC voltage, whether power is in the wires and how much. (Click the meter, or Q / E)"
            : "Turn the dial to Ω: it reads resistance, whether the wiring makes a path. Use it only with the power off. (Click the meter, or Q / E)";
        static string BlackLine(string where) => "Black probe on "+where+". Black goes in COM, the reference side: on neutral or ground, never on line.";
        static string RedLine(string where) => "Red probe on "+where+". Red goes in VΩ, the side being measured, so it goes on line.";
        static string PointerLabel(BoardStepKind kind) => kind switch {
            BoardStepKind.Strip => "STRIP HERE", BoardStepKind.Hook => "HOOK CLOCKWISE", BoardStepKind.Tighten => "TIGHTEN",
            BoardStepKind.Loosen => "LOOSEN", BoardStepKind.Unhook => "PULL THE HOOK OFF", _ => "HERE" };
        static string ToolName(BoardTool tool) => tool==BoardTool.Screwdriver ? "screwdriver":tool==BoardTool.Meter ? "meter":tool==BoardTool.Pliers ? "pliers":"stripper";
    }
}
