using System;
using System.Collections;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Data;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Opt-in walkthrough of Location 3 in the real Main scene. Locations 1 and 2 are cleared through
    /// the same recorded board API, then the bonding introduction, the solo job and The Floater are
    /// played in the school's computer lab: synthetic mouse gestures for the new hands-on work
    /// (circling a coupling's setscrew and a strap's screw, stripping the green jumper, hooking it
    /// onto the box's green screw) and the station's own actions for the rest. Screenshots go to
    /// Docs/Validation/LabPlayMode/. Request file: Temp/circuitrain-lab-playmode.request.
    /// </summary>
    public static partial class MainBoardPlayMode
    {
        const string LabRequest="Temp/circuitrain-lab-playmode.request";
        const string LabFlag="CircuiTrain.BoardSmoke.Lab";
        static bool LabRun => SessionState.GetBool(LabFlag,false);

        [MenuItem("CircuiTrain/Training/Run Location 3 Lab Walkthrough")]
        public static void RunLab()
        {
            SessionState.SetBool(LabFlag,true);
            try { Run(); } catch { SessionState.SetBool(LabFlag,false); throw; }
        }

        /// <summary>Clears Location 2 for the learner through the recorded actions the station's gestures send.</summary>
        static void ClearLocationTwo(IHubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.ResIntroMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            for(int part=0;part<2;part++) { SolveRecorded(session,()=>session.Stage==TrainingStage.BoardGuided); session.BoardDemonstrationCompleted(); }
            Check(session.OutletLesson.Complete,"Location 2: Outlet basics recorded");
            foreach(var mission in new[]{BoardAssessment.ResSoloMissionId,BoardAssessment.RevvyMissionId}) {
                session.SelectMission(mission); session.Begin();
                SolveRecorded(session,()=>session.Stage==TrainingStage.Assessment);
                Check(session.Result!=null && session.Result.outcome==AttemptOutcome.Passed,"Location 2: "+mission+" passed");
            }
        }

        /// <summary>
        /// A job's bond test done the way a player does it, by mouse: a click puts the black probe on the
        /// ground bar in the panel, right click steps out to the whole wall with the meter still in hand
        /// and the probe still on, and a click on the part across the room puts the red probe there
        /// (straight away, or after zooming in on it).
        /// </summary>
        static IEnumerator ProbeAcrossTheRoom(MainBoardStation station,MainWorkshopExperience room,BoardStep step)
        {
            var fixture=station.HouseFixture;
            station.SelectTool((int)BoardTool.Meter); station.SetMeterMode(MeterMode.Ohms); station.Focus(BoardZone.Panel);
            var e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.TerminalPosition(step.Point)),()=>station.BlackProbe==step.Point,
                "In the panel, a click puts the black probe on the "+step.Point); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>new Vector2(UnityEngine.Screen.width*.5f,UnityEngine.Screen.height*.5f),()=>station.Zone==BoardZone.Overview,
                "In a job, right click with a probe on steps back to the whole wall",true); while(e.MoveNext()) yield return null;
            Check(station.SelectedTool==(int)BoardTool.Meter && station.BlackProbe==step.Point,"The meter stays in hand and the black probe stays on the "+step.Point);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,fixture.TerminalPosition(step.Other)),()=>station.RedProbe==step.Other || station.Zone!=BoardZone.Overview,
                "From the whole wall, a click on the "+step.Other+" across the room goes to it"); while(e.MoveNext()) yield return null;
            if(station.RedProbe!=step.Other) {
                e=Seconds(1.3f); while(e.MoveNext()) yield return null;
                e=ClickUntil(()=>Screen(room.ViewCamera,fixture.TerminalPosition(step.Other)),()=>station.RedProbe==step.Other,
                    "Zoomed in on it, a click puts the red probe on the "+step.Other); while(e.MoveNext()) yield return null;
            }
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(station.BlackProbe==step.Point && station.RedProbe==step.Other && station.MeterDisplay.Length>0,
                "Both probes on, across the room: the meter reads "+station.MeterDisplay+" ("+station.Zone+")");
            e=Shot("15b-lab-solo-probe-across"); while(e.MoveNext()) yield return null;
        }

        static IEnumerator ExerciseLab()
        {
            var provider=UnityEngine.Object.FindAnyObjectByType<ProductionTrainingProvider>();
            Check(provider!=null && string.IsNullOrEmpty(provider.StartupError),"Main's durable training provider started");
            var session=provider.Training;
            var flow=UnityEngine.Object.FindAnyObjectByType<ScreenFlowController>();
            while(flow.IsTransitioning) yield return null;
            string code="LAB-SMOKE-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            provider.RegisterAccount("Internal","Lab",code,code+"@example.invalid","internal-smoke-password");
            Check(provider.LoginAccount(code,"internal-smoke-password"),"Internal account signs in");
            Check(provider.GetLockState(BoardAssessment.SchIntroMissionId)==MissionLockState.Locked,"Location 3 is locked for a new learner");
            ClearLocationOne(session);
            ClearLocationTwo(session);
            Check(provider.GetLockState(BoardAssessment.SchIntroMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.SchSoloMissionId)==MissionLockState.Locked
                && provider.GetLockState(BoardAssessment.FloaterMissionId)==MissionLockState.Locked,"After Revvy, only the bonding introduction is open");
            var labRoom=ResidentialHouse.Find(true); var lab=labRoom.GetComponent<SchoolLab>();
            Check(labRoom!=null && lab!=null && lab.Computers!=null && lab.Computers.Count==13,"Main has the school's computer lab with its 13 PCs");

            // ------------------------------------------------ Mission 1: Bonding the lab box
            session.SelectMission(BoardAssessment.SchIntroMissionId);
            flow.GoTo(ScreenId.Training,ScreenContext.ForMission(BoardAssessment.SchIntroMissionId,"loc-school-building"));
            while(flow.IsTransitioning) yield return null;
            var room=UnityEngine.Object.FindAnyObjectByType<MainWorkshopExperience>();
            var station=room.BoardStation;
            var e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Orientation && station.Active && station.OnLab && station.HouseFixture!=null && station.HouseFixture.Built,"The introduction opens in the lab, on its wall");
            Check(room.ViewCamera.transform.position.x>labRoom.transform.position.x-5,"The camera is in the computer lab");
            Check(room.MissionTitle.Contains("BONDING THE LAB BOX"),"The header names the mission: "+room.MissionTitle);
            Check(room.DialogueSpeaker=="MA'AM AMPARO" && !room.DialogueLine.Contains("breaker") && !room.DialogueLine.Contains("prove"),"Ma'am Amparo speaks first, as the teacher, with no wiring advice");
            Check(lab.Computers.Powered,"The lab's PCs are running");
            e=Shot("01-lab-orientation"); while(e.MoveNext()) yield return null;
            CaptureRoom(room.ViewCamera,3);
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // The guide shows the lab's wiring on the wall itself before the work starts, the problem first.
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="WHAT THE STUDENT FELT" && station.CurrentState=="live","First the problem: a scrape makes the floating box live, nothing trips");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="shock" && station.CurrentCarries("hand") && station.CurrentCarries("feet") && !station.CurrentCarries("coupling-2"),
                "A hand on the floating box carries the current to the floor: what the student felt");
            e=Shot("01a-lab-student-tingle"); while(e.MoveNext()) yield return null;
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // The lab's plan: each symbol, then the real part it stands for.
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            var labPlan=station.HouseFixture.Plan;
            Check(labPlan!=null && labPlan.IsLab && room.ExplanationHeading=="READ THE PLAN" && station.Zone==BoardZone.Plan && labPlan.Highlighted==PlanMark.Panel,"The lab's plan: the panelboard and its ground");
            e=Shot("01b-lab-plan"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Panel && station.PointerText=="GROUND BAR","Then the real ground bar");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(labPlan.Highlighted==PlanMark.JunctionBox,"The junction box symbol");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.LabRunPanel && station.PointerText=="JUNCTION BOX","Then the real junction box");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(labPlan.Highlighted==PlanMark.Conduit,"The EMT run, the ground path");
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            Check(labPlan.Highlighted==PlanMark.BondDetail,"Detail A: the bonding jumper");
            e=Shot("01b2-lab-plan-detail"); while(e.MoveNext()) yield return null;
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(.5f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="THE GROUND PATH" && station.PointerText=="GROUND BAR" && station.Zone==BoardZone.Panel && station.CurrentTraced>=1,
                "The ground path starts at the ground bar in the panel");
            e=Shot("01c-lab-path-bar"); while(e.MoveNext()) yield return null;
            e=Seconds(5.3f); while(e.MoveNext()) yield return null;
            Log("Ground path so far: traced "+station.CurrentTraced+" zone "+station.Zone+" pointer "+station.PointerText);
            Check(station.CurrentTraced>=5 && station.Zone==BoardZone.LabBox && station.PointerText=="BOX GREEN SCREW","Piece by piece along the pipe, its couplings and boxes, into the outlet box");
            e=Shot("01d-lab-path-box"); while(e.MoveNext()) yield return null;
            e=Seconds(3.4f); while(e.MoveNext()) yield return null;
            int whole=station.CurrentTraced;
            Check(whole>=8 && station.Zone==BoardZone.Overview && !station.PointerVisible,"The whole ground path, from the ground bar to the outlet's green screw ("+whole+" pieces)");
            e=Shot("01e-lab-path-whole"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(2.1f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="short" && station.CurrentCarries("nick") && station.CurrentCarries("coupling-2") && station.CurrentCarries("panel-connector"),
                "A scrape on a bonded box: the current rushes down the conduit to the ground bar");
            e=Shot("01f-lab-good-bond"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(!lab.Computers.Powered,"The breaker trips, and every PC in the lab goes dark");
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            int loose=station.CurrentTraced;
            Check(room.ExplanationHeading=="WHERE IT BREAKS · THE COUPLING" && station.PointerText=="GROUND STOPS HERE" && loose>=1 && loose<whole,
                "Up close on the coupling: the green line stops at its loose setscrew ("+loose+" pieces)");
            {
                var v=room.ViewCamera.WorldToViewportPoint(station.Fixture.TerminalPosition(BoardPoint.Coupling2));
                Check(v.z>0 && v.z<.4f && v.x>.15f && v.x<.85f && v.y>.25f && v.y<.9f,"The coupling fills the close look, above the dialogue ("+v.ToString("F2")+")");
            }
            e=Shot("01g-lab-coupling-loose"); while(e.MoveNext()) yield return null;
            e=Seconds(3.0f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="SCREW BITES · GROUND PASSES" && station.CurrentTraced==whole,"The setscrew turns in and bites: the ground passes on to the outlet");
            e=Shot("01h-lab-coupling-tight"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading=="WHERE IT BREAKS · THE JUMPER" && station.Zone==BoardZone.LabBox && station.PointerText=="JUMPER NOT LANDED" && station.CurrentTraced<whole,
                "In the open box: the jumper lies loose, the green line stops at the box");
            e=Shot("01i-lab-jumper-loose"); while(e.MoveNext()) yield return null;
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(station.PointerText=="JUMPER LANDED · GROUNDED" && station.CurrentTraced==whole,"The jumper lands on the box's green screw: the outlet's ground is joined");
            e=Shot("01j-lab-jumper-landed"); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.SchIntroMissionId);
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="none" && lab.Computers.Powered,"The drawing is put away and the lab's PCs run again");
            e=Remember(room,"01k-lab-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("prove the outlet dead"),"Then the guide sets the lesson");
            e=Shot("01b-lab-guide"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BoardGuided && !session.BondLesson.BondShown,"Start: first make it safe");
            {
                Check(session.BoardAct(TrainingAction.BoardBreaker,"breaker","off") && session.BoardState.Board.BreakerState==BreakerState.Off,"One step in: the lab breaker is off");
                room.OpenPauseMenu();
                e=Seconds(.4f); while(e.MoveNext()) yield return null;
                Check(FindButton(room,"Retry")!=null,"The pause menu offers Retry in the introduction");
                e=Shot("01l-lab-pause-retry"); while(e.MoveNext()) yield return null;
                e=Press(room,"Retry"); while(e.MoveNext()) yield return null;
                e=Seconds(.3f); while(e.MoveNext()) yield return null;
                var confirm=room.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b=>b.name=="Retry" && b.transform.parent!=null && b.transform.parent.name=="Detail" && b.IsInteractable());
                Check(confirm!=null,"Retry asks first");
                confirm?.onClick.Invoke();
                e=Seconds(.6f); while(e.MoveNext()) yield return null;
                Check(session.Stage==TrainingStage.Orientation && session.BondLesson.Started && session.BoardState.Board.BreakerState==BreakerState.On
                    && !session.ReplayingBond,"Retry: back to the beginning of the recorded lesson, the board as it started");
                // Back through the welcome and the explanation, as a reader who keeps up.
                for(float until=Time.unscaledTime+120;Time.unscaledTime<until && !room.StepsCardVisible;) {
                    var next=FindButton(room,"Next"); if(next!=null) next.onClick.Invoke();
                    yield return null;
                }
                e=Remember(room,"01m-lab-retry-remember"); while(e.MoveNext()) yield return null;
                e=Press(room,"Start"); while(e.MoveNext()) yield return null;
                Check(session.Stage==TrainingStage.BoardGuided && !session.BondLesson.BondShown && session.BoardState.Board.BreakerState==BreakerState.On,"Start again: the lesson from its first step");
            }
            station.Focus(BoardZone.Overview);
            e=Seconds(1.5f); while(e.MoveNext()) yield return null;
            {
                var cam=room.ViewCamera; var fixture=station.HouseFixture;
                bool Inside(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.03f && v.x<.88f && v.y>.14f && v.y<.9f; }
                Log("Lab overview: breaker "+cam.WorldToViewportPoint(fixture.BreakerPosition).ToString("F2")+" junction "+cam.WorldToViewportPoint(fixture.JunctionCentre).ToString("F2")
                    +" outlet box "+cam.WorldToViewportPoint(fixture.OutletBoxCentre).ToString("F2")+" camera "+cam.transform.position.ToString("F2"));
                Check(Inside(fixture.BreakerPosition) && Inside(fixture.GroundBarCentre) && Inside(fixture.JunctionCentre) && Inside(fixture.OutletBoxCentre),
                    "The overview shows the panel, its ground bar, the junction box and the outlet box, clear of the HUD");
            }
            e=Shot("02-lab-overview"); while(e.MoveNext()) yield return null;
            // The plan on the wall can be read any time: click it, then step back.
            e=ClickUntil(()=>Screen(room.ViewCamera,station.HouseFixture.Plan.Centre),()=>station.Zone==BoardZone.Plan,"Clicking the plan on the wall opens a close look at it"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            {
                var v=room.ViewCamera.WorldToViewportPoint(station.HouseFixture.Plan.Centre);
                Check(v.z>0 && v.x>.3f && v.x<.7f && v.y>.4f && v.y<.85f,"The plan fills the close look, above the dialogue ("+v.ToString("F2")+")");
            }
            e=Shot("02b-lab-plan-close"); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>new Vector2(UnityEngine.Screen.width*.5f,UnityEngine.Screen.height*.5f),()=>station.Zone==BoardZone.Overview,"Right click steps back from the plan",true); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.BreakerPosition),()=>session.BoardState.Board.BreakerState==BreakerState.Off,"Clicking the lab breaker switches the lab outlets OFF"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            Check(!lab.Computers.Powered,"With the lab breaker off, every PC in the lab goes dark");
            e=Shot("03-lab-breaker-off"); while(e.MoveNext()) yield return null;
            var step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.ProveDead && !WiringBoard.IsTail(step.Point),"The guide asks to prove it dead through the outlet's slots");
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            Check(session.BoardState.IsolationVerified,"The meter reads 0.0 V across the slots: dead");

            // The guide's bond test on the learner's own wall.
            for(int i=0;i<120 && session.Stage!=TrainingStage.BoardDemonstration;i++) yield return null;
            Check(session.Stage==TrainingStage.BoardDemonstration,"Isolated and proven dead: the bond test is shown");
            e=Seconds(3f); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.Panel && station.BlackProbe==BoardPoint.GroundBar,"The black probe goes on the ground bar");
            e=Shot("04-lab-demo-ground-bar"); while(e.MoveNext()) yield return null;
            e=Seconds(4.5f); while(e.MoveNext()) yield return null;
            Check(station.RedProbe==BoardPoint.Box1 && station.MeterDisplay=="0.2" && station.CurrentTraced>=2,"The junction box: about 0 Ω, bonded, the test current drawn to it");
            e=Shot("04b-lab-demo-junction-bonded"); while(e.MoveNext()) yield return null;
            e=Seconds(6f); while(e.MoveNext()) yield return null;
            Check(station.RedProbe==BoardPoint.Box2 && station.MeterDisplay==WiringBoard.OpenDisplay && station.CurrentTraced>=2 && station.CurrentTraced<whole,
                "The outlet box: OL, it floats; the test current stops short of it");
            e=Shot("04c-lab-demo-outlet-box-floats"); while(e.MoveNext()) yield return null;
            e=Seconds(6.5f); while(e.MoveNext()) yield return null;
            Check(station.PointerVisible && station.PointerText=="LOOSE SETSCREW","The arrow shows the loose coupling");
            e=Shot("04d-lab-demo-loose-coupling"); while(e.MoveNext()) yield return null;
            for(int i=0;i<1600 && session.Stage==TrainingStage.BoardDemonstration;i++) { ReadDemo(); yield return null; }
            Check(session.Stage==TrainingStage.BoardGuided && session.BondLesson.BondShown && session.BoardState.FoundBreak,"The bond test is shown; the learner's turn");
            e=Frames(3); while(e.MoveNext()) yield return null;
            int broken=station.CurrentTraced;
            Check(broken>=2 && broken<whole,"While the learner works, the green line shows how far the ground reaches ("+broken+")");

            // The strap and the coupling, by mouse: the screwdriver circled clockwise on each screw.
            foreach(var (fitting,shot) in new[]{(BoardPoint.Strap2,"05-lab-strap"),(BoardPoint.Coupling2,"06-lab-coupling")}) {
                step=BoardCoach.Next(session.BoardState);
                Check(step.Kind==BoardStepKind.Tighten && step.Point==fitting,"The guide's next step: tighten "+fitting);
                station.SelectTool((int)BoardTool.Screwdriver);
                e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                Check(station.Zone==BoardZone.LabRunOutlet,"The camera turns to the run beside the outlet box");
                {
                    var cam=room.ViewCamera; var v=cam.WorldToViewportPoint(station.Fixture.TerminalPosition(fitting));
                    Log(fitting+" in view at "+v.ToString("F2"));
                    Check(v.z>0 && v.x>.08f && v.x<.88f && v.y>.2f && v.y<.88f,"Its screw is in view, clear of the HUD");
                }
                e=Until(()=>Circle(Screen(room.ViewCamera,station.Fixture.TerminalPosition(fitting)),36,ScrewCircle,ScrewSteps,shot),()=>session.BoardState.Board.Tight(fitting),
                    "Circling the "+fitting+" screw clockwise tightens it"); while(e.MoveNext()) yield return null;
            }
            Check(session.BoardState.Analysis.LooseFittings.Count==0 && session.BoardState.Mistakes.Count==0,"Every coupling and strap is tight, no mistake");
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(station.CurrentTraced>broken && station.CurrentTraced<whole,"With the coupling tight the green line reaches the outlet box ("+station.CurrentTraced+")");
            // Into the box: the outlet out, the jumper stripped, hooked on the box's green screw and tightened.
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.RemoveOutlet,"Next: take the outlet out of its box");
            e=StationStep(station,step); while(e.MoveNext()) yield return null;
            step=BoardCoach.Next(session.BoardState);
            Check(step.Kind==BoardStepKind.Strip && step.Point==BoardPoint.BondJumper,"Next: strip the green jumper's free end");
            station.SelectTool((int)BoardTool.Stripper);
            // The camera first stays on the finished step, then turns to the next.
            e=Seconds(1.3f+MainBoardStation.StepCameraHold); while(e.MoveNext()) yield return null;
            Check(station.Zone==BoardZone.LabBox,"The camera looks into the open box");
            {
                var cam=room.ViewCamera;
                bool Seen(Vector3 w) { var v=cam.WorldToViewportPoint(w); return v.z>0 && v.x>.1f && v.x<.9f && v.y>.18f && v.y<.9f; }
                var bond=station.HouseFixture.ScrewPosition(BoardPoint.BondScrew); var green=station.HouseFixture.ScrewPosition(BoardPoint.AG);
                Log("Box view: bond screw "+cam.WorldToViewportPoint(bond).ToString("F2")+" outlet green "+cam.WorldToViewportPoint(green).ToString("F2"));
                Check(Seen(bond) && Seen(green) && Seen(station.Fixture.WireEndPosition(BoardPoint.BondJumper)),"Both green screws and the jumper's end are in view");
                // Nothing stands between the camera and the box's green screw.
                var ray=new Ray(cam.transform.position,(bond-cam.transform.position).normalized);
                bool blocked=Physics.Raycast(ray,out var hit,Vector3.Distance(cam.transform.position,bond)-.012f) && !hit.collider.transform.IsChildOf(station.HouseFixture.transform);
                Check(!blocked,"Nothing hides the box's green screw");
            }
            e=Shot("07-lab-open-box"); while(e.MoveNext()) yield return null;
            float full=MainBoardStation.StripScreenFraction*UnityEngine.Screen.height;
            e=Until(()=> { var at=Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.BondJumper)); var along=(Vector2)room.ViewCamera.WorldToScreenPoint(station.Fixture.WireEndPosition(BoardPoint.BondJumper)+station.Fixture.WireDirection(BoardPoint.BondJumper)*.03f)-at;
                    return Drag(at,at+along.normalized*full*.55f,10,"08-lab-strip-jumper"); },
                ()=>session.BoardState.Board.End(BoardPoint.BondJumper).Strip==StripLength.Good,"Dragging the stripper strips the jumper's end"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Pliers);
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=ClickUntil(()=>Screen(room.ViewCamera,station.Fixture.WireEndPosition(BoardPoint.BondJumper)),()=>station.Carried==BoardPoint.BondJumper,"Clicking the jumper with the pliers picks it up"); while(e.MoveNext()) yield return null;
            station.Focus(BoardZone.LabBox);
            e=Seconds(.9f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.BondScrew)),36,320,18,"09-lab-hook-jumper"),
                ()=>session.BoardState.Board.TailAt(BoardPoint.BondScrew)==BoardPoint.BondJumper,"Circling the box's green screw hooks the jumper onto it"); while(e.MoveNext()) yield return null;
            station.SelectTool((int)BoardTool.Screwdriver);
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Until(()=>Circle(Screen(room.ViewCamera,station.Fixture.TerminalPosition(BoardPoint.BondScrew)),36,ScrewCircle,ScrewSteps),()=>session.BoardState.Board.Tight(BoardPoint.BondScrew),
                "Circling the box's green screw with the screwdriver tightens it"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            Check(session.BoardState.Analysis.BondingClean,"Every metal part is bonded again");
            Check(station.CurrentTraced==whole,"The green line now runs all the way to the outlet's green screw");
            e=Shot("10-lab-jumper-landed"); while(e.MoveNext()) yield return null;
            // The rest by the guide's advice: fit the outlet, prove every bond, power the lab.
            int tests=0;
            for(int i=0;i<40 && session.Stage==TrainingStage.BoardGuided;i++) {
                step=BoardCoach.Next(session.BoardState);
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.TestBond && tests++==1) {
                    e=Seconds(.9f); while(e.MoveNext()) yield return null;
                    Check(station.MeterDisplay=="0.2" && station.MeterInsetVisible,"The outlet box now reads about 0 Ω to the ground bar, the meter up close");
                    e=Shot("11-lab-bond-proved"); while(e.MoveNext()) yield return null;
                }
                if(step.Kind==BoardStepKind.BreakerOn) {
                    e=Seconds(.6f); while(e.MoveNext()) yield return null;
                    Check(lab.Computers.Powered,"Power back: every PC in the lab boots");
                    e=Shot("12-lab-pcs-boot"); while(e.MoveNext()) yield return null;
                }
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.IntroductionComplete;i++) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.BondLesson.Complete && session.BoardState.Mistakes.Count==0,"Bonding the lab box complete, with no mistake");
            // Before the card, the recap: what the learner did, on their own finished wall. It waits for the line before it to finish speaking.
            for(float end=Time.unscaledTime+30f;room.DialogueSpeaker!="MA'AM AMPARO" && Time.unscaledTime<end;) yield return null;
            Check(room.DialogueSpeaker=="MA'AM AMPARO" && !room.ResultsCardVisible,"Ma'am Amparo asks what was changed, before the card");
            e=Shot("13a-lab-amparo-asks"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("SAFE FIRST") && station.PointerText=="LAB BREAKER OFF","What you did, 1: safe first");
            e=Shot("13b-recap-safe-first"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("THE COUPLING AND THE STRAP") && station.PointerText=="TIGHT · GROUND PASSES" && station.CurrentTraced==whole,"What you did, 2: the coupling and the strap");
            e=Shot("13c-recap-coupling"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("THE JUMPER") && station.Zone==BoardZone.LabBox && station.PointerText=="JUMPER LANDED","What you did, 3: the jumper landed");
            e=Shot("13d-recap-jumper"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(9.6f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("PROVED") && station.CurrentTraced==whole && station.Zone==BoardZone.Overview,"What you did, 4: the whole ground path the learner's work made");
            e=Shot("13e-recap-path"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(2.1f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="short" && station.CurrentCarries("nick") && station.CurrentCarries("panel-connector"),"The tingle is gone: the same scrape now races down the ground path");
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(!lab.Computers.Powered,"... and the breaker trips at once");
            e=Shot("13f-recap-trips"); while(e.MoveNext()) yield return null;
            e=Seconds(.6f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="BONDING COMPLETE" && lab.Computers.Powered,"Then the lesson card, the lab powered again");
            e=Shot("13-lab-intro-complete"); while(e.MoveNext()) yield return null;
            Check(session.BoardMissionCleared(BoardAssessment.SchIntroMissionId),"The introduction is recorded as cleared");
            Check(provider.GetLockState(BoardAssessment.SchSoloMissionId)==MissionLockState.Unlocked && provider.GetLockState(BoardAssessment.FloaterMissionId)==MissionLockState.Locked,
                "The solo job is now open, The Floater not yet");

            // ------------------------------------------------ Mission 2: the lab outlet, no help
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.SchSoloMissionId && session.Stage==TrainingStage.Ready && station.OnLab,"Next mission: the lab outlet");
            Check(room.DialogueSpeaker=="MA'AM AMPARO","The teacher speaks first");
            e=Shot("14-lab-solo-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Remember(room,"14b-lab-solo-remember"); while(e.MoveNext()) yield return null;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment,"The solo job starts, no help");
            e=Seconds(1f); while(e.MoveNext()) yield return null;
            e=Shot("15-lab-solo-start"); while(e.MoveNext()) yield return null;
            // The solo job's card: the lab panel open on its breakers and ground bar.
            station.Focus(BoardZone.Panel);
            e=Seconds(1.3f); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.SchSoloMissionId);
            station.Focus(BoardZone.Overview);
            bool acrossTheRoom=false;
            for(int i=0;i<160 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(!acrossTheRoom && step.Kind==BoardStepKind.TestBond) {
                    acrossTheRoom=true;
                    e=ProbeAcrossTheRoom(station,room,step); while(e.MoveNext()) yield return null;
                    continue;
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
                if(step.Kind==BoardStepKind.TestBond && step.Other==BoardPoint.Box1 && session.BoardState.FoundBreak && !session.BoardState.BondTested(BoardPoint.Box1) && i<6) {
                    e=Seconds(.8f); while(e.MoveNext()) yield return null;
                    e=Shot("16-lab-solo-trace"); while(e.MoveNext()) yield return null;
                }
            }
            for(int i=0;i<200 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"The lab outlet is bonded: passed with "+session.Result?.score+" HP");
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="JOB DONE","The result card shows JOB DONE");
            e=Shot("17-lab-solo-result"); while(e.MoveNext()) yield return null;

            // ------------------------------------------------ Mission 3: The Floater
            e=Press(room,"Next mission"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.MissionId==BoardAssessment.FloaterMissionId && session.Stage==TrainingStage.Ready,"Next mission: The Floater");
            e=Shot("18-floater-ready"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            // What its faults really do, shown before the fight: the green line drawn from the bar stops at the coupling.
            e=Seconds(4.0f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("LOOKS TIGHT") && station.PointerText=="LOOKS TIGHT · ISN'T" && station.CurrentTraced>=3 && !station.CurrentCarries("coupling-2"),
                "Its first trick: the ground path stops at a coupling that looks tight");
            e=Shot("18b-floater-coupling"); while(e.MoveNext()) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(room.ExplanationHeading.Contains("GREEN ON THE NEUTRAL") && station.Zone==BoardZone.LabBox,"Its second trick: the green jumper on the neutral screw");
            e=Shot("18c-floater-bootleg"); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(3.0f); while(e.MoveNext()) yield return null;
            Check(station.CurrentState=="shock" && station.CurrentCarries("hand"),"The tingle: a hand on the box carries the current to the floor");
            e=Shot("18d-floater-tingle"); while(e.MoveNext()) yield return null;
            e=Seconds(2.2f); while(e.MoveNext()) yield return null;
            e=Press(room,"Next"); while(e.MoveNext()) yield return null;
            e=Seconds(.8f); while(e.MoveNext()) yield return null;
            e=Remember(room,"18e-floater-remember"); while(e.MoveNext()) yield return null;
            Check(room.DialogueSpeaker=="GUIDE" && room.DialogueLine.Contains("Floater"),"The guide names The Floater and sets the job");
            var cinematic=room.BoardCinematic;
            var reactions=new System.Collections.Generic.List<BossReaction>();
            room.FloaterPerformance.ReactionStarted+=reactions.Add;
            int voiced=room.FloaterPerformance.AudioPlaybackCount;
            e=Press(room,"Start"); while(e.MoveNext()) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.FloaterEntrance && session.Stage==TrainingStage.Ready,"Start plays The Floater's entrance before the fight");
            e=Seconds(2.4f); while(e.MoveNext()) yield return null;
            Check(room.FloaterInRoom,"It seeps out of the floating outlet box");
            e=Shot("19a-floater-seeps-out"); while(e.MoveNext()) yield return null;
            e=Seconds(1.6f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="THE FLOATER","Its name comes up as it settles");
            e=Shot("19b-floater-title"); while(e.MoveNext()) yield return null;
            CaptureArt(room.ViewCamera,BoardAssessment.FloaterMissionId);
            Check(reactions.Contains(BossReaction.Entrance),"It arrives with its entrance");
            Check(CircuiTrain.UI.Audio.UiSoundDirector.Instance?.Muted==true || room.FloaterPerformance.AudioPlaybackCount>voiced,"Its voice plays");
            for(float end=Time.unscaledTime+60f;cinematic.Active && Time.unscaledTime<end;) yield return null;
            e=Seconds(1.2f); while(e.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && room.FloaterInRoom,"After its entrance the fight starts with The Floater in the lab");
            Check(room.BossPortraitVisible && room.FloaterPortraitVisible,"Its live portrait shows under its health bar");
            e=Shot("19-floater-fight"); while(e.MoveNext()) yield return null;
            reactions.Clear();
            for(int i=0;i<200 && session.Stage==TrainingStage.Assessment;i++) {
                step=BoardCoach.Next(session.BoardState);
                if(step.Kind==BoardStepKind.Loosen && step.Point==BoardPoint.AN && !station.State.Board.Fitted('A')) {
                    station.SelectTool(-1); station.Focus(BoardZone.LabBox);
                    e=Seconds(1.2f); while(e.MoveNext()) yield return null;
                    e=Shot("20-floater-bootleg-jumper"); while(e.MoveNext()) yield return null;
                }
                e=StationStep(station,step); while(e.MoveNext()) yield return null;
                e=Frames(2); while(e.MoveNext()) yield return null;
            }
            Check(reactions.Contains(BossReaction.Hurt),"Each proved step hurts it");
            for(int i=0;i<400 && session.Stage!=TrainingStage.Result;i++) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score==100,"The lab is bonded and proved: The Floater passed with "+session.Result?.score+" HP");
            for(float end=Time.unscaledTime+4f;cinematic.Current!=MainBoardCinematic.Kind.FloaterVictory && Time.unscaledTime<end;) yield return null;
            Check(cinematic.Current==MainBoardCinematic.Kind.FloaterVictory && !room.ResultsCardVisible,"Its defeat plays before the result card");
            e=Seconds(3.2f); while(e.MoveNext()) yield return null;
            e=Shot("21a-floater-jolted"); while(e.MoveNext()) yield return null;
            e=Seconds(3.4f); while(e.MoveNext()) yield return null;
            e=Shot("21b-floater-fading"); while(e.MoveNext()) yield return null;
            e=Seconds(2.6f); while(e.MoveNext()) yield return null;
            Check(cinematic.Title=="THE FLOATER DEFEATED" && cinematic.FloaterGone,"It fades away: THE FLOATER DEFEATED");
            e=Seconds(1.4f); while(e.MoveNext()) yield return null;
            e=Shot("21c-lab-pcs-back"); while(e.MoveNext()) yield return null;
            for(float end=Time.unscaledTime+60f;(cinematic.Active || !room.ResultsCardVisible) && Time.unscaledTime<end;) yield return null;
            Check(room.ResultsCardVisible && room.ResultsHeadline=="THE FLOATER DEFEATED","The result card says THE FLOATER DEFEATED");
            Check(!room.FloaterInRoom,"It stays gone after its defeat");
            Log("The Floater's card: "+string.Join(" / ",room.ResultsRows));
            Check(room.ResultsRows.Length==1 && room.ResultsRows[0].StartsWith("CLEAN RUN"),"A clean fight: the card says so in one line");
            foreach(var id in new[]{BoardAssessment.SchIntroMissionId,BoardAssessment.SchSoloMissionId,BoardAssessment.FloaterMissionId})
                Check(provider.GetLockState(id)==MissionLockState.Completed,id+" shows as completed");
            e=Shot("21-floater-result"); while(e.MoveNext()) yield return null;
            // Back to the missions: nothing of The Floater plays behind the menus.
            cinematic.ResetFloater(); labRoom.Boss.SetActive(true);
            e=Press(room,"Back to missions"); while(e.MoveNext()) yield return null;
            while(flow.IsTransitioning) yield return null;
            e=Frames(3); while(e.MoveNext()) yield return null;
            Check(flow.CurrentScreenId!=ScreenId.Training && !labRoom.Boss.activeInHierarchy,"Back to the missions: The Floater is put away, its voice and sparks with it");
            completed=true;
        }
    }
}
