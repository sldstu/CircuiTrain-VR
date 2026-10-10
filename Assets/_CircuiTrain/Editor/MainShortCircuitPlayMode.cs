using System;
using System.Collections;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        // This opt-in walkthrough uses Main's rendered controls and real Input System events.
        // Presentation is observed; no demonstration or completion method is called by the test.
        static IEnumerator ExerciseShortCircuitLocation(MainWorkshopExperience room,ProductionTrainingProvider provider)
        {
            var session=room.Session;
            Check(room.gameObject.scene.path==TrainingShellMigration.MainPath,"The three workshop missions run in the actual authored Main scene");
            Check(session.IsFirstLampMission && session.Stage==TrainingStage.Ready,"A fresh learner reaches Workshop lamp before teaching or the boss");
            Check(provider.GetAllMissions().Count==11 && provider.History().Length==0 && session.Snapshot==null,
                "The eleven-part production catalog opens without an invented score");
            Check(room.MissionTitle=="LOCATION 1 · WORKSHOP LAMP" && !room.BossVisible && !room.BossPortraitVisible,
                "The first task has an ordinary mission title and no Madame Short or miniature");
            Check(room.ToolTargets.All(t=>!t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled && r.gameObject.activeInHierarchy)) && !room.PracticeController.ToolRailVisible,
                "Ohmar introduces the first job before the tools appear");
            Check(provider.GetLockState(LocationOneAssessment.IntroMissionId)==MissionLockState.Locked && provider.GetLockState(ShortCircuitAssessment.MissionId)==MissionLockState.Locked,
                "Fresh learners cannot skip the first task or the required fault teaching");
            CheckRetiredLocationTasksAbsent(room); CheckOrdinaryShortMissionText(room);
            gamepad=InputSystem.AddDevice<Gamepad>(); mouse=InputSystem.AddDevice<Mouse>(); selectionKeyboard=InputSystem.AddDevice<Keyboard>();
            var input=RoomInputFor(1.3f,ReleaseControlled); while(input.MoveNext()) yield return null;
            var mentor=room.transform.Find("Manong Ohmar").GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            var mentorPoint=room.ViewCamera.WorldToViewportPoint(mentor.center+Vector3.up*.3f);
            Check(mentorPoint.z>0 && mentorPoint.x>.05f && mentorPoint.x<.95f && mentorPoint.y>.15f && mentorPoint.y<.96f,
                "The first welcome frames Ohmar visibly in the Game view");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortWorkshopOpening.png"); yield return null;
            var audio=CheckMainAudio(); while(audio.MoveNext()) yield return null;
            audio=CheckUiSoundConsistency(room); while(audio.MoveNext()) yield return null;
            RoomClick("Start mission"); yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.Snapshot.missionId==LocationOneAssessment.FirstMissionId && session.Snapshot.contentVersion==LocationOneAssessment.FirstVersion,
                "The first practical task creates its own new assessment identity without teaching answers");
            input=RoomInputFor(.3f,ReleaseControlled); while(input.MoveNext()) yield return null;
            var action=UseLocationBridge(room,false); while(action.MoveNext()) yield return null;
            action=BuildMainLamp(room,false); while(action.MoveNext()) yield return null;
            action=ClickLampTarget(room,4,true); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed && session.FirstLampComplete,
                "Player-operated bridge, wire, screws, meter and switch save the initial Workshop lamp result");
            Check(provider.Result.ObjectivesCompleted==9 && provider.Result.ObjectivesTotal==9 && !room.BossVisible,
                "The first saved result reports its actual nine operations with no boss");
            CheckShortResult(room,true,true); ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortWorkshopResult.png"); yield return null;
            RoomClick("Next mission"); yield return null;
            Check(session.MissionId==LocationOneAssessment.IntroMissionId && session.Stage==TrainingStage.Orientation && provider.History().Length==1,
                "The first result continues directly to Tools and circuit basics without relabelling its score");
            input=RoomInputFor(1.3f,ReleaseControlled); while(input.MoveNext()) yield return null;
            RoomClick("Start"); yield return null;
            action=UseControlledLessons(room); while(action.MoveNext()) yield return null;
            action=UseShortSymbols(room); while(action.MoveNext()) yield return null;
            bool sawGrip=false,sawCarry=false,sawLock=false;
            float bridgeStart=Time.realtimeSinceStartup;
            while(session.Stage==TrainingStage.BridgeDemonstration && Time.realtimeSinceStartup-bridgeStart<35) {
                var state=room.PracticeController.State; sawGrip|=state?.Grip>.8f; sawCarry|=state?.X>.5f; sawLock|=state?.PlacedLocked==true;
                ReleaseControlled(); yield return null;
            }
            Check(session.Stage==TrainingStage.BridgePractice && sawGrip && sawCarry && sawLock && !session.LocationState.BridgeComplete,
                "The pliers demonstration visibly grips, carries and locks without granting player credit");
            action=UseLocationBridge(room,false); while(action.MoveNext()) yield return null;
            action=BuildMainLamp(room,false); while(action.MoveNext()) yield return null;
            action=ClickLampTarget(room,4,true); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.ShortCircuitTeaching && !session.IntroductionComplete,
                "The guided bulb leads into new short-circuit teaching instead of prematurely unlocking the boss");
            bool sawPath=false,sawContact=false,sawTrip=false,sawSupply=false,sawRepair=false;
            int lastShot=-1; float demonstrationStart=Time.realtimeSinceStartup;
            while(session.Stage==TrainingStage.ShortCircuitTeaching && Time.realtimeSinceStartup-demonstrationStart<45) {
                var cinema=room.ShortCinematic; var practice=room.PracticeController;
                sawPath|=practice.FaultPathVisible;
                sawContact|=cinema.Shot==1 && practice.ShortDemonstrationVisible;
                sawTrip|=cinema.Shot==2 && !practice.LampIsLit;
                sawSupply|=cinema.Shot==3 && cinema.Caption.Contains("Disconnect");
                sawRepair|=(cinema.Shot==5 || cinema.Shot==6) && (cinema.Caption.Contains("contact") || cinema.Caption.Contains("Check") || cinema.Caption.Contains("check"));
                if(cinema.Shot!=lastShot && (cinema.Shot==1 || cinema.Shot==3 || cinema.Shot==5 || cinema.Shot==6)) {
                    float shotStart=cinema.Shot==1 ? 4:cinema.Shot==3 ? 12:cinema.Shot==5 ? 20:25;
                    if(cinema.Elapsed-shotStart>=(cinema.Shot==1 ? 2.5f:.8f)) {
                        lastShot=cinema.Shot;
                        ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortDemonstrationShot"+lastShot+".png"); yield return null;
                    }
                }
                ReleaseControlled(); yield return null;
            }
            Check(session.Stage==TrainingStage.ShortCircuitPractice && room.ShortCinematic.Elapsed>=32 && sawPath && sawContact && sawTrip && sawSupply && sawRepair,
                "The animated close-ups show contact, current shortcut, trip, source isolation and repair at a readable pace");
            Check(!session.IntroductionComplete && !session.ShortState.SourceDisconnected && !session.ShortState.Complete && provider.History().Length==1,
                "Watching the fault cinematic grants no repair evidence, score or final-boss unlock");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortFaultPractice.png"); yield return null;
            action=PerformShortRepair(room,false); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.IntroductionComplete && session.IntroductionComplete && provider.History().Length==1,
                "Successful manual source, meter, diagnosis, pliers and repair check complete unscored current preparation");
            Check(provider.GetLockState(ShortCircuitAssessment.MissionId)==MissionLockState.Unlocked,
                "Observed current fault practice unlocks the final Madame Short encounter");
            CheckOrdinaryShortMissionText(room); ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortIntroductionComplete.png"); yield return null;
            RoomClick("Start Madame Short"); yield return null;
            Check(session.IsShortCircuitMission && session.Stage==TrainingStage.Ready && room.BossVisible && room.BossPortraitVisible && room.PlayerHealth==1 && room.BossHealth==1,
                "The final mission alone presents Madame Short, animated miniature and opposing full HP");
            input=RoomInputFor(1.3f,ReleaseControlled); while(input.MoveNext()) yield return null;
            CheckVisibleLocationDiagram(room); CheckBossIntroductionVisibility(room); CheckShortHpLayout(room);
            Check(room.BossPerformance.RiggedJointCount>=8 && room.BossPerformance.UsesAuthoredController,
                "Madame Short uses her authored reaction controller on the supplied rig");
            CheckShortAnimationEvidence();
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortBossReady.png"); yield return null;
            action=ObserveShortEntrance(room,"MainShortMenacingEntrance"); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.Snapshot.missionId==ShortCircuitAssessment.MissionId && session.Snapshot.contentVersion==ShortCircuitAssessment.Version,
                "The menacing entrance finishes before one new final challenge attempt is created");
            action=UseShortIsolationMeter(room,false); while(action.MoveNext()) yield return null;
            // Deliberately operate the actual rocker before isolation; protection and safety evidence must respond.
            action=ChooseShortPart(room,6,true); while(action.MoveNext()) yield return null;
            Check(session.ShortState.ProtectionTripped && session.ShortState.SafetyViolations==1 && Mathf.Approximately(room.PlayerHealth,.8f) && !session.ShortState.SourceDisconnected && !room.PracticeController.LampIsLit,
                "Powering the real shorted trainer trips protection, leaves the supply unisolated and removes 20 player HP");
            Check(room.BossPerformance.CurrentReaction==BossReaction.Laugh && room.BossPerformance.LastSoundReaction==BossReaction.Laugh,
                "The observed unsafe switch action triggers Madame Short's laugh and matching character cue");
            Check(room.transform.Find("Madame Short portrait actor").GetComponent<MadameShortPerformance>().CurrentReaction==BossReaction.Laugh,
                "The actual miniature mirrors the boss's mistake reaction");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortMistakeTrip.png"); yield return null;
            action=CreateShortFaultWithStripper(room); while(action.MoveNext()) yield return null;
            RoomClick("Pause"); yield return null; RoomClick("Leave attempt"); yield return null; RoomClick("Confirm leave"); yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Failed && session.Result.failedGates.Any(g=>g.id=="SHORT-UNSAFE-ENERGIZATION"),
                "Leaving the tripped attempt preserves the actual unsafe-action gate and independent failed result");
            Check(provider.History().Length==2,"The initial lamp and faulty final challenge retain separate saved attempts");
            CheckShortResult(room,false,false); ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortFailedResult.png"); yield return null;
            action=ObserveShortEntrance(room,"MainShortRetryEntrance","Retry"); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.ShortState.PlayerHealth01==1 && session.ShortState.BossHealth01==1,
                "A deliberate retry resets the fixture and HP without changing the saved failed record");
            action=PerformShortRepair(room,true); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.missionId==ShortCircuitAssessment.MissionId && session.Result.contentVersion==ShortCircuitAssessment.Version &&
                session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed && session.Result.failedGates.Length==0 && session.ShortState.Complete,
                "The fully observed safe correction saves a 100-point Competent final boss result");
            Check(provider.Result.ObjectivesCompleted==6 && provider.Result.ObjectivesTotal==6 && provider.Result.FinalIntegrity01==1 && room.BossHealth==0 && room.PlayerHealth==1,
                "Six verified objectives finish the lamp with Madame defeated and the player's safety reserve intact");
            Check(room.BossPerformance.CurrentReaction==BossReaction.Defeat,"Safe final completion plays the boss defeat reaction");
            Check(provider.History().Length==3 && provider.History().Count(a=>a.missionId==LocationOneAssessment.FirstMissionId)==1 && provider.History().Count(a=>a.missionId==ShortCircuitAssessment.MissionId)==2,
                "Initial lamp, failed boss and safe boss remain three independent immutable results");
            CheckShortResult(room,true,false); CheckRetiredLocationTasksAbsent(room); CheckOrdinaryShortMissionText(room);
            var bossAnimator=room.transform.Find("Madame Short").GetComponentInChildren<Animator>(true);
            var portraitCamera=room.GetComponentsInChildren<Camera>(true).Single(c=>c.name=="Miniature character camera");
            float defeatAt=room.BossPerformance.ReactionTime;
            Check(bossAnimator.speed>0 && portraitCamera.enabled,"Saved result keeps the boss animator and live portrait camera running");
            input=RoomInputFor(.6f,ReleaseControlled); while(input.MoveNext()) yield return null;
            Check(room.BossPerformance.CurrentReaction==BossReaction.Defeat && room.BossPerformance.ReactionTime>defeatAt+.4f && bossAnimator.speed>0 && portraitCamera.enabled,
                "The defeat performance advances visibly after the saved result instead of inheriting paused animation");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortBossComplete.png"); yield return null;
            string completedAttempt=session.Result.id;
            action=ObserveShortEntrance(room,"MainShortReplayEntrance","Replay"); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Assessment && session.ShortState.PlayerHealth01==1 && session.ShortState.BossHealth01==1 &&
                room.BossPerformance.CurrentReaction!=BossReaction.Defeat && provider.History().Length==3,
                "Replay resets both HP bars and the defeated actor before a fresh assessment without changing saved outcomes");
            action=PerformShortRepair(room,true); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.id!=completedAttempt && session.Result.score==100 && session.Result.outcome==AttemptOutcome.Passed &&
                provider.History().Length==4 && provider.History().Single(a=>a.id==completedAttempt).score==100,
                "A fully operated replay saves its own 100-point result while the original success remains immutable");
            CheckShortResult(room,true,false);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortBossReplayComplete.png"); yield return null;
            var expected=provider.History();
            using(var teacher=new TrainingRepository(Path.Combine(Application.temporaryCachePath,"MainShortSmoke",Guid.NewGuid().ToString("N"),"teacher.db"))) {
                teacher.SetupInstructor("internal",TrainingJson.Hash("internal"),"123456"); var student=teacher.AddStudent("INTERNAL-SHORT-LOCATION",true);
                string transfer=provider.Export(); teacher.Import(transfer,student.id); teacher.Import(transfer,student.id);
                Check(teacher.StudentHistory(student.id).Select(JsonUtility.ToJson).SequenceEqual(expected.Select(JsonUtility.ToJson)),
                    "Real Main's original three outcomes and completed replay transfer exactly with no duplicate instructor records");
            }
            File.AppendAllText(Report,"Internal account: "+provider.Account?.username+"\nGenerated learner: "+session.Learner.alias+"\nThree-part workshop: first lamp, current manual teaching, animated fault close-ups, protected trip and safe Madame Short completion.\n");
        }

        static IEnumerator UseShortSymbols(MainWorkshopExperience room)
        {
            for(int symbol=0;symbol<4;symbol++) {
                var wait=WaitForRoom(()=>room.Session.Stage==TrainingStage.SymbolPractice,14,"Current symbol demonstration did not finish",ReleaseControlled);
                while(wait.MoveNext()) yield return null;
                Check(room.Session.LocationSymbolIndex==symbol && room.DiagramVisible && room.PracticeController.SymbolGuideVisible,
                    "Symbol "+symbol+" is paired with the visible physical trainer part");
                CheckVisibleLocationDiagram(room);
                for(int guard=0;room.SelectedCircuitPart!=symbol && guard<4;guard++) {
                    var step=LocationPartStep(); while(step.MoveNext()) yield return null;
                }
                Check(room.SelectedCircuitPart==symbol,"Controller chooses the physical symbol match "+symbol);
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortSymbol"+symbol+".png"); yield return null;
                var confirm=LocationPartConfirm(); while(confirm.MoveNext()) yield return null;
                Check(room.Session.LocationSymbolIndex==symbol+1,"Confirm advances exactly one physical symbol pairing");
            }
        }

        static IEnumerator ChooseShortPart(MainWorkshopExperience room,int target,bool worldClick=false)
        {
            var p=room.PracticeController;
            var input=RoomInputFor(.2f,()=> { ReleaseControlled(); InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(5,5)}); });
            while(input.MoveNext()) yield return null;
            if(worldClick) {
                Action point=()=> { Release(); AimMouse(room,p.ShortTargetPosition(target)); };
                input=WaitForRoom(()=>p.ShortFocusedTarget==target,4,"Pointer did not select the visible short-circuit part "+target,point);
                while(input.MoveNext()) yield return null;
                input=RoomInputFor(.12f,()=> { Release(); AimMouse(room,p.ShortTargetPosition(target),true); }); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,point); while(input.MoveNext()) yield return null;
            } else {
                for(int guard=0;p.ShortFocusedTarget!=target && guard<7;guard++) {
                    input=RoomInputFor(.11f,()=>Press(GamepadButton.DpadRight)); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.12f,ReleaseControlled); while(input.MoveNext()) yield return null;
                }
                Check(p.ShortFocusedTarget==target,"D-pad selects the actual short-circuit tool or part "+target);
                input=RoomInputFor(.12f,()=>Press(GamepadButton.South)); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
            }
        }

        static IEnumerator UseShortIsolationMeter(MainWorkshopExperience room,bool expectIsolated=true)
        {
            var session=room.Session; var p=room.PracticeController;
            var input=ChooseShortPart(room,1); while(input.MoveNext()) yield return null;
            Check(p.State.Selected && p.State.Controlled && !session.ShortState.IsolationVerified,"The isolated supply still requires controlled meter contacts and explicit activation");
            input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
            input=ChooseMeterControl(room,1); while(input.MoveNext()) yield return null;
            input=MoveControlled(room,0,0,false); while(input.MoveNext()) yield return null;
            input=ConfirmControlled(room,false); while(input.MoveNext()) yield return null;
            Check(p.State.BlackAttached && !p.State.RedAttached && !session.ShortState.IsolationVerified,"Black contact alone cannot verify the disconnected supply");
            input=ChooseMeterControl(room,2); while(input.MoveNext()) yield return null;
            input=MoveControlled(room,.65f,0,true); while(input.MoveNext()) yield return null;
            input=ConfirmControlled(room,true); while(input.MoveNext()) yield return null;
            Check(p.State.BlackAttached && p.State.RedAttached && !session.ShortState.IsolationVerified,"Both supply clips wait for deliberate meter activation");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortIsolationMeter.png"); yield return null;
            input=ChooseMeterControl(room,0); while(input.MoveNext()) yield return null;
            input=WaitForRoom(()=>expectIsolated ? session.ShortState.IsolationVerified:!p.State.Selected && !p.ControlledMeterVisible,
                3,expectIsolated ? "Controlled meter activation did not verify the simulated disconnected supply":"Rejected connected-supply check left the meter selected or visible",ReleaseControlled);
            while(input.MoveNext()) yield return null;
            if(!expectIsolated) Check(!session.ShortState.SourceDisconnected && !session.ShortState.IsolationVerified && !p.State.Selected && !p.ControlledMeterVisible,
                "Checking the connected supply cannot prove isolation and exits meter control so another physical part remains selectable");
        }

        static IEnumerator PerformShortRepair(MainWorkshopExperience room,bool boss)
        {
            var session=room.Session;
            var input=RoomInputFor(.5f,ReleaseControlled); while(input.MoveNext()) yield return null;
            var action=ChooseShortPart(room,4,true); while(action.MoveNext()) yield return null;
            Check(session.ShortState.SourceDisconnected && !session.ShortState.IsolationVerified,"Removing the actual supply plug still requires its isolation check");
            action=UseShortIsolationMeter(room); while(action.MoveNext()) yield return null;
            Check(session.ShortState.Isolated && !session.ShortState.FaultIdentified,"Checking the supply leaves physical fault diagnosis to the player");
            action=ChooseShortPart(room,5,true); while(action.MoveNext()) yield return null;
            Check(session.ShortState.Diagnosed && !session.ShortState.Location.BridgeComplete,"The player identifies the visible unwanted connection before repairing it");
            if(boss) Check(Mathf.Approximately(room.BossHealth,2f/3) && room.PlayerHealth==1,"Verified isolation and diagnosis remove one boss milestone without player damage");
            action=UseLocationBridge(room,false); while(action.MoveNext()) yield return null;
            Check(session.ShortState.RepairVerified && session.ShortState.Fault==ShortCircuitFault.None,"Held grip, carry, separate lock and release physically remove the fault");
            for(int step=session.LampState.Step;step<7;step++) {
                int tool=LampAssemblyAssessment.Tools[step];
                CheckLampControls(room); action=ChooseShortPart(room,tool); while(action.MoveNext()) yield return null;
                action=RoomInputFor(.15f,ReleaseControlled); while(action.MoveNext()) yield return null;
                Check(session.LampState.Practice.Selected && session.LampState.Step==step,"Choosing a final-repair tool grants no automatic operation "+step);
                action=UseControlledOperation(room,tool,step%2==1,true); while(action.MoveNext()) yield return null;
                Check(session.LampState.Step==step+1 && !session.ShortState.Lit,"One physical repair operation completes while the supply stays disconnected "+step);
            }
            Check(session.ShortState.Checked && session.ShortState.SourceDisconnected && !session.ShortState.Complete,"A completed repair check waits for deliberate source reconnection and switch-on");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortCheckedRepair"+(boss ? "Boss":"Practice")+".png"); yield return null;
            action=ChooseShortPart(room,4,true); while(action.MoveNext()) yield return null;
            Check(!session.ShortState.SourceDisconnected && !session.ShortState.Complete,"Reconnecting the checked supply does not automatically operate the lamp switch");
            action=ChooseShortPart(room,6,true); while(action.MoveNext()) yield return null;
            Check(session.ShortState.Complete && room.PracticeController.LampIsLit,"The actual final switch lights the safely checked lamp");
        }

        static IEnumerator CreateShortFaultWithStripper(MainWorkshopExperience room)
        {
            var session=room.Session; var p=room.PracticeController;
            var input=ChooseShortPart(room,4,true); while(input.MoveNext()) yield return null;
            input=UseShortIsolationMeter(room); while(input.MoveNext()) yield return null;
            input=ChooseShortPart(room,5,true); while(input.MoveNext()) yield return null;
            input=UseLocationBridge(room,false); while(input.MoveNext()) yield return null;
            Check(session.ShortState.RepairVerified && session.ShortState.Fault==ShortCircuitFault.None,
                "The failed trial isolates and removes its original bridge before the player creates a new fault");
            input=ChooseShortPart(room,3); while(input.MoveNext()) yield return null;
            Check(p.State.Tool==3 && p.State.Selected && session.LampState.Step==0,
                "The actual wire stripper is selected for the unpowered repair wire");
            input=MoveControlled(room,0,0,false); while(input.MoveNext()) yield return null;
            input=RoomInputFor(.16f,()=>ControlledInput(room,0,0,false,true)); while(input.MoveNext()) yield return null;
            Check(p.State.Grip>.8f && p.State.Engaged,"A held trigger physically closes the stripper jaws on the wire");
            input=MoveControlled(room,0,.82f,false,true); while(input.MoveNext()) yield return null;
            Check(p.State.Y>.70f && p.State.Grip>.8f && session.ShortState.FaultsCreated==0 && session.ShortState.Fault==ShortCircuitFault.None,
                "A long held pull creates no committed circuit fault until the separate lock action");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortOverStripBeforeLock.png"); yield return null;
            input=ConfirmControlled(room,false,true); while(input.MoveNext()) yield return null;
            input=RoomInputFor(.2f,ReleaseControlled); while(input.MoveNext()) yield return null;
            Check(session.ShortState.FaultsCreated==1 && session.ShortState.Fault==ShortCircuitFault.ExposedContact && !session.ShortState.RepairVerified && Mathf.Approximately(room.PlayerHealth,.7f),
                "Committing excessive stripping leaves exposed copper, invalidates the repair and removes ten additional player HP");
            Check(room.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Unwanted exposed copper contact").gameObject.activeInHierarchy &&
                room.BossPerformance.CurrentReaction==BossReaction.Laugh && room.BossPerformance.LastSoundReaction==BossReaction.Laugh,
                "The new physical copper contact is visible and Madame laughs at the player's actual committed mistake");
            Check(session.ShortState.SafetyViolations==1 && session.ShortState.SourceDisconnected,
                "The protected trip remains in evidence while the new wire fault stays safely disconnected");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainShortPlayerCreatedFault.png"); yield return null;
        }

        static IEnumerator ObserveShortEntrance(MainWorkshopExperience room,string capture,string control="Start mission")
        {
            var actor=room.transform.Find("Madame Short").GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.enabled);
            var before=new Mesh(); actor.BakeMesh(before); var vertices=before.vertices;
            RoomClick(control); yield return null;
            Check(room.CinematicActive && room.ShortCinematic.Entrance && room.Session.Stage==TrainingStage.Ready && room.Session.Snapshot==null,
                "The skippable menacing cinematic precedes scoring and cannot complete objectives");
            Check(room.PlayerHealth==1 && room.BossHealth==1 && room.BossPerformance.CurrentReaction==BossReaction.Entrance &&
                room.transform.Find("Madame Short portrait actor").GetComponent<MadameShortPerformance>().CurrentReaction==BossReaction.Entrance,
                "Start, retry and replay restore full HP and both entrance performances before any attempt begins");
            float start=Time.realtimeSinceStartup; bool sawCharacter=false,sawMoved=false; int shot=-1;
            while(room.CinematicActive && Time.realtimeSinceStartup-start<18) {
                if(room.ShortCinematic.Shot==1 && shot!=1) {
                    shot=1; sawCharacter=true; ScreenCapture.CaptureScreenshot("Docs/Validation/"+capture+".png"); yield return null;
                }
                var pose=new Mesh(); actor.BakeMesh(pose); var moved=pose.vertices;
                sawMoved|=moved.Length==vertices.Length && moved.Where((v,i)=>Vector3.Distance(v,vertices[i])>.00002f).Any();
                UnityEngine.Object.Destroy(pose); ReleaseControlled(); yield return null;
            }
            UnityEngine.Object.Destroy(before);
            Check(Time.realtimeSinceStartup-start>=8.5f && sawCharacter && sawMoved,
                "The short entrance visibly frames the menacing character and deforms her rig throughout the authored shots");
        }

        static void CheckShortHpLayout(MainWorkshopExperience room)
        {
            var player=room.GetComponentsInChildren<Text>().Single(t=>t.name=="Your HP").rectTransform;
            var enemy=room.GetComponentsInChildren<Text>().Single(t=>t.name=="Boss name").rectTransform;
            var miniature=room.GetComponentsInChildren<RawImage>().Single(t=>t.name=="Miniature Madame Short");
            Canvas.ForceUpdateCanvases();
            Check(player.position.x<Screen.width*.5f && enemy.position.x>Screen.width*.5f && enemy.position.y>miniature.rectTransform.position.y,
                "Player HP occupies the top left opposite Madame's top-right HP above her live miniature");
            Check(miniature.texture is RenderTexture texture && texture.IsCreated() && texture.width>=256,
                "The miniature renders the actual animated character instead of a static placeholder");
            var portrait=room.transform.Find("Madame Short portrait actor").GetComponent<MadameShortPerformance>();
            Check(portrait.UsesAuthoredController && !portrait.Audible,"The miniature uses the same authored rig motion without duplicating character audio");
            var rendered=(RenderTexture)miniature.texture; var previous=RenderTexture.active;
            var pixels=new Texture2D(rendered.width,rendered.height,TextureFormat.RGB24,false);
            try {
                RenderTexture.active=rendered; pixels.ReadPixels(new Rect(0,0,rendered.width,rendered.height),0,0); pixels.Apply();
                var background=pixels.GetPixel(0,0);
                Check(pixels.GetPixels().Count(c=>Mathf.Abs(c.r-background.r)+Mathf.Abs(c.g-background.g)+Mathf.Abs(c.b-background.b)>.08f)>300,
                    "The live portrait contains visible character pixels beyond its background");
            } finally { RenderTexture.active=previous; UnityEngine.Object.Destroy(pixels); }
        }

        [Serializable] sealed class MainShortAnimationClip
        {
            public string reaction;
            public float seconds,maximumMeshDisplacement;
            public int jointBindings;
        }
        [Serializable] sealed class MainShortAnimationReport
        {
            public int boundJoints;
            public bool distinctSkeletalPerformances;
            public float minimumPairwiseMeshDifference;
            public MainShortAnimationClip[] clips;
        }
        static void CheckShortAnimationEvidence()
        {
            const string path="Docs/Validation/MadameShortAnimation.json";
            Check(File.Exists(path),"Boss animation authoring produces its actual mesh verification report");
            var report=JsonUtility.FromJson<MainShortAnimationReport>(File.ReadAllText(path));
            Check(report.boundJoints>=8 && report.distinctSkeletalPerformances && report.minimumPairwiseMeshDifference>0 && report.clips.Length==6,
                "The six authored boss reactions have distinct measured skeletal mesh poses");
            Check(report.clips.Select(c=>c.reaction).OrderBy(s=>s).SequenceEqual(Enum.GetNames(typeof(BossReaction)).OrderBy(s=>s)) &&
                report.clips.All(c=>c.seconds>0 && c.maximumMeshDisplacement>0 && c.jointBindings>=8),
                "Entrance, idle, laugh, hurt, anger and defeat each move the supplied skinned character");
        }

        static void CheckShortResult(MainWorkshopExperience room,bool passed,bool nextEnabled)
        {
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled).ToArray();
            Check(buttons.Length==4 && RoomHasControl(room,passed ? "Replay":"Retry") && RoomHasControl(room,"Back to missions") && RoomHasControl(room,"Details"),
                "The saved workshop result stays compact with four result controls");
            Check(buttons.Single(b=>b.name=="Next mission").interactable==nextEnabled && room.MissionPhase=="SAVED RESULT" && room.ResultScore==room.Session.Result.score.ToString("0.#")+" / 100",
                "The actual saved score and continuation match this mission's independent result");
            CheckMissionHudBounds(room); CheckRoomBounds(room);
        }

        static void CheckOrdinaryShortMissionText(MainWorkshopExperience room)
        {
            Check(room.GetComponentsInChildren<Text>().All(t=>t.text.IndexOf("pretest",StringComparison.OrdinalIgnoreCase)<0 && t.text.IndexOf("posttest",StringComparison.OrdinalIgnoreCase)<0 &&
                t.text.IndexOf("pre-test",StringComparison.OrdinalIgnoreCase)<0 && t.text.IndexOf("post-test",StringComparison.OrdinalIgnoreCase)<0),
                "Player UI uses ordinary mission names without research assessment labels");
        }
    }
}
