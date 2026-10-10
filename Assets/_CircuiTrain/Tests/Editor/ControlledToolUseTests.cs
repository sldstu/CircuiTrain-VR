using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    internal static class ControlledToolTestDriver
    {
        public static void Complete(ToolUsePractice state) => Complete(()=>state,state.Apply);
        public static void Complete(Func<ToolUsePractice> read,Func<ToolPracticeAction,float,bool> input)
        {
            Assert.IsTrue(input(ToolPracticeAction.BeginControl,0));
            int tool=read().Tool;
            if(tool==0) {
                while(!read().Completed) {
                    ToolPracticeTestDriver.Aim(read,input,read().TargetX,0);
                    Assert.IsTrue(input(ToolPracticeAction.LockTarget,0));
                    Turn(input);
                }
            } else if(tool==1) {
                Assert.IsTrue(input(ToolPracticeAction.ChooseBlackClip,0));
                ToolPracticeTestDriver.Aim(read,input,0,0); Assert.IsTrue(input(ToolPracticeAction.AttachClip,0));
                Assert.IsTrue(input(ToolPracticeAction.ChooseRedClip,0));
                ToolPracticeTestDriver.Aim(read,input,.65f,0); Assert.IsTrue(input(ToolPracticeAction.AttachClip,0));
                Assert.IsTrue(input(ToolPracticeAction.ChooseMeter,0)); Assert.IsTrue(input(ToolPracticeAction.ActivateMeter,0));
            } else {
                ToolPracticeTestDriver.Aim(read,input,0,0); Assert.IsTrue(input(ToolPracticeAction.GripHold,0));
                ToolPracticeTestDriver.Aim(read,input,tool==2 ? .65f:0,tool==3 ? .4f:0);
                Assert.IsTrue(input(ToolPracticeAction.LockTarget,0)); Assert.IsTrue(input(ToolPracticeAction.GripRelease,0));
            }
            Assert.IsTrue(read().Completed);
        }
        public static void Turn(Func<ToolPracticeAction,float,bool> input)
        {
            Assert.IsTrue(input(ToolPracticeAction.RotateLeft,0));
            for(int i=0;i<2;i++) foreach(var direction in new[]{ToolPracticeAction.RotateUp,ToolPracticeAction.RotateRight,ToolPracticeAction.RotateDown,ToolPracticeAction.RotateLeft})
                Assert.IsTrue(input(direction,0));
        }
        public static void CompleteLamp(IHubTrainingSession session)
        {
            while(!session.LampState.ReadyToPower) {
                Assert.IsTrue(session.LampSelectTool(session.LampState.Tool));
                int step=session.LampState.Step;
                // The session replaces a completed operation immediately; retain that completion for the helper.
                ToolUsePractice completed=null;
                ToolUsePractice Read() => completed ?? session.LampState.Practice;
                bool Input(ToolPracticeAction action,float amount) {
                    var before=session.LampState.Practice;
                    bool accepted=session.LampInput(action,amount);
                    if(session.LampState.Step!=step) { before.Apply(action,amount); completed=before; }
                    return accepted;
                }
                Complete(Read,Input);
            }
            Assert.IsTrue(session.LampPower(true));
        }
    }

    public sealed class ControlledToolUseTests
    {
        static ToolUsePractice Begin(int tool,bool pair=false)
        {
            var p=new ToolUsePractice(tool,pair); Assert.IsTrue(p.Select(tool)); Assert.IsTrue(p.Apply(ToolPracticeAction.BeginControl)); return p;
        }
        [Test] public void ScrewdriverRequiresLockAndOrderedClockwiseInputForEachScrew()
        {
            var p=Begin(0,true);
            Assert.IsFalse(p.Apply(ToolPracticeAction.RotateLeft)); Assert.IsFalse(p.Apply(ToolPracticeAction.LockTarget));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); Assert.IsTrue(p.Apply(ToolPracticeAction.LockTarget));
            Assert.IsFalse(p.Apply(ToolPracticeAction.AimX,.1f)); Assert.IsTrue(p.Apply(ToolPracticeAction.RotateLeft));
            Assert.IsFalse(p.Apply(ToolPracticeAction.RotateLeft)); Assert.IsFalse(p.Apply(ToolPracticeAction.RotateDown));
            Assert.AreEqual(0,p.Progress); Assert.AreEqual(0,p.ClockwiseSteps);
            foreach(var action in new[]{ToolPracticeAction.RotateUp,ToolPracticeAction.RotateRight,ToolPracticeAction.RotateDown,ToolPracticeAction.RotateLeft,ToolPracticeAction.RotateUp,ToolPracticeAction.RotateRight,ToolPracticeAction.RotateDown}) Assert.IsTrue(p.Apply(action));
            Assert.AreEqual(.875f,p.Progress); Assert.IsFalse(p.Completed);
            Assert.IsTrue(p.Apply(ToolPracticeAction.RotateLeft)); Assert.AreEqual(1,p.Phase);
            Assert.IsTrue(p.Selected); Assert.IsFalse(p.Locked); Assert.IsFalse(p.Completed);
            Assert.IsFalse(p.Apply(ToolPracticeAction.LockTarget));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,.65f,0); Assert.IsTrue(p.Apply(ToolPracticeAction.LockTarget));
            ControlledToolTestDriver.Turn(p.Apply); Assert.IsTrue(p.Completed); Assert.AreEqual(8,p.ClockwiseSteps);
        }
        [Test] public void ResumedAssistedPlaybackSwitchesToManualWithoutCompletingWork()
        {
            var p=new ToolUsePractice(0,true); p.Select(0);
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); Assert.IsTrue(p.Apply(ToolPracticeAction.Use));
            p.Apply(ToolPracticeAction.AdvanceUse,.1f);
            Assert.IsTrue(p.Apply(ToolPracticeAction.BeginControl));
            Assert.IsTrue(p.Selected); Assert.IsTrue(p.Controlled); Assert.IsFalse(p.Using); Assert.IsFalse(p.Engaged);
            Assert.AreEqual(0,p.Progress); Assert.IsFalse(p.Completed); Assert.IsFalse(p.Apply(ToolPracticeAction.AdvanceUse,.1f));
            ControlledToolTestDriver.Complete(p); Assert.IsTrue(p.Completed);
        }
        [Test] public void ResumedLegacyGripMustBePerformedAgainWithSeparateLockAndRelease()
        {
            var p=new ToolUsePractice(2); p.Select(2);
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.Engage);
            for(int i=0;i<10;i++) p.Apply(ToolPracticeAction.Operate,.1f);
            Assert.IsTrue(p.Apply(ToolPracticeAction.BeginControl));
            Assert.IsTrue(p.Selected); Assert.IsTrue(p.Controlled); Assert.AreEqual(0,p.Grip);
            Assert.IsFalse(p.Completed); Assert.IsFalse(p.Apply(ToolPracticeAction.GripRelease));
            ControlledToolTestDriver.Complete(p); Assert.IsTrue(p.Completed);
        }
        [Test] public void CancellingReusableDriverKeepsOnlyTheAlreadyTightenedScrew()
        {
            var p=Begin(0,true); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.LockTarget);
            ControlledToolTestDriver.Turn(p.Apply); ToolPracticeTestDriver.Aim(()=>p,p.Apply,.65f,0); p.Apply(ToolPracticeAction.LockTarget);
            p.Apply(ToolPracticeAction.RotateLeft); p.Apply(ToolPracticeAction.RotateUp);
            Assert.IsTrue(p.Apply(ToolPracticeAction.CancelSelection)); Assert.AreEqual(1,p.Phase); Assert.AreEqual(0,p.Progress);
            Assert.IsFalse(p.Selected); Assert.IsFalse(p.Locked); Assert.IsFalse(p.Completed);
            Assert.IsTrue(p.Select(0)); ControlledToolTestDriver.Complete(p); Assert.IsTrue(p.Completed);
        }
        [TestCase(2)] [TestCase(3)] public void GripAndDestinationLockAreSeparateAndEarlyReleaseCannotComplete(int tool)
        {
            var p=Begin(tool); Assert.IsFalse(p.Apply(ToolPracticeAction.GripHold));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); Assert.IsTrue(p.Apply(ToolPracticeAction.GripHold));
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,tool==2 ? .65f:0,tool==3 ? .4f:0);
            Assert.AreEqual(1,p.Progress); Assert.IsFalse(p.Completed);
            Assert.IsTrue(p.Apply(ToolPracticeAction.GripRelease)); Assert.IsFalse(p.Completed); Assert.AreEqual(0,p.Progress);
            Assert.AreEqual(0,p.X); Assert.AreEqual(0,p.Y);
            p.Apply(ToolPracticeAction.GripHold); ToolPracticeTestDriver.Aim(()=>p,p.Apply,tool==2 ? .65f:0,tool==3 ? .4f:0);
            Assert.IsTrue(p.Apply(ToolPracticeAction.LockTarget)); Assert.IsTrue(p.PlacedLocked); Assert.IsFalse(p.Completed); Assert.AreEqual(1,p.Grip);
            Assert.IsFalse(p.Apply(ToolPracticeAction.AimY,.1f)); Assert.IsTrue(p.Apply(ToolPracticeAction.GripRelease)); Assert.IsTrue(p.Completed);
        }
        [TestCase(2)] [TestCase(3)] public void InterruptedLockedGripNeverCreditsARelease(int tool)
        {
            var p=Begin(tool); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.GripHold);
            ToolPracticeTestDriver.Aim(()=>p,p.Apply,tool==2 ? .65f:0,tool==3 ? .4f:0); p.Apply(ToolPracticeAction.LockTarget);
            p.Cancel(); Assert.IsFalse(p.Completed); Assert.IsFalse(p.PlacedLocked); Assert.IsFalse(p.Selected); Assert.AreEqual(0,p.Grip);
            Assert.IsFalse(p.Apply(ToolPracticeAction.GripRelease));
        }
        [Test] public void MeterRequiresEachCorrectClipAndASeparateActivation()
        {
            var p=Begin(1); Assert.IsFalse(p.Apply(ToolPracticeAction.ActivateMeter)); Assert.IsFalse(p.Apply(ToolPracticeAction.AttachClip));
            p.Apply(ToolPracticeAction.ChooseRedClip); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); Assert.IsFalse(p.Apply(ToolPracticeAction.AttachClip));
            p.Apply(ToolPracticeAction.ChooseBlackClip); Assert.IsTrue(p.Apply(ToolPracticeAction.AttachClip));
            Assert.IsTrue(p.BlackAttached); Assert.IsFalse(p.RedAttached); Assert.IsFalse(p.Completed); Assert.IsFalse(p.CanActivateMeter);
            p.Apply(ToolPracticeAction.ChooseRedClip); ToolPracticeTestDriver.Aim(()=>p,p.Apply,.65f,0); Assert.IsTrue(p.Apply(ToolPracticeAction.AttachClip));
            Assert.IsTrue(p.BlackAttached); Assert.IsTrue(p.RedAttached); Assert.IsFalse(p.Completed);
            Assert.IsFalse(p.Apply(ToolPracticeAction.ActivateMeter)); p.Apply(ToolPracticeAction.ChooseMeter);
            Assert.IsTrue(p.Apply(ToolPracticeAction.ActivateMeter)); Assert.IsTrue(p.Completed);
        }
        [Test] public void MeterExitDetachesBothClipsAndAllowsACompleteRetry()
        {
            var p=Begin(1); p.Apply(ToolPracticeAction.ChooseBlackClip); ToolPracticeTestDriver.Aim(()=>p,p.Apply,0,0); p.Apply(ToolPracticeAction.AttachClip);
            p.Apply(ToolPracticeAction.ChooseRedClip); ToolPracticeTestDriver.Aim(()=>p,p.Apply,.65f,0); p.Apply(ToolPracticeAction.AttachClip);
            Assert.IsTrue(p.Apply(ToolPracticeAction.CancelSelection)); Assert.IsFalse(p.BlackAttached); Assert.IsFalse(p.RedAttached);
            Assert.IsFalse(p.Selected); Assert.IsFalse(p.CanActivateMeter); p.Select(1); ControlledToolTestDriver.Complete(p);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] public void ControlledToolsRejectLegacyAutomaticAndManipulationCommands(int tool)
        {
            var p=Begin(tool);
            foreach(var action in new[]{ToolPracticeAction.Use,ToolPracticeAction.AdvanceUse,ToolPracticeAction.Engage,ToolPracticeAction.Operate,ToolPracticeAction.Pull,ToolPracticeAction.Release,ToolPracticeAction.CancelUse})
                Assert.IsFalse(p.Apply(action,action==ToolPracticeAction.AdvanceUse || action==ToolPracticeAction.Operate || action==ToolPracticeAction.Pull ? .1f:0));
            Assert.IsFalse(p.Completed);
        }
    }

    public sealed partial class TrainingTests
    {
        HubTrainingSession PreparedManualSession(string name)
        {
            var profile=db.CreateLearner(name); var session=new HubTrainingSession(db);
            session.SelectProfile(profile.id); session.OrientationCompleted();
            for(int tool=0;tool<4;tool++) {
                session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(tool);
                ControlledToolTestDriver.Complete(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n));
                Assert.IsTrue(session.NextTool());
            }
            return session;
        }
        [Test] public void ToolReviewRequiresEachManualOperationWithoutChangingDurableTeachingOrScores()
        {
            var session=PreparedManualSession("REVIEW-TOOLS");
            var before=db.LearningHistory(session.LearnerId).Select(JsonUtility.ToJson).ToArray();
            Assert.IsTrue(session.ReviewTools()); Assert.IsTrue(session.ReviewingTools);
            Assert.Throws<InvalidOperationException>(()=>session.Begin());
            for(int tool=0;tool<4;tool++) {
                Assert.AreEqual(tool,session.Lesson); Assert.AreEqual(TrainingStage.Teaching,session.Stage);
                session.BeginDemonstration(); session.DemonstrationCompleted();
                Assert.IsFalse(session.NextTool()); Assert.IsFalse(session.ToolPractice.Completed);
                session.PracticeChoice(tool);
                ControlledToolTestDriver.Complete(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n));
                Assert.IsTrue(session.NextTool());
            }
            Assert.IsFalse(session.ReviewingTools); Assert.AreEqual(TrainingStage.Ready,session.Stage);
            CollectionAssert.AreEqual(before,db.LearningHistory(session.LearnerId).Select(JsonUtility.ToJson).ToArray());
            Assert.IsTrue(db.CurrentToolTeaching(session.LearnerId).Complete); Assert.IsEmpty(db.History(session.LearnerId));
        }
        [Test] public void LeavingOrRestartingAReviewKeepsTheOriginalPreparedProgress()
        {
            var session=PreparedManualSession("REVIEW-CANCEL"); Assert.IsTrue(session.ReviewTools());
            session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(0);
            session.PracticeInput(ToolPracticeAction.BeginControl);
            ToolPracticeTestDriver.Aim(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n),0,0);
            session.PracticeInput(ToolPracticeAction.LockTarget); session.EndToolReview();
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.AreEqual(4,session.Lesson);
            Assert.IsTrue(session.ReviewTools());
            var restarted=new HubTrainingSession(db); restarted.SelectProfile(session.LearnerId);
            Assert.IsFalse(restarted.ReviewingTools); Assert.AreEqual(TrainingStage.Ready,restarted.Stage);
            session.EndToolReview(); session.Begin(); Assert.IsFalse(session.ReviewTools());
            Assert.AreEqual(TrainingStage.Assessment,session.Stage);
        }
        [Test] public void OptionalToolReviewCannotClearAnAssessmentRetryRequirementOrChangeItsResult()
        {
            var session=PreparedManualSession("REVIEW-RETRY");
            session.Begin(); session.Submit(); session.Begin(); session.Submit();
            Assert.IsTrue(session.NeedsRefresher); string saved=JsonUtility.ToJson(session.Result);
            Assert.IsTrue(session.ReviewTools()); session.EndToolReview();
            Assert.AreEqual(TrainingStage.Result,session.Stage); Assert.IsTrue(session.NeedsRefresher);
            Assert.AreEqual(saved,JsonUtility.ToJson(session.Result));
            Assert.AreEqual(2,db.History(session.LearnerId).Length);
        }
        [Test] public void ManualTeachingSurvivesRestartAndSkipsDuplicateRehearsalWithoutClaimingSimpleUse()
        {
            var profile=db.CreateLearner("CONTROLLED-TEACHING"); var session=new HubTrainingSession(db); session.SelectProfile(profile.id); session.OrientationCompleted();
            for(int tool=0;tool<4;tool++) {
                session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(tool);
                ControlledToolTestDriver.Complete(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n)); Assert.IsTrue(session.NextTool());
            }
            Assert.AreEqual(TrainingStage.Ready,session.Stage); var progress=db.CurrentToolTeaching(profile.id);
            Assert.IsTrue(progress.ManualUse); Assert.IsFalse(progress.SimpleUse); Assert.IsTrue(progress.PreparedToolUse);
            Assert.IsEmpty(db.History(profile.id)); Assert.AreEqual(0,db.RehearsalStep(profile.id));
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3")); session=new HubTrainingSession(db); session.SelectProfile(profile.id);
            Assert.AreEqual(TrainingStage.Ready,session.Stage); Assert.IsTrue(db.CurrentToolTeaching(profile.id).ManualUse);
            session.Begin(); Assert.AreEqual(TrainingStage.Assessment,session.Stage);
        }
        [Test] public void PartialManualGripAndClipsReplayWithoutAliasing()
        {
            var profile=db.CreateLearner("CONTROLLED-PARTIAL"); var session=new HubTrainingSession(db); session.SelectProfile(profile.id); session.OrientationCompleted();
            session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(0); session.PracticeInput(ToolPracticeAction.BeginControl);
            ToolPracticeTestDriver.Aim(()=>session.ToolPractice,(a,n)=>session.PracticeInput(a,n),0,0); session.PracticeInput(ToolPracticeAction.LockTarget);
            session.PracticeInput(ToolPracticeAction.RotateLeft); session.PracticeInput(ToolPracticeAction.RotateUp);
            session.ToolPractice.Cancel(); Assert.IsTrue(session.ToolPractice.Locked);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3")); session=new HubTrainingSession(db); session.SelectProfile(profile.id);
            Assert.IsTrue(session.ToolPractice.Controlled); Assert.IsTrue(session.ToolPractice.Locked); Assert.AreEqual(.125f,session.ToolPractice.Progress);
            Assert.IsTrue(session.PracticeInput(ToolPracticeAction.RotateRight)); Assert.AreEqual(.25f,session.ToolPractice.Progress);
        }
        [TestCase(ToolUsePractice.LegacyVersion)] [TestCase(ToolUsePractice.SimpleVersion)] public void HistoricalTeachingVersionsCannotBeRelabelledAsManualControl(string oldVersion)
        {
            var profile=db.CreateLearner("CONTROLLED-VERSION"); db.CompleteOrientation(profile.id); db.LogHandsOnDemonstration(profile.id);
            db.SelectPracticeTool(profile.id,0); db.PracticeToolInput(profile.id,ToolPracticeAction.BeginControl);
            string forged=RewriteTransfer(db.Export(profile.id),payload=> {
                payload.learning=payload.learning.Select(row=> {
                    var record=JsonUtility.FromJson<LearningRecord>(row); if(record.kind.StartsWith("hands-on-",StringComparison.Ordinal)) record.contentVersion=oldVersion;
                    return JsonUtility.ToJson(record);
                }).ToArray();
            });
            using(var teacher=Teacher()) Assert.Throws<InvalidDataException>(()=>teacher.Preview(forged));
        }
        [Test] public void ControlledLampFinishesSevenManualOperationsAndTransfersItsOwnRubric()
        {
            var session=LampSession(); session.Begin(); ControlledToolTestDriver.CompleteLamp(session);
            Assert.AreEqual(100,session.Result.score); Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual(LampAssemblyAssessment.ControlledRubricVersion,session.Result.rubricVersion);
            Assert.AreEqual("Attach both meter clips and activate the meter",session.Result.items.Single(i=>i.id.EndsWith("-A4")).description);
            Assert.AreEqual(7,session.Result.events.Count(e=>e.action==TrainingAction.LampInput && e.target==ToolPracticeAction.BeginControl.ToString()));
            string exact=JsonUtility.ToJson(session.Result);
            using(var teacher=Teacher()) {
                var student=teacher.AddStudent("CONTROLLED-LAMP-TRANSFER",true); teacher.Import(db.Export(learner.id),student.id);
                Assert.AreEqual(exact,JsonUtility.ToJson(teacher.StudentHistory(student.id).Single(r=>r.missionId==LampAssemblyAssessment.MissionId)));
                string forged=RewriteTransfer(db.Export(learner.id),payload=> {
                    var record=JsonUtility.FromJson<AttemptRecord>(payload.attempts[1]); record.rubricVersion=LampAssemblyAssessment.SimpleRubricVersion; payload.attempts[1]=JsonUtility.ToJson(record);
                });
                Assert.Throws<InvalidDataException>(()=>teacher.Preview(forged));
            }
        }
        [Test] public void ControlledLampPauseDetachesSelectedMeterClipsWithoutProgress()
        {
            var session=LampSession(); session.Begin();
            while(session.LampState.Step<6) {
                int before=session.LampState.Step; session.LampSelectTool(session.LampState.Tool);
                // Complete all earlier steps through the same helper used by the full circuit.
                ToolUsePractice finished=null;
                bool Input(ToolPracticeAction action,float n) { var p=session.LampState.Practice; bool accepted=session.LampInput(action,n); if(session.LampState.Step!=before) { p.Apply(action,n); finished=p; } return accepted; }
                ControlledToolTestDriver.Complete(()=>finished ?? session.LampState.Practice,Input);
            }
            session.LampSelectTool(1); session.LampInput(ToolPracticeAction.BeginControl); session.LampInput(ToolPracticeAction.ChooseBlackClip);
            ToolPracticeTestDriver.Aim(()=>session.LampState.Practice,(a,n)=>session.LampInput(a,n),0,0); session.LampInput(ToolPracticeAction.AttachClip);
            Assert.IsTrue(session.LampState.Practice.BlackAttached); Assert.IsFalse(session.LampState.Practice.Engaged);
            session.SetPaused(true); Assert.IsFalse(session.LampState.Practice.Selected); Assert.IsFalse(session.LampState.Practice.BlackAttached); Assert.AreEqual(6,session.LampState.Step);
            session.SetPaused(false); Assert.IsFalse(session.LampInput(ToolPracticeAction.ActivateMeter)); Assert.IsFalse(session.LampState.ReadyToPower);
        }
        [Test] public void HistoricalSimpleTeachingVersionStillReplaysItsExactAssistedMeaning()
        {
            var p=db.CreateLearner("OLD-SIMPLE-CONTROL"); db.CompleteOrientation(p.id);
            for(int tool=0;tool<4;tool++) {
                db.LogHandsOnDemonstration(p.id); db.SelectPracticeTool(p.id,tool);
                do {
                    ToolPracticeTestDriver.Aim(()=>db.CurrentToolTeaching(p.id).Practice,(a,n)=>db.PracticeToolInput(p.id,a,n),db.CurrentToolTeaching(p.id).Practice.UseTargetX,0);
                    db.PracticeToolInput(p.id,ToolPracticeAction.Use); while(db.CurrentToolTeaching(p.id).Practice.Using) db.PracticeToolInput(p.id,ToolPracticeAction.AdvanceUse,.1f);
                } while(!db.CurrentToolTeaching(p.id).Practice.Completed);
                Assert.IsTrue(db.AdvanceToolLesson(p.id));
            }
            string path=db.DatabasePath; db.Dispose();
            using(var old=new SQLite.SQLiteConnection(path)) old.Execute("UPDATE LearningEvidence SET Json=replace(Json, ?, ?) WHERE Json LIKE '%hands-on-%'",ToolUsePractice.Version,ToolUsePractice.SimpleVersion);
            db=new TrainingRepository(path); var progress=db.CurrentToolTeaching(p.id);
            Assert.IsTrue(progress.Complete); Assert.IsTrue(progress.SimpleUse); Assert.IsFalse(progress.ManualUse);
        }
    }
}
