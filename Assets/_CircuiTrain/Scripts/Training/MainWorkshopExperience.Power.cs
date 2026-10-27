using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5 in the power plant's low-voltage distribution room: the panel introduction (the
    /// guide's clamp reads circuit 3 in the wireway and its breaker's rating, then the learner locks out
    /// the main, opens the panel, fits the schedule's breaker and wires the new fan's circuit), the solo
    /// panel job and Archibald the Arc, who brings back every earlier boss's trick. The work is the board
    /// station's; this part speaks, shows the guide's demonstration and frames it. Engr. Volt runs the
    /// room: he says what is wrong in his own words, never how to fix it. The introduction ends with a
    /// review of every earlier location's skills, all of which still count here. After Archibald, the
    /// campaign's ending plays once.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        static readonly Color ArcTint=new Color(.62f,.82f,1f);
        ResidentialHouse plantRoom;
        Animator voltAnimator;
        ArchibaldPerformance archibaldPerformance, archibaldPortraitPerformance;
        MadameShortEffects archibaldEffects, archibaldPortraitEffects;
        GameObject archibaldPortraitModel;
        Vector3 archibaldPortraitAt;
        Quaternion archibaldPortraitLook;
        /// <summary>Before a job: 0 while Engr. Volt says what is wrong, 1 once the guide sets the job.</summary>
        int plantWelcome;
        string plantWelcomeKey="";
        bool panelDemo;
        float panelDemoAt=-1;
        int panelDemoBeat=-1;
        string panelDemoLine="";
        /// <summary>The recap of what the learner did plays once, right after the fan is in (not after a replay).</summary>
        bool panelRecap, panelReplayed;
        TrainingStage plantStage;
        /// <summary>The campaign's ending has played after this Archibald result.</summary>
        string endingShownFor="";
        bool PowerMission => session.IsPowerMission;
        bool IsArchibald => session.IsArchibald;
        public bool ArchibaldInRoom => plantRoom!=null && plantRoom.Boss!=null && plantRoom.Boss.activeInHierarchy;
        public ArchibaldPerformance ArchibaldPerformance => archibaldPerformance;
        public bool ArchibaldPortraitVisible => BossPortraitVisible && archibaldPortraitModel!=null && archibaldPortraitModel.activeInHierarchy;

        void BuildPowerPresentation()
        {
            // Every room's signs now hide behind walls and covers like any surface.
            WorldText.ApplyToRooms();
            plantRoom=ResidentialHouse.FindPower();
            if(plantRoom!=null && plantRoom.Guide!=null) {
                voltAnimator=plantRoom.Guide.GetComponentInChildren<Animator>();
                // His model holds its arms out from the body; his idle lowers them to his sides.
                if(plantRoom.Guide.GetComponent<CharacterArmRest>()==null) plantRoom.Guide.AddComponent<CharacterArmRest>().Set(14,24);
            }
            if(plantRoom==null || plantRoom.Boss==null || boardCinematic==null) return;
            var arc=plantRoom.Boss;
            bool wasActive=arc.activeSelf;
            // Effects size themselves from his drawn body, so he is shown while they are made.
            arc.SetActive(true);
            if(portraitCamera!=null) {
                // His portrait is a plain copy, made before his own performance is attached.
                archibaldPortraitModel=Instantiate(arc,transform); archibaldPortraitModel.name="Archibald portrait actor";
                archibaldPortraitModel.transform.SetPositionAndRotation(new Vector3(9400,-9000,9010),Quaternion.Euler(0,180,0));
                archibaldPortraitModel.transform.localScale=arc.transform.lossyScale;
                foreach(var item in archibaldPortraitModel.GetComponentsInChildren<Transform>(true)) item.gameObject.layer=31;
                var centre=archibaldPortraitModel.transform.position+Vector3.up*1.15f;
                archibaldPortraitAt=centre+new Vector3(0,.05f,-2.3f); archibaldPortraitLook=Quaternion.LookRotation(centre-archibaldPortraitAt);
                archibaldPortraitPerformance=archibaldPortraitModel.AddComponent<ArchibaldPerformance>();
                archibaldPortraitPerformance.Audible=false; archibaldPortraitPerformance.Initialize(archibaldPortraitModel);
                archibaldPortraitEffects=MadameShortEffects.Create(transform,archibaldPortraitModel,31,ArcTint);
                archibaldPortraitEffects.Crackled+=()=>portraitFlash=1;
                archibaldPortraitModel.SetActive(false);
            }
            archibaldPerformance=arc.AddComponent<ArchibaldPerformance>(); archibaldPerformance.Initialize(arc);
            archibaldEffects=MadameShortEffects.Create(transform,arc,arc.layer,ArcTint);
            boardCinematic.SetArchibald(plantRoom,arc.transform,archibaldPerformance,archibaldEffects);
            arc.SetActive(wasActive);
        }

        void SyncPowerPresentation()
        {
            SyncArchibald();
            if(plantRoom==null || !PowerMission) { StopPanelDemo(); return; }
            // Each new job opens with Engr. Volt speaking first: nothing left over from before.
            string key=session.MissionId+"|"+session.Stage;
            if(key!=plantWelcomeKey) {
                panelRecap=session.IsPowerIntro && session.Stage==TrainingStage.IntroductionComplete && plantStage==TrainingStage.BoardGuided && !panelReplayed
                    && plantWelcomeKey.StartsWith(session.MissionId+"|");
                if(panelRecap) explainFor=null;
                plantWelcomeKey=key; plantWelcome=0;
                var stage=session.Stage;
                if(stage==TrainingStage.Orientation || stage==TrainingStage.Ready || stage==TrainingStage.Result || stage==TrainingStage.IntroductionComplete)
                    boardStation.ResetPresentation();
            }
            plantStage=session.Stage;
            if(session.Stage==TrainingStage.BoardGuided) panelReplayed=session.ReplayingPanel;
            boardStation.HomeownerSpeaking=plantWelcome==0;
            if(session.IsPowerIntro && session.Stage==TrainingStage.BoardDemonstration && !panelDemo) StartPanelDemo();
            if(session.Stage!=TrainingStage.BoardDemonstration && panelDemo) StopPanelDemo();
        }
        void StartPanelDemo()
        {
            panelDemo=true; panelDemoAt=Time.unscaledTime; panelDemoBeat=-1; panelDemoLine=""; ResetDemoReading();
            boardStation.ResetPresentation();
        }
        void StopPanelDemo()
        {
            if(!panelDemo) return;
            panelDemo=false; panelDemoAt=-1; panelDemoBeat=-1; panelDemoLine=""; ResetDemoReading();
            boardStation.PointOut(null,""); boardStation.HideCurrent();
            var board=boardStation.State?.Board;
            if(board!=null) boardStation.ShowMeter(MeterMode.Off,null,null,board);
        }
        bool PanelBeat(int index,float at,float elapsed) => ReadBeat(ref panelDemoBeat,index,at,elapsed);

        /// <summary>The guide's clamp on circuit 3 in the wireway, then its breaker's rating, then the fan's empty slot. It waits for the pause menu.</summary>
        void UpdatePanelDemo()
        {
            if(!panelDemo) return;
            if(DemoHeld) { panelDemoAt+=Time.unscaledDeltaTime; return; }
            float t=Time.unscaledTime-panelDemoAt;
            var board=session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.PowerIntro);
            var fixture=boardStation.HouseFixture;
            if(PanelBeat(0,0,t)) {
                boardStation.Focus(BoardZone.Panel); boardStation.ShowMeter(MeterMode.Amps,BoardPoint.BL,BoardPoint.BL,board);
                boardStation.ShowCurrent(board,null,0,false);
                panelDemoLine="Watch the clamp meter, on A~. Its jaw closes round ONE wire: circuit 3's red wire, here in the wireway on its way to its breaker. It reads "+boardStation.MeterDisplay+" A: the dehumidifier on outlet C.";
                WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            }
            if(PanelBeat(1,7.5f,t) && fixture!=null) {
                boardStation.ShowMeter(MeterMode.Off,null,null,board);
                boardStation.PointOut(fixture.SlotPosition('B'),"C20 · CIRCUIT 3");
                panelDemoLine="Its breaker is a C20: 20 A, what the schedule gives its 3.5 mm² wire. 13.8 A is under 20 A, so the wire stays cool and the breaker stays on.";
            }
            if(PanelBeat(2,14f,t) && fixture!=null) {
                boardStation.PointOut(fixture.SlotPosition('A'),"CIRCUIT 5 · EMPTY SLOT");
                panelDemoLine="Circuit 5, the new exhaust fan, has no breaker yet. Your turn: main OFF, your lock and tag on it, the dead-front off, prove it dead, the schedule's 20 A breaker in, then wire, test, close and power it. The clamp proves it last.";
            }
            if(ReadEnd(21f,t)) { StopPanelDemo(); Command(session.BoardDemonstrationCompleted); }
        }

        void UpdatePowerPresentation()
        {
            if(plantRoom==null) return;
            if(voltAnimator!=null) voltAnimator.SetBool("Talk",PowerMission && plantWelcome==0 && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready
                || session.Stage==TrainingStage.IntroductionComplete && panelRecap));
            if(!PowerMission) return;
            UpdateExplanation();
            UpdatePanelDemo();
            if(panelDemo && RequestedLine!=panelDemoLine) dirty=true;
            if(session.IsPowerIntro && session.Stage==TrainingStage.BoardGuided && RequestedLine!=boardStation.GuideLine) dirty=true;
        }

        string PowerMissionTitle => session.MissionId==BoardAssessment.PwrIntroMissionId ? "MISSION 1 · THE NEW CIRCUIT"
            : session.MissionId==BoardAssessment.PwrSoloMissionId ? "MISSION 2 · THE BREAKER THAT NEVER TRIPS":"MISSION 3 · ARCHIBALD THE ARC";
        string PowerMissionPhase => session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage switch {
            TrainingStage.Orientation => "THE JOB",
            TrainingStage.BoardGuided => session.PanelLesson.Build.IsolationVerified ? (session.ReplayingPanel ? "PRACTICE · THE NEW CIRCUIT":"FIT THE BREAKER · WIRE THE FAN"):"MAIN OFF · LOCK · PROVE IT DEAD",
            TrainingStage.BoardDemonstration => "WATCH · THE CLAMP METER",
            TrainingStage.IntroductionComplete => "MISSION COMPLETE",
            TrainingStage.Ready => "READY",
            TrainingStage.Assessment => "NO HELP · YOU'RE ON YOUR OWN",
            TrainingStage.Result => "SAVED RESULT",
            _ => "" };

        bool DrawPowerControls()
        {
            var stage=session.Stage;
            if(stage!=TrainingStage.Result && stage!=TrainingStage.IntroductionComplete && !StepsCardVisible) HideResults();
            if(session.IsPowerIntro) {
                switch(stage) {
                    case TrainingStage.Orientation:
                        if(VoltFirst("Good afternoon. I'm Engr. Volt, I run this room. The switchgear runs hot, so we put a new exhaust fan up there, but its circuit in the panel was never finished. I keep the plant running; I don't open panels. Can you finish it properly?")) return true;
                        if(HouseExplanation()) return true;
                        if(RememberFirst()) return true;
                        speaker.text="GUIDE";
                        Say("The panel is live now. First the guide reads circuit 3 with the clamp. Then it's your turn: main OFF, your own lock and tag on it, prove it dead, fit the right breaker and land the fan's three wires.");
                        Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1f; return true;
                    case TrainingStage.BoardGuided:
                        speaker.text=session.PanelLesson.Build.IsolationVerified ? "GUIDE · FIT THE BREAKER, WIRE THE FAN":"GUIDE · MAIN OFF, LOCK, PROVE IT DEAD";
                        Say(boardStation.GuideLine); return true;
                    case TrainingStage.BoardDemonstration:
                        speaker.text="WATCH · THE CLAMP METER"; Say(panelDemoLine); DemoNext(); return true;
                    case TrainingStage.IntroductionComplete:
                        if(panelRecap) {
                            HideResults();
                            if(VoltFirst("Ayos! I can feel the air moving already, and the room's lights never even blinked. So what exactly did you do in there?")) return true;
                            if(HouseExplanation()) return true;
                            panelRecap=false;
                        }
                        speaker.text="PANEL COMPLETE"; Say("");
                        ShowPowerLessonResults(); return true;
                }
                return true;
            }
            bool archibald=IsArchibald;
            switch(stage) {
                case TrainingStage.Ready:
                    if(VoltFirst(archibald ? "Something is very wrong in here. The panel is open and humming, the lights keep flickering, and I saw a figure made of sparks standing in front of it. I'm not going near that panel."
                        :"It's outlet C again. The dehumidifier keeps stopping, the outlet's wire is hot to the touch and smells burnt, and the breaker never trips. That can't be right.")) return true;
                    if(HouseExplanation()) return true;
                    if(RememberFirst()) return true;
                    speaker.text="GUIDE";
                    Say(archibald ? "That's Archibald the Arc. He brought back every trick you have beaten, in one panel. It is open and live: touch nothing inside until it is off, locked and proved dead. No help this time: every mistake costs HP."
                        :"Same panel, no help this time. Main off and locked, prove it dead, find what's wrong on circuit 3, fix it, test, close and power it, and prove it with the clamp. Every mistake costs HP, and under 60 you start over.");
                    Button("Start",StartHouseJob);
                    Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                case TrainingStage.Assessment: Say(""); return true;
                case TrainingStage.Result:
                    if(boardResultAt>=0) { HideResults(); Say(""); return true; }
                    Say(""); ShowBossResults(); return true;
            }
            return true;
        }
        /// <summary>Engr. Volt speaks first, as the one who runs the room: what is wrong, in his own words. Next hands over to the guide.</summary>
        bool VoltFirst(string line)
        {
            if(plantWelcome!=0) return false;
            speaker.text="ENGR. VOLT"; Say(line);
            Button("Next",()=> { plantWelcome=1; boardStation.HomeownerSpeaking=false; dirty=true; }).interactable=stageElapsed>=1f;
            if(session.Stage==TrainingStage.Ready) Button("Back to missions",()=>MissionsRequested?.Invoke());
            return true;
        }

        // ---------------------------------------------------------------- the guide's explanations in the power room
        /// <summary>The room as <paramref name="board"/>, the camera on <paramref name="zone"/>, its currents drawn.</summary>
        void ShowPlant(WiringBoard board,BoardZone zone,bool current=true)
        {
            boardStation.ShowOverride(board,0); boardStation.ClearFrame(); boardStation.Focus(zone);
            if(current) boardStation.ShowCurrent(board,null,0,false); else boardStation.HideCurrent();
        }
        static WiringBoard FinishedPanel() => WiringBoard.Completed(BoardLayout.PowerPanel).Power(BreakerState.On,true);
        /// <summary>The fan tapped under circuit 3's screws, on a 40 A breaker: 21 A on 3.5 mm² wire that never trips.</summary>
        static WiringBoard OversizedAndOverloaded() => FinishedPanel().Slot('A',0,false).Slot('B',40,true)
            .Landed(BoardPoint.ALine,BoardPoint.BL,StripLength.Good,WireWrap.Clockwise,true,true)
            .Landed(BoardPoint.ANeutral,BoardPoint.BN,StripLength.Good,WireWrap.Clockwise,true,true);
        Vector3 PanelScrew(BoardPoint screw) => boardStation.HouseFixture.ScrewPosition(screw);

        /// <summary>
        /// The room's introduction: the plan and its schedule, the breaker sized to its wire, what a
        /// breaker too big does, how a circuit lands in a panel, the main locked out, and everything from
        /// the earlier locations, which all still counts here.
        /// </summary>
        ExplainBeat[] PlantBeats()
        {
            var start=BoardScenarios.Start(BoardScenario.PowerIntro).Copy();
            var finished=FinishedPanel();
            var hot=OversizedAndOverloaded();
            var open=finished.Copy().Power(BreakerState.Off,true).Locked(true).Fit('A',false);
            var locked=finished.Copy().Power(BreakerState.Off,true).Locked(true);
            var fixture=boardStation.HouseFixture;
            return new[]{
                new ExplainBeat {Heading="READ THE PLAN AND ITS SCHEDULE",MinSeconds=11f,
                    Line="Here is this room's plan, in standard symbols. DP-1 is the panelboard. Each home run has its circuit number: 1 for the lights, 3 for outlet C, 5 for the new exhaust fan. Beside it, the panel schedule: each circuit's breaker and wire.",
                    Enter=()=> { ShowPlant(start,BoardZone.Overview,false); ShowPlanMark(PlanMark.Panel,"PANELBOARD · DP-1"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) ShowRealPart(BoardZone.Panel,fixture.PanelCentre,"PANEL DP-1");
                        if(Moment(1,4.4f,t)) ShowPlanMark(PlanMark.Fan,"EXHAUST FAN · CIRCUIT 5");
                        if(Moment(2,6.6f,t)) ShowRealPart(BoardZone.Overview,fixture.FanCentre,"THE NEW FAN");
                        if(Moment(3,8.8f,t)) ShowPlanMark(PlanMark.Schedule,"PANEL SCHEDULE");
                    }},
                new ExplainBeat {Heading="THE BREAKER PROTECTS THE WIRE",MinSeconds=7f,
                    Line="A breaker is sized to the wire it feeds, not to the load: 2.0 mm² wire (AWG 14) gets 15 A, 3.5 mm² (AWG 12) gets 20 A, 5.5 mm² (AWG 10) gets 30 A. That is the Philippine Electrical Code's rule. So circuits 3 and 5, on 3.5 mm², each get 20 A.",
                    Enter=()=> { ShowPlant(start,BoardZone.Overview,false); ShowPlanMark(PlanMark.WireTable,"WIRE SIZE → BREAKER"); },
                    Tick=t=> { if(Moment(0,4f,t)) ShowRealPart(BoardZone.Panel,fixture.TrayPosition(WiringBoard.ScheduleAmps),"20 A · FOR 3.5 mm²"); }},
                new ExplainBeat {Heading="A BREAKER TOO BIG",MinSeconds=7f,
                    Line="Put a 40 A breaker on 3.5 mm² wire and load it past 20 A: the wire runs hot, its insulation browns, and the breaker never trips, because 40 A is never reached. A 20 A breaker would have tripped and saved the wire.",
                    Enter=()=> { ShowPlant(hot,BoardZone.Panel); boardStation.PointOut(fixture.SlotPosition('B'),"40 A ON 3.5 mm² · 21 A"); }},
                new ExplainBeat {Heading="A CIRCUIT IN A PANEL",MinSeconds=6f,
                    Line="Each circuit lands in three places: its red wire on its own breaker's screw, its white wire on the neutral bar, its green wire on the ground bar. One wire under each screw, hooked clockwise and tight.",
                    Enter=()=> { ShowPlant(open,BoardZone.PanelBreakers,false); boardStation.PointOut(PanelScrew(BoardPoint.BL),"RED · ON ITS BREAKER"); },
                    Tick=t=> {
                        if(Moment(0,2f,t)) { boardStation.Focus(BoardZone.PanelBars); boardStation.PointOut(PanelScrew(BoardPoint.BN),"WHITE · NEUTRAL BAR"); }
                        if(Moment(1,4f,t)) boardStation.PointOut(PanelScrew(BoardPoint.BG),"GREEN · GROUND BAR");
                    }},
                new ExplainBeat {Heading="MAIN OFF, LOCKED, PROVED DEAD",MinSeconds=6f,
                    Line="The main breaker feeds everything in the panel. Before the dead-front comes off: main OFF, your own lock and tag on it, then prove the bus dead with the meter: black on the neutral bar, red on the bus. Only then do your hands go in.",
                    Enter=()=> { ShowPlant(finished.Copy().Power(BreakerState.Off,true),BoardZone.Panel,false); boardStation.PointOut(fixture.LockoutStationPosition,"YOUR LOCK AND TAG"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) {
                            boardStation.ShowOverride(locked,0); WorkshopSoundPlayer.Play(WorkshopCue.Lock);
                            if(fixture.LockTarget!=null) boardStation.PointOut(fixture.LockTarget.position,"MAIN · LOCKED OUT");
                        }
                    }},
                new ExplainBeat {Heading="EVERYTHING YOU KNOW STILL COUNTS",MinSeconds=9f,
                    Line="Every skill from before is part of this job. Strip about 2 cm and hook clockwise (Location 1). Each wire on its own colour's screw (Location 2). Bond the metal and prove it with Ω (Location 3). Lock out and prove it with the clamp (Location 4). Every earlier mistake still costs HP.",
                    Enter=()=> { ShowPlant(open,BoardZone.PanelBreakers,false); boardStation.PointOut(PanelScrew(BoardPoint.BL),"STRIP 2 cm · HOOK CLOCKWISE"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) { boardStation.Focus(BoardZone.PanelBars); boardStation.PointOut(PanelScrew(BoardPoint.BG),"GREEN ON GREEN"); }
                        if(Moment(1,4.4f,t)) boardStation.PointOut(PanelScrew(BoardPoint.PanelBond),"THE PANEL'S BOND");
                        if(Moment(2,6.6f,t)) { boardStation.Focus(BoardZone.Panel); if(fixture.LockTarget!=null) boardStation.PointOut(fixture.LockTarget.position,"LOCK OUT"); }
                    }},
            };
        }
        /// <summary>After the introduction, on the learner's own finished panel: what they did, one step at a time.</summary>
        ExplainBeat[] PlantRecapBeats()
        {
            var done=(session.BoardState?.Board ?? FinishedPanel()).Copy();
            var off=done.Copy().Power(BreakerState.Off,true).Fit('A',false);
            var locked=done.Copy().Power(BreakerState.Off,true).Locked(true);
            var fixture=boardStation.HouseFixture;
            return new[]{
                new ExplainBeat {Heading="WHAT YOU DID · 1 · OFF, LOCKED, PROVED DEAD",MinSeconds=2.5f,
                    Line="You switched the main off, put your own lock and tag on it, took the dead-front off and proved the bus dead. Only then did your hands go inside.",
                    Enter=()=> { ShowPlant(locked,BoardZone.Panel,false); if(fixture.LockTarget!=null) boardStation.PointOut(fixture.LockTarget.position,"YOUR LOCK"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 2 · THE RIGHT BREAKER",MinSeconds=2.5f,
                    Line="You took the 20 A breaker the schedule asks for, the right size for 3.5 mm² wire, and snapped it into circuit 5's slot.",
                    Enter=()=> { ShowPlant(off,BoardZone.PanelBreakers,false); boardStation.PointOut(fixture.SlotPosition('A'),"20 A · CIRCUIT 5"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 3 · THE FAN'S WIRES",MinSeconds=2.5f,
                    Line="Red on the breaker, white on the neutral bar, green on the ground bar: each stripped fresh, hooked clockwise and tight.",
                    Enter=()=> { ShowPlant(off,BoardZone.PanelBars,false); boardStation.PointOut(PanelScrew(BoardPoint.AN),"WHITE · NEUTRAL BAR"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 4 · TESTED, POWERED, PROVED",MinSeconds=3f,
                    Line="Ω before power, the dead-front back on, your lock off, the main and circuit 5 on. Last, the clamp proved it: about 7.2 A for the fan, far under its wire's 20 A.",
                    Enter=()=> { ShowPlant(done,BoardZone.Panel); boardStation.ShowMeter(MeterMode.Amps,BoardPoint.AL,BoardPoint.AL,done); boardStation.PointOut(fixture.ClampPosition(BoardPoint.AL),"7.2 A · UNDER 20 A"); }},
            };
        }
        /// <summary>Before Archibald: what he has done to the panel, shown as it is now.</summary>
        ExplainBeat[] ArchibaldBeats()
        {
            var board=(session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.Archibald)).Copy();
            var fixture=boardStation.HouseFixture;
            return new[]{
                new ExplainBeat {Heading="READ THE SCHEDULE",MinSeconds=5f,
                    Line="The schedule gives circuit 3 and circuit 5 a 20 A breaker each, on 3.5 mm² wire: one circuit, one breaker. Archibald ignored all of it.",
                    Enter=()=> { ShowPlant(board,BoardZone.Overview,false); ShowPlanMark(PlanMark.Schedule,"PANEL SCHEDULE"); }},
                new ExplainBeat {Heading="ARCHIBALD'S TRICKS",MinSeconds=8f,
                    Line="Lord Overload's: the fan tapped under circuit 3's screws, two wires on each. His own: a 40 A breaker on 3.5 mm² wire. The Floater's: the panel's bond loose. And Madame Short's and Revvy's are in there too.",
                    Enter=()=> { ShowPlant(board,BoardZone.Panel); boardStation.PointOut(fixture.SlotPosition('B'),"FAN TAPPED ON · 40 A BREAKER"); },
                    Tick=t=> { if(Moment(0,3.5f,t)) boardStation.PointOut(PanelScrew(BoardPoint.PanelBond),"BOND LOOSE"); }},
                new ExplainBeat {Heading="OPEN AND LIVE",MinSeconds=4f,
                    Line="He left the panel open and live. The clamp can read it from the wireway without touching anything. Inside the panel: nothing, until it is off, locked and proved dead.",
                    Enter=()=> { ShowPlant(board,BoardZone.Panel); boardStation.PointOut(fixture.WirewayCentre,"THE WIREWAY · CLAMP HERE"); }},
            };
        }

        // ---------------------------------------------------------------- Archibald the Arc
        /// <summary>He is in the room for his whole mission, from his entrance until he goes out.</summary>
        void ShowArchibald()
        {
            if(plantRoom==null || plantRoom.Boss==null) return;
            bool cinematic=boardCinematic.Active && boardCinematic.ArchibaldCinematic;
            bool show=IsArchibald && (session.Stage==TrainingStage.Assessment || cinematic || session.Stage==TrainingStage.Result && !boardCinematic.ArchibaldGone && !boardCinematic.EndingPlaying);
            if(plantRoom.Boss.activeSelf!=show) plantRoom.Boss.SetActive(show);
        }
        void SyncArchibald()
        {
            ShowArchibald();
            if(IsArchibald && session.Stage==TrainingStage.Ready && !boardCinematic.Active) {
                boardCinematic.ResetArchibald();
                archibaldPerformance?.SetHealth(1); archibaldPortraitPerformance?.SetHealth(1);
                archibaldPerformance?.SetPresentation(BossReaction.Idle); archibaldPortraitPerformance?.SetPresentation(BossReaction.Idle);
            }
        }
        /// <summary>The workshop is closing: Archibald lives in the power room, so his body, voice and sparks are put away here.</summary>
        void PutArchibaldAway()
        {
            archibaldPerformance?.SetPaused(true);
            if(archibaldEffects!=null) archibaldEffects.Ambient=false;
            if(archibaldPortraitEffects!=null) archibaldPortraitEffects.Ambient=false;
            if(plantRoom!=null && plantRoom.Boss!=null && plantRoom.Boss.activeSelf) plantRoom.Boss.SetActive(false);
        }
        /// <summary>His HUD: the health bar, the live portrait in the bar's frame, his ambient crackle.</summary>
        void ApplyArchibaldHud(bool fight,bool paused)
        {
            ShowArchibald();
            bool arc=fight && IsArchibald;
            if(archibaldPortraitModel!=null && archibaldPortraitModel.activeSelf!=arc) archibaldPortraitModel.SetActive(arc);
            if(portraitCamera!=null && arc) portraitCamera.transform.SetPositionAndRotation(archibaldPortraitAt,archibaldPortraitLook);
            if(archibaldEffects!=null) archibaldEffects.Ambient=arc && !paused;
            if(archibaldPortraitEffects!=null) archibaldPortraitEffects.Ambient=arc && !paused;
            archibaldPerformance?.SetPaused(IsArchibald && paused); archibaldPortraitPerformance?.SetPaused(paused);
            if(!(IsArchibald && ArchibaldInRoom && !paused) && archibaldEffects!=null && !boardCinematic.ArchibaldCinematic) archibaldEffects.Ambient=false;
        }
        void UpdateArchibaldHealth(BoardMissionState state)
        {
            bossLabel.text="ARCHIBALD THE ARC"; bossValue.text=Mathf.RoundToInt(state.BossHealth01*100)+"%";
            bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
            archibaldPerformance?.SetHealth(state.BossHealth01); archibaldPortraitPerformance?.SetHealth(state.BossHealth01);
        }
        void ReactArchibald(BossReaction reaction)
        {
            archibaldPerformance?.SetPresentation(reaction,true); archibaldPortraitPerformance?.SetPresentation(reaction,true);
            if(reaction==BossReaction.Laugh) { archibaldEffects?.Crackle(1.5f); archibaldPortraitEffects?.Crackle(1.5f); }
            else if(reaction==BossReaction.Hurt) { archibaldEffects?.Burst(.7f); archibaldPortraitEffects?.Burst(.6f); }
        }
        /// <summary>Start: the open panel crackles, the arc grows into him, then the fight begins.</summary>
        void StartArchibald()
        {
            if(boardCinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            boardCinematic.ResetArchibald();
            if(plantRoom!=null && plantRoom.Boss!=null) plantRoom.Boss.SetActive(true);
            archibaldPerformance?.SetHealth(1); archibaldPortraitPerformance?.SetHealth(1);
            boardCinematic.PlayArchibaldEntrance(()=> { Command(session.Begin); BossArrived(); });
            dirty=true;
        }
        /// <summary>After his defeat the first time, the campaign's ending plays; then the result card.</summary>
        void ArchibaldDefeated(string resultId)
        {
            boardStation.ResetPresentation();
            if(endingShownFor!=resultId && !ReplayingMission) { endingShownFor=resultId; PlayEnding(); }
            dirty=true;
        }
        public void PlayEnding()
        {
            if(boardCinematic.Active) return;
            boardStation.ResetPresentation();
            boardCinematic.PlayEnding(()=> { boardStation.ResetPresentation(); dirty=true; });
        }

        void ShowPowerLessonResults()
        {
            string key="lesson|"+session.MissionId;
            if(key==resultsKey && ResultsCardVisible) return;
            NewCard(1040,620,GameUi.SuccessBright);
            ResultsHeadline="PANEL COMPLETE";
            CardText("Kicker","LOCATION 5 · "+PowerMissionTitle,16,GameUi.TextDim,48,36,900,24,FontStyle.Bold);
            CardText("Title",ResultsHeadline,48,GameUi.SuccessBright,48,62,960,62,FontStyle.Bold);
            CardText("Heading","YOU CAN NOW",15,GameUi.Accent,48,148,600,22,FontStyle.Bold);
            string[] items={"Size a breaker to its wire: 3.5 mm² gets 20 A","Lock out the main and prove the bus dead",
                "Land a circuit: breaker, neutral bar, ground bar","Prove each circuit with the clamp"};
            for(int i=0;i<items.Length;i++) {
                float y=182+i*72;
                var row=GameUi.Panel(resultsCard,"Skill "+i,GameUi.WithAlpha(GameUi.Inset,.9f),GameUi.BorderSoft,false);
                GameUi.TopLeft(row.rectTransform,48,y,944,60);
                var check=GameUi.Icon(row.rectTransform,"Check",GameUi.Skin.iconCheck,GameUi.SuccessBright,24);
                GameUi.Place(check.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(20,0),new Vector2(24,24));
                var text=GameUi.Label(row.rectTransform,"Skill",items[i],21,GameUi.Text,FontStyle.Bold,TextAnchor.MiddleLeft);
                GameUi.Stretch(text.rectTransform,60,0,16,0);
            }
            CardText("Next","Next: fix the breaker that never trips yourself. No help this time.",19,GameUi.TextDim,48,478,944,30,FontStyle.Bold);
            CardButton("Next mission",()=>session.SelectMission(BoardAssessment.PwrSoloMissionId),GameButtonKind.Primary);
            PrimaryName="Next mission";
            CardButton("Play again",()=> { session.ReplayPanel(); boardStation.ResetPresentation(); });
            CardButton("Back to missions",()=>MissionsRequested?.Invoke());
            FinishCard(key);
        }
    }
}
