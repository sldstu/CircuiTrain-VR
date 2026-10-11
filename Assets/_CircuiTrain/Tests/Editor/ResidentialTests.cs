using System;
using System.IO;
using System.Linq;
using CircuiTrain.Graph;
using CircuiTrain.Training;
using CircuiTrain.Validation;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Location 2's outlets: readings, faults and the PEC polarity rule, all from the shared graph.</summary>
    public sealed class OutletCircuitTests
    {
        static string Volts(WiringBoard board,BoardPoint black,BoardPoint red) => board.Measure(MeterMode.AcVolts,black,red).Display;

        [Test] public void ACorrectOutletReadsTwoThirtyAcrossLineAndNothingBetweenNeutralAndGround()
        {
            var live=WiringBoard.Completed(BoardLayout.Outlet).Power(BreakerState.On,false);
            Assert.AreEqual("230",Volts(live,BoardPoint.AN,BoardPoint.AL));
            Assert.AreEqual("230",Volts(live,BoardPoint.AG,BoardPoint.AL));
            Assert.AreEqual("0.0",Volts(live,BoardPoint.AG,BoardPoint.AN),"Neutral and ground are bonded at the service");
            var analysis=live.Analyze();
            Assert.IsTrue(analysis.ReadyToEnergize); Assert.IsEmpty(analysis.WrongTerminals); Assert.IsFalse(analysis.ShortAsWired);
            Assert.IsFalse(analysis.OpenAsWired,"An empty outlet is not an open circuit");
            var dead=WiringBoard.Completed(BoardLayout.Outlet).Power(BreakerState.Off,false);
            Assert.AreEqual("0.0",Volts(dead,BoardPoint.AN,BoardPoint.AL));
            Assert.AreEqual(WiringBoard.OpenDisplay,dead.Measure(MeterMode.Ohms,BoardPoint.AN,BoardPoint.AL).Display,"Nothing plugged in: no short");
            Assert.AreEqual(WiringBoard.OpenDisplay,dead.Measure(MeterMode.Ohms,BoardPoint.AG,BoardPoint.AN).Display,"The two-pole breaker opens the neutral too");
            Assert.AreEqual("Err",live.Measure(MeterMode.Ohms,BoardPoint.AN,BoardPoint.AL).Display);
        }
        [Test] public void ReversedPolarityStillReadsTwoThirtyButTheGroundGivesItAway()
        {
            var board=WiringBoard.Completed(BoardLayout.Outlet)
                .Landed(BoardPoint.ALine,BoardPoint.AN,StripLength.Good,WireWrap.Clockwise,true,true)
                .Landed(BoardPoint.ANeutral,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true).Power(BreakerState.On,false);
            Assert.AreEqual("230",Volts(board,BoardPoint.AN,BoardPoint.AL),"A lamp would still light");
            Assert.AreEqual("0.0",Volts(board,BoardPoint.AG,BoardPoint.AL));
            Assert.AreEqual("230",Volts(board,BoardPoint.AG,BoardPoint.AN));
            var analysis=board.Analyze();
            CollectionAssert.AreEqual(new[]{'A'},analysis.ReversedPolarity); CollectionAssert.IsEmpty(analysis.LiveGround);
            CollectionAssert.AreEquivalent(new[]{BoardPoint.AL,BoardPoint.AN},analysis.WrongTerminals);
            Assert.IsFalse(analysis.ReadyToEnergize);
            Assert.IsTrue(analysis.Violations.Any(v=>v.ViolationType==PecViolationType.ReversePolarity),"PEC Rule 2 flags it");
            Assert.AreEqual(BoardRole.Neutral,board.RoleAt(BoardPoint.AL));
        }
        [Test] public void LineOnTheGreenScrewIsALiveGroundThatTripsNothing()
        {
            var board=WiringBoard.Completed(BoardLayout.Outlet)
                .Landed(BoardPoint.ALine,BoardPoint.AG,StripLength.Good,WireWrap.Clockwise,true,true)
                .Landed(BoardPoint.AGround,BoardPoint.AL,StripLength.Good,WireWrap.Clockwise,true,true).Power(BreakerState.On,false);
            Assert.AreEqual("0.0",Volts(board,BoardPoint.AN,BoardPoint.AL),"No lamp lights here");
            Assert.AreEqual("230",Volts(board,BoardPoint.AG,BoardPoint.AL));
            Assert.AreEqual("230",Volts(board,BoardPoint.AG,BoardPoint.AN),"Neutral to ground at 230 V: the case would be live");
            var analysis=board.Analyze();
            CollectionAssert.AreEqual(new[]{'A'},analysis.LiveGround);
            Assert.IsFalse(analysis.ShortAsWired); Assert.AreNotEqual(CircuitState.LiveHazardous,analysis.Live.State,"Nothing flows until someone touches it");
            Assert.IsTrue(PecRules.PolarityMismatches(board.WiringTopology()).Any(m=>m.node.Id==WiringBoard.NodeId(BoardPoint.AG)),"The green screw only takes the ground");
        }
        [Test] public void BareCopperOnTheGroundAgainstTheBrassScrewIsAShort()
        {
            var board=WiringBoard.Completed(BoardLayout.Outlet).Termination(BoardPoint.AGround,StripLength.Long,WireWrap.Clockwise,true,true).Power(BreakerState.Off,false);
            var analysis=board.Analyze();
            Assert.IsTrue(analysis.ShortAsWired); Assert.AreEqual(BoardPoint.AGround,analysis.ShortSite); CollectionAssert.Contains(analysis.ExposedCopper,BoardPoint.AGround);
            Assert.IsEmpty(analysis.WrongTerminals,"A short is not reported as a wrong terminal");
        }
        [Test] public void InsulatedWireCannotBeProbedAndALooseGroundReadsLikeNoGround()
        {
            var board=new WiringBoard(BoardLayout.Outlet).Unprepared(BoardPoint.ALine).Frayed(BoardPoint.ANeutral).Power(BreakerState.On,false);
            Assert.AreEqual("0.0",Volts(board,BoardPoint.ANeutral,BoardPoint.ALine),"The probe cannot reach copper through insulation");
            Assert.IsFalse(board.SpansSupply(BoardPoint.ANeutral,BoardPoint.ALine));
            var loose=WiringBoard.Completed(BoardLayout.Outlet).Termination(BoardPoint.AGround,StripLength.Good,WireWrap.CounterClockwise,true,true).Power(BreakerState.On,false);
            Assert.AreEqual("0.0",Volts(loose,BoardPoint.AG,BoardPoint.AL),"An open ground floats");
            CollectionAssert.Contains(loose.Analyze().LooseTerminations,BoardPoint.AGround);
        }
        [Test] public void RevvyStartsLiveWithBothOutletsWrongAndMadameShortsLooseGround()
        {
            var board=BoardScenarios.Start(BoardScenario.Revvy);
            Assert.AreEqual(BoardLayout.TwoOutlets,board.Layout); Assert.IsTrue(board.Energized); Assert.IsTrue(board.Fitted('A') && board.Fitted('B'));
            var analysis=board.Analyze();
            CollectionAssert.AreEqual(new[]{'A'},analysis.ReversedPolarity); CollectionAssert.AreEqual(new[]{'B'},analysis.LiveGround);
            CollectionAssert.Contains(analysis.LooseTerminations,BoardPoint.AGround);
            Assert.AreNotEqual(CircuitState.LiveHazardous,analysis.Live.State,"Revvy's faults hide; nothing has tripped");
        }
    }

    public sealed class OutletScoringTests
    {
        static BoardMissionState Run(BoardScenario scenario,params (TrainingAction,string,string)[] actions)
        {
            var state=new BoardMissionState(scenario);
            foreach(var (a,t,v) in actions) BoardMissionStateAccess.Apply(state,a,t,v);
            return state;
        }
        // The old outlet is proved dead through its own slots, then taken out and its old wires taken off.
        static readonly (TrainingAction,string,string)[] Isolate={(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardMeasure,"AN:AL","AcVolts"),
            (TrainingAction.BoardMount,"A","remove"),
            (TrainingAction.BoardTurn,"AL","loosen"),(TrainingAction.BoardRemove,"ALine",""),
            (TrainingAction.BoardTurn,"AN","loosen"),(TrainingAction.BoardRemove,"ANeutral",""),
            (TrainingAction.BoardTurn,"AG","loosen"),(TrainingAction.BoardRemove,"AGround","")};

        [Test] public void TheGuideSolvesEveryOutletJobWithoutAMistake()
        {
            foreach(var scenario in new[]{BoardScenario.ResidentialIntro,BoardScenario.ResidentialSolo,BoardScenario.Revvy}) {
                var state=new BoardMissionState(scenario);
                foreach(var (a,t,v) in BoardTestDriver.Plan(scenario)) BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.IsTrue(state.Complete,scenario+" completes"); Assert.AreEqual(100,state.HP,scenario+" keeps 100 HP");
                Assert.IsTrue(state.Milestones.All(m=>m),scenario+" reaches every milestone");
            }
        }
        [Test] public void TheOldOutletStartsLiveInItsBoxWithOldCopperThatMustBeRedone()
        {
            foreach(var scenario in new[]{BoardScenario.ResidentialIntro,BoardScenario.ResidentialSolo}) {
                var board=BoardScenarios.Start(scenario);
                Assert.IsTrue(board.Energized && board.Fitted('A'),scenario+": live, in its box");
                Assert.IsTrue(board.HasOldEnds && WiringBoard.TailsOf('A').All(t=>board.End(t).Old && board.End(t).Seated),"Every wire is old copper on its screw");
                Assert.AreEqual("230",board.Measure(MeterMode.AcVolts,BoardPoint.AN,BoardPoint.AL).Display,"It still works, so the slots prove it dead");
                Assert.IsTrue(board.SpansSupply(BoardPoint.AN,BoardPoint.AL));
            }
            var state=new BoardMissionState(BoardScenario.ResidentialSolo);
            Assert.IsFalse(state.Milestones.Skip(1).Any(m=>m),"Old copper is not a right screw yet");
            var off=Run(BoardScenario.ResidentialSolo,Isolate);
            Assert.IsTrue(WiringBoard.TailsOf('A').All(t=>!off.Board.End(t).Seated && off.Board.End(t).StrayStrands && !off.Board.End(t).Old),"Off the screw, old copper must be stripped fresh");
            Assert.AreEqual(100,off.HP);
        }
        [Test] public void ProvingTheTailsDeadAllowsWorkAndPullingALiveOutletIsLiveWork()
        {
            var safe=Run(BoardScenario.ResidentialSolo,Isolate);
            Assert.IsTrue(safe.IsolationVerified); Assert.AreEqual(100,safe.HP);
            var live=Run(BoardScenario.Revvy,(TrainingAction.BoardMount,"A","remove"));
            Assert.AreEqual(60,live.HP); Assert.AreEqual(BoardMistakeKind.LiveWork,live.Mistakes.Single().Kind); Assert.IsTrue(live.Board.Fitted('A'),"Refused");
            Assert.IsFalse(BoardMissionStateAccess.Apply(new BoardMissionState(BoardScenario.Revvy),TrainingAction.BoardTurn,"AL","loosen"),"A fitted outlet hides its screws");
        }
        [Test] public void PoweringALiveGroundCostsFortyAndReversedPolarityFifteen()
        {
            var wrong=Isolate.Concat(new[]{
                (TrainingAction.BoardStrip,"ALine","0.55"),(TrainingAction.BoardSeat,"ALine","AG:cw"),(TrainingAction.BoardTurn,"AG","tighten"),
                (TrainingAction.BoardStrip,"AGround","0.55"),(TrainingAction.BoardSeat,"AGround","AL:cw"),(TrainingAction.BoardTurn,"AL","tighten"),
                (TrainingAction.BoardStrip,"ANeutral","0.55"),(TrainingAction.BoardSeat,"ANeutral","AN:cw"),(TrainingAction.BoardTurn,"AN","tighten"),
                // Tested where the line actually is: the green screw.
                (TrainingAction.BoardMeasure,"AN:AG","Ohms"),(TrainingAction.BoardMount,"A","fit"),(TrainingAction.BoardBreaker,"breaker","on")}).ToArray();
            var state=Run(BoardScenario.ResidentialSolo,wrong);
            Assert.AreEqual(BreakerState.On,state.Board.BreakerState,"A live ground trips nothing");
            Assert.AreEqual(BoardMistakeKind.EnergizedLiveGround,state.Mistakes.Single().Kind); Assert.AreEqual(60,state.HP);
            Assert.AreEqual(BoardEffect.Shock,state.LastEffect); Assert.IsFalse(state.Complete);
            var swapped=Run(BoardScenario.ResidentialSolo,Isolate.Concat(new[]{
                (TrainingAction.BoardStrip,"ALine","0.55"),(TrainingAction.BoardSeat,"ALine","AN:cw"),(TrainingAction.BoardTurn,"AN","tighten"),
                (TrainingAction.BoardStrip,"ANeutral","0.55"),(TrainingAction.BoardSeat,"ANeutral","AL:cw"),(TrainingAction.BoardTurn,"AL","tighten"),
                (TrainingAction.BoardStrip,"AGround","0.55"),(TrainingAction.BoardSeat,"AGround","AG:cw"),(TrainingAction.BoardTurn,"AG","tighten"),
                (TrainingAction.BoardMeasure,"AN:AL","Ohms"),(TrainingAction.BoardMount,"A","fit"),(TrainingAction.BoardBreaker,"breaker","on")}).ToArray());
            Assert.AreEqual(BoardMistakeKind.EnergizedReversedPolarity,swapped.Mistakes.Single().Kind); Assert.AreEqual(85,swapped.HP);
        }
        [Test] public void ChecksCountOnlyOnAFittedLiveOutletAndCompleteTheJob()
        {
            var state=new BoardMissionState(BoardScenario.ResidentialSolo);
            var plan=BoardTestDriver.Plan(BoardScenario.ResidentialSolo);
            // The live checks are the volt readings after the power is back on (proving dead also reads volts, at the slots).
            var steps=plan.ToList(); int on=steps.FindLastIndex(p=>p.action==TrainingAction.BoardBreaker && p.value=="on");
            int checks=steps.Skip(on).Count(p=>p.action==TrainingAction.BoardMeasure && p.value=="AcVolts");
            Assert.AreEqual(3,checks,"Line–neutral, line–ground and neutral–ground");
            foreach(var (a,t,v) in plan.Take(plan.Count-1)) BoardMissionStateAccess.Apply(state,a,t,v);
            Assert.IsFalse(state.Complete,"Two checks are not enough");
            Assert.IsFalse(state.OutletChecked('A'));
            var (la,lt,lv)=plan.Last(); BoardMissionStateAccess.Apply(state,la,lt,lv);
            Assert.IsTrue(state.Complete);
        }
        [Test] public void OutletEvidenceStaysInsideItsOwnFixture()
        {
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardStrip,"ALine","0.55"),"Location 1's vocabulary is unchanged");
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardStrip,"ALine","0.55",BoardLayout.Outlet));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardStrip,"BLine","0.55",BoardLayout.Outlet),"Outlet B is only in Revvy's house");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSeat,"ALine","cw",BoardLayout.Outlet),"A tail names its screw");
            Assert.IsTrue(BoardAssessment.Valid(TrainingAction.BoardSeat,"ALine","AN:ccw",BoardLayout.Outlet));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSwitch,"switch","on",BoardLayout.Outlet));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMount,"B","fit",BoardLayout.Outlet));
            Assert.IsFalse(BoardMissionStateAccess.Apply(Run(BoardScenario.Revvy,(TrainingAction.BoardBreaker,"breaker","off")),TrainingAction.BoardSeat,"ALine","BL:cw"),"A tail never reaches another box");
        }
        [Test] public void RevvyIsScoredByHpAndLosingNamesHim()
        {
            var plan=BoardTestDriver.Plan(BoardScenario.Revvy);
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.RevvyMissionId,contentVersion=BoardAssessment.RevvyVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in plan) run.Append(a,t,v);
            var clean=BoardAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(100,clean.score); Assert.AreEqual(AttemptOutcome.Passed,clean.outcome);
            Assert.AreEqual(BoardAssessment.ResRubricVersion,clean.rubricVersion); Assert.AreEqual("Revvy defeated",clean.feedback.Single().headline);
            Assert.IsTrue(clean.items.All(i=>i.id.StartsWith("RES-BOSS-01-")));
            var lost=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.RevvyMissionId,contentVersion=BoardAssessment.RevvyVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            lost.Append(TrainingAction.BoardMount,"A","remove"); lost.Append(TrainingAction.BoardMount,"B","remove");
            var result=BoardAssessment.Evaluate(lost,EndReason.SafetyStop);
            Assert.AreEqual(AttemptOutcome.Failed,result.outcome); StringAssert.Contains("Revvy",result.failedGates.Single().reason);
        }
    }

    public sealed class ResidentialRouteTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"ResidentialRouteTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }

        /// <summary>A learner who has cleared Location 1, played the way the scene records it.</summary>
        HubTrainingSession LocationOneCleared(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id);
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            foreach(var boss in new[]{BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId}) {
                session.SelectMission(boss); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
                Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            }
            return session;
        }
        static void PlayIntroduction(IHubTrainingSession session)
        {
            Assert.AreEqual(TrainingStage.BoardGuided,session.Stage,"First isolate the outlet");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardStrip,"ALine","0.55"),"Nothing is wired before she has shown the ground");
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage,"Isolated and proven dead: the ground is shown next");
            Assert.IsTrue(session.OutletLesson.ReadyForGround);
            session.BoardDemonstrationCompleted();
            Assert.IsTrue(session.OutletLesson.GroundShown); Assert.IsTrue(session.BoardState.ScrewRight(BoardPoint.AG),"Her ground is on the green screw");
            Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage,"Then she shows reversed polarity");
            Assert.AreEqual(0,session.BoardState.Mistakes.Count);
            session.BoardDemonstrationCompleted();
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
        }

        [Test] public void TheHouseOpensAfterLocationOneAndEachPartOpensTheNext()
        {
            var fresh=new HubTrainingSession(db); fresh.EnableBoardCampaign(); fresh.SelectProfile(db.CreateLearner("RES-LOCKED").id);
            Assert.Throws<InvalidOperationException>(()=>fresh.SelectMission(BoardAssessment.ResIntroMissionId));
            Assert.AreEqual(BoardAssessment.BasicsMissionId,fresh.MissionId,"A refused choice keeps the current mission");

            var session=LocationOneCleared("RES-ORDER");
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.ResSoloMissionId));
            session.SelectMission(BoardAssessment.ResIntroMissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.IsTrue(session.IsResidentialIntro); Assert.IsTrue(session.IsBoardMission);
            session.OrientationCompleted();
            PlayIntroduction(session);
            Assert.IsTrue(db.OutletLessonComplete(session.LearnerId)); Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.ResIntroMissionId));
            int attempts=db.History(session.LearnerId).Length;
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.RevvyMissionId));

            session.SelectMission(BoardAssessment.ResSoloMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(session.IsScoredBoard);
            session.Begin();
            BoardTestDriver.Work(session,BoardTool.Stripper,BoardPoint.ALine);
            Assert.AreEqual(60,session.BoardState.HP,"Touching the live tails costs 40 HP");
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(60,session.Result.score);
            Assert.AreEqual(attempts+1,db.History(session.LearnerId).Length);

            session.SelectMission(BoardAssessment.RevvyMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(BoardAssessment.RevvyVersion,session.Result.contentVersion);
            Assert.IsFalse(session.NeedsRefresher,"Residential missions are retried directly");

            // The lesson replays from its recorded observations after a restart.
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.OutletLessonComplete(session.LearnerId)); Assert.IsTrue(db.HasPassed(session.LearnerId,BoardAssessment.RevvyMissionId));
        }
        [Test] public void TheIntroductionCanBePlayedAgainUnrecorded()
        {
            var session=LocationOneCleared("RES-AGAIN");
            session.SelectMission(BoardAssessment.ResIntroMissionId); session.OrientationCompleted();
            Assert.IsFalse(session.ReplayOutlet(),"Play again needs the lesson finished first");
            PlayIntroduction(session);
            int records=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.ReplayOutlet()); Assert.IsTrue(session.ReplayingOutlet);
            PlayIntroduction(session);
            Assert.IsFalse(session.ReplayingOutlet);
            Assert.AreEqual(records,db.LearningHistory(session.LearnerId).Length,"Playing again records nothing");
        }
        [Test] public void InstructorImportReplaysTheHouseAndRejectsAForgedLesson()
        {
            var session=LocationOneCleared("RES-IMPORT");
            session.SelectMission(BoardAssessment.ResIntroMissionId); session.OrientationCompleted(); PlayIntroduction(session);
            session.SelectMission(BoardAssessment.ResSoloMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("res-test",TrainingJson.Hash("res-test"),"738291");
                var student=teacher.AddStudent("RES-IMPORT-STUDENT",true);
                teacher.Import(transfer,student.id);
                Assert.IsTrue(teacher.StudentHistory(student.id).Any(a=>a.missionId==BoardAssessment.ResSoloMissionId));
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"res-lesson-action\"") && row.Contains("\"outcome\":\"correct\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"outcome\":\"correct\"","\"outcome\":\"retry\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
        }
    }
}
