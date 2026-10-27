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
    /// Opt-in walkthrough of Location 5 in the real Main scene. Locations 1 to 4 are cleared through the
    /// same recorded board API, then the panel introduction, the solo panel job and Archibald the Arc are
    /// played in the power plant's distribution room: synthetic mouse clicks and gestures for the room's
    /// new hands-on work (the main breaker, the lockout station, the dead-front's screw, a breaker from the
    /// tray into its slot, stripping and hooking the fan's red wire, a branch breaker's handle, the clamp
    /// in the wireway) and the station's own actions for the rest. After Archibald the campaign's ending
    /// plays. Screenshots go to Docs/Validation/PowerPlayMode/. Request file: Temp/circuitrain-power-playmode.request.
    /// </summary>
    public static partial class MainBoardPlayMode
    {
        const string PowerRequest="Temp/circuitrain-power-playmode.request";
        const string PowerFlag="CircuiTrain.BoardSmoke.Power";
        static bool PowerRun => SessionState.GetBool(PowerFlag,false);

        [MenuItem("CircuiTrain/Training/Run Location 5 Power Plant Walkthrough")]
        public static void RunPower()
        {
            SessionState.SetBool(PowerFlag,true);
            try { Run(); } catch { SessionState.SetBool(PowerFlag,false); throw; }
        }

        /// <summary>Clears Location 4 for the learner through the recorded actions the station's gestures send.</summary>
        static void ClearLocationFour(IHubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.FacIntroMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            if(session.Stage==TrainingStage.BoardDemonstration) session.BoardDemonstrationCompleted();
            SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuided);
            Check(session.LightLesson.Complete,"Location 4: The new light recorded");
            foreach(var mission in new[]{BoardAssessment.FacSoloMissionId,BoardAssessment.OverloadMissionId}) {
                session.SelectMission(mission); session.Begin();
                SolveRecorded(session,()=>session.Stage==TrainingStage.Assessment);
                Check(session.Result!=null && session.Result.outcome==AttemptOutcome.Passed,"Location 4: "+mission+" passed");
            }
        }
        /// <summary>Waits a beat's minimum, then presses Next, checking the next beat's heading.</summary>
        static IEnumerator NextBeat(MainWorkshopExperience room,float wait,string heading,string shot)
        {
            var e=Seconds(wait); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains(heading),"The guide's beat: "+room.ExplanationHeading);
            e=Shot(shot); while(e.MoveNext()) yield return null;
        }

        static IEnumerator ExercisePower()
        {
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Main's durable training provider started");
            var session=provider.Training;
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            while(flow.IsTransitioning) yield return null;
            string code="PLANT-SMOKE-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            provider.RegisterAccount("Internal","Plant",code,code+"@example.invalid","internal-smoke-password");
            Check(provider.LoginAccount(code,"internal-smoke-password"),"Internal account signs in");
            Check(provider.GetLockState(BoardAssessment.PwrIntroMissionId)==MissionLockState.Locked,"Location 5 is locked for a new learner");
            ClearLocationOne(session);
            ClearLocationTwo(session);
            ClearLocationThree(session);
            ClearLocationFour(session);
            Check(provider.GetLockState(BoardAssessment.PwrIntroMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.PwrSoloMissionId)==MissionLockState.Locked
                && provider.GetLockState(BoardAssessment.ArchibaldMissionId)==MissionLockState.Locked,"After Lord Overload, only the panel introduction is open");
            var plantRoom=ResidentialHouse.FindPower(); var plant=plantRoom!=null ? plantRoom.GetComponent<PowerRoom>():null;
            Check(plantRoom!=null && plant!=null && plant.OutletC!=null && plant.Tray!=null && plant.LockoutStation!=null && plant.FanRotor!=null,"Main has the power room with outlet C, the tray, the lockout station and the fan");

            // ------------------------------------------------ Mission 1: The new circuit
            session.SelectMission(BoardAssessment.PwrIntroMissionId);
            flow.GoTo(ScreenId.Training,ScreenContext.ForMission(BoardAssessment.PwrIntroMissionId,"loc-power-plant"));
            while(flow.IsTransitioning) yield return null;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var station=room.BoardStation;
            var e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            var fixture=station.HouseFixture;
            Check(session.Stage==TrainingStage.Orientation && station.Active && station.OnPower && fixture!=null && fixture.Built,"The introduction opens in the power room, on its wall");
            Check(Vector3.Distance(room.ViewCamera.transform.position,plantRoom.transform.position)<9,"The camera is in the power room");
            Check(room.MissionTitle.Contains("THE NEW CIRCUIT"),"The header names the mission: "+room.MissionTitle);
            Check(room.DialogueSpeaker=="ENGR. VOLT" && !room.DialogueLine.Contains("breaker") && !room.DialogueLine.Contains("prove") && !room.DialogueLine.Contains("lock"),"Engr. Volt speaks first, with no wiring advice");
            Check(plant.LightsOn && plant.DehumidifierRunning && !plant.FanRunning,"The room's lights are on and the dehumidifier runs; the new fan is still");
            e=Shot("01-plant-orientation"); while(e.MoveNext()) yield return null;
            CaptureRoom(room.ViewCamera,5);
            Check(MusicPlayer.Track=="l5" && MusicPlayer.Level>0 && MusicPlayer.Level<=MusicPlayer.Ceiling,"The power plant has its own music, quietly: "+MusicPlayer.Track+" at "+MusicPlayer.Level.ToString("0.00"));
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            var sheet=fixture.Plan;
            Check(sheet!=null && sheet.IsPlant && room.ExplanationHeading.Contains("READ THE PLAN") && station.Zone==BoardZone.Plan && sheet.Highlighted==PlanMark.Panel,"The room's plan: the panelboard, DP-1");
            e=Shot("01a-plan-panelboard"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Panel && station.PointerText=="PANEL DP-1","Then the real panel");
            e=Shot("01b-real-panel"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(sheet.Highlighted==PlanMark.Fan,"The exhaust fan's symbol, EF on circuit 5");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="THE NEW FAN","Then the real fan");
            e=Shot("01c-real-fan"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(sheet.Highlighted==PlanMark.Schedule,"The panel schedule");
            e=Shot("01d-plan-schedule"); while(e.MoveNext()) yield return null;
            e=NextBeat(room,2.6f,"THE BREAKER PROTECTS THE WIRE","01e-breaker-protects-wire"); while(e.MoveNext()) yield return null;
            Check(sheet.Highlighted==PlanMark.WireTable,"The wire-size table: 3.5 mm² gets 20 A");
            e=NextBeat(room,6.2f,"A BREAKER TOO BIG","01f-breaker-too-big"); while(e.MoveNext()) yield return null;
            Check(station.CurrentState!="none" && station.CurrentCarries("cbb-out") && station.PointerText.Contains("40 A"),"A 40 A breaker on 3.5 mm² wire: the current drawn through it");
            e=NextBeat(room,6.2f,"A CIRCUIT IN A PANEL","01g-circuit-in-panel"); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.PanelBreakers && station.PointerText=="RED · ON ITS BREAKER","Red on its own breaker");
            e=Seconds(4.4f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.PanelBars && station.PointerText=="GREEN · GROUND BAR","Then white on the neutral bar, green on the ground bar");
            e=Shot("01h-bars"); while(e.MoveNext()) yield return null;
            e=NextBeat(room,1.6f,"MAIN OFF, LOCKED, PROVED DEAD","01i-main-locked"); while(e.MoveNext()) yield return null;
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            Check(fixture.LockTarget.gameObject.activeInHierarchy,"The lock and tag on the main");
            e=Shot("01j-main-locked-out"); while(e.MoveNext()) yield return null;
            e=NextBeat(room,3.4f,"EVERYTHING YOU KNOW STILL COUNTS","01k-everything-counts"); while(e.MoveNext()) yield return null;
            Check(room.DialogueLine.Contains("Location 1") && room.DialogueLine.Contains("Location 4"),"Every earlier location's skills are named");
            e=Seconds(8.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Remember(room,"01l-plant-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("lock"),"Then the guide sets the lesson");
            Check(station.CurrentState=="none" && plant.LightsOn,"The drawing is put away and the room is as it was");
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;

            // The guide's clamp on circuit 3 in the wireway.
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardDemonstration && station.Zone==BoardZone.Panel && station.Clamped && station.BlackProbe==BoardPoint.BL && station.MeterDisplay=="13.8",
                "The clamp closes round circuit 3's red wire in the wireway: "+station.MeterDisplay+" A");
            {
                var v=room.ViewCamera.WorldToViewportPoint(station.Meter.ClampCentre);
                Check(v.z>0 && v.x>.05f && v.x<.95f && v.y>.18f && v.y<.92f,"The clamp is in view ("+v.ToString("F2")+")");
            }
            e=Shot("02-plant-clamp-circuit-3"); while(e.MoveNext()) yield return null;
            e=Seconds(7.0f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="C20 · CIRCUIT 3","Then its breaker's rating, C20");
            e=Shot("02b-plant-breaker-rating"); while(e.MoveNext()) yield return null;
            for(int i=0;i<1800 && session.Stage==TrainingStage.BoardDemonstration;i++) { ReadDemo(); yield return null; }
            Check(session.Stage==TrainingStage.BoardGuided && session.PanelLesson.ClampShown,"The clamp is shown; the learner's turn");

            // Main off, locked, the dead-front off, proved dead: by mouse.
            station.Focus(BoardZone.Panel);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera;
                bool Inside(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.03f && v.x<.94f && v.y>.14f && v.y<.94f; }
                Check(Inside(fixture.BreakerPosition) && Inside(fixture.LockoutStationPosition) && Inside(fixture.TrayCentre) && Inside(fixture.WirewayCentre),"The panel corner shows the main, the lockout station, the tray and the wireway");
            }
            e=Shot("03-plant-panel-corner"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Overview);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Shot("03a-plant-overview"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Panel);
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.BreakerPosition),()=>session.BoardState.Board.BreakerState==BreakerState.Off,"Clicking the main breaker switches it OFF"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(!plant.LightsOn && !plant.DehumidifierRunning,"The room's lights go out (the emergency light comes on) and the dehumidifier stops");
            e=Shot("04-plant-main-off"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.LockoutStationPosition),()=>session.BoardState.Board.LockedOut,"Clicking the lockout station puts the learner's lock and tag on the main"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(fixture.LockTarget.gameObject.activeInHierarchy && session.BoardState.EverLocked,"The lock and tag hang on the main breaker");
            var step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.RemoveOutlet && step.Outlet=='A',"The guide asks for the dead-front off");
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,fixture.MountScrew('A')),36,-ScrewCircle,ScrewSteps),()=>!session.BoardState.Board.DeadFrontOn,
                "Circling the dead-front's top screw counter-clockwise takes it off"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Mistakes.Count==0,"The dead-front comes off without touching anything live");
            e=Shot("05-plant-panel-open"); while(e.MoveNext()) yield return null;
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.ProveDead && step.Other==BoardPoint.Bus,"The guide asks to prove the bus dead");
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            Check(session.BoardState.IsolationVerified,"The meter reads 0.0 V: dead");

            // The breaker from the tray into circuit 5's slot, by mouse.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.MountBreaker && step.Slot=='A',"Next: the schedule's 20 A breaker into circuit 5's slot");
            station.SelectTool(-1); station.Focus(BoardZone.Panel);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="TAKE THE 20 A BREAKER","The guide's arrow is on the tray's 20 A breaker");
            e=Shot("06-plant-tray"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.TrayPosition(20)),()=>station.HeldBreaker==20,"Clicking the tray's 20 A breaker takes it"); while(e.MoveNext()) yield return null;
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.PanelBreakers && station.PointerText=="SNAP IT IN HERE","The camera moves in on the branch row; the arrow on the empty slot");
            e=Shot("06b-plant-empty-slot"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.SlotPosition('A')),()=>session.BoardState.Board.SlotRating('A')==20,"Clicking the empty slot snaps the 20 A breaker in"); while(e.MoveNext()) yield return null;
            Check(station.HeldBreaker==0 && session.BoardState.Mistakes.Count==0,"In, with no mistake");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Shot("06c-plant-breaker-in"); while(e.MoveNext()) yield return null;

            // The fan's red wire by mouse: strip it, pick it up, hook it onto the breaker's screw, tighten.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.Strip && step.Point==BoardPoint.ALine,"Next: strip the fan's red wire");
            station.SelectTool((int)BoardTool.Stripper);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera;
                bool Seen(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.06f && v.x<.94f && v.y>.18f && v.y<.92f; }
                Check(Seen(fixture.ScrewPosition(BoardPoint.AL)) && Seen(station.Fixture.WireEndPosition(BoardPoint.ALine)),"The breaker's screw and the wire's end are in view");
            }
            e=Shot("07-plant-fan-wire"); while(e.MoveNext()) yield return null;
            float full=MainBoardStation.StripScreenFraction*UnityEngine.Screen.height;
            e=Until(()=> { var at=Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.ALine)); var along=(Vector2)room.ViewCamera.WorldToScreenPoint(station.Fixture.WireEndPosition(BoardPoint.ALine)+station.Fixture.WireDirection(BoardPoint.ALine)*.03f)-at;
                    return Drag(at,at+along.normalized*full*.55f,10,"07b-plant-strip"); },
                ()=>session.BoardState.Board.End(BoardPoint.ALine).Strip==StripLength.Good,"Dragging the stripper strips the fan's red wire"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Pliers);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.ALine)),()=>station.Carried==BoardPoint.ALine,"Clicking the wire with the pliers picks it up"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),30,320,18,"07c-plant-hook"),
                ()=>session.BoardState.Board.TailAt(BoardPoint.AL)==BoardPoint.ALine,"Circling the breaker's screw hooks the wire onto it"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(()=>Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.AL)),30,ScrewCircle,ScrewSteps),()=>session.BoardState.Board.Tight(BoardPoint.AL),"Circling the screw with the screwdriver tightens it"); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Mistakes.Count==0,"No mistake so far");
            e=Shot("08-plant-first-wire"); while(e.MoveNext()) yield return null;

            // The rest by the guide's advice; the lock, circuit 5's handle and the clamp by mouse.
            for(int i=0;i<80 && session.Stage==TrainingStage.BoardGuided;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(step.Kind==BoardStepKind.Unlock) {
                    station.SelectTool(-1); station.Focus(BoardZone.Panel);
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    e=ClickUntil(()=>Screen(room.ViewCamera,fixture.LockTarget.position),()=>!session.BoardState.Board.LockedOut,"Clicking the lock takes it off"); while(e.MoveNext()) yield return null;
                    continue;
                }
                if(step.Kind==BoardStepKind.BranchOn) {
                    station.SelectTool(-1); station.Focus(BoardZone.Panel);
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    var slot=step.Slot;
                    e=ClickUntil(()=>Screen(room.ViewCamera,fixture.HandlePosition(slot)),()=>session.BoardState.Board.BranchOn(slot),"Clicking circuit "+(slot=='A' ? "5":"3")+"'s handle through the dead-front switches it ON"); while(e.MoveNext()) yield return null;
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    if(slot=='A') { Check(plant.FanRunning && plant.LightsOn,"The fan spins up; the room is lit"); e=Shot("09-plant-fan-on"); while(e.MoveNext()) yield return null; }
                    continue;
                }
                if(step.Kind==BoardStepKind.Clamp) {
                    station.SelectTool((int)BoardTool.Meter); station.SetMeterMode(MeterMode.Amps); station.Focus(BoardZone.Panel);
                    e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                    var at=fixture.ClampPosition(step.Point);
                    {
                        var v=room.ViewCamera.WorldToViewportPoint(at);
                        Check(v.z>0 && v.x>.3f && v.x<.92f && v.y>.2f && v.y<.88f,"On A~ the camera moves in on the wireway, right of the meter close-up ("+v.ToString("F2")+")");
                    }
                    e=Shot("10a-plant-clamp-ready"); while(e.MoveNext()) yield return null;
                    e=ClickUntil(()=>Screen(room.ViewCamera,at),()=>session.PanelLesson.Complete || session.Stage!=TrainingStage.BoardGuided,"Clicking circuit 5's red wire in the wireway closes the clamp round it and proves the job"); while(e.MoveNext()) yield return null;
                    e=Shot("10-plant-clamp-proves"); while(e.MoveNext()) yield return null;
                    continue;
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.IntroductionComplete;i++) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.PanelLesson.Complete && session.BoardState.Mistakes.Count==0,"The fan's circuit is in, with no mistake");
            // The recap line waits for the line before it to finish speaking.
            for(float end=Time.unscaledTime+30f;room.DialogueSpeaker!="ENGR. VOLT" && Time.unscaledTime<end;) yield return null;
            Check(room.DialogueSpeaker=="ENGR. VOLT" && !room.ResultsCardVisible,"Engr. Volt asks what was done, before the card");
            e=Shot("11a-plant-volt-asks"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("OFF, LOCKED, PROVED DEAD"),"What you did, 1: off, locked, proved dead");
            e=Shot("11b-recap-locked"); while(e.MoveNext()) yield return null;
            for(int beat=2;beat<=4;beat++) {
                e=NextBeat(room,2.0f,"WHAT YOU DID · "+beat,"11"+(char)('a'+beat)+"-recap-"+beat); while(e.MoveNext()) yield return null;
            }
            Check(station.Clamped && station.MeterDisplay=="7.20","The recap ends on the clamp reading the fan: "+station.MeterDisplay+" A");
            CaptureArt(room.ViewCamera,BoardAssessment.PwrIntroMissionId);
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="PANEL COMPLETE","Then the lesson card");
            e=Shot("12-plant-intro-complete"); while(e.MoveNext()) yield return null;
            Check(provider.GetLockState(BoardAssessment.PwrSoloMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.ArchibaldMissionId)==MissionLockState.Locked,
                "The solo job is now open, Archibald not yet");

            // ------------------------------------------------ Mission 2: the breaker that never trips, no help
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.PwrSoloMissionId && session.Stage==TrainingStage.Ready && station.OnPower,"Next mission: the breaker that never trips");
            Check(room.DialogueSpeaker=="ENGR. VOLT","Engr. Volt speaks first");
            e=Shot("13-plant-solo-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"13b-plant-solo-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment,"The solo job starts, no help");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            Check(!plant.DehumidifierRunning && plant.FanRunning,"The dehumidifier is stopped; the fan runs");
            e=Shot("14-plant-solo-start"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.Panel);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.PwrSoloMissionId);
            station.Focus(BoardZone.Overview);
            bool slotShot=false;
            for(int i=0;i<220 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.RemoveBreaker && !slotShot) {
                    slotShot=true; station.Focus(BoardZone.PanelBreakers);
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    Check(session.BoardState.Board.SlotRating('B')==0,"The 40 A breaker is out of circuit 3's slot");
                    e=Shot("14b-plant-40a-out"); while(e.MoveNext()) yield return null;
                }
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"Circuit 3 is fixed: passed with "+session.Result?.score+" HP");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="JOB DONE","The result card shows JOB DONE");
            Check(plant.DehumidifierRunning,"The dehumidifier runs again");
            e=Shot("15-plant-solo-result"); while(e.MoveNext()) yield return null;

            // ------------------------------------------------ Mission 3: Archibald the Arc
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.ArchibaldMissionId && session.Stage==TrainingStage.Ready,"Next mission: Archibald the Arc");
            Check(room.DialogueSpeaker=="ENGR. VOLT" && !room.DialogueLine.Contains("lock"),"Engr. Volt says what he saw, no advice");
            e=Shot("16-archibald-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("READ THE SCHEDULE"),"The guide reads the schedule first");
            e=NextBeat(room,4.2f,"ARCHIBALD'S TRICKS","16a-archibald-tricks"); while(e.MoveNext()) yield return null;
            e=NextBeat(room,7.2f,"OPEN AND LIVE","16b-open-and-live"); while(e.MoveNext()) yield return null;
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=Remember(room,"16c-archibald-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("Archibald"),"The guide names Archibald and sets the job");
            var cinematic=room.BoardCinematic;
            var reactions=new System.Collections.Generic.List<BossReaction>();
            room.ArchibaldPerformance.ReactionStarted+=reactions.Add;
            int voiced=room.ArchibaldPerformance.AudioPlaybackCount;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.ArchibaldEntrance && session.Stage==TrainingStage.Ready,"Start plays Archibald's entrance before the fight");
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            e=Shot("17a-archibald-panel-crackles"); while(e.MoveNext()) yield return null;
            e=Seconds(2.0f); while(e.MoveNext()) yield return null;
            Check(room.ArchibaldInRoom,"He grows out of the arc");
            e=Shot("17b-archibald-arrives"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="ARCHIBALD THE ARC","His name comes up");
            e=Shot("17c-archibald-title"); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.ArchibaldMissionId);
            Check(reactions.Contains(BossReaction.Entrance),"He arrives with his entrance");
            Check(CircuiTrain.UI.Audio.UiSoundDirector.Instance?.Muted==true || room.ArchibaldPerformance.AudioPlaybackCount>voiced,"His voice plays");
            for(float end=Time.unscaledTime+60f;cinematic.Active && Time.unscaledTime<end;) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && room.ArchibaldInRoom,"After his entrance the fight starts with Archibald in the room");
            Check(room.BossPortraitVisible && room.ArchibaldPortraitVisible,"His live portrait shows under his health bar");
            Check(!session.BoardState.Board.DeadFrontOn && session.BoardState.Board.Energized,"The panel is open and live");
            e=Shot("18-archibald-fight"); while(e.MoveNext()) yield return null;
            Check(MusicPlayer.Track=="arch" && MusicPlayer.Level>0 && MusicPlayer.Level<=MusicPlayer.Ceiling,"Archibald's fight has his own music: "+MusicPlayer.Track+" at "+MusicPlayer.Level.ToString("0.00"));
            reactions.Clear();
            bool clampShot=false;
            for(int i=0;i<260 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.Clamp && !clampShot) {
                    clampShot=true;
                    e=Seconds(.8f); while(e.MoveNext()) yield return null;
                    Check(session.BoardState.FoundOverload && station.MeterDisplay=="21.0","The clamp finds it: "+station.MeterDisplay+" A on a 20 A wire");
                    Check(!room.ToastShown.StartsWith("−"),"Nothing pops up in a boss fight");
                    e=Shot("19-archibald-clamp-finds-it"); while(e.MoveNext()) yield return null;
                }
            }
            Check(reactions.Contains(BossReaction.Hurt),"Each proved fix hurts him");
            for(int i=0;i<400 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"Archibald passed with "+session.Result?.score+" HP");
            for(float end=Time.unscaledTime+4f;cinematic.Current!=MainBoardCinematic.Kind.ArchibaldVictory && Time.unscaledTime<end;) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.ArchibaldVictory && !room.ResultsCardVisible,"His defeat plays before the result card");
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            e=Shot("20a-archibald-jolted"); while(e.MoveNext()) yield return null;
            e=Seconds(3.4f); while(e.MoveNext()) yield return null;
            Check(room.ArchibaldPerformance.Fade>.3f,"He sputters and goes out");
            e=Shot("20b-archibald-going-out"); while(e.MoveNext()) yield return null;
            e=Seconds(3.0f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="ARCHIBALD THE ARC DEFEATED" && cinematic.ArchibaldGone,"He is gone: ARCHIBALD THE ARC DEFEATED");
            e=Shot("20c-plant-safe"); while(e.MoveNext()) yield return null;
            // The ending plays once, the first time.
            for(float end=Time.unscaledTime+6f;cinematic.Current!=MainBoardCinematic.Kind.Ending && Time.unscaledTime<end;) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.Ending,"Then the campaign's ending");
            e=Seconds(5.5f); while(e.MoveNext()) yield return null;
            Check(cinematic.Caption.Contains("memory"),"The memory comes back: "+cinematic.Caption);
            e=Shot("21a-ending-memory"); while(e.MoveNext()) yield return null;
            e=Seconds(11.5f); while(e.MoveNext()) yield return null;
            Check(cinematic.Caption.StartsWith("OHMAR:"),"Manong Ohmar speaks in his garage: "+cinematic.Caption);
            e=Shot("21b-ending-ohmar"); while(e.MoveNext()) yield return null;
            Check(MusicPlayer.Track=="ending" && MusicPlayer.Level>0 && MusicPlayer.Level<=MusicPlayer.Ceiling,"The ending plays its own music: "+MusicPlayer.Track+" at "+MusicPlayer.Level.ToString("0.00"));
            e=Seconds(9.0f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="CAMPAIGN COMPLETE","CAMPAIGN COMPLETE");
            e=Shot("21c-campaign-complete"); while(e.MoveNext()) yield return null;
            for(float end=Time.unscaledTime+60f;(cinematic.Active || !room.ResultsCardVisible) && Time.unscaledTime<end;) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="ARCHIBALD THE ARC DEFEATED","The result card says ARCHIBALD THE ARC DEFEATED");
            Check(!room.ArchibaldInRoom,"He stays gone after his defeat");
            Log("Archibald's card: "+string.Join(" / ",room.ResultsRows));
            foreach(var id in new[]{BoardAssessment.PwrIntroMissionId,BoardAssessment.PwrSoloMissionId,BoardAssessment.ArchibaldMissionId})
                Check(provider.GetLockState(id)==MissionLockState.Completed,id+" shows as completed");
            e=Shot("22-archibald-result"); while(e.MoveNext()) yield return null;
            // Back to the missions: nothing of Archibald plays behind the menus.
            cinematic.ResetArchibald(); plantRoom.Boss.SetActive(true);
            e=Press(room,"Back to missions"); while(e.MoveNext()) yield return null;
            while(flow.IsTransitioning) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(flow.CurrentScreenId!=ScreenId.Training && !plantRoom.Boss.activeInHierarchy,"Back to the missions: Archibald is put away, his voice and sparks with him");
            e=MapTour(); while(e.MoveNext()) yield return null;
            completed=true;
        }
        /// <summary>Where a location's painted building is on screen, in pixels from the bottom left.</summary>
        static Rect BuildingOnScreen(CircuiTrain.UI.Map.MapLocationNode node)
        {
            var canvas=node.GetComponentInParent<Canvas>().rootCanvas;
            var art=node.Marker.VisibleRectIn(canvas.transform);
            Vector2 low=canvas.transform.TransformPoint(art.min), high=canvas.transform.TransformPoint(art.max);
            return Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        }
        static readonly string[] MapLocations={"loc-training-academy","loc-residential-house","loc-school-building","loc-industrial-factory","loc-power-plant"};
        /// <summary>No location on the map is shown locked.</summary>
        static bool AllOpen(CircuiTrain.UI.Map.MapWorldController world) =>
            MapLocations.All(id=>world.NodeFor(id)!=null && world.NodeFor(id).State!=CircuiTrain.UI.Map.MapLocationNode.NodeState.Locked);
        /// <summary>
        /// Back on the map after Archibald's first defeat: the last location's "cleared" moment, and
        /// every location open (this learner cleared Locations 1 to 4 without seeing the map, and no
        /// old reveal plays for them). Each location opened by the player shows its whole building.
        /// Then Revvy beaten a second time: "defeated again" on the map, nothing new unlocked, nothing locked.
        /// </summary>
        static IEnumerator MapTour()
        {
            var map=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.Screens.MissionMapScreen>();
            for(float until=Time.unscaledTime+10;Time.unscaledTime<until && (map==null || !map.isActiveAndEnabled);) { yield return null; map=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.Screens.MissionMapScreen>(); }
            if(map==null) { Check(false,"The map shows after the campaign"); yield break; }
            var world=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.Map.MapWorldController>();
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            var session=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>().Training;
            string revealedBefore=map.LastRevealedLocation;
            for(float until=Time.unscaledTime+4;Time.unscaledTime<until && !map.RevealPlaying;) yield return null;
            Check(map.RevealPlaying,"Back on the map after Archibald, the last location's moment plays");
            var e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(map.LastMomentTitle=="POWER PLANT" && map.LastRevealedLocation==revealedBefore,"The power plant: LOCATION 5 CLEARED, the campaign complete, no unlock reveal");
            Check(AllOpen(world),"No location is shown locked while it plays");
            e=Shot("23-map-campaign-cleared"); while(e.MoveNext()) yield return null;
            for(float until=Time.unscaledTime+12;Time.unscaledTime<until && map.RevealPlaying;) yield return null;
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            Check(!map.RevealPlaying && AllOpen(world),"Then every location is open on the map");
            e=Shot("23-map-all-cleared"); while(e.MoveNext()) yield return null;
            // Back again: nothing replays.
            flow.GoTo(ScreenId.Dashboard); while(flow.IsTransitioning) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            flow.GoTo(ScreenId.MissionSelect); while(flow.IsTransitioning) yield return null;
            for(float until=Time.unscaledTime+3;Time.unscaledTime<until && !map.RevealPlaying;) yield return null;
            Check(!map.RevealPlaying && AllOpen(world),"Visiting the map again replays nothing and locks nothing");
            foreach(var (id,shot) in new[]{("loc-school-building","23a-map-school"),("loc-industrial-factory","23b-map-factory"),("loc-power-plant","23c-map-plant"),("loc-residential-house","23d-map-house"),("loc-training-academy","23e-map-workshop")}) {
                var node=world.NodeFor(id);
                if(node==null) { Check(false,"The map has "+id); continue; }
                world.SetPadFocus(node); world.ActivatePadFocus();
                e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                var r=BuildingOnScreen(node);
                Log(id+" opened: building "+r.min+" to "+r.max+" of "+UnityEngine.Screen.width+"x"+UnityEngine.Screen.height);
                Check(r.yMax<=UnityEngine.Screen.height*.97f && r.yMin>=0 && r.xMin>=0 && r.xMax<=UnityEngine.Screen.width,"Opening "+id+" on the map shows its whole building, roof and all");
                e=Shot(shot); while(e.MoveNext()) yield return null;
                map.ClosePopup();
                e=Seconds(.9f); while(e.MoveNext()) yield return null;
            }
            // Revvy beaten a second time.
            session.SelectMission(BoardAssessment.RevvyMissionId); session.Begin();
            SolveRecorded(session,()=>session.Stage==TrainingStage.Assessment);
            Check(session.Result!=null && session.Result.outcome==AttemptOutcome.Passed && !session.ResultFirstPass,"Revvy beaten again: a pass, not the first");
            flow.GoTo(ScreenId.Dashboard); while(flow.IsTransitioning) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            flow.GoTo(ScreenId.MissionSelect); while(flow.IsTransitioning) yield return null;
            for(float until=Time.unscaledTime+4;Time.unscaledTime<until && !map.RevealPlaying;) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(map.LastMomentTitle=="REVVY DEFEATED AGAIN" && map.LastRevealedLocation==revealedBefore,"Back on the map: REVVY DEFEATED AGAIN, and no new location unlocked");
            Check(AllOpen(world),"Nothing is locked for it");
            e=Shot("24-map-revvy-again"); while(e.MoveNext()) yield return null;
            for(float until=Time.unscaledTime+12;Time.unscaledTime<until && map.RevealPlaying;) yield return null;
            flow.GoTo(ScreenId.Dashboard); while(flow.IsTransitioning) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            flow.GoTo(ScreenId.MissionSelect); while(flow.IsTransitioning) yield return null;
            for(float until=Time.unscaledTime+3;Time.unscaledTime<until && !map.RevealPlaying;) yield return null;
            Check(!map.RevealPlaying,"It shows once: the next visit is quiet");
        }
    }
}
