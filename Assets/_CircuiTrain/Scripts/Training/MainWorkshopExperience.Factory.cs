using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4 in the factory's maintenance bay: the lighting introduction (the guide's clamp reads
    /// the live row, then the learner locks out and wires the new light), the solo lighting job and
    /// Lord Overload. The work is the board station's; this part speaks, shows the guide's
    /// demonstration and frames it. Kuya Jouel runs the bay: he says what is wrong in his own words,
    /// never how to fix it. The current is always drawn as the load flow has it, every light's share
    /// on its own wire and their total on the home run, so it can be seen adding up.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        static readonly Color OverloadTint=new Color(1f,.6f,.2f);
        ResidentialHouse bayRoom;
        Animator jouelAnimator;
        OverloadPerformance overloadPerformance, overloadPortraitPerformance;
        MadameShortEffects overloadEffects, overloadPortraitEffects;
        GameObject overloadPortraitModel;
        Vector3 overloadPortraitAt;
        Quaternion overloadPortraitLook;
        /// <summary>Before a job: 0 while Kuya Jouel says what is wrong, 1 once the guide sets the job.</summary>
        int bayWelcome;
        string bayWelcomeKey="";
        bool clampDemo;
        float clampDemoAt=-1;
        int clampDemoBeat=-1;
        string clampDemoLine="";
        /// <summary>The recap of what the learner did plays once, right after the light is in (not after a replay).</summary>
        bool lightRecap, lightReplayed;
        TrainingStage bayStage;
        bool FactoryMission => session.IsFactoryMission;
        bool IsOverload => session.IsFactoryMission && session.MissionId==BoardAssessment.OverloadMissionId;
        public bool OverloadInRoom => bayRoom!=null && bayRoom.Boss!=null && bayRoom.Boss.activeInHierarchy;
        public OverloadPerformance OverloadPerformance => overloadPerformance;
        public bool OverloadPortraitVisible => BossPortraitVisible && overloadPortraitModel!=null && overloadPortraitModel.activeInHierarchy;

        void BuildFactoryPresentation()
        {
            bayRoom=ResidentialHouse.FindFactory();
            if(bayRoom!=null && bayRoom.Guide!=null) jouelAnimator=bayRoom.Guide.GetComponentInChildren<Animator>();
            if(bayRoom==null || bayRoom.Boss==null || boardCinematic==null) return;
            var lord=bayRoom.Boss;
            bool wasActive=lord.activeSelf;
            // Effects size themselves from his drawn body, so he is shown while they are made.
            lord.SetActive(true);
            if(portraitCamera!=null) {
                // His portrait is a plain copy, made before his own performance is attached.
                overloadPortraitModel=Instantiate(lord,transform); overloadPortraitModel.name="Lord Overload portrait actor";
                overloadPortraitModel.transform.SetPositionAndRotation(new Vector3(9200,-9000,9010),Quaternion.Euler(0,180,0));
                overloadPortraitModel.transform.localScale=lord.transform.lossyScale;
                foreach(var item in overloadPortraitModel.GetComponentsInChildren<Transform>(true)) item.gameObject.layer=31;
                var centre=overloadPortraitModel.transform.position+Vector3.up*1.25f;
                overloadPortraitAt=centre+new Vector3(0,.05f,-2.4f); overloadPortraitLook=Quaternion.LookRotation(centre-overloadPortraitAt);
                overloadPortraitPerformance=overloadPortraitModel.AddComponent<OverloadPerformance>();
                overloadPortraitPerformance.Audible=false; overloadPortraitPerformance.Initialize(overloadPortraitModel);
                overloadPortraitEffects=MadameShortEffects.Create(transform,overloadPortraitModel,31,OverloadTint);
                overloadPortraitEffects.Crackled+=()=>portraitFlash=1;
                overloadPortraitModel.SetActive(false);
            }
            overloadPerformance=lord.AddComponent<OverloadPerformance>(); overloadPerformance.Initialize(lord);
            overloadEffects=MadameShortEffects.Create(transform,lord,lord.layer,OverloadTint);
            boardCinematic.SetOverload(bayRoom,lord.transform,overloadPerformance,overloadEffects);
            lord.SetActive(wasActive);
        }

        void SyncFactoryPresentation()
        {
            SyncOverload();
            if(bayRoom==null || !FactoryMission) { StopClampDemo(); return; }
            // Each new job opens with Kuya Jouel speaking first, from the bay floor: nothing left over from before.
            string key=session.MissionId+"|"+session.Stage;
            if(key!=bayWelcomeKey) {
                lightRecap=session.IsFactoryIntro && session.Stage==TrainingStage.IntroductionComplete && bayStage==TrainingStage.BoardGuided && !lightReplayed
                    && bayWelcomeKey.StartsWith(session.MissionId+"|");
                if(lightRecap) explainFor=null;
                bayWelcomeKey=key; bayWelcome=0;
                var stage=session.Stage;
                if(stage==TrainingStage.Orientation || stage==TrainingStage.Ready || stage==TrainingStage.Result || stage==TrainingStage.IntroductionComplete)
                    boardStation.ResetPresentation();
            }
            bayStage=session.Stage;
            if(session.Stage==TrainingStage.BoardGuided) lightReplayed=session.ReplayingLight;
            boardStation.HomeownerSpeaking=bayWelcome==0;
            if(session.IsFactoryIntro && session.Stage==TrainingStage.BoardDemonstration && !clampDemo) StartClampDemo();
            if(session.Stage!=TrainingStage.BoardDemonstration && clampDemo) StopClampDemo();
        }
        void StartClampDemo()
        {
            clampDemo=true; clampDemoAt=Time.unscaledTime; clampDemoBeat=-1; clampDemoLine=""; ResetDemoReading();
            boardStation.ResetPresentation();
        }
        void StopClampDemo()
        {
            if(!clampDemo) return;
            clampDemo=false; clampDemoAt=-1; clampDemoBeat=-1; clampDemoLine=""; ResetDemoReading();
            boardStation.PointOut(null,""); boardStation.HideCurrent();
            var board=boardStation.State?.Board;
            if(board!=null) boardStation.ShowMeter(MeterMode.Off,null,null,board);
        }
        bool ClampBeat(int index,float at,float elapsed) => ReadBeat(ref clampDemoBeat,index,at,elapsed);

        /// <summary>The guide's clamp on the live row, as timed beats: the home run, then one light's own feed. It waits for the pause menu.</summary>
        void UpdateClampDemo()
        {
            if(!clampDemo) return;
            if(DemoHeld) { clampDemoAt+=Time.unscaledDeltaTime; return; }
            float t=Time.unscaledTime-clampDemoAt;
            var board=session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.FactoryIntro);
            if(ClampBeat(0,0,t)) {
                boardStation.Focus(BoardZone.Panel); boardStation.ShowMeter(MeterMode.Amps,BoardPoint.HomeRun,BoardPoint.HomeRun,board);
                boardStation.ShowCurrent(board,null,0,false);
                clampDemoLine="Watch the clamp meter, on A~. Its jaw closes round ONE wire, circuit 7's red home run, and reads the current through it without touching the copper: "+boardStation.MeterDisplay+" A. That is the whole row.";
                WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            }
            if(ClampBeat(1,7f,t)) {
                boardStation.Focus(BoardZone.OutletB); boardStation.ShowMeter(MeterMode.Amps,BoardPoint.BLine,BoardPoint.BLine,board);
                clampDemoLine="Now round light B's own red wire: "+boardStation.MeterDisplay+" A, one LED batten. Five lights at 0.16 A each make the 0.80 A on the home run: the currents add up.";
                WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            }
            if(ClampBeat(2,14f,t)) {
                boardStation.ShowMeter(MeterMode.Off,null,null,board); boardStation.Focus(BoardZone.OutletA);
                boardStation.PointOut(boardStation.HouseFixture.OutletCentre('A'),"THE NEW LIGHT A");
                clampDemoLine="Your turn: wire the new light A into the row. Lighting breaker OFF, your lock and tag on it, prove it dead, then wire, test, close and power it. The clamp proves it last.";
            }
            if(ReadEnd(20f,t)) { StopClampDemo(); Command(session.BoardDemonstrationCompleted); }
        }

        void UpdateFactoryPresentation()
        {
            if(bayRoom==null) return;
            if(jouelAnimator!=null) jouelAnimator.SetBool("Talk",FactoryMission && bayWelcome==0 && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready
                || session.Stage==TrainingStage.IntroductionComplete && lightRecap));
            if(!FactoryMission) return;
            UpdateExplanation();
            UpdateClampDemo();
            if(clampDemo && RequestedLine!=clampDemoLine) dirty=true;
            if(session.IsFactoryIntro && session.Stage==TrainingStage.BoardGuided && RequestedLine!=boardStation.GuideLine) dirty=true;
        }

        string FactoryMissionTitle => session.MissionId==BoardAssessment.FacIntroMissionId ? "MISSION 1 · THE NEW LIGHT"
            : session.MissionId==BoardAssessment.FacSoloMissionId ? "MISSION 2 · THE FLICKERING ROW":"MISSION 3 · LORD OVERLOAD";
        string FactoryMissionPhase => session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage switch {
            TrainingStage.Orientation => "THE JOB",
            TrainingStage.BoardGuided => session.LightLesson.Build.IsolationVerified ? (session.ReplayingLight ? "PRACTICE · WIRE THE LIGHT":"WIRE THE NEW LIGHT"):"OFF · LOCK · PROVE IT DEAD",
            TrainingStage.BoardDemonstration => "WATCH · THE CLAMP METER",
            TrainingStage.IntroductionComplete => "MISSION COMPLETE",
            TrainingStage.Ready => "READY",
            TrainingStage.Assessment => "NO HELP · YOU'RE ON YOUR OWN",
            TrainingStage.Result => "SAVED RESULT",
            _ => "" };

        bool DrawFactoryControls()
        {
            var stage=session.Stage;
            if(stage!=TrainingStage.Result && stage!=TrainingStage.IntroductionComplete && !StepsCardVisible) HideResults();
            if(session.IsFactoryIntro) {
                switch(stage) {
                    case TrainingStage.Orientation:
                        if(JouelFirst("Magandang hapon! We hung a new LED light over the machine table, but nobody has wired it. My people work the grinder and the drill under there, so they need good light. I run machines, not wiring. Can you hook it up properly?")) return true;
                        if(HouseExplanation()) return true;
                        if(RememberFirst()) return true;
                        speaker.text="GUIDE";
                        Say("The row is live now. First the guide reads it with the clamp meter. Then it's your turn: lighting breaker OFF, your own lock and tag on it, prove light A dead, and wire it.");
                        Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1f; return true;
                    case TrainingStage.BoardGuided:
                        speaker.text=session.LightLesson.Build.IsolationVerified ? "GUIDE · WIRE THE NEW LIGHT":"GUIDE · OFF, LOCK, PROVE IT DEAD";
                        Say(boardStation.GuideLine); return true;
                    case TrainingStage.BoardDemonstration:
                        speaker.text="WATCH · THE CLAMP METER"; Say(clampDemoLine); DemoNext(); return true;
                    case TrainingStage.IntroductionComplete:
                        if(lightRecap) {
                            HideResults();
                            if(JouelFirst("Ayos! The new light is on, and the rest of the row too. So what exactly did you do up there?")) return true;
                            if(HouseExplanation()) return true;
                            lightRecap=false;
                        }
                        speaker.text="LIGHTING COMPLETE"; Say("");
                        ShowFactoryLessonResults(); return true;
                }
                return true;
            }
            bool overload=session.MissionId==BoardAssessment.OverloadMissionId;
            switch(stage) {
                case TrainingStage.Ready:
                    if(JouelFirst(overload ? "Every afternoon, when the grinder and the drill are running, ALL the lights go dark. We push the breaker back up, and an hour later, dark again. And I keep seeing a big round fellow in orange cables near the panel..."
                        :"Two lights over the machine table are acting up. One blinks on and off all day, and the other one never came on since it was put up. My people are squinting at their work.")) return true;
                    if(HouseExplanation()) return true;
                    if(RememberFirst()) return true;
                    speaker.text="GUIDE";
                    Say(overload ? "That's Lord Overload. He loads circuits past what they can carry. Find it with the clamp, move the extra load to its own circuit, fix what else he left and prove it. No help this time: every mistake costs HP."
                        :"Same kind of job, no help this time. Off, locked, proved dead; find what's wrong in each light, fix it, test, close and power it, and prove it with the clamp. Every mistake costs HP, and under 60 you start over.");
                    Button("Start",StartHouseJob);
                    Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                case TrainingStage.Assessment: Say(""); return true;
                case TrainingStage.Result:
                    if(boardResultAt>=0) { HideResults(); Say(""); return true; }
                    Say(""); ShowBossResults(); return true;
            }
            return true;
        }
        /// <summary>Kuya Jouel speaks first, as the one who runs the bay: what is wrong, in his own words. Next hands over to the guide.</summary>
        bool JouelFirst(string line)
        {
            if(bayWelcome!=0) return false;
            speaker.text="KUYA JOUEL"; Say(line);
            Button("Next",()=> { bayWelcome=1; boardStation.HomeownerSpeaking=false; dirty=true; }).interactable=stageElapsed>=1f;
            if(session.Stage==TrainingStage.Ready) Button("Back to missions",()=>MissionsRequested?.Invoke());
            return true;
        }

        // ---------------------------------------------------------------- the guide's explanations in the bay
        /// <summary>The bay as <paramref name="board"/>, the camera on <paramref name="zone"/>, its currents drawn.</summary>
        void ShowBay(WiringBoard board,BoardZone zone,bool current=true)
        {
            boardStation.ShowOverride(board,0); boardStation.ClearFrame(); boardStation.Focus(zone);
            if(current) boardStation.ShowCurrent(board,null,0,false); else boardStation.HideCurrent();
        }
        /// <summary>The machines' cable tapped onto light A's block: the overload, with nothing else wrong.</summary>
        static WiringBoard MachinesOnLightA(WiringBoard finished) => finished.Copy()
            .Landed(BoardPoint.TapLine,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true)
            .Landed(BoardPoint.TapNeutral,BoardPoint.AN,StripLength.Good,WireWrap.Clockwise,true,true)
            .Landed(BoardPoint.TapGround,BoardPoint.AG,StripLength.Good,WireWrap.Clockwise,true,true)
            .MachinePower(false).Power(BreakerState.On,true);
        /// <summary>An overloaded home run holds a moment, then the breaker trips and the bay goes dark.</summary>
        void OverloadTrips(WiringBoard overloaded,float t,float at)
        {
            if(Moment(0,at,t)) {
                var tripped=overloaded.Copy().Power(BreakerState.Tripped,true);
                ShowBay(tripped,BoardZone.Overview,false); boardStation.PlayClack(); boardStation.PointOut(null,"");
                WorkshopSoundPlayer.Play(WorkshopCue.Error);
            }
        }

        /// <summary>
        /// The bay's introduction, problem first: one circuit, many lights; the currents adding up on
        /// the home run; too much on one circuit tripping it; the learner's own lock; and the light's
        /// terminal block up close.
        /// </summary>
        ExplainBeat[] BayBeats()
        {
            var start=BoardScenarios.Start(BoardScenario.FactoryIntro).Copy();
            var finished=WiringBoard.Completed(BoardLayout.FactoryLighting).Power(BreakerState.On,true);
            var overloaded=MachinesOnLightA(finished);
            var off=finished.Copy().Power(BreakerState.Off,true);
            var locked=off.Copy().Locked(true);
            return new[]{
                new ExplainBeat {Heading="READ THE PLAN",MinSeconds=11f,
                    Line="Here is the bay's lighting plan, in standard symbols. Each long rectangle is a lighting fixture: one LED batten. S is the switch, and the small a beside every light ties it to the switch that works it. The arrow with a 7 is the home run: circuit 7, to the panelboard.",
                    Enter=()=> { ShowBay(start,BoardZone.Overview,false); ShowPlanMark(PlanMark.LightA,"LIGHTING FIXTURE · A"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) ShowRealPart(BoardZone.OutletA,boardStation.HouseFixture.OutletCentre('A'),"THE NEW LIGHT A");
                        if(Moment(1,4.4f,t)) ShowPlanMark(PlanMark.Switch,"SWITCH · S a");
                        if(Moment(2,6.6f,t)) ShowRealPart(BoardZone.Panel,boardStation.HouseFixture.SwitchPosition,"THE SWITCH");
                        if(Moment(3,8.8f,t)) ShowPlanMark(PlanMark.HomeRun,"HOME RUN · CIRCUIT 7");
                    }},
                new ExplainBeat {Heading="ONE CIRCUIT, MANY LIGHTS",MinSeconds=6f,
                    Line="Every light in this bay is on one circuit: circuit 7, a 20 A breaker in the panel. Its red home run goes up to the tray and through the wall switch, and each light hangs on it side by side, with its own way back on the white wire.",
                    Enter=()=> { ShowBay(start,BoardZone.Overview); boardStation.PointOut(boardStation.HouseFixture.BreakerPosition,"CIRCUIT 7 · 20 A"); },
                    Tick=t=> { if(Moment(0,3.2f,t)) boardStation.PointOut(boardStation.HouseFixture.OutletCentre('B'),"EACH LIGHT · ITS OWN SHARE"); }},
                new ExplainBeat {Heading="THE CURRENTS ADD UP",MinSeconds=7.5f,
                    Line="Each light draws a small current, about 0.16 A for an LED batten, and every one of them comes through the one home run. So the home run carries the total: five lights make 0.80 A. Wire in light A and it carries 0.96 A.",
                    Enter=()=> { ShowBay(start,BoardZone.Panel); boardStation.PointOut(boardStation.HouseFixture.HomeRunPosition,"HOME RUN · 0.80 A"); },
                    Tick=t=> {
                        if(Moment(0,3.6f,t)) { ShowBay(finished,BoardZone.Panel); boardStation.PointOut(boardStation.HouseFixture.HomeRunPosition,"6 LIGHTS · 0.96 A"); WorkshopSoundPlayer.Play(WorkshopCue.Done); }
                    }},
                new ExplainBeat {Heading="TOO MUCH ON ONE CIRCUIT",MinSeconds=6.5f,
                    Line="Tap something big onto it, like the machines, and the home run carries their current too: 22.4 A through a 20 A breaker. The wire heats, and the breaker trips: the whole bay goes dark. Heavy loads get a circuit of their own.",
                    Enter=()=> { ShowBay(overloaded,BoardZone.Panel); boardStation.PointOut(boardStation.HouseFixture.HomeRunPosition,"22.4 A ON 20 A"); },
                    Tick=t=>OverloadTrips(overloaded,t,4f)},
                new ExplainBeat {Heading="LOCKOUT · TAGOUT",MinSeconds=5f,
                    Line="In a factory, anyone can walk up to the panel. So once the breaker is off, your own padlock and tag go on it: nobody can switch it on while your hands are in the light, and only your key opens it.",
                    Enter=()=> { ShowBay(off,BoardZone.Panel,false); boardStation.PointOut(boardStation.HouseFixture.LockoutStationPosition,"YOUR LOCK AND TAG"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) {
                            boardStation.ShowOverride(locked,0); WorkshopSoundPlayer.Play(WorkshopCue.Lock);
                            if(boardStation.HouseFixture.LockTarget!=null) boardStation.PointOut(boardStation.HouseFixture.LockTarget.position,"LOCKED OUT · TAGGED");
                        }
                    }},
                new ExplainBeat {Heading="INSIDE THE LIGHT",MinSeconds=5f,
                    Line="Under each light's end cover is a terminal block: L for the red line, N for the white neutral, and the green screw between them for the ground. Strip fresh, hook clockwise, tighten, then close the cover.",
                    Enter=()=> { ShowBay(off,BoardZone.OutletB,false); boardStation.SetCutaway('B',true); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.BL),"L · RED"); },
                    Tick=t=> {
                        if(Moment(0,1.7f,t)) boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.BG),"GROUND · GREEN");
                        if(Moment(1,3.4f,t)) boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.BN),"N · WHITE");
                    }},
            };
        }
        /// <summary>After the introduction, on the learner's own finished wall: what they did, one step at a time.</summary>
        ExplainBeat[] BayRecapBeats()
        {
            var done=(session.BoardState?.Board ?? WiringBoard.Completed(BoardLayout.FactoryLighting).Power(BreakerState.On,true)).Copy();
            var off=done.Copy().Power(BreakerState.Off,true);
            var locked=off.Copy().Locked(true);
            return new[]{
                new ExplainBeat {Heading="WHAT YOU DID · 1 · OFF, LOCKED, PROVED DEAD",MinSeconds=2.5f,
                    Line="You switched circuit 7 off, put your own lock and tag on it, and proved light A dead with the meter. Only then did your hands go near the wires.",
                    Enter=()=> { ShowBay(locked,BoardZone.Panel,false); if(boardStation.HouseFixture.LockTarget!=null) boardStation.PointOut(boardStation.HouseFixture.LockTarget.position,"YOUR LOCK"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 2 · THE NEW LIGHT",MinSeconds=2.5f,
                    Line="You stripped each wire fresh and landed red on L, white on N and green on the ground screw, hooked clockwise and tight.",
                    Enter=()=> { ShowBay(off,BoardZone.OutletA,false); boardStation.SetCutaway('A',true); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.AL),"RED ON L"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 3 · TESTED, THEN POWER",MinSeconds=2.5f,
                    Line="With the power still off, Ω read the light's driver: no short. Then the cover closed, your lock came off, the breaker went on and the switch lit the row.",
                    Enter=()=> { ShowBay(done,BoardZone.Overview); boardStation.PointOut(boardStation.HouseFixture.OutletCentre('A'),"LIGHT A · ON"); }},
                new ExplainBeat {Heading="WHAT YOU DID · 4 · PROVED WITH THE CLAMP",MinSeconds=3f,
                    Line="Last, the clamp proved it: about 0.96 A for six lights, far under circuit 7's 20 A. The machines run on their own circuit 9.",
                    Enter=()=> { ShowBay(done,BoardZone.Panel); boardStation.ShowMeter(MeterMode.Amps,BoardPoint.HomeRun,BoardPoint.HomeRun,done); boardStation.PointOut(boardStation.HouseFixture.HomeRunPosition,"0.96 A · UNDER 20 A"); }},
            };
        }
        /// <summary>Before Lord Overload: what he has done to the bay, shown on the wall as it is now.</summary>
        ExplainBeat[] OverloadBeats()
        {
            var board=(session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.LordOverload)).Copy();
            return new[]{
                new ExplainBeat {Heading="READ THE PLAN · CIRCUIT 9",MinSeconds=7f,
                    Line="The plan gives the machines a circuit of their own: home run 9 from the panelboard to this junction box, J, and on to the motor symbol, M. The lights are on circuit 7. Lord Overload ignored the plan.",
                    Enter=()=> { ShowBay(board,BoardZone.Overview,false); ShowPlanMark(PlanMark.MachineRun,"HOME RUN · CIRCUIT 9"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) ShowPlanMark(PlanMark.Machines,"MOTOR · THE MACHINES");
                        if(Moment(1,4.4f,t)) ShowRealPart(BoardZone.MachineBox,boardStation.HouseFixture.OutletCentre('M'),"CIRCUIT 9'S BOX · NOTHING ON IT");
                    }},
                new ExplainBeat {Heading="LORD OVERLOAD'S TRICK · MACHINES ON THE LIGHTS",MinSeconds=4f,
                    Line="He tapped the machines' cable onto light A's terminal block, two wires under each screw. Now the grinder and the drill draw their current through the lighting circuit, and circuit 9, their own, sits unused and off.",
                    Enter=()=> { ShowBay(board,BoardZone.OutletA); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.AL),"MACHINES ON LIGHT A"); }},
                new ExplainBeat {Heading="THE HOME RUN, OVERLOADED",MinSeconds=6.5f,
                    Line="22.4 A through a 20 A breaker. It holds for a while as the wire heats, then it trips: every afternoon the whole bay goes dark.",
                    Enter=()=> { ShowBay(board,BoardZone.Panel); boardStation.PointOut(boardStation.HouseFixture.HomeRunPosition,"22.4 A ON 20 A"); },
                    Tick=t=>OverloadTrips(board,t,4f)},
                new ExplainBeat {Heading="AND ON LIGHT B",MinSeconds=3f,
                    Line="On light B, the red wire is hooked the wrong way and pushed out loose, so it flickers. Find everything with the clamp and the meter, and prove it. Only proof weakens him.",
                    Enter=()=> { ShowBay(board,BoardZone.OutletB); boardStation.SetCutaway('B',true); boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.BL),"HOOKED THE WRONG WAY"); }},
            };
        }

        // ---------------------------------------------------------------- Lord Overload
        /// <summary>He is in the bay for his whole mission, from the start until the end card.</summary>
        /// <summary>He is in the bay for his whole mission, from his entrance until he deflates.</summary>
        void ShowOverload()
        {
            if(bayRoom==null || bayRoom.Boss==null) return;
            bool cinematic=boardCinematic.Active && boardCinematic.OverloadCinematic;
            bool show=IsOverload && (session.Stage==TrainingStage.Assessment || cinematic || session.Stage==TrainingStage.Result && !boardCinematic.OverloadGone);
            if(bayRoom.Boss.activeSelf!=show) bayRoom.Boss.SetActive(show);
        }
        void SyncOverload()
        {
            ShowOverload();
            if(IsOverload && session.Stage==TrainingStage.Ready && !boardCinematic.Active) {
                boardCinematic.ResetOverload();
                overloadPerformance?.SetHealth(1); overloadPortraitPerformance?.SetHealth(1);
                overloadPerformance?.SetPresentation(BossReaction.Idle); overloadPortraitPerformance?.SetPresentation(BossReaction.Idle);
            }
        }
        /// <summary>The workshop is closing: Lord Overload lives in the bay, so his body, voice and sparks are put away here.</summary>
        void PutOverloadAway()
        {
            overloadPerformance?.SetPaused(true);
            if(overloadEffects!=null) overloadEffects.Ambient=false;
            if(overloadPortraitEffects!=null) overloadPortraitEffects.Ambient=false;
            if(bayRoom!=null && bayRoom.Boss!=null && bayRoom.Boss.activeSelf) bayRoom.Boss.SetActive(false);
        }
        /// <summary>His HUD: the health bar, the live portrait in the bar's frame, his ambient crackle.</summary>
        void ApplyOverloadHud(bool fight,bool paused)
        {
            ShowOverload();
            bool lord=fight && IsOverload;
            if(overloadPortraitModel!=null && overloadPortraitModel.activeSelf!=lord) overloadPortraitModel.SetActive(lord);
            if(portraitCamera!=null && lord) portraitCamera.transform.SetPositionAndRotation(overloadPortraitAt,overloadPortraitLook);
            if(overloadEffects!=null) overloadEffects.Ambient=lord && !paused;
            if(overloadPortraitEffects!=null) overloadPortraitEffects.Ambient=lord && !paused;
            overloadPerformance?.SetPaused(IsOverload && paused); overloadPortraitPerformance?.SetPaused(paused);
            if(!(IsOverload && OverloadInRoom && !paused) && overloadEffects!=null && !boardCinematic.OverloadCinematic) overloadEffects.Ambient=false;
        }
        void UpdateOverloadHealth(BoardMissionState state)
        {
            bossLabel.text="LORD OVERLOAD"; bossValue.text=Mathf.RoundToInt(state.BossHealth01*100)+"%";
            bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
            overloadPerformance?.SetHealth(state.BossHealth01); overloadPortraitPerformance?.SetHealth(state.BossHealth01);
        }
        void ReactOverload(BossReaction reaction)
        {
            overloadPerformance?.SetPresentation(reaction,true); overloadPortraitPerformance?.SetPresentation(reaction,true);
            if(reaction==BossReaction.Laugh) { overloadEffects?.Crackle(1.5f); overloadPortraitEffects?.Crackle(1.5f); }
            else if(reaction==BossReaction.Hurt) { overloadEffects?.Burst(.7f); overloadPortraitEffects?.Burst(.6f); }
        }
        /// <summary>Start: the lights brown out, he stomps in, then the fight begins.</summary>
        void StartOverload()
        {
            if(boardCinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            boardCinematic.ResetOverload();
            if(bayRoom!=null && bayRoom.Boss!=null) bayRoom.Boss.SetActive(true);
            overloadPerformance?.SetHealth(1); overloadPortraitPerformance?.SetHealth(1);
            boardCinematic.PlayOverloadEntrance(()=> { Command(session.Begin); BossArrived(); });
            dirty=true;
        }

        void ShowFactoryLessonResults()
        {
            string key="lesson|"+session.MissionId;
            if(key==resultsKey && ResultsCardVisible) return;
            NewCard(1040,620,GameUi.SuccessBright);
            ResultsHeadline="LIGHTING COMPLETE";
            CardText("Kicker","LOCATION 4 · "+FactoryMissionTitle,16,GameUi.TextDim,48,36,900,24,FontStyle.Bold);
            CardText("Title",ResultsHeadline,48,GameUi.SuccessBright,48,62,960,62,FontStyle.Bold);
            CardText("Heading","YOU CAN NOW",15,GameUi.Accent,48,148,600,22,FontStyle.Bold);
            string[] items={"Switch a circuit off, lock and tag it, and prove it dead","Wire a light: red on L, white on N, green on the ground screw",
                "Test with Ω before the power goes back on","Read a circuit's current with the clamp meter"};
            for(int i=0;i<items.Length;i++) {
                float y=182+i*72;
                var row=GameUi.Panel(resultsCard,"Skill "+i,GameUi.WithAlpha(GameUi.Inset,.9f),GameUi.BorderSoft,false);
                GameUi.TopLeft(row.rectTransform,48,y,944,60);
                var check=GameUi.Icon(row.rectTransform,"Check",GameUi.Skin.iconCheck,GameUi.SuccessBright,24);
                GameUi.Place(check.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(20,0),new Vector2(24,24));
                var text=GameUi.Label(row.rectTransform,"Skill",items[i],21,GameUi.Text,FontStyle.Bold,TextAnchor.MiddleLeft);
                GameUi.Stretch(text.rectTransform,60,0,16,0);
            }
            CardText("Next","Next: fix the flickering row yourself. No help this time.",19,GameUi.TextDim,48,478,944,30,FontStyle.Bold);
            CardButton("Next mission",()=>session.SelectMission(BoardAssessment.FacSoloMissionId),GameButtonKind.Primary);
            PrimaryName="Next mission";
            CardButton("Play again",()=> { session.ReplayLight(); boardStation.ResetPresentation(); });
            CardButton("Back to missions",()=>MissionsRequested?.Invoke());
            FinishCard(key);
        }
    }
}
