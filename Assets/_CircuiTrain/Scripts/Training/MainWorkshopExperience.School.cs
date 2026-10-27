using System.Collections.Generic;
using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3 in the school's computer lab: the bonding introduction on the lab wall (the guide's
    /// meter shows one box bonded and one floating, then the learner bonds it), the solo bonding job
    /// and The Floater. The work is the board station's; this part speaks, shows the guide's
    /// demonstration and frames it. Ma'am Amparo is the teacher: she says what is wrong, never how.
    /// The ground path is always shown as a green line drawn from the ground bar as far as it really
    /// reaches: in the explanations, in the bond test, while the learner bonds the box, and in the
    /// recap of what the learner did.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        ResidentialHouse labRoom;
        Animator amparoAnimator;
        /// <summary>Before a job: 0 while Ma'am Amparo says what is wrong, 1 once the guide sets the job.</summary>
        int labWelcome;
        string labWelcomeKey="";
        bool bondDemo;
        float bondDemoAt=-1;
        int bondDemoBeat=-1;
        string bondDemoLine="";
        /// <summary>The recap of what the learner did plays once, right after the box is bonded (not after a replay).</summary>
        bool bondRecap, bondReplayed;
        TrainingStage labStage;
        string reachKey="";
        bool SchoolMission => session.IsSchoolMission;

        void BuildSchoolPresentation()
        {
            labRoom=ResidentialHouse.Find(true);
            if(labRoom!=null && labRoom.Guide!=null) amparoAnimator=labRoom.Guide.GetComponentInChildren<Animator>();
        }

        void SyncSchoolPresentation()
        {
            SyncFloater();
            if(labRoom==null || !SchoolMission) { StopBondDemo(); return; }
            // Each new job opens with the teacher speaking first, from the room: nothing left over from before.
            string key=session.MissionId+"|"+session.Stage;
            if(key!=labWelcomeKey) {
                bondRecap=session.IsSchoolIntro && session.Stage==TrainingStage.IntroductionComplete && labStage==TrainingStage.BoardGuided && !bondReplayed
                    && labWelcomeKey.StartsWith(session.MissionId+"|");
                if(bondRecap) explainFor=null;
                labWelcomeKey=key; labWelcome=0;
                var stage=session.Stage;
                if(stage==TrainingStage.Orientation || stage==TrainingStage.Ready || stage==TrainingStage.Result || stage==TrainingStage.IntroductionComplete)
                    boardStation.ResetPresentation();
            }
            labStage=session.Stage;
            if(session.Stage==TrainingStage.BoardGuided) bondReplayed=session.ReplayingBond;
            boardStation.HomeownerSpeaking=labWelcome==0;
            if(session.IsSchoolIntro && session.Stage==TrainingStage.BoardDemonstration && !bondDemo) StartBondDemo();
            if(session.Stage!=TrainingStage.BoardDemonstration && bondDemo) StopBondDemo();
        }
        void StartBondDemo()
        {
            bondDemo=true; bondDemoAt=Time.unscaledTime; bondDemoBeat=-1; bondDemoLine=""; ResetDemoReading();
            boardStation.ResetPresentation();
        }
        void StopBondDemo()
        {
            if(!bondDemo) return;
            bondDemo=false; bondDemoAt=-1; bondDemoBeat=-1; bondDemoLine=""; ResetDemoReading();
            boardStation.PointOut(null,""); boardStation.HideCurrent();
            var board=boardStation.State?.Board;
            if(board!=null) boardStation.ShowMeter(MeterMode.Off,null,null,board);
        }
        bool BondBeat(int index,float at,float elapsed) => ReadBeat(ref bondDemoBeat,index,at,elapsed);

        /// <summary>The guide's bond test, as timed beats on the learner's own dead wall. It waits for the pause menu.</summary>
        void UpdateBondDemo()
        {
            if(!bondDemo) return;
            if(DemoHeld) { bondDemoAt+=Time.unscaledDeltaTime; return; }
            float t=Time.unscaledTime-bondDemoAt;
            var board=session.BoardState?.Board ?? WiringBoard.Completed(BoardLayout.SchoolBond);
            if(BondBeat(0,0,t)) {
                boardStation.Focus(BoardZone.Panel); boardStation.ShowMeter(MeterMode.Ohms,BoardPoint.GroundBar,null,board);
                bondDemoLine="Watch the meter. The power is off, so the dial goes to Ω. The black probe goes on the ground bar: ground itself.";
                WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            }
            if(BondBeat(1,5f,t)) {
                boardStation.Focus(BoardZone.LabRunPanel); boardStation.ShowMeter(MeterMode.Ohms,BoardPoint.GroundBar,BoardPoint.Box1,board); boardStation.PlayBeep();
                boardStation.ShowCurrent(board,null,0,false,GroundTrace(board,"connector-1"));
                bondDemoLine="Red on the junction box. The meter sends a tiny test current from the bar along the pipe: the green line. It gets through, so a beep and about 0 Ω. Bonded.";
            }
            if(BondBeat(2,11f,t)) {
                boardStation.Focus(BoardZone.LabRunOutlet); boardStation.ShowMeter(MeterMode.Ohms,BoardPoint.GroundBar,BoardPoint.Box2,board);
                boardStation.ShowCurrent(board,null,0,false,GroundTrace(board));
                bondDemoLine="Now the teacher's outlet box: OL. The test current can't get through: the green line stops before the box. It looks connected, but it floats.";
                WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            }
            if(BondBeat(3,17f,t)) {
                boardStation.PointOut(boardStation.Fixture.TerminalPosition(BoardPoint.Coupling2),"LOOSE SETSCREW");
                bondDemoLine="It stops at this coupling: its setscrew never bit the pipe. And inside the box, the green jumper was never landed. Two breaks.";
            }
            if(BondBeat(4,24f,t)) {
                boardStation.PointOut(null,"");
                bondDemoLine="Your turn: tighten the strap and the coupling, land the jumper on the box's green screw, then prove every bond. The green line shows how far the ground reaches.";
            }
            if(ReadEnd(29f,t)) { StopBondDemo(); Command(session.BoardDemonstrationCompleted); }
        }

        void UpdateSchoolPresentation()
        {
            if(labRoom==null) return;
            if(amparoAnimator!=null) amparoAnimator.SetBool("Talk",SchoolMission && labWelcome==0 && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready
                || session.Stage==TrainingStage.IntroductionComplete && bondRecap));
            if(!SchoolMission) return;
            UpdateExplanation();
            UpdateBondDemo();
            UpdateGroundReach();
            if(bondDemo && RequestedLine!=bondDemoLine) dirty=true;
            if(session.IsSchoolIntro && session.Stage==TrainingStage.BoardGuided && RequestedLine!=boardStation.GuideLine) dirty=true;
        }

        string SchoolMissionTitle => session.MissionId==BoardAssessment.SchIntroMissionId ? "MISSION 1 · BONDING THE LAB BOX"
            : session.MissionId==BoardAssessment.SchSoloMissionId ? "MISSION 2 · THE LAB OUTLET":"MISSION 3 · THE FLOATER";
        string SchoolMissionPhase => session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage switch {
            TrainingStage.Orientation => "THE JOB",
            TrainingStage.BoardGuided => session.BondLesson.BondShown ? (session.ReplayingBond ? "PRACTICE · BOND THE BOX":"BOND THE BOX"):"MAKE IT SAFE FIRST",
            TrainingStage.BoardDemonstration => "WATCH · THE BOND TEST",
            TrainingStage.IntroductionComplete => "MISSION COMPLETE",
            TrainingStage.Ready => "READY",
            TrainingStage.Assessment => "NO HELP · YOU'RE ON YOUR OWN",
            TrainingStage.Result => "SAVED RESULT",
            _ => "" };

        bool DrawSchoolControls()
        {
            var stage=session.Stage;
            if(stage!=TrainingStage.Result && stage!=TrainingStage.IntroductionComplete && !StepsCardVisible) HideResults();
            if(session.IsSchoolIntro) {
                switch(stage) {
                    case TrainingStage.Orientation:
                        if(TeacherFirst("Magandang umaga! Last week a student felt a tingle from the metal box behind my table. The scraped wire was fixed, but the inspector says our boxes are still \"floating\". I teach computers, not wiring. What does that mean?")) return true;
                        if(HouseExplanation()) return true;
                        if(RememberFirst()) return true;
                        speaker.text="GUIDE";
                        Say("This lab has both breaks: a loose coupling and a jumper that was never landed. You will join the path again. First make it safe: lab breaker off, then prove the outlet dead.");
                        Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1f; return true;
                    case TrainingStage.BoardGuided:
                        speaker.text=session.BondLesson.BondShown ? "GUIDE · BOND THE BOX":"GUIDE · MAKE IT SAFE";
                        Say(boardStation.GuideLine); return true;
                    case TrainingStage.BoardDemonstration:
                        speaker.text="WATCH · THE BOND TEST"; Say(bondDemoLine); DemoNext(); return true;
                    case TrainingStage.IntroductionComplete:
                        if(bondRecap) {
                            HideResults();
                            if(TeacherFirst("Salamat! So the students can touch the box now? Before you go, what exactly did you change?")) return true;
                            if(HouseExplanation()) return true;
                            bondRecap=false;
                        }
                        speaker.text="BONDING COMPLETE"; Say("");
                        ShowSchoolLessonResults(); return true;
                }
                return true;
            }
            bool floater=session.MissionId==BoardAssessment.FloaterMissionId;
            switch(stage) {
                case TrainingStage.Ready:
                    if(TeacherFirst(floater ? "Everything looks finished, but the students still feel a tingle on the PC cases. And something keeps drifting along the pipes near the panel when the lights flicker..."
                        :"The inspector put a red tag on the outlet box again. He says it is not grounded, and classes start on Monday. Can you fix it?")) return true;
                    if(HouseExplanation()) return true;
                    if(RememberFirst()) return true;
                    speaker.text="GUIDE";
                    Say(floater ? "That's The Floater. It hides breaks in the ground path where everything looks connected. Trace them with the meter, restore every bond and prove it. No help this time: every mistake costs HP."
                        :"Same job, no help this time. Find what floats with the meter, bond it, prove every bond, then power the lab. Every mistake costs HP, and under 60 you start over.");
                    Button("Start",StartHouseJob);
                    Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                case TrainingStage.Assessment: Say(""); return true;
                case TrainingStage.Result:
                    if(boardResultAt>=0) { HideResults(); Say(""); return true; }
                    Say(""); ShowBossResults(); return true;
            }
            return true;
        }
        /// <summary>Ma'am Amparo speaks first, as the teacher: what is wrong, in her own words. Next hands over to the guide.</summary>
        bool TeacherFirst(string line)
        {
            if(labWelcome!=0) return false;
            speaker.text="MA'AM AMPARO"; Say(line);
            Button("Next",()=> { labWelcome=1; boardStation.HomeownerSpeaking=false; dirty=true; }).interactable=stageElapsed>=1f;
            if(session.Stage==TrainingStage.Ready) Button("Back to missions",()=>MissionsRequested?.Invoke());
            return true;
        }

        // ---------------------------------------------------------------- the guide's explanations in the lab
        /// <summary>Every ground conductor on the lab wall, from the ground bar to the outlet's green screw: the bonding path drawn.</summary>
        static readonly string[] LabGroundPath={"panel-connector","coupling-1","connector-1","connector-2","coupling-2","connector-3","box-screw","landed-BondJumper","jumper","landed-AGround"};
        /// <summary>The wall as <paramref name="board"/>, the camera on <paramref name="zone"/>; a traced path shows alone, without the live wires beside it.</summary>
        void ShowLab(WiringBoard board,BoardZone zone,string[] trace=null,BoxFault box=null)
        {
            boardStation.ShowOverride(board,0); boardStation.ClearFrame(); boardStation.Focus(zone);
            boardStation.ShowCurrent(board,null,0,trace==null,trace,box);
        }
        /// <summary>A hand from the right of the picture reaches for the outlet box and touches it.</summary>
        void ReachBox(float t,float from,float to,float back,Vector3 target)
        {
            if(t<from || t>back+.5f) { boardStation.HideHand(); return; }
            float reach=t<to ? Mathf.SmoothStep(0,1,(t-from)/(to-from)):t<back ? 1:Mathf.SmoothStep(1,0,(t-back)/.5f);
            boardStation.ShowHand(target,reach,true);
        }
        /// <summary>The scrape, then a hand on the floating box: the current through the person to the floor.</summary>
        void FloatingTouch(WiringBoard floating,float t,float from,float touch,float back)
        {
            var target=boardStation.Fixture.TerminalPosition(BoardPoint.Box2);
            ReachBox(t,from,touch,back,target);
            if(Moment(0,touch,t)) {
                boardStation.ShowCurrent(floating,null,0,true,null,new BoxFault {HandOnBox=true});
                boardStation.Sparks.Shock(target); boardStation.PlayZap(); boardStation.Shake(.3f,.006f); boardStation.PointOut(null,"");
            }
            if(Moment(1,back,t)) boardStation.ShowCurrent(floating,null,0,true,null,new BoxFault());
        }

        // ---------------------------------------------------------------- the ground path, drawn
        /// <summary>The green line: the lab's ground path from the bar, as far as it really reaches (up to <paramref name="upTo"/>).</summary>
        static string[] GroundTrace(WiringBoard board,string upTo=null)
        {
            var reach=board.GroundReach(); var trace=new List<string>();
            foreach(var edge in LabGroundPath) { if(reach.Contains(edge)) trace.Add(edge); if(edge==upTo) break; }
            return trace.ToArray();
        }
        /// <summary>The ground path in the order the guide follows it, a piece at a time: what each piece is and where the camera looks.</summary>
        static readonly (string[] edges,string label,BoardZone zone)[] PathPieces={
            (new[]{"panel-connector"},"GROUND BAR",BoardZone.Panel),
            (new[]{"coupling-1"},"COUPLING",BoardZone.LabRunPanel),
            (new[]{"connector-1"},"JUNCTION BOX",BoardZone.LabRunPanel),
            (new[]{"connector-2","coupling-2"},"COUPLING",BoardZone.LabRunOutlet),
            (new[]{"connector-3"},"OUTLET BOX",BoardZone.LabRunOutlet),
            (new[]{"box-screw"},"BOX GREEN SCREW",BoardZone.LabBox),
            (new[]{"landed-BondJumper","jumper","landed-AGround"},"JUMPER TO THE OUTLET",BoardZone.LabBox)};
        const float PathStep=1.1f;
        static float PathSeconds => PathStep*(PathPieces.Length+1)+.4f;
        int pathPieces=-1;
        bool pathDone;
        Vector3 PiecePoint(int piece,WiringBoard board)
        {
            var f=boardStation.HouseFixture;
            switch(piece) {
                case 0: return f.GroundBarCentre;
                case 1: return boardStation.Fixture.TerminalPosition(BoardPoint.Coupling1);
                case 2: return f.JunctionCentre;
                case 3: return boardStation.Fixture.TerminalPosition(BoardPoint.Coupling2);
                case 4: return f.OutletBoxCentre;
                case 5: return f.ScrewPosition(BoardPoint.BondScrew);
                default: return board.End(BoardPoint.BondJumper).Terminal==BoardPoint.BondScrew ? f.ScrewPosition(BoardPoint.AG):boardStation.Fixture.WireEndPosition(BoardPoint.BondJumper);
            }
        }
        void StartPath(WiringBoard board) { boardStation.ShowOverride(board,0); boardStation.HideCurrent(); boardStation.ClearFrame(); pathPieces=-1; pathDone=false; }
        /// <summary>
        /// The green line drawn from the ground bar a piece every <paramref name="each"/> seconds, the camera and the
        /// arrow moving with it. It stops where the path really breaks, the arrow on the break with <paramref name="breakLabel"/>;
        /// a whole path ends on the whole wall.
        /// </summary>
        void DrawPath(WiringBoard board,float t,float each,string breakLabel)
        {
            if(pathDone) return;
            int want=Mathf.Min(PathPieces.Length+1,Mathf.FloorToInt(t/each)+1);
            if(want==pathPieces) return;
            pathPieces=want;
            var reach=board.GroundReach(); var trace=new List<string>();
            for(int i=0;i<Mathf.Min(want,PathPieces.Length);i++) {
                bool whole=true;
                foreach(var edge in PathPieces[i].edges) if(reach.Contains(edge)) trace.Add(edge); else whole=false;
                if(whole) continue;
                boardStation.ShowCurrent(board,null,0,false,trace.ToArray());
                boardStation.Focus(PathPieces[i].zone); boardStation.PointOut(PiecePoint(i,board),breakLabel);
                WorkshopSoundPlayer.Play(WorkshopCue.Error); pathDone=true;
                return;
            }
            boardStation.ShowCurrent(board,null,0,false,trace.ToArray());
            if(want>PathPieces.Length) { boardStation.Focus(BoardZone.Overview); boardStation.PointOut(null,""); pathDone=true; return; }
            int at=want-1;
            boardStation.Focus(PathPieces[at].zone); boardStation.PointOut(PiecePoint(at,board),PathPieces[at].label);
            WorkshopSoundPlayer.Play(WorkshopCue.Clip);
        }
        /// <summary>In the introduction, after the bond test: the green line shows how far the ground reaches as the learner works.</summary>
        void UpdateGroundReach()
        {
            var board=session.IsSchoolIntro && session.Stage==TrainingStage.BoardGuided && session.BondLesson.BondShown && !boardCinematic.Active && !menuOpen
                ? session.BoardState?.Board:null;
            if(board==null) { if(reachKey!="") { reachKey=""; boardStation.HideCurrent(); } return; }
            var trace=GroundTrace(board);
            string key=string.Join(",",trace);
            if(key==reachKey && boardStation.CurrentState!="none") return;
            reachKey=key; boardStation.ShowCurrent(board,null,0,false,trace);
        }
        /// <summary>A scrape on a bonded box: the current down the ground path, then the breaker trips.</summary>
        void ScrapeTrips(WiringBoard live,float t)
        {
            if(Moment(0,1.4f,t)) {
                boardStation.ShowCurrent(live,null,0,true,null,new BoxFault());
                boardStation.Sparks.Burst(boardStation.HouseFixture.OutletBoxCentre,.9f); boardStation.PlayBang(); boardStation.Shake(.35f,.006f);
            }
            if(Moment(1,3.0f,t)) {
                var tripped=live.Copy().Power(BreakerState.Tripped,false);
                ShowLab(tripped,BoardZone.Overview,null,new BoxFault()); boardStation.PlayClack();
            }
        }

        /// <summary>
        /// The lab's introduction, problem first: what the student felt, the ground path drawn piece by
        /// piece, a good bond tripping the breaker, then each break up close (the coupling's setscrew
        /// turning in to bite the pipe, the jumper landing on the box's green screw).
        /// </summary>
        ExplainBeat[] LabBeats()
        {
            var start=BoardScenarios.Start(BoardScenario.SchoolIntro).Copy();
            var live=WiringBoard.Completed(BoardLayout.SchoolBond).Power(BreakerState.On,false);
            var whole=WiringBoard.Completed(BoardLayout.SchoolBond).Power(BreakerState.Off,false);
            var openWhole=whole.Copy().Fit('A',false);
            var looseCoupling=whole.Copy().Fastened(BoardPoint.Coupling2,false);
            var noJumper=openWhole.Copy().Unprepared(BoardPoint.BondJumper);
            return new[]{
                new ExplainBeat {Heading="WHAT THE STUDENT FELT",MinSeconds=5f,
                    Line="First, the tingle. Inside this box a scraped red wire touched the metal. Nothing switched off, so the box sat at 230 V, and a hand on it carried the current through the body to the floor.",
                    Enter=()=> { ShowLab(start,BoardZone.LabRunOutlet,null,new BoxFault()); boardStation.PointOut(null,""); },
                    Tick=t=>FloatingTouch(start,t,1.4f,2.8f,4.6f)},
                new ExplainBeat {Heading="READ THE PLAN",MinSeconds=13.6f,
                    Line="Here is the lab's plan, in standard symbols: the panelboard and its ground, a circle with a J for the junction box, and a circle with two lines for the teacher's duplex outlet. The thick line is the EMT conduit on the wall: here it is also the ground path. Detail A shows the green bonding jumper.",
                    Enter=()=> { boardStation.ShowOverride(openWhole,0); boardStation.HideCurrent(); ShowPlanMark(PlanMark.Panel,"PANELBOARD · GROUND"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) ShowRealPart(BoardZone.Panel,boardStation.HouseFixture.GroundBarCentre,"GROUND BAR");
                        if(Moment(1,4.4f,t)) ShowPlanMark(PlanMark.JunctionBox,"JUNCTION BOX");
                        if(Moment(2,6.6f,t)) ShowRealPart(BoardZone.LabRunPanel,boardStation.HouseFixture.JunctionCentre,"JUNCTION BOX");
                        if(Moment(3,8.8f,t)) ShowPlanMark(PlanMark.Conduit,"EMT · THE GROUND PATH");
                        if(Moment(4,11.0f,t)) ShowPlanMark(PlanMark.BondDetail,"DETAIL A · BONDING JUMPER");
                    }},
                new ExplainBeat {Heading="THE GROUND PATH",MinSeconds=PathSeconds,
                    Line="The cure is a ground path. Here the steel pipe itself is the ground wire: from the ground bar, along the pipe, through every coupling and box, then a green jumper to the outlet. Every joint must be metal touching metal.",
                    Enter=()=>StartPath(openWhole),
                    Tick=t=>DrawPath(openWhole,t,PathStep,"")},
                new ExplainBeat {Heading="A GOOD BOND AT WORK",MinSeconds=4f,
                    Line="With the whole path joined, the same scrape sends the current racing down the pipe to the ground bar. So much flows that the breaker trips at once, and the box is never left live.",
                    Enter=()=> { boardStation.ShowOverride(live,0); boardStation.ClearFrame(); boardStation.Focus(BoardZone.Overview); boardStation.PointOut(null,""); boardStation.HideCurrent(); },
                    Tick=t=>ScrapeTrips(live,t)},
                new ExplainBeat {Heading="WHERE IT BREAKS · THE COUPLING",MinSeconds=5f,
                    Line="A coupling joins two lengths of pipe, and its setscrew must bite into the pipe. Loose, the ground stops right here and everything after it floats. Tight, it passes on. The strap beside it holds the pipe still.",
                    Enter=()=> {
                        ShowLab(looseCoupling,BoardZone.LabRunOutlet,GroundTrace(looseCoupling));
                        var at=boardStation.Fixture.TerminalPosition(BoardPoint.Coupling2); boardStation.FramePart(at); boardStation.PointOut(at,"GROUND STOPS HERE"); },
                    Tick=t=> {
                        if(t>=1.8f && t<3.4f) { float k=Mathf.SmoothStep(0,1,(t-1.8f)/1.6f); boardStation.HouseFixture.SetScrew(BoardPoint.Coupling2,k*720,1-k); }
                        if(Moment(0,1.8f,t)) WorkshopSoundPlayer.Play(WorkshopCue.Grip);
                        if(Moment(1,3.4f,t)) {
                            boardStation.ShowOverride(whole,0); boardStation.ShowCurrent(whole,null,0,false,GroundTrace(whole));
                            boardStation.PointOut(boardStation.Fixture.TerminalPosition(BoardPoint.Coupling2),"SCREW BITES · GROUND PASSES");
                            WorkshopSoundPlayer.Play(WorkshopCue.Done);
                        }
                    }},
                new ExplainBeat {Heading="WHERE IT BREAKS · THE JUMPER",MinSeconds=4.5f,
                    Line="Inside the box, the outlet's green screw gets the ground only through this green jumper on the box's own green screw. Left loose, the outlet's round hole, and every PC plugged in, floats. Landed and tight, they are grounded.",
                    Enter=()=> { ShowLab(noJumper,BoardZone.LabBox,GroundTrace(noJumper)); boardStation.PointOut(boardStation.Fixture.WireEndPosition(BoardPoint.BondJumper),"JUMPER NOT LANDED"); },
                    Tick=t=> {
                        if(Moment(0,2.4f,t)) {
                            boardStation.ShowOverride(openWhole,0); boardStation.ShowCurrent(openWhole,null,0,false,GroundTrace(openWhole));
                            boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.AG),"JUMPER LANDED · GROUNDED");
                            WorkshopSoundPlayer.Play(WorkshopCue.Seat);
                        }
                        if(t>=2.4f && t<3.4f) { float k=Mathf.SmoothStep(0,1,t-2.4f); boardStation.HouseFixture.SetScrew(BoardPoint.BondScrew,k*540,1-k); }
                    }},
            };
        }
        /// <summary>After the introduction, on the learner's own finished wall: what they did, one step at a time, and what it changed.</summary>
        ExplainBeat[] LabRecapBeats()
        {
            var done=(session.BoardState?.Board ?? WiringBoard.Completed(BoardLayout.SchoolBond).Power(BreakerState.On,false)).Copy();
            var off=done.Copy().Power(BreakerState.Off,false);
            var open=off.Copy().Fit('A',false);
            return new[]{
                new ExplainBeat {Heading="WHAT YOU DID · 1 · SAFE FIRST",MinSeconds=2f,
                    Line="First you switched the lab breaker off and proved the outlet dead with the meter. Only then did you touch anything.",
                    Enter=()=> { ShowLab(off,BoardZone.Panel); boardStation.HideCurrent(); boardStation.PointOut(boardStation.HouseFixture.BreakerPosition,"LAB BREAKER OFF"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 2 · THE COUPLING AND THE STRAP",MinSeconds=2.5f,
                    Line="You tightened the coupling until its screw bit the pipe, and the strap so the pipe stays still. Now the ground passes along the whole pipe.",
                    Enter=()=> {
                        ShowLab(off,BoardZone.LabRunOutlet,GroundTrace(off));
                        var at=boardStation.Fixture.TerminalPosition(BoardPoint.Coupling2); boardStation.FramePart(at); boardStation.PointOut(at,"TIGHT · GROUND PASSES"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 3 · THE JUMPER",MinSeconds=2.5f,
                    Line="You landed the green jumper on the box's green screw. Now the outlet's round hole, and every PC plugged into it, is joined to the ground.",
                    Enter=()=> { ShowLab(open,BoardZone.LabBox,GroundTrace(open)); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.BondScrew),"JUMPER LANDED"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 4 · PROVED WITH THE METER",MinSeconds=PathSeconds,
                    Line="Then the meter proved it: every box read about 0 Ω to the ground bar. This green line is the ground path your work made whole.",
                    Enter=()=>StartPath(open),
                    Tick=t=>DrawPath(open,t,PathStep,"")},
                new ExplainBeat {Heading="THE TINGLE IS GONE",MinSeconds=4f,
                    Line="Now if a wire ever scrapes this box, the current races down your ground path and the breaker trips at once. No student gets the tingle again.",
                    Enter=()=> { ShowLab(done,BoardZone.Overview); boardStation.HideCurrent(); boardStation.PointOut(null,""); },
                    Tick=t=>ScrapeTrips(done,t)},
            };
        }
        /// <summary>Before The Floater: what its faults do in the lab, shown on the wall as it is now.</summary>
        ExplainBeat[] FloaterBeats()
        {
            var board=(session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.Floater)).Copy();
            var open=board.Copy().Fit('A',false);
            return new[]{
                new ExplainBeat {Heading="THE FLOATER'S FIRST TRICK · A COUPLING THAT LOOKS TIGHT",MinSeconds=PathStep*4+.6f,
                    Line="Follow the ground from the bar: it stops at this coupling. Its setscrew looks tight, but it never bit the pipe. Past it, the conduit and the outlet box carry no ground at all.",
                    Enter=()=>StartPath(board),
                    Tick=t=>DrawPath(board,t,PathStep,"LOOKS TIGHT · ISN'T")},
                new ExplainBeat {Heading="THE SECOND TRICK · GREEN ON THE NEUTRAL",
                    Line="Inside the box, the green jumper runs to the outlet's own silver screw, the neutral. A plug-in tester says all is well, but the PCs' metal cases now hang on the neutral, and the box's green screw holds nothing.",
                    Enter=()=> { ShowLab(open,BoardZone.LabBox,GroundTrace(open)); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.AN),"GREEN ON THE SILVER SCREW"); }},
                new ExplainBeat {Heading="THE TINGLE",MinSeconds=5f,
                    Line="With one scrape anywhere, the box goes live and nothing trips: that is the tingle the students feel. Trace the breaks with the meter, restore every bond and prove it. Only proof weakens The Floater.",
                    Enter=()=> { ShowLab(board,BoardZone.LabRunOutlet,null,new BoxFault()); boardStation.PointOut(null,""); },
                    Tick=t=>FloatingTouch(board,t,1.2f,2.6f,4.4f)},
            };
        }

        void ShowSchoolLessonResults()
        {
            string key="lesson|"+session.MissionId;
            if(key==resultsKey && ResultsCardVisible) return;
            NewCard(1040,620,GameUi.SuccessBright);
            ResultsHeadline="BONDING COMPLETE";
            CardText("Kicker","LOCATION 3 · "+SchoolMissionTitle,16,GameUi.TextDim,48,36,900,24,FontStyle.Bold);
            CardText("Title",ResultsHeadline,48,GameUi.SuccessBright,48,62,960,62,FontStyle.Bold);
            CardText("Heading","YOU CAN NOW",15,GameUi.Accent,48,148,600,22,FontStyle.Bold);
            string[] items={"Switch off the lab breaker and prove the outlet dead","Find floating metal: Ω from the ground bar reads OL",
                "Tighten couplings and straps: the conduit carries the ground","Land the jumper on the box's green screw and prove every bond"};
            for(int i=0;i<items.Length;i++) {
                float y=182+i*72;
                var row=GameUi.Panel(resultsCard,"Skill "+i,GameUi.WithAlpha(GameUi.Inset,.9f),GameUi.BorderSoft,false);
                GameUi.TopLeft(row.rectTransform,48,y,944,60);
                var check=GameUi.Icon(row.rectTransform,"Check",GameUi.Skin.iconCheck,GameUi.SuccessBright,24);
                GameUi.Place(check.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(20,0),new Vector2(24,24));
                var text=GameUi.Label(row.rectTransform,"Skill",items[i],21,GameUi.Text,FontStyle.Bold,TextAnchor.MiddleLeft);
                GameUi.Stretch(text.rectTransform,60,0,16,0);
            }
            CardText("Next","Next: bond the lab outlet yourself. No help this time.",19,GameUi.TextDim,48,478,944,30,FontStyle.Bold);
            CardButton("Next mission",()=>session.SelectMission(BoardAssessment.SchSoloMissionId),GameButtonKind.Primary);
            PrimaryName="Next mission";
            CardButton("Play again",()=> { session.ReplayBond(); boardStation.ResetPresentation(); });
            CardButton("Back to missions",()=>MissionsRequested?.Invoke());
            FinishCard(key);
        }
    }
}
