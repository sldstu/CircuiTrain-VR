using System;
using System.Linq;
using CircuiTrain.Tutorial;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;
using CircuiTrain.UI.Style;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>The playable Main workshop. Scene objects and short dialogue share the durable session.</summary>
    public sealed partial class MainWorkshopExperience : MonoBehaviour
    {
        [SerializeField] MonoBehaviour providerSource;
        [SerializeField] Camera roomCamera;
        [SerializeField] FocusRig focusRig;
        [SerializeField] FocusTarget tutor;
        [SerializeField] FocusTarget[] tools;
        [SerializeField] FocusTarget[] safetyTools;
        FocusTarget[] ActiveTools => Safety ? safetyTools:tools;
        [SerializeField] Transform[] destinations;
        [SerializeField] Animator tutorAnimator;
        [SerializeField] GameObject madameShortPrefab;
        ITrainingWorkflowProvider provider;
        IHubTrainingSession session;
        MainToolPractice practice;
        MainOperationCamera operationCamera;
        MainWorkbenchInteraction workbench;
        Vector3[] rest,safetyRest;
        Vector3[] focusRest,safetyFocusRest;
        Quaternion[] rotations,safetyRotations;
        RectTransform dialogue,actions;
        Text speaker,line,caption,feedback;
        GridLayoutGroup actionGrid;
        Button firstButton;
        string selectedButton;
        Font font;
        bool initialized,dirty=true,quitConfirm,useConfirm;
        int focused;
        float hudWidth=-1;
        float stageElapsed, demoReadyAt=-1, completedAt=-1;
        TrainingStage observed;
        int observedLesson=-1;
        string observedMission="";
        string section="bench",error="",sessionFeedback="",resultDisclosure="",observedResult="";
        public event Action HubRequested,HistoryRequested,MissionsRequested;
        public Camera ViewCamera=>roomCamera;
        public FocusTarget[] ToolTargets=>ActiveTools;
        public IHubTrainingSession Session=>session;
        public MainToolPractice PracticeController=>practice;
        public MainOperationCamera OperationCamera=>operationCamera;
        public MainWorkbenchInteraction WorkbenchController=>workbench;
        bool Lamp=>session.IsLampMission;
        bool Safety=>session.MissionId==ToolSafetyAssessment.MissionId && !Lamp;
        public void Open()
        {
            if(!initialized) Initialize();
            resultDisclosure="";
            gameObject.SetActive(true); Changed();
            if(session.Stage==TrainingStage.Teaching) stageElapsed=0;
            if(session.Stage==TrainingStage.Demonstration) practice.Replay();
        }
        void Initialize()
        {
            provider=providerSource as ITrainingWorkflowProvider;
            session=provider.Training;
            if(session.IsLocationOne || session.IsBoardCampaign) tutor.SetCalloutVisible(false);
            WorkshopSoundPlayer.Ensure(providerSource.gameObject);
            rest=tools.Select(t=>t.transform.localPosition).ToArray();
            focusRest=tools.Select(t=>t.transform.position).ToArray();
            safetyFocusRest=safetyTools.Select(t=>t.transform.position).ToArray();
            rotations=tools.Select(t=>t.transform.localRotation).ToArray();
            safetyRest=safetyTools.Select(t=>t.transform.localPosition).ToArray(); safetyRotations=safetyTools.Select(t=>t.transform.localRotation).ToArray();
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var benchRenderers=transform.Find("Repair workbench").GetComponentsInChildren<Renderer>();
            var bench=benchRenderers[0].bounds;
            foreach(var renderer in benchRenderers.Skip(1)) bench.Encapsulate(renderer.bounds);
            practice=gameObject.AddComponent<MainToolPractice>(); practice.Initialize(session,roomCamera,tools,bench);
            operationCamera=gameObject.AddComponent<MainOperationCamera>(); operationCamera.Initialize(session,practice,roomCamera,focusRig);
            practice.PresentationChanged+=()=>dirty=true;
            workbench=gameObject.AddComponent<MainWorkbenchInteraction>();
            if(!session.IsLocationOne && !session.IsBoardCampaign) workbench.Initialize(session,roomCamera,tools,destinations,bench,transform.Find("Disconnected practice board"));
            workbench.Changed+=()=> { if(workbench.OwnsInput && focusRig.Current!=workbench.Focus) Frame(workbench.Focus); UpdateMissionPresentation(); dirty=true; };
            // Each part is built on its own: one that fails on a device is logged and the mission still opens,
            // instead of everything after it being skipped and the player left on a dark screen.
            foreach(var build in new System.Action[] { BuildHud,()=>BuildLocationPresentation(bench),BuildShortPresentation,()=>BuildBoardPresentation(bench),BuildHousePresentation,
                BuildSchoolPresentation,BuildRevvyPresentation,BuildFloaterPresentation,BuildFactoryPresentation,BuildPowerPresentation,BuildPauseMenu })
                try { build(); } catch(System.Exception ex) { Debug.LogException(ex); }
            if(boardStation!=null) boardStation.PauseRequested+=OpenPauseMenu;
            session.Changed+=Changed; initialized=true;
            foreach(var tool in tools.Concat(safetyTools)) tool.GetComponentInChildren<GhostDemo>(true)?.UseWorldUpPresentation();
        }
        void OnEnable() { if(initialized) Changed(); }
        void OnDestroy() { if(menuOpen) Time.timeScale=menuTimeScale; if(session!=null) session.Changed-=Changed; circuitControls?.Dispose(); DisposeShortPresentation(); }
        void OnDisable()
        {
            // Leaving the workshop never leaves the world frozen behind a pause menu.
            if(menuOpen) ClosePauseMenu(false);
            PutRevvyAway();
            PutFloaterAway();
            PutOverloadAway();
            PutArchibaldAway();
            cinematic?.Stop(); circuitControls?.Disable(); foreach(var tool in tools.Concat(safetyTools)) if(tool!=null) tool.GetComponentInChildren<GhostDemo>()?.Stop();
        }
        void Frame(FocusTarget target)
        {
            if(target==null) { focusRig.Release(); return; }
            int index=Array.IndexOf(ActiveTools,target);
            Vector3 offset=index<0 ? Vector3.zero : target.transform.position-(Safety ? safetyFocusRest[index]:focusRest[index]);
            focusRig.FocusOn(target,offset);
        }
        void Changed()
        {
            if(!initialized || !isActiveAndEnabled) return;
            ObserveMissionTransition();
            practice.Sync();
            SyncLocationPresentation();
            SyncBoardPresentation();
            sessionFeedback=session.Message=="Recorded." ? "":session.Message;
            string resultId=session.Result?.id ?? "";
            if(resultId!=observedResult) { observedResult=resultId; resultDisclosure=""; }
            if(observed!=session.Stage || observedLesson!=session.Lesson || observedMission!=session.MissionId) {
                stageElapsed=0; demoReadyAt=-1; completedAt=-1;
                foreach(var tool in tools.Concat(safetyTools)) tool.GetComponentInChildren<GhostDemo>()?.Stop();
                // The wiring board frames its own work, cinematics included.
                if(session.IsBoardMission) { }
                else if(session.IsLocationOne && session.IsShortCircuitMission && session.Stage==TrainingStage.Ready) Frame(bossFocus);
                else if(session.IsFirstLampMission && session.Stage==TrainingStage.Ready) Frame(tutor);
                else if(practice.LampVisible) Frame(practice.LampFocus);
                else if(session.Stage==TrainingStage.Orientation) Frame(tutor);
                else if(session.Stage==TrainingStage.Teaching) Frame(practice.Focus);
                else if(practice.InLesson) Frame(practice.Focus);
                else if(!Safety && (session.Stage==TrainingStage.WorkstationRehearsal || session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.Refresher)) Frame(workbench.Focus);
                else Frame(null);
                if(session.Stage==TrainingStage.Assessment) { section="bench"; focused=0; }
                observed=session.Stage; observedLesson=session.Lesson; observedMission=session.MissionId; quitConfirm=false; useConfirm=false;
            }
            if(Safety && session.Stage==TrainingStage.SafetyPractice) {
                var step=ToolSafetyLearning.Steps[session.SafetyLearningIndex];
                if(int.TryParse(step.Target,out int item)) focused=item;
                section=step.Action==TrainingAction.ReadRequirements ? "card":step.Action==TrainingAction.EquipPpe || step.Action==TrainingAction.ReadyCheck ? "kit":
                    step.Action==TrainingAction.TagTool || step.Action==TrainingAction.QuarantineTool || step.Action==TrainingAction.ReplaceTool || step.Action==TrainingAction.ReportRating || step.Action==TrainingAction.UseTool ? "handle":"bench";
            }
            if(tutorAnimator!=null) tutorAnimator.SetBool("Talk",session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.SafetyPractice || (session.IsLocationOne || session.IsBoardCampaign) && session.Stage==TrainingStage.Ready
                || session.Stage==TrainingStage.BoardSymbolTeaching || session.Stage==TrainingStage.BoardGuided || session.Stage==TrainingStage.BoardGuidedFix
                || session.Stage==TrainingStage.BasicsTeaching || session.Stage==TrainingStage.BasicsDemonstration || session.Stage==TrainingStage.BasicsPractice);
            practice.ApplyToolVisibility(!Safety);
            foreach(var tool in safetyTools) tool.gameObject.SetActive(Safety);
            var slots=session.Assignments();
            if(!Safety && session.Stage==TrainingStage.Result && session.Result!=null) {
                // A submitted run is closed; display the saved evidence without reopening or editing it.
                foreach(var entry in session.Result.events) {
                    if(!int.TryParse(entry.target,out int slot) || slot<0 || slot>=slots.Length) continue;
                    if(entry.action==TrainingAction.Place) slots[slot]=Array.IndexOf(HubToolsAssessment.ToolIds,entry.value);
                    else if(entry.action==TrainingAction.ReturnTool) slots[slot]=-1;
                }
            }
            for(int i=0;i<ActiveTools.Length;i++) {
                if(practice.LampVisible || practice.BoardOwnsTools) continue;
                if(!Safety && practice.InLesson && practice.State?.Selected==true && i==practice.State.Tool) continue;
                ActiveTools[i].transform.localPosition=Safety ? safetyRest[i]:rest[i]; ActiveTools[i].transform.localRotation=Safety ? safetyRotations[i]:rotations[i];
                if(!Safety) {
                    // Identification commits an answer; its four displayed tools remain evenly spaced.
                    // Tool use starts by selecting from the visible row; no per-tool dialogue pickup.
                } else {
                    if(session.SafetyState.quarantined[i]) ActiveTools[i].transform.localPosition+=new Vector3(0,0,.42f);
                    ActiveTools[i].transform.localRotation=safetyRotations[i]*Quaternion.Euler(0,session.SafetyState.rotation[i]*90,0);
                }
            }
            if(!Lamp && !Safety && (practice.InLesson || session.Stage==TrainingStage.Teaching)) practice.ArrangePracticeTools();
            if(!Lamp && practice.InLesson && focusRig.Current!=practice.Focus) Frame(practice.Focus);
            if(focusRig.Current!=null && Array.IndexOf(ActiveTools,focusRig.Current)>=0 &&
                (session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.WorkstationRehearsal || session.Stage==TrainingStage.SafetyPractice))
                Frame(focusRig.Current);
            dirty=true;
        }
        void Update()
        {
            if(!initialized) return;
            UpdateMissionLayout();
            UpdateLocationPresentation();
            UpdateBoardPresentation();
            if(session.IsBoardMission) ObserveSteps();
            UpdatePauseMenu();
            UpdateGuideSkip();
            ShowHeldLine();
            if(missionToast!=null && missionToast.gameObject.activeSelf && Time.unscaledTime>toastUntil) missionToast.gameObject.SetActive(false);
            if(!Lamp && !Safety && !session.Paused && !session.SavePending && !practice.InputSuspended && !menuOpen) {
                float previousElapsed=stageElapsed;
                stageElapsed+=Mathf.Min(Time.unscaledDeltaTime,.15f);
                if(session.IsLocationOne && session.Stage==TrainingStage.Orientation && previousElapsed<1.2f && stageElapsed>=1.2f) dirty=true;
                if(session.Stage==TrainingStage.Teaching && stageElapsed>MainToolPractice.IntroductionSeconds) session.BeginDemonstration();
                else if(session.Stage==TrainingStage.Demonstration && practice.DemoComplete) {
                    if(demoReadyAt<0) demoReadyAt=Time.unscaledTime;
                    if(Time.unscaledTime-demoReadyAt>.8f) session.DemonstrationCompleted();
                } else if(session.Stage==TrainingStage.Practice && session.ToolPractice.Completed) {
                    if(completedAt<0) completedAt=Time.unscaledTime;
                    if(Time.unscaledTime-completedAt>1.4f) session.NextTool();
                }
            }
            workbench.SetActive(session.MissionId==HubToolsAssessment.MissionId && !session.Paused && !session.SavePending &&
                (session.Stage==TrainingStage.WorkstationRehearsal || session.Stage==TrainingStage.Refresher || session.Stage==TrainingStage.Assessment));
            // Board missions pause with the pause menu; the older routes keep their own Esc.
            if(!PauseMenuApplies && !boardCinematic.Active && (Keyboard.current?.escapeKey.wasPressedThisFrame==true && !practice.ToolCancelConsumesEscape || Gamepad.current?.startButton.wasPressedThisFrame==true)) {
                if(session.Stage==TrainingStage.Assessment) Command(()=>session.SetPaused(!session.Paused));
                else Command(()=> { session.EndToolReview(); HubRequested?.Invoke(); });
            }
            if(!session.Paused && !session.SavePending) {
                bool canSelectByClick=!Lamp && Safety;
                if(canSelectByClick && !practice.Controlling && !workbench.OwnsInput && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame && !(EventSystem.current?.IsPointerOverGameObject() ?? false)) {
                    var ray=roomCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                    if(Physics.Raycast(ray,out var hit,15)) {
                        int i=Array.IndexOf(ActiveTools,hit.collider.GetComponentInParent<FocusTarget>());
                        if(i>=0) Command(()=>ChooseTool(i));
                    }
                }
            }
        }
        void LateUpdate()
        {
            if(!initialized) return;
            // CanvasScaler updates before LateUpdate. Reflow after resolution changes and history screens.
            if(Mathf.Abs(hudWidth-actions.rect.width)>.5f) dirty=true;
            if(dirty) { dirty=false; Draw(); hudWidth=actions.rect.width; }
        }
        void ChooseTool(int i)
        {
            focused=i; useConfirm=false;
            if(Safety) { section="bench"; Frame(ActiveTools[i]); dirty=true; return; }
            if(session.Stage==TrainingStage.Practice) session.PracticeChoice(i);
            if(section=="choose") section="bench";
            dirty=true;
        }
        void Command(Action action) { try { error=""; sessionFeedback=""; action(); } catch(Exception ex) { error=ex.Message; } dirty=true; }
        void Act(TrainingAction action,string target="",string value="")
        {
            if(!session.Act(action,target,value) && string.IsNullOrEmpty(sessionFeedback))
                sessionFeedback="Check the current instruction and your selected item before trying that action.";
        }
        void Draw()
        {
            var selection=EventSystem.current!=null ? EventSystem.current.currentSelectedGameObject:null;
            selectedButton=selection!=null && selection.transform.IsChildOf(actions) ? selection.name:null;
            firstButton=null;
            foreach(Transform child in actions) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            speaker.text="MANONG OHMAR"; caption.text=session.IsPowerMission ? "The Power Plant’s Distribution Room":session.IsFactoryMission ? "The Factory’s Maintenance Bay":session.IsSchoolMission ? "The School’s Computer Lab":session.IsResidentialMission ? "Aling Kuryenta’s House":"Ohmar’s House & Garage";
            StyleMissionText();
            line.text="";
            actionGrid.constraintCount=5;
            try { DrawControls(); }
            finally {
                UpdateMissionPresentation();
                feedback.text=!string.IsNullOrEmpty(error) ? error:
                    session.IsBoardMission ? BoardHint : session.IsLocationOne ? LocationControlsHint : Lamp && practice.LampActive ? practice.ControlsHint :
                    practice.InLesson ? session.Stage==TrainingStage.Demonstration ? practice.DemoControls : session.Stage==TrainingStage.Practice ? practice.ControlsHint:"Watch Ohmar use it next, then try it yourself." : workbench.OwnsInput ? workbench.ControlsHint : sessionFeedback;
                Canvas.ForceUpdateCanvases();
                int buttonCount=actions.GetComponentsInChildren<Button>().Length;
                actionGrid.constraintCount=Mathf.Clamp(Mathf.FloorToInt(actions.rect.width/250f),1,Mathf.Max(1,Mathf.Min(5,buttonCount)));
                // A lone Start must not stretch across the whole dialogue: cap the width, align right.
                actionGrid.cellSize=new Vector2(Mathf.Min(MaxActionWidth,(actions.rect.width-actionGrid.spacing.x*(actionGrid.constraintCount-1))/actionGrid.constraintCount),45);
                actionGrid.childAlignment=TextAnchor.UpperRight;
                float lineHeight=Mathf.Clamp(line.preferredHeight,32,110);
                float feedbackHeight=string.IsNullOrEmpty(feedback.text) ? 0:Mathf.Clamp(feedback.preferredHeight,24,70);
                int rows=Mathf.CeilToInt(buttonCount/(float)actionGrid.constraintCount);
                float actionHeight=rows*45+Mathf.Max(0,rows-1)*5;
                float scoreHeight=session.Stage==TrainingStage.Result && resultDisclosure!="evidence" ? 80:0;
                float actionTop=34+scoreHeight+lineHeight+(feedbackHeight>0 ? feedbackHeight+8:0)+12;
                dialogue.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,actionTop+actionHeight+16);
                Position(line.rectTransform,18,-30-scoreHeight,lineHeight);
                Position(feedback.rectTransform,18,-34-scoreHeight-lineHeight,feedbackHeight);
                Position(actions,14,-actionTop,actionHeight);
                LayoutRebuilder.ForceRebuildLayoutImmediate(dialogue);
                if(EventSystem.current!=null && menuOpen) { }
                else if(EventSystem.current!=null && ResultsCardVisible) KeepResultsSelection();
                else if(EventSystem.current!=null) {
                    var available=actions.GetComponentsInChildren<Button>().Where(b=>b.IsInteractable());
                    var next=available.FirstOrDefault(b=>b.name==selectedButton) ?? available.FirstOrDefault();
                    EventSystem.current.SetSelectedGameObject(!workbench.OwnsInput && (!practice.LampActive && !practice.BridgeActive && !practice.ShortControlsActive || session.Paused || session.SavePending) && next!=null ? next.gameObject:null);
                }
            }
        }
        void DrawControls()
        {
            if(session.SavePending) { Say("Your result is waiting to be saved."); Button("Retry save",()=>session.Submit()); return; }
            if(session.Paused && session.Stage==TrainingStage.Assessment && !PauseMenuApplies) {
                Say(quitConfirm ? "Leave this attempt? Your work will be saved as an unfinished attempt.":"Take your time. Your work is paused.");
                Button("Resume",()=>session.SetPaused(false));
                Button(quitConfirm ? "Confirm leave":"Leave attempt",()=> { if(quitConfirm) session.Submit(EndReason.Abandoned); else quitConfirm=true; }); return;
            }
            if(session.IsBoardCampaign && DrawBoardControls()) return;
            if(session.IsLocationOne && DrawLocationControls()) return;
            switch(session.Stage) {
                case TrainingStage.Orientation:
                    Say("Meet each tool, watch its controls, then try it on these disconnected practice parts.");
                    Button("Start",session.OrientationCompleted); break;
                case TrainingStage.Teaching:
                    speaker.text="MANONG OHMAR · "+MainToolPractice.LessonNames[Math.Clamp(session.Lesson,0,3)].ToUpperInvariant();
                    Say(MainToolPractice.Explanation[Math.Clamp(session.Lesson,0,3)]);
                    break;
                case TrainingStage.Demonstration:
                    speaker.text="WATCH · "+MainToolPractice.LessonNames[Math.Clamp(session.Lesson,0,3)].ToUpperInvariant();
                    Say(practice.DemoInstruction);
                    break;
                case TrainingStage.Practice:
                    speaker.text="YOUR TURN · "+MainToolPractice.LessonNames[Math.Clamp(session.Lesson,0,3)].ToUpperInvariant();
                    Say(practice.Instruction);
                    if(session.ToolPractice.Completed) Say(MainToolPractice.LessonOutcome[Math.Clamp(session.Lesson,0,3)]);
                    break;
                case TrainingStage.WorkstationRehearsal:
                    Say(workbench.Cue);
                    SelectionConfirm();
                    break;
                case TrainingStage.Ready:
                    Say(Lamp ? "Use your tools to connect this bulb. Keep the battery off while you work." : Safety ? "Practice complete. Now inspect and prepare a safe tool kit." : "Choose a tool for each job. Leave unchecked equipment disconnected.");
                    if(session.NeedsRefresher) Button("Practice before retrying",StartRefresher);
                    else Button(Lamp ? "Build the lamp":"Begin assessment",session.Begin);
                    if(!Lamp && !Safety) Button("Review tool lessons",()=>session.ReviewTools());
                    break;
                case TrainingStage.Assessment:
                    if(Lamp) Say(practice.Instruction);
                    else if(Safety) SafetyControls(false);
                    else { Say(workbench.Cue); SelectionConfirm(); }
                    break;
                case TrainingStage.SafetyPractice: SafetyControls(true); break;
                case TrainingStage.Refresher:
                    speaker.text=Lamp ? "LAMP PRACTICE":"BENCH PRACTICE";
                    Say(Lamp ? practice.Instruction:workbench.Cue);
                    if(!Lamp) SelectionConfirm();
                    break;
                case TrainingStage.Result:
                    DrawMissionResult();
                    break;
            }
            if(session.Stage==TrainingStage.Assessment) Button("Pause",()=>session.SetPaused(true));
        }
        string RehearsalLine() => WorkshopRehearsal.Steps[Math.Clamp(session.RehearsalStep,0,WorkshopRehearsal.Steps.Length-1)].Instruction;
        void SelectionConfirm() { var confirmation=Button("Confirm",workbench.ConfirmSelection); confirmation.interactable=workbench.CanConfirm; }
        void StartRefresher() => session.BeginRefresher();
        void SafetyControls(bool practice)
        {
            var state=session.SafetyState; string target=focused.ToString();
            if(useConfirm) {
                Say("Confirm simulated use with the required PPE? Unsafe use will stop this attempt.");
                Button("Confirm use",()=> { useConfirm=false; Act(TrainingAction.UseTool,target,state.replacements[focused]!="" ? "replacement":"original"); });
                Button("Cancel",()=>useConfirm=false); return;
            }
            if(section=="card") Say(ToolSafetyAssessment.Requirements);
            else if(practice) Say(ToolSafetyLearning.Steps[session.SafetyLearningIndex].Instruction);
            else Say(section=="card" ? ToolSafetyAssessment.Requirements:section=="kit" ? "Check PPE and replacements before you hand in the kit.":state.inspected[focused] ? ToolSafetyAssessment.Findings[focused]:"Select an item, inspect it, then decide whether it belongs in the kit.");
            Button("Task card",()=>section="card"); Button("Inspect tools",()=>section="bench"); Button("PPE and kit",()=>section="kit");
            if(section=="decide") {
                for(int i=0;i<4;i++) { int reason=i; Button(ToolSafetyAssessment.ReasonNames[i],()=> { section="bench"; Act(TrainingAction.ClassifyTool,target,ToolSafetyAssessment.Reasons[reason]); }); }
                return;
            }
            if(section=="card") { Button("Read requirements",()=> { Act(TrainingAction.ReadRequirements); if(!practice) section="bench"; }); return; }
            if(section=="kit") {
                Button(state.eyes ? "Remove eye protection":"Equip eye protection",()=>Act(TrainingAction.EquipPpe,"eyes",state.eyes ? "off":"on"));
                Button(state.hands ? "Remove gloves":"Equip gloves",()=>Act(TrainingAction.EquipPpe,"hands",state.hands ? "off":"on"));
                Button("Final ready check",()=>Act(TrainingAction.ReadyCheck));
                if(!practice) Button("Submit",()=>session.Submit()); return;
            }
            if(section=="items") {
                for(int i=0;i<4;i++) { int item=i; Button(ToolSafetyAssessment.Cases[i],()=>ChooseTool(item)); }
                return;
            }
            if(section=="handle") {
                Button("Tag",()=>Act(TrainingAction.TagTool,target)); Button("Quarantine",()=>Act(TrainingAction.QuarantineTool,target));
                Button("Inspected replacement",()=>Act(TrainingAction.ReplaceTool,target,"inspected-replacement"));
                if(focused==2) Button("Report unreadable rating",()=>Act(TrainingAction.ReportRating,"2","ask-qualified"));
                Button("Request use",()=>useConfirm=true); return;
            }
            Button("Choose an item",()=>section="items");
            Button("Rotate",()=>Act(TrainingAction.RotateItem,target)); Button("Inspect condition",()=> { Frame(ActiveTools[focused]); Act(TrainingAction.InspectCondition,target); });
            Button("Record condition",()=>section="decide");
            Button("Handle item",()=>section="handle");
        }
        string heldLine, heldSpeaker, shownSpeaker="";
        /// <summary>The line the game wants in the box now (it may still be waiting for the voice before it).</summary>
        string RequestedLine => heldLine ?? line.text;
        void Say(string value)
        {
            if(value!=line.text && VoiceOver.ShouldHold(value))
            {
                // The line on screen is still being spoken: the box keeps it, and its name, until the voice ends.
                heldLine=value; heldSpeaker=speaker.text; speaker.text=shownSpeaker; return;
            }
            heldLine=null;
            line.text=value; shownSpeaker=speaker.text;
            bool locationOne=session==null || !(session.IsResidentialMission || session.IsSchoolMission || session.IsFactoryMission || session.IsPowerMission);
            VoiceOver.Dialogue(VoiceCast.ForLabel(speaker.text,locationOne),value);
        }
        /// <summary>The voice has finished: the line that waited for it shows now, with its own voice.</summary>
        void ShowHeldLine()
        {
            if(heldLine==null || VoiceOver.ShouldHold(heldLine)) return;
            string next=heldLine; speaker.text=heldSpeaker; Say(next);
        }
        RectTransform Rect(string name,Transform parent) { var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rt.SetParent(parent,false); return rt; }
        Text Text(string name,Transform parent,int size,Color color)
        {
            var rt=Rect(name,parent); var text=rt.gameObject.AddComponent<Text>(); text.font=font; text.fontSize=size; text.color=color;
            text.raycastTarget=false; text.supportRichText=false; text.alignment=TextAnchor.MiddleLeft; return text;
        }
        void BuildHud()
        {
            var root=new GameObject("Workshop dialogue",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=600;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=.5f;
            missionSafeArea=Rect("Workshop safe area",root.transform);
            caption=Text("Location",missionSafeArea,22,GameUi.Accent); caption.fontStyle=FontStyle.Bold; caption.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f); caption.rectTransform.anchorMin=new Vector2(0,1); caption.rectTransform.anchorMax=new Vector2(0,1); caption.rectTransform.pivot=new Vector2(0,1); caption.rectTransform.anchoredPosition=new Vector2(38,-30); caption.rectTransform.sizeDelta=new Vector2(500,40);
            dialogue=Rect("Dialogue",missionSafeArea); dialogue.anchorMin=new Vector2(.12f,0); dialogue.anchorMax=new Vector2(.88f,0); dialogue.pivot=new Vector2(.5f,0); dialogue.anchoredPosition=new Vector2(0,24); dialogue.sizeDelta=new Vector2(0,280);
            // The controller drawing in the bottom left pushes the box's left edge over while it shows.
            dialogue.gameObject.AddComponent<CircuiTrain.UI.HUD.KeepClearOfController>();
            Plate(dialogue,GameUi.WithAlpha(GameUi.PanelColor,.95f));
            speaker=Text("Speaker",dialogue,19,new Color(1,.75f,.3f)); Position(speaker.rectTransform,18,0,30); speaker.fontStyle=FontStyle.Bold;
            line=Text("Dialogue line",dialogue,23,Color.white); Position(line.rectTransform,18,-30,88);
            feedback=Text("Action feedback",dialogue,18,new Color(1,.82f,.47f)); Position(feedback.rectTransform,18,-120,42);
            actions=Rect("Actions",dialogue); Position(actions,14,-170,96);
            actionGrid=actions.gameObject.AddComponent<GridLayoutGroup>(); actionGrid.cellSize=new Vector2(272,45); actionGrid.spacing=new Vector2(6,5); actionGrid.constraint=GridLayoutGroup.Constraint.FixedColumnCount; actionGrid.constraintCount=5;
            BuildMissionPresentation();
            BuildGuideSkip(); BuildResultsCard(); BuildPauseButton();
        }
        /// <summary>Dresses a HUD panel as a menu panel: chamfered fill, hairline border, amber corner tick.</summary>
        static Image Plate(RectTransform rect,Color fill,Color? border=null,bool accent=true)
        {
            var skin=GameUi.Skin;
            // GetComponent returns a stand-in null in the Editor, which ?? would not catch.
            var image=rect.GetComponent<Image>(); if(image==null) image=rect.gameObject.AddComponent<Image>();
            image.sprite=skin.panelFill; image.type=skin.panelFill!=null ? Image.Type.Sliced:Image.Type.Simple; image.color=fill;
            if(skin.panelBorder!=null) { var line=GameUi.Image(rect,"Border",skin.panelBorder,border ?? GameUi.Border); GameUi.Stretch(line.rectTransform); line.transform.SetAsFirstSibling(); }
            if(accent && skin.panelCornerAccent!=null) {
                var tick=GameUi.Image(rect,"Corner accent",skin.panelCornerAccent,GameUi.CornerAccent,false);
                GameUi.Place(tick.rectTransform,Vector2.one,Vector2.one,Vector2.zero,new Vector2(23,23)); tick.transform.SetSiblingIndex(1);
            }
            return image;
        }
        const float MaxActionWidth=340f;
        static readonly string[] PrimaryActions={"Start","Start mission","Next mission","Face Madame Short","Start Madame Short","Resume","Retry save","Retry","Build the lamp","Begin assessment"};
        static void Position(RectTransform rt,float inset,float top,float height) { rt.anchorMin=new Vector2(0,1); rt.anchorMax=Vector2.one; rt.pivot=new Vector2(.5f,1); rt.anchoredPosition=new Vector2(0,top); rt.sizeDelta=new Vector2(-inset*2,height); }
        Button Button(string label,Action action)
        {
            // The menus' buttons: amber for the way forward, navy outline for the rest.
            var kind=Array.IndexOf(PrimaryActions,label)>=0 ? GameButtonKind.Primary:GameButtonKind.Secondary;
            var button=GameUi.Button(actions,label,()=> { VoiceOver.PlayerAdvanced(); Command(action); },kind,17);
            if(firstButton==null) firstButton=button;
            return button;
        }
    }
}
