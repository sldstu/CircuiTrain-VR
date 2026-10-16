using System;
using System.IO;
using System.Linq;
using CircuiTrain.Graph;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Location 3's lab wall: the conduit as the ground path, the jumper, and the bond test, all from the shared graph.</summary>
    public sealed class SchoolBondCircuitTests
    {
        static WiringBoard Lab() => WiringBoard.Completed(BoardLayout.SchoolBond);
        static string Ohms(WiringBoard board,BoardPoint part) => board.Measure(MeterMode.Ohms,BoardPoint.GroundBar,part).Display;
        static string Volts(WiringBoard board,BoardPoint black,BoardPoint red) => board.Measure(MeterMode.AcVolts,black,red).Display;

        [Test] public void AFinishedLabWallIsBondedAndEveryPartReadsZeroOhmsToTheGroundBar()
        {
            var dead=Lab().Power(BreakerState.Off,false);
            var analysis=dead.Analyze();
            Assert.IsTrue(analysis.ReadyToEnergize); Assert.IsTrue(analysis.BondingClean); CollectionAssert.IsEmpty(analysis.Unbonded);
            foreach(var part in dead.BondTargets) {
                var reading=dead.Measure(MeterMode.Ohms,BoardPoint.GroundBar,part);
                Assert.IsTrue(reading.Beep,part+" beeps"); Assert.AreEqual("0.2",reading.Display,part+" reads about 0 Ω");
                Assert.IsTrue(dead.Bonded(part));
            }
            var live=Lab().Power(BreakerState.On,false);
            Assert.AreEqual("230",Volts(live,BoardPoint.AN,BoardPoint.AL));
            Assert.AreEqual("230",Volts(live,BoardPoint.AG,BoardPoint.AL),"The ground hole is grounded through the conduit");
            Assert.AreEqual("230",Volts(live,BoardPoint.Box2,BoardPoint.AL),"So is the outlet box");
            Assert.AreEqual("0.0",Volts(live,BoardPoint.AG,BoardPoint.AN));
            Assert.AreEqual("Err",live.Measure(MeterMode.Ohms,BoardPoint.GroundBar,BoardPoint.Box2).Display,"Ω only on a dead circuit");
            Assert.AreNotEqual(CircuitState.LiveHazardous,live.Analyze().Live.State);
        }
        [Test] public void TheGreenLineFollowsTheGroundOnlyAsFarAsItReallyReaches()
        {
            var whole=Lab().Power(BreakerState.Off,false).GroundReach();
            foreach(var edge in new[]{"panel-connector","coupling-1","connector-1","connector-2","coupling-2","connector-3","box-screw","landed-BondJumper","jumper","landed-AGround"})
                Assert.IsTrue(whole.Contains(edge),edge+" is on a whole ground path");
            var upToTheBreak=new[]{"panel-connector","coupling-1","connector-1","connector-2"};
            CollectionAssert.AreEquivalent(upToTheBreak,Lab().Fastened(BoardPoint.Coupling2,false).GroundReach());
            CollectionAssert.AreEquivalent(upToTheBreak,BoardScenarios.Start(BoardScenario.SchoolIntro).GroundReach(),"The introduction starts broken at coupling 2");
            var jumperLoose=Lab().Unprepared(BoardPoint.BondJumper).GroundReach();
            Assert.IsTrue(jumperLoose.Contains("box-screw")); Assert.IsFalse(jumperLoose.Contains("jumper"),"An unlanded jumper stops the path at the box");
            var bootleg=BoardScenarios.Start(BoardScenario.Floater).Fastened(BoardPoint.Coupling2,true).GroundReach();
            Assert.IsTrue(bootleg.Contains("box-screw")); Assert.IsFalse(bootleg.Contains("jumper"),"Green on the neutral is not a ground path");
            CollectionAssert.IsEmpty(WiringBoard.Completed(BoardLayout.TwoOutlets).GroundReach());
        }
        [Test] public void OnlyBossFightsHideMistakesUntilTheEnd()
        {
            foreach(var id in new[]{BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId,BoardAssessment.RevvyMissionId,BoardAssessment.FloaterMissionId})
                Assert.IsTrue(BoardAssessment.HidesMistakes(id),id);
            foreach(var id in new[]{BoardAssessment.BasicsMissionId,BoardAssessment.ConnectMissionId,BoardAssessment.ResIntroMissionId,BoardAssessment.ResSoloMissionId,BoardAssessment.SchIntroMissionId,BoardAssessment.SchSoloMissionId})
                Assert.IsFalse(BoardAssessment.HidesMistakes(id),id);
        }
        [Test] public void ALooseCouplingFloatsEverythingPastItAndTheMeterFindsWhere()
        {
            var first=Lab().Fastened(BoardPoint.Coupling1,false).Power(BreakerState.Off,false);
            var analysis=first.Analyze();
            CollectionAssert.AreEquivalent(new[]{WiringBoard.Conduit2,"BOX-1",WiringBoard.Conduit3,WiringBoard.Conduit4,"BOX-2","A-G"},analysis.Unbonded);
            CollectionAssert.AreEqual(new[]{BoardPoint.Coupling1},analysis.LooseFittings);
            Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(first,BoardPoint.Box1)); Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(first,BoardPoint.Box2));
            Assert.IsTrue(analysis.ReadyToEnergize,"The outlet's own wiring is fine: only the bond is broken");
            var second=Lab().Fastened(BoardPoint.Coupling2,false).Power(BreakerState.Off,false);
            Assert.AreEqual("0.2",Ohms(second,BoardPoint.Box1),"The junction box before it is still bonded");
            Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(second,BoardPoint.Box2),"The break is between the two boxes");
            Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(second,BoardPoint.AG));
        }
        [Test] public void AStrapHoldsTheConduitButIsNoPartOfTheGround()
        {
            var board=Lab().Fastened(BoardPoint.Strap2,false);
            var analysis=board.Analyze();
            CollectionAssert.IsEmpty(analysis.Unbonded); CollectionAssert.AreEqual(new[]{BoardPoint.Strap2},analysis.LooseFittings);
            Assert.IsFalse(analysis.BondingClean);
        }
        [Test] public void AGreenJumperLyingInTheBoxIsNotABond()
        {
            var board=Lab().Unprepared(BoardPoint.BondJumper).Power(BreakerState.Off,false);
            var analysis=board.Analyze();
            Assert.AreEqual("0.2",Ohms(board,BoardPoint.Box2),"The box itself is bonded by the conduit");
            Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(board,BoardPoint.AG),"But the outlet's ground floats, and with it every PC's metal case");
            CollectionAssert.AreEqual(new[]{"A-G"},analysis.Unbonded);
            CollectionAssert.Contains(analysis.Unconnected,BoardPoint.BondJumper); Assert.IsFalse(analysis.ReadyToEnergize);
            Assert.AreEqual(WiringBoard.OpenDisplay,board.Measure(MeterMode.Ohms,BoardPoint.GroundBar,BoardPoint.BondJumper).Display,"Insulation stops the probe");
        }
        [Test] public void AGreenJumperOnTheNeutralScrewFoolsTheLiveCheckButNotTheBondTest()
        {
            var board=Lab().Landed(BoardPoint.BondJumper,BoardPoint.AN,StripLength.Good,WireWrap.Clockwise,true,true);
            var live=board.Copy().Power(BreakerState.On,false);
            Assert.AreEqual("230",Volts(live,BoardPoint.AG,BoardPoint.AL),"Line to ground looks right");
            Assert.AreEqual("0.0",Volts(live,BoardPoint.AG,BoardPoint.AN),"Neutral to ground looks right");
            var dead=board.Copy().Power(BreakerState.Off,false);
            Assert.AreEqual("0.2",Ohms(dead,BoardPoint.Box2));
            Assert.AreEqual(WiringBoard.OpenDisplay,Ohms(dead,BoardPoint.AG),"With the breaker off the ground hole reaches nothing: it rides on the neutral");
            var analysis=dead.Analyze();
            CollectionAssert.AreEqual(new[]{"A-G"},analysis.Unbonded);
            CollectionAssert.Contains(analysis.WrongTerminals,BoardPoint.AN,"A green wire on the silver screw");
            CollectionAssert.AreEquivalent(new[]{BoardPoint.ANeutral,BoardPoint.BondJumper},dead.EndsAt(BoardPoint.AN).ToArray());
            Assert.AreEqual(BoardRole.Neutral,dead.RoleAt(BoardPoint.AN));
        }
        [Test] public void TheLineOnTheBoxScrewTripsABondedBoxButLivesOnAFloatingOne()
        {
            var bonded=Lab().Unprepared(BoardPoint.BondJumper).Landed(BoardPoint.ALine,BoardPoint.BondScrew,StripLength.Good,WireWrap.Clockwise,true,true);
            var analysis=bonded.Analyze();
            Assert.IsTrue(analysis.ShortAsWired,"The conduit carries it to the ground bar: the breaker trips");
            CollectionAssert.Contains(analysis.WrongTerminals,BoardPoint.BondScrew);
            var floating=bonded.Copy().Fastened(BoardPoint.Coupling2,false).Power(BreakerState.On,false);
            Assert.IsFalse(floating.Analyze().ShortAsWired);
            Assert.AreEqual('L',floating.Potential(BoardPoint.Box2),"The box sits at 230 V and nothing trips");
        }
        [Test] public void LabEvidenceStaysOnTheLabWall()
        {
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardMeasure,"GroundBar:Box2","Ohms",BoardLayout.SchoolBond));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"GroundBar:Box2","Ohms",BoardLayout.Outlet),"No conduit in the house");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"GroundBar:Coupling1","Ohms",BoardLayout.SchoolBond),"Probes go on the boxes, not the setscrews");
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardTurn,"Coupling1","tighten",BoardLayout.SchoolBond));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardTurn,"Coupling1","tighten",BoardLayout.Outlet));
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardWork,"Screwdriver:Strap2","",BoardLayout.SchoolBond));
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardSeat,"BondJumper","BondScrew:cw",BoardLayout.SchoolBond));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSeat,"BondJumper","cw",BoardLayout.SchoolBond),"The jumper names its screw");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSeat,"BondJumper","Coupling1:cw",BoardLayout.SchoolBond));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardStrip,"AGround","0.55",BoardLayout.LampTrainer));
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardInspect,"conduit","",BoardLayout.SchoolBond));
            Assert.AreEqual(BoardRole.Ground,WiringBoard.RoleOf(BoardPoint.BondJumper)); Assert.AreEqual(BoardPoint.BondScrew,WiringBoard.HomeScrew(BoardPoint.BondJumper));
            Assert.IsFalse(WiringBoard.IsTail(BoardPoint.GroundBar),"New points are not outlet tails");
            Assert.AreEqual('A',WiringBoard.OutletOf(BoardPoint.BondScrew)); Assert.AreEqual('\0',WiringBoard.OutletOf(BoardPoint.Coupling2));
        }
        [Test] public void ANickOnABondedBoxIsAShortButOnAFloatingBoxItWaitsForAHand()
        {
            var bonded=CurrentFlow.Of(Lab().Power(BreakerState.On,false),box:new BoxFault());
            Assert.IsTrue(bonded.Short,"The conduit takes it to the ground bar and back: the breaker trips");
            Assert.IsTrue(bonded.Carries("nick") && bonded.Carries("coupling-2") && bonded.Carries("panel-connector"));
            var floating=Lab().Fastened(BoardPoint.Coupling2,false).Power(BreakerState.On,false);
            var waiting=CurrentFlow.Of(floating,box:new BoxFault());
            Assert.IsFalse(waiting.Flowing,"Nothing flows, nothing trips"); Assert.IsTrue(waiting.LiveNodes.Contains("BOX-2"),"But the box is live");
            Assert.IsFalse(waiting.LiveNodes.Contains("BOX-1"));
            var shock=CurrentFlow.Of(floating,box:new BoxFault {HandOnBox=true});
            Assert.IsTrue(shock.ThroughPerson); Assert.IsTrue(shock.Carries("hand") && shock.Carries("feet"));
        }
        [Test] public void APcCaseIsSafeOnlyWhileTheJumperBondsTheOutlet()
        {
            var pc=new PluggedAppliance {CaseFault=true,Touch=TouchPoint.ApplianceCase};
            Assert.IsTrue(CurrentFlow.Of(Lab().Power(BreakerState.On,false),pc).Short,"Fault current takes the jumper and the conduit: trip");
            var noJumper=Lab().Unprepared(BoardPoint.BondJumper).Power(BreakerState.On,false);
            var path=CurrentFlow.Of(noJumper,pc);
            Assert.IsFalse(path.Short); Assert.IsTrue(path.ThroughPerson,"The case is live and the hand carries it");
        }
    }

    public sealed class SchoolScoringTests
    {
        static BoardMissionState Run(BoardScenario scenario,params (TrainingAction,string,string)[] actions)
        {
            var state=new BoardMissionState(scenario);
            foreach(var (a,t,v) in actions) BoardMissionStateAccess.Apply(state,a,t,v);
            return state;
        }
        static readonly (TrainingAction,string,string)[] Isolate={(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardMeasure,"AN:AL","AcVolts")};
        static (TrainingAction,string,string)[] Tighten(BoardPoint p) => new[]{(TrainingAction.BoardWork,"Screwdriver:"+p,""),(TrainingAction.BoardTurn,p.ToString(),"tighten")};
        static (TrainingAction,string,string) Test(BoardPoint part) => (TrainingAction.BoardMeasure,"GroundBar:"+part,"Ohms");
        static readonly (TrainingAction,string,string)[] Jumper={(TrainingAction.BoardMount,"A","remove"),
            (TrainingAction.BoardWork,"Stripper:BondJumper",""),(TrainingAction.BoardStrip,"BondJumper","0.55"),
            (TrainingAction.BoardWork,"Pliers:BondJumper",""),(TrainingAction.BoardSeat,"BondJumper","BondScrew:cw"),
            (TrainingAction.BoardWork,"Screwdriver:BondScrew",""),(TrainingAction.BoardTurn,"BondScrew","tighten"),(TrainingAction.BoardMount,"A","fit")};
        static readonly (TrainingAction,string,string)[] TestAll={Test(BoardPoint.Box1),Test(BoardPoint.Box2),Test(BoardPoint.AG)};
        static readonly (TrainingAction,string,string) On=(TrainingAction.BoardBreaker,"breaker","on");

        [Test] public void TheGuideSolvesEveryLabJobWithoutAMistake()
        {
            foreach(var scenario in new[]{BoardScenario.SchoolIntro,BoardScenario.SchoolSolo,BoardScenario.Floater}) {
                var state=new BoardMissionState(scenario);
                foreach(var (a,t,v) in BoardTestDriver.Plan(scenario)) BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.IsTrue(state.Complete,scenario+" completes"); Assert.AreEqual(100,state.HP,scenario+" keeps 100 HP");
                Assert.IsTrue(state.Milestones.All(m=>m),scenario+" reaches every milestone");
                Assert.IsTrue(state.FoundBreak,scenario+": the meter found the break before the repair");
            }
        }
        [Test] public void EveryLabJobStartsLiveAndLooksFinished()
        {
            foreach(var scenario in new[]{BoardScenario.SchoolIntro,BoardScenario.SchoolSolo,BoardScenario.Floater}) {
                var board=BoardScenarios.Start(scenario);
                Assert.AreEqual(BoardLayout.SchoolBond,board.Layout); Assert.IsTrue(board.Energized && board.Fitted('A'),scenario+": live, outlet in its box");
                Assert.AreEqual("230",board.Measure(MeterMode.AcVolts,BoardPoint.AN,BoardPoint.AL).Display,scenario+": the outlet works, so its slots prove it dead");
                Assert.IsTrue(board.SpansSupply(BoardPoint.AN,BoardPoint.AL));
                Assert.IsNotEmpty(board.Analyze().Unbonded,scenario+" has floating metal");
            }
            CollectionAssert.AreEquivalent(new[]{BoardPoint.Strap2,BoardPoint.Coupling2},BoardScenarios.Start(BoardScenario.SchoolIntro).Analyze().LooseFittings);
            CollectionAssert.AreEquivalent(new[]{BoardPoint.Strap1,BoardPoint.Coupling1},BoardScenarios.Start(BoardScenario.SchoolSolo).Analyze().LooseFittings);
            var floater=BoardScenarios.Start(BoardScenario.Floater);
            CollectionAssert.Contains(floater.Analyze().ExposedCopper,BoardPoint.ANeutral,"Madame Short's leftover: too much bare copper on the neutral");
            Assert.AreEqual(BoardPoint.AN,floater.End(BoardPoint.BondJumper).Terminal,"The Floater's jumper is on the neutral screw");
        }
        [Test] public void TheBondTestReadsOLOnFloatingMetalAndThatIsTheTrace()
        {
            var state=Run(BoardScenario.SchoolSolo,Isolate.Concat(new[]{Test(BoardPoint.Box1)}).ToArray());
            Assert.AreEqual(WiringBoard.OpenDisplay,state.LastReading.Display); Assert.IsTrue(state.FoundBreak);
            Assert.IsFalse(state.BondTested(BoardPoint.Box1)); Assert.AreEqual(100,state.HP);
            Assert.IsTrue(state.Milestones[0]); Assert.IsFalse(state.Milestones[1]);
            var live=Run(BoardScenario.SchoolSolo,Test(BoardPoint.Box1));
            Assert.AreEqual(BoardMistakeKind.OhmsOnLive,live.Mistakes.Single().Kind); Assert.IsFalse(live.FoundBreak);
        }
        [Test] public void PoweringUnbondedMetalCostsFortyAndUntestedFiveMore()
        {
            var untested=Run(BoardScenario.SchoolSolo,Isolate.Concat(new[]{On}).ToArray());
            CollectionAssert.AreEquivalent(new[]{BoardMistakeKind.EnergizedUnbondedMetal,BoardMistakeKind.UntestedBond},untested.Mistakes.Select(m=>m.Kind));
            Assert.AreEqual(55,untested.HP); Assert.IsTrue(untested.GameOver);
            Assert.AreEqual(BreakerState.On,untested.Board.BreakerState,"Unbonded metal trips nothing");
            // Tested, saw the OL, switched on anyway: the danger alone.
            var tested=Run(BoardScenario.SchoolSolo,Isolate.Concat(TestAll).Concat(new[]{On}).ToArray());
            Assert.AreEqual(BoardMistakeKind.EnergizedUnbondedMetal,tested.Mistakes.Single().Kind); Assert.AreEqual(60,tested.HP); Assert.IsFalse(tested.GameOver);
        }
        [Test] public void ALooseStrapIsWorkmanshipOnceEverythingIsBonded()
        {
            var actions=Isolate.Concat(Tighten(BoardPoint.Coupling1)).Concat(Jumper).Concat(TestAll).Concat(new[]{On}).ToArray();
            var state=Run(BoardScenario.SchoolSolo,actions);
            Assert.AreEqual(BoardMistakeKind.LooseConduit,state.Mistakes.Single().Kind); Assert.AreEqual(85,state.HP);
            Assert.IsFalse(state.Complete,"The strap must still be fastened");
            Assert.IsTrue(state.BondVerified);
        }
        [Test] public void AnyChangeClearsTheBondTestsAndTheJobNeedsThemAgain()
        {
            var actions=Isolate.Concat(Tighten(BoardPoint.Coupling1)).Concat(Tighten(BoardPoint.Strap1)).Concat(Jumper).Concat(TestAll).ToArray();
            var state=Run(BoardScenario.SchoolSolo,actions);
            Assert.IsTrue(state.BondVerified); Assert.IsTrue(state.Analysis.BondingClean);
            BoardMissionStateAccess.Apply(state,TrainingAction.BoardWork,"Screwdriver:Strap1","");
            BoardMissionStateAccess.Apply(state,TrainingAction.BoardTurn,"Strap1","loosen");
            BoardMissionStateAccess.Apply(state,TrainingAction.BoardWork,"Screwdriver:Strap1","");
            BoardMissionStateAccess.Apply(state,TrainingAction.BoardTurn,"Strap1","tighten");
            Assert.IsFalse(state.BondVerified,"Touch the conduit and the bonds are proved again");
            foreach(var (a,t,v) in TestAll) BoardMissionStateAccess.Apply(state,a,t,v);
            BoardMissionStateAccess.Apply(state,On.Item1,On.Item2,On.Item3);
            Assert.IsTrue(state.Complete); Assert.AreEqual(100,state.HP);
        }
        [Test] public void TheFloatersBootlegJumperIsChargedOnceAsUnbondedMetal()
        {
            var actions=Isolate.Concat(TestAll).Concat(Tighten(BoardPoint.Coupling2)).Concat(TestAll).Concat(new[]{On}).ToArray();
            var state=Run(BoardScenario.Floater,actions);
            Assert.AreEqual(BoardMistakeKind.EnergizedUnbondedMetal,state.Mistakes.Single().Kind,"Not also a wrong terminal for the same jumper");
            Assert.AreEqual(60,state.HP); Assert.IsFalse(state.Complete);
            Assert.IsTrue(state.Milestones[1],"The meter traced it");
            Assert.IsFalse(state.Milestones[2],"The jumper is still on the neutral");
        }
        [Test] public void TheFloaterWeakensOnlyOnEvidence()
        {
            var start=new BoardMissionState(BoardScenario.Floater);
            Assert.AreEqual(1f,start.BossHealth01);
            var plan=BoardTestDriver.Plan(BoardScenario.Floater);
            var state=new BoardMissionState(BoardScenario.Floater); float last=1;
            foreach(var (a,t,v) in plan) {
                BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.LessOrEqual(state.BossHealth01,last+.0001f,"The guide's plan never makes him stronger");
                last=state.BossHealth01;
            }
            Assert.AreEqual(0f,state.BossHealth01);
            var fixedOnly=Run(BoardScenario.Floater,Isolate.Concat(Tighten(BoardPoint.Coupling2)).ToArray());
            Assert.IsFalse(fixedOnly.Milestones[1],"A repair without a reading is not a trace");
        }
        [Test] public void TheLabJobsAreScoredByHpAndLosingNamesTheFloater()
        {
            var plan=BoardTestDriver.Plan(BoardScenario.Floater);
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.FloaterMissionId,contentVersion=BoardAssessment.FloaterVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in plan) run.Append(a,t,v);
            var clean=BoardAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(100,clean.score); Assert.AreEqual(AttemptOutcome.Passed,clean.outcome);
            Assert.AreEqual(BoardAssessment.SchRubricVersion,clean.rubricVersion); Assert.AreEqual(BoardAssessment.SchFixtureVersion,clean.fixtureVersion);
            Assert.AreEqual("The Floater defeated",clean.feedback.Single().headline);
            Assert.IsTrue(clean.items.All(i=>i.id.StartsWith("SCH-BOSS-01-"))); Assert.AreEqual(20,clean.items.Length);
            Assert.IsTrue(clean.items.Any(i=>i.knowledgeTag=="GROUND.BOND"));
            var lost=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.FloaterMissionId,contentVersion=BoardAssessment.FloaterVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            lost.Append(TrainingAction.BoardWork,"Screwdriver:Coupling2",""); lost.Append(TrainingAction.BoardMount,"A","remove");
            var result=BoardAssessment.Evaluate(lost,EndReason.SafetyStop);
            Assert.AreEqual(AttemptOutcome.Failed,result.outcome); StringAssert.Contains("The Floater",result.failedGates.Single().reason);
            var solo=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.SchSoloMissionId,contentVersion=BoardAssessment.SchSoloVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in BoardTestDriver.Plan(BoardScenario.SchoolSolo)) solo.Append(a,t,v);
            Assert.AreEqual("A clean job",BoardAssessment.Evaluate(solo,EndReason.Submitted).feedback.Single().headline);
        }
    }

    public sealed class SchoolLessonTests
    {
        [Test] public void TheGuidesMeterFindsTheFloatingBoxThenTheLearnerBondsIt()
        {
            var lesson=BondLessonProgress.Practice();
            Assert.IsFalse(Apply(lesson,TrainingAction.BoardDemonstration,"",""),"Isolate first");
            Assert.IsTrue(Apply(lesson,TrainingAction.BoardBreaker,"breaker","off"));
            Assert.IsFalse(Apply(lesson,TrainingAction.BoardWork,"Screwdriver:Coupling2",""),"Nothing is repaired before the bond test is shown");
            Assert.IsTrue(Apply(lesson,TrainingAction.BoardMeasure,"AN:AL","AcVolts"));
            Assert.IsTrue(lesson.ReadyForBond);
            Assert.IsTrue(Apply(lesson,TrainingAction.BoardDemonstration,"",""));
            Assert.IsTrue(lesson.BondShown); Assert.IsTrue(lesson.Build.FoundBreak);
            Assert.AreEqual(WiringBoard.OpenDisplay,lesson.Build.LastReading.Display,"The guide's last reading: the outlet box floats");
            for(int i=0;i<80 && !lesson.Complete;i++)
                foreach(var (a,t,v) in BoardTestDriver.Actions(BoardCoach.Next(lesson.Build))) Apply(lesson,a,t,v);
            Assert.IsTrue(lesson.Complete); Assert.AreEqual(0,lesson.Build.Mistakes.Count);
        }
        static bool Apply(BondLessonProgress lesson,TrainingAction a,string t,string v) =>
            (bool)typeof(BondLessonProgress).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(lesson,new object[]{a,t,v});
        [Test] public void TheGuideSaysWhatToDoInTheLab()
        {
            var state=new BoardMissionState(BoardScenario.SchoolIntro);
            StringAssert.Contains("Lab breaker OFF",BoardCoach.Say(BoardCoach.Next(state),state));
            var tighten=new BoardStep(BoardStepKind.Tighten,BoardPoint.Coupling2);
            StringAssert.Contains("setscrew",BoardCoach.Say(tighten,state));
            var hook=new BoardStep(BoardStepKind.Hook,BoardPoint.BondJumper,BoardPoint.BondScrew);
            Assert.AreEqual("Hook the green jumper clockwise onto the box's green screw.",BoardCoach.Say(hook,state));
            StringAssert.Contains("ground bar",BoardCoach.Say(new BoardStep(BoardStepKind.TestBond,BoardPoint.GroundBar,BoardPoint.Box2),state));
            var floater=new BoardMissionState(BoardScenario.Floater);
            StringAssert.Contains("green jumper is on the wrong screw",BoardCoach.Say(new BoardStep(BoardStepKind.Loosen,BoardPoint.AN),floater));
        }
    }

    public sealed class SchoolRouteTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"SchoolRouteTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }

        /// <summary>A learner who has cleared Locations 1 and 2, played the way the scene records it.</summary>
        HubTrainingSession LocationTwoCleared(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id);
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            foreach(var boss in new[]{BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId}) {
                session.SelectMission(boss); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            }
            session.SelectMission(BoardAssessment.ResIntroMissionId); session.OrientationCompleted();
            for(int part=0;part<2;part++) { BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided); session.BoardDemonstrationCompleted(); }
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            foreach(var mission in new[]{BoardAssessment.ResSoloMissionId,BoardAssessment.RevvyMissionId}) {
                session.SelectMission(mission); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
                Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            }
            return session;
        }
        static void PlayIntroduction(IHubTrainingSession session)
        {
            Assert.AreEqual(TrainingStage.BoardGuided,session.Stage,"First isolate the outlet");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardTurn,"Coupling2","tighten"),"Nothing is repaired before the bond test is shown");
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage,"Isolated and proven dead: the bond test is shown next");
            session.BoardDemonstrationCompleted();
            Assert.IsTrue(session.BondLesson.BondShown); Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            Assert.AreEqual(0,session.BoardState.Mistakes.Count);
        }

        [Test] public void TheSchoolOpensAfterRevvyAndEachPartOpensTheNext()
        {
            var fresh=new HubTrainingSession(db); fresh.EnableBoardCampaign(); fresh.SelectProfile(db.CreateLearner("SCH-LOCKED").id);
            Assert.Throws<InvalidOperationException>(()=>fresh.SelectMission(BoardAssessment.SchIntroMissionId));
            Assert.AreEqual(BoardAssessment.BasicsMissionId,fresh.MissionId,"A refused choice keeps the current mission");

            var session=LocationTwoCleared("SCH-ORDER");
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.SchSoloMissionId));
            session.SelectMission(BoardAssessment.SchIntroMissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.IsTrue(session.IsSchoolIntro); Assert.IsTrue(session.IsBoardMission);
            Assert.IsFalse(session.IsResidentialMission);
            session.OrientationCompleted();
            PlayIntroduction(session);
            Assert.IsTrue(db.BondLessonComplete(session.LearnerId)); Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.SchIntroMissionId));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.FloaterMissionId));

            session.SelectMission(BoardAssessment.SchSoloMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(session.IsScoredBoard);
            session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(BoardAssessment.SchSoloVersion,session.Result.contentVersion);

            session.SelectMission(BoardAssessment.FloaterMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.FloaterMissionId));

            // The lesson replays from its recorded observations after a restart.
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.BondLessonComplete(session.LearnerId)); Assert.IsTrue(db.HasPassed(session.LearnerId,BoardAssessment.FloaterMissionId));
        }
        [Test] public void TheIntroductionCanBePlayedAgainUnrecorded()
        {
            var session=LocationTwoCleared("SCH-AGAIN");
            session.SelectMission(BoardAssessment.SchIntroMissionId); session.OrientationCompleted();
            Assert.IsFalse(session.ReplayBond(),"Play again needs the lesson finished first");
            PlayIntroduction(session);
            int records=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.ReplayBond()); Assert.IsTrue(session.ReplayingBond);
            PlayIntroduction(session);
            Assert.IsFalse(session.ReplayingBond);
            Assert.AreEqual(records,db.LearningHistory(session.LearnerId).Length,"Playing again records nothing");
        }
        [Test] public void InstructorImportReplaysTheSchoolAndRejectsAForgedLesson()
        {
            var session=LocationTwoCleared("SCH-IMPORT");
            session.SelectMission(BoardAssessment.SchIntroMissionId); session.OrientationCompleted(); PlayIntroduction(session);
            session.SelectMission(BoardAssessment.SchSoloMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("sch-test",TrainingJson.Hash("sch-test"),"738291");
                var student=teacher.AddStudent("SCH-IMPORT-STUDENT",true);
                teacher.Import(transfer,student.id);
                Assert.IsTrue(teacher.StudentHistory(student.id).Any(a=>a.missionId==BoardAssessment.SchSoloMissionId));
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"sch-lesson-action\"") && row.Contains("\"outcome\":\"correct\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"outcome\":\"correct\"","\"outcome\":\"retry\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
        }
    }
}
