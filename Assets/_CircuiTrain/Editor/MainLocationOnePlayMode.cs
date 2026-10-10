using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using CircuiTrain.Training;
using CircuiTrain.UI;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        static IEnumerator ExerciseLocationOne(MainWorkshopExperience room,ProductionTrainingProvider provider)
        {
            var session=room.Session;
            Check(room.gameObject.scene.path==TrainingShellMigration.MainPath,"Reduced location one plays in the authored Main scene");
            Check(session.MissionId==LocationOneAssessment.IntroMissionId && session.Stage==TrainingStage.Orientation,
                "The first location opens its unscored introduction before tool use");
            Check(provider.History().Length==0 && session.Snapshot==null,"Opening the introduction does not create a score or boss attempt");
            Check(room.transform.Find("Manong Ohmar")!=null && room.transform.Find("Repair workbench")!=null,
                "The actual workshop retains Ohmar and the supplied table");
            Check(room.ToolTargets.All(t=>!t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled && r.gameObject.activeInHierarchy)),
                "Ohmar introduces the job before any world tools appear");
            Check(!room.PracticeController.ToolRailVisible && !room.BossVisible,"The opening focuses on Ohmar before the rack or boss appears");
            Check(room.MissionTitle=="LOCATION 1 · INTRODUCTION" && room.MissionPhase.Contains("MANONG OHMAR"),
                "The current location and part are displayed at the top before play");
            CheckRetiredLocationTasksAbsent(room);
            var wait=RoomInputFor(1.3f,()=>{}); while(wait.MoveNext()) yield return null;
            var ohmar=room.transform.Find("Manong Ohmar").GetComponentsInChildren<Renderer>().Select(r=>r.bounds)
                .Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            var mentorPoint=room.ViewCamera.WorldToViewportPoint(ohmar.center+Vector3.up*.35f);
            Check(mentorPoint.z>0 && mentorPoint.x>.05f && mentorPoint.x<.95f && mentorPoint.y>.15f && mentorPoint.y<.96f,
                "Opening camera places Ohmar visibly inside the actual Game view");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneOpening.png"); yield return null;

            gamepad=InputSystem.AddDevice<Gamepad>(); mouse=InputSystem.AddDevice<Mouse>(); selectionKeyboard=InputSystem.AddDevice<Keyboard>();
            var audio=CheckMainAudio(); while(audio.MoveNext()) yield return null;
            audio=CheckUiSoundConsistency(room); while(audio.MoveNext()) yield return null;
            Check(EventSystem.current.currentSelectedGameObject?.name=="Start","The opening has one controller-accessible Start button");
            var press=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(press.MoveNext()) yield return null;
            press=RoomInputFor(.2f,ReleaseControlled); while(press.MoveNext()) yield return null;
            var lessons=UseControlledLessons(room); while(lessons.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.SymbolTeaching && provider.History().Length==0,
                "Four player-operated tool lessons continue to symbols without a selection quiz or score");
            var symbols=UseLocationSymbols(room); while(symbols.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.BridgeDemonstration && !session.LocationState.BridgeComplete,
                "Symbols lead to a demonstrated physical correction before the player must perform it");
            bool sawBridgeGrip=false,sawBridgeMove=false,sawBridgeLock=false;
            for(float until=Time.realtimeSinceStartup+35;session.Stage==TrainingStage.BridgeDemonstration && Time.realtimeSinceStartup<until;) {
                var p=room.PracticeController.State;
                sawBridgeGrip|=p?.Grip>.8f; sawBridgeMove|=p?.X>.5f; sawBridgeLock|=p?.PlacedLocked==true;
                ReleaseControlled(); yield return null;
            }
            Check(session.Stage==TrainingStage.BridgePractice && sawBridgeGrip && sawBridgeMove && sawBridgeLock,
                "Bridge demonstration shows held grip, movement and separate locking before hands-on control");
            Check(!session.LocationState.BridgeComplete,"Watching bridge removal grants no player correction credit");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneBridgePractice.png"); yield return null;
            var bridge=UseLocationBridge(room,false); while(bridge.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.GuidedLamp && session.LocationState.BridgeComplete && session.LampState.Step==0,
                "Removing the bridge by hand starts the same unscored lamp build");

            // Incorrect selection and an early power request are tried only during the unscored introduction.
            var wrong=ClickLampTarget(room,0,true); while(wrong.MoveNext()) yield return null;
            Check(session.LampState.Step==0 && !session.LampState.Practice.Selected,"A wrong guided-build tool cannot grant assembly credit");
            wrong=ClickLampTarget(room,4,true); while(wrong.MoveNext()) yield return null;
            Check(!session.LampState.Lit && !room.PracticeController.LampIsLit,"The disconnected trainer blocks premature switch-on during teaching");
            var lamp=BuildLocationLamp(room,false); while(lamp.MoveNext()) yield return null;
            Check(session.LampState.ReadyToPower && !session.LampState.Lit && provider.History().Length==0,
                "Guided preparation waits for the actual switch and remains unscored");
            var power=ClickLampTarget(room,4,true); while(power.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.IntroductionComplete && session.LampState.Lit && provider.History().Length==0,
                "The working guided bulb completes and saves the introduction without an assessment result");
            Check(provider.GetLockState(LocationOneAssessment.BossMissionId)==MissionLockState.Unlocked,
                "The completed hands-on introduction unlocks Madame Short");
            Check(RoomHasControl(room,"Start Madame Short") && !RoomHasControl(room,"Submit"),
                "Introduction ends with one direct continuation to the boss");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneIntroductionComplete.png"); yield return null;
            RoomClick("Start Madame Short"); yield return null;
            Check(session.MissionId==LocationOneAssessment.BossMissionId && session.Stage==TrainingStage.Ready && room.BossVisible,
                "Madame Short appears at the actual workshop before its mission starts");
            Check(room.MissionTitle=="LOCATION 1 · MADAME SHORT" && room.DiagramVisible && Mathf.Approximately(room.BossHealth,1),
                "Boss title, useful lamp diagram and full integrity are visible before the attempt");
            CheckRetiredLocationTasksAbsent(room);
            wait=RoomInputFor(1.3f,ReleaseControlled); while(wait.MoveNext()) yield return null;
            CheckVisibleLocationDiagram(room);
            CheckBossIntroductionVisibility(room);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneBossIntroduction.png"); yield return null;
            RoomClick("Start mission"); yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.Snapshot.missionId==LocationOneAssessment.BossMissionId &&
                session.Snapshot.contentVersion==LocationOneAssessment.Version && room.MissionToast=="MISSION STARTED",
                "Starting Madame Short creates one versioned practical attempt and a mission notice");
            wait=RoomInputFor(.4f,ReleaseControlled); while(wait.MoveNext()) yield return null;
            Check(session.LocationState.ObjectivesCompleted==0 && Mathf.Approximately(room.BossHealth,1),
                "Idle time does not solve the bridge or damage the boss");
            var beforeInterruption=session.LocationState;
            float scoreBeforeInterruption=LocationOneAssessment.Evaluate(session.Snapshot,EndReason.Submitted).score;
            var interrupt=typeof(MainToolPractice).GetMethod("ReleaseForInterruption",BindingFlags.Instance|BindingFlags.NonPublic);
            Check(interrupt!=null,"Actual Main exposes its tool interruption cleanup for the regression check");
            interrupt.Invoke(room.PracticeController,null);
            Check(session.LocationState.BridgeErrors==beforeInterruption.BridgeErrors &&
                session.LocationState.WrongBridgeSelections==beforeInterruption.WrongBridgeSelections &&
                session.LocationState.ObjectivesCompleted==beforeInterruption.ObjectivesCompleted && Mathf.Approximately(room.BossHealth,1) &&
                LocationOneAssessment.Evaluate(session.Snapshot,EndReason.Submitted).score==scoreBeforeInterruption,
                "Interrupting an unselected bridge tool creates no error, boss progress, or score penalty");
            bridge=UseLocationBridge(room,true); while(bridge.MoveNext()) yield return null;
            Check(session.LocationState.ObjectivesCompleted==1 && Mathf.Approximately(room.BossHealth,8f/9),
                "Only the validated bridge correction removes the first boss integrity segment");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneBossBridgeRemoved.png"); yield return null;
            lamp=BuildLocationLamp(room,true); while(lamp.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.LocationState.ObjectivesCompleted==8 && !session.LampState.Lit,
                "Seven controlled tool operations reduce the boss while keeping power off until verification finishes");
            power=ClickLampTarget(room,4,true); while(power.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.missionId==LocationOneAssessment.BossMissionId &&
                session.Result.contentVersion==LocationOneAssessment.Version && session.Result.score==100 &&
                session.Result.outcome==AttemptOutcome.Passed && session.Result.failedGates.Length==0,
                "The verified physical switch saves the new boss's complete 100-point Competent result");
            Check(session.LocationState.ObjectivesCompleted==9 && Mathf.Approximately(room.BossHealth,0) && room.PracticeController.LampIsLit,
                "Nine observed practical objectives defeat Madame Short and light the actual bulb");
            Check(session.Result.events.All(e=>e.action!=TrainingAction.SetAsideUnknownState && e.action!=TrainingAction.MarkUnknownState &&
                e.action!=TrainingAction.ReportRating),"The new result has no unknown box, tell Ohmar, or rating-report events");
            Check(provider.History().Length==1,"Location one produces one scored boss result and no scored introduction quiz");
            Check(provider.Result.ObjectivesCompleted==9 && provider.Result.ObjectivesTotal==9 && Mathf.Approximately(provider.Result.FinalIntegrity01,1),
                "The shared result provider reports all nine observed objectives and the repaired trainer integrity");
            CheckCompactMainResult(room,true);
            CheckRetiredLocationTasksAbsent(room);
            Check(WorkshopSoundPlayer.Instance.Count(WorkshopCue.MissionEnd)>=2,"Introduction completion and boss completion both sound their outcome");
            wait=RoomInputFor(1.2f,ReleaseControlled); while(wait.MoveNext()) yield return null;
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneBossResult.png"); yield return null;

            var expected=provider.History();
            using(var teacher=new TrainingRepository(Path.Combine(Application.temporaryCachePath,"MainLocationOneSmoke",Guid.NewGuid().ToString("N"),"teacher.db"))) {
                teacher.SetupInstructor("internal",TrainingJson.Hash("internal"),"123456");
                var student=teacher.AddStudent("INTERNAL-LOCATION-ONE",true);
                string transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(expected.Select(JsonUtility.ToJson)),
                    "Actual Main boss results transfer to the instructor with identical replayable evidence and no duplicates");
            }
            File.AppendAllText(Report,"Internal account: "+provider.Account?.username+"\nGenerated learner: "+session.Learner.alias+"\nLocation one: four tools, four symbols, bridge practice, guided lamp and Madame Short complete.\n");
        }

        static IEnumerator UseLocationSymbols(MainWorkshopExperience room)
        {
            var session=room.Session;
            for(int symbol=0;symbol<4;symbol++) {
                Check(session.Stage==TrainingStage.SymbolTeaching && session.LocationSymbolIndex==symbol && room.DiagramVisible,
                    "The introduction explains the useful "+LocationOneAssessment.SymbolIds[symbol]+" symbol before player use");
                float started=Time.unscaledTime;
                var wait=WaitForRoom(()=>session.Stage==TrainingStage.SymbolPractice,14,"Symbol teaching did not hand control to the player",ReleaseControlled);
                while(wait.MoveNext()) yield return null;
                Check(Time.unscaledTime-started>=5.5f && room.PracticeController.SymbolGuideVisible,
                    "Each symbol is demonstrated on its real highlighted part at a readable pace");
                CheckVisibleLocationDiagram(room);
                Check(!room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled),"Symbol practice uses highlighted objects instead of answer buttons");
                if(symbol==0) {
                    if(room.SelectedCircuitPart==symbol) { var step=LocationPartStep(); while(step.MoveNext()) yield return null; }
                    var wrong=LocationPartConfirm(); while(wrong.MoveNext()) yield return null;
                    Check(session.LocationSymbolIndex==symbol && session.Stage==TrainingStage.SymbolPractice,
                        "Confirming a wrong physical part cannot advance symbol learning");
                }
                for(int guard=0;room.SelectedCircuitPart!=symbol && guard<4;guard++) {
                    var step=LocationPartStep(); while(step.MoveNext()) yield return null;
                }
                Check(room.SelectedCircuitPart==symbol,"D-pad highlights the taught physical circuit part "+symbol);
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainLocationOneSymbol"+symbol+".png"); yield return null;
                var confirm=LocationPartConfirm(); while(confirm.MoveNext()) yield return null;
                Check(session.LocationSymbolIndex==symbol+1,"Confirming the matching physical part advances one symbol only");
            }
        }

        static IEnumerator LocationPartStep()
        {
            var press=RoomInputFor(.11f,()=>Press(GamepadButton.DpadRight)); while(press.MoveNext()) yield return null;
            press=RoomInputFor(.16f,ReleaseControlled); while(press.MoveNext()) yield return null;
        }
        static IEnumerator LocationPartConfirm()
        {
            var press=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(press.MoveNext()) yield return null;
            press=RoomInputFor(.18f,ReleaseControlled); while(press.MoveNext()) yield return null;
        }
        static IEnumerator UseLocationBridge(MainWorkshopExperience room,bool verifyPause)
        {
            var session=room.Session; var p=room.PracticeController; bool useMouse=!verifyPause;
            var select=ClickLampTarget(room,2,true); while(select.MoveNext()) yield return null;
            Check(session.BridgeState.Selected && session.BridgeState.Controlled && !session.LocationState.BridgeComplete,
                "Selecting the pliers readies the real bridge without removing it");
            var move=MoveControlled(room,0,0,useMouse); while(move.MoveNext()) yield return null;
            var grip=RoomInputFor(.18f,()=>ControlledInput(room,0,0,useMouse,true)); while(grip.MoveNext()) yield return null;
            Check(p.State.Grip>=.8f && !session.LocationState.BridgeComplete,"Bridge removal requires a held jaw grip");
            if(verifyPause) {
                int wrongBeforePause=session.LocationState.WrongBridgeSelections;
                Press(GamepadButton.Start); yield return null; ReleaseControlled(); yield return null;
                Check(session.Paused && !session.BridgeState.Selected && !session.LocationState.BridgeComplete,
                    "Pausing a held bridge safely cancels it without correction credit");
                var resume=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(resume.MoveNext()) yield return null;
                Check(!session.Paused && !session.BridgeState.Selected && session.LocationState.WrongBridgeSelections==wrongBeforePause,
                    "Holding Resume A does not select a bridge tool or record a wrong choice");
                resume=RoomInputFor(.2f,ReleaseControlled); while(resume.MoveNext()) yield return null;
                Check(!session.Paused && !session.BridgeState.Selected && session.LocationState.WrongBridgeSelections==wrongBeforePause,
                    "Releasing Resume A leaves the boss waiting for a fresh deliberate tool selection");
                select=ClickLampTarget(room,2,true); while(select.MoveNext()) yield return null;
                move=MoveControlled(room,0,0,useMouse); while(move.MoveNext()) yield return null;
                grip=RoomInputFor(.18f,()=>ControlledInput(room,0,0,useMouse,true)); while(grip.MoveNext()) yield return null;
            }
            move=MoveControlled(room,.65f,0,useMouse,true); while(move.MoveNext()) yield return null;
            Check(p.State.Grip>=.8f && !p.State.PlacedLocked && !session.LocationState.BridgeComplete,
                "Moving the held bridge still requires separate confirmation");
            var confirm=ConfirmControlled(room,useMouse,true); while(confirm.MoveNext()) yield return null;
            Check(p.State.PlacedLocked && !session.LocationState.BridgeComplete,"Confirm seats the bridge in the recess before release");
            var release=RoomInputFor(.18f,ReleaseControlled); while(release.MoveNext()) yield return null;
            var complete=WaitForRoom(()=>session.LocationState.BridgeComplete && !session.IsBridgePractice,3,
                "Releasing the locked bridge did not finish the correction",ReleaseControlled);
            while(complete.MoveNext()) yield return null;
        }

        static IEnumerator BuildLocationLamp(MainWorkshopExperience room,bool boss)
        {
            var session=room.Session;
            for(int step=0;step<7;step++) {
                CheckLampControls(room);
                CheckRetiredLocationTasksAbsent(room);
                Check(session.LampState.Step==step && !session.LampState.Practice.Selected,
                    "The practical lamp waits for tool selection at operation "+step);
                int tool=LampAssemblyAssessment.Tools[step];
                var select=ClickLampTarget(room,tool,step==3); while(select.MoveNext()) yield return null;
                var settle=RoomInputFor(.15f,ReleaseControlled); while(settle.MoveNext()) yield return null;
                Check(session.LampState.Practice.Selected && session.LampState.Step==step,"Selecting a tool earns no lamp operation credit "+step);
                CheckToolRack(room,tool);
                var use=UseControlledOperation(room,tool,step%2==1,true); while(use.MoveNext()) yield return null;
                Check(session.LampState.Step==step+1 && !session.LampState.Lit,"One manually controlled operation advances the lamp with power off "+step);
                CheckPermanentMeterLeads(room); CheckLampWireClearance(room);
                if(boss) Check(session.LocationState.ObjectivesCompleted==step+2 && Mathf.Approximately(room.BossHealth,1-(step+2)/9f),
                    "Boss integrity follows validated practical objective "+(step+2));
                if(step==2 || step==5) {
                    int wire=step==2 ? 0:1;
                    CheckSeatedCopperHook(room,"Prepared wire end "+wire,"Lamp terminal screw "+wire,"Lamp terminal clamp "+wire);
                }
                settle=RoomInputFor(.15f,ReleaseControlled); while(settle.MoveNext()) yield return null;
            }
        }

        static void CheckRetiredLocationTasksAbsent(MainWorkshopExperience room)
        {
            Check(!room.WorkbenchController.OwnsInput,"The retired tool sorting and report interaction cannot capture location-one input");
            Check(!room.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Unknown-state training mock" || t.name=="Red safety tag"),
                "The unknown box and red tag are not instantiated in location one");
            Check(!room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled &&
                (b.name.Contains("Report") || b.name.Contains("Tell") || b.name=="Quarantine" || b.name=="Task card")),
                "The practical route exposes no tell Ohmar, box report, or condition-choice buttons");
        }

        static void CheckVisibleLocationDiagram(MainWorkshopExperience room)
        {
            Canvas.ForceUpdateCanvases();
            var graphic=room.GetComponentsInChildren<MainCircuitDiagram>().Single();
            var renderer=graphic.GetComponent<CanvasRenderer>();
            Check(graphic.isActiveAndEnabled && renderer!=null && !renderer.cull && renderer.materialCount>0 &&
                renderer.GetMaterial(0)!=null && renderer.GetInheritedAlpha()>.5f,
                "The visible circuit diagram has an actual nonculled CanvasRenderer, material and opacity");
            var mesh=renderer.GetMesh();
            Check(mesh!=null && mesh.vertexCount>=400 && mesh.subMeshCount>0 && mesh.GetIndexCount(0)>=600 &&
                mesh.bounds.size.x>100 && mesh.bounds.size.y>60 && mesh.colors32.Any(c=>c.a>200),
                "Battery, switch, bulb and wire symbols generate real visible diagram mesh rather than an empty panel");
            var corners=new Vector3[4]; graphic.rectTransform.GetWorldCorners(corners);
            var viewport=graphic.canvas.rootCanvas.pixelRect;
            Check(corners.All(p=>p.x>=viewport.xMin && p.x<=viewport.xMax && p.y>=viewport.yMin && p.y<=viewport.yMax),
                "The complete rendered circuit diagram fits within the actual Main canvas");
        }

        static void CheckBossIntroductionVisibility(MainWorkshopExperience room)
        {
            var boss=room.transform.Find("Madame Short");
            Check(boss!=null && boss.gameObject.activeInHierarchy,"The supplied Madame Short model is active at mission introduction");
            var renderers=boss.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
            Check(renderers.Length>0,"Madame Short has visible production renderer geometry");
            var bounds=renderers.Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            var projected=Enumerable.Range(0,8).Select(i=>room.ViewCamera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,
                new Vector3((i&1)==0 ? -1:1,(i&2)==0 ? -1:1,(i&4)==0 ? -1:1)))).ToArray();
            Check(projected.Count(p=>p.z>0 && p.x>.01f && p.x<.99f && p.y>.19f && p.y<.9f)>=6,
                "Most Madame Short model bounds fit visibly between the mission header and instruction panel");
            float width=projected.Max(p=>p.x)-projected.Min(p=>p.x),height=projected.Max(p=>p.y)-projected.Min(p=>p.y);
            Check(width>.1f && height>.25f,"The boss introduction shows Madame Short at a readable size rather than a tiny prop");
            var bench=room.transform.Find("Repair workbench").GetComponentsInChildren<Renderer>().Select(r=>r.bounds)
                .Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            var shelf=room.transform.Find("Parts-bin shelf").GetComponentsInChildren<Renderer>().Select(r=>r.bounds)
                .Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            Check(!bounds.Intersects(bench) && bounds.center.z<bench.min.z,
                "Madame Short stands in front beside the bench with its model clear of the table");
            Check(!bounds.Intersects(shelf) && bounds.max.z<shelf.min.z-.015f,
                "Madame Short stands in front of the shelf instead of being buried inside its bins");
        }
    }
}
