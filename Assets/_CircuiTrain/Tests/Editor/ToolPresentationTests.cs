using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace CircuiTrain.Tests
{
    public sealed class ToolPresentationTests
    {
        string directory;
        TrainingRepository repository;
        HubTrainingSession session;
        GameObject owner;
        Component presenter;
        Type presenterType;
        Transform root;
        object Call(string method, params object[] args) => presenterType.GetMethod(method).Invoke(presenter,args);
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"ToolPresentationTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"test.sqlite3"));
            var profile=repository.CreateLearner("INTERNAL-PRESENTATION-TEST");
            session=new HubTrainingSession(repository); session.SelectProfile(profile.id); session.OrientationCompleted();
            presenterType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CircuiTrain.Training.HubToolPresentation")).FirstOrDefault(t=>t!=null);
            Assert.NotNull(presenterType,"Runtime presentation must compile before testing.");
            owner=new GameObject("Presentation test owner"); presenter=owner.AddComponent(presenterType);
            Call("Initialize",session); Call("SetVisible",true);
            root=(Transform)presenterType.GetProperty("DisplayRoot").GetValue(presenter);
        }
        [TearDown] public void Cleanup()
        {
            if(presenter!=null) Call("DisposePresentation");
            if(owner!=null) UnityEngine.Object.DestroyImmediate(owner);
            repository?.Dispose();
            if(directory!=null && Directory.Exists(directory)) Directory.Delete(directory,true);
        }
        [Test] public void DemonstrationNeverCompletesPracticeOrCreatesScoredEvidence()
        {
            for(int i=0;i<4;i++) {
                session.BeginDemonstration();
                var demo=(ToolDemonstration)presenterType.GetProperty("Demonstration").GetValue(presenter);
                demo.Advance(100);
                Assert.AreEqual(TrainingStage.Demonstration,session.Stage);
                Assert.AreEqual(i,session.Lesson);
                Assert.AreEqual(1,HubToolsAssessment.ToolIds.Count(id=>root.Find(id).gameObject.activeSelf));
                Call("Replay"); Assert.AreEqual(0,demo.Seconds);
                session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool());
            }
            Assert.IsEmpty(repository.History(session.LearnerId)); Assert.IsNull(session.Snapshot);
        }
        [Test] public void AssessmentShowsWrongChoiceWithoutCorrectionAndReturnRestoresTray()
        {
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
            session.Begin();
            Assert.IsFalse((bool)presenterType.GetProperty("ShowingPurpose").GetValue(presenter));
            Assert.AreEqual(4,HubToolsAssessment.ToolIds.Count(id=>root.Find(id).gameObject.activeSelf));
            var pliers=root.Find("pliers"); var origin=pliers.localPosition;
            session.Act(TrainingAction.PickUp,value:"pliers"); Assert.Greater(pliers.localPosition.y,origin.y);
            session.Act(TrainingAction.Place,"0","pliers");
            Assert.AreEqual(root.Find("Job slot 1").localPosition.x,pliers.localPosition.x,.001f);
            Assert.AreEqual(2,session.Assignments()[0]); Assert.AreEqual(2,session.Snapshot.events.Count);
            session.SetPaused(true); var pausedPosition=pliers.localPosition;
            Assert.IsFalse(session.Act(TrainingAction.ReturnTool,"0")); Assert.AreEqual(pausedPosition,pliers.localPosition);
            session.SetPaused(false); session.Act(TrainingAction.ReturnTool,"0"); Assert.AreEqual(origin,pliers.localPosition);
        }
        [Test] public void ViewCanHideAndDisposeWithoutLeavingDisplayObjects()
        {
            Call("SetVisible",false); Assert.IsFalse(root.gameObject.activeSelf);
            Call("SetVisible",true); Assert.IsTrue(root.gameObject.activeSelf);
            Call("DisposePresentation"); UnityEngine.Object.DestroyImmediate(owner); owner=null; Assert.IsTrue(root==null);
        }
        [Test] public void WorkstationTargetsFollowVisibleToolsAndRespectVisibilityAndPause()
        {
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CircuiTrain.Training.HubWorkshopInteraction")).First(t=>t!=null);
            var interaction=owner.AddComponent(type);
            type.GetMethod("Initialize").Invoke(interaction,new object[]{session,presenter});
            type.GetMethod("SetVisible").Invoke(interaction,new object[]{true});
            var colliders=root.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(10,colliders.Length); Assert.IsTrue(colliders.All(c=>!c.enabled));
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
            session.Begin(); Assert.IsTrue(colliders.All(c=>c.enabled));
            type.GetMethod("SetNavigation").Invoke(interaction,new object[]{true});
            Assert.IsTrue((bool)type.GetProperty("OwnsNavigation").GetValue(interaction));
            var tool=root.Find("pliers"); var hitbox=tool.GetComponentInChildren<Collider>();
            session.Act(TrainingAction.PickUp,value:"pliers"); session.Act(TrainingAction.Place,"0","pliers");
            Assert.AreEqual(Vector3.zero,hitbox.transform.localPosition);
            session.SetPaused(true); Assert.IsTrue(colliders.All(c=>!c.enabled));
            Assert.IsFalse((bool)type.GetProperty("OwnsNavigation").GetValue(interaction));
            session.SetPaused(false);
            type.GetMethod("SetVisible").Invoke(interaction,new object[]{false});
            Assert.IsTrue(colliders.All(c=>!c.enabled));
            Assert.AreEqual(2,session.Snapshot.events.Count);
        }
        [Test] public void BlockoutHasNoCollidersAndUsesUrpMaterials()
        {
            Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponent<TextMesh>()==null))
                StringAssert.StartsWith("Universal Render Pipeline/",renderer.sharedMaterial.shader.name);
        }
        [Test] public void SuppliedVisualFollowsTheSameEvidenceAndDoesNotCreateExtraTargets()
        {
            Call("DisposePresentation"); UnityEngine.Object.DestroyImmediate(owner);
            owner=new GameObject("Supplied visual presentation test"); presenter=owner.AddComponent(presenterType);
            var visuals=AssetDatabase.LoadMainAssetAtPath("Assets/_CircuiTrain/Training/HubToolVisuals.asset");
            Assert.NotNull(visuals,"Publish reviewed tool visuals before running integration validation.");
            Call("ConfigureVisuals",visuals); Call("Initialize",session); Call("SetVisible",true);
            root=(Transform)presenterType.GetProperty("DisplayRoot").GetValue(presenter);
            var tester=root.Find("tester");
            Assert.NotNull(tester.Find("Supplied tool visual"));
            Assert.NotNull(tester.GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name=="BlankDisplay"));
            Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            int triangles=0;
            foreach(var filter in tester.GetComponentsInChildren<MeshFilter>(true))
                for(int i=0;i<filter.sharedMesh.subMeshCount;i++) triangles+=(int)filter.sharedMesh.GetIndexCount(i)/3;
            Assert.That(triangles,Is.InRange(1,500));
            foreach(var renderer in tester.GetComponentsInChildren<MeshRenderer>(true))
                foreach(var mat in renderer.sharedMaterials) StringAssert.StartsWith("Universal Render Pipeline/",mat.shader.name);
            for(int i=0;i<4;i++) { session.BeginDemonstration(); session.DemonstrationCompleted(); session.PracticeChoice(i); ToolPracticeTestDriver.CompleteUse(session); Assert.IsTrue(session.NextTool()); }
            RehearsalTestDriver.Complete(session);
            session.Begin(); var original=tester.localPosition;
            session.Act(TrainingAction.PickUp,value:"tester"); session.Act(TrainingAction.Place,"0","tester");
            Assert.AreEqual(1,session.Assignments()[0],"Visual integration must preserve a deliberately wrong choice.");
            Assert.AreNotEqual(original,tester.localPosition);
            session.Act(TrainingAction.ReturnTool,"0"); Assert.AreEqual(original,tester.localPosition);
            Assert.AreEqual(3,session.Snapshot.events.Count,"Rendering must not add evidence.");
        }
    }
}
