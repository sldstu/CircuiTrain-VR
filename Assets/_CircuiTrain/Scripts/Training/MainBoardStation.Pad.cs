using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Controller play on the wiring board with one stick and a few buttons, as on a small Bluetooth
    /// VR remote in its gamepad mode. The stick moves a highlight between parts and does the circling
    /// and pulling; A (held) works the highlighted part; B steps back or puts the tool down; Y and the
    /// shoulders change tool; X turns the meter dial. The recorded actions are the same as the mouse's.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        enum PadKind { None, Point, Breaker, Switch, Zone, Device, Lock, Lockout, MachineBreaker,
            /// <summary>Location 5: a spare breaker on the tray (padOutlet: its index), a slot (padOutlet: 'A' or 'B'), the panel schedule.</summary>
            Tray, Slot, Schedule }
        struct PadCandidate { public PadKind Kind; public BoardPoint Point; public BoardZone Zone; public Vector2 Screen; public char Outlet; }
        InputAction padMove, padUse, padBack, padTool, padToolBack, padDial;
        readonly List<PadCandidate> padCandidates=new List<PadCandidate>();
        PadKind padKind;
        BoardPoint padPoint;
        BoardZone padZone;
        char padOutlet;
        BoardPoint? guideTarget;
        bool padMode, padArmed, padGesture, padFollow=true;
        float padRepeatAt, padStickAngle=float.NaN;
        Vector2 padLastMouse;
        int symbolPadIndex=-1;
        /// <summary>The controller is the input in use (the last thing touched was the stick or a pad button).</summary>
        public bool PadMode => padMode;
        public BoardPoint? PadPoint => padMode && padKind==PadKind.Point ? padPoint:(BoardPoint?)null;
        public string PadTargetName => !padMode ? "":padKind==PadKind.Point ? padPoint.ToString():padKind==PadKind.Zone ? padZone.ToString():padKind.ToString();

        void BuildPadControls()
        {
            padMove=controls.AddAction("PadMove",InputActionType.Value); padMove.expectedControlType="Vector2";
            padMove.AddBinding("<Gamepad>/leftStick"); padMove.AddBinding("<Gamepad>/dpad"); padMove.AddBinding("<Joystick>/stick");
            padUse=controls.AddAction("PadUse",InputActionType.Button,"<Gamepad>/buttonSouth");
            padUse.AddBinding("<Gamepad>/rightTrigger"); padUse.AddBinding("<Joystick>/trigger");
            padBack=controls.AddAction("PadBack",InputActionType.Button,"<Gamepad>/buttonEast"); padBack.AddBinding("<Joystick>/button2");
            padTool=controls.AddAction("PadTool",InputActionType.Button,"<Gamepad>/buttonNorth");
            padTool.AddBinding("<Gamepad>/rightShoulder"); padTool.AddBinding("<Joystick>/button4");
            padToolBack=controls.AddAction("PadToolBack",InputActionType.Button,"<Gamepad>/leftShoulder");
            padDial=controls.AddAction("PadDial",InputActionType.Button,"<Gamepad>/buttonWest"); padDial.AddBinding("<Joystick>/button3");
        }

        /// <summary>Where the controller's highlight sits on screen; it stands in for the pointer.</summary>
        Vector2 PadScreen {
            get {
                Vector3 world=padKind==PadKind.Point ? PadWorld(padPoint):padKind==PadKind.Breaker ? Fixture.BreakerPosition
                    : padKind==PadKind.Switch ? (OnFactory ? houseFixture.SwitchPosition:Board.SwitchPosition):padKind==PadKind.Zone ? ZoneCentre(padZone)
                    : padKind==PadKind.Lock && houseFixture!=null && houseFixture.LockTarget!=null ? houseFixture.LockTarget.position
                    : padKind==PadKind.Lockout && houseFixture!=null ? houseFixture.LockoutStationPosition
                    : padKind==PadKind.MachineBreaker && houseFixture!=null ? houseFixture.MachineBreakerPosition
                    : padKind==PadKind.Device && houseFixture!=null ? (OnPower && padOutlet!='C' ? houseFixture.MountScrew(padOutlet):houseFixture.OutletCentre(padOutlet))
                    : padKind==PadKind.Tray && houseFixture!=null ? houseFixture.TrayPosition(WiringBoard.BreakerSizes[padOutlet-'0'])
                    : padKind==PadKind.Slot && houseFixture!=null ? houseFixture.SlotPosition(padOutlet)
                    : padKind==PadKind.Schedule && houseFixture!=null ? houseFixture.SchedulePosition:Vector3.zero;
                return padKind==PadKind.None ? new Vector2(Screen.width*.5f,Screen.height*.5f):(Vector2)view.WorldToScreenPoint(world);
            }
        }
        /// <summary>The mouse pointer, or the controller highlight while the controller is in use.</summary>
        Vector2 PointerScreen => padMode ? PadScreen:pointer.ReadValue<Vector2>();
        /// <summary>A loose end is gripped along its insulation for stripping; everything else at its screw.</summary>
        Vector3 PadWorld(BoardPoint point) => WiringBoard.Lands(point) ? Fixture.WireEndPosition(point)
            : state!=null && SelectedTool==(int)BoardTool.Stripper && !WiringBoard.IsOutletScrew(point) && !state.Board.End(point).Seated
            ? Fixture.WireEndPosition(point):Fixture.TerminalPosition(point);

        /// <summary>Whichever was used last, the pointer or the controller, drives the board.</summary>
        void DetectPad()
        {
            var mouse=pointer.ReadValue<Vector2>();
            bool padInput=padMove.ReadValue<Vector2>().sqrMagnitude>.25f || padUse.WasPressedThisFrame() || padBack.WasPressedThisFrame()
                || padTool.WasPressedThisFrame() || padToolBack.WasPressedThisFrame() || padDial.WasPressedThisFrame();
            if(padInput && !padMode) {
                padMode=true; padKind=PadKind.None; padArmed=!padUse.IsPressed(); padGesture=false; padFollow=true;
                CancelGesture();
            } else if(padMode && ((mouse-padLastMouse).sqrMagnitude>36 || press.WasPressedThisFrame() || back.WasPressedThisFrame())) {
                padMode=false; padGesture=false; CancelGesture();
            }
            padLastMouse=mouse;
        }

        void HandlePad()
        {
            practice.BoardRailHovered=-1;
            if(!padArmed) { if(!padUse.IsPressed()) padArmed=true; return; }
            for(int k=0;k<4;k++) if(toolKeys[k].WasPressedThisFrame()) { SelectTool(SelectedTool==k ? -1:k); return; }
            if(padTool.WasPressedThisFrame()) { SelectTool((SelectedTool+1)%4); return; }
            if(padToolBack.WasPressedThisFrame()) { SelectTool(SelectedTool<=0 ? 3:SelectedTool-1); return; }
            if(padDial.WasPressedThisFrame() && SelectedTool==(int)BoardTool.Meter) SetMeterMode(NextDial(1));
            if(padBack.WasPressedThisFrame()) {
                padGesture=false;
                if(gesture!=Gesture.None) CancelGesture();
                else if(Carried!=null) { Carried=null; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(HeldBreaker>0) PutBreakerBack();
                else if(Inspecting!=null) { Inspecting=null; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(BackKeepsProbes) { Zone=BoardZone.Overview; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else if(SelectedTool>=0) SelectTool(-1);
                else if(Zone!=BoardZone.Overview) { Zone=BoardZone.Overview; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
                else { RequestPause(); return; }
                padKind=PadKind.None; padFollow=true;
                return;
            }
            var stick=padMove.ReadValue<Vector2>();
            if(gesture!=Gesture.None) {
                if(padGesture) {
                    DrivePadGesture(stick);
                    if(gesture!=Gesture.None && !padUse.IsPressed()) { padGesture=false; FinishGesture(); }
                }
                ShowHover();
                return;
            }
            padGesture=false;
            // Until the learner steers it, the highlight follows Ohmar to his next target.
            if(!PadTargetValid() || padFollow && guideTarget!=null && !(padKind==PadKind.Point && padPoint==guideTarget.Value)) PadSnapToBest();
            // The stick hops the highlight to the next part in that direction.
            if(stick.sqrMagnitude>.36f) { if(Time.unscaledTime>=padRepeatAt) { PadStep(stick); padRepeatAt=Time.unscaledTime+.28f; } }
            else padRepeatAt=0;
            HoveredPoint=padKind==PadKind.Point ? padPoint:(BoardPoint?)null;
            ShowPadHighlight();
            if(!padUse.WasPressedThisFrame()) return;
            switch(padKind) {
                case PadKind.Breaker: ToggleBreaker(); return;
                case PadKind.Switch: if(!OnHouse || OnFactory) ToggleSwitch(); return;
                case PadKind.Lock: Unlock(); return;
                case PadKind.Lockout: LockOut(); return;
                case PadKind.MachineBreaker: ToggleMachineBreaker(); return;
                case PadKind.Tray: TakeBreaker(WiringBoard.BreakerSizes[padOutlet-'0']); return;
                case PadKind.Slot: if(SelectedTool>=0) SelectTool(-1); SlotPressed(padOutlet); return;
                case PadKind.Schedule: ReadSchedule(); return;
                case PadKind.Device:
                    if(SelectedTool!=(int)BoardTool.Screwdriver) { Refuse("Pick up the screwdriver to fit or take out the outlet.",houseFixture.OutletCentre(padOutlet)); return; }
                    BeginMount(padOutlet,PadScreen);
                    if(gesture!=Gesture.None) { padGesture=true; padStickAngle=float.NaN; }
                    return;
                case PadKind.Zone: Zone=padZone; WorkshopSoundPlayer.Play(WorkshopCue.Select); padKind=PadKind.None; return;
                case PadKind.Point:
                    Begin(padPoint,PadScreen); padFollow=true;
                    if(gesture!=Gesture.None) { padGesture=true; padStickAngle=float.NaN; }
                    return;
            }
        }

        void DrivePadGesture(Vector2 stick)
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            switch(gesture) {
                case Gesture.Strip:
                    // Up pulls more insulation off, down eases back; letting go of A cuts.
                    if(Mathf.Abs(stick.y)>.2f) SetStripPull(Mathf.Clamp01(gestureValue+stick.y*dt/2.4f));
                    break;
                case Gesture.Unhook:
                    if(stick.sqrMagnitude>.25f) {
                        gestureValue=Mathf.Clamp01(gestureValue+dt/.6f);
                        if(gestureValue>=1) { var point=gesturePoint; padGesture=false; EndGesture(); PullOff(point); }
                    }
                    break;
                default: {
                    // Circling the stick turns the screw or wraps the hook, clockwise as seen on screen.
                    if(stick.magnitude<.5f) { padStickAngle=float.NaN; break; }
                    float angle=Mathf.Atan2(stick.y,stick.x)*Mathf.Rad2Deg;
                    if(!float.IsNaN(padStickAngle)) {
                        float delta=-Mathf.DeltaAngle(padStickAngle,angle);
                        if(Mathf.Abs(delta)<=135) ApplyRotation(delta);
                    }
                    padStickAngle=angle;
                    if(gesture==Gesture.None) padGesture=false;
                    break;
                }
            }
        }

        List<PadCandidate> PadCandidates()
        {
            padCandidates.Clear();
            if(OnPower) {
                if(Zone==BoardZone.Overview) foreach(var zone in HouseZones()) AddPad(PadKind.Zone,default,zone,ZoneCentre(zone));
                else foreach(var point in TargetPoints) if(PointInZone(point)) AddPad(PadKind.Point,point,Zone,ClampInHand ? houseFixture.ClampPosition(point):PadWorld(point));
                if(IsPanelZone(Zone)) {
                    AddPad(PadKind.Device,default,Zone,houseFixture.MountScrew('A'),'A');
                    foreach(var slot in WiringBoard.Slots) if(state!=null && (state.Board.SlotRating(slot)>0 || HeldBreaker>0)) AddPad(PadKind.Slot,default,Zone,houseFixture.SlotPosition(slot),slot);
                }
                else if(Zone!=BoardZone.Overview && Zone!=BoardZone.Plan) AddPad(PadKind.Device,default,Zone,houseFixture.OutletCentre('C'),'C');
                AddPad(PadKind.Breaker,default,Zone,Fixture.BreakerPosition);
                if(Zone==BoardZone.Panel || Zone==BoardZone.Overview) {
                    for(int i=0;i<WiringBoard.BreakerSizes.Length;i++) AddPad(PadKind.Tray,default,Zone,houseFixture.TrayPosition(WiringBoard.BreakerSizes[i]),(char)('0'+i));
                    AddPad(PadKind.Schedule,default,Zone,houseFixture.SchedulePosition);
                    if(state!=null && state.Board.LockedOut) AddPad(PadKind.Lock,default,Zone,houseFixture.LockTarget.position);
                    else AddPad(PadKind.Lockout,default,Zone,houseFixture.LockoutStationPosition);
                }
                return padCandidates;
            }
            if(OnHouse) {
                if(Zone==BoardZone.Overview) foreach(var zone in HouseZones()) AddPad(PadKind.Zone,default,zone,ZoneCentre(zone));
                else foreach(var point in TargetPoints) if(PointInZone(point)) AddPad(PadKind.Point,point,Zone,PadWorld(point));
                if(Zone!=BoardZone.Overview && Zone!=BoardZone.Panel && Zone!=BoardZone.MachineBox && Zone!=BoardZone.Plan) AddPad(PadKind.Device,default,Zone,houseFixture.OutletCentre(ZoneOutlet(Zone)),ZoneOutlet(Zone));
                AddPad(PadKind.Breaker,default,Zone,Fixture.BreakerPosition);
                if(OnFactory) {
                    AddPad(PadKind.Switch,default,Zone,houseFixture.SwitchPosition);
                    AddPad(PadKind.MachineBreaker,default,Zone,houseFixture.MachineBreakerPosition);
                    if(state!=null && state.Board.LockedOut) AddPad(PadKind.Lock,default,Zone,houseFixture.LockTarget.position);
                    else AddPad(PadKind.Lockout,default,Zone,houseFixture.LockoutStationPosition);
                }
                return padCandidates;
            }
            if(Zone==BoardZone.Overview) foreach(var zone in new[]{BoardZone.Supply,BoardZone.Switch,BoardZone.Lamp}) AddPad(PadKind.Zone,default,zone,ZoneCentre(zone));
            else foreach(var point in WiringBoard.Points) if(PointInZone(point)) AddPad(PadKind.Point,point,Zone,PadWorld(point));
            AddPad(PadKind.Breaker,default,Zone,Board.BreakerPosition);
            AddPad(PadKind.Switch,default,Zone,Board.SwitchPosition);
            return padCandidates;
        }
        void AddPad(PadKind kind,BoardPoint point,BoardZone zone,Vector3 world,char outlet='\0')
        {
            var screen=view.WorldToScreenPoint(world);
            // Only parts on screen; the breaker on the wall is out of view in a close-up.
            if(screen.z<=0 || screen.x<0 || screen.x>Screen.width || screen.y<0 || screen.y>Screen.height) return;
            padCandidates.Add(new PadCandidate {Kind=kind,Point=point,Zone=zone,Screen=screen,Outlet=outlet});
        }
        void PadStep(Vector2 direction)
        {
            var candidates=PadCandidates(); if(candidates.Count==0) return;
            var from=PadScreen; direction.Normalize();
            float best=float.MaxValue; int found=-1;
            for(int i=0;i<candidates.Count;i++) {
                var offset=candidates[i].Screen-from; float distance=offset.magnitude;
                if(distance<4) continue;
                float straight=Vector2.Dot(offset/distance,direction);
                if(straight<.35f) continue;
                float score=distance*(2-straight);
                if(score<best) { best=score; found=i; }
            }
            padFollow=false;
            if(found<0) return;
            SetPadTarget(candidates[found]); WorkshopSoundPlayer.Play(WorkshopCue.Select);
        }
        /// <summary>Ohmar's next target first, when he is guiding; otherwise the part nearest the middle of the view.</summary>
        void PadSnapToBest()
        {
            var candidates=PadCandidates();
            if(candidates.Count==0) { padKind=PadKind.None; return; }
            if(guideTarget!=null) foreach(var c in candidates) if(c.Kind==PadKind.Point && c.Point==guideTarget.Value) { SetPadTarget(c); return; }
            var middle=new Vector2(Screen.width*.5f,Screen.height*.5f); int best=0;
            for(int i=1;i<candidates.Count;i++) if((candidates[i].Screen-middle).sqrMagnitude<(candidates[best].Screen-middle).sqrMagnitude) best=i;
            SetPadTarget(candidates[best]);
        }
        void SetPadTarget(PadCandidate c) { padKind=c.Kind; padPoint=c.Point; padZone=c.Zone; padOutlet=c.Outlet; }
        bool PadTargetValid() => padKind!=PadKind.None && (padKind==PadKind.Zone ? Zone==BoardZone.Overview
            : padKind==PadKind.Device ? OnPower ? (padOutlet=='C' ? !IsPanelZone(Zone) && Zone!=BoardZone.Overview && Zone!=BoardZone.Plan:IsPanelZone(Zone))
                : OnHouse && Zone!=BoardZone.Overview && Zone!=BoardZone.Panel && Zone!=BoardZone.MachineBox && ZoneOutlet(Zone)==padOutlet
            : padKind==PadKind.Lock ? (OnFactory || OnPower) && state!=null && state.Board.LockedOut
            : padKind==PadKind.Lockout ? (OnFactory || OnPower) && state!=null && !state.Board.LockedOut
            : padKind==PadKind.Tray || padKind==PadKind.Schedule ? OnPower && (Zone==BoardZone.Panel || Zone==BoardZone.Overview)
            : padKind==PadKind.Slot ? OnPower && IsPanelZone(Zone)
            : padKind==PadKind.MachineBreaker || padKind==PadKind.Switch && OnHouse ? OnFactory
            : padKind!=PadKind.Point || PointInZone(padPoint));
        void ShowPadHighlight()
        {
            Transform target=padKind==PadKind.Point ? Fixture.PointTarget(padPoint):padKind==PadKind.Breaker ? Fixture.BreakerTarget
                : padKind==PadKind.Device && houseFixture!=null ? houseFixture.DeviceTarget(padOutlet)
                : padKind==PadKind.Zone && OnHouse ? padZone==BoardZone.Panel ? Fixture.BreakerTarget:padZone==BoardZone.Plan ? houseFixture.Plan?.transform
                    : padZone==BoardZone.MachineBox ? houseFixture.DeviceTarget('M'):houseFixture.DeviceTarget(ZoneOutlet(padZone))
                : padKind==PadKind.Lock ? houseFixture.LockTarget:padKind==PadKind.Lockout ? houseFixture.LockoutStationTarget:padKind==PadKind.MachineBreaker ? houseFixture.MachineBreakerTarget
                : padKind==PadKind.Tray ? houseFixture.TrayTarget(WiringBoard.BreakerSizes[padOutlet-'0']):padKind==PadKind.Slot ? houseFixture.SlotTarget(padOutlet)
                : padKind==PadKind.Schedule ? houseFixture.ScheduleTarget
                : padKind==PadKind.Switch ? (OnFactory ? houseFixture.SwitchTarget:Board.SwitchTarget):padKind==PadKind.Zone ? padZone==BoardZone.Switch ? Board.SwitchBody
                : padZone==BoardZone.Lamp ? Board.LampHolder:Board.PointTarget(BoardPoint.OutL):null;
            hoverGlow.NoMovement();
            if(target!=null) { hoverGlow.Highlight(target,Vector3.zero); MarkPadTarget(target); } else hoverGlow.Hide();
        }

        /// <summary>First connection's symbol hunt with the controller: the stick moves between parts, A chooses.</summary>
        bool PadSymbol(System.Action<int> choose)
        {
            DetectPad();
            if(!padMode) { symbolPadIndex=-1; return false; }
            if(!padArmed) { if(!padUse.IsPressed()) padArmed=true; return true; }
            if(symbolPadIndex<0) symbolPadIndex=0;
            var stick=padMove.ReadValue<Vector2>();
            if(stick.sqrMagnitude>.36f) {
                if(Time.unscaledTime>=padRepeatAt) {
                    padRepeatAt=Time.unscaledTime+.28f;
                    Vector2 from=view.WorldToScreenPoint(SymbolPosition(symbolPadIndex)); var direction=stick.normalized;
                    float best=float.MaxValue; int found=-1;
                    for(int i=0;i<4;i++) {
                        if(i==symbolPadIndex) continue;
                        var offset=(Vector2)view.WorldToScreenPoint(SymbolPosition(i))-from; float distance=offset.magnitude; if(distance<4) continue;
                        float straight=Vector2.Dot(offset/distance,direction); if(straight<.2f) continue;
                        float score=distance*(2-straight); if(score<best) { best=score; found=i; }
                    }
                    if(found>=0) { symbolPadIndex=found; WorkshopSoundPlayer.Play(WorkshopCue.Select); }
                }
            } else padRepeatAt=0;
            SymbolHovered=symbolPadIndex;
            hoverGlow.NoMovement(); hoverGlow.Highlight(SymbolPart(symbolPadIndex),Vector3.zero); MarkPadTarget(SymbolPart(symbolPadIndex));
            if(padUse.WasPressedThisFrame()) { padArmed=false; choose(symbolPadIndex); }
            return true;
        }

        string PadHint => gesture==Gesture.Strip ? "Hold ✕ · stick up pulls, down eases back · let go of ✕ to cut"
            : gesture==Gesture.Hook || gesture==Gesture.Turn ? "Hold ✕ · circle the stick clockwise to turn"
            : gesture==Gesture.Unhook ? "Hold ✕ · push the stick away to pull the hook off"
            : HeldBreaker>0 ? "Stick: move · ✕: snap the "+HeldBreaker+" A breaker into an empty slot · ○: put it back"
            : SelectedTool==(int)BoardTool.Meter && HasClamp && MeterMode==MeterMode.Amps ? "Stick: move · ✕: close the clamp round a wire · □: turn the dial · ○: "+MeterBack
            : SelectedTool==(int)BoardTool.Meter ? "Stick: move · ✕: place a probe · □: turn the dial · △: next tool · ○: "+MeterBack
            : SelectedTool>=0 ? "Stick: move · hold ✕: use the tool · △: next tool · ○: put it down"
            : Zone==BoardZone.Overview ? "Stick: move · ✕: zoom in or flip the switch · △: pick a tool"
            : "Stick: move · ✕: look closely · △: pick a tool · ○: step back";
        string PadToolTip(BoardTool tool,BoardPoint point)
        {
            if(OnHouse) return HouseToolTip(tool,point,true);
            var board=state.Board; var end=board.End(point);
            switch(tool) {
                case BoardTool.Stripper: return end.Seated ? "":"Hold ✕, push up to strip";
                case BoardTool.Pliers:
                    if(end.Seated) return board.Tight(point) ? "":"Hold ✕, push to unhook";
                    return end.Strip==StripLength.None || board.Tight(point) ? "":"Hold ✕, circle the stick to hook";
                case BoardTool.Screwdriver: return board.Tight(point) ? "Hold ✕, circle counter-clockwise":"Hold ✕, circle clockwise";
                default: return "";
            }
        }
    }
}
