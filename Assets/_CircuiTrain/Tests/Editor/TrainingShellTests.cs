using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.Tests
{
    public sealed class TrainingShellTests
    {
        string directory;
        TrainingRepository repository;
        HubTrainingSession session;
        GameObject owner;
        Component provider;
        Type providerType;
        object Call(string method,params object[] args) => providerType.GetMethod(method).Invoke(provider,args);
        void Set(string field,object value) => providerType.GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(provider,value);
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"TrainingShellTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"test.db"));
            session=new HubTrainingSession(repository);
            providerType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CircuiTrain.Training.ProductionTrainingProvider")).First(t=>t!=null);
            owner=new GameObject("Internal shell provider test");
            provider=owner.AddComponent(providerType);
            Set("repository",repository); Set("training",session);
            Set("catalog",AssetDatabase.LoadMainAssetAtPath("Assets/_CircuiTrain/Training/TrainingCatalog.asset"));
        }
        [TearDown] public void Cleanup()
        {
            if(owner!=null) UnityEngine.Object.DestroyImmediate(owner);
            repository?.Dispose();
            if(directory!=null && Directory.Exists(directory)) Directory.Delete(directory,true);
        }
        void Select() => session.SelectProfile(repository.CreateLearner("INTERNAL-SHELL-TEST").id);
        void Teach()
        {
            session.OrientationCompleted();
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
        }
        [Test] public void FreshLearnerCanEnterPreparationButCannotStartScoring()
        {
            Assert.AreEqual("Locked",Call("GetLockState",HubToolsAssessment.MissionId).ToString());
            Select();
            Assert.AreEqual("Unlocked",Call("GetLockState",HubToolsAssessment.MissionId).ToString());
            var error=Assert.Throws<TargetInvocationException>(()=>Call("BeginSession",HubToolsAssessment.MissionId));
            Assert.IsInstanceOf<InvalidOperationException>(error.InnerException);
            Assert.IsNull(session.Snapshot); Assert.IsEmpty(repository.History(session.LearnerId));
            Assert.AreEqual("Locked",Call("GetLockState","HUB-TOOLS-02").ToString());
        }
        [Test] public void RefresherStillBlocksAssessmentWhileWorkshopRemainsReachable()
        {
            Select(); Teach();
            session.Begin(); session.Submit(); session.Begin(); session.Submit();
            Assert.IsTrue(session.NeedsRefresher);
            Assert.AreEqual("Unlocked",Call("GetLockState",HubToolsAssessment.MissionId).ToString());
            Assert.Throws<TargetInvocationException>(()=>Call("BeginSession",HubToolsAssessment.MissionId));
            Assert.AreEqual(2,repository.History(session.LearnerId).Length);
        }
        [Test] public void LaterFailuresAndRequiredRefresherRetainEarlierCompetentProgress()
        {
            Select(); Teach(); session.Begin();
            session.Act(TrainingAction.InspectBoard);
            for(int i=0;i<4;i++) {
                session.Act(TrainingAction.ReadJob,i.ToString());
                session.Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[i]);
                session.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[i]);
                session.Act(TrainingAction.Place,i.ToString(),HubToolsAssessment.ToolIds[i]);
            }
            session.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture");
            session.Act(TrainingAction.ReviewTray); session.Act(TrainingAction.ReportUnknownState,"ohmar"); session.Submit();
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            session.Begin(); session.Submit(); session.Begin(); session.Submit();
            Assert.IsTrue(session.NeedsRefresher);
            Assert.AreEqual("Completed",Call("GetLockState",HubToolsAssessment.MissionId).ToString());
            Assert.AreEqual("Competent",Call("GetRating",HubToolsAssessment.MissionId).ToString());
            Assert.AreEqual("Unlocked",Call("GetLockState","HUB-TOOLS-02").ToString());
            Assert.AreEqual("Locked",Call("GetLockState","HUB-TOOLS-03").ToString());
        }
    }
}
