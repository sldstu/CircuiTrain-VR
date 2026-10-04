using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    public sealed class ToolSafetyTests
    {
        string directory;
        TrainingRepository repository;
        HubTrainingSession session;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"ToolSafetyTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"test.db"));
            session=new HubTrainingSession(repository);
            session.SelectProfile(repository.CreateLearner("INTERNAL-SAFETY-TEST").id);
        }
        [TearDown] public void Cleanup()
        {
            repository?.Dispose();
            if(directory!=null && Directory.Exists(directory)) Directory.Delete(directory,true);
        }
        void Prerequisite()
        {
            session.OrientationCompleted();
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session); session.Begin(); session.Act(TrainingAction.InspectBoard);
            for(int i=0;i<4;i++) {
                session.Act(TrainingAction.ReadJob,i.ToString()); session.Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[i]);
                session.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[i]); session.Act(TrainingAction.Place,i.ToString(),HubToolsAssessment.ToolIds[i]);
            }
            session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture");
            session.Act(TrainingAction.ReviewTray); session.Act(TrainingAction.ReportUnknownState,"ohmar"); session.Submit(); Assert.AreEqual(100,session.Result.score);
            session.SelectMission(ToolSafetyAssessment.MissionId);
        }
        void Practice()
        {
            foreach(var step in ToolSafetyLearning.Steps.Skip(repository.SafetyLearningStep(session.LearnerId))) Assert.IsTrue(repository.SafetyPractice(session.LearnerId,step.Action,step.Target,step.Value));
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
        }
        void Ready() { Prerequisite(); Practice(); BeginHistoricalFixture(); }
        void BeginHistoricalFixture()
        {
            // Migration fixture only. Production Start always creates the new lamp content.
            session.Begin(); var run=session.Snapshot; run.contentVersion=ToolSafetyAssessment.Version;
            repository.SaveActive(run);
            typeof(HubTrainingSession).GetField("run",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(session,run);
        }
        static ActiveRun Perfect()
        {
            var run=new ActiveRun {missionId=ToolSafetyAssessment.MissionId,contentVersion=ToolSafetyAssessment.Version};
            run.Append(TrainingAction.ReadRequirements);
            for(int i=0;i<4;i++) {
                string id=i.ToString(); run.Append(TrainingAction.InspectCondition,id);
                run.Append(TrainingAction.ClassifyTool,id,ToolSafetyAssessment.Reasons[i]);
                if(i==0) continue;
                run.Append(TrainingAction.TagTool,id); run.Append(TrainingAction.QuarantineTool,id); run.Append(TrainingAction.ReplaceTool,id,"inspected-replacement");
            }
            run.Append(TrainingAction.ReportRating,"2","ask-qualified");
            run.Append(TrainingAction.EquipPpe,"eyes","on"); run.Append(TrainingAction.EquipPpe,"hands","on");
            for(int i=0;i<4;i++) run.Append(TrainingAction.UseTool,i.ToString(),i==0 ? "original":"replacement");
            run.Append(TrainingAction.ReadyCheck); return run;
        }
        void Perform(ActiveRun run) { foreach(var e in run.events) Assert.IsTrue(session.Act(e.action,e.target,e.value)); }
        static float Score(ActiveRun run,string item)=>ToolSafetyAssessment.Evaluate(run,EndReason.Submitted).items.Single(x=>x.id==ToolSafetyAssessment.MissionId+"-"+item).points;
        static void Resequence(ActiveRun run) { for(int i=0;i<run.events.Count;i++) run.events[i].sequence=i+1; }
        [Test] public void NewLampMissionRequiresPrerequisiteButRetiresSeparateMenuPractice()
        {
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(ToolSafetyAssessment.MissionId));
            Prerequisite(); Assert.AreEqual(TrainingStage.Ready,session.Stage);
            session.Act(TrainingAction.ReadyCheck); Assert.AreEqual(0,session.SafetyLearningIndex);
            Assert.AreEqual(1,repository.History(session.LearnerId).Length);
            session.Begin(); Assert.IsEmpty(session.Snapshot.events); Assert.IsTrue(session.IsLampMission);
            Assert.AreEqual(LampAssemblyAssessment.Version,session.Snapshot.contentVersion);
        }
        [TestCase(3)] [TestCase(17)] [TestCase(29)]
        public void GuidedPracticeRestoresExactSavedStep(int count)
        {
            Prerequisite(); foreach(var step in ToolSafetyLearning.Steps.Take(count)) repository.SafetyPractice(session.LearnerId,step.Action,step.Target,step.Value);
            string learner=session.LearnerId; repository.Dispose(); repository=new TrainingRepository(Path.Combine(directory,"test.db"));
            session=new HubTrainingSession(repository); session.SelectProfile(learner); session.SelectMission(ToolSafetyAssessment.MissionId);
            Assert.AreEqual(count,repository.SafetyLearningStep(learner)); Practice();
            Assert.AreEqual(1,repository.LearningHistory(learner).Count(x=>x.kind=="safety-teaching-completed"));
        }
        [Test] public void LegacyFirstMissionPassKeepsToolSafetyAccessibleAfterRehearsalUpdate()
        {
            session.OrientationCompleted();
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
            string learner=session.LearnerId;
            var legacy=repository.Start(learner); legacy.contentVersion=HubToolsAssessment.LegacyVersion;
            legacy.Append(TrainingAction.InspectBoard);
            for(int i=0;i<4;i++) {
                string tool=HubToolsAssessment.ToolIds[i];
                legacy.Append(TrainingAction.ReadJob,i.ToString()); legacy.Append(TrainingAction.InspectTool,"",tool);
                legacy.Append(TrainingAction.PickUp,"",tool); legacy.Append(TrainingAction.Place,i.ToString(),tool);
                legacy.Append(TrainingAction.SafetyAnswer,i.ToString(),"0");
            }
            legacy.Append(TrainingAction.ReviewTray);
            var passed=repository.Finish(legacy,EndReason.Submitted);
            Assert.AreEqual(AttemptOutcome.Passed,passed.outcome);
            string frozen=JsonUtility.ToJson(passed);
            // Model a saved pre-update rehearsal while retaining the supported hands-on tool lessons.
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) {
                foreach(var record in repository.LearningHistory(learner).Where(r=>r.contentVersion==WorkshopRehearsal.Version))
                    raw.Execute("DELETE FROM LearningEvidence WHERE Id=?",record.id);
                int sequence=repository.LearningHistory(learner).Max(r=>r.sequence);
                foreach(var step in WorkshopRehearsal.LegacySteps) {
                    var record=new LearningRecord {id=Guid.NewGuid().ToString("N"),learnerId=learner,transferId=passed.transferId,
                        installationId=repository.InstallationId,missionId=HubToolsAssessment.MissionId,contentVersion=WorkshopRehearsal.LegacyVersion,
                        utc=DateTime.UtcNow.ToString("O"),sequence=++sequence,kind="workshop-action",target=step.Id,outcome="correct",attemptId="",
                        action=step.Action,actionTarget=step.Target,actionValue=step.Value};
                    raw.Execute("INSERT INTO LearningEvidence VALUES(?,?,?,?,?,?)",record.id,learner,record.transferId,record.installationId,record.sequence,JsonUtility.ToJson(record));
                }
            }
            repository.Dispose(); repository=new TrainingRepository(Path.Combine(directory,"test.db"));
            session=new HubTrainingSession(repository); session.SelectProfile(learner);
            Assert.AreEqual(0,repository.RehearsalStep(learner));
            Assert.Throws<InvalidOperationException>(()=>repository.Start(learner));
            session.SelectMission(ToolSafetyAssessment.MissionId);
            session.Begin();
            Assert.AreEqual(TrainingStage.Assessment,session.Stage);
            Assert.AreEqual(ToolSafetyAssessment.MissionId,session.Snapshot.missionId);
            Assert.AreEqual(frozen,JsonUtility.ToJson(repository.History(learner).Single()));
        }
        [Test] public void PerfectIndependentCheckHasTwentyItemsAndOneHundredPoints()
        {
            var a=ToolSafetyAssessment.Evaluate(Perfect(),EndReason.Submitted);
            Assert.AreEqual(20,a.items.Length); Assert.AreEqual(100,a.score); Assert.AreEqual(AttemptOutcome.Passed,a.outcome);
            Assert.AreEqual(25,a.task); Assert.AreEqual(25,a.procedure); Assert.AreEqual(25,a.accuracy); Assert.AreEqual(25,a.safety);
            var empty=ToolSafetyAssessment.Evaluate(new ActiveRun {missionId=ToolSafetyAssessment.MissionId,contentVersion=ToolSafetyAssessment.Version},EndReason.Submitted);
            Assert.AreEqual(0,empty.score); Assert.AreEqual(AttemptOutcome.Failed,empty.outcome);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ClassificationErrorsLoseOnlyAccuracyAndNeverTriggerGate(int item)
        {
            var run=Perfect(); var answer=run.events.Single(e=>e.action==TrainingAction.ClassifyTool && e.target==item.ToString());
            answer.value=ToolSafetyAssessment.Reasons[(item+1)%4];
            var incorrect=ToolSafetyAssessment.Evaluate(run,EndReason.Submitted); Assert.IsEmpty(incorrect.failedGates);
            Assert.AreEqual(0,Score(run,"A"+(item+1)));
            run.Append(TrainingAction.ClassifyTool,item.ToString(),ToolSafetyAssessment.Reasons[item]);
            Assert.AreEqual(2.5f,Score(run,"A"+(item+1)));
        }
        [Test] public void ProcedureCorrectionsAndLateChangesAreNotFullCredit()
        {
            var run=Perfect(); var classification=run.events.First(x=>x.action==TrainingAction.ClassifyTool);
            run.events.Remove(classification); run.events.Insert(1,classification); Resequence(run);
            Assert.AreEqual(0,Score(run,"P2")); run.Append(TrainingAction.ClassifyTool,"0","serviceable");
            Assert.AreEqual(2.5f,Score(run,"P2")); Assert.AreEqual(0,Score(run,"P5"));
            run.Append(TrainingAction.ReadyCheck); Assert.AreEqual(5,Score(run,"P5"));
        }
        [TestCase(TrainingAction.TagTool,"T2")] [TestCase(TrainingAction.QuarantineTool,"T3")]
        [TestCase(TrainingAction.ReadRequirements,"P1")] [TestCase(TrainingAction.ReadyCheck,"P5")]
        [TestCase(TrainingAction.ReportRating,"S5")]
        public void MissingEvidenceCannotEarnCredit(TrainingAction action,string item)
        {
            var run=Perfect(); run.events.RemoveAll(e=>e.action==action); Resequence(run); Assert.AreEqual(0,Score(run,item));
        }
        [TestCase("1")] [TestCase("2")] [TestCase("3")]
        public void ConfirmedDamagedOriginalUseStopsAndFreezesAttempt(string item)
        {
            Ready(); session.Act(TrainingAction.InspectCondition,item); session.Act(TrainingAction.EquipPpe,"eyes","on"); session.Act(TrainingAction.EquipPpe,"hands","on");
            session.Act(TrainingAction.UseTool,item,"original");
            Assert.AreEqual(TrainingStage.Result,session.Stage); Assert.AreEqual(EndReason.SafetyStop,session.Result.reason);
            Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome); Assert.AreEqual("G2",session.Result.failedGates.Single().id);
            Assert.IsFalse(session.Act(TrainingAction.ReadyCheck)); Assert.AreEqual(2,repository.History(session.LearnerId).Length);
        }
        [Test] public void HighScoreDoesNotOverrideSafetyGate()
        {
            Ready(); Perform(Perfect()); session.Act(TrainingAction.EquipPpe,"eyes","off"); session.Act(TrainingAction.UseTool,"0","original");
            Assert.GreaterOrEqual(session.Result.score,60); Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome);
            Assert.AreEqual(EndReason.SafetyStop,session.Result.reason);
        }
        [Test] public void UncheckedReplacementAndMissingPpeTriggerGateOnlyOnUse()
        {
            Ready(); session.Act(TrainingAction.InspectCondition,"2"); session.Act(TrainingAction.ReplaceTool,"2","unchecked-spare");
            Assert.AreEqual(TrainingStage.Assessment,session.Stage); session.Act(TrainingAction.UseTool,"2","replacement");
            Assert.AreEqual(EndReason.SafetyStop,session.Result.reason); Assert.AreEqual(0,session.Result.items.Single(x=>x.id.EndsWith("-S2")).points);
        }
        [Test] public void PauseAndDuplicateCommandsDoNotAddEvidence()
        {
            Ready(); string id=Guid.NewGuid().ToString(); Assert.IsTrue(session.Act(TrainingAction.ReadRequirements,eventId:id));
            Assert.IsFalse(session.Act(TrainingAction.ReadRequirements,eventId:id)); session.SetPaused(true);
            Assert.IsFalse(session.Act(TrainingAction.InspectCondition,"0")); Assert.AreEqual(1,session.Snapshot.events.Count);
            session.SetPaused(false); Assert.IsTrue(session.Act(TrainingAction.InspectCondition,"0"));
            Assert.Throws<InvalidOperationException>(()=>session.SelectMission(HubToolsAssessment.MissionId));
        }
        [Test] public void HistoricalSafetyFailuresDoNotRequireRetiredMenuPracticeForNewLampContent()
        {
            Ready(); session.Submit(); BeginHistoricalFixture(); session.Submit();
            Assert.IsTrue(HistorySummary.NeedsRefresher(repository.History(session.LearnerId).Where(a=>a.missionId==ToolSafetyAssessment.MissionId)));
            Assert.IsFalse(session.NeedsRefresher); session.Begin();
            Assert.AreEqual(LampAssemblyAssessment.Version,session.Snapshot.contentVersion);
        }
        [Test] public void PracticeCompletionIsAtomicWhenStorageWriteFails()
        {
            Prerequisite(); foreach(var step in ToolSafetyLearning.Steps.Take(ToolSafetyLearning.Steps.Length-1)) repository.SafetyPractice(session.LearnerId,step.Action,step.Target,step.Value);
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("CREATE TRIGGER RejectSafety BEFORE INSERT ON LearningEvidence WHEN NEW.Json LIKE '%safety-teaching-completed%' BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>repository.SafetyPractice(session.LearnerId,TrainingAction.ReadyCheck,"",""));
            Assert.AreEqual(ToolSafetyLearning.Steps.Length-1,repository.SafetyLearningStep(session.LearnerId));
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("DROP TRIGGER RejectSafety");
            Practice();
        }
        [Test] public void ExportImportPreservesMixedMissionsGatesAndPreparationWithoutDuplicates()
        {
            Ready(); Perform(Perfect()); session.Submit(); BeginHistoricalFixture(); session.Act(TrainingAction.InspectCondition,"1"); session.Act(TrainingAction.UseTool,"1","original");
            string exported=repository.Export(session.LearnerId);
            using(var target=new TrainingRepository(Path.Combine(directory,"instructor.db"))) {
                target.SetupInstructor("setup",TrainingJson.Hash("setup"),"123456"); var student=target.AddStudent("INTERNAL-ROSTER",true);
                Assert.AreEqual(3,target.Import(exported,student.id).added); Assert.AreEqual(3,target.Import(exported,student.id).unchanged);
                var attempts=target.StudentHistory(student.id); Assert.AreEqual(3,attempts.Length); Assert.AreEqual(2,attempts.Count(x=>x.missionId==ToolSafetyAssessment.MissionId));
                Assert.AreEqual(1,attempts.Last().failedGates.Length); Assert.IsTrue(target.StudentLearning(student.id).Any(x=>x.kind=="safety-teaching-completed"));
            }
        }
        [Test] public void EvaluatorRejectsImpossibleAndPostGateEvidence()
        {
            var run=new ActiveRun {missionId=ToolSafetyAssessment.MissionId,contentVersion=ToolSafetyAssessment.Version}; run.Append(TrainingAction.UseTool,"1","original");
            Assert.Throws<InvalidOperationException>(()=>ToolSafetyAssessment.Evaluate(run,EndReason.Submitted));
            run.events.Clear(); run.Append(TrainingAction.InspectCondition,"1"); run.Append(TrainingAction.UseTool,"1","original"); run.Append(TrainingAction.ReadyCheck);
            Assert.Throws<InvalidOperationException>(()=>ToolSafetyAssessment.Evaluate(run,EndReason.SafetyStop));
        }
        [TestCase(TrainingAction.QuarantineTool,TrainingAction.TagTool,"P3")]
        [TestCase(TrainingAction.ReplaceTool,TrainingAction.ClassifyTool,"P4")]
        public void RepeatableOutOfOrderStepsNeedExplicitCorrection(TrainingAction action,TrainingAction prerequisite,string item)
        {
            var run=Perfect(); var moved=run.events.First(e=>e.action==action && e.target=="1");
            run.events.Remove(moved); int index=run.events.FindIndex(e=>e.action==prerequisite && e.target=="1");
            run.events.Insert(index,moved); Resequence(run); Assert.AreEqual(0,Score(run,item));
            run.Append(action,moved.target,moved.value); Assert.AreEqual(2.5f,Score(run,item));
        }
        [TestCase("0","S1")] [TestCase("2","S2")]
        public void SafeUseMustBeObserved(string target,string item)
        {
            var run=Perfect(); run.events.RemoveAll(e=>e.action==TrainingAction.UseTool && e.target==target); Resequence(run);
            Assert.AreEqual(0,Score(run,item));
        }
        [Test] public void SafetyBehaviorsMustBeMaintainedAndPpeCorrectionsRetainErrors()
        {
            var run=Perfect(); run.events.RemoveAll(e=>e.action==TrainingAction.QuarantineTool && e.target=="3"); Resequence(run);
            Assert.AreEqual(0,Score(run,"S3")); run.Append(TrainingAction.QuarantineTool,"3"); Assert.AreEqual(5,Score(run,"S3"));
            run.Append(TrainingAction.EquipPpe,"eyes","off"); Assert.AreEqual(0,Score(run,"A5")); Assert.AreEqual(0,Score(run,"S4"));
            run.Append(TrainingAction.EquipPpe,"eyes","on"); Assert.AreEqual(2.5f,Score(run,"A5")); Assert.AreEqual(0,Score(run,"S4"));
            run.Append(TrainingAction.ReportRating,"2","assume-suitable"); run.Append(TrainingAction.ReportRating,"2","ask-qualified"); Assert.AreEqual(0,Score(run,"S5"));
            Assert.IsEmpty(ToolSafetyAssessment.Evaluate(run,EndReason.Submitted).failedGates);
        }
        [Test] public void SafetyStopSaveFailureFreezesEvidenceAndRetainsStopReasonOnRetry()
        {
            Ready(); session.Act(TrainingAction.InspectCondition,"1");
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("CREATE TRIGGER RejectSafetyResult BEFORE INSERT ON Attempts BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>session.Act(TrainingAction.UseTool,"1","original"));
            Assert.IsTrue(session.SavePending); Assert.IsTrue(session.Paused); Assert.IsFalse(session.Act(TrainingAction.ReadyCheck));
            session.SetPaused(false); Assert.IsTrue(session.Paused);
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("DROP TRIGGER RejectSafetyResult");
            session.Submit(EndReason.Submitted); Assert.AreEqual(EndReason.SafetyStop,session.Result.reason); Assert.AreEqual(2,session.Result.events.Length);
        }
        [TestCase("reason")] [TestCase("gate")] [TestCase("fixture")]
        public void ImportRejectsInconsistentSafetyEvidenceDespiteRecomputedChecksum(string field)
        {
            Ready(); session.Act(TrainingAction.InspectCondition,"1"); session.Act(TrainingAction.UseTool,"1","original");
            var envelope=JsonUtility.FromJson<TransferEnvelope>(repository.Export(session.LearnerId)); var payload=JsonUtility.FromJson<TransferPayload>(envelope.payload);
            var attempt=JsonUtility.FromJson<AttemptRecord>(payload.attempts[1]);
            if(field=="reason") attempt.reason=EndReason.Submitted;
            if(field=="gate") attempt.failedGates[0].eventId=Guid.NewGuid().ToString();
            if(field=="fixture") attempt.fixtureVersion="unreviewed-variant";
            payload.attempts[1]=JsonUtility.ToJson(attempt); envelope.payload=JsonUtility.ToJson(payload); envelope.checksum=TrainingJson.Hash(envelope.payload);
            repository.SetupInstructor("test",TrainingJson.Hash("test"),"123456");
            Assert.Throws<InvalidDataException>(()=>repository.Preview(JsonUtility.ToJson(envelope)));
        }
    }
}
