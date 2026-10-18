using System;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    /// <summary>Retry from the start in a guided introduction: recorded as restarted, replayed and imported that way.</summary>
    public sealed class LessonRestartTests
    {
        string directory;
        TrainingRepository db;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"LessonRestartTests",Guid.NewGuid().ToString("N"));
            db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
        }
        [TearDown] public void Cleanup() { db?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }

        HubTrainingSession Learner(string alias)
        {
            var session=new HubTrainingSession(db); session.EnableBoardCampaign(); session.SelectProfile(db.CreateLearner(alias).id);
            return session;
        }
        /// <summary>The first tool, the stripper, watched and used: the learner is on the second tool.</summary>
        static void FirstTool(HubTrainingSession session)
        {
            session.BeginBasicsDemonstration(); session.BasicsDemonstrationCompleted();
            BoardTestDriver.Work(session,BoardTool.Stripper,BoardBasicsProgress.LearnerEnd);
            Assert.IsTrue(session.BoardAct(TrainingAction.BoardStrip,BoardBasicsProgress.LearnerEnd.ToString(),"0.55"));
            Assert.AreEqual(1,session.BasicsLesson.Lesson);
        }

        [Test] public void AnUnfinishedLessonStartsAgainFromItsWelcomeAndKeepsWhatWasDone()
        {
            var session=Learner("RESTART-BASICS");
            session.SelectMission(BoardAssessment.BasicsMissionId);
            Assert.IsFalse(session.CanRestartLesson,"Nothing to retry before the lesson starts");
            session.OrientationCompleted();
            FirstTool(session);
            int before=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.CanRestartLesson);
            Assert.IsTrue(session.RestartLesson());
            Assert.AreEqual(TrainingStage.Orientation,session.Stage,"Back to the welcome and the explanation");
            Assert.AreEqual(0,session.BasicsLesson.Lesson); Assert.IsFalse(session.ReplayingBasics);
            var history=db.LearningHistory(session.LearnerId);
            Assert.AreEqual(before+1,history.Length,"Only the restart is added: the steps before stay in the record");
            Assert.AreEqual("basics-lesson-restarted",history.Last().kind);
            session.OrientationCompleted();
            Assert.AreEqual(TrainingStage.BasicsTeaching,session.Stage); Assert.AreEqual(0,session.BasicsLesson.Lesson);
            db.Dispose(); db=new TrainingRepository(Path.Combine(directory,"learner.sqlite3"));
            var reopened=new HubTrainingSession(db); reopened.EnableBoardCampaign(); reopened.SelectProfile(session.LearnerId);
            reopened.SelectMission(BoardAssessment.BasicsMissionId);
            Assert.AreEqual(0,reopened.BasicsLesson.Lesson,"Reopened, the record replays to the fresh start");
            BoardTestDriver.PlayBasics(reopened);
            Assert.AreEqual(TrainingStage.IntroductionComplete,reopened.Stage); Assert.IsTrue(reopened.BasicsComplete);
            Assert.IsFalse(reopened.CanRestartLesson,"A finished lesson is played again with Play again");
        }

        [Test] public void APracticeRunStartsOverUnrecorded()
        {
            var session=Learner("RESTART-PRACTICE");
            BoardTestDriver.CompleteBasics(session);
            Assert.IsTrue(session.ReplayBasics());
            FirstTool(session);
            int records=db.LearningHistory(session.LearnerId).Length;
            Assert.IsTrue(session.RestartLesson());
            Assert.IsTrue(session.ReplayingBasics); Assert.AreEqual(0,session.BasicsLesson.Lesson);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage);
            session.OrientationCompleted(); BoardTestDriver.PlayBasics(session);
            Assert.AreEqual(TrainingStage.IntroductionComplete,session.Stage); Assert.IsFalse(session.ReplayingBasics);
            Assert.AreEqual(records,db.LearningHistory(session.LearnerId).Length,"Practice records nothing, restart included");
        }

        [Test] public void OnlyTheFirstPassOfAMissionCountsAsNew()
        {
            var session=Learner("FIRST-PASS");
            BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            for(int run=0;run<2;run++) {
                session.SelectMission(BoardAssessment.MadameMissionId); session.Begin();
                BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
                Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
                Assert.AreEqual(run==0,session.ResultFirstPass,run==0 ? "The first win is new":"Beating her again is not");
            }
        }

        [Test] public void TheConnectionLessonRestartsAndATeacherImportAcceptsIt()
        {
            var session=Learner("RESTART-IMPORT");
            BoardTestDriver.CompleteBasics(session);
            session.SelectMission(BoardAssessment.ConnectMissionId); session.OrientationCompleted();
            session.BoardSymbolDemonstrated(); Assert.IsTrue(session.ConfirmBoardSymbol(0));
            Assert.IsTrue(session.RestartLesson());
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.AreEqual(0,session.BoardLesson.SymbolIndex);
            BoardTestDriver.CompleteConnect(session);
            Assert.IsTrue(db.BoardLessonComplete(session.LearnerId));
            Assert.IsTrue(db.LearningHistory(session.LearnerId).Any(r=>r.kind=="board-lesson-restarted"));
            string transfer=db.Export(session.LearnerId);
            using(var teacher=new TrainingRepository(Path.Combine(directory,"teacher.sqlite3"))) {
                teacher.SetupInstructor("restart-test",TrainingJson.Hash("restart-test"),"738291");
                var student=teacher.AddStudent("RESTART-IMPORT-STUDENT",true);
                Assert.DoesNotThrow(()=>teacher.Preview(transfer));
                teacher.Import(transfer,student.id);
            }
        }
    }
}
