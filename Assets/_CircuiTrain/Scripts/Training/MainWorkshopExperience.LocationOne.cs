using System;
using System.Linq;
using CircuiTrain.Tutorial;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    public sealed partial class MainWorkshopExperience
    {
        RectTransform diagramPanel,bossStatus;
        MainCircuitDiagram diagram;
        Text diagramTitle,bossLabel;
        Image bossHealth;
        GameObject madameShort;
        Animator bossAnimator;
        FocusTarget bossFocus;
        InputActionMap circuitControls;
        InputAction circuitNext,circuitPrevious,circuitConfirm,circuitPointer;
        int selectedPart,lastBossObjectives=-1;
        Vector2 lastSymbolPointer;
        bool symbolArmed;
        public bool BossVisible => madameShort!=null && madameShort.activeInHierarchy;
        public bool DiagramVisible => diagramPanel!=null && diagramPanel.gameObject.activeInHierarchy;
        public int SelectedCircuitPart => selectedPart;
        public float BossHealth => session.IsShortCircuitMission ? session.ShortState.BossHealth01:session.LocationState.BossHealth01;
        static readonly string[] SymbolExplanation={
            "Battery: the long line is positive. This pack supplies the trainer.",
            "Switch: a break in the line. This rocker opens or closes the path.",
            "Bulb: a circle with a cross. It lights when the path is complete.",
            "Wire: a line joins the parts. Follow the path from battery to bulb."
        };
        string LocationControlsHint => session.Stage==TrainingStage.SymbolPractice ? "Choose part: arrows / stick / point · Confirm: click / Enter / A":
            session.Stage==TrainingStage.SymbolTeaching ? "Watch the blue symbol and its matching part.":
            session.Stage==TrainingStage.BridgeDemonstration ? practice.DemoControls:
            practice.InLesson ? session.Stage==TrainingStage.Demonstration ? practice.DemoControls:session.Stage==TrainingStage.Teaching ? "Watch, then try it yourself.":practice.ControlsHint:"";

        void BuildLocationPresentation(Bounds bench)
        {
            diagramPanel=Rect("Lamp circuit diagram",missionSafeArea);
            diagramPanel.anchorMin=diagramPanel.anchorMax=new Vector2(0,1); diagramPanel.pivot=new Vector2(0,1);
            diagramPanel.anchoredPosition=new Vector2(30,-124); diagramPanel.sizeDelta=new Vector2(330,195);
            Plate(diagramPanel,GameUi.WithAlpha(GameUi.PanelColor,.95f));
            diagramTitle=Text("Diagram title",diagramPanel,19,GameUi.Accent); diagramTitle.fontStyle=FontStyle.Bold;
            Position(diagramTitle.rectTransform,12,-5,28); diagramTitle.alignment=TextAnchor.MiddleCenter;
            var graphic=Rect("One lamp path",diagramPanel); graphic.anchorMin=Vector2.zero; graphic.anchorMax=Vector2.one;
            graphic.offsetMin=new Vector2(16,14); graphic.offsetMax=new Vector2(-16,-44);
            diagram=graphic.gameObject.AddComponent<MainCircuitDiagram>(); diagram.raycastTarget=false;
            diagramPanel.GetComponent<Image>().raycastTarget=false; diagramPanel.gameObject.SetActive(false);
            bossStatus=Rect("Madame Short integrity",missionSafeArea);
            bossStatus.anchorMin=bossStatus.anchorMax=new Vector2(1,1); bossStatus.pivot=new Vector2(1,1);
            bossStatus.anchoredPosition=new Vector2(-30,-116); bossStatus.sizeDelta=new Vector2(285,64);
            StatusPanel(bossStatus,GameUi.Purple,true,out bossLabel,out bossValue,out bossHealth);
            bossLabel.color=GameUi.PurpleBright;
            bossStatus.gameObject.SetActive(false);
            if(madameShortPrefab!=null) {
                madameShort=Instantiate(madameShortPrefab,transform); madameShort.name="Madame Short";
                madameShort.transform.position=new Vector3(bench.max.x+.52f,transform.Find("Manong Ohmar").position.y,bench.min.z-.65f);
                madameShort.transform.rotation=Quaternion.Euler(0,180,0);
                bossAnimator=madameShort.GetComponentInChildren<Animator>(); madameShort.SetActive(false);
            }
            var focus=new GameObject("Madame Short and lamp focus"); focus.transform.SetParent(transform,false);
            var lampCentre=new Vector3(bench.center.x+.13f,bench.max.y+.20f,bench.center.z-.08f);
            var bossCentre=madameShort==null ? lampCentre+Vector3.right:madameShort.GetComponentsInChildren<Renderer>(true)
                .Select(r=>r.bounds).Aggregate((a,b)=> { a.Encapsulate(b); return a; }).center;
            focus.transform.position=Vector3.Lerp(lampCentre,bossCentre,.5f);
            var pose=new GameObject("Boss introduction camera").transform; pose.SetParent(focus.transform,false);
            pose.position=focus.transform.position+new Vector3(0,1.15f,-3.2f); pose.LookAt(focus.transform.position);
            bossFocus=focus.AddComponent<FocusTarget>(); bossFocus.Configure("Madame Short",pose,Vector3.zero,false);
            circuitControls=new InputActionMap("CircuitSymbols");
            circuitNext=circuitControls.AddAction("NextPart",InputActionType.Button,"<Keyboard>/rightArrow");
            circuitNext.AddBinding("<Keyboard>/upArrow"); circuitNext.AddBinding("<Gamepad>/dpad/right"); circuitNext.AddBinding("<Gamepad>/dpad/up");
            circuitNext.AddBinding("<Gamepad>/leftStick/right"); circuitNext.AddBinding("<Gamepad>/leftStick/up");
            circuitPrevious=circuitControls.AddAction("PreviousPart",InputActionType.Button,"<Keyboard>/leftArrow");
            circuitPrevious.AddBinding("<Keyboard>/downArrow"); circuitPrevious.AddBinding("<Gamepad>/dpad/left"); circuitPrevious.AddBinding("<Gamepad>/dpad/down");
            circuitPrevious.AddBinding("<Gamepad>/leftStick/left"); circuitPrevious.AddBinding("<Gamepad>/leftStick/down");
            circuitConfirm=circuitControls.AddAction("MatchPart",InputActionType.Button,"<Mouse>/leftButton");
            circuitConfirm.AddBinding("<Keyboard>/enter"); circuitConfirm.AddBinding("<Gamepad>/buttonSouth");
            circuitPointer=circuitControls.AddAction("Pointer",InputActionType.PassThrough,"<Mouse>/position");
        }
        void SyncLocationPresentation()
        {
            bool symbols=session.IsLocationOne && (session.Stage==TrainingStage.SymbolTeaching || session.Stage==TrainingStage.SymbolPractice);
            if(symbols && session.Stage==TrainingStage.SymbolPractice && observed!=session.Stage) { selectedPart=(session.LocationSymbolIndex+1)%4; symbolArmed=false; }
            if(symbols && session.Stage==TrainingStage.SymbolPractice) circuitControls.Enable(); else circuitControls.Disable();
            bool boss=session.IsShortCircuitMission;
            if(madameShort!=null) madameShort.SetActive(boss);
            bossStatus.gameObject.SetActive(boss);
            SyncShortPresentation();
            diagramPanel.gameObject.SetActive(symbols || !practice.Controlling && !CinematicActive && (boss && session.Stage!=TrainingStage.Result || session.IsLocationOne && (session.Stage==TrainingStage.GuidedLamp || session.IsFirstLampMission && session.Stage==TrainingStage.Assessment)));
            // Remove the retired fixture, job slips and unknown box from the active workshop.
            if(session.IsLocationOne || session.IsBoardCampaign) {
                foreach(var name in new[]{"Disconnected practice board","Overhead tool selection and safety target"}) {
                    var obsolete=transform.Find(name); if(obsolete!=null) obsolete.gameObject.SetActive(false);
                }
                foreach(var destination in destinations) if(destination!=null) destination.gameObject.SetActive(false);
                workbench.SetActive(false);
            }
        }
        void UpdateLocationPresentation()
        {
            if(!session.IsLocationOne) { practice.ShowCircuitPart(0,false); return; }
            bool show=session.Stage==TrainingStage.SymbolTeaching;
            bool use=session.Stage==TrainingStage.SymbolPractice;
            diagram.Highlight(show || use ? session.LocationSymbolIndex:-1);
            diagramTitle.text=show || use ? MainToolPractice.CircuitParts[session.LocationSymbolIndex].ToUpperInvariant()+" SYMBOL":"BATTERY → SWITCH → BULB";
            practice.ShowCircuitPart(show ? session.LocationSymbolIndex:selectedPart,show || use);
            if(session.MissionId==LocationOneAssessment.BossMissionId) {
                var state=session.LocationState;
                bossLabel.text="MADAME SHORT · "+state.ObjectivesCompleted+" / 9";
                bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
                if(state.ObjectivesCompleted!=lastBossObjectives) {
                    if(lastBossObjectives>=0 && state.ObjectivesCompleted>lastBossObjectives && bossAnimator!=null)
                        bossAnimator.SetTrigger(state.Complete ? "Resolved":"React");
                    lastBossObjectives=state.ObjectivesCompleted;
                }
            }
            UpdateShortPresentation();
            if(session.Paused || practice.InputSuspended || session.SavePending) return;
            if(show) {
                if(stageElapsed>=6) Command(session.LocationSymbolDemonstrated);
                return;
            }
            if(session.Stage==TrainingStage.BridgeDemonstration && practice.DemoComplete) {
                if(demoReadyAt<0) demoReadyAt=Time.unscaledTime;
                if(Time.unscaledTime-demoReadyAt>.8f) Command(session.BridgeDemonstrationCompleted);
            }
            if(!use) return;
            if(!symbolArmed) { if(!circuitConfirm.IsPressed()) symbolArmed=true; return; }
            bool changed=false;
            if(circuitNext.WasPressedThisFrame() || circuitPrevious.WasPressedThisFrame()) {
                selectedPart=(selectedPart+(circuitNext.WasPressedThisFrame() ? 1:3))%4; changed=true;
            }
            var point=circuitPointer.ReadValue<Vector2>();
            if((point-lastSymbolPointer).sqrMagnitude>1 && !(EventSystem.current?.IsPointerOverGameObject() ?? false)) {
                float nearest=120*120; int next=selectedPart;
                for(int i=0;i<4;i++) {
                    var projected=roomCamera.WorldToScreenPoint(practice.CircuitPartPosition(i));
                    float distance=((Vector2)projected-point).sqrMagnitude;
                    if(projected.z>0 && distance<nearest) { nearest=distance; next=i; }
                }
                if(next!=selectedPart) { selectedPart=next; changed=true; }
            }
            lastSymbolPointer=point;
            if(changed) { WorkshopSoundPlayer.Play(WorkshopCue.Select); dirty=true; }
            if(circuitConfirm.WasPressedThisFrame()) {
                bool accepted=session.ConfirmLocationSymbol(selectedPart);
                WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Done:WorkshopCue.Error); symbolArmed=false; dirty=true;
            }
        }
        bool DrawLocationControls()
        {
            if(cinematic.Active) {
                speaker.text=cinematic.Entrance ? "MADAME SHORT":"MANONG OHMAR · WATCH THE CONNECTION"; Say(cinematic.Caption);
                if(cinematic.Entrance) Button("Skip introduction",cinematic.SkipEntrance);
                return true;
            }
            switch(session.Stage) {
                case TrainingStage.Orientation:
                    Say("We'll learn the tools and symbols, build one lamp, then face Madame Short.");
                    Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1.2f; return true;
                case TrainingStage.SymbolTeaching:
                    speaker.text="MANONG OHMAR · WATCH THE SYMBOL"; Say(SymbolExplanation[session.LocationSymbolIndex]); return true;
                case TrainingStage.SymbolPractice:
                    speaker.text="YOUR TURN · FIND THE PART";
                    Say("Find the "+MainToolPractice.CircuitParts[session.LocationSymbolIndex].ToLowerInvariant()+" on the trainer. Confirm the highlighted part."); return true;
                case TrainingStage.BridgeDemonstration:
                    speaker.text="WATCH · REMOVE THE BRIDGE"; Say(practice.DemoInstruction); return true;
                case TrainingStage.BridgePractice:
                    speaker.text="YOUR TURN · REMOVE THE BRIDGE"; Say(practice.Instruction); return true;
                case TrainingStage.GuidedLamp:
                    speaker.text="YOUR TURN · BUILD THE LAMP"; Say(practice.Instruction); return true;
                case TrainingStage.ShortCircuitTeaching:
                    speaker.text="WATCH · THE SHORT CIRCUIT"; Say(cinematic.Caption); return true;
                case TrainingStage.ShortCircuitPractice:
                    speaker.text="YOUR TURN · MAKE THE CIRCUIT SAFE"; Say(session.ShortState.Cue); return true;
                case TrainingStage.IntroductionComplete:
                    speaker.text="INTRODUCTION COMPLETE"; Say("Tools and symbols practised. You're ready for Madame Short.");
                    Button("Start Madame Short",()=>session.SelectMission(ShortCircuitAssessment.MissionId));
                    Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                case TrainingStage.Ready:
                    Say(session.IsFirstLampMission ? "Show me your workshop skills. Remove the unwanted contact, connect and check this lamp.":"Madame Short thrives on bad connections. Find the fault, repair it and restore the lamp safely.");
                    Button(session.NeedsRefresher ? "Practice before retrying":"Start mission",()=> { if(session.IsShortCircuitMission) StartShortBoss(); else if(session.NeedsRefresher) StartRefresher(); else session.Begin(); }); return true;
                case TrainingStage.Assessment:
                case TrainingStage.Refresher:
                    speaker.text=session.Stage==TrainingStage.Refresher ? "RETRY PRACTICE":"MISSION TASK"; Say(session.IsShortCircuitMission && !practice.Controlling ? session.ShortState.Cue:practice.Instruction);
                    if(session.Stage==TrainingStage.Assessment) Button("Pause",()=>session.SetPaused(true)); return true;
                case TrainingStage.Result: DrawMissionResult(); return true;
                default: return false;
            }
        }
    }
}
