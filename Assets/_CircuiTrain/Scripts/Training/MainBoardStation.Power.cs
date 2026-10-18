using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5's views and controls of the distribution room's work wall: the panel corner (the
    /// lockout station, panel DP-1 with its wireway and the parts tray), the panel's branch row and its
    /// bars close up once the dead-front is off, and outlet C. A spare breaker is taken from the tray
    /// with an empty hand and snapped into an empty slot; with the dead-front off, a breaker is pulled
    /// out of its slot (its wire off first); with the dead-front on, a click works its handle. On A~ the
    /// meter's clamp closes round a circuit's red wire in the wireway.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        ResidentialHouse powerRoom;
        /// <summary>Location 5's power room wall.</summary>
        public bool OnPower => OnHouse && houseFixture.IsPower;
        /// <summary>The meter here is the clamp meter (Locations 4 and 5).</summary>
        bool HasClamp => OnFactory || OnPower;
        /// <summary>The spare breaker taken from the tray (its rating in amps), waiting to be snapped into an empty slot; 0 when none.</summary>
        public int HeldBreaker { get; private set; }

        static bool IsPanelMetal(BoardPoint point) => point==BoardPoint.Bus || point==BoardPoint.NeutralBar || point==BoardPoint.GroundBar || point==BoardPoint.PanelCan;
        /// <summary>A point inside the panel, behind its dead-front.</summary>
        static bool InPanel(BoardPoint point) => IsPanelMetal(point) || point==BoardPoint.PanelBond || WiringBoard.OutletOf(point)=='A' || WiringBoard.OutletOf(point)=='B';
        static bool IsPanelZone(BoardZone zone) => zone==BoardZone.Panel || zone==BoardZone.PanelBreakers || zone==BoardZone.PanelBars;
        bool FrontOn => state!=null && state.Board.DeadFrontOn;
        /// <summary>The meter on A~ in hand: the clamp.</summary>
        bool ClampInHand => SelectedTool==(int)BoardTool.Meter && MeterMode==MeterMode.Amps;
        static string CircuitName(char slot) => slot=='A' ? "circuit 5":"circuit 3";

        // ---------------------------------------------------------------- zones and framing
        BoardZone PowerZoneOf(BoardPoint point)
        {
            if(point==BoardPoint.Bus) return BoardZone.PanelBreakers;
            if(IsPanelMetal(point) || point==BoardPoint.PanelBond) return BoardZone.PanelBars;
            var at=point;
            if(WiringBoard.Lands(point) && state!=null) { var end=state.Board.End(point); at=end.Seated ? end.Terminal:WiringBoard.HomeScrew(point); }
            return WiringBoard.RoleOf(at)==BoardRole.Line ? BoardZone.PanelBreakers:BoardZone.PanelBars;
        }
        /// <summary>Inside the panel: only with the dead-front off, from its close views. The clamp: a circuit's red wire, from the panel corner.</summary>
        bool PowerPointInZone(BoardPoint point)
        {
            if(ClampInHand) return (point==BoardPoint.AL || point==BoardPoint.BL) && (Zone==BoardZone.Panel || Zone==BoardZone.Overview);
            if(FrontOn || Zone==BoardZone.Overview || Zone==BoardZone.Panel || Zone==BoardZone.Plan) return false;
            return PowerZoneOf(point)==Zone;
        }
        IEnumerable<BoardZone> PowerZones()
        {
            if(houseFixture.Plan!=null) yield return BoardZone.Plan;
            yield return BoardZone.Panel;
            if(!FrontOn) { yield return BoardZone.PanelBreakers; yield return BoardZone.PanelBars; }
            if(Fitted('C')) yield return BoardZone.OutletA;
            else { yield return BoardZone.OutletALine; yield return BoardZone.OutletANeutral; yield return BoardZone.OutletAGround; }
        }
        /// <summary>The centre of a panel zone; null for outlet C's zones, which are the house's.</summary>
        Vector3? PowerZoneCentre(BoardZone zone) => zone switch {
            BoardZone.Panel => houseFixture.PanelCentre,
            BoardZone.PanelBreakers => houseFixture.BreakerRowCentre,
            BoardZone.PanelBars => houseFixture.BarsCentre,
            BoardZone.Overview => house.WorkWall.position+Vector3.up*1.6f,
            _ => (Vector3?)null };
        /// <summary>Outlet C's zones are the house's (outlet A's), worked on outlet C.</summary>
        char PowerZoneOutlet(BoardZone zone) => zone==BoardZone.OutletA || zone==BoardZone.OutletALine || zone==BoardZone.OutletANeutral || zone==BoardZone.OutletAGround ? 'C':'\0';
        /// <summary>A circuit's three wires near the panel, and for a loose one room to strip it.</summary>
        void PanelTails(List<Vector3> points,BoardRole? only,bool lineSide)
        {
            foreach(var slot in WiringBoard.Slots)
                foreach(var tail in WiringBoard.TailsOf(slot)) {
                    if(PowerZoneOf(tail)!=(lineSide ? BoardZone.PanelBreakers:BoardZone.PanelBars)) continue;
                    points.Add(houseFixture.WireEndPosition(tail));
                    if(SelectedTool==(int)BoardTool.Stripper && state!=null && !state.Board.End(tail).Seated) points.Add(houseFixture.WireEndPosition(tail)+houseFixture.WireDirection(tail)*.05f);
                }
        }
        bool PowerFrame(BoardZone zone,out Vector3 position,out Quaternion rotation,out float field)
        {
            var wallOut=house.WorkWall.up; var right=house.WorkWall.right;
            var points=new List<Vector3>();
            void Around(Vector3 centre,float half,float halfUp) { foreach(var c in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)}) points.Add(centre+right*c.x*half+Vector3.up*c.y*halfUp); }
            var panel=houseFixture.BreakerPosition; var centre=houseFixture.PanelCentre;
            switch(zone) {
                case BoardZone.Overview: case BoardZone.Supply: case BoardZone.Switch: case BoardZone.Lamp:
                    if(!Interactive && HomeownerSpeaking && house.GuidePose!=null && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.IntroductionComplete)) {
                        // Engr. Volt speaking: him and the work wall behind him, from the room.
                        var speaker=house.GuidePose.position+Vector3.up*1.25f;
                        var look=Vector3.Lerp(speaker,centre,.45f);
                        position=house.transform.TransformPoint(new Vector3(.2f,1.62f,.9f)); rotation=Quaternion.LookRotation(look-position); field=52; return true;
                    }
                    // The whole work wall: the panel corner, outlet C, the fan and the plan, in the safe part of the screen.
                    Around(centre,.30f,.36f); Around(houseFixture.WirewayCentre,.07f,.26f); Around(houseFixture.TrayCentre,.2f,.08f);
                    Around(houseFixture.LockoutStationPosition,.3f,.25f); Around(houseFixture.OutletCentre('C'),.06f,.08f); points.Add(houseFixture.FanCentre+Vector3.up*.3f);
                    points.Add(houseFixture.DehumidifierCentre+Vector3.down*.35f);
                    if(houseFixture.Plan!=null) Around(houseFixture.Plan.Centre,houseFixture.Plan.Size.x*.5f,houseFixture.Plan.Size.y*.5f);
                    // Archibald stands well inside this view; framing him too would pull the camera back to the room's front.
                    field=52; rotation=Quaternion.LookRotation(Quaternion.AngleAxis(-6,Vector3.up)*-wallOut)*Quaternion.Euler(2,0,0);
                    FitView(points,rotation,field,new Rect(.05f,.16f,.84f,.72f),out position);
                    position=InsideRoom(position,rotation); return true;
                case BoardZone.Panel when ClampInHand || Clamped:
                    // The clamp: the open wireway with both circuits' wires in it, beside the panel's branch row.
                    Around(houseFixture.WirewayCentre,.07f,.26f); Around(houseFixture.BreakerRowCentre,.12f,.12f);
                    field=36; rotation=Quaternion.LookRotation(-(wallOut-right*.18f).normalized)*Quaternion.Euler(6,0,0);
                    FitView(points,rotation,field,new Rect(.30f,.20f,.58f,.66f),out position); return true;
                case BoardZone.Panel:
                    // The panel corner from a step back: the lockout station, the panel and its wireway, the tray.
                    Around(centre,.25f,.36f); Around(houseFixture.WirewayCentre,.07f,.26f); Around(houseFixture.TrayCentre,.2f,.1f);
                    Around(houseFixture.LockoutStationPosition,.30f,.25f);
                    if(!FrontOn && houseFixture.DeadFront!=null) points.Add(houseFixture.DeadFront.position);
                    field=42; rotation=Quaternion.LookRotation(-(wallOut-right*.06f).normalized)*Quaternion.Euler(6,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.18f,.58f,.70f):new Rect(.06f,.18f,.82f,.70f),out position);
                    position=InsideRoom(position,rotation); return true;
                case BoardZone.PanelBreakers:
                    // The main, the bus and the branch row, and the circuits' red wires coming to them.
                    Around(houseFixture.BreakerRowCentre,.13f,.10f); points.Add(panel+Vector3.up*.04f); PanelTails(points,BoardRole.Line,true);
                    if(HeldBreaker>0) foreach(var slot in WiringBoard.Slots) points.Add(houseFixture.SlotPosition(slot));
                    field=32; rotation=Quaternion.LookRotation(-(wallOut+right*.06f).normalized)*Quaternion.Euler(10,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.22f,.56f,.64f):new Rect(.10f,.22f,.76f,.64f),out position); return true;
                case BoardZone.PanelBars:
                    // Both bars, the bonding screw and the bare metal, and the wires coming to them.
                    Around(houseFixture.BarsCentre,.22f,.06f); PanelTails(points,null,false);
                    field=32; rotation=Quaternion.LookRotation(-(wallOut+right*.04f).normalized)*Quaternion.Euler(14,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.22f,.56f,.64f):new Rect(.08f,.22f,.78f,.64f),out position); return true;
            }
            position=default; rotation=default; field=36;
            return false;
        }
        /// <summary>
        /// A camera that would back out of the room (through its front wall or up into the ceiling) moves in
        /// along its view until it is inside, a little clear of the walls.
        /// </summary>
        Vector3 InsideRoom(Vector3 position,Quaternion rotation)
        {
            var room=house.transform;
            var p=room.InverseTransformPoint(position); var f=room.InverseTransformDirection(rotation*Vector3.forward);
            const float front=-.9f, top=3.0f, side=3.7f;
            float t=0;
            if(p.z<front && f.z>.05f) t=Mathf.Max(t,(front-p.z)/f.z);
            if(p.y>top && f.y<-.05f) t=Mathf.Max(t,(top-p.y)/f.y);
            p+=f*t;
            p.z=Mathf.Max(p.z,front); p.y=Mathf.Clamp(p.y,.4f,top); p.x=Mathf.Clamp(p.x,-side,side);
            return room.TransformPoint(p);
        }
        /// <summary>The plane the pointer moves on: the panel's front for the panel's views, outlet C's for its own.</summary>
        Plane PowerPlane()
        {
            if(IsPanelZone(Zone) || Zone==BoardZone.Overview) return new Plane(house.WorkWall.up,houseFixture.PanelCentre+house.WorkWall.up*.04f);
            var normal=IsSide(Zone) ? houseFixture.SideNormal(WiringBoard.Screw('C',IsLineSide(Zone) ? BoardRole.Line:BoardRole.Neutral)):house.WorkWall.up;
            return new Plane(normal,houseFixture.OutletCentre('C'));
        }

        // ---------------------------------------------------------------- controls
        /// <summary>A click on the room's own controls: the lock, the lockout station, the tray, a breaker in its slot, an empty slot, the schedule.</summary>
        bool PowerClick(Vector2 cursor)
        {
            var board=state.Board;
            if(board.LockedOut && Hit(cursor,houseFixture.LockTarget,0)) { Unlock(); return true; }
            if(Hit(cursor,houseFixture.LockoutStationTarget,40)) { LockOut(); return true; }
            foreach(var amps in WiringBoard.BreakerSizes) if(Hit(cursor,houseFixture.TrayTarget(amps),0)) { TakeBreaker(amps); return true; }
            if(Hit(cursor,houseFixture.ScheduleTarget,0)) { ReadSchedule(); return true; }
            // A breaker in its slot is worked by hand: no tool in it (a tool goes to the screw on it).
            if(SelectedTool>=0) return false;
            foreach(var slot in WiringBoard.Slots) {
                bool mounted=board.SlotRating(slot)>0;
                // Its load screw (and the wire on it) is looked at, not the breaker pulled.
                bool onScrew=HoveredPoint==WiringBoard.SlotScrew(slot) || HoveredPoint!=null && WiringBoard.Lands(HoveredPoint.Value) && board.End(HoveredPoint.Value).Seated && board.End(HoveredPoint.Value).Terminal==WiringBoard.SlotScrew(slot);
                if(mounted && !onScrew && Hit(cursor,houseFixture.SlotTarget(slot),0)) { SlotPressed(slot); return true; }
                if(!mounted && HeldBreaker>0 && Near(cursor,houseFixture.SlotPosition(slot),46)) { SlotPressed(slot); return true; }
            }
            return false;
        }
        bool Near(Vector2 cursor,Vector3 world,float pixels)
        {
            var screen=view.WorldToScreenPoint(world);
            return screen.z>0 && ((Vector2)screen-cursor).sqrMagnitude<pixels*pixels*ScreenScale;
        }
        /// <summary>A slot pressed by hand: snap the held breaker in, pull a breaker out (front off), or work its handle (front on).</summary>
        public void SlotPressed(char slot)
        {
            var board=state.Board; bool mounted=board.SlotRating(slot)>0;
            if(!mounted) {
                if(HeldBreaker>0) MountBreaker(slot);
                else Refuse("That slot is empty. Take a breaker from the tray first.",houseFixture.SlotPosition(slot));
                return;
            }
            if(HeldBreaker>0) { Refuse("That slot already has a breaker. Pull it out first.",houseFixture.SlotPosition(slot)); return; }
            if(FrontOn) ToggleBranch(slot); else RemoveBreaker(slot);
        }
        /// <summary>Takes a spare breaker from the tray in the empty hand; any tool is put down.</summary>
        public void TakeBreaker(int amps)
        {
            if(HeldBreaker==amps) { HeldBreaker=0; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); return; }
            SelectTool(-1); Carried=null; HeldBreaker=amps;
            WorkshopSoundPlayer.Play(WorkshopCue.Grip);
            Say("Holding the "+amps+" A breaker. Snap it into an empty slot.",Tone.Plain,houseFixture.TrayPosition(amps));
            if(!FrontOn) Zone=BoardZone.PanelBreakers;
        }
        public void PutBreakerBack() { if(HeldBreaker==0) return; HeldBreaker=0; WorkshopSoundPlayer.Play(WorkshopCue.Cancel); }
        public bool MountBreaker(char slot)
        {
            int amps=HeldBreaker; var at=houseFixture.SlotPosition(slot);
            if(amps==0) return false;
            if(FrontOn) { Refuse("Take the dead-front off first: the slots are behind it.",at); return false; }
            bool accepted=Act(TrainingAction.BoardSlot,slot.ToString(),amps.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if(accepted) {
                HeldBreaker=0; WorkshopSoundPlayer.Play(WorkshopCue.Seat); PlayClack();
                Say("Snapped in: "+amps+" A on "+CircuitName(slot)+".",Tone.Plain,at);
            } else {
                WorkshopSoundPlayer.Play(WorkshopCue.Error);
                if(state.Board.Energized) { if(!HideMistakes) Say("Zap! The bus is live. "+BreakerOffLine,Tone.Bad,at); }
                else Say("It will not go in there.",Tone.Warn,at);
            }
            return accepted;
        }
        public bool RemoveBreaker(char slot)
        {
            var at=houseFixture.SlotPosition(slot); var board=state.Board;
            if(board.EndsAt(WiringBoard.SlotScrew(slot)).GetEnumerator().MoveNext()) { Refuse("Its wire is still on it. Loosen the screw and take the wire off first.",at); return false; }
            bool accepted=Act(TrainingAction.BoardSlot,slot.ToString(),"remove");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Grip:WorkshopCue.Error);
            if(accepted) Say("Breaker out of its slot, back on the tray.",Tone.Plain,at);
            else if(state.Board.Energized && !HideMistakes) Say("Zap! The bus is live. "+BreakerOffLine,Tone.Bad,at);
            return accepted;
        }
        public bool ToggleBranch(char slot)
        {
            bool on=!state.Board.BranchOn(slot);
            bool accepted=Act(TrainingAction.BoardBreaker,"breaker-"+slot,on ? "on":"off");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Switch:WorkshopCue.Error);
            PlayClack();
            var at=houseFixture.HandlePosition(slot);
            if(accepted) Say(CircuitName(slot).Substring(0,1).ToUpperInvariant()+CircuitName(slot).Substring(1)+(on ? " ON":" OFF"),Tone.Plain,at);
            else if(!HideMistakes && on && state.Board.Energized && !state.Board.BranchOn(slot) && state.LastEffect==BoardEffect.Trip) Say("It tripped: a short on "+CircuitName(slot)+".",Tone.Bad,at);
            AfterCircuitChange();
            return accepted;
        }
        /// <summary>The panel schedule inside the door: which breaker and wire each circuit gets.</summary>
        public void ReadSchedule()
        {
            Act(TrainingAction.BoardInspect,"schedule");
            WorkshopSoundPlayer.Play(WorkshopCue.Select);
            Say("Schedule: circuits 3 and 5 get 20 A breakers on 3.5 mm² wire.",Tone.Plain,houseFixture.SchedulePosition);
        }

        // ---------------------------------------------------------------- guidance
        /// <summary>The room's own steps: the lock, the main, a branch handle, the tray and the slots, the clamp, the dead-front.</summary>
        bool PresentPowerStep(BoardStep step,ref string line,ref Transform target,ref BoardPoint? point)
        {
            switch(step.Kind) {
                case BoardStepKind.Lock:
                    target=houseFixture.LockoutStationTarget; PointAt(houseFixture.LockoutStationPosition,PointerKind.Tool,"YOUR LOCK AND TAG"); return true;
                case BoardStepKind.Unlock:
                    target=houseFixture.LockTarget; PointAt(houseFixture.LockTarget.position,PointerKind.Tool,"TAKE YOUR LOCK OFF"); return true;
                case BoardStepKind.BreakerOn when MeterMode==MeterMode.Ohms && (BlackProbe!=null || RedProbe!=null):
                    target=Meter.transform; line="Put the meter down before the power goes back on. (Right click)"; return true;
                case BoardStepKind.BreakerOff: case BoardStepKind.BreakerOn:
                    target=houseFixture.BreakerTarget; PointAt(houseFixture.BreakerPosition,PointerKind.Tool,step.Kind==BoardStepKind.BreakerOff ? "MAIN OFF":"MAIN ON"); return true;
                case BoardStepKind.BranchOn: case BoardStepKind.BranchOff:
                    target=houseFixture.SlotTarget(step.Slot); PointAt(houseFixture.HandlePosition(step.Slot),PointerKind.Tool,(step.Slot=='A' ? "CIRCUIT 5":"CIRCUIT 3")+(step.Kind==BoardStepKind.BranchOn ? " ON":" OFF"));
                    if(SelectedTool>=0) line+="\nPut the tool down first (right click): the handle is worked by hand.";
                    return true;
                case BoardStepKind.MountBreaker:
                    if(HeldBreaker!=WiringBoard.ScheduleAmps) {
                        if(HeldBreaker>0) line="That is the "+HeldBreaker+" A breaker. Put it back (right click) and take the 20 A one.";
                        target=houseFixture.TrayTarget(WiringBoard.ScheduleAmps); PointAt(houseFixture.TrayPosition(WiringBoard.ScheduleAmps),PointerKind.Tool,"TAKE THE 20 A BREAKER");
                    } else { PointAt(houseFixture.SlotPosition(step.Slot),PointerKind.Tool,"SNAP IT IN HERE"); line+="\nClick the empty slot."; }
                    return true;
                case BoardStepKind.RemoveBreaker:
                    target=houseFixture.SlotTarget(step.Slot); PointAt(houseFixture.SlotPosition(step.Slot),PointerKind.Tool,"PULL IT OUT");
                    if(SelectedTool>=0) line+="\nPut the tool down first (right click): it comes out by hand.";
                    return true;
                case BoardStepKind.Clamp:
                    if(SelectedTool!=(int)BoardTool.Meter) line+="\nPick up the meter (2).";
                    else if(MeterMode!=MeterMode.Amps) { target=Meter.Dial; line="Turn the dial to A~: the clamp reads current."+(padMode ? " (□)":" (click the meter, or Q / E)"); }
                    else if(!(Clamped && BlackProbe==step.Point)) {
                        point=step.Point;
                        PointAt(houseFixture.ClampPosition(step.Point),PointerKind.Tool,"CLAMP THIS WIRE");
                        line="Close the clamp round "+CircuitName(step.Slot)+"'s red wire in the wireway, on its way to its breaker.";
                    }
                    else line="Read it: "+MeterDisplay+" A. Its wire is rated "+WiringBoard.PanelWireAmps.ToString("0")+" A"+(state.LastReading.Value>WiringBoard.PanelWireAmps ? ": too much current for that wire.":", so it is safe.");
                    return true;
                case BoardStepKind.RemoveOutlet: case BoardStepKind.FitOutlet:
                    if(step.Outlet=='C') return false;
                    // The dead-front: two screws hold it.
                    target=houseFixture.DeviceTarget('A');
                    PointAt(houseFixture.MountScrew('A'),PointerKind.Tool,step.Kind==BoardStepKind.FitOutlet ? "SCREW IN HERE":"UNSCREW HERE");
                    if(SelectedTool!=(int)BoardTool.Screwdriver) line+="\nPick up the screwdriver (1).";
                    else line+=step.Kind==BoardStepKind.FitOutlet ? "\nPut it on the dead-front's top screw and circle clockwise." : "\nPut it on the dead-front's top screw and circle counter-clockwise.";
                    return true;
            }
            return false;
        }
        /// <summary>Where the camera goes for a step in the power room; null: where the house would put it.</summary>
        BoardZone? PowerStepZone(BoardStep step)
        {
            switch(step.Kind) {
                case BoardStepKind.Lock: case BoardStepKind.Unlock: case BoardStepKind.BreakerOff: case BoardStepKind.BreakerOn:
                case BoardStepKind.BranchOn: case BoardStepKind.BranchOff: case BoardStepKind.Clamp: return BoardZone.Panel;
                case BoardStepKind.MountBreaker: return HeldBreaker>0 ? BoardZone.PanelBreakers:BoardZone.Panel;
                case BoardStepKind.RemoveBreaker: return BoardZone.PanelBreakers;
                case BoardStepKind.RemoveOutlet: case BoardStepKind.FitOutlet: return step.Outlet=='C' ? (BoardZone?)null:BoardZone.Panel;
            }
            return null;
        }
        string PowerProbeName(BoardPoint point) => point switch {
            BoardPoint.Bus => "line bus", BoardPoint.NeutralBar => "neutral bar", BoardPoint.GroundBar => "ground bar", BoardPoint.PanelCan => "panel's bare metal",
            _ => WiringBoard.Lands(point) ? WiringBoard.NameIn(BoardLayout.PowerPanel,point) : WiringBoard.OutletOf(point)=='C' ? null : WiringBoard.NameIn(BoardLayout.PowerPanel,point) };
    }
}
