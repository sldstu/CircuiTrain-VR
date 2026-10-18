using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Location 5's panel DP-1: two branch circuits on their breakers, the dead-front, the bond and the clamp, all from the shared graph.</summary>
    public sealed class PowerCircuitTests
    {
        static WiringBoard Panel() => WiringBoard.Completed(BoardLayout.PowerPanel);
        static string Clamp(WiringBoard board,BoardPoint conductor) => board.Measure(MeterMode.Amps,conductor,conductor).Display;
        static BoardMissionState Run(BoardScenario scenario,params (TrainingAction,string,string)[] actions)
        {
            var state=new BoardMissionState(scenario);
            foreach(var (a,t,v) in actions) BoardMissionStateAccess.Apply(state,a,t,v);
            return state;
        }

        [Test] public void TheFinishedPanelCarriesEachCircuitOnItsOwnBreaker()
        {
            var a=Panel().Analyze();
            Assert.AreEqual(WiringBoard.FanAmps,a.SlotAmps[WiringBoard.SlotIndex('A')],.01f,"Circuit 5 carries the fan");
            Assert.AreEqual(WiringBoard.OutletLoadAmps,a.SlotAmps[WiringBoard.SlotIndex('B')],.01f,"Circuit 3 carries outlet C's load");
            Assert.IsFalse(a.PanelOverloaded); CollectionAssert.IsEmpty(a.OversizedSlots); CollectionAssert.IsEmpty(a.WrongSlots);
            CollectionAssert.IsEmpty(a.DoubleTaps); CollectionAssert.IsEmpty(a.DarkLoads); Assert.IsTrue(a.BondingClean); Assert.IsTrue(a.ReadyToEnergize);
            Assert.IsTrue(WiringBoard.Slots.All(s=>Panel().SlotRating(s)==WiringBoard.ScheduleAmps),"Both on the schedule's 20 A breaker");
        }
        [Test] public void TheClampReadsThroughTheDeadFrontButTheProbesNeedItOff()
        {
            var state=new BoardMissionState(BoardScenario.PowerIntro);
            Assert.IsTrue(state.Board.DeadFrontOn);
            Assert.IsTrue(BoardMissionStateAccess.Apply(state,TrainingAction.BoardMeasure,"BL:BL","Amps"),"The clamp goes round the cable where it leaves the panel");
            Assert.AreEqual(WiringBoard.OutletLoadAmps,state.LastReading.Value,.05f);
            Assert.IsFalse(state.FoundOverload,"13.8 A on a 20 A wire is no overload");
            Assert.IsFalse(BoardMissionStateAccess.Apply(state,TrainingAction.BoardMeasure,"NeutralBar:Bus","AcVolts"),"The bus is behind the dead-front");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardMeasure,"Bus:Bus","Amps",BoardLayout.PowerPanel),"The clamp goes round a circuit's wire, not the bus");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSlot,"A","20",BoardLayout.FactoryLighting),"Only the panel has slots");
            Assert.IsFalse(BoardAssessment.Valid(TrainingAction.BoardSlot,"A","30",BoardLayout.PowerPanel),"Only the tray's breakers");
            Assert.AreEqual(0,state.Mistakes.Count);
        }
        [Test] public void ABreakerGoesInOnlyWithTheMainOffAndTheFrontOffAndComesOutOnlyWithoutItsWire()
        {
            var shut=Run(BoardScenario.PowerIntro,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardLock,"breaker","lock"));
            Assert.IsFalse(BoardMissionStateAccess.Apply(shut,TrainingAction.BoardSlot,"A","20"),"The dead-front is still on");
            var open=Run(BoardScenario.PowerIntro,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardLock,"breaker","lock"),
                (TrainingAction.BoardMount,"A","remove"),(TrainingAction.BoardMeasure,"NeutralBar:Bus","AcVolts"));
            Assert.IsTrue(open.IsolationVerified);
            Assert.IsTrue(BoardMissionStateAccess.Apply(open,TrainingAction.BoardSlot,"A","20")); Assert.AreEqual(20,open.Board.SlotRating('A'));
            Assert.IsFalse(open.Board.BranchOn('A'),"A new breaker goes in OFF");
            Assert.IsFalse(BoardMissionStateAccess.Apply(open,TrainingAction.BoardSlot,"A","40"),"The slot is full");
            Assert.IsFalse(BoardMissionStateAccess.Apply(open,TrainingAction.BoardSlot,"B","remove"),"Circuit 3's wire is still under its screw");
            Assert.AreEqual(0,open.Mistakes.Count);
            var live=Run(BoardScenario.PowerIntro,(TrainingAction.BoardMount,"A","remove"),(TrainingAction.BoardSlot,"A","20"));
            CollectionAssert.Contains(live.Mistakes.Select(m=>m.Kind).ToList(),BoardMistakeKind.LiveWork,"Into the live bus is live work");
            Assert.AreEqual(0,live.Board.SlotRating('A'));
        }
        [Test] public void ABreakerTooBigForItsWireIsADangerousMistakeToPower()
        {
            var a=WiringBoard.Completed(BoardLayout.PowerPanel).Slot('B',40,true).Analyze();
            CollectionAssert.AreEqual(new[]{'B'},a.OversizedSlots,"40 A on 3.5 mm² wire");
            var state=Run(BoardScenario.PowerSolo,(TrainingAction.BoardBreaker,"breaker","off"),(TrainingAction.BoardBreaker,"breaker","on"));
            var mistake=state.Mistakes.First(m=>m.Kind==BoardMistakeKind.EnergizedOversizedBreaker);
            Assert.AreEqual(MistakeSeverity.Dangerous,mistake.Severity);
            var wrong=WiringBoard.Completed(BoardLayout.PowerPanel).Slot('A',15,true).Analyze();
            CollectionAssert.AreEqual(new[]{'A'},wrong.WrongSlots,"15 A is not what the schedule gives circuit 5");
        }
        [Test] public void InsideTheLivePanelIsLiveWorkAndInArchibaldsFightTheArcFlash()
        {
            var solo=Run(BoardScenario.PowerSolo,(TrainingAction.BoardMount,"A","remove"),(TrainingAction.BoardWork,"Screwdriver:BL",""));
            Assert.AreEqual(BoardMistakeKind.LiveWork,solo.Mistakes.Single().Kind); Assert.AreEqual(60,solo.HP); Assert.IsFalse(solo.GameOver);
            var boss=Run(BoardScenario.Archibald,(TrainingAction.BoardWork,"Screwdriver:BL",""));
            Assert.AreEqual(BoardMistakeKind.ArcFlash,boss.Mistakes.Single().Kind); Assert.IsTrue(boss.ArcFlashed && boss.GameOver);
            Assert.AreEqual(BoardEffect.Arc,boss.LastEffect);
            var outlet=Run(BoardScenario.Archibald,(TrainingAction.BoardMount,"C","remove"));
            Assert.IsFalse(outlet.ArcFlashed,"Outlet C on the wall is not the panel");
        }
        [Test] public void ArchibaldsPanelHidesEveryTrickBeatenSoFar()
        {
            var board=BoardScenarios.Start(BoardScenario.Archibald); var a=board.Analyze();
            Assert.IsFalse(board.DeadFrontOn,"He left it open and live");
            Assert.IsTrue(a.PanelOverloaded,"Lord Overload: the fan tapped under circuit 3's breaker");
            CollectionAssert.AreEquivalent(new[]{BoardPoint.BL,BoardPoint.BN},a.DoubleTaps);
            Assert.AreEqual(0,board.SlotRating('A')); CollectionAssert.AreEqual(new[]{'B'},a.OversizedSlots,"A breaker that never trips");
            CollectionAssert.Contains(a.LooseFittings,BoardPoint.PanelBond,"The Floater: the enclosure's bond loose");
            CollectionAssert.IsSupersetOf(a.WrongTerminals,new[]{BoardPoint.CL,BoardPoint.CN},"Revvy: outlet C's line and neutral swapped");
            Assert.AreEqual(StripLength.Long,board.End(BoardPoint.BLine).Strip,"Madame Short: bare copper on circuit 3's line");
            Assert.AreEqual("21.0",Clamp(board,BoardPoint.BL),"21 A on a 20 A wire");
        }
    }

    public sealed class PowerScoringTests
    {
        static readonly BoardScenario[] Jobs={BoardScenario.PowerIntro,BoardScenario.PowerSolo,BoardScenario.Archibald};

        [Test] public void TheGuideSolvesEveryPanelJobWithoutAMistake()
        {
            foreach(var scenario in Jobs) {
                var state=new BoardMissionState(scenario);
                foreach(var (a,t,v) in BoardTestDriver.Plan(scenario)) BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.IsTrue(state.Complete,scenario+" completes"); Assert.AreEqual(100,state.HP,scenario+" keeps 100 HP");
                Assert.IsTrue(state.Milestones.All(m=>m),scenario+" reaches every milestone");
                Assert.IsTrue(state.EverLocked,scenario+": locked out"); Assert.IsFalse(state.Board.LockedOut,scenario+": the lock is off at the end");
                Assert.IsTrue(state.Board.DeadFrontOn && state.Board.Fitted('C'),scenario+": closed up");
                Assert.IsTrue(WiringBoard.Slots.All(s=>state.Board.SlotRating(s)==WiringBoard.ScheduleAmps && state.Board.BranchOn(s)),scenario+": both circuits on the schedule's breaker, ON");
            }
        }
        [Test] public void EveryPanelJobStartsLive()
        {
            foreach(var scenario in Jobs) {
                var board=BoardScenarios.Start(scenario);
                Assert.AreEqual(BoardLayout.PowerPanel,board.Layout); Assert.IsTrue(board.Energized,scenario+": the main is on");
                Assert.IsFalse(board.LockedOut);
            }
            var intro=BoardScenarios.Start(BoardScenario.PowerIntro);
            Assert.AreEqual(0,intro.SlotRating('A'),"The fan's slot is empty"); CollectionAssert.AreEqual(new[]{WiringBoard.Fan},intro.Analyze().DarkLoads);
            var solo=BoardScenarios.Start(BoardScenario.PowerSolo);
            Assert.AreEqual(40,solo.SlotRating('B')); Assert.IsTrue(solo.End(BoardPoint.BLine).Old,"The burnt line under the big breaker");
        }
        [Test] public void TheClampMustProveEachCircuitAfterTheLastChange()
        {
            var plan=BoardTestDriver.Plan(BoardScenario.PowerIntro);
            var state=new BoardMissionState(BoardScenario.PowerIntro);
            foreach(var (a,t,v) in plan.Take(plan.Count-1)) BoardMissionStateAccess.Apply(state,a,t,v);
            Assert.IsFalse(state.Complete,"Wired, tested and powered, but not yet measured");
            var (la,lt,lv)=plan.Last(); Assert.AreEqual(TrainingAction.BoardMeasure,la); Assert.AreEqual("AL:AL",lt); Assert.AreEqual("Amps",lv);
            BoardMissionStateAccess.Apply(state,la,lt,lv);
            Assert.IsTrue(state.Complete); Assert.AreEqual(WiringBoard.FanAmps,state.LastReading.Value,.05f);
        }
        [Test] public void ArchibaldWeakensOnlyOnEvidence()
        {
            Assert.AreEqual(1f,new BoardMissionState(BoardScenario.Archibald).BossHealth01);
            var plan=BoardTestDriver.Plan(BoardScenario.Archibald);
            var state=new BoardMissionState(BoardScenario.Archibald); float last=1;
            foreach(var (a,t,v) in plan) {
                BoardMissionStateAccess.Apply(state,a,t,v);
                Assert.LessOrEqual(state.BossHealth01,last+.0001f,"The guide's plan never makes him stronger");
                last=state.BossHealth01;
            }
            Assert.AreEqual(0f,state.BossHealth01); Assert.IsTrue(state.FoundOverload);
            var clamped=new BoardMissionState(BoardScenario.Archibald);
            BoardMissionStateAccess.Apply(clamped,TrainingAction.BoardMeasure,"BL:BL","Amps");
            Assert.IsTrue(clamped.FoundOverload); Assert.AreEqual(100,clamped.HP,"Clamping a live cable is safe");
        }
        [Test] public void ThePanelJobsAreScoredByHpAndAnArcFlashEndsArchibaldsFight()
        {
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.ArchibaldMissionId,contentVersion=BoardAssessment.ArchibaldVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            foreach(var (a,t,v) in BoardTestDriver.Plan(BoardScenario.Archibald)) run.Append(a,t,v);
            var clean=BoardAssessment.Evaluate(run,EndReason.Submitted);
            Assert.AreEqual(100,clean.score); Assert.AreEqual(AttemptOutcome.Passed,clean.outcome);
            Assert.AreEqual(BoardAssessment.PwrRubricVersion,clean.rubricVersion); Assert.AreEqual(BoardAssessment.PwrFixtureVersion,clean.fixtureVersion);
            Assert.AreEqual("Archibald the Arc defeated",clean.feedback.Single().headline);
            Assert.IsTrue(clean.items.All(i=>i.id.StartsWith("PWR-BOSS-01-")));
            Assert.IsTrue(clean.items.Any(i=>i.knowledgeTag=="PROTECT.INSTALL"));
            var lost=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.ArchibaldMissionId,contentVersion=BoardAssessment.ArchibaldVersion,startedUtc=DateTime.UtcNow.ToString("O")};
            lost.Append(TrainingAction.BoardWork,"Screwdriver:BL","");
            var result=BoardAssessment.Evaluate(lost,EndReason.SafetyStop);
            Assert.AreEqual(AttemptOutcome.Failed,result.outcome); StringAssert.Contains("live panel",result.failedGates.Single().reason);
            Assert.AreEqual("Archibald the Arc",BoardAssessment.BossName(BoardAssessment.ArchibaldMissionId)); Assert.IsTrue(BoardAssessment.HidesMistakes(BoardAssessment.ArchibaldMissionId));
            Assert.IsFalse(BoardAssessment.HidesMistakes(BoardAssessment.PwrSoloMissionId));
        }
    }

    public sealed class PowerLessonTests
    {
        static bool Apply(PanelLessonProgress lesson,TrainingAction a,string t,string v) =>
            (bool)typeof(PanelLessonProgress).GetMethod("Apply",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(lesson,new object[]{a,t,v});
        [Test] public void TheGuidesClampReadsCircuitThreeThenTheLearnerWiresTheFan()
        {
            var lesson=PanelLessonProgress.Practice();
            Assert.IsTrue(lesson.ReadyForClamp,"Circuit 3 is live: the clamp is shown first");
            Assert.IsFalse(Apply(lesson,TrainingAction.BoardBreaker,"breaker","off"),"The learner starts after the clamp");
            Assert.IsTrue(Apply(lesson,TrainingAction.BoardDemonstration,"",""));
            Assert.IsTrue(lesson.ClampShown); Assert.AreEqual(WiringBoard.OutletLoadAmps,lesson.Build.LastReading.Value,.05f);
            Assert.IsTrue(lesson.Build.Inspected("breaker-B"),"Then a look at that breaker's label");
            for(int i=0;i<80 && !lesson.Complete;i++)
                foreach(var (a,t,v) in BoardTestDriver.Actions(BoardCoach.Next(lesson.Build))) Apply(lesson,a,t,v);
            Assert.IsTrue(lesson.Complete); Assert.AreEqual(0,lesson.Build.Mistakes.Count);
            Assert.AreEqual(WiringBoard.ScheduleAmps,lesson.Build.Board.SlotRating('A'));
        }
        [Test] public void TheGuideSaysWhatToDoAtThePanel()
        {
            var state=new BoardMissionState(BoardScenario.PowerIntro);
            StringAssert.Contains("Main breaker OFF",BoardCoach.Say(BoardCoach.Next(state),state));
            StringAssert.Contains("dead-front",BoardCoach.Say(new BoardStep(BoardStepKind.RemoveOutlet,BoardPoint.AL),state));
            StringAssert.Contains("20 A breaker",BoardCoach.Say(new BoardStep(BoardStepKind.MountBreaker,BoardPoint.AL),state));
            StringAssert.Contains("circuit 5",BoardCoach.Say(new BoardStep(BoardStepKind.Clamp,BoardPoint.AL),state));
            var solo=new BoardMissionState(BoardScenario.PowerSolo);
            StringAssert.Contains("40 A breaker on 3.5 mm²",BoardCoach.Say(new BoardStep(BoardStepKind.RemoveBreaker,BoardPoint.BL),solo));
            var boss=new BoardMissionState(BoardScenario.Archibald);
            Assert.AreEqual(BoardStepKind.Clamp,BoardCoach.Next(boss).Kind,"With circuit 3 overloaded, the clamp finds it first");
            StringAssert.Contains("Two wires",BoardCoach.Say(new BoardStep(BoardStepKind.Loosen,BoardPoint.BL),boss));
        }
    }

    public sealed class PowerRouteTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"PowerRouteTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }

        static void PlayIntro(HubTrainingSession session,string missionId)
        {
            session.SelectMission(missionId); session.OrientationCompleted();
            // Each introduction alternates the guide's demonstrations with the learner's guided work.
            for(int part=0;part<6 && session.Stage!=TrainingStage.IntroductionComplete;part++) {
                if(session.Stage==TrainingStage.BoardDemonstration) session.BoardDemonstrationCompleted();
                else BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            }
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage,missionId+" finished");
        }
        static void Pass(HubTrainingSession session,string missionId)
        {
            session.SelectMission(missionId); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome,missionId+" passed");
        }
        /// <summary>A learner who has cleared Locations 1 to 4, played the way the scene records it.</summary>
        HubTrainingSession LocationFourCleared(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id);
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            Pass(session,BoardAssessment.MadameMissionId); Pass(session,BoardAssessment.RevengeMissionId);
            PlayIntro(session,BoardAssessment.ResIntroMissionId); Pass(session,BoardAssessment.ResSoloMissionId); Pass(session,BoardAssessment.RevvyMissionId);
            PlayIntro(session,BoardAssessment.SchIntroMissionId); Pass(session,BoardAssessment.SchSoloMissionId); Pass(session,BoardAssessment.FloaterMissionId);
            PlayIntro(session,BoardAssessment.FacIntroMissionId); Pass(session,BoardAssessment.FacSoloMissionId); Pass(session,BoardAssessment.OverloadMissionId);
            return session;
        }
        static void PlayIntroduction(IHubTrainingSession session)
        {
            Assert.AreEqual(TrainingStage.BoardDemonstration,session.Stage,"First the guide's clamp on circuit 3");
            Assert.IsFalse(session.BoardAct(TrainingAction.BoardBreaker,"breaker","off"),"Nothing is touched before the clamp is shown");
            session.BoardDemonstrationCompleted();
            Assert.IsTrue(session.PanelLesson.ClampShown); Assert.AreEqual(TrainingStage.BoardGuided,session.Stage);
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.BoardGuided);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage);
            Assert.AreEqual(0,session.BoardState.Mistakes.Count);
        }

        [Test] public void ThePowerPlantOpensAfterLordOverloadAndArchibaldEndsTheCampaign()
        {
            var fresh=new HubTrainingSession(db); fresh.EnableBoardCampaign(); fresh.SelectProfile(db.CreateLearner("PWR-LOCKED").id);
            Assert.Throws<InvalidOperationException>(()=>fresh.SelectMission(BoardAssessment.PwrIntroMissionId));
            var session=LocationFourCleared("PWR-ORDER");
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.PwrSoloMissionId));
            session.SelectMission(BoardAssessment.PwrIntroMissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.IsTrue(session.IsPowerIntro && session.IsBoardMission); Assert.IsFalse(session.IsFactoryMission);
            session.OrientationCompleted();
            PlayIntroduction(session);
            Assert.IsTrue(db.PanelLessonComplete(session.LearnerId)); Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.PwrIntroMissionId));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(BoardAssessment.ArchibaldMissionId));
            session.SelectMission(BoardAssessment.PwrSoloMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(session.IsScoredBoard);
            session.Begin(); BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.AreEqual(BoardAssessment.PwrSoloVersion,session.Result.contentVersion);
            Assert.IsFalse(session.CampaignComplete);
            session.SelectMission(BoardAssessment.ArchibaldMissionId); Assert.IsTrue(session.IsArchibald); session.Begin();
            BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome); Assert.AreEqual(100,session.Result.score);
            Assert.IsTrue(session.BoardMissionCleared(BoardAssessment.ArchibaldMissionId)); Assert.IsTrue(session.CampaignComplete);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            Assert.IsTrue(db.PanelLessonComplete(session.LearnerId),"The lesson replays from its recorded observations");
        }
        [Test] public void TheIntroductionCanBePlayedAgainUnrecorded()
        {
            var session=LocationFourCleared("PWR-AGAIN");
            session.SelectMission(BoardAssessment.PwrIntroMissionId); session.OrientationCompleted();
            Assert.IsFalse(session.ReplayPanel(),"Play again needs the lesson finished first");
            PlayIntroduction(session);
            int records=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.ReplayPanel()); Assert.IsTrue(session.ReplayingPanel);
            PlayIntroduction(session);
            Assert.IsFalse(session.ReplayingPanel);
            Assert.AreEqual(records,db.LearningHistory(session.LearnerId).Length,"Playing again records nothing");
        }
        [Test] public void InstructorImportReplaysThePowerPlantAndRejectsAForgedLesson()
        {
            var session=LocationFourCleared("PWR-IMPORT");
            session.SelectMission(BoardAssessment.PwrIntroMissionId); session.OrientationCompleted(); PlayIntroduction(session);
            Pass(session,BoardAssessment.PwrSoloMissionId);
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("pwr-test",TrainingJson.Hash("pwr-test"),"738291");
                var student=teacher.AddStudent("PWR-IMPORT-STUDENT",true);
                teacher.Import(transfer,student.id);
                Assert.IsTrue(teacher.StudentHistory(student.id).Any(a=>a.missionId==BoardAssessment.PwrSoloMissionId));
                var envelope=JsonUtility.FromJson<TransferEnvelope>(transfer);
                var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
                int index=Array.FindIndex(payload.learning,row=>row.Contains("\"kind\":\"pwr-lesson-action\"") && row.Contains("\"outcome\":\"correct\""));
                Assert.GreaterOrEqual(index,0);
                payload.learning[index]=payload.learning[index].Replace("\"outcome\":\"correct\"","\"outcome\":\"retry\"");
                payload.exportId=Guid.NewGuid().ToString("N");
                var forged=new TransferEnvelope {payload=JsonUtility.ToJson(payload)}; forged.checksum=TrainingJson.Hash(forged.payload);
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(JsonUtility.ToJson(forged)));
            }
            Assert.IsTrue(CloudRows.Lessons.Any(l=>l.missionId==BoardAssessment.PwrIntroMissionId && l.started=="pwr-lesson-started"));
        }
    }
}
