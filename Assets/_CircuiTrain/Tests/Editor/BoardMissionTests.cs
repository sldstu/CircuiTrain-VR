using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuiTrain.Graph;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Drives Location 1's board missions through the same recorded actions the scene sends.</summary>
    internal static class BoardTestDriver
    {
        public static void CompleteBasics(HubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.BasicsMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            PlayBasics(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsTrue(session.BasicsComplete);
        }
        /// <summary>Tool basics on the board: for each tool, watch Ohmar, then use it on the learner's end.</summary>
        public static void PlayBasics(IHubTrainingSession session, bool resume = false)
        {
            var end=BoardBasicsProgress.LearnerEnd; string target=end.ToString();
            for(int lesson=resume ? session.BasicsLesson.Lesson : 0;lesson<BoardBasicsProgress.LessonCount;lesson++) {
                if (!resume || session.Stage != TrainingStage.BasicsPractice) {
                    Assert.AreEqual(TrainingStage.BasicsTeaching,session.Stage); Assert.AreEqual(lesson,session.BasicsLesson.Lesson);
                    session.BeginBasicsDemonstration(); Assert.AreEqual(TrainingStage.BasicsDemonstration,session.Stage);
                    session.BasicsDemonstrationCompleted(); Assert.AreEqual(TrainingStage.BasicsPractice,session.Stage);
                }
                switch(lesson) {
                    case 0: Work(session,BoardTool.Stripper,end); Assert.IsTrue(session.BoardAct(TrainingAction.BoardStrip,target,"0.55")); break;
                    case 1: Work(session,BoardTool.Pliers,end); Assert.IsTrue(session.BoardAct(TrainingAction.BoardSeat,target,"cw")); break;
                    case 2: Work(session,BoardTool.Screwdriver,end); Assert.IsTrue(session.BoardAct(TrainingAction.BoardTurn,target,"tighten")); break;
                    default: Assert.IsTrue(session.BoardAct(TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.OutN,BoardPoint.OutL),"Ohms")); break;
                }
            }
        }
        public static void CompleteConnect(IHubTrainingSession session)
        {
            session.SelectMission(BoardAssessment.ConnectMissionId);
            if(session.Stage==TrainingStage.Orientation) session.OrientationCompleted();
            for(int part=0;part<4;part++) {
                Assert.AreEqual(TrainingStage.BoardSymbolTeaching,session.Stage);
                session.BoardSymbolDemonstrated();
                Assert.IsFalse(session.ConfirmBoardSymbol((part+1)%4));
                Assert.IsTrue(session.ConfirmBoardSymbol(part));
            }
            Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage);
            session.BoardDemonstrationCompleted();
            Assert.AreEqual(TrainingStage.BoardGuidedFix,session.Stage);
            Solve(session,()=>session.Stage==TrainingStage.BoardGuidedFix);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsTrue(session.BoardLesson.Complete);
        }
        public static void Work(IHubTrainingSession session,BoardTool tool,BoardPoint point) => session.BoardAct(TrainingAction.BoardWork,BoardAssessment.Work(tool,point));
        /// <summary>The recorded actions that carry out one coach step, exactly as the scene's gestures send them.</summary>
        public static List<(TrainingAction action,string target,string value)> Actions(BoardStep step)
        {
            var list=new List<(TrainingAction,string,string)>(); var p=step.Point.ToString();
            void Do(TrainingAction a,string t,string v="") => list.Add((a,t,v));
            switch(step.Kind) {
                case BoardStepKind.BreakerOff: Do(TrainingAction.BoardBreaker,"breaker","off"); break;
                case BoardStepKind.BreakerOn: Do(TrainingAction.BoardBreaker,"breaker","on"); break;
                case BoardStepKind.SwitchOn: Do(TrainingAction.BoardSwitch,"switch","on"); break;
                case BoardStepKind.ProveDead: case BoardStepKind.CheckOutlet: Do(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Other),"AcVolts"); break;
                case BoardStepKind.TestCircuit: case BoardStepKind.TestBond: Do(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Other),"Ohms"); break;
                case BoardStepKind.Strip: Do(TrainingAction.BoardWork,"Stripper:"+p); Do(TrainingAction.BoardStrip,p,"0.55"); break;
                case BoardStepKind.Hook: Do(TrainingAction.BoardWork,"Pliers:"+p); Do(TrainingAction.BoardSeat,p,WiringBoard.Lands(step.Point) ? BoardAssessment.Seat(step.Other,true):"cw"); break;
                case BoardStepKind.Tighten: Do(TrainingAction.BoardWork,"Screwdriver:"+p); Do(TrainingAction.BoardTurn,p,"tighten"); break;
                case BoardStepKind.Loosen: Do(TrainingAction.BoardWork,"Screwdriver:"+p); Do(TrainingAction.BoardTurn,p,"loosen"); break;
                case BoardStepKind.Unhook: Do(TrainingAction.BoardWork,"Pliers:"+p); Do(TrainingAction.BoardRemove,p); break;
                case BoardStepKind.RemoveOutlet: Do(TrainingAction.BoardMount,step.Outlet.ToString(),"remove"); break;
                case BoardStepKind.FitOutlet: Do(TrainingAction.BoardMount,step.Outlet.ToString(),"fit"); break;
                case BoardStepKind.Lock: Do(TrainingAction.BoardLock,"breaker","lock"); break;
                case BoardStepKind.Unlock: Do(TrainingAction.BoardLock,"breaker","unlock"); break;
                case BoardStepKind.MachineOn: Do(TrainingAction.BoardBreaker,"breaker-m","on"); break;
                case BoardStepKind.MachineOff: Do(TrainingAction.BoardBreaker,"breaker-m","off"); break;
                case BoardStepKind.Clamp: Do(TrainingAction.BoardMeasure,BoardAssessment.Pair(step.Point,step.Point),"Amps"); break;
                case BoardStepKind.MountBreaker: Do(TrainingAction.BoardSlot,step.Slot.ToString(),WiringBoard.ScheduleAmps.ToString()); break;
                case BoardStepKind.RemoveBreaker: Do(TrainingAction.BoardSlot,step.Slot.ToString(),"remove"); break;
                case BoardStepKind.BranchOn: Do(TrainingAction.BoardBreaker,"breaker-"+step.Slot,"on"); break;
                case BoardStepKind.BranchOff: Do(TrainingAction.BoardBreaker,"breaker-"+step.Slot,"off"); break;
            }
            return list;
        }
        /// <summary>Follows the guide's advice to the end; the same actions the scene's gestures record.</summary>
        public static void Solve(IHubTrainingSession session,Func<bool> active,int limit=160)
        {
            for(int i=0;i<limit && active();i++) {
                var actions=Actions(BoardCoach.Next(session.BoardState));
                if(actions.Count==0) return;
                foreach(var (a,t,v) in actions) session.BoardAct(a,t,v);
            }
        }
        /// <summary>Solves a standalone state the same way, for pure scoring tests.</summary>
        public static List<(TrainingAction action,string target,string value)> Plan(BoardScenario scenario)
        {
            var state=new BoardMissionState(scenario); var plan=new List<(TrainingAction,string,string)>();
            for(int i=0;i<160 && !state.Complete;i++)
                foreach(var (a,t,v) in Actions(BoardCoach.Next(state))) { plan.Add((a,t,v)); BoardMissionStateAccess.Apply(state,a,t,v); }
            Assert.IsTrue(state.Complete,"The guide's advice completes "+scenario);
            return plan;
        }
    }
    /// <summary>Applies an observation through the evidence validator, as replay does.</summary>
    internal static class BoardMissionStateAccess
    {
        public static bool Apply(BoardMissionState state,TrainingAction action,string target,string value)
        {
            var method=typeof(BoardMissionState).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            return (bool)method.Invoke(state,new object[]{action,target,value,state.Events});
        }
    }

    public sealed class BoardCircuitTests
    {
        [Test] public void CompletedBoardLightsThroughTheGraphAndTheMeterReadsTheLamp()
        {
            var lit=WiringBoard.Completed().Power(BreakerState.On,true);
            var analysis=lit.Analyze();
            Assert.IsTrue(analysis.Lit); Assert.AreEqual(CircuitState.LiveSafe,analysis.Live.State); Assert.IsTrue(analysis.ReadyToEnergize);
            Assert.AreEqual("230",lit.Measure(MeterMode.AcVolts,BoardPoint.OutN,BoardPoint.OutL).Display);
            Assert.AreEqual("Err",lit.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL).Display);
            var dead=WiringBoard.Completed().Power(BreakerState.Off,true);
            Assert.AreEqual("0.0",dead.Measure(MeterMode.AcVolts,BoardPoint.OutN,BoardPoint.OutL).Display);
            Assert.AreEqual("176",dead.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL).Display);
            Assert.AreEqual(WiringBoard.OpenDisplay,WiringBoard.Completed().Power(BreakerState.Off,false).Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL).Display,"An open switch reads OL");
        }
        [Test] public void OverStrippedCopperShortsOnlyWhenTheGraphReachesNeutral()
        {
            var shorted=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true).Power(BreakerState.Off,true);
            var analysis=shorted.Analyze();
            Assert.IsTrue(analysis.ShortAsWired); Assert.AreEqual(BoardPoint.LampL,analysis.ShortSite); CollectionAssert.Contains(analysis.ExposedCopper,BoardPoint.LampL);
            var reading=shorted.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL);
            Assert.IsTrue(reading.Beep); Assert.IsTrue(reading.IsShort);
            // With the white return missing there is no neutral to reach: bare copper alone is not a short.
            var noReturn=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true).Unprepared(BoardPoint.LampN).Power(BreakerState.On,true);
            Assert.IsFalse(noReturn.Analyze().ShortAsWired);
            Assert.AreEqual(CircuitState.PowerOff,noReturn.Analyze().Live.State);
        }
        [Test] public void StrayStrandsShortAndACounterClockwiseHookOpensTheCircuit()
        {
            var strands=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Good,WireWrap.Clockwise,true,true,true).Power(BreakerState.On,true);
            Assert.AreEqual(CircuitState.LiveHazardous,strands.Analyze().Live.State);
            var ccw=WiringBoard.Completed().Termination(BoardPoint.OutL,StripLength.Good,WireWrap.CounterClockwise,true,true).Power(BreakerState.Off,true);
            Assert.IsTrue(ccw.Analyze().OpenAsWired); CollectionAssert.Contains(ccw.Analyze().LooseTerminations,BoardPoint.OutL);
            Assert.AreEqual(WiringBoard.OpenDisplay,ccw.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL).Display);
        }
        [Test] public void CoachSolvesEveryScenarioWithoutAMistake()
        {
            foreach(BoardScenario scenario in Enum.GetValues(typeof(BoardScenario))) {
                var state=new BoardMissionState(scenario);
                foreach(var (action,target,value) in BoardTestDriver.Plan(scenario)) BoardMissionStateAccess.Apply(state,action,target,value);
                Assert.IsTrue(state.Complete,scenario+" completes"); Assert.AreEqual(0,state.Mistakes.Count,scenario+" without mistakes"); Assert.AreEqual(100,state.HP);
            }
        }
    }

    public sealed class BoardScoringTests
    {
        static BoardMissionState Run(BoardScenario scenario,params (TrainingAction,string,string)[] actions)
        {
            var state=new BoardMissionState(scenario);
            foreach(var (a,t,v) in actions) BoardMissionStateAccess.Apply(state,a,t,v);
            return state;
        }
        [Test] public void WorkingLiveCostsFortyHpAndTwiceIsGameOver()
        {
            var state=Run(BoardScenario.MadameShort,(TrainingAction.BoardWork,"Stripper:SwIn",""));
            Assert.AreEqual(60,state.HP); Assert.IsFalse(state.GameOver); Assert.AreEqual(BoardEffect.Shock,state.LastEffect);
            BoardMissionStateAccess.Apply(state,TrainingAction.BoardWork,"Stripper:SwIn","");
            Assert.AreEqual(20,state.HP); Assert.IsTrue(state.GameOver);
        }
        [Test] public void SwitchingIntoAShortTripsTheBreakerAndCostsForty()
        {
            var state=Run(BoardScenario.MadameShort,(TrainingAction.BoardSwitch,"switch","on"));
            // The switch's line wire is still unprepared, so nothing flows and nothing trips,
            // but switching on an untested live circuit is still a small procedure mistake.
            Assert.AreEqual(BreakerState.On,state.Board.BreakerState);
            Assert.AreEqual(BoardMistakeKind.UntestedEnergize,state.Mistakes.Single().Kind); Assert.AreEqual(95,state.HP);
            var fault=new BoardMissionState(BoardScenario.GuidedFix);
            foreach(var (a,t,v) in new[]{(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardBreaker,"breaker","on")}) BoardMissionStateAccess.Apply(fault,a,t,v);
            Assert.AreEqual(BreakerState.Tripped,fault.Board.BreakerState); Assert.AreEqual(BoardEffect.Trip,fault.LastEffect);
            Assert.IsTrue(fault.Mistakes.Any(m=>m.Kind==BoardMistakeKind.EnergizedShort && m.Cost==40));
        }
        [Test] public void SmallMistakesAreChargedOncePerSituation()
        {
            var state=Run(BoardScenario.MadameShort,
                (TrainingAction.BoardBreaker,"breaker","off"),
                (TrainingAction.BoardWork,"Stripper:SwIn",""),(TrainingAction.BoardWork,"Pliers:SwIn",""),
                (TrainingAction.BoardMeasure,"OutN:OutL","AcVolts"),(TrainingAction.BoardWork,"Stripper:SwIn",""));
            Assert.AreEqual(1,state.Mistakes.Count(m=>m.Kind==BoardMistakeKind.UnverifiedWork),"One charge until isolation is proven");
            Assert.IsTrue(state.IsolationVerified); Assert.AreEqual(95,state.HP);
            var live=Run(BoardScenario.MadameShort,(TrainingAction.BoardMeasure,"OutN:OutL","Ohms"),(TrainingAction.BoardMeasure,"OutN:OutL","Ohms"));
            Assert.AreEqual(1,live.Mistakes.Count(m=>m.Kind==BoardMistakeKind.OhmsOnLive)); Assert.AreEqual(95,live.HP);
        }
        [Test] public void LedgerAlwaysTotalsTheRemainingHp()
        {
            var state=Run(BoardScenario.MadameShort,(TrainingAction.BoardWork,"Stripper:SwIn",""),(TrainingAction.BoardMeasure,"OutN:OutL","Ohms"));
            var ledger=BoardAssessment.Ledger(state);
            Assert.AreEqual(state.HP,ledger.Sum(),.001); Assert.IsTrue(ledger.All(c=>c>=0 && c<=25));
            Assert.AreEqual(0,ledger[3],.001,"Live work empties Safety first");
        }
        static ActiveRun RunOf(string missionId,IEnumerable<(TrainingAction action,string target,string value)> actions)
        {
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=missionId,contentVersion=BoardAssessment.Version(missionId),startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in actions) run.Append(a,t,v);
            return run;
        }
        [Test] public void CleanRunScoresOneHundredAndALiveTouchStillPassesAtSixty()
        {
            var clean=BoardAssessment.Evaluate(RunOf(BoardAssessment.MadameMissionId,BoardTestDriver.Plan(BoardScenario.MadameShort)),EndReason.Submitted);
            Assert.AreEqual(100,clean.score); Assert.AreEqual(AttemptOutcome.Passed,clean.outcome); Assert.AreEqual(20,clean.items.Length);
            Assert.AreEqual("FB-BOARD-CLEAN",clean.feedback.Single().id);
            var touched=new[]{(TrainingAction.BoardWork,"Screwdriver:SwOut","")}.Concat(BoardTestDriver.Plan(BoardScenario.MadameShort));
            var sixty=BoardAssessment.Evaluate(RunOf(BoardAssessment.MadameMissionId,touched),EndReason.Submitted);
            Assert.AreEqual(60,sixty.score); Assert.AreEqual(AttemptOutcome.Passed,sixty.outcome);
            Assert.AreEqual("FB-BOARD-LiveWork",sixty.feedback[0].id);
        }
        [Test] public void GameOverFailsWithItsGateAndUnfinishedWorkKeepsOnlyEarnedTask()
        {
            var lost=BoardAssessment.Evaluate(RunOf(BoardAssessment.RevengeMissionId,new[]{(TrainingAction.BoardWork,"Pliers:OutN",""),(TrainingAction.BoardWork,"Pliers:OutN","")}),EndReason.SafetyStop);
            Assert.AreEqual(AttemptOutcome.Failed,lost.outcome); Assert.AreEqual("BOARD-HP",lost.failedGates.Single().id); Assert.AreEqual(20,lost.score);
            var unfinished=BoardAssessment.Evaluate(RunOf(BoardAssessment.MadameMissionId,new[]{(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardMeasure,"OutN:OutL","AcVolts")}),EndReason.Abandoned);
            Assert.AreEqual(AttemptOutcome.Failed,unfinished.outcome); Assert.AreEqual("BOARD-INCOMPLETE",unfinished.failedGates.Single().id);
            Assert.Less(unfinished.task,25); Assert.Greater(unfinished.task,0);
        }
        [Test] public void EvidenceAfterTheEndOrForAnotherMissionIsRejected()
        {
            var plan=BoardTestDriver.Plan(BoardScenario.MadameShort).ToList();
            plan.Add((TrainingAction.BoardSwitch,"switch","off"));
            Assert.Throws<InvalidOperationException>(()=>BoardAssessment.Evaluate(RunOf(BoardAssessment.MadameMissionId,plan),EndReason.Submitted));
            Assert.Throws<InvalidOperationException>(()=>BoardAssessment.State(BoardAssessment.MadameMissionId,new[]{new EvidenceEvent {action=TrainingAction.BoardDemonstration}}));
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardWork,"Meter:OutL",""),"The meter never counts as touching with a tool");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardStrip,"SwIn","0.2"),"A pull below the minimum is not a strip");
        }
    }

    public sealed class BoardRouteTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"BoardRouteTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }
        HubTrainingSession NewSession(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id); return session;
        }
        [TestCase(BoardAssessment.ConnectMissionId)]
        [TestCase(BoardAssessment.ResIntroMissionId)]
        [TestCase(BoardAssessment.SchSoloMissionId)]
        [TestCase(BoardAssessment.OverloadMissionId)]
        [TestCase(BoardAssessment.ArchibaldMissionId)]
        public void GrantedMissionCanStartOnFreshAccount(string mission)
        {
            var session = NewSession("GRANTED");
            Assert.Throws<InvalidOperationException>(() => session.SelectMission(mission));
            db.SetTeacherUnlocks(session.LearnerId, new[] {mission});
            session.SelectMission(mission);
            if (session.Stage == TrainingStage.Orientation) session.OrientationCompleted();
            else session.Begin();
            Assert.AreEqual(mission, session.MissionId);
            Assert.AreNotEqual(TrainingStage.Ready, session.Stage);
            Assert.AreNotEqual(TrainingStage.Orientation, session.Stage);
            Assert.IsFalse(db.BoardMissionCleared(session.LearnerId, mission));
        }

        [Test] public void RestoredAttemptCountsOnceAndRemainsAvailableOffline()
        {
            var session = NewSession("RETURNING");
            var run = new ActiveRun {id="external-attempt", installationId="other-device", startedUtc=DateTime.UtcNow.ToString("O"),
                missionId=BoardAssessment.RevvyMissionId, contentVersion=BoardAssessment.RevvyVersion};
            foreach (var (action,target,value) in BoardTestDriver.Plan(BoardScenario.Revvy)) run.Append(action,target,value);
            var original = BoardAssessment.Evaluate(run,EndReason.Submitted);
            var row = JsonUtility.FromJson<CloudRows.SavedAttempt>(JsonUtility.ToJson(CloudRows.FromAttempt(original,"student","level")));
            row.attempt_evidence=CloudRows.FromEvidence(original,"server-attempt");
            row.score=original.score-5;
            Assert.IsFalse(db.RestoreAttempts(session.LearnerId,new[]{row}),"A server score that disagrees with replayed actions cannot restore.");
            row.score=original.score;
            row.passed=false;
            Assert.IsFalse(db.RestoreAttempts(session.LearnerId,new[]{row}),"A server pass flag that disagrees with replayed actions cannot restore.");
            row.passed=true;
            Assert.IsTrue(db.RestoreAttempts(session.LearnerId,new[]{row}));
            Assert.IsFalse(db.RestoreAttempts(session.LearnerId,new[]{row}));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var restored = db.History(session.LearnerId).Single();
            Assert.AreEqual(original.id,restored.id);
            Assert.AreEqual(original.score,restored.score);
            Assert.AreEqual(original.events.Length,restored.events.Length);
            Assert.IsTrue(db.BoardMissionCleared(session.LearnerId,BoardAssessment.RevvyMissionId));
            Assert.IsNull(db.MissingBoardPrerequisite(session.LearnerId,BoardAssessment.SchIntroMissionId));
        }

        [Test] public void DownloadedCheckpointSurvivesRestartAndCanBeFinishedOffline()
        {
            var original = NewSession("FIRST");
            original.OrientationCompleted();
            original.BeginBasicsDemonstration();
            original.BasicsDemonstrationCompleted();
            var observations = db.LearningHistory(original.LearnerId)
                .Where(r => r.missionId == BoardAssessment.BasicsMissionId)
                .Select(r => CloudRows.FromLearning(r,"student","level")).ToArray();
            string path = Path.Combine(directory, "second.sqlite3");
            using (var second = new TrainingRepository(path)) {
                var local = second.CreateLearner("SECOND");
                Assert.IsTrue(second.RestoreLesson(local.id, BoardAssessment.BasicsMissionId, observations));
                Assert.IsFalse(second.RestoreLesson(local.id, BoardAssessment.BasicsMissionId, observations));
            }
            using (var second = new TrainingRepository(path)) {
                var session = new HubTrainingSession(second);
                session.EnableBoardCampaign();
                session.SelectProfile(second.Profiles().Single().id);
                Assert.AreEqual(TrainingStage.BasicsPractice, session.Stage);
                BoardTestDriver.PlayBasics(session, true);
                Assert.IsTrue(second.BoardMissionCleared(session.LearnerId, BoardAssessment.BasicsMissionId));
                session.SelectMission(BoardAssessment.ConnectMissionId);
            }
        }

        [Test] public void MissionsOpenInOrderAndLessonsAreRecordedButNotScored()
        {
            var session=NewSession("BOARD-ORDER");
            Assert.AreEqual(BoardAssessment.BasicsMissionId,session.MissionId);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.ConnectMissionId));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.MadameMissionId));
            BoardTestDriver.CompleteBasics(session);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.MadameMissionId));
            BoardTestDriver.CompleteConnect(session);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.RevengeMissionId));
            Assert.IsEmpty(db.History(session.LearnerId));
            Assert.IsTrue(db.BoardMissionCleared(session.LearnerId,BoardAssessment.ConnectMissionId));
            // The lesson is rebuilt from its recorded observations after a restart.
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.BoardLessonComplete(session.LearnerId));
            var resumed=new HubTrainingSession(db); resumed.EnableBoardCampaign(); resumed.SelectProfile(session.LearnerId);
            Assert.AreEqual(BoardAssessment.MadameMissionId,resumed.MissionId); Assert.AreEqual(TrainingStage.Ready,resumed.Stage);
        }
        static string EarlierLessonsLearner(TrainingRepository db,string alias,bool milestone)
        {
            // A learner who did the four hands-on lessons of the earlier route, with or without its completion record.
            string id=db.CreateLearner(alias).id;
            db.CompleteOrientation(id); db.PrepareManualToolLessons(id);
            for(int tool=0;tool<4;tool++) {
                db.LogHandsOnDemonstration(id);
                Assert.IsTrue(db.SelectPracticeTool(id,tool));
                ControlledToolTestDriver.Complete(()=>db.CurrentToolTeaching(id).Practice,(a,n)=>db.PracticeToolInput(id,a,n));
                Assert.IsTrue(db.AdvanceToolLesson(id));
            }
            if(milestone) db.CompleteToolBasics(id);
            return id;
        }
        [Test] public void ToolLessonsFinishedInAnEarlierRouteStillPlayToolBasics()
        {
            string id=EarlierLessonsLearner(db,"BOARD-EARLIER",false);
            Assert.IsTrue(db.CurrentToolTeaching(id).ManualPrepared); Assert.IsFalse(db.BasicsComplete(id));
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(id);
            Assert.AreEqual(BoardAssessment.BasicsMissionId,session.MissionId,"Tool basics is never skipped");
            Assert.AreEqual(TrainingStage.Orientation,session.Stage);
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.ConnectMissionId));
            session.OrientationCompleted();
            BoardTestDriver.PlayBasics(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            Assert.IsTrue(db.BasicsComplete(id)); Assert.IsTrue(db.BasicsBoard(id).Complete);
            var resumed=new HubTrainingSession(db); resumed.EnableBoardCampaign(); resumed.SelectProfile(id);
            Assert.AreEqual(BoardAssessment.ConnectMissionId,resumed.MissionId);
        }
        [Test] public void FinishedToolBasicsStaysFinishedAndCanBePlayedAgainUnrecorded()
        {
            // Completed the earlier hands-on Tool basics: still complete, and the board lessons can be replayed.
            string id=EarlierLessonsLearner(db,"BOARD-DONE-BEFORE",true);
            Assert.IsTrue(db.BasicsComplete(id));
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(id);
            Assert.AreEqual(BoardAssessment.ConnectMissionId,session.MissionId);
            session.SelectMission(BoardAssessment.BasicsMissionId);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            int records=db.LearningHistory(id).Length;
            Assert.IsTrue(session.ReplayBasics()); Assert.IsTrue(session.ReplayingBasics);
            BoardTestDriver.PlayBasics(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsFalse(session.ReplayingBasics);
            Assert.AreEqual(records,db.LearningHistory(id).Length,"Playing again records nothing");
        }
        [Test] public void FinishedFirstConnectionCanBePlayedAgainUnrecorded()
        {
            var session=NewSession("BOARD-CONNECT-AGAIN");
            BoardTestDriver.CompleteBasics(session);
            session.SelectMission(BoardAssessment.ConnectMissionId);
            Assert.IsFalse(session.ReplayConnect(),"Play again needs the lesson finished first");
            BoardTestDriver.CompleteConnect(session);
            string id=session.LearnerId;
            int records=db.LearningHistory(id).Length;
            Assert.IsTrue(session.ReplayConnect()); Assert.IsTrue(session.ReplayingConnect);
            Assert.AreEqual(TrainingStage.BoardSymbolTeaching,session.Stage);
            Assert.AreEqual(0,session.BoardSymbolIndex,"Playing again starts from the symbols");
            for(int part=0;part<4;part++) {
                session.BoardSymbolDemonstrated();
                Assert.IsFalse(session.ConfirmBoardSymbol((part+1)%4));
                Assert.IsTrue(session.ConfirmBoardSymbol(part));
            }
            Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage);
            session.BoardDemonstrationCompleted();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuidedFix);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsFalse(session.ReplayingConnect);
            Assert.AreEqual(records,db.LearningHistory(id).Length,"Playing again records nothing");
            Assert.IsTrue(db.BoardLessonComplete(id));
            // Leaving a replay part-way returns to the finished mission.
            Assert.IsTrue(session.ReplayConnect()); session.BoardSymbolDemonstrated();
            session.SelectMission(BoardAssessment.ConnectMissionId);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsFalse(session.ReplayingConnect);
            Assert.AreEqual(records,db.LearningHistory(id).Length);
        }
        [Test] public void ToolBasicsTeachesOneToolAtATimeOnTheLearnersOwnEnd()
        {
            var session=NewSession("BOARD-BASICS");
            Assert.AreEqual(TrainingStage.Orientation,session.Stage);
            session.OrientationCompleted();
            Assert.AreEqual(TrainingStage.BasicsTeaching,session.Stage); Assert.AreEqual(BoardTool.Stripper,session.BasicsLesson.Tool);
            var end=BoardBasicsProgress.LearnerEnd; string mine=end.ToString(), ohmars=BoardBasicsProgress.OhmarEnd.ToString();
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardStrip,mine,"0.55"),"Nothing is done before Ohmar has shown it");
            session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
            var board=session.BoardState.Board;
            Assert.AreEqual(StripLength.Good,board.End(BoardBasicsProgress.OhmarEnd).Strip,"Ohmar stripped his own end");
            Assert.AreEqual(StripLength.None,board.End(end).Strip);
            Assert.AreEqual(BreakerState.Off,board.BreakerState);
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Pliers,end)),"Only this lesson's tool");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardStrip,ohmars,"0.55"),"Not Ohmar's end");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardBreaker,"breaker","on"),"The breaker stays off");
            BoardTestDriver.Work(session,BoardTool.Stripper,end);
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardStrip,mine,"0.90"));
            Assert.AreEqual(0,session.BasicsLesson.Lesson,"Too much bare copper does not finish the lesson");
            Assert.AreEqual(BoardStepKind.Strip,session.BasicsLesson.Step.Kind);
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardStrip,mine,"0.55"));
            Assert.AreEqual(1,session.BasicsLesson.Lesson); Assert.AreEqual(TrainingStage.BasicsTeaching,session.Stage);
            session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
            BoardTestDriver.Work(session,BoardTool.Pliers,end);
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardSeat,mine,"ccw"));
            Assert.AreEqual(BoardStepKind.Unhook,session.BasicsLesson.Step.Kind,"A wrong-way hook comes off first");
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardRemove,mine));
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardSeat,mine,"cw"));
            Assert.AreEqual(2,session.BasicsLesson.Lesson);
            session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
            BoardTestDriver.Work(session,BoardTool.Screwdriver,end);
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardTurn,mine,"tighten"));
            Assert.AreEqual(3,session.BasicsLesson.Lesson);
            session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.OutN,BoardPoint.OutL),"AcVolts"));
            Assert.AreEqual(3,session.BasicsLesson.Lesson,"Volts on a dead board is not the circuit test");
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.OutN,BoardPoint.OutL),"Ohms"));
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsTrue(session.BasicsComplete);
            Assert.IsEmpty(db.History(session.LearnerId),"Tool basics is never scored");
            // The recorded lesson replays after a restart and on an instructor's import; a forged step does not.
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.BasicsComplete(session.LearnerId));
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("board-test",TrainingJson.Hash("board-test"),"738291");
                var student=teacher.AddStudent("BOARD-BASICS-STUDENT",true);
                teacher.Import(transfer,student.id);
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"basics-lesson-action\"") && row.Contains("\"actionValue\":\"0.90\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"actionValue\":\"0.90\"","\"actionValue\":\"0.60\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
        }
        [Test] public void FailingKeepsTheNextMissionLockedAndRetryNeverNeedsARefresher()
        {
            var session=NewSession("BOARD-RETRY");
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            session.SelectMission(BoardAssessment.MadameMissionId);
            for(int attempt=0;attempt<3;attempt++) {
                session.Begin();
                BoardTestDriver.Work(session,BoardTool.Stripper,BoardPoint.SwIn); BoardTestDriver.Work(session,BoardTool.Stripper,BoardPoint.SwIn);
                Assert.AreEqual(TrainingStage.Result,session.Stage); Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome);
                Assert.AreEqual(EndReason.SafetyStop,session.Result.reason);
                Assert.IsFalse(session.NeedsRefresher,"Board bosses are retried directly");
                Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.RevengeMissionId));
            }
            session.Begin(); BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            session.SelectMission(BoardAssessment.RevengeMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(5,db.History(session.LearnerId).Length);
        }
        [Test] public void InstructorImportReplaysBoardEvidenceAndRejectsAForgedLesson()
        {
            var session=NewSession("BOARD-IMPORT");
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            session.SelectMission(BoardAssessment.MadameMissionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("board-test",TrainingJson.Hash("board-test"),"738291");
                var student=teacher.AddStudent("BOARD-IMPORT-STUDENT",true);
                teacher.Import(transfer,student.id);
                Assert.AreEqual(1,teacher.StudentHistory(student.id).Length);
                // Flipping one recorded lesson outcome must not survive replay, even with a fresh checksum.
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"board-lesson-action\"") && row.Contains("\"outcome\":\"correct\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"outcome\":\"correct\"","\"outcome\":\"retry\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
        }
    }
}
