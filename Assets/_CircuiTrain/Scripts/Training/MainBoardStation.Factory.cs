using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4's views and controls of the bay's work wall: the panel corner (the lockout station,
    /// the panel with circuits 7 and 9, the row's switch), each light's terminal end with its tails,
    /// and circuit 9's box with the machines' cable. The learner's lock and tag go on from the lockout
    /// station and come off from the breaker; on A~ the meter's clamp closes round one wire.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        ResidentialHouse factoryRoom;
        /// <summary>Location 4's bay wall.</summary>
        public bool OnFactory => OnHouse && houseFixture.IsFactory;
        /// <summary>The meter's clamp is round a conductor (both "probes" on the same point, on A~).</summary>
        public bool Clamped => MeterMode==MeterMode.Amps && BlackProbe!=null && BlackProbe==RedProbe;
        bool ClampTarget(BoardPoint point) => state!=null && state.Board.ClampTargets.Contains(point);
        /// <summary>The dial's next position: OFF, V~, Ω, and on the clamp meter A~.</summary>
        MeterMode NextDial(int step) { int n=HasClamp ? 4:3; return (MeterMode)((((int)MeterMode+step)%n+n)%n); }

        // ---------------------------------------------------------------- zones and framing
        BoardZone FactoryZoneOf(BoardPoint point)
        {
            if(point==BoardPoint.HomeRun) return BoardZone.Panel;
            if(WiringBoard.IsTap(point)) {
                var end=state.Board.End(point);
                return end.Seated && !WiringBoard.IsMachineScrew(end.Terminal) ? FrontZone(WiringBoard.OutletOf(end.Terminal)):BoardZone.MachineBox;
            }
            if(WiringBoard.IsMachineScrew(point)) return BoardZone.MachineBox;
            return FrontZone(WiringBoard.OutletOf(point));
        }
        bool FactoryPointInZone(BoardPoint point)
        {
            // The home run is only something to clamp.
            if(point==BoardPoint.HomeRun) return MeterMode==MeterMode.Amps && SelectedTool==(int)BoardTool.Meter && (Zone==BoardZone.Panel || Zone==BoardZone.Overview);
            if(Zone==BoardZone.Overview) return true;
            if(Zone==BoardZone.Plan || Zone==BoardZone.Panel) return false;
            return FactoryZoneOf(point)==Zone;
        }
        IEnumerable<BoardZone> FactoryZones()
        {
            if(houseFixture.Plan!=null) yield return BoardZone.Plan;
            yield return BoardZone.Panel;
            yield return BoardZone.MachineBox;
            foreach(var light in state?.Board.Outlets ?? new[]{'A','B'}) yield return FrontZone(light);
        }
        Vector3 FactoryZoneCentre(BoardZone zone) => zone==BoardZone.Panel ? houseFixture.BreakerPosition
            : zone==BoardZone.MachineBox ? houseFixture.OutletCentre('M')
            : zone==BoardZone.Overview ? house.WorkWall.position+Vector3.up*1.8f
            : houseFixture.OutletCentre(ZoneOutlet(zone));
        /// <summary>A camera that would back out through the bay's front wall stops short of it, moving in along its view.</summary>
        Vector3 InsideBay(Vector3 position,Quaternion rotation)
        {
            if(house.CameraPose==null) return position;
            var forward=rotation*Vector3.forward; var wallOut=house.WorkWall.up;
            // How far the camera sits out from the work wall, against how far the bay allows (its resting pose and two metres more).
            float limit=Vector3.Dot(house.CameraPose.position-house.WorkWall.position,wallOut)+2.0f;
            float now=Vector3.Dot(position-house.WorkWall.position,wallOut);
            float along=-Vector3.Dot(forward,wallOut);
            if(now<=limit || along<.1f) return position;
            return position+forward*((now-limit)/along);
        }
        bool FactoryFrame(BoardZone zone,out Vector3 position,out Quaternion rotation,out float field)
        {
            var wallOut=house.WorkWall.up; var right=house.WorkWall.right;
            var points=new List<Vector3>();
            void Around(Vector3 centre,float half,float halfUp) { foreach(var c in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)}) points.Add(centre+right*c.x*half+Vector3.up*c.y*halfUp); }
            void Tails(char unit) {
                foreach(var tail in WiringBoard.TailsOf(unit)) {
                    points.Add(houseFixture.WireEndPosition(tail));
                    if(SelectedTool==(int)BoardTool.Stripper && state!=null && !state.Board.End(tail).Seated) points.Add(houseFixture.WireEndPosition(tail)+houseFixture.WireDirection(tail)*.05f);
                }
            }
            switch(zone) {
                case BoardZone.Overview: case BoardZone.Supply: case BoardZone.Switch: case BoardZone.Lamp:
                    if(!Interactive && HomeownerSpeaking && house.GuidePose!=null && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.IntroductionComplete)) {
                        // Kuya Jouel speaking: him and the work wall behind him, from the bay floor.
                        var speaker=house.GuidePose.position+Vector3.up*1.25f;
                        var look=Vector3.Lerp(speaker,houseFixture.OutletCentre('A'),.45f);
                        position=house.transform.TransformPoint(new Vector3(-.2f,1.65f,1.3f)); rotation=Quaternion.LookRotation(look-position); field=52; return true;
                    }
                    // Back on the bay floor: the panel corner, both lights and circuit 9's box, all in the safe part of the screen.
                    Around(houseFixture.BreakerPosition,.22f,.30f); Around(houseFixture.LockoutStationPosition,.25f,.2f);
                    Around(houseFixture.OutletCentre('A'),.08f,.08f); Around(houseFixture.OutletCentre('B'),.08f,.08f); points.Add(houseFixture.BattenCentre('B'));
                    Around(houseFixture.OutletCentre('M'),.08f,.08f);
                    if(houseFixture.Plan!=null) Around(houseFixture.Plan.Centre,houseFixture.Plan.Size.x*.5f,houseFixture.Plan.Size.y*.5f);
                    if(house.Boss!=null && house.Boss.activeInHierarchy && house.BossPose!=null) Around(house.BossPose.position+Vector3.up*1.05f,.45f,1.05f);
                    field=52; rotation=Quaternion.LookRotation(Quaternion.AngleAxis(-10,Vector3.up)*-wallOut)*Quaternion.Euler(-2,0,0);
                    FitView(points,rotation,field,new Rect(.05f,.16f,.84f,.72f),out position);
                    position=InsideBay(position,rotation); return true;
                case BoardZone.Panel when MeterInHand && MeterMode==MeterMode.Amps || Clamped && BlackProbe==BoardPoint.HomeRun:
                    // The clamp in the open panel: circuit 7's breaker and its red home run, the jaw closed round it.
                    Around(houseFixture.BreakerPosition,.05f,.05f); Around(houseFixture.HomeRunPosition,.05f,.07f); Around(houseFixture.MachineBreakerPosition,.03f,.04f);
                    field=34; rotation=Quaternion.LookRotation(-(wallOut-right*.10f).normalized)*Quaternion.Euler(10,0,0);
                    FitView(points,rotation,field,new Rect(.32f,.22f,.54f,.62f),out position); return true;
                case BoardZone.Panel:
                    // The panel corner from a step back: the lockout station, the open panel and the row's switch.
                    Around(houseFixture.BreakerPosition,.20f,.30f); Around(houseFixture.LockoutStationPosition,.30f,.25f); Around(houseFixture.SwitchPosition,.05f,.07f);
                    if(MeterInHand) points.Add(houseFixture.HomeRunPosition+right*.4f);
                    field=40; rotation=Quaternion.LookRotation(-(wallOut-right*.12f).normalized)*Quaternion.Euler(8,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.20f,.58f,.66f):new Rect(.08f,.20f,.80f,.66f),out position); return true;
                case BoardZone.MachineBox: {
                    var box=houseFixture.OutletCentre('M');
                    Around(box,.08f,.09f); Tails('M');
                    field=36; rotation=Quaternion.LookRotation(-(wallOut+right*.10f).normalized)*Quaternion.Euler(4,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.22f,.56f,.64f):new Rect(.10f,.22f,.76f,.64f),out position); return true;
                }
                case BoardZone.OutletA: case BoardZone.OutletB: {
                    // A light's terminal end, as from the ladder: the block, its cover, the drop and the tails, and any machine tails on it.
                    char light=ZoneOutlet(zone);
                    var block=houseFixture.OutletCentre(light);
                    Around(block,.07f,.06f); points.Add(block+Vector3.up*.10f); Tails(light);
                    if(state!=null) foreach(var tap in WiringBoard.TailsOf('M')) { var end=state.Board.End(tap); if(end.Seated && WiringBoard.OutletOf(end.Terminal)==light) points.Add(houseFixture.WireEndPosition(tap)); }
                    if(Clamped) points.Add(houseFixture.ClampPosition(BlackProbe.Value));
                    field=36; rotation=Quaternion.LookRotation(-(wallOut-right*.08f).normalized)*Quaternion.Euler(6,0,0);
                    FitView(points,rotation,field,MeterInHand ? new Rect(.30f,.22f,.56f,.64f):new Rect(.08f,.22f,.78f,.64f),out position); return true;
                }
            }
            position=default; rotation=default; field=36;
            return false;
        }

        // ---------------------------------------------------------------- controls
        /// <summary>A click on the bay's own controls: the lock, the lockout station, circuit 9's breaker, the row's switch.</summary>
        bool FactoryClick(Vector2 cursor)
        {
            if(state.Board.LockedOut && Hit(cursor,houseFixture.LockTarget,0)) { Unlock(); return true; }
            if(Hit(cursor,houseFixture.LockoutStationTarget,40)) { LockOut(); return true; }
            if(Hit(cursor,houseFixture.MachineBreakerTarget,40)) { ToggleMachineBreaker(); return true; }
            if(Hit(cursor,houseFixture.SwitchTarget,40)) { ToggleSwitch(); return true; }
            return false;
        }
        /// <summary>The learner's own lock and tag onto circuit 7's breaker: only once it is OFF.</summary>
        public bool LockOut()
        {
            bool accepted=Act(TrainingAction.BoardLock,"breaker","lock");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Lock:WorkshopCue.Error);
            var at=houseFixture.BreakerPosition;
            if(accepted) Say("Locked and tagged. Only your key opens it.",Tone.Plain,at);
            else if(state.Board.LockedOut) Say("Your lock is already on.",Tone.Warn,at);
            else Say(OnPower ? "Switch the main breaker OFF first, then lock it.":"Switch the lighting breaker OFF first, then lock it.",Tone.Warn,at);
            return accepted;
        }
        public bool Unlock()
        {
            bool accepted=Act(TrainingAction.BoardLock,"breaker","unlock");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Grip:WorkshopCue.Error);
            if(accepted) Say("Lock and tag off",Tone.Plain,houseFixture.BreakerPosition);
            return accepted;
        }
        public bool ToggleMachineBreaker()
        {
            bool on=!state.Board.MachineBreakerOn;
            bool accepted=Act(TrainingAction.BoardBreaker,"breaker-m",on ? "on":"off");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Switch:WorkshopCue.Error);
            PlayClack();
            if(accepted) Say(on ? "Circuit 9 ON":"Circuit 9 OFF",Tone.Plain,houseFixture.MachineBreakerPosition);
            AfterCircuitChange();
            return accepted;
        }
        /// <summary>On A~: the clamp closes round one conductor, and the current through it is read.</summary>
        public void PlaceClamp(BoardPoint point)
        {
            if(!ClampTarget(point)) { Refuse(OnPower ? "The clamp goes round one wire: a circuit's red wire in the wireway.":"The clamp goes round one wire: the home run in the panel, or a red or white wire.",point); return; }
            BlackProbe=point; RedProbe=point; nextProbeRed=false;
            ShowClamp(point);
            WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            UpdateMeterReading();
            RecordMeasurement();
        }
        void ShowClamp(BoardPoint point)
        {
            var at=houseFixture.ClampPosition(point);
            Meter.PlaceClamp(at,houseFixture.ClampDirection(point),house.WorkWall.up);
        }
        /// <summary>Leaving A~ opens the clamp; going to A~ takes the probes off.</summary>
        void SwitchClampMode(MeterMode from,MeterMode to)
        {
            if(!HasClamp || (from==MeterMode.Amps)==(to==MeterMode.Amps)) return;
            BlackProbe=null; RedProbe=null; nextProbeRed=false; Meter.RestProbes();
        }

        // ---------------------------------------------------------------- guidance
        /// <summary>The bay's own steps: the lock, circuit 9, the switch and the clamp. False leaves the step to the house's guidance.</summary>
        bool PresentFactoryStep(BoardStep step,ref string line,ref Transform target,ref BoardPoint? point)
        {
            switch(step.Kind) {
                case BoardStepKind.Lock:
                    target=houseFixture.LockoutStationTarget; PointAt(houseFixture.LockoutStationPosition,PointerKind.Tool,"YOUR LOCK AND TAG"); return true;
                case BoardStepKind.Unlock:
                    target=houseFixture.LockTarget; PointAt(houseFixture.LockTarget.position,PointerKind.Tool,"TAKE YOUR LOCK OFF"); return true;
                case BoardStepKind.MachineOn: case BoardStepKind.MachineOff:
                    target=houseFixture.MachineBreakerTarget; PointAt(houseFixture.MachineBreakerPosition,PointerKind.Tool,step.Kind==BoardStepKind.MachineOn ? "CIRCUIT 9 ON":"CIRCUIT 9 OFF"); return true;
                case BoardStepKind.SwitchOn:
                    target=houseFixture.SwitchTarget; PointAt(houseFixture.SwitchPosition,PointerKind.Tool,"SWITCH ON"); line="Switch the lights ON at the wall switch."; return true;
                case BoardStepKind.Clamp:
                    if(SelectedTool!=(int)BoardTool.Meter) line+="\nPick up the meter (2).";
                    else if(MeterMode!=MeterMode.Amps) { target=Meter.Dial; line="Turn the dial to A~: the clamp reads current."+(padMode ? " (□)":" (click the meter, or Q / E)"); }
                    else if(!(Clamped && BlackProbe==step.Point)) {
                        point=step.Point; target=Fixture.PointTarget(step.Point);
                        PointAt(houseFixture.ClampPosition(step.Point),PointerKind.Tool,"CLAMP THIS WIRE");
                        line=step.Point==BoardPoint.HomeRun ? "Close the clamp round the red home run where it leaves circuit 7's breaker." : "Close the clamp round the "+WiringBoard.Name(step.Point)+".";
                    }
                    else line="Read it: "+MeterDisplay+" A. The breaker is "+WiringBoard.LightingBreakerAmps.ToString("0")+" A"+(state.LastReading.Value>WiringBoard.LightingBreakerAmps ? ": too much current on the lighting circuit.":".");
                    return true;
            }
            return false;
        }
        static BoardZone FactoryStepZone(BoardStep step) => step.Kind==BoardStepKind.Lock || step.Kind==BoardStepKind.Unlock || step.Kind==BoardStepKind.MachineOn
            || step.Kind==BoardStepKind.MachineOff || step.Kind==BoardStepKind.SwitchOn || step.Kind==BoardStepKind.BreakerOff || step.Kind==BoardStepKind.BreakerOn
            || step.Kind==BoardStepKind.Clamp && step.Point==BoardPoint.HomeRun ? BoardZone.Panel:BoardZone.Overview;
    }
}
