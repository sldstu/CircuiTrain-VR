using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2 in Aling Kuryenta's house: her introduction on the trainer board (two short
    /// demonstrations, the learner's work in between), the solo outlet job and Revvy. The work
    /// itself is the board station's; this part speaks, shows her demonstrations and frames them.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        ResidentialHouse house;
        Animator guideAnimator;
        /// <summary>Before a job: 0 while Aling Kuryenta (the homeowner) says what is wrong, 1 once the guide sets the job.</summary>
        int houseWelcome;
        string houseWelcomeKey="";
        enum HouseDemo { None, Ground, Polarity }
        HouseDemo houseDemo;
        float houseDemoAt=-1;
        int houseDemoBeat=-1;
        string houseDemoLine="";
        bool HouseMission => session.IsResidentialMission;

        void BuildHousePresentation()
        {
            house=ResidentialHouse.Find(false);
            if(house!=null && house.Guide!=null) guideAnimator=house.Guide.GetComponentInChildren<Animator>();
        }

        void SyncHousePresentation()
        {
            if(house==null) return;
            SyncRevvy();
            // Each new job opens with the homeowner speaking first.
            string key=session.MissionId+"|"+session.Stage;
            if(key!=houseWelcomeKey) {
                houseWelcomeKey=key; houseWelcome=0;
                // A job's start and its end card begin from the room: no tool, meter or close-up left over from before.
                var stage=session.Stage;
                if(HouseMission && (stage==TrainingStage.Orientation || stage==TrainingStage.Ready || stage==TrainingStage.Result || stage==TrainingStage.IntroductionComplete))
                    boardStation.ResetPresentation();
            }
            boardStation.HomeownerSpeaking=houseWelcome==0;
            if(!HouseMission) { StopHouseDemo(); return; }
            if(session.IsResidentialIntro && session.Stage==TrainingStage.BoardDemonstration && houseDemo==HouseDemo.None)
                StartHouseDemo(session.OutletLesson.GroundShown ? HouseDemo.Polarity:HouseDemo.Ground);
            if(session.Stage!=TrainingStage.BoardDemonstration && houseDemo!=HouseDemo.None) StopHouseDemo();
        }

        void StartHouseDemo(HouseDemo demo)
        {
            houseDemo=demo; houseDemoAt=Time.unscaledTime; houseDemoBeat=-1; houseDemoLine=""; ResetDemoReading();
            boardStation.ResetPresentation();
        }
        void StopHouseDemo()
        {
            if(houseDemo==HouseDemo.None) return;
            houseDemo=HouseDemo.None; houseDemoAt=-1; houseDemoBeat=-1; houseDemoLine=""; ResetDemoReading();
            boardStation.ClearOverride();
            boardStation.ShowMeter(MeterMode.Off,null,null,boardStation.State?.Board ?? WiringBoard.Completed(BoardLayout.Outlet));
        }
        bool HouseBeat(int index,float at,float elapsed) => ReadBeat(ref houseDemoBeat,index,at,elapsed);

        /// <summary>The two demonstrations, as timed beats. Each line waits for Next; they pause with the pause menu and replay on Play again.</summary>
        void UpdateHouseDemo()
        {
            if(houseDemo==HouseDemo.None) return;
            if(DemoHeld) { houseDemoAt+=Time.unscaledDeltaTime; return; }
            float t=Time.unscaledTime-houseDemoAt;
            var learner=session.BoardState?.Board ?? WiringBoard.Completed(BoardLayout.Outlet);
            if(houseDemo==HouseDemo.Ground) {
                // Why the old outlet died, then the ground redone: the wrong-way hook off, fresh copper, clockwise, tight.
                if(HouseBeat(0,0,t)) { boardStation.Focus(BoardZone.OutletANeutral); houseDemoLine="Three screws, three wires. Brass is for the red line, silver for the white neutral, green for the green ground."; }
                if(HouseBeat(1,4.5f,t)) houseDemoLine="Look at the copper under the screws: black and brittle from years of heat. That is why it sparks. Old copper can break or arc, so every connection gets redone.";
                if(HouseBeat(2,10f,t)) { boardStation.Focus(BoardZone.OutletAGround); boardStation.ShowOverride(learner.Copy().Termination(BoardPoint.AGround,StripLength.Good,WireWrap.None,false,false,true),0); houseDemoLine="Ground first. Loosen the green screw and take the old wire off."; WorkshopSoundPlayer.Play(WorkshopCue.Clip); }
                if(HouseBeat(3,13.5f,t)) { boardStation.ShowOverride(learner.Copy().Termination(BoardPoint.AGround,StripLength.Good,WireWrap.None,false,false),0); houseDemoLine="Cut the old copper off and strip about 2 cm fresh: bright copper makes a good, cool connection."; WorkshopSoundPlayer.Play(WorkshopCue.Strip); }
                if(HouseBeat(4,17f,t)) { boardStation.ShowOverride(learner.Copy().Termination(BoardPoint.AGround,StripLength.Good,WireWrap.Clockwise,true,false),0); houseDemoLine="Hook it clockwise round the green screw: the way the screw turns, so tightening pulls the hook in..."; WorkshopSoundPlayer.Play(WorkshopCue.Seat); }
                if(HouseBeat(5,21f,t)) { boardStation.ShowOverride(learner.Copy().Terminated(BoardPoint.AGround),0); houseDemoLine="...and tighten. If anything ever goes wrong, the ground keeps the metal parts safe."; WorkshopSoundPlayer.Play(WorkshopCue.Done); }
                if(HouseBeat(6,25f,t)) { boardStation.Focus(BoardZone.OutletALine); houseDemoLine="Now you: take the red and white wires off, strip them fresh, then red to the brass screw and white to the silver one."; }
                if(ReadEnd(29f,t)) { houseDemo=HouseDemo.None; boardStation.ClearOverride(); Command(session.BoardDemonstrationCompleted); }
            } else {
                // The practice outlet, with line and neutral swapped on purpose: a lamp would light, the meter tells the truth.
                var demo=WiringBoard.Completed(BoardLayout.TwoOutlets)
                    .Landed(BoardPoint.BLine,BoardPoint.BN,StripLength.Good,WireWrap.Clockwise,true,true)
                    .Landed(BoardPoint.BNeutral,BoardPoint.BL,StripLength.Good,WireWrap.Clockwise,true,true).Power(BreakerState.On,false);
                if(HouseBeat(0,0,t)) { boardStation.ShowOverride(demo,0); boardStation.Focus(BoardZone.OutletB); houseDemoLine="On this practice outlet, line and neutral are swapped on purpose. Watch the meter."; }
                if(HouseBeat(1,4f,t)) { boardStation.ShowMeter(MeterMode.AcVolts,BoardPoint.BN,BoardPoint.BL,demo); houseDemoLine="Between the slots: 230 V. A lamp would still light, so it looks fine."; WorkshopSoundPlayer.Play(WorkshopCue.Clip); }
                if(HouseBeat(2,8.5f,t)) { boardStation.ShowMeter(MeterMode.AcVolts,BoardPoint.BG,BoardPoint.BL,demo); houseDemoLine="Line to ground: 0 V. That's wrong: the narrow slot should be the live one."; WorkshopSoundPlayer.Play(WorkshopCue.Clip); }
                if(HouseBeat(3,13f,t)) { boardStation.ShowMeter(MeterMode.AcVolts,BoardPoint.BG,BoardPoint.BN,demo); houseDemoLine="Neutral to ground: 230 V. Reversed polarity. Only the meter shows it, so always do all three checks."; WorkshopSoundPlayer.Play(WorkshopCue.Clip); }
                if(ReadEnd(18.5f,t)) { houseDemo=HouseDemo.None; boardStation.ClearOverride(); boardStation.ShowMeter(MeterMode.Off,null,null,learner); Command(session.BoardDemonstrationCompleted); }
            }
        }

        void UpdateHousePresentation()
        {
            if(house==null) return;
            if(guideAnimator!=null) guideAnimator.SetBool("Talk",HouseMission && houseWelcome==0 && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready));
            if(!HouseMission) return;
            UpdateExplanation();
            UpdateHouseDemo();
            if(houseDemo!=HouseDemo.None && RequestedLine!=houseDemoLine) dirty=true;
            if(session.IsResidentialIntro && session.Stage==TrainingStage.BoardGuided && RequestedLine!=boardStation.GuideLine) dirty=true;
        }

        string HouseMissionTitle => session.MissionId==BoardAssessment.ResIntroMissionId ? "MISSION 1 · OUTLET BASICS"
            : session.MissionId==BoardAssessment.ResSoloMissionId ? "MISSION 2 · THE SALA OUTLET":"MISSION 3 · REVVY";
        string HouseMissionPhase => session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage switch {
            TrainingStage.Orientation => "THE JOB",
            TrainingStage.BoardGuided => session.OutletLesson.GroundShown ? (session.ReplayingOutlet ? "PRACTICE · WIRE THE OUTLET":"WIRE THE OUTLET"):"MAKE IT SAFE FIRST",
            TrainingStage.BoardDemonstration => session.OutletLesson.GroundShown ? "WATCH · REVERSED POLARITY":"WATCH · THE GROUND",
            TrainingStage.IntroductionComplete => "MISSION COMPLETE",
            TrainingStage.Ready => "READY",
            TrainingStage.Assessment => "NO HELP · YOU'RE ON YOUR OWN",
            TrainingStage.Result => "SAVED RESULT",
            _ => "" };

        bool DrawHouseControls()
        {
            var stage=session.Stage;
            if(stage!=TrainingStage.Result && stage!=TrainingStage.IntroductionComplete && !StepsCardVisible) HideResults();
            if(session.IsResidentialIntro) {
                switch(stage) {
                    case TrainingStage.Orientation:
                        if(HomeownerFirst("Ay, salamat at dumating kayo! The outlet in my sala gets warm and sparks when I plug in the electric fan. I don't know anything about wiring, so I'll leave it to you.")) return true;
                        if(HouseExplanation()) return true;
                        if(RememberFirst()) return true;
                        speaker.text="GUIDE";
                        Say("Practise first on the trainer board on her wall: an old outlet like hers, in its box, fed from her house panel. First rule with outlets: breaker off at the panel, then prove it dead before you touch anything.");
                        Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1f; return true;
                    case TrainingStage.BoardGuided:
                        speaker.text=session.OutletLesson.GroundShown ? "GUIDE · WIRE THE OUTLET":"GUIDE · MAKE IT SAFE";
                        Say(boardStation.GuideLine); return true;
                    case TrainingStage.BoardDemonstration:
                        speaker.text=session.OutletLesson.GroundShown ? "WATCH · REVERSED POLARITY":"WATCH · THE GROUND"; Say(houseDemoLine); DemoNext(); return true;
                    case TrainingStage.IntroductionComplete:
                        speaker.text="OUTLET BASICS COMPLETE"; Say("");
                        ShowHouseLessonResults(); return true;
                }
                return true;
            }
            bool revvy=session.MissionId==BoardAssessment.RevvyMissionId;
            switch(stage) {
                case TrainingStage.Ready:
                    if(HomeownerFirst(revvy ? "Something is wrong again. The electric fan runs in the sala outlet, but in the other one it won't start, and my hand tingled on its metal cover. And I keep seeing a wiry little thing near the plugs!"
                        :"My sala outlet smells burnt now, and the plug sparks every time. Please fix it before something catches fire.")) return true;
                    if(HouseExplanation()) return true;
                    if(RememberFirst()) return true;
                    speaker.text="GUIDE";
                    Say(revvy ? "That's Revvy. He reverses things. Find every fault, fix it and check every outlet. No help this time: every mistake costs HP."
                        :"Old, burnt copper inside. Take the outlet out of the wall, redo every connection with fresh copper, put it back and check it. No help this time: every mistake costs HP, and under 60 you start over.");
                    Button("Start",StartHouseJob);
                    Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                case TrainingStage.Assessment: Say(""); return true;
                case TrainingStage.Result:
                    // Revvy's ending plays before the result card.
                    if(boardResultAt>=0) { HideResults(); Say(""); return true; }
                    Say(""); ShowBossResults(); return true;
            }
            return true;
        }
        /// <summary>
        /// Aling Kuryenta speaks first, as the homeowner: what is wrong, in her own words, never how to
        /// fix it. Next hands over to the guide. True while it is still her turn.
        /// </summary>
        bool HomeownerFirst(string line)
        {
            if(houseWelcome!=0) return false;
            speaker.text="ALING KURYENTA"; Say(line);
            Button("Next",()=> { houseWelcome=1; boardStation.HomeownerSpeaking=false; dirty=true; }).interactable=stageElapsed>=1f;
            if(session.Stage==TrainingStage.Ready) Button("Back to missions",()=>MissionsRequested?.Invoke());
            return true;
        }
        void StartHouseJob()
        {
            if(IsRevvy) { StartRevvy(); return; }
            if(IsFloater) { StartFloater(); return; }
            if(IsOverload) { StartOverload(); return; }
            if(IsArchibald) { StartArchibald(); return; }
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            Command(session.Begin);
            dirty=true;
        }

        void ShowHouseLessonResults()
        {
            string key="lesson|"+session.MissionId;
            if(key==resultsKey && ResultsCardVisible) return;
            NewCard(1040,620,GameUi.SuccessBright);
            ResultsHeadline="OUTLET BASICS COMPLETE";
            CardText("Kicker","LOCATION 2 · "+HouseMissionTitle,16,GameUi.TextDim,48,36,900,24,FontStyle.Bold);
            CardText("Title",ResultsHeadline,48,GameUi.SuccessBright,48,62,960,62,FontStyle.Bold);
            CardText("Heading","YOU CAN NOW",15,GameUi.Accent,48,148,600,22,FontStyle.Bold);
            string[] items={"Switch off the house breaker and prove the wires dead","Land red on brass, white on silver, green on green",
                "Fit the outlet and check it live: 230, 230 and 0 V","Spot reversed polarity with the meter"};
            for(int i=0;i<items.Length;i++) {
                float y=182+i*72;
                var row=GameUi.Panel(resultsCard,"Skill "+i,GameUi.WithAlpha(GameUi.Inset,.9f),GameUi.BorderSoft,false);
                GameUi.TopLeft(row.rectTransform,48,y,944,60);
                var check=GameUi.Icon(row.rectTransform,"Check",GameUi.Skin.iconCheck,GameUi.SuccessBright,24);
                GameUi.Place(check.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(20,0),new Vector2(24,24));
                var text=GameUi.Label(row.rectTransform,"Skill",items[i],21,GameUi.Text,FontStyle.Bold,TextAnchor.MiddleLeft);
                GameUi.Stretch(text.rectTransform,60,0,16,0);
            }
            CardText("Next","Next: install the sala outlet yourself. No help this time.",19,GameUi.TextDim,48,478,944,30,FontStyle.Bold);
            CardButton("Next mission",()=>session.SelectMission(BoardAssessment.ResSoloMissionId),GameButtonKind.Primary);
            PrimaryName="Next mission";
            CardButton("Play again",()=> { session.ReplayOutlet(); boardStation.ResetPresentation(); });
            CardButton("Back to missions",()=>MissionsRequested?.Invoke());
            FinishCard(key);
        }
    }
}
