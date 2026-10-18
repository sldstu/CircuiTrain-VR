using System;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The guide's explanations in the house, the lab and the bay, shown on the real fixtures before the work
    /// starts: what each wire and screw is for, what the ground does, what Revvy's faults really do in
    /// a home, and in the lab how the conduit carries the ground and what a floating box does. Each
    /// beat sets up the board, the fan, the hand and the drawn current, moves on its own clock, and
    /// waits for Next. Aling Kuryenta and Ma'am Amparo never explain: these are the guide's.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        sealed class ExplainBeat
        {
            public string Heading, Line;
            public Action Enter;
            /// <summary>Called every frame with the seconds since the beat began.</summary>
            public Action<float> Tick;
            public float MinSeconds=1.2f;
        }
        ExplainBeat[] explain;
        string explainFor;
        int explainIndex, explainEntered=-1, explainStep;
        float explainAt;
        bool explainLocked;
        public bool ExplanationRunning => explain!=null && explainEntered>=0 && explainIndex<explain.Length;
        public string ExplanationHeading => ExplanationRunning ? explain[explainIndex].Heading:"";

        /// <summary>While the explanation lasts, draws its beat with Next and returns true; then returns false.</summary>
        bool HouseExplanation()
        {
            string key=session.MissionId+"|"+session.Stage;
            if(explainFor!=key) { explainFor=key; explainIndex=0; explainEntered=-1; explain=BeatsFor(); explainAt=Time.unscaledTime; }
            if(explain==null || explainIndex>=explain.Length) return false;
            var beat=explain[explainIndex];
            speaker.text="GUIDE · "+beat.Heading; Say(beat.Line);
            var next=Button("Next",()=> {
                explainIndex++; explainAt=Time.unscaledTime;
                if(explainIndex>=explain.Length) EndExplanation();
                dirty=true;
            });
            next.interactable=Time.unscaledTime-explainAt>=beat.MinSeconds; explainLocked=!next.interactable;
            return true;
        }
        void UpdateExplanation()
        {
            ObserveSteps();
            bool welcomed=PowerMission ? plantWelcome!=0:FactoryMission ? bayWelcome!=0:SchoolMission ? labWelcome!=0:houseWelcome!=0;
            bool here=explain!=null && explainFor==session.MissionId+"|"+session.Stage && welcomed && explainIndex<explain.Length;
            if(!here) { if(explainEntered>=0) EndExplanation(); return; }
            if(menuOpen || session.Paused) { explainAt+=Time.unscaledDeltaTime; return; }
            if(explainEntered!=explainIndex) {
                explainEntered=explainIndex; explainStep=0; explainAt=Time.unscaledTime;
                boardStation.HideHand(); boardStation.HouseFixture?.Plan?.Highlight(null);
                explain[explainIndex].Enter?.Invoke(); dirty=true;
            }
            float t=Time.unscaledTime-explainAt;
            explain[explainIndex].Tick?.Invoke(t);
            if(explainLocked && t>=explain[explainIndex].MinSeconds) dirty=true;
        }
        void EndExplanation()
        {
            explainEntered=-1;
            boardStation.ResetPresentation(); boardStation.ClearOverride();
        }
        /// <summary>A moment inside a beat, once: step <paramref name="step"/> happens at <paramref name="at"/> seconds.</summary>
        bool Moment(int step,float at,float t) { if(explainStep>step || t<at) return false; explainStep=step+1; return true; }

        ExplainBeat[] BeatsFor() =>
            session.IsResidentialIntro && session.Stage==TrainingStage.Orientation ? OutletBeats()
            : session.MissionId==BoardAssessment.RevvyMissionId && session.Stage==TrainingStage.Ready ? RevvyBeats()
            : session.IsSchoolIntro && session.Stage==TrainingStage.Orientation ? LabBeats()
            : session.IsSchoolIntro && session.Stage==TrainingStage.IntroductionComplete && bondRecap ? LabRecapBeats()
            : session.MissionId==BoardAssessment.FloaterMissionId && session.Stage==TrainingStage.Ready ? FloaterBeats()
            : session.IsFactoryIntro && session.Stage==TrainingStage.Orientation ? BayBeats()
            : session.IsFactoryIntro && session.Stage==TrainingStage.IntroductionComplete && lightRecap ? BayRecapBeats()
            : session.MissionId==BoardAssessment.OverloadMissionId && session.Stage==TrainingStage.Ready ? OverloadBeats()
            : session.IsPowerIntro && session.Stage==TrainingStage.Orientation ? PlantBeats()
            : session.IsPowerIntro && session.Stage==TrainingStage.IntroductionComplete && panelRecap ? PlantRecapBeats()
            : session.MissionId==BoardAssessment.ArchibaldMissionId && session.Stage==TrainingStage.Ready ? ArchibaldBeats():null;

        /// <summary>The board as wired, with the fan plugged in and the current drawn.</summary>
        void ShowWithFan(WiringBoard board,PluggedAppliance fan)
        {
            boardStation.ShowOverride(board,0);
            boardStation.ShowAppliance(fan.Outlet); boardStation.SetFanSwitch(fan.SwitchOn);
            boardStation.ShowCurrent(board,fan,0,true);
        }
        /// <summary>One screw, seen from its side through the cut-away box, with its wire's current drawn and the guide's arrow on it.</summary>
        void ShowScrew(WiringBoard board,PluggedAppliance fan,BoardPoint screw,float side,string label)
        {
            boardStation.ShowOverride(board,0); boardStation.HideAppliance();
            boardStation.ShowCurrent(board,fan,0,true);
            boardStation.SetCutaway(fan.Outlet,true);
            var at=boardStation.HouseFixture.ScrewPosition(screw);
            boardStation.FrameScrew(fan.Outlet,at,side); boardStation.PointOut(at,label);
        }
        /// <summary>The camera on the job's plan, a glow and the arrow on one of its symbols.</summary>
        void ShowPlanMark(PlanMark mark,string label)
        {
            var plan=boardStation.HouseFixture?.Plan; if(plan==null) return;
            boardStation.ClearFrame(); boardStation.Focus(BoardZone.Plan); plan.Highlight(mark); boardStation.PointOut(plan.MarkPosition(mark),label);
        }
        /// <summary>From the plan to the real part it stands for: the camera and the arrow on it.</summary>
        void ShowRealPart(BoardZone zone,Vector3 at,string label)
        {
            boardStation.HouseFixture?.Plan?.Highlight(null); boardStation.ClearFrame(); boardStation.Focus(zone); boardStation.PointOut(at,label);
        }
        /// <summary>The hand reaches from <paramref name="from"/> to <paramref name="to"/> seconds and touches; it pulls back from <paramref name="back"/>.</summary>
        void Reach(float t,float from,float to,float back,Vector3 target)
        {
            if(t<from || t>back+.5f) { boardStation.HideHand(); return; }
            float reach=t<to ? Mathf.SmoothStep(0,1,(t-from)/(to-from)):t<back ? 1:Mathf.SmoothStep(1,0,(t-back)/.5f);
            boardStation.ShowHand(target,reach);
        }

        // ---------------------------------------------------------------- Outlet basics: what you work with
        ExplainBeat[] OutletBeats()
        {
            var live=(session.BoardState?.Board ?? WiringBoard.Completed(BoardLayout.Outlet)).Copy().Power(BreakerState.On,false);
            var fan=new PluggedAppliance {Outlet='A'};
            var fault=new PluggedAppliance {Outlet='A',CaseFault=true};
            var noGround=live.Copy().Termination(BoardPoint.AGround,StripLength.Good,WireWrap.None,false,false);
            return new[]{
                new ExplainBeat {Heading="READ THE PLAN",MinSeconds=9.4f,
                    Line="Electricians read every job off a plan drawn with standard symbols. A circle with two lines is a duplex convenience outlet, grounding type: this outlet. The half-shaded box is the panelboard: the house panel, where the circuit starts.",
                    Enter=()=> { boardStation.ShowOverride(live,0); boardStation.HideCurrent(); ShowPlanMark(PlanMark.OutletA,"DUPLEX OUTLET"); },
                    Tick=t=> {
                        if(Moment(0,2.4f,t)) ShowRealPart(BoardZone.OutletA,boardStation.HouseFixture.OutletCentre('A'),"THIS OUTLET");
                        if(Moment(1,4.8f,t)) ShowPlanMark(PlanMark.Panel,"PANELBOARD");
                        if(Moment(2,7.2f,t)) ShowRealPart(BoardZone.Panel,boardStation.Fixture.BreakerPosition,"THE HOUSE PANEL");
                    }},
                new ExplainBeat {Heading="READ THE PLAN · CIRCUIT 3",MinSeconds=9.6f,
                    Line="The line ending in an arrow is the home run: circuit 3, straight to the panelboard. The three short marks across it are its three wires: line, neutral and ground. And three shrinking lines is the symbol for ground.",
                    Enter=()=> { boardStation.ShowOverride(live,0); boardStation.HideCurrent(); ShowPlanMark(PlanMark.HomeRun,"HOME RUN · CIRCUIT 3"); },
                    Tick=t=> {
                        if(Moment(0,2.4f,t)) ShowPlanMark(PlanMark.Wires,"3 WIRES · L N G");
                        if(Moment(1,4.8f,t)) { boardStation.SetCutaway('A',true); ShowRealPart(BoardZone.OutletA,boardStation.HouseFixture.OutletCentre('A'),"RED · WHITE · GREEN"); }
                        if(Moment(2,7.2f,t)) { boardStation.SetCutaway('A',false); ShowPlanMark(PlanMark.Ground,"GROUND"); }
                    }},
                new ExplainBeat {Heading="HOW AN OUTLET WORKS",MinSeconds=1.5f,
                    Line="Before you touch it, see how it works. The power comes from the house panel, through the wall, into this box. Plug in a fan and it runs: the current goes in on one wire and comes back on another.",
                    Enter=()=> { ShowWithFan(live,fan); boardStation.Focus(BoardZone.OutletA); boardStation.FrameAppliance(); }},
                new ExplainBeat {Heading="RED · LINE · BRASS SCREW",
                    Line="Inside the box, RED is the LINE: it brings the power. It goes on the BRASS screw, which feeds the NARROW slot. While the breaker is on, it is live.",
                    Enter=()=> { ShowScrew(live,fan,BoardPoint.AL,1,"BRASS SCREW · LINE"); }},
                new ExplainBeat {Heading="WHITE · NEUTRAL · SILVER SCREW",
                    Line="WHITE is the NEUTRAL, the way back to the panel. It goes on the SILVER screw, which feeds the WIDE slot. Brass and silver are different metals so line and neutral never get mixed up.",
                    Enter=()=> { ShowScrew(live,fan,BoardPoint.AN,-1,"SILVER SCREW · NEUTRAL"); }},
                new ExplainBeat {Heading="GREEN · GROUND · GREEN SCREW",
                    Line="GREEN is the GROUND. It goes on the GREEN screw, to the ROUND hole, then through the plug's round pin to the fan's METAL case. Normally no current flows in it at all: it is there for when something goes wrong.",
                    Enter=()=> { ShowWithFan(live,fan); boardStation.SetCutaway('A',true); boardStation.FrameAppliance();
                        boardStation.ShowCurrent(live,fan,0,true,new[]{"run-AGround","landed-AGround","cord-G"});
                        boardStation.PointOut(boardStation.HouseFixture.ScrewPosition(BoardPoint.AG),"GREEN SCREW · GROUND"); }},
                new ExplainBeat {Heading="THE GROUND AT WORK",MinSeconds=4f,
                    Line="Watch: a worn wire inside the fan touches its metal case. The ground carries the current straight back, so much of it that the breaker trips at once. The case never stays live.",
                    Enter=()=> { ShowWithFan(live,fan); boardStation.SetCutaway('A',true); boardStation.PointOut(null,""); boardStation.FrameAppliance(); },
                    Tick=t=> {
                        if(Moment(0,1.5f,t)) {
                            ShowWithFan(live,fault);
                            var at=boardStation.HouseFixture.FanCasePoint;
                            boardStation.Sparks.Burst(at,.9f); boardStation.PlayBang(); boardStation.Shake(.35f,.006f);
                        }
                        if(Moment(1,3.0f,t)) {
                            var tripped=live.Copy().Power(BreakerState.Tripped,false);
                            ShowWithFan(tripped,fault); boardStation.PlayClack();
                        }
                    }},
                new ExplainBeat {Heading="NO GROUND",MinSeconds=5f,
                    Line="Now the same fault with the green wire left off. Nothing trips and the fan still runs, but its metal case is live. Touch it, and the current goes through you to the floor. Never leave the ground off.",
                    Enter=()=> { ShowWithFan(noGround,fault); boardStation.SetCutaway('A',true); boardStation.FrameAppliance(); },
                    Tick=t=> {
                        var target=boardStation.HouseFixture.FanCasePoint;
                        Reach(t,1.2f,2.6f,4.4f,target);
                        if(Moment(0,2.6f,t)) {
                            ShowWithFan(noGround,new PluggedAppliance {Outlet='A',CaseFault=true,Touch=TouchPoint.ApplianceCase});
                            boardStation.Sparks.Shock(target); boardStation.PlayZap(); boardStation.Shake(.3f,.006f);
                        }
                        if(Moment(1,4.4f,t)) ShowWithFan(noGround,fault);
                    }},
            };
        }

        // ---------------------------------------------------------------- Revvy: what his faults really do
        ExplainBeat[] RevvyBeats()
        {
            var board=(session.BoardState?.Board ?? BoardScenarios.Start(BoardScenario.Revvy)).Copy();
            var fanA=new PluggedAppliance {Outlet='A'};
            var fanAOff=new PluggedAppliance {Outlet='A',SwitchOn=false};
            var fanB=new PluggedAppliance {Outlet='B'};
            return new[]{
                new ExplainBeat {Heading="READ THE PLAN · TWO OUTLETS",MinSeconds=7f,
                    Line="Check the plan first. Circuit 3 feeds two duplex outlets: A in the sala, then B beside it. Revvy has been at both.",
                    Enter=()=> { boardStation.ShowOverride(board,0); boardStation.HideCurrent(); ShowPlanMark(PlanMark.OutletA,"OUTLET A"); },
                    Tick=t=> {
                        if(Moment(0,2.2f,t)) ShowPlanMark(PlanMark.OutletB,"OUTLET B");
                        if(Moment(1,4.4f,t)) ShowRealPart(BoardZone.OutletB,boardStation.HouseFixture.OutletCentre('B'),"OUTLET B");
                    }},
                new ExplainBeat {Heading="REVVY'S FIRST TRICK · REVERSED POLARITY",MinSeconds=1.5f,
                    Line="First, the sala outlet. Revvy swapped the red and white wires: the line now feeds the WIDE slot. Plug in the fan and it still runs, so nobody notices.",
                    Enter=()=> { ShowWithFan(board,fanA); boardStation.FrameAppliance(); boardStation.PointOut(boardStation.Fixture.TerminalPosition(BoardPoint.AN),"LINE IN THE WIDE SLOT"); }},
                new ExplainBeat {Heading="SWITCHED OFF, STILL LIVE",MinSeconds=5f,
                    Line="Switch the fan off: its switch cuts the narrow-slot wire, which is now the neutral. The motor stays live. Reach in to clean it, and the current goes through your hand.",
                    Enter=()=> { ShowWithFan(board,fanAOff); boardStation.FrameAppliance(); boardStation.PointOut(null,""); },
                    Tick=t=> {
                        var target=boardStation.HouseFixture.FanMotorPoint;
                        Reach(t,1.4f,2.8f,4.4f,target);
                        if(Moment(0,2.8f,t)) {
                            ShowWithFan(board,new PluggedAppliance {Outlet='A',SwitchOn=false,Touch=TouchPoint.ApplianceMotor});
                            boardStation.Sparks.Shock(target); boardStation.PlayZap(); boardStation.Shake(.3f,.006f);
                        }
                        if(Moment(1,4.4f,t)) ShowWithFan(board,fanAOff);
                    }},
                new ExplainBeat {Heading="REVVY'S SECOND TRICK · LIVE GROUND",
                    Line="On the second outlet he put the line on the GREEN screw. Plugged in there, the fan won't even start, but its metal case is live, and nothing trips.",
                    Enter=()=> { ShowWithFan(board,fanB); boardStation.FrameAppliance(); boardStation.PointOut(boardStation.Fixture.TerminalPosition(BoardPoint.BG),"LINE IN THE GROUND HOLE"); }},
                new ExplainBeat {Heading="THE TINGLE",MinSeconds=4.5f,
                    Line="That is the tingle Aling Kuryenta felt on the fan's cover. A bigger shock could kill. Find every fault Revvy left, fix it, and check every outlet.",
                    Enter=()=> { ShowWithFan(board,fanB); boardStation.FrameAppliance(); boardStation.PointOut(null,""); },
                    Tick=t=> {
                        var target=boardStation.HouseFixture.FanCasePoint;
                        Reach(t,1.0f,2.4f,4.0f,target);
                        if(Moment(0,2.4f,t)) {
                            ShowWithFan(board,new PluggedAppliance {Outlet='B',Touch=TouchPoint.ApplianceCase});
                            boardStation.Sparks.Shock(target); boardStation.PlayZap(); boardStation.Shake(.3f,.006f);
                        }
                        if(Moment(1,4.0f,t)) ShowWithFan(board,fanB);
                    }},
            };
        }
    }
}
