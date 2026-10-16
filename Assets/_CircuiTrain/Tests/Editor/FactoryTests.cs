using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Location 4's bay: lighting circuit 7, the lights as loads, the clamp meter and the overload, all from the shared graph.</summary>
    public sealed class FactoryCircuitTests
    {
        static WiringBoard Bay() => WiringBoard.Completed(BoardLayout.FactoryLighting);
        static string Clamp(WiringBoard board,BoardPoint conductor) => board.Measure(MeterMode.Amps,conductor,conductor).Display;

        [Test] public void TheFinishedBayCarriesItsLightsAndTheMachinesOnTheirOwnCircuit()
        {
            var a=Bay().Analyze();
            Assert.AreEqual(6*WiringBoard.BattenAmps,a.BranchAmps,.01f,"Six LED battens on the lighting circuit");
            Assert.AreEqual(WiringBoard.MachineAmps,a.MachineCircuitAmps,.01f,"The machines on circuit 9");
            Assert.IsFalse(a.Overloaded); Assert.IsFalse(a.MachinesOnLighting); CollectionAssert.IsEmpty(a.DarkLights); Assert.IsTrue(a.ReadyToEnergize);
            var live=Bay().Power(BreakerState.On,true);
            Assert.AreEqual("0.96",Clamp(live,BoardPoint.HomeRun),"The clamp round the home run reads the whole circuit");
            Assert.AreEqual("0.16",Clamp(live,BoardPoint.ALine),"Round one light's feed: just that light");
            Assert.AreEqual("0.16",Clamp(live,BoardPoint.ANeutral),"The neutral carries the same current back");
            Assert.AreEqual("21.6",Clamp(live,BoardPoint.TapLine),"Round the machines' cable");
        }
        [Test] public void TheClampReadsOneLiveConductorAndNothingWhenDead()
        {
            Assert.AreEqual("0.00",Clamp(Bay().Power(BreakerState.Off,true),BoardPoint.HomeRun),"No current with the breaker off");
            Assert.AreEqual("0.00",Clamp(Bay().Power(BreakerState.On,false),BoardPoint.HomeRun),"Nor with the lights switched off");
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardMeasure,"HomeRun:HomeRun","Amps",BoardLayout.FactoryLighting));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"AL:AL","Amps",BoardLayout.FactoryLighting),"The clamp goes round a wire, not a screw");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"HomeRun:ALine","Amps",BoardLayout.FactoryLighting),"Round one conductor");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"ALine:ALine","Amps",BoardLayout.Outlet),"Only the factory has a clamp meter");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"HomeRun:AL","AcVolts",BoardLayout.FactoryLighting),"A probe cannot touch an insulated home run");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardLock,"breaker","lock",BoardLayout.SchoolBond),"The lock is the factory's");
        }
        [Test] public void EachLightIsALoadAcrossLineAndNeutral()
        {
            var noNeutral=Bay().Unprepared(BoardPoint.BNeutral).Analyze();
            CollectionAssert.AreEqual(new[]{'B'},noNeutral.DarkLights,"Without its neutral a light stays dark");
            Assert.AreEqual(5*WiringBoard.BattenAmps,noNeutral.BranchAmps,.01f,"And the circuit carries one light less");
            var dead=Bay().Power(BreakerState.Off,true);
            Assert.AreEqual("176",dead.Measure(MeterMode.Ohms,BoardPoint.AN,BoardPoint.AL).Display,"Ω across a dead light reads its driver");
        }
        [Test] public void TheMachinesOnALightOverloadTheLightingCircuitButTripNothingYet()
        {
            var lord=BoardScenarios.Start(BoardScenario.LordOverload);
            var a=lord.Analyze();
            Assert.IsTrue(a.Overloaded && a.MachinesOnLighting); Assert.AreEqual(22.4f,a.BranchAmps,.05f); Assert.AreEqual(0,a.MachineCircuitAmps,.01f);
            CollectionAssert.AreEqual(new[]{'B'},a.DarkLights,"Light B's loose line: it stays dark");
            Assert.AreEqual("22.4",Clamp(lord,BoardPoint.HomeRun),"22 A on a 20 A breaker");
            Assert.AreNotEqual(CircuiTrain.Graph.CircuitState.LiveHazardous,a.Live.State,"An overload is not a short: it trips hours later");
            Assert.AreEqual(BoardPoint.AL,lord.End(BoardPoint.TapLine).Terminal,"Two wires under light A's L screw");
            CollectionAssert.Contains(a.ExposedCopper,BoardPoint.BNeutral,"Madame Short's leftover: bare copper on light B's neutral");
        }
        [Test] public void TheLineOnALightsGroundScrewMakesItsBodyLive()
        {
            var board=Bay().Landed(BoardPoint.ALine,BoardPoint.AG,StripLength.Good,WireWrap.Clockwise,true,true)
                .Landed(BoardPoint.AGround,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true);
            CollectionAssert.Contains(board.Analyze().LiveGround,'A');
            var state=new BoardMissionState(BoardScenario.FactorySolo);
            foreach(var (a,t,v) in new[]{(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardLock,"breaker","lock"),(TrainingAction.BoardMeasure,"BN:BL","AcVolts"),
                (TrainingAction.BoardMount,"A","remove"),(TrainingAction.BoardWork,"Screwdriver:AL",""),(TrainingAction.BoardTurn,"AL","loosen"),
                (TrainingAction.BoardWork,"Pliers:ALine",""),(TrainingAction.BoardRemove,"ALine",""),
                (TrainingAction.BoardWork,"Screwdriver:AG",""),(TrainingAction.BoardTurn,"AG","loosen"),(TrainingAction.BoardWork,"Pliers:AGround",""),(TrainingAction.BoardRemove,"AGround",""),
                (TrainingAction.BoardWork,"Pliers:ALine",""),(TrainingAction.BoardSeat,"ALine","AG:cw"),(TrainingAction.BoardWork,"Pliers:AGround",""),(TrainingAction.BoardSeat,"AGround","AL:cw"),
                (TrainingAction.BoardWork,"Screwdriver:AL",""),(TrainingAction.BoardTurn,"AL","tighten"),(TrainingAction.BoardWork,"Screwdriver:AG",""),(TrainingAction.BoardTurn,"AG","tighten"),
                (TrainingAction.BoardLock,"breaker","unlock"),(TrainingAction.BoardBreaker,"breaker","on")})
                BoardMissionStateAccess.Apply(state,a,t,v);
            CollectionAssert.Contains(state.Mistakes.Select(m=>m.Kind).ToList(),BoardMistakeKind.EnergizedLiveLuminaire,"Powering it is the dangerous mistake");
        }
        [Test] public void ALightsDriverRunsEitherWayButSwappedWiresAreStillWrong()
        {
            var swapped=Bay().Landed(BoardPoint.ALine,BoardPoint.AN,StripLength.Good,WireWrap.Clockwise,true,true)
                .Landed(BoardPoint.ANeutral,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true).Analyze();
            Assert.IsFalse(swapped.ShortAsWired); CollectionAssert.IsEmpty(swapped.DarkLights,"The light still lights");
            CollectionAssert.IsSubsetOf(new[]{BoardPoint.AL,BoardPoint.AN},swapped.WrongTerminals,"But each wire is on the wrong terminal");
            CollectionAssert.Contains(swapped.ReversedPolarity,'A');
        }
        [Test] public void CircuitNinesBlockIsLiveWhileItsOwnBreakerIsOn()
        {
            var board=Bay().Power(BreakerState.Off,true);
            Assert.IsTrue(board.LiveAt(BoardPoint.ML)); Assert.IsFalse(board.LiveAt(BoardPoint.AL));
            Assert.AreEqual("Err",board.Measure(MeterMode.Ohms,BoardPoint.MN,BoardPoint.ML).Display,"Ω on its live block is misuse");
            Assert.AreEqual('L',BoardScenarios.Start(BoardScenario.LordOverload).CircuitOf(BoardPoint.TapLine),"Landed on light A, the machines' cable is on the lighting circuit");
            Assert.AreEqual('M',board.CircuitOf(BoardPoint.TapLine));
        }
        [Test] public void BareCopperOnLightBsNeutralTripsOnceItsLineIsFixed()
        {
            var fixedLine=BoardScenarios.Start(BoardScenario.LordOverload).Landed(BoardPoint.BLine,BoardPoint.BL,StripLength.Good,WireWrap.Clockwise,true,true);
            Assert.IsTrue(fixedLine.Analyze().ShortAsWired,"The bare neutral touches the green screw: a short as soon as light B is fed");
            Assert.IsFalse(BoardScenarios.Start(BoardScenario.LordOverload).Analyze().ShortAsWired,"Hidden while light B's line is loose");
        }
    }

    public sealed class FactoryScoringTests
    {
        static BoardMissionState Run(BoardScenario scenario,params (TrainingAction,string,string)[] actions)
        {
            var state=new BoardMissionState(scenario);
            foreach(var (a,t,v) in actions) BoardMissionStateAccess.Apply(state,a,t,v);
            return state;
        }
        static readonly BoardScenario[] Jobs={BoardScenario.FactoryIntro,BoardScenario.FactorySolo,BoardScenario.LordOverload};

        [Test] public void TheGuideSolvesEveryBayJobWithoutAMistake()
        {
            foreach(var scenario in Jobs) {
                var state=new BoardMissionState(scenario);
                foreach(var (a,t,v) in BoardTestDriver.Plan(scenario)) BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.IsTrue(state.Complete,scenario+" completes"); Assert.AreEqual(100,state.HP,scenario+" keeps 100 HP");
                Assert.IsTrue(state.Milestones.All(m=>m),scenario+" reaches every milestone");
                Assert.IsTrue(state.EverLocked && state.ClampVerified,scenario+": locked out, proved with the clamp");
                Assert.IsFalse(state.Board.LockedOut,scenario+": the lock is off at the end");
            }
            var lord=new BoardMissionState(BoardScenario.LordOverload);
            foreach(var (a,t,v) in BoardTestDriver.Plan(BoardScenario.LordOverload)) BoardMissionStateAccess.Apply(lord,a,t,v);
            Assert.IsTrue(lord.FoundOverload,"The clamp found the overload before the repair");
            Assert.IsTrue(lord.Board.MachineBreakerOn && WiringBoard.TailsOf('M').All(t=>lord.Board.End(t).Terminal==WiringBoard.HomeScrew(t)),"The machines on circuit 9, switched on");
        }
        [Test] public void EveryBayJobStartsLive()
        {
            foreach(var scenario in Jobs) {
                var board=BoardScenarios.Start(scenario);
                Assert.AreEqual(BoardLayout.FactoryLighting,board.Layout); Assert.IsTrue(board.Energized && board.SwitchOn,scenario+": the lights' circuit is live");
                Assert.IsFalse(board.LockedOut);
            }
            CollectionAssert.AreEqual(new[]{'A'},BoardScenarios.Start(BoardScenario.FactoryIntro).Analyze().DarkLights,"The intro's new light is not wired yet");
            CollectionAssert.AreEquivalent(new[]{'A','B'},BoardScenarios.Start(BoardScenario.FactorySolo).Analyze().DarkLights,"The solo job: both lights dark");
            Assert.IsFalse(BoardScenarios.Start(BoardScenario.LordOverload).MachineBreakerOn,"Circuit 9 sits unused and off");
        }
        [Test] public void WorkWithoutTheLockCostsFiveOncePerIsolation()
        {
            var state=Run(BoardScenario.FactoryIntro,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardMeasure,"BN:BL","AcVolts"),
                (TrainingAction.BoardMount,"A","remove"),(TrainingAction.BoardWork,"Stripper:ALine",""),(TrainingAction.BoardWork,"Stripper:ANeutral",""));
            Assert.AreEqual(BoardMistakeKind.NoLockout,state.Mistakes.Single().Kind); Assert.AreEqual(95,state.HP);
            Assert.AreEqual(MistakeSeverity.Small,state.Mistakes.Single().Severity);
        }
        [Test] public void TheLockGoesOnAnOffBreakerAndKeepsItOff()
        {
            var live=Run(BoardScenario.FactoryIntro);
            Assert.IsFalse(BoardMissionStateAccess.Apply(live,TrainingAction.BoardLock,"breaker","lock"),"Only an OFF breaker takes the lock");
            var locked=Run(BoardScenario.FactoryIntro,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardLock,"breaker","lock"));
            Assert.IsTrue(locked.Board.LockedOut && locked.EverLocked);
            Assert.IsFalse(BoardMissionStateAccess.Apply(locked,TrainingAction.BoardBreaker,"breaker","on"),"A locked breaker cannot be switched on");
            Assert.IsTrue(BoardMissionStateAccess.Apply(locked,TrainingAction.BoardLock,"breaker","unlock"));
            Assert.IsTrue(BoardMissionStateAccess.Apply(locked,TrainingAction.BoardBreaker,"breaker","on"));
        }
        [Test] public void TouchingCircuitNinesLiveBlockIsLiveWork()
        {
            var state=Run(BoardScenario.FactoryIntro,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardLock,"breaker","lock"),
                (TrainingAction.BoardMeasure,"BN:BL","AcVolts"),(TrainingAction.BoardWork,"Screwdriver:ML",""));
            Assert.AreEqual(BoardMistakeKind.LiveWork,state.Mistakes.Single().Kind,"The lighting breaker's lock does not make circuit 9 dead");
        }
        [Test] public void LordOverloadWeakensOnlyOnEvidence()
        {
            Assert.AreEqual(1f,new BoardMissionState(BoardScenario.LordOverload).BossHealth01);
            var plan=BoardTestDriver.Plan(BoardScenario.LordOverload);
            var state=new BoardMissionState(BoardScenario.LordOverload); float last=1;
            foreach(var (a,t,v) in plan) {
                BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.LessOrEqual(state.BossHealth01,last+.0001f,"The guide's plan never makes him stronger");
                last=state.BossHealth01;
            }
            Assert.AreEqual(0f,state.BossHealth01);
            var noClamp=Run(BoardScenario.LordOverload,(TrainingAction.BoardBreaker,"breaker","off"));
            Assert.IsFalse(noClamp.Milestones[1],"Switching off is not finding the overload: only the clamp's reading is");
            var clamped=Run(BoardScenario.LordOverload,(TrainingAction.BoardMeasure,"HomeRun:HomeRun","Amps"));
            Assert.IsTrue(clamped.FoundOverload); Assert.AreEqual("22.4",clamped.LastReading.Display); Assert.AreEqual(100,clamped.HP,"Clamping a live wire is safe");
        }
        [Test] public void TheClampMustProveTheCircuitAfterTheLastChange()
        {
            var plan=BoardTestDriver.Plan(BoardScenario.FactoryIntro);
            var state=new BoardMissionState(BoardScenario.FactoryIntro);
            foreach(var (a,t,v) in plan.Take(plan.Count-1)) BoardMissionStateAccess.Apply(state,a,t,v);
            Assert.IsFalse(state.Complete,"Wired, tested and powered, but not yet measured");
            var (la,lt,lv)=plan.Last(); Assert.AreEqual(TrainingAction.BoardMeasure,la); Assert.AreEqual("Amps",lv);
            BoardMissionStateAccess.Apply(state,la,lt,lv);
            Assert.IsTrue(state.Complete); Assert.AreEqual("0.96",state.LastReading.Display);
        }
        [Test] public void TheBayJobsAreScoredByHpAndLosingNamesLordOverload()
        {
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.OverloadMissionId,contentVersion=BoardAssessment.OverloadVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in BoardTestDriver.Plan(BoardScenario.LordOverload)) run.Append(a,t,v);
            var clean=BoardAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(100,clean.score); Assert.AreEqual(AttemptOutcome.Passed,clean.outcome);
            Assert.AreEqual(BoardAssessment.FacRubricVersion,clean.rubricVersion); Assert.AreEqual(BoardAssessment.FacFixtureVersion,clean.fixtureVersion);
            Assert.AreEqual("Lord Overload defeated",clean.feedback.Single().headline);
            Assert.IsTrue(clean.items.All(i=>i.id.StartsWith("FAC-BOSS-01-"))); Assert.AreEqual(20,clean.items.Length);
            Assert.IsTrue(clean.items.Any(i=>i.knowledgeTag=="LOAD.PROTECT"));
            var lost=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.OverloadMissionId,contentVersion=BoardAssessment.OverloadVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            lost.Append(TrainingAction.BoardWork,"Screwdriver:AL",""); lost.Append(TrainingAction.BoardMount,"B","remove");
            var result=BoardAssessment.Evaluate(lost,EndReason.SafetyStop);
            Assert.AreEqual(AttemptOutcome.Failed,result.outcome); StringAssert.Contains("Lord Overload",result.failedGates.Single().reason);
            Assert.AreEqual("Lord Overload",BoardAssessment.BossName(BoardAssessment.OverloadMissionId)); Assert.IsTrue(BoardAssessment.HidesMistakes(BoardAssessment.OverloadMissionId));
            Assert.IsFalse(BoardAssessment.HidesMistakes(BoardAssessment.FacSoloMissionId));
        }
    }

    public sealed class FactoryLessonTests
    {
        static bool Apply(LightLessonProgress lesson,TrainingAction a,string t,string v) =>
            (bool)typeof(LightLessonProgress).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(lesson,new object[]{a,t,v});
        [Test] public void TheGuidesClampReadsTheLiveRowThenTheLearnerWiresTheNewLight()
        {
            var lesson=LightLessonProgress.Practice();
            Assert.IsTrue(lesson.ReadyForClamp,"The row is live: the clamp is shown first");
            Assert.IsFalse(Apply(lesson,TrainingAction.BoardBreaker,"breaker","off"),"The learner starts after the clamp");
            Assert.IsTrue(Apply(lesson,TrainingAction.BoardDemonstration,"",""));
            Assert.IsTrue(lesson.ClampShown); Assert.AreEqual("0.16",lesson.Build.LastReading.Display,"The guide's last reading: one light's own feed");
            Assert.IsFalse(lesson.Build.FoundOverload,"0.80 A on a 20 A circuit is no overload");
            for(int i=0;i<80 && !lesson.Complete;i++)
                foreach(var (a,t,v) in BoardTestDriver.Actions(BoardCoach.Next(lesson.Build))) Apply(lesson,a,t,v);
            Assert.IsTrue(lesson.Complete); Assert.AreEqual(0,lesson.Build.Mistakes.Count);
            Assert.IsTrue(lesson.Build.EverLocked && lesson.Build.ClampVerified);
        }
        [Test] public void TheGuideSaysWhatToDoInTheBay()
        {
            var state=new BoardMissionState(BoardScenario.FactoryIntro);
            StringAssert.Contains("Lighting breaker OFF",BoardCoach.Say(BoardCoach.Next(state),state));
            StringAssert.Contains("lock",BoardCoach.Say(new BoardStep(BoardStepKind.Lock),state));
            StringAssert.Contains("A~",BoardCoach.Say(new BoardStep(BoardStepKind.Clamp,BoardPoint.HomeRun),state));
            Assert.AreEqual("Hook the red line wire of light A clockwise onto the L terminal of light A.",BoardCoach.Say(new BoardStep(BoardStepKind.Hook,BoardPoint.ALine,BoardPoint.AL),state));
            var lord=new BoardMissionState(BoardScenario.LordOverload);
            Assert.AreEqual(BoardStepKind.Clamp,BoardCoach.Next(lord).Kind,"With the machines on the lights, the clamp finds it first");
            StringAssert.Contains("red wire of the machines' cable is on the wrong screw",BoardCoach.Say(new BoardStep(BoardStepKind.Loosen,BoardPoint.AL),lord));
            Assert.AreEqual("Hook the red wire of the machines' cable clockwise onto the L terminal of circuit 9.",
                BoardCoach.Say(new BoardStep(BoardStepKind.Hook,BoardPoint.TapLine,BoardPoint.ML),lord));
        }
    }

    public sealed class FactoryRouteTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"FactoryRouteTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }

        /// <summary>A learner who has cleared Locations 1, 2 and 3, played the way the scene records it.</summary>
        HubTrainingSession LocationThreeCleared(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id);
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            foreach(var boss in new[]{BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId}) {
                session.SelectMission(boss); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            }
            session.SelectMission(BoardAssessment.ResIntroMissionId); session.OrientationCompleted();
            for(int part=0;part<2;part++) { BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided); session.BoardDemonstrationCompleted(); }
            foreach(var mission in new[]{BoardAssessment.ResSoloMissionId,BoardAssessment.RevvyMissionId}) {
                session.SelectMission(mission); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            }
            session.SelectMission(BoardAssessment.SchIntroMissionId); session.OrientationCompleted();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided); session.BoardDemonstrationCompleted();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            foreach(var mission in new[]{BoardAssessment.SchSoloMissionId,BoardAssessment.FloaterMissionId}) {
                session.SelectMission(mission); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
                Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            }
            return session;
        }
        static void PlayIntroduction(IHubTrainingSession session)
        {
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage,"First the guide's clamp on the live row");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardBreaker,"breaker","off"),"Nothing is touched before the clamp is shown");
            session.BoardDemonstrationCompleted();
            Assert.IsTrue(session.LightLesson.ClampShown); Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            Assert.AreEqual(0,session.BoardState.Mistakes.Count);
        }

        [Test] public void TheFactoryOpensAfterTheFloaterAndEachPartOpensTheNext()
        {
            var fresh=new HubTrainingSession(db); fresh.EnableBoardCampaign(); fresh.SelectProfile(db.CreateLearner("FAC-LOCKED").id);
            Assert.Throws<InvalidOperationException>(()=>fresh.SelectMission(BoardAssessment.FacIntroMissionId));
            var session=LocationThreeCleared("FAC-ORDER");
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.FacSoloMissionId));
            session.SelectMission(BoardAssessment.FacIntroMissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.IsTrue(session.IsFactoryIntro && session.IsBoardMission); Assert.IsFalse(session.IsSchoolMission);
            session.OrientationCompleted();
            PlayIntroduction(session);
            Assert.IsTrue(db.LightLessonComplete(session.LearnerId)); Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.FacIntroMissionId));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.OverloadMissionId));
            session.SelectMission(BoardAssessment.FacSoloMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(session.IsScoredBoard);
            session.Begin(); BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(BoardAssessment.FacSoloVersion,session.Result.contentVersion);
            session.SelectMission(BoardAssessment.OverloadMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.OverloadMissionId));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.LightLessonComplete(session.LearnerId),"The lesson replays from its recorded observations");
        }
        [Test] public void TheIntroductionCanBePlayedAgainUnrecorded()
        {
            var session=LocationThreeCleared("FAC-AGAIN");
            session.SelectMission(BoardAssessment.FacIntroMissionId); session.OrientationCompleted();
            Assert.IsFalse(session.ReplayLight(),"Play again needs the lesson finished first");
            PlayIntroduction(session);
            int records=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.ReplayLight()); Assert.IsTrue(session.ReplayingLight);
            PlayIntroduction(session);
            Assert.IsFalse(session.ReplayingLight);
            Assert.AreEqual(records,db.LearningHistory(session.LearnerId).Length,"Playing again records nothing");
        }
        [Test] public void InstructorImportReplaysTheFactoryAndRejectsAForgedLesson()
        {
            var session=LocationThreeCleared("FAC-IMPORT");
            session.SelectMission(BoardAssessment.FacIntroMissionId); session.OrientationCompleted(); PlayIntroduction(session);
            session.SelectMission(BoardAssessment.FacSoloMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("fac-test",TrainingJson.Hash("fac-test"),"738291");
                var student=teacher.AddStudent("FAC-IMPORT-STUDENT",true);
                teacher.Import(transfer,student.id);
                Assert.IsTrue(teacher.StudentHistory(student.id).Any(a=>a.missionId==BoardAssessment.FacSoloMissionId));
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"fac-lesson-action\"") && row.Contains("\"outcome\":\"correct\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"outcome\":\"correct\"","\"outcome\":\"retry\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
        }
    }
}
