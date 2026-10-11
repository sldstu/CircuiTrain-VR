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
        string Lock(string id) => Call("GetLockState",id).ToString();
        void Set(string field,object value) => providerType.GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(provider,value);
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"TrainingShellTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"test.db"));
            session=new HubTrainingSession(repository);
            session.EnableBoardCampaign();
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
        void TeachLegacy(HubTrainingSession legacy)
        {
            legacy.OrientationCompleted();
            for(int i=0;i<4;i++) { legacy.BeginDemonstration(); legacy.DemonstrationCompleted(); legacy.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(legacy); Assert.IsTrue(legacy.NextTool()); }
            RehearsalTestDriver.Complete(legacy);
        }
        [Test] public void FreshLearnerOpensOnlyToolBasics()
        {
            Assert.AreEqual("Locked",Lock(BoardAssessment.BasicsMissionId));
            Select();
            Assert.AreEqual(BoardAssessment.BasicsMissionId,session.MissionId);
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.BasicsMissionId));
            foreach(var id in new[]{BoardAssessment.ConnectMissionId,BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId,"RES-INTRO-01",HubToolsAssessment.MissionId})
                Assert.AreEqual("Locked",Lock(id),id);
            Assert.AreEqual("Finish Tool basics first.",Call("GetUnlockRequirement",BoardAssessment.ConnectMissionId));
            var error=Assert.Throws<TargetInvocationException>(()=>Call("BeginSession",BoardAssessment.MadameMissionId));
            Assert.IsInstanceOf<InvalidOperationException>(error.InnerException);
            Call("BeginSession",BoardAssessment.BasicsMissionId);
            Assert.AreEqual(TrainingStage.Orientation,session.Stage); Assert.IsNull(session.Snapshot);
            Assert.IsNull(providerType.GetProperty("BossDisplayName").GetValue(provider));
        }
        [Test] public void LessonsOpenMadameShortWithoutScores()
        {
            Select(); BoardTestDriver.CompleteBasics(session);
            Assert.AreEqual("Completed",Lock(BoardAssessment.BasicsMissionId));
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.ConnectMissionId));
            Assert.AreEqual("Locked",Lock(BoardAssessment.MadameMissionId));
            Assert.IsNull(Call("GetRating",BoardAssessment.BasicsMissionId)); Assert.AreEqual(0,Call("GetStars",BoardAssessment.BasicsMissionId));
            BoardTestDriver.CompleteConnect(session);
            Assert.AreEqual("Completed",Lock(BoardAssessment.ConnectMissionId));
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.MadameMissionId));
            Assert.AreEqual("Locked",Lock(BoardAssessment.RevengeMissionId));
            Assert.IsNull(Call("GetRating",BoardAssessment.ConnectMissionId));
            Assert.IsEmpty(repository.History(session.LearnerId));
        }
        [Test] public void BossBelowSixtyKeepsTheNextMissionLockedUntilAPass()
        {
            Select(); BoardTestDriver.CompleteBasics(session); BoardTestDriver.CompleteConnect(session);
            Call("BeginSession",BoardAssessment.MadameMissionId);
            Assert.AreEqual(TrainingStage.Ready,session.Stage);
            session.Begin();
            Assert.AreEqual("Madame Short",providerType.GetProperty("BossDisplayName").GetValue(provider));
            Assert.AreEqual(1f,providerType.GetProperty("BossHealth01").GetValue(provider));
            BoardTestDriver.Work(session,BoardTool.Pliers,BoardPoint.SwIn); BoardTestDriver.Work(session,BoardTool.Pliers,BoardPoint.SwIn);
            Assert.AreEqual(AttemptOutcome.Failed,session.Result.outcome);
            Assert.AreEqual("NotYetCompetent",Call("GetRating",BoardAssessment.MadameMissionId).ToString());
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.MadameMissionId));
            Assert.AreEqual("Locked",Lock(BoardAssessment.RevengeMissionId));
            StringAssert.StartsWith("Pass Madame Short first",(string)Call("GetUnlockRequirement",BoardAssessment.RevengeMissionId));
            Assert.IsFalse(session.NeedsRefresher);
            session.Begin(); BoardTestDriver.Solve(session,()=>session.Stage==TrainingStage.Assessment);
            Assert.AreEqual(AttemptOutcome.Passed,session.Result.outcome);
            Assert.AreEqual("Completed",Lock(BoardAssessment.MadameMissionId));
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.RevengeMissionId));
            Assert.AreEqual("Competent",Call("GetRating",BoardAssessment.MadameMissionId).ToString());
            Assert.AreEqual("Locked",Lock("RES-INTRO-01"));
        }
        [Test] public void LegacyToolResultKeepsItsMeaningButDoesNotOpenTheBoardRoute()
        {
            var learner=repository.CreateLearner("LEGACY-HISTORY-TEST");
            var legacy=new HubTrainingSession(repository); legacy.SelectProfile(learner.id);
            TeachLegacy(legacy); legacy.Begin();
            legacy.Act(TrainingAction.InspectBoard);
            for(int i=0;i<4;i++) {
                legacy.Act(TrainingAction.ReadJob,i.ToString());
                legacy.Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[i]);
                legacy.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[i]);
                legacy.Act(TrainingAction.Place,i.ToString(),HubToolsAssessment.ToolIds[i]);
            }
            legacy.Act(TrainingAction.SetAsideUnknownState,"unknown-fixture");
            legacy.Act(TrainingAction.ReviewTray); legacy.Act(TrainingAction.ReportUnknownState,"ohmar"); legacy.Submit();
            Assert.AreEqual(AttemptOutcome.Passed,legacy.Result.outcome);
            session.SelectProfile(learner.id);
            Assert.AreEqual(HubToolsAssessment.MissionId,repository.History(learner.id).Single().missionId);
            Assert.IsFalse(session.BasicsComplete,"Simple-use lessons must be repeated by hand");
            Assert.AreEqual("Unlocked",Lock(BoardAssessment.BasicsMissionId));
            Assert.AreEqual("Locked",Lock(BoardAssessment.ConnectMissionId));
            Assert.AreEqual("Locked",Lock(BoardAssessment.MadameMissionId));
        }
        [Test] public void ProductionCatalogHasFourLocationOneMissionsAndThreePerLaterLocation()
        {
            var catalog=AssetDatabase.LoadMainAssetAtPath("Assets/_CircuiTrain/Training/TrainingCatalog.asset");
            var entries=((Array)catalog.GetType().GetField("missions").GetValue(catalog)).Cast<object>().ToArray();
            string Value(object entry,string name)=>(string)entry.GetType().GetField(name).GetValue(entry);
            bool Flag(object entry,string name)=>(bool)entry.GetType().GetField(name).GetValue(entry);
            Assert.AreEqual(16,entries.Length);
            CollectionAssert.AreEqual(new[]{BoardAssessment.BasicsMissionId,BoardAssessment.ConnectMissionId,BoardAssessment.MadameMissionId,BoardAssessment.RevengeMissionId},entries.Take(4).Select(m=>Value(m,"id")));
            CollectionAssert.AreEqual(new[]{"Tool basics","First connection","Madame Short","Madame Short's revenge"},entries.Take(4).Select(m=>Value(m,"title")));
            Assert.IsTrue(string.IsNullOrEmpty(Value(entries[0],"bossName"))); Assert.IsTrue(string.IsNullOrEmpty(Value(entries[1],"bossName")));
            Assert.AreEqual("Madame Short",Value(entries[2],"bossName")); Assert.AreEqual("Madame Short",Value(entries[3],"bossName"));
            // Location 1 and Location 2 are playable; the later locations are still coming.
            Assert.IsTrue(entries.Take(7).All(e=>Flag(e,"implemented"))); Assert.IsFalse(entries.Skip(7).Any(e=>Flag(e,"implemented")));
            for(int i=0;i<entries.Length-1;i++) Assert.AreEqual(Value(entries[i+1],"id"),Value(entries[i],"nextMission"));
            for(int location=0;location<4;location++)
                CollectionAssert.AreEqual(new[]{"-INTRO-01","-SOLO-01","-BOSS-01"},entries.Skip(4+location*3).Take(3).Select(e=>Value(e,"id").Substring(3)));
            Assert.AreEqual(10,entries.Count(e=>Flag(e,"scored")));
            Assert.IsFalse(entries.Any(e=>(Value(e,"title")+" "+Value(e,"briefing")).IndexOf("pretest",StringComparison.OrdinalIgnoreCase)>=0));
            Assert.IsFalse(entries.Any(e=>(Value(e,"title")+" "+Value(e,"briefing")).IndexOf("posttest",StringComparison.OrdinalIgnoreCase)>=0));
            var factory=((Array)catalog.GetType().GetMethod("CreateReducedCampaign").Invoke(null,null)).Cast<object>().ToArray();
            CollectionAssert.AreEqual(entries.Select(e=>Value(e,"id")+"|"+Value(e,"title")+"|"+Value(e,"nextMission")),factory.Select(e=>Value(e,"id")+"|"+Value(e,"title")+"|"+Value(e,"nextMission")));
        }
    }
}
