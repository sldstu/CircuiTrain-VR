using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Audio;
using CircuiTrain.UI.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Opt-in walkthrough of Location 2 in the real Main scene. Location 1 is cleared through the
    /// same recorded board API, then the guided introduction in Aling Kuryenta's house and the solo outlet job are
    /// played in her house: synthetic mouse gestures for the new hands-on work (picking a wire up
    /// with the pliers and hooking it onto the screw of the learner's choice, fitting the outlet)
    /// and the recorded API for the rest. Screenshots go to Docs/Validation/HousePlayMode/.
    /// Request file: Temp/circuitrain-house-playmode.request.
    /// </summary>
    public static partial class MainBoardPlayMode
    {
        const string HouseRequest="Temp/circuitrain-house-playmode.request";
        const string HouseFlag="CircuiTrain.BoardSmoke.House";
        static bool HouseRun => SessionState.GetBool(HouseFlag,false);

        [MenuItem("CircuiTrain/Training/Run Location 2 House Walkthrough")]
        public static void RunHouse()
        {
            SessionState.SetBool(HouseFlag,true);
            try { Run(); } catch { SessionState.SetBool(HouseFlag,false); throw; }
        }

        /// <summary>Clears Location 1 for the learner through the recorded actions the board's gestures send.</summary>
        static void ClearLocationOne(IHubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.BasicsMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            var end=BoardBasicsProgress.LearnerEnd; string target=end.ToString();
            for(int lesson=0;lesson<BoardBasicsProgress.LessonCount;lesson++) {
                session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
                switch(lesson) {
                    case 0: session.BoardAct(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Stripper,end)); session.BoardAct(TrainingAction.BoardStrip,target,"0.55"); break;
                    case 1: session.BoardAct(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Pliers,end)); session.BoardAct(TrainingAction.BoardSeat,target,"cw"); break;
                    case 2: session.BoardAct(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Screwdriver,end)); session.BoardAct(TrainingAction.BoardTurn,target,"tighten"); break;
                    default: session.BoardAct(TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.OutN,BoardPoint.OutL),"Ohms"); break;
                }
            }
            Check(session.BasicsComplete,"Location 1: Tool basics recorded");
            session.SelectMission(BoardAssessment.ConnectMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            for(int part=0;part<4;part++) { session.BoardSymbolDemonstrated(); session.ConfirmBoardSymbol(part); }
            SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuided);
            session.BoardDemonstrationCompleted();
            SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuidedFix);
            Check(session.BoardLesson.Complete,"Location 1: First connection recorded");
            foreach(var boss in new[]{BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId}) {
                session.SelectMission(boss); session.Begin();
                SolveRecorded(session,()=>session.Stage==TrainingStage.Assessment);
                Check(session.Result!=null && session.Result.outcome==AttemptOutcome.Passed,"Location 1: "+boss+" passed");
            }
        }
        /// <summary>Follows the coach straight through the session, as the scene's gestures would record.</summary>
        static void SolveRecorded(IHubTrainingSession session,Func<bool> active,int limit=200)
        {
            for(int i=0;i<limit && active();i++) {
                var step=BoardCoach.Next(session.BoardState); var p=step.Point.ToString();
                void Act(TrainingAction a,string t,string v="") => session.BoardAct(a,t,v);
                switch(step.Kind) {
                    case BoardStepKind.BreakerOff: Act(TrainingAction.BoardBreaker,"breaker","off"); break;
                    case BoardStepKind.BreakerOn: Act(TrainingAction.BoardBreaker,"breaker","on"); break;
                    case BoardStepKind.SwitchOn: Act(TrainingAction.BoardSwitch,"switch","on"); break;
                    case BoardStepKind.ProveDead: case BoardStepKind.CheckOutlet: Act(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Other),"AcVolts"); break;
                    case BoardStepKind.TestCircuit: case BoardStepKind.TestBond: Act(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Other),"Ohms"); break;
                    case BoardStepKind.Strip: Act(TrainingAction.BoardWork,"Stripper:"+p); Act(TrainingAction.BoardStrip,p,"0.55"); break;
                    case BoardStepKind.Hook: Act(TrainingAction.BoardWork,"Pliers:"+p); Act(TrainingAction.BoardSeat,p,WiringBoard.Lands(step.Point) ? BoardAssessment.Seat(step.Other,true):"cw"); break;
                    case BoardStepKind.Tighten: Act(TrainingAction.BoardWork,"Screwdriver:"+p); Act(TrainingAction.BoardTurn,p,"tighten"); break;
                    case BoardStepKind.Loosen: Act(TrainingAction.BoardWork,"Screwdriver:"+p); Act(TrainingAction.BoardTurn,p,"loosen"); break;
                    case BoardStepKind.Unhook: Act(TrainingAction.BoardWork,"Pliers:"+p); Act(TrainingAction.BoardRemove,p); break;
                    case BoardStepKind.RemoveOutlet: Act(TrainingAction.BoardMount,step.Outlet.ToString(),"remove"); break;
                    case BoardStepKind.FitOutlet: Act(TrainingAction.BoardMount,step.Outlet.ToString(),"fit"); break;
                    case BoardStepKind.Lock: Act(TrainingAction.BoardLock,"breaker","lock"); break;
                    case BoardStepKind.Unlock: Act(TrainingAction.BoardLock,"breaker","unlock"); break;
                    case BoardStepKind.MachineOn: Act(TrainingAction.BoardBreaker,"breaker-m","on"); break;
                    case BoardStepKind.MachineOff: Act(TrainingAction.BoardBreaker,"breaker-m","off"); break;
                    case BoardStepKind.Clamp: Act(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Point),"Amps"); break;
                    case BoardStepKind.MountBreaker: Act(TrainingAction.BoardSlot,step.Slot.ToString(),WiringBoard.ScheduleAmps.ToString()); break;
                    case BoardStepKind.RemoveBreaker: Act(TrainingAction.BoardSlot,step.Slot.ToString(),"remove"); break;
                    case BoardStepKind.BranchOn: Act(TrainingAction.BoardBreaker,"breaker-"+step.Slot,"on"); break;
                    case BoardStepKind.BranchOff: Act(TrainingAction.BoardBreaker,"breaker-"+step.Slot,"off"); break;
                    default: return;
                }
            }
        }
        /// <summary>The scene's own actions for one coach step: tools picked up from the rack, the station's gestures recorded.</summary>
        static IEnumerator StationStep(MainBoardStation station,BoardStep step)
        {
            switch(step.Kind) {
                case BoardStepKind.BreakerOff: station.ToggleBreaker(); break;
                case BoardStepKind.BreakerOn: station.SelectTool(-1); station.ToggleBreaker(); break;
                case BoardStepKind.SwitchOn: station.ToggleSwitch(); break;
                case BoardStepKind.Lock: station.LockOut(); break;
                case BoardStepKind.Unlock: station.Unlock(); break;
                case BoardStepKind.MachineOn: case BoardStepKind.MachineOff: station.ToggleMachineBreaker(); break;
                case BoardStepKind.MountBreaker: station.TakeBreaker(WiringBoard.ScheduleAmps); station.MountBreaker(step.Slot); break;
                case BoardStepKind.RemoveBreaker: station.SelectTool(-1); station.RemoveBreaker(step.Slot); break;
                case BoardStepKind.BranchOn: case BoardStepKind.BranchOff: station.SelectTool(-1); station.ToggleBranch(step.Slot); break;
                case BoardStepKind.Clamp:
                    station.SelectTool((int)BoardTool.Meter); station.SetMeterMode(MeterMode.Amps); station.PlaceClamp(step.Point);
                    Log(step+" reads "+station.State.LastReading.Display+" A");
                    break;
                case BoardStepKind.ProveDead: case BoardStepKind.TestCircuit: case BoardStepKind.CheckOutlet: case BoardStepKind.TestBond:
                    station.SelectTool((int)BoardTool.Meter);
                    station.SetMeterMode(step.Kind==BoardStepKind.TestCircuit || step.Kind==BoardStepKind.TestBond ? MeterMode.Ohms:MeterMode.AcVolts);
                    station.PlaceProbe(false,step.Point); station.PlaceProbe(true,step.Other);
                    Log(step+" reads "+station.State.LastReading.Display+" ("+station.State.LastReading.Mode+")");
                    break;
                case BoardStepKind.Strip: station.SelectTool((int)BoardTool.Stripper); station.Strip(step.Point,.55f); break;
                case BoardStepKind.Hook: station.SelectTool((int)BoardTool.Pliers); station.HookOnto(step.Point,step.Other,true); break;
                case BoardStepKind.Tighten: station.SelectTool((int)BoardTool.Screwdriver); station.Turn(step.Point,true); break;
                case BoardStepKind.Loosen: station.SelectTool((int)BoardTool.Screwdriver); station.Turn(step.Point,false); break;
                case BoardStepKind.Unhook: station.SelectTool((int)BoardTool.Pliers); station.Unhook(step.Point); break;
                case BoardStepKind.RemoveOutlet: case BoardStepKind.FitOutlet: {
                    // By mouse, as a player does it: the screwdriver circled on the outlet's top screw.
                    bool fit=step.Kind==BoardStepKind.FitOutlet; char outlet=step.Outlet;
                    var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
                    station.SelectTool((int)BoardTool.Screwdriver);
                    station.Focus(station.OnPower ? (outlet=='C' ? BoardZone.OutletA:BoardZone.Panel):outlet=='B' ? BoardZone.OutletB:BoardZone.OutletA);
                    var w=Seconds(1f); while(w.MoveNext()) yield return null;
                    var m=Until(()=>Circle(Screen(room.ViewCamera,station.HouseFixture.MountScrew(outlet)),36,fit ? ScrewCircle:-ScrewCircle,ScrewSteps),()=>station.State.Board.Fitted(outlet)==fit,
                        fit ? "Circling the top screw clockwise fits outlet "+outlet+" in its box":"Circling the top plate screw counter-clockwise takes outlet "+outlet+" out");
                    while(m.MoveNext()) yield return null;
                    break;
                }
            }
            yield return null;
        }

        static IEnumerator ExerciseHouse()
        {
            bool groundViewChecked=false;
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Main's durable training provider started");
            var session=provider.Training;
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            while(flow.IsTransitioning) yield return null;
            string code="HOUSE-SMOKE-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            provider.RegisterAccount("Internal","House",code,code+"@example.invalid","internal-smoke-password");
            Check(provider.LoginAccount(code,"internal-smoke-password"),"Internal account signs in");
            Check(provider.GetLockState(BoardAssessment.ResIntroMissionId)==MissionLockState.Locked,"Location 2 is locked for a new learner");
            ClearLocationOne(session);
            Check(provider.GetLockState(BoardAssessment.ResIntroMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.ResSoloMissionId)==MissionLockState.Locked
                && provider.GetLockState(BoardAssessment.RevvyMissionId)==MissionLockState.Locked,"After Location 1, only the outlet introduction is open");

            // ------------------------------------------------ Mission 1: Outlet basics, on the trainer board in the house
            session.SelectMission(BoardAssessment.ResIntroMissionId);
            flow.GoTo(ScreenId.Training,ScreenContext.ForMission(BoardAssessment.ResIntroMissionId,"loc-residential-house"));
            while(flow.IsTransitioning) yield return null;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var station=room.BoardStation;
            var e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Orientation && station.Active && station.OnHouse && station.HouseFixture!=null && station.HouseFixture.Built,"The introduction opens in the house, on its trainer board");
            Check(room.ViewCamera.transform.position.x>10,"The camera is in Aling Kuryenta's house");
            Check(room.MissionTitle.Contains("OUTLET BASICS"),"The header names the mission: "+room.MissionTitle);
            Check(room.DialogueSpeaker=="ALING KURYENTA" && !room.DialogueLine.Contains("breaker") && !room.DialogueLine.Contains("prove"),"Aling Kuryenta speaks first, as the homeowner, with no wiring advice");
            e=Shot("01-res-orientation"); while(e.MoveNext()) yield return null;
            CaptureRoom(room.ViewCamera,2);
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // First the plan on the wall: each symbol, then the real part it stands for.
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            var salaPlan=station.HouseFixture.Plan;
            Check(salaPlan!=null && room.ExplanationHeading=="READ THE PLAN" && station.Zone==BoardZone.Plan && salaPlan.Highlighted==PlanMark.OutletA && station.PointerText=="DUPLEX OUTLET",
                "The guide starts on the job's plan: the duplex outlet symbol");
            e=Shot("01p-res-plan-outlet"); while(e.MoveNext()) yield return null;
            e=Seconds(2.0f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletA && station.PointerText=="THIS OUTLET" && salaPlan.Highlighted==null,"Then the real outlet the symbol stands for");
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Plan && salaPlan.Highlighted==PlanMark.Panel,"The panelboard symbol");
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Panel && station.PointerText=="THE HOUSE PANEL","Then the real house panel");
            e=Seconds(1.8f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="READ THE PLAN · CIRCUIT 3" && salaPlan.Highlighted==PlanMark.HomeRun && station.PointerText=="HOME RUN · CIRCUIT 3","The home run, circuit 3");
            e=Seconds(2.0f); while(e.MoveNext()) yield return null;
            Check(salaPlan.Highlighted==PlanMark.Wires,"Its three marks: three wires");
            e=Shot("01q-res-plan-wires"); while(e.MoveNext()) yield return null;
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletA && station.PointerText=="RED · WHITE · GREEN","Then the three real wires in the box");
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(salaPlan.Highlighted==PlanMark.Ground,"And the ground symbol");
            e=Seconds(2.0f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // The guide, not a character, shows what the job works with before it starts.
            e=Seconds(1.8f); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker.StartsWith("GUIDE") && station.ApplianceShown && station.FanRunning && station.CurrentState=="flow",
                "Then the guide shows how an outlet works: a fan plugged in, running, the current drawn from the panel through it and back");
            e=Shot("01c-res-how-it-works"); while(e.MoveNext()) yield return null;
            foreach(var (label,shot) in new[]{("BRASS SCREW · LINE","01d-res-brass-line"),("SILVER SCREW · NEUTRAL","01e-res-silver-neutral"),("GREEN SCREW · GROUND","01f-res-green-ground")}) {
                e=Press(room,"Next"); while(e.MoveNext()) yield return null;
                e=Seconds(1.6f); while(e.MoveNext()) yield return null;
                Check(station.PointerText==label && station.CurrentState=="flow","The cut-away outlet, the arrow on its screw: "+label);
                e=Shot(shot); while(e.MoveNext()) yield return null;
                if(shot=="01d-res-brass-line") CaptureArt(room.ViewCamera,BoardAssessment.ResIntroMissionId);
            }
            Check(!station.CurrentCarries("cord-G") && !station.CurrentCarries("run-AGround") && station.CurrentTraced>=3,
                "The green ground carries nothing while all is well; its way from the green screw to the fan's case is pointed out");
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(2.1f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="short" && station.CurrentCarries("cord-G") && station.CurrentCarries("run-AGround"),"A fault in the fan: the ground carries the current straight back");
            e=Shot("01g-res-ground-at-work"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="none","and the breaker trips: no current, no live case");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(3.3f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="shock" && station.CurrentCarries("hand") && station.CurrentCarries("feet") && station.FanRunning,
                "With the ground left off the fan still runs, nothing trips, and a hand on its case carries the current to the floor");
            e=Shot("01h-res-no-ground-shock"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(!station.ApplianceShown && station.CurrentState=="none","The fan and the drawing are put away when the job starts");
            e=Remember(room,"01i-res-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("prove it dead"),"Then the guide sets the lesson");
            e=Shot("01b-res-guide"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardGuided && !session.OutletLesson.GroundShown,"Start: first make it safe");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Log("Guide: "+station.GuideLine);
            // The house breaker, clicked on the panel.
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.BreakerPosition),()=>session.BoardState.Board.BreakerState==BreakerState.Off,"Clicking the house breaker switches the sala outlets OFF"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Shot("02-res-breaker-off"); while(e.MoveNext()) yield return null;
            // The old outlet is still in its box: prove it dead through its own slots.
            var step=BoardCoach.Next(session.BoardState);
            Check(session.BoardState.Board.Fitted('A') && session.BoardState.Board.HasOldEnds,"The old outlet starts in its box, with old copper inside");
            Check(step.Kind==BoardStepKind.ProveDead && !WiringBoard.IsTail(step.Point),"The guide asks to prove it dead through the outlet's slots");
            Check(station.GuideLine.Contains("only the meter"),"and says why: only the meter shows the power is really gone");
            station.SelectTool((int)BoardTool.Meter); station.SetMeterMode(MeterMode.AcVolts);
            e=Seconds(.9f); while(e.MoveNext()) yield return null;
            Log("Pointer: "+station.PointerText+" | "+station.GuideLine);
            Check(station.PointerVisible && station.PointerText.StartsWith("BLACK PROBE"),"A big black-probe arrow points where the black probe goes");
            Check(station.GuideLine.Contains("COM"),"and the line says why black: it goes in COM, the reference");
            e=Shot("03a-res-probe-pointer"); while(e.MoveNext()) yield return null;
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            Check(session.BoardState.LastReading.Display=="0.0" && session.BoardState.IsolationVerified,"The meter reads 0.0 V across the slots: dead");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("03-res-prove-dead"); while(e.MoveNext()) yield return null;
            // Then the outlet comes out of the wall.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.RemoveOutlet,"Next: unscrew the outlet and pull it out of its box");
            station.SelectTool(-1);
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            Check(station.PointerVisible && station.PointerText.Contains("UNSCREW"),"Before the screwdriver is picked up, an arrow already shows the plate screw to undo");
            e=Shot("03b-res-unscrew-pointer"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(station.GuideLine.Contains("top one"),"With the screwdriver: put it on the top plate screw and circle counter-clockwise");
            e=Until(()=>Circle(Screen(room.ViewCamera,station.HouseFixture.MountScrew('A')),36,-ScrewCircle,ScrewSteps,"03c-res-unscrewing"),()=>!session.BoardState.Board.Fitted('A'),
                "Circling the top plate screw counter-clockwise takes the old outlet out of its box"); while(e.MoveNext()) yield return null;
            Check(!session.BoardState.Board.Fitted('A'),"The old outlet is out of its box");
            // The demonstration: the old ground off, fresh copper, back on clockwise and tight.
            for(int i=0;i<120 && session.Stage!=TrainingStage.BoardDemonstration;i++) yield return null;
            Check(session.Stage==TrainingStage.BoardDemonstration,"Isolated and out: the ground is demonstrated");
            e=Seconds(6.5f); while(e.MoveNext()) yield return null;
            e=Shot("04-res-demo-old-copper"); while(e.MoveNext()) yield return null;
            e=Seconds(8f); while(e.MoveNext()) yield return null;
            e=Shot("04b-res-demo-fresh-copper"); while(e.MoveNext()) yield return null;
            e=Seconds(8f); while(e.MoveNext()) yield return null;
            e=Shot("05-res-demo-ground-tight"); while(e.MoveNext()) yield return null;
            for(int i=0;i<1600 && session.Stage==TrainingStage.BoardDemonstration;i++) { ReadDemo(); yield return null; }
            Check(session.Stage==TrainingStage.BoardGuided && session.OutletLesson.GroundShown && session.BoardState.ScrewRight(BoardPoint.AG),"The ground is fresh and on the green screw; the learner's turn");

            // A close look at the brass screw keeps working with a tool in hand.
            station.SelectTool(-1); station.Focus(BoardZone.OutletALine);
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),()=>station.Inspecting==BoardPoint.AL,"Clicking the brass screw with no tool takes a close look"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(station.Inspecting==BoardPoint.AL,"Picking up the screwdriver keeps the close look open");
            e=Until(()=>Circle(Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),38,-ScrewCircle,ScrewSteps,"05c-res-close-look-turning"),()=>!session.BoardState.Board.Tight(BoardPoint.AL),"In the close look, circling counter-clockwise loosens the brass screw"); while(e.MoveNext()) yield return null;
            e=Shot("05b-res-close-look-tool"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Pliers); station.Unhook(BoardPoint.ALine);
            Check(!session.BoardState.Board.End(BoardPoint.ALine).Seated && session.BoardState.Board.End(BoardPoint.ALine).StrayStrands,"The old red wire is off, its copper to be stripped fresh");

            // The learner's line wire, by mouse: strip it, pick it up with the pliers, hook it on the brass screw.
            station.SelectTool((int)BoardTool.Stripper);
            station.Focus(BoardZone.OutletALine);
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            float full=MainBoardStation.StripScreenFraction*UnityEngine.Screen.height;
            e=Until(()=> { var at=Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.ALine)); var along=(Vector2)room.ViewCamera.WorldToScreenPoint(station.Fixture.WireEndPosition(BoardPoint.ALine)+station.Fixture.WireDirection(BoardPoint.ALine)*.03f)-at;
                    return Drag(at,at+along.normalized*full*.55f,10,"06-res-strip-line"); },
                ()=>session.BoardState.Board.End(BoardPoint.ALine).Strip==StripLength.Good && !session.BoardState.Board.End(BoardPoint.ALine).StrayStrands,"Dragging the stripper strips the red line wire"); while(e.MoveNext()) yield return null;
            Log("Confirmation: "+station.Confirmation);
            station.SelectTool((int)BoardTool.Pliers);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.ALine)),()=>station.Carried==BoardPoint.ALine,"Clicking the red wire with the pliers picks it up"); while(e.MoveNext()) yield return null;
            // A missed click in a side view turns to the nearest side; look at the brass side again, and let the camera settle.
            station.Focus(BoardZone.OutletALine);
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            e=Shot("07-res-holding-line"); while(e.MoveNext()) yield return null;
            {
                var al=Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL));
                Pointer(al+new Vector2(-38,0)); e=Frames(3); while(e.MoveNext()) yield return null;
                Log("Hook start: AL at "+al+" hovered "+station.HoveredPoint+" zone "+station.Zone);
            }
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),38,320,18,"08-res-hook-brass"),
                ()=>session.BoardState.Board.TailAt(BoardPoint.AL)==BoardPoint.ALine,"Circling the brass screw hooks the red wire onto it"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Board.End(BoardPoint.ALine).Wrap==WireWrap.Clockwise,"Hooked clockwise");
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),38,ScrewCircle,ScrewSteps),()=>session.BoardState.Board.Tight(BoardPoint.AL),"Circling the brass screw with the screwdriver tightens it"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("09-res-line-done"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.ScrewRight(BoardPoint.AL),"Red line on brass, tight and clean");
            e=SeeThrough(station,room,"09b-res-see-through"); while(e.MoveNext()) yield return null;
            e=TouchPlay(station,room,"09c-res-touch-back"); while(e.MoveNext()) yield return null;
            // The rest of the lesson follows the guide's advice through the station's recorded actions.
            int shots=0;
            for(int i=0;i<80 && session.Stage==TrainingStage.BoardGuided;i++) {
                step=BoardCoach.Next(session.BoardState);
                // As a player would: the live check is done looking at the outlet's face.
                if(step.Kind==BoardStepKind.CheckOutlet && shots==0) { station.Focus(BoardZone.OutletA); e=Frames(2); while(e.MoveNext()) yield return null; }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.CheckOutlet && shots==0) {
                    e=Seconds(.9f); while(e.MoveNext()) yield return null;
                    var cam=room.ViewCamera; var wallOut=ResidentialHouse.Find(false).WorkWall.up;
                    // Right of the meter close-up, above the dialogue: the whole outlet, top to bottom.
                    bool Safe(Vector3 world) { var v=cam.WorldToViewportPoint(world); return v.z>0 && v.x>.25f && v.x<.87f && v.y>.17f && v.y<.88f; }
                    var fixture=(HouseOutletFixture)station.Fixture; var right=ResidentialHouse.Find(false).WorkWall.right;
                    var outletCorners=new[]{new Vector2(-.036f,-.058f),new Vector2(.036f,-.058f),new Vector2(-.036f,.058f),new Vector2(.036f,.058f)}
                        .Select(c=>fixture.OutletCentre('A')+right*c.x+Vector3.up*c.y).ToArray();
                    Log("Meter view: outlet "+string.Join(" ",outletCorners.Select(p=>cam.WorldToViewportPoint(p).ToString("F2"))));
                    Check(outletCorners.All(Safe) && new[]{BoardPoint.AL,BoardPoint.AN,BoardPoint.AG}.All(p=>Safe(station.Fixture.TerminalPosition(p))),"Checking live, the whole outlet is in view, clear of the dialogue");
                    Check(station.MeterInsetVisible,"The multimeter is shown close up on screen while it is in use");
                    var held=cam.WorldToViewportPoint(station.Meter.BodyBounds.center);
                    Check(held.x<0 || held.y<0 || held.z<0,"The meter itself is held out of the picture, so it never covers the outlet");
                    Check(Vector3.Dot(station.Meter.BlackProbe.forward,wallOut)<-.6f && Vector3.Dot(station.Meter.RedProbe.forward,wallOut)<-.6f,"The probes go straight into the slots from the room");
                }
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.FitOutlet || step.Kind==BoardStepKind.CheckOutlet && shots++==0) { e=Seconds(.8f); while(e.MoveNext()) yield return null; e=Shot(step.Kind==BoardStepKind.FitOutlet ? "10-res-fitted":"11-res-check-live"); while(e.MoveNext()) yield return null; }
            }
            Check(session.Stage==TrainingStage.BoardDemonstration && session.OutletLesson.Build.Complete && session.BoardState.Mistakes.Count==0,"The outlet is wired, fitted and checked live with no mistake");
            // Her polarity lesson on her own outlet.
            e=Seconds(5f); while(e.MoveNext()) yield return null;
            e=Shot("12-res-demo-polarity-ln"); while(e.MoveNext()) yield return null;
            Log("Polarity demo: "+room.DialogueLine+" | meter "+station.MeterDisplay);
            e=Seconds(5f); while(e.MoveNext()) yield return null;
            e=Shot("13-res-demo-polarity-lg"); while(e.MoveNext()) yield return null;
            Check(station.MeterDisplay=="0.0","Her swapped outlet reads 0.0 V from line to ground");
            for(int i=0;i<1500 && session.Stage==TrainingStage.BoardDemonstration;i++) { ReadDemo(); yield return null; }
            Check(session.Stage==TrainingStage.IntroductionComplete && session.OutletLesson.Complete,"Outlet basics complete");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="OUTLET BASICS COMPLETE","The lesson card shows");
            e=Shot("14-res-intro-complete"); while(e.MoveNext()) yield return null;
            Check(provider.GetLockState(BoardAssessment.ResSoloMissionId)==MissionLockState.Unlocked,"The solo job is now open");

            // ------------------------------------------------ Mission 2: the sala outlet, in the wall
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.ResSoloMissionId && session.Stage==TrainingStage.Ready && station.OnHouse,"Next mission: the sala outlet");
            Check(room.DialogueSpeaker=="ALING KURYENTA","The homeowner speaks first");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(!station.MeterInsetVisible && station.SelectedTool<0 && room.ViewCamera.transform.position.y>ResidentialHouse.Find(false).transform.position.y+1.2f,"The solo job opens on Aling Kuryenta at standing height, no tool or meter left over");
            e=Shot("15-res-solo-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"15b-res-solo-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE","Then the guide sets the solo job");
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment,"The solo job starts, no help");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            e=Shot("16-res-solo-start"); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera; var fixture=(HouseOutletFixture)station.Fixture;
                var outlet=cam.WorldToViewportPoint(fixture.OutletCentre('A')); var breaker=cam.WorldToViewportPoint(fixture.BreakerPosition);
                Log("Overview: outlet at "+outlet.ToString("F2")+", breaker at "+breaker.ToString("F2")+", camera "+cam.transform.position.ToString("F2")+" field "+cam.fieldOfView.ToString("F0"));
                bool Inside(Vector3 v) => v.z>0 && v.x>.04f && v.x<.8f && v.y>.15f && v.y<.86f;
                Check(Inside(outlet) && Inside(breaker),"The job overview shows the outlet and the panel's breaker clear of the HUD");
                Check(!station.Meter.gameObject.activeSelf && !station.MeterInsetVisible,"Not in use, the meter is put away, not left lying on the floor");
            }
            // A deliberate slip: the white neutral on the brass screw, found with the meter and put right.
            for(int i=0;i<40;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(step.Kind==BoardStepKind.Hook && step.Point==BoardPoint.ALine) {
                    station.SelectTool((int)BoardTool.Stripper); station.Strip(BoardPoint.ANeutral,.55f);
                    station.SelectTool((int)BoardTool.Pliers); station.HookOnto(BoardPoint.ANeutral,BoardPoint.AL,true);
                    Check(session.BoardState.Board.TailAt(BoardPoint.AL)==BoardPoint.ANeutral,"The white wire lands on the brass screw: the board accepts any screw");
                    e=Seconds(.6f); while(e.MoveNext()) yield return null;
                    e=Shot("17-res-solo-wrong-screw"); while(e.MoveNext()) yield return null;
                    break;
                }
                if(!groundViewChecked && (step.Point==BoardPoint.AGround || step.Point==BoardPoint.AG) && !session.BoardState.Board.Fitted('A')) {
                    groundViewChecked=true;
                    station.SelectTool(-1); station.Focus(BoardZone.OutletAGround);
                    e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                    var view=room.ViewCamera; var screw=station.HouseFixture.ScrewPosition(BoardPoint.AG); var on=view.WorldToViewportPoint(screw);
                    float floorY=ResidentialHouse.Find(false).WorkWall.position.y;
                    Log("Ground view: screw at "+on.ToString("0.00")+" camera "+(view.transform.position.y-screw.y).ToString("0.000")+" m from the screw's height");
                    Check(on.z>0 && on.x>.15f && on.x<.85f && on.y>.3f && on.y<.88f && view.transform.position.y<screw.y+.005f && view.transform.position.y>floorY+.05f && view.transform.forward.y>-.05f,
                        "The green wire's own view: in front of the green screw, a little below it and looking up at it, never from under the outlet");
                    e=Shot("17b-res-solo-ground-view"); while(e.MoveNext()) yield return null;
                    CaptureArt(room.ViewCamera,BoardAssessment.ResSoloMissionId);
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
            }
            for(int i=0;i<120 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed,"The sala outlet is installed: passed with "+session.Result.score+" HP");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="JOB DONE","The result card shows JOB DONE");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(!station.MeterInsetVisible && station.SelectedTool<0,"The solo job's end card has no meter close-up over it");
            e=Shot("18-res-solo-result"); while(e.MoveNext()) yield return null;

            // ------------------------------------------------ Mission 3: Revvy, in the house's own outlets
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.RevvyMissionId && session.Stage==TrainingStage.Ready,"Next mission: Revvy");
            Check(!room.RevvyInRoom,"Revvy is hidden until his entrance");
            Check(room.DialogueSpeaker=="ALING KURYENTA" && room.DialogueLine.Contains("tingled"),"Aling Kuryenta tells what she noticed, in her own words");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(!station.MeterInsetVisible && station.SelectedTool<0 && room.ViewCamera.transform.position.y>ResidentialHouse.Find(false).transform.position.y+1.2f,"Revvy's mission opens on Aling Kuryenta at standing height, no tool or meter left over");
            e=Shot("19-revvy-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="READ THE PLAN · TWO OUTLETS" && station.Zone==BoardZone.Plan && station.HouseFixture.Plan.Highlighted==PlanMark.OutletA,"Before Revvy, the plan: circuit 3 feeds two outlets");
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(station.HouseFixture.Plan.Highlighted==PlanMark.OutletB && station.PointerText=="OUTLET B","Outlet B on the plan");
            e=Shot("19a-revvy-plan"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletB && station.PointerText=="OUTLET B","Then the real second outlet");
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // What his faults really do in a home, shown before the fight.
            e=Seconds(1.8f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("REVERSED POLARITY") && station.FanRunning && station.CurrentCarries("cord-N") && station.PointerText=="LINE IN THE WIDE SLOT",
                "Reversed polarity: the fan still runs, the line coming in through the wide slot");
            e=Shot("19b-revvy-reversed-polarity"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(3.4f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="shock" && !station.FanRunning,"Switched off it is still live: a hand cleaning the motor carries the current");
            e=Shot("19c-revvy-switched-off-shock"); while(e.MoveNext()) yield return null;
            e=Seconds(1.8f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="live" && !station.FanRunning && station.PointerText=="LINE IN THE GROUND HOLE","Live ground: the fan will not start, its case live, nothing flowing, nothing tripping");
            e=Shot("19d-revvy-live-ground"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(2.9f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="shock" && station.CurrentCarries("hand"),"The tingle: a hand on the live case carries the current to the floor");
            e=Shot("19e-revvy-tingle"); while(e.MoveNext()) yield return null;
            e=Seconds(1.9f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Remember(room,"19f-revvy-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("Revvy"),"The guide names Revvy and sets the job");
            var reactions=new List<BossReaction>();
            room.RevvyPerformance.ReactionStarted+=reactions.Add;
            int voiced=room.RevvyPerformance.AudioPlaybackCount;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            var cinematic=room.BoardCinematic;
            Check(cinematic.Current==MainBoardCinematic.Kind.RevvyEntrance && session.Stage==TrainingStage.Ready,"Start plays Revvy's entrance before the fight");
            e=Seconds(1.55f); while(e.MoveNext()) yield return null;
            e=Shot("20-revvy-out-of-the-outlet"); while(e.MoveNext()) yield return null;
            Check(room.RevvyInRoom && room.RevvyNoodles.StrandCount>=9,"He bursts out of the second outlet with his wires flying");
            e=Seconds(1.5f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="REVVY","His name comes up as he lands");
            Check(room.RevvyPerformance.RiggedJointCount==20,"All 20 of his joints are animated");
            e=Shot("21-revvy-title"); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.RevvyMissionId);
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Shot("22-revvy-laughs"); while(e.MoveNext()) yield return null;
            Check(reactions.Contains(BossReaction.Entrance) && reactions.Contains(BossReaction.Laugh),"He arrives with his entrance and laughs");
            Check(UiSoundDirector.Instance?.Muted==true || room.RevvyPerformance.AudioPlaybackCount>voiced,"His voice plays");
            for(float end=Time.unscaledTime+60f;cinematic.Active && Time.unscaledTime<end;) yield return null;
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && room.RevvyInRoom,"After his entrance the fight starts with Revvy in the sala");
            Check(room.BossPortraitVisible && room.RevvyPortraitVisible,"His live portrait shows under his health bar");
            e=Shot("23-revvy-fight"); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera; var fixture=(HouseOutletFixture)station.Fixture; var house=ResidentialHouse.Find(false);
                bool Inside(Vector3 v) => v.z>0 && v.x>.03f && v.x<.86f && v.y>.12f && v.y<.9f;
                var a=cam.WorldToViewportPoint(fixture.OutletCentre('A')); var b=cam.WorldToViewportPoint(fixture.OutletCentre('B'));
                var him=cam.WorldToViewportPoint(house.BossPose.position+Vector3.up*.6f); var breaker=cam.WorldToViewportPoint(fixture.BreakerPosition);
                Log("Revvy overview: A "+a.ToString("F2")+" B "+b.ToString("F2")+" Revvy "+him.ToString("F2")+" breaker "+breaker.ToString("F2"));
                Check(Inside(a) && Inside(b) && Inside(him) && Inside(breaker),"The fight overview shows both outlets, the breaker and Revvy");
                // Standing still on his springs, his coiled feet are on the floor.
                room.RevvyPerformance.SetPresentation(BossReaction.Idle,true); room.RevvyPerformance.Settle();
                float standing=cinematic.RevvyFloorGap;
                Log("Revvy floor gap standing: "+standing.ToString("F3"));
                Check(standing>-.03f && standing<.03f,"Revvy stands on the floor, neither floating nor sunk ("+standing.ToString("F3")+" m)");
            }
            // A deliberate slip: the outlet comes out before the wiring is proved dead. He laughs.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.BreakerOff,"Revvy's house starts live: first, the breaker");
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            reactions.Clear();
            station.SelectTool((int)BoardTool.Screwdriver); station.Mount('A',false);
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Mistakes.Count==1 && session.BoardState.Mistakes[0].Kind==BoardMistakeKind.UnverifiedWork,"Taking the outlet out before proving it dead costs HP");
            Check(reactions.Contains(BossReaction.Laugh) && !room.ToastShown.StartsWith("−") && !station.Confirmation.StartsWith("Zap") && room.PlayerHpShown==session.BoardState.HP.ToString(),
                "Revvy laughs and the HP bar drops, but nothing pops up for the mistake ("+room.ToastShown+")");
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Shot("24-revvy-laughs-at-a-mistake"); while(e.MoveNext()) yield return null;
            reactions.Clear();
            for(int i=0;i<160 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            Check(reactions.Contains(BossReaction.Hurt),"Each fault put right hurts him");
            for(int i=0;i<200 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed,"Revvy's house is put right: passed with "+session.Result.score+" HP");
            for(int i=0;i<300 && cinematic.Current!=MainBoardCinematic.Kind.RevvyVictory;i++) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.RevvyVictory && !room.ResultsCardVisible,"His defeat plays before the result card");
            e=Seconds(3.0f); while(e.MoveNext()) yield return null;
            e=Shot("25-revvy-zapped"); while(e.MoveNext()) yield return null;
            e=Seconds(4.0f); while(e.MoveNext()) yield return null;
            float gap=cinematic.RevvyFloorGap;
            Log("Revvy floor gap slumped: "+gap.ToString("F3"));
            Check(gap>-.03f && gap<.05f,"Slumped, he rests on the floor: neither floating nor sunk ("+gap.ToString("F3")+" m)");
            e=Shot("26-revvy-slumped"); while(e.MoveNext()) yield return null;
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="REVVY DEFEATED" && cinematic.RevvyGone,"He vanishes: REVVY DEFEATED");
            e=Shot("27-revvy-defeated"); while(e.MoveNext()) yield return null;
            for(float end=Time.unscaledTime+60f;(cinematic.Active || !room.ResultsCardVisible) && Time.unscaledTime<end;) yield return null;
            Log("Revvy result: card="+room.ResultsCardVisible+" headline="+room.ResultsHeadline+" inRoom="+room.RevvyInRoom+" gone="+cinematic.RevvyGone+" stage="+session.Stage);
            Check(room.ResultsCardVisible && room.ResultsHeadline=="REVVY DEFEATED","The result card says REVVY DEFEATED");
            Check(!room.RevvyInRoom,"He stays gone after his defeat");
            Log("Revvy's card: "+string.Join(" / ",room.ResultsRows));
            Check(room.ResultsRows.Length==1 && room.ResultsRows[0].StartsWith("SMALL") && room.ResultsRows[0].Contains("before proving it dead") && room.ResultsRows[0].EndsWith("−5 HP"),
                "Only at the end, the card names the mistake made during the fight");
            e=Shot("28-revvy-result"); while(e.MoveNext()) yield return null;
            e=Press(room,"Details"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsRows.Length==1,"Details: the same mistake with how to do it right");
            e=Shot("28b-revvy-result-details"); while(e.MoveNext()) yield return null;
            e=Press(room,"Back to result"); while(e.MoveNext()) yield return null;
            e=Seconds(.4f); while(e.MoveNext()) yield return null;
            // Back to the missions: Revvy is put away, so nothing of him plays behind the menus.
            room.BoardCinematic.ResetRevvy();
            ResidentialHouse.Find(false).Boss.SetActive(true);
            e=Press(room,"Back to missions"); while(e.MoveNext()) yield return null;
            while(flow.IsTransitioning) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(flow.CurrentScreenId!=ScreenId.Training && !ResidentialHouse.Find(false).Boss.activeInHierarchy,
                "Back to the missions: Revvy is put away, his voice and sparks with him");
            completed=true;
        }
    }
}
