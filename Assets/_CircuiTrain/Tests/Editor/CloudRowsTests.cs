using System;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>The game's records, as the rows the teacher dashboard reads from Supabase.</summary>
    public sealed class CloudRowsTests
    {
        static AttemptRecord Revvy(bool removeLiveFirst)
        {
            var run=new ActiveRun {id=Guid.NewGuid().ToString("N"),missionId=BoardAssessment.RevvyMissionId,contentVersion=BoardAssessment.RevvyVersion,
                startedUtc=DateTime.UtcNow.AddMinutes(-3).ToString("O"),installationId="device-1"};
            if(removeLiveFirst) run.Append(TrainingAction.BoardMount,"A","remove");
            foreach(var (a,t,v) in BoardTestDriver.Plan(BoardScenario.Revvy)) run.Append(a,t,v);
            run.activeSeconds=181.6f;
            return BoardAssessment.Evaluate(run,EndReason.Submitted);
        }

        [Test] public void ACleanWinIsACompletedAttemptWithNoMistakes()
        {
            var a=Revvy(false);
            var row=CloudRows.FromAttempt(a,"student-uuid","level-uuid");
            Assert.AreEqual(a.id,row.client_attempt_id,"The game's attempt id makes uploads retry-safe");
            Assert.AreEqual("RES-BOSS-01",row.mission_id); Assert.AreEqual("level-uuid",row.level_id); Assert.AreEqual("student-uuid",row.student_id);
            Assert.AreEqual(100,row.score); Assert.IsTrue(row.passed); Assert.AreEqual("completed",row.completion_status); Assert.AreEqual("submitted",row.end_reason);
            Assert.AreEqual(0,row.mistakes); Assert.AreEqual(0,row.hp_lost); Assert.AreEqual(0,row.attempt_number,"The database numbers attempts");
            Assert.AreEqual(5,row.milestones_total); Assert.AreEqual(5,row.milestones_done);
            Assert.AreEqual(182,row.completion_time_seconds); Assert.AreEqual(BoardAssessment.RevvyVersion,row.content_version);
            Assert.IsNotEmpty(row.completed_at); Assert.IsNotEmpty(row.attempted_at);
        }

        [Test] public void MistakesAreCountedByTheDashboardsCategoriesAndListedOneByOne()
        {
            var a=Revvy(true);
            var row=CloudRows.FromAttempt(a,"s","l");
            var mistakes=CloudRows.Mistakes(a,"attempt-uuid");
            Assert.AreEqual(1,mistakes.Length,"Unscrewing a live outlet");
            Assert.AreEqual("LiveWork",mistakes[0].kind); Assert.AreEqual("safety_violation",mistakes[0].category); Assert.AreEqual("dangerous",mistakes[0].severity);
            Assert.AreEqual(40,mistakes[0].hp_cost); Assert.AreEqual("attempt-uuid",mistakes[0].attempt_id); Assert.IsNotEmpty(mistakes[0].description);
            Assert.AreEqual(1,row.mistakes); Assert.AreEqual(1,row.safety_violation); Assert.AreEqual(1,row.dangerous_mistakes);
            Assert.AreEqual(40,row.hp_lost); Assert.AreEqual(60,row.score); Assert.IsTrue(row.passed,"60 still passes");
        }

        [Test] public void EveryMistakeKindHasADashboardCategory()
        {
            foreach(BoardMistakeKind kind in Enum.GetValues(typeof(BoardMistakeKind)))
                CollectionAssert.Contains(new[]{"safety_violation","wrong_connection","wrong_wire_selection","tool_error"},CloudRows.Category(kind));
            Assert.AreEqual("tool_error",CloudRows.Category(BoardMistakeKind.WrongWrap));
            Assert.AreEqual("wrong_connection",CloudRows.Category(BoardMistakeKind.EnergizedReversedPolarity));
            Assert.AreEqual("wrong_wire_selection",CloudRows.Category(BoardMistakeKind.EnergizedWrongTerminal));
            Assert.AreEqual("safety_violation",CloudRows.Category(BoardMistakeKind.EnergizedLiveGround));
        }

        [Test] public void RowsAreValidJsonForTheTables()
        {
            var a=Revvy(true);
            string attempt=JsonUtility.ToJson(CloudRows.FromAttempt(a,"s","l"));
            StringAssert.Contains("\"client_attempt_id\":\""+a.id+"\"",attempt);
            StringAssert.Contains("\"completion_status\":\"completed\"",attempt);
            string mistakes=CloudRows.JsonArray(CloudRows.Mistakes(a,"x"));
            Assert.IsTrue(mistakes.StartsWith("[{") && mistakes.EndsWith("}]"));
            Assert.AreEqual("[]",CloudRows.JsonArray(new CloudRows.Mistake[0]));
            string evidence=JsonUtility.ToJson(CloudRows.FromEvidence(a,"x"));
            StringAssert.Contains("\"events\":[{",evidence); StringAssert.Contains("\"feedback\":[",evidence);
        }

        [Test] public void AFinishedTutorialCountsAsACompletedAttemptOf100()
        {
            var started=new LearningRecord {id="r1",missionId=BoardAssessment.ResIntroMissionId,kind="res-lesson-started",utc="2026-10-11T10:00:00.0000000Z",contentVersion=BoardAssessment.ResIntroVersion};
            var completed=new LearningRecord {id="r9",missionId=BoardAssessment.ResIntroMissionId,kind="res-lesson-completed",utc="2026-10-11T10:07:30.0000000Z",contentVersion=BoardAssessment.ResIntroVersion};
            var row=CloudRows.LessonCompleted(started,completed,"s","l","device-1");
            Assert.AreEqual("lesson-r9",row.client_attempt_id); Assert.AreEqual(100,row.score); Assert.AreEqual("completed",row.completion_status);
            Assert.IsTrue(row.passed); Assert.AreEqual(450,row.completion_time_seconds); Assert.AreEqual("RES-INTRO-01",row.mission_id);
            Assert.IsTrue(CloudRows.Lessons.Any(l=>l.missionId==BoardAssessment.BasicsMissionId) && CloudRows.Lessons.Any(l=>l.missionId==BoardAssessment.ConnectMissionId));
        }

        [Test] public void AfterAContentUpdateATutorialsProgressComesOnlyFromTheNewVersion()
        {
            string mission=BoardAssessment.ResIntroMissionId;
            LearningRecord R(int sequence,string kind,string version) => new LearningRecord {id="r"+sequence,sequence=sequence,missionId=mission,kind=kind,contentVersion=version,utc="2026-10-1"+sequence%10+"T10:00:00.0000000Z"};
            var learning=new[]{
                R(1,"res-lesson-started","res-outlet-intro-1"),R(2,"res-lesson-completed","res-outlet-intro-1"),
                new LearningRecord {id="other",sequence=3,missionId=BoardAssessment.BasicsMissionId,kind="basics-lesson-started",contentVersion="hub-tool-basics-2"},
                R(4,"res-lesson-started",BoardAssessment.ResIntroVersion),R(5,"res-lesson-completed",BoardAssessment.ResIntroVersion) };
            var run=CloudRows.CurrentRun(learning,mission);
            Assert.AreEqual(new[]{"r4","r5"},run.Select(r=>r.id).ToArray(),"Only the new version's start and finish");
            Assert.AreEqual("r4",run.First(r=>r.kind=="res-lesson-started").id,"The old start never pairs with the new finish");
            var midway=CloudRows.CurrentRun(learning.Take(4),mission);
            Assert.AreEqual(new[]{"r4"},midway.Select(r=>r.id).ToArray(),"Started again on the new version: in progress, not the old completion");
            Assert.IsEmpty(CloudRows.CurrentRun(learning,BoardAssessment.ConnectMissionId));
        }
    }
}
