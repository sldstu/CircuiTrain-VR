using System;
using System.Collections;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Data;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Opt-in walkthrough of Location 4 in the real Main scene. Locations 1 to 3 are cleared through
    /// the same recorded board API, then the lighting introduction, the solo job and Lord Overload are
    /// played in the factory's maintenance bay: synthetic mouse clicks and gestures for the bay's new
    /// hands-on work (the lighting breaker, the lockout station and the lock, stripping and hooking a
    /// light's wire, the clamp round the home run) and the station's own actions for the rest.
    /// Screenshots go to Docs/Validation/FactoryPlayMode/. Request file: Temp/circuitrain-factory-playmode.request.
    /// </summary>
    public static partial class MainBoardPlayMode
    {
        const string FactoryRequest="Temp/circuitrain-factory-playmode.request";
        const string FactoryFlag="CircuiTrain.BoardSmoke.Factory";
        static bool FactoryRun => SessionState.GetBool(FactoryFlag,false);

        [MenuItem("CircuiTrain/Training/Run Location 4 Factory Walkthrough")]
        public static void RunFactory()
        {
            SessionState.SetBool(FactoryFlag,true);
            try { Run(); } catch { SessionState.SetBool(FactoryFlag,false); throw; }
        }

        /// <summary>Clears Location 3 for the learner through the recorded actions the station's gestures send.</summary>
        static void ClearLocationThree(IHubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.SchIntroMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuided); session.BoardDemonstrationCompleted();
            SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuided);
            Check(session.BondLesson.Complete,"Location 3: Bonding the lab box recorded");
            foreach(var mission in new[]{BoardAssessment.SchSoloMissionId,BoardAssessment.FloaterMissionId}) {
                session.SelectMission(mission); session.Begin();
                SolveRecorded(session,()=>session.Stage==TrainingStage.Assessment);
                Check(session.Result!=null && session.Result.outcome==AttemptOutcome.Passed,"Location 3: "+mission+" passed");
            }
        }

        static IEnumerator ExerciseFactory()
        {
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Main's durable training provider started");
            var session=provider.Training;
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            while(flow.IsTransitioning) yield return null;
            string code="BAY-SMOKE-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            provider.RegisterAccount("Internal","Bay",code,code+"@example.invalid","internal-smoke-password");
            Check(provider.LoginAccount(code,"internal-smoke-password"),"Internal account signs in");
            Check(provider.GetLockState(BoardAssessment.FacIntroMissionId)==MissionLockState.Locked,"Location 4 is locked for a new learner");
            ClearLocationOne(session);
            ClearLocationTwo(session);
            ClearLocationThree(session);
            Check(provider.GetLockState(BoardAssessment.FacIntroMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.FacSoloMissionId)==MissionLockState.Locked
                && provider.GetLockState(BoardAssessment.OverloadMissionId)==MissionLockState.Locked,"After The Floater, only the lighting introduction is open");
            var bayRoom=ResidentialHouse.FindFactory(); var bay=bayRoom!=null ? bayRoom.GetComponent<FactoryBay>():null;
            Check(bayRoom!=null && bay!=null && bay.RowTubes.Length==4 && bay.MachineBox!=null && bay.LockoutStation!=null,"Main has the factory bay with its row, circuit 9's box and the lockout station");

            // ------------------------------------------------ Mission 1: The new light
            session.SelectMission(BoardAssessment.FacIntroMissionId);
            flow.GoTo(ScreenId.Training,ScreenContext.ForMission(BoardAssessment.FacIntroMissionId,"loc-industrial-factory"));
            while(flow.IsTransitioning) yield return null;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var station=room.BoardStation;
            var e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Orientation && station.Active && station.OnFactory && station.HouseFixture!=null && station.HouseFixture.Built,"The introduction opens in the bay, on its wall");
            Check(Vector3.Distance(room.ViewCamera.transform.position,bayRoom.transform.position)<9,"The camera is in the factory bay");
            Check(room.MissionTitle.Contains("THE NEW LIGHT"),"The header names the mission: "+room.MissionTitle);
            Check(room.DialogueSpeaker=="KUYA JOUEL" && !room.DialogueLine.Contains("breaker") && !room.DialogueLine.Contains("prove") && !room.DialogueLine.Contains("lock"),"Kuya Jouel speaks first, with no wiring advice");
            Check(bay.RowLit && bay.MachinesRunning && !station.HouseFixture.LightLit('A') && station.HouseFixture.LightLit('B'),"The row is lit, the machines run, light B is on and the new light A is dark");
            e=Shot("01-bay-orientation"); while(e.MoveNext()) yield return null;
            CaptureRoom(room.ViewCamera,4);
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // The bay's plan first: each symbol, then the real part it stands for.
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            var bayPlan=station.HouseFixture.Plan;
            Check(bayPlan!=null && bayPlan.IsFactory && room.ExplanationHeading=="READ THE PLAN" && station.Zone==BoardZone.Plan && bayPlan.Highlighted==PlanMark.LightA,"The bay's plan: a lighting fixture, light A");
            e=Shot("01-plan-fixture"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletA && station.PointerText=="THE NEW LIGHT A","Then the real light A");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(bayPlan.Highlighted==PlanMark.Switch,"The switch symbol, S with its letter");
            e=Shot("01-plan-switch"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Panel && station.PointerText=="THE SWITCH","Then the real switch");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(bayPlan.Highlighted==PlanMark.HomeRun,"The home run, circuit 7");
            e=Shot("01-plan-home-run"); while(e.MoveNext()) yield return null;
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="ONE CIRCUIT, MANY LIGHTS" && station.CurrentState=="flow" && station.CurrentCarries("home-run") && station.CurrentCarries("BATTEN-1-l")
                && station.CurrentCarries("BATTEN-4-n") && station.CurrentCarries("run-BLine"),"One circuit: the home run feeds every light at once, each with its own share");
            e=Shot("01a-bay-one-circuit"); while(e.MoveNext()) yield return null;
            e=Seconds(5.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="THE CURRENTS ADD UP" && station.PointerText=="HOME RUN · 0.80 A" && !station.CurrentCarries("run-ALine"),"The home run carries the row's total");
            e=Shot("01b-bay-adds-up"); while(e.MoveNext()) yield return null;
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="6 LIGHTS · 0.96 A" && station.CurrentCarries("run-ALine"),"Wire in light A and the home run carries its share too");
            e=Shot("01c-bay-adds-up-six"); while(e.MoveNext()) yield return null;
            e=Seconds(3.8f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="TOO MUCH ON ONE CIRCUIT" && station.PointerText=="22.4 A ON 20 A" && station.CurrentCarries("machines-l") && station.CurrentCarries("home-run"),
                "Machines tapped on: the home run carries 22.4 A on its 20 A breaker");
            e=Shot("01d-bay-overload"); while(e.MoveNext()) yield return null;
            e=Seconds(3.6f); while(e.MoveNext()) yield return null;
            Check(!bay.RowLit && station.CurrentState=="none","The breaker trips: the whole bay goes dark");
            e=Shot("01e-bay-trips"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(3.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="LOCKOUT · TAGOUT" && station.HouseFixture.LockTarget.gameObject.activeInHierarchy && station.Zone==BoardZone.Panel,"Lockout: the learner's own lock and tag go on the breaker");
            e=Shot("01f-bay-lockout"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="INSIDE THE LIGHT" && station.Zone==BoardZone.OutletB && station.PointerText=="L · RED","Inside a light: its terminal block, L first");
            e=Shot("01g-bay-terminal-block"); while(e.MoveNext()) yield return null;
            e=Seconds(4.4f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="N · WHITE","... then the ground and N");
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Remember(room,"01h-bay-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("lock"),"Then the guide sets the lesson");
            Check(bay.RowLit && station.CurrentState=="none","The drawing is put away and the row is lit again");
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;

            // The guide's clamp on the live row.
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardDemonstration && station.Zone==BoardZone.Panel && station.Clamped && station.BlackProbe==BoardPoint.HomeRun && station.MeterDisplay=="0.80",
                "The clamp closes round the home run: 0.80 A ("+station.MeterDisplay+")");
            Check(station.Meter.ClampShown,"The clamp's jaw is round the wire");
            {
                var v=room.ViewCamera.WorldToViewportPoint(station.Meter.ClampCentre);
                Check(v.z>0 && v.x>.05f && v.x<.95f && v.y>.18f && v.y<.92f,"The clamp is in view ("+v.ToString("F2")+")");
            }
            e=Shot("02-bay-clamp-home-run"); while(e.MoveNext()) yield return null;
            e=Seconds(6.4f); while(e.MoveNext()) yield return null;
            Check(station.BlackProbe==BoardPoint.BLine && station.MeterDisplay=="0.16" && station.Zone==BoardZone.OutletB,"Then round light B's own red wire: 0.16 A");
            e=Shot("02b-bay-clamp-light-b"); while(e.MoveNext()) yield return null;
            for(int i=0;i<1600 && session.Stage==TrainingStage.BoardDemonstration;i++) { ReadDemo(); yield return null; }
            Check(session.Stage==TrainingStage.BoardGuided && session.LightLesson.ClampShown,"The clamp is shown; the learner's turn");

            // Off, locked, proved dead: by mouse.
            station.Focus(BoardZone.Panel);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera; var f=station.HouseFixture;
                bool Inside(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.03f && v.x<.92f && v.y>.14f && v.y<.92f; }
                Check(Inside(f.BreakerPosition) && Inside(f.MachineBreakerPosition) && Inside(f.LockoutStationPosition) && Inside(f.SwitchPosition),"The panel corner shows both breakers, the lockout station and the switch");
            }
            e=Shot("03-bay-panel-corner"); while(e.MoveNext()) yield return null;
            // The plan on the wall can be read any time: click it, then step back.
            station.Focus(BoardZone.Overview);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Shot("03a-bay-overview"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.HouseFixture.Plan.Centre),()=>station.Zone==BoardZone.Plan,"Clicking the plan on the wall opens a close look at it"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            {
                var v=room.ViewCamera.WorldToViewportPoint(station.HouseFixture.Plan.Centre);
                Check(v.z>0 && v.x>.3f && v.x<.7f && v.y>.4f && v.y<.85f,"The plan fills the close look, above the dialogue ("+v.ToString("F2")+")");
            }
            e=Shot("03b-bay-plan-close"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>new Vector2(UnityEngine.Screen.width*.5f,UnityEngine.Screen.height*.5f),()=>station.Zone==BoardZone.Overview,"Right click steps back from the plan",true); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Panel);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.BreakerPosition),()=>session.BoardState.Board.BreakerState==BreakerState.Off,"Clicking circuit 7's breaker switches the lights OFF"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(!bay.RowLit && bay.MachinesRunning,"The row goes dark; the machines on circuit 9 keep running");
            e=ClickUntil(()=>Screen(room.ViewCamera,station.HouseFixture.LockoutStationPosition),()=>session.BoardState.Board.LockedOut,"Clicking the lockout station puts the learner's lock and tag on"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(station.HouseFixture.LockTarget.gameObject.activeInHierarchy && session.BoardState.EverLocked,"The lock and tag hang on circuit 7's breaker");
            e=Shot("04-bay-locked-out"); while(e.MoveNext()) yield return null;
            var step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.ProveDead && WiringBoard.OutletOf(step.Point)=='B',"The guide asks to prove the circuit dead at light B's open block");
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            Check(session.BoardState.IsolationVerified,"The meter reads 0.0 V: dead");

            // The first wire by mouse: strip it, pick it up, hook it onto L, tighten.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.Strip && WiringBoard.OutletOf(step.Point)=='A',"Next: strip light A's first wire ("+step.Point+")");
            var first=step.Point;
            station.SelectTool((int)BoardTool.Stripper);
            // The camera first stays on the finished step, then turns to the next.
            e=Seconds(1.3f+MainBoardStation.StepCameraHold); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletA,"The camera turns to light A's terminal end");
            {
                var cam=room.ViewCamera;
                bool Seen(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.06f && v.x<.92f && v.y>.18f && v.y<.92f; }
                Check(Seen(station.HouseFixture.ScrewPosition(BoardPoint.AL)) && Seen(station.HouseFixture.ScrewPosition(BoardPoint.AN)) && Seen(station.Fixture.WireEndPosition(first)),
                    "The block's screws and the wire's end are in view");
            }
            e=Shot("05-bay-light-a"); while(e.MoveNext()) yield return null;
            float full=MainBoardStation.StripScreenFraction*UnityEngine.Screen.height;
            e=Until(()=> { var at=Screen(room.ViewCamera,station.Fixture.WireEndPosition(first)); var along=(Vector2)room.ViewCamera.WorldToScreenPoint(station.Fixture.WireEndPosition(first)+station.Fixture.WireDirection(first)*.03f)-at;
                    return Drag(at,at+along.normalized*full*.55f,10,"06-bay-strip"); },
                ()=>session.BoardState.Board.End(first).Strip==StripLength.Good,"Dragging the stripper strips "+first); while(e.MoveNext()) yield return null;
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.Hook && step.Point==first,"Next: hook it");
            station.SelectTool((int)BoardTool.Pliers);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.WireEndPosition(first)),()=>station.Carried==first,"Clicking the wire with the pliers picks it up"); while(e.MoveNext()) yield return null;
            var screw=step.Other;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(screw)),30,320,18,"07-bay-hook"),
                ()=>session.BoardState.Board.TailAt(screw)==first,"Circling "+screw+" hooks the wire onto it"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(screw)),30,ScrewCircle,ScrewSteps),()=>session.BoardState.Board.Tight(screw),"Circling "+screw+" with the screwdriver tightens it"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Mistakes.Count==0,"No mistake so far");
            e=Shot("08-bay-first-wire"); while(e.MoveNext()) yield return null;

            // The rest by the guide's advice; the lock comes off by mouse, the clamp proves it by mouse.
            for(int i=0;i<60 && session.Stage==TrainingStage.BoardGuided;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(step.Kind==BoardStepKind.Unlock) {
                    station.SelectTool(-1); station.Focus(BoardZone.Panel);
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    e=ClickUntil(()=>Screen(room.ViewCamera,station.HouseFixture.LockTarget.position),()=>!session.BoardState.Board.LockedOut,"Clicking the lock takes it off"); while(e.MoveNext()) yield return null;
                    continue;
                }
                if(step.Kind==BoardStepKind.Clamp) {
                    station.SelectTool((int)BoardTool.Meter); station.SetMeterMode(MeterMode.Amps); station.Focus(BoardZone.Panel);
                    e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                    {
                        var v=room.ViewCamera.WorldToViewportPoint(station.HouseFixture.HomeRunPosition);
                        Check(v.z>0 && v.z<1.2f && v.x>.3f && v.x<.9f && v.y>.2f && v.y<.88f,"On A~ the camera moves in on the home run, right of the meter close-up ("+v.ToString("F2")+")");
                    }
                    e=Shot("10a-bay-clamp-ready"); while(e.MoveNext()) yield return null;
                    // The clamp's reading is the last step: it completes the lesson at once.
                    e=ClickUntil(()=>Screen(room.ViewCamera,station.HouseFixture.HomeRunPosition),()=>session.LightLesson.Build.ClampVerified,"Clicking the home run on A~ closes the clamp round it and proves the job"); while(e.MoveNext()) yield return null;
                    Check(session.LightLesson.Build.LastReading.Display=="0.96","The clamp reads 0.96 A for six lights");
                    e=Shot("10-bay-clamp-proves"); while(e.MoveNext()) yield return null;
                    continue;
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.BreakerOn) {
                    e=Seconds(.6f); while(e.MoveNext()) yield return null;
                    Check(bay.RowLit && station.HouseFixture.LightLit('A'),"Power back: the row and the new light A are lit");
                    station.Focus(BoardZone.Overview);
                    e=Seconds(1.4f); while(e.MoveNext()) yield return null;
                    e=Shot("09-bay-new-light-on"); while(e.MoveNext()) yield return null;
                }
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.IntroductionComplete;i++) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.LightLesson.Complete && session.BoardState.Mistakes.Count==0,"The new light is in, with no mistake");
            // The recap line waits for the line before it to finish speaking.
            for(float end=Time.unscaledTime+30f;room.DialogueSpeaker!="KUYA JOUEL" && Time.unscaledTime<end;) yield return null;
            Check(room.DialogueSpeaker=="KUYA JOUEL" && !room.ResultsCardVisible,"Kuya Jouel asks what was done, before the card");
            e=Shot("11a-bay-jouel-asks"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("OFF, LOCKED, PROVED DEAD") && station.PointerText=="YOUR LOCK","What you did, 1: off, locked, proved dead");
            e=Shot("11b-recap-locked"); while(e.MoveNext()) yield return null;
            for(int beat=2;beat<=4;beat++) {
                e=Seconds(2.0f); while(e.MoveNext()) yield return null;
                e=Press(room,"Next"); while(e.MoveNext()) yield return null;
                e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                Check(room.ExplanationHeading.Contains("WHAT YOU DID · "+beat),"What you did, "+beat+": "+room.ExplanationHeading);
                e=Shot("11"+(char)('a'+beat)+"-recap-"+beat); while(e.MoveNext()) yield return null;
            }
            Check(station.Clamped && station.MeterDisplay=="0.96","The recap ends on the clamp reading");
            CaptureArt(room.ViewCamera,BoardAssessment.FacIntroMissionId);
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="LIGHTING COMPLETE","Then the lesson card");
            e=Shot("12-bay-intro-complete"); while(e.MoveNext()) yield return null;
            Check(provider.GetLockState(BoardAssessment.FacSoloMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.OverloadMissionId)==MissionLockState.Locked,
                "The solo job is now open, Lord Overload not yet");

            // ------------------------------------------------ Mission 2: the flickering row, no help
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.FacSoloMissionId && session.Stage==TrainingStage.Ready && station.OnFactory,"Next mission: the flickering row");
            Check(room.DialogueSpeaker=="KUYA JOUEL","Kuya Jouel speaks first");
            e=Shot("13-bay-solo-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"13b-bay-solo-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment,"The solo job starts, no help");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            Check(!station.HouseFixture.LightLit('A') && !station.HouseFixture.LightLit('B') && bay.RowLit,"Light A flickers and light B is dark; the rest of the row is lit");
            e=Shot("14-bay-solo-start"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.OutletA);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.FacSoloMissionId);
            station.Focus(BoardZone.Overview);
            for(int i=0;i<200 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"The row is fixed: passed with "+session.Result?.score+" HP");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="JOB DONE","The result card shows JOB DONE");
            e=Shot("15-bay-solo-result"); while(e.MoveNext()) yield return null;

            // ------------------------------------------------ Mission 3: Lord Overload
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.OverloadMissionId && session.Stage==TrainingStage.Ready,"Next mission: Lord Overload");
            e=Shot("16-overload-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="READ THE PLAN · CIRCUIT 9" && station.Zone==BoardZone.Plan && station.HouseFixture.Plan.Highlighted==PlanMark.MachineRun,"The plan: circuit 9 is the machines' own");
            e=Seconds(4.6f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.MachineBox && station.PointerText=="CIRCUIT 9'S BOX · NOTHING ON IT","Circuit 9's box, with nothing on it");
            e=Shot("16a-overload-plan-circuit-9"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("MACHINES ON THE LIGHTS") && station.PointerText=="MACHINES ON LIGHT A" && station.CurrentCarries("landed-TapLine"),"His trick: the machines tapped onto light A");
            e=Shot("16b-overload-trick"); while(e.MoveNext()) yield return null;
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="22.4 A ON 20 A" && station.CurrentCarries("home-run"),"The home run overloaded");
            e=Shot("16c-overload-home-run"); while(e.MoveNext()) yield return null;
            e=Seconds(5.8f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.OutletB && station.PointerText=="HOOKED THE WRONG WAY","And light B: hooked the wrong way");
            e=Shot("16d-overload-light-b"); while(e.MoveNext()) yield return null;
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Remember(room,"16e-overload-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("Lord Overload"),"The guide names Lord Overload and sets the job");
            var cinematic=room.BoardCinematic;
            var reactions=new System.Collections.Generic.List<BossReaction>();
            room.OverloadPerformance.ReactionStarted+=reactions.Add;
            int voiced=room.OverloadPerformance.AudioPlaybackCount;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.OverloadEntrance && session.Stage==TrainingStage.Ready,"Start plays Lord Overload's entrance before the fight");
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=Shot("17a-overload-brownout"); while(e.MoveNext()) yield return null;
            e=Seconds(2.0f); while(e.MoveNext()) yield return null;
            Check(room.OverloadInRoom && room.OverloadPerformance.Walking,"He stomps in through the roll-up door");
            e=Shot("17b-overload-stomps-in"); while(e.MoveNext()) yield return null;
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="LORD OVERLOAD","His name comes up when he stops");
            e=Shot("17c-overload-title"); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.OverloadMissionId);
            Check(reactions.Contains(BossReaction.Entrance),"He arrives with his entrance");
            Check(CircuiTrain.UI.Audio.UiSoundDirector.Instance?.Muted==true || room.OverloadPerformance.AudioPlaybackCount>voiced,"His voice plays");
            for(float end=Time.unscaledTime+60f;cinematic.Active && Time.unscaledTime<end;) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && room.OverloadInRoom,"After his entrance the fight starts with Lord Overload in the bay");
            Check(room.BossPortraitVisible && room.OverloadPortraitVisible,"His live portrait shows under his health bar");
            e=Shot("17-overload-fight"); while(e.MoveNext()) yield return null;
            reactions.Clear();
            bool clampShot=false, tapByMouse=false;
            for(int i=0;i<240 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(!tapByMouse && step.Kind==BoardStepKind.Hook && WiringBoard.IsTap(step.Point)) {
                    // The machines' cable and circuit 9's block by mouse, as a player does it.
                    tapByMouse=true;
                    var tap=step.Point; var onto=step.Other;
                    station.SelectTool((int)BoardTool.Pliers); station.Focus(BoardZone.MachineBox);
                    e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                    e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.WireEndPosition(tap)),()=>station.Carried==tap,"By mouse, the pliers pick up the machines' "+tap); while(e.MoveNext()) yield return null;
                    e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(onto)),30,320,18),()=>session.BoardState.Board.TailAt(onto)==tap,
                        "Circling "+onto+" hooks it onto circuit 9's block"); while(e.MoveNext()) yield return null;
                    continue;
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.Clamp && !clampShot) {
                    clampShot=true;
                    e=Seconds(.8f); while(e.MoveNext()) yield return null;
                    Check(session.BoardState.FoundOverload && station.MeterDisplay=="22.4","The clamp finds it: "+station.MeterDisplay+" A on the lighting circuit");
                    Check(!room.ToastShown.StartsWith("−"),"Nothing pops up in a boss fight");
                    e=Shot("18-overload-clamp-finds-it"); while(e.MoveNext()) yield return null;
                }
            }
            Check(reactions.Contains(BossReaction.Hurt),"Each proved step hurts him");
            for(int i=0;i<400 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"Lord Overload passed with "+session.Result?.score+" HP");
            for(float end=Time.unscaledTime+4f;cinematic.Current!=MainBoardCinematic.Kind.OverloadVictory && Time.unscaledTime<end;) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.OverloadVictory && !room.ResultsCardVisible,"His defeat plays before the result card");
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            e=Shot("20a-overload-jolted"); while(e.MoveNext()) yield return null;
            e=Seconds(3.4f); while(e.MoveNext()) yield return null;
            Check(room.OverloadPerformance.Deflate>.3f,"He sags and deflates");
            e=Shot("20b-overload-deflating"); while(e.MoveNext()) yield return null;
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="LORD OVERLOAD DEFEATED" && cinematic.OverloadGone,"He is gone: LORD OVERLOAD DEFEATED");
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=Shot("20c-bay-lights-steady"); while(e.MoveNext()) yield return null;
            for(float end=Time.unscaledTime+60f;(cinematic.Active || !room.ResultsCardVisible) && Time.unscaledTime<end;) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="LORD OVERLOAD DEFEATED","The result card says LORD OVERLOAD DEFEATED");
            Check(!room.OverloadInRoom,"He stays gone after his defeat");
            Log("Lord Overload's card: "+string.Join(" / ",room.ResultsRows));
            foreach(var id in new[]{BoardAssessment.FacIntroMissionId,BoardAssessment.FacSoloMissionId,BoardAssessment.OverloadMissionId})
                Check(provider.GetLockState(id)==MissionLockState.Completed,id+" shows as completed");
            station.Focus(BoardZone.Overview);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(bay.MachinesRunning && bay.RowLit,"The machines run on circuit 9 and the row is lit");
            e=Shot("19-overload-result"); while(e.MoveNext()) yield return null;
            // Back to the missions: nothing of Lord Overload plays behind the menus.
            cinematic.ResetOverload(); bayRoom.Boss.SetActive(true);
            e=Press(room,"Back to missions"); while(e.MoveNext()) yield return null;
            while(flow.IsTransitioning) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(flow.CurrentScreenId!=ScreenId.Training && !bayRoom.Boss.activeInHierarchy,"Back to the missions: Lord Overload is put away, his voice and sparks with him");
            completed=true;
        }
    }
}
