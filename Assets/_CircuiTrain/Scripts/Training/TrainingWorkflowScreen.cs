using System;
using System.IO;
using System.Linq;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>Internal desktop slice. All commands go through the UI provider contract.</summary>
    public sealed partial class TrainingWorkflowScreen : MonoBehaviour
    {
        [SerializeField] MonoBehaviour providerSource;
        [SerializeField] UIStyleKit style;
        [SerializeField] bool interactiveWorkshop;
        [SerializeField] GameObject ohmarPrefab;
        [SerializeField] HubToolVisualSet toolVisuals;
        ITrainingWorkflowProvider provider;
        IHubTrainingSession session;
        RectTransform content;
        Font font;
        string page = "roles", notice = "", alias = "", pin = "", setupCode = "", transferPath = "";
        string importJson, studentId, disclosure = "";
        string taskTab = "tools";
        ImportPreview preview;
        int job, question;
        bool dirty = true, consent, confirmQuit, showPreparation;
        readonly int[] practiceSafety = { -1, -1, -1, -1 };
        Button firstButton;
        GameObject lastSelection;
        InputAction backAction;
        TrainingStage observedStage;
        HubToolPresentation toolPresentation;
        HubWorkshopInteraction workstation;
        HubSafetyPresentation safetyPresentation;
        public event Action HubRequested;
        public event Action AccessRequested;
        public event Action WorkshopRequested;
        public string Page => page;
        public void OpenHistoryFromShell() => Go("history");

        public void OpenFromShell(bool workshop)
        {
            Go(workshop ? "workshop" : provider?.InstructorUnlocked==true ? "roster":"instructor");
        }

        void SelectLearner(string id)
        {
            session.SelectProfile(id);
            Go("workshop");
            HubRequested?.Invoke();
        }

        void Start()
        {
            provider = providerSource as ITrainingWorkflowProvider;
            session = provider?.Training;
            font = style != null && style.BodyFont != null ? style.BodyFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (session != null) { observedStage=session.Stage; session.Changed += Changed; }
            if(session != null && string.IsNullOrEmpty(provider.StartupError) && WorkshopRequested==null) {
                toolPresentation=gameObject.AddComponent<HubToolPresentation>();
                if(interactiveWorkshop) toolPresentation.ConfigureWorkshop();
                toolPresentation.ConfigureVisuals(toolVisuals);
                toolPresentation.Initialize(session);
                safetyPresentation=gameObject.AddComponent<HubSafetyPresentation>();
                safetyPresentation.Initialize(session,ohmarPrefab);
                if(interactiveWorkshop) {
                    workstation=gameObject.AddComponent<HubWorkshopInteraction>();
                    workstation.Initialize(session,toolPresentation);
                    workstation.Changed+=WorkstationChanged;
                    if(ohmarPrefab!=null) {
                        var tutor=Instantiate(ohmarPrefab,toolPresentation.DisplayRoot);
                        tutor.name="Manong Ohmar - workshop tutor";
                        tutor.transform.localPosition=new Vector3(-2.3f,-1.6f,.4f);
                        tutor.transform.localRotation=Quaternion.Euler(0,180,0);
                        tutor.AddComponent<HubWorkshopTutor>().Initialize(session,tutor.GetComponentInChildren<Animator>());
                    }
                }
            }
            backAction=new InputAction("TrainingBack",InputActionType.Button);
            backAction.AddBinding("<Keyboard>/escape");
            backAction.AddBinding("<Gamepad>/buttonEast");
            backAction.AddBinding("<Gamepad>/start");
            backAction.AddBinding("<Gamepad>/select");
            backAction.performed+=Back;
            backAction.Enable();
            var root = GetComponent<RectTransform>();
            var scroll = gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var viewport = Rect("Viewport", root);
            Stretch(viewport, 24);
            viewport.gameObject.AddComponent<Image>().color = style != null ? style.Ground : new Color(.02f,.03f,.06f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0,1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f,1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24,24,24,24); layout.spacing = 10;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
        }
        void OnEnable() { backAction?.Enable(); dirty=true; }
        void OnDisable()
        {
            backAction?.Disable();
            toolPresentation?.SetVisible(false);
            safetyPresentation?.SetVisible(false);
            workstation?.SetVisible(false);
        }
        void OnDestroy()
        {
            if(session != null) session.Changed -= Changed;
            if(workstation!=null) workstation.Changed-=WorkstationChanged;
            backAction?.Dispose();
        }
        void Changed()
        {
            if(session!=null && session.MissionId==ToolSafetyAssessment.MissionId) {
                confirmSafetyUse=null;
                if(session.Stage==TrainingStage.SafetyPractice) {
                    var next=ToolSafetyLearning.Steps[session.SafetyLearningIndex];
                    if(int.TryParse(next.Target,out int item)) safetyCase=item;
                    safetyTab=next.Action==TrainingAction.ReadRequirements ? "brief":next.Action==TrainingAction.EquipPpe || next.Action==TrainingAction.ReadyCheck ? "kit":"inspect";
                    safetyPresentation?.Focus(safetyCase);
                }
            }
            if(session!=null && session.SelectedJob>=0) job=session.SelectedJob;
            if(session!=null && observedStage!=session.Stage) {
                observedStage=session.Stage;
                notice=""; disclosure=""; confirmQuit=false;
                if(session.Stage==TrainingStage.Assessment) { taskTab="tools"; safetyTab="brief"; safetyCase=0; }
            }
            dirty = true;
        }
        void WorkstationChanged()
        {
            if(workstation.Commands.SelectedJob>=0) job=workstation.Commands.SelectedJob;
            dirty=true;
        }
        void Back(InputAction.CallbackContext context)
        {
            if(session==null || !string.IsNullOrEmpty(provider.StartupError)) return;
            // Let the input field cancel its own edit without also leaving the page.
            var selected=EventSystem.current!=null ? EventSystem.current.currentSelectedGameObject : null;
            var field=selected!=null ? selected.GetComponent<InputField>() : null;
            if(field!=null && field.isFocused) return;
            Command(()=> {
                if(page=="workshop" && session.Stage==TrainingStage.Assessment) {
                    if(session.SavePending) { notice="Retry saving the frozen result before leaving this attempt."; return; }
                    if(confirmQuit) { confirmQuit=false; return; }
                    session.SetPaused(!session.Paused);
                    return;
                }
                switch(page) {
                    case "profiles": case "instructor": if(AccessRequested!=null) AccessRequested.Invoke(); else Go("roles"); break;
                case "workshop":
                    if(HubRequested!=null) HubRequested.Invoke(); else Go("profiles");
                    break;
                    case "history": Go("workshop"); break;
                    case "student": case "import": preview=null; importJson=null; Go("roster"); break;
                    case "roster": provider.LogoutInstructor(); if(AccessRequested!=null) AccessRequested.Invoke(); else Go("roles"); break;
                }
            });
        }
        void LateUpdate()
        {
            if(content==null) return;
            if(dirty) { dirty=false; Draw(); }
            var selected=EventSystem.current?.currentSelectedGameObject;
            if(selected!=null && selected!=lastSelection && selected.transform.IsChildOf(content)) {
                Canvas.ForceUpdateCanvases();
                var scroll=GetComponent<ScrollRect>();
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,selected.transform);
                var visible=scroll.viewport.rect;
                float offset=bounds.max.y>visible.yMax ? visible.yMax-bounds.max.y : bounds.min.y<visible.yMin ? visible.yMin-bounds.min.y : 0;
                content.anchoredPosition+=new Vector2(0,offset);
            }
            lastSelection=selected;
        }
        void Go(string destination) { if(destination=="workshop" && WorkshopRequested!=null) { WorkshopRequested.Invoke(); return; } page=destination; notice=""; disclosure=""; confirmQuit=false; showPreparation=false; dirty=true; }
        void Command(Action command)
        {
            try { command(); }
            catch(Exception ex) { notice=ex.Message; Debug.LogWarning("Training: " + ex.Message); }
            dirty=true;
        }
        void Draw()
        {
            bool safetyMission=session?.MissionId==ToolSafetyAssessment.MissionId;
            toolPresentation?.SetVisible(page=="workshop" && !safetyMission);
            workstation?.SetVisible(page=="workshop" && !safetyMission);
            safetyPresentation?.SetVisible(page=="workshop" && safetyMission);
            // Unity's destroyed objects are not CLR null; ?.name can throw after a screen
            // rebuild or a scripting reload leaves EventSystem pointing at a removed button.
            var selectedObject=EventSystem.current!=null ? EventSystem.current.currentSelectedGameObject : null;
            string selectedName=selectedObject!=null ? selectedObject.name : null;
            float scrollPosition=GetComponent<ScrollRect>().verticalNormalizedPosition;
            // Disable old controls immediately; Destroy completes at the end of the frame.
            foreach(Transform child in content) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            firstButton=null;
            // The learner's progress page draws its own header.
            if(WorkshopRequested!=null) { if(page!="history") Label(page=="instructor" ? "INSTRUCTOR ACCESS":"INSTRUCTOR PROGRESS",30); }
            else { Label("CIRCUITRAIN  /  TOOL WORKSHOP", 30); Label("Internal development slice · Draft training content · Desktop/controller navigation", 16); }
            if(provider==null || session==null || !string.IsNullOrEmpty(provider.StartupError)) {
                Label(provider?.StartupError ?? "Assign a training workflow provider before playing."); return;
            }
            if(!string.IsNullOrEmpty(notice)) Label(notice);
            switch(page) {
                case "roles": Roles(); break;
                case "profiles": Profiles(); break;
                case "workshop": Workshop(); break;
                case "history": if(WorkshopRequested!=null) LearnerHistory(); else History(provider.History(), false); break;
                case "instructor": Instructor(); break;
                case "roster": Roster(); break;
                case "student": History(provider.StudentHistory(studentId), true); break;
                case "import": Import(); break;
            }
            var retained=content.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==selectedName);
            if(firstButton!=null && EventSystem.current!=null && (workstation==null || !workstation.OwnsNavigation)) EventSystem.current.SetSelectedGameObject((retained ?? firstButton).gameObject);
            GetComponent<ScrollRect>().verticalNormalizedPosition=retained!=null ? scrollPosition : 1;
        }
        void Roles()
        {
            Label("Choose your local role. Profiles and progress stay on this installation until you export them.");
            Button("Learner",()=>Go("profiles")); Button("Instructor",()=>Go("instructor"));
        }
        void Profiles()
        {
            Label("Choose a learner or create a participant code. Use test codes for this internal build.");
            foreach(var profile in provider.Profiles()) {
                var id=profile.id;
                Button(profile.alias,()=>SelectLearner(id));
            }
            Field("Participant code",alias,v=>alias=v);
            Button("Create learner",()=> { var p=provider.CreateLearner(alias); SelectLearner(p.id); });
            Button("Back",()=> { if(AccessRequested!=null) AccessRequested.Invoke(); else Go("roles"); });
        }
        void Workshop()
        {
            if(session.MissionId==ToolSafetyAssessment.MissionId) { SafetyWorkshop(); return; }
            Label("HUB-TOOLS-01 · Tool identification and selection",26);
            if(workstation!=null && workstation.Commands.CanInteract) {
                Label("Select tools and job cards in the workshop, or use the task controls below. Choosing a job reads it; placement requires a separate confirmation.",18);
                Button("Control workstation / Return to task controls (F2 or L1)",()=>workstation.SetNavigation(!workstation.OwnsNavigation));
            }
            if(!string.IsNullOrEmpty(session.Message)) Label(session.Message);
            switch(session.Stage) {
                case TrainingStage.Orientation:
                    Label("Welcome. This is a disconnected tool-selection trainer. Use mouse clicks, or arrows/D-pad and Enter/gamepad submit to choose controls. No live equipment is operated here. Practice is unscored; the independent check starts only when you choose Ready.");
                    Label("Keep actions inside the practice targets. For an unknown equipment state, stop and ask the instructor or authorized qualified person. Tool insulation is not permission for live work.");
                    Button("I have tried the controls · Continue",session.OrientationCompleted); break;
                case TrainingStage.Teaching:
                    Label("SEE / LEARN · Tool " + (session.Lesson+1) + " of 4",24);
                    Label(HubToolsAssessment.ToolNames[session.Lesson]); Label(HubToolsAssessment.Lessons[session.Lesson]);
                    Button("Show demonstration",session.BeginDemonstration); break;
                case TrainingStage.Demonstration:
                    Label("DEMONSTRATION",24);
                    Label(HubToolsAssessment.ToolNames[session.Lesson] + " → " + HubToolsAssessment.Jobs[session.Lesson]);
                    Label("Inspect the label, choose the tool, then confirm its placement in the job slot. This demonstration does not fill your assessed tray.");
                    Button("Replay the 3D demonstration",()=>toolPresentation?.Replay());
                    Button("Pause / resume demonstration",()=>toolPresentation?.TogglePause());
                    Label("You may skip the animation after reading these steps. You must still do the practice yourself.");
                    Button("My turn · Practice",session.DemonstrationCompleted); break;
                case TrainingStage.Practice:
                    Label("DO / PROVE · " + HubToolsAssessment.Jobs[session.Lesson],24);
                    ToolButtons(i=>session.PracticeChoice(i)); break;
                case TrainingStage.WorkstationRehearsal: Rehearsal(); break;
                case TrainingStage.Ready:
                    Label("Independent check: match four tools to job cards, complete the safety card, review and submit. Task, Procedure, Accuracy and Safety each contribute 25 points. Passing requires 60/100; time does not affect your score. Quiz answers have no safety auto-fail in this mission.");
                    if(session.NeedsRefresher) Button("Complete required unscored refresher",StartRefresher);
                    else Button("Ready · Start scored attempt",()=> { job=0; question=0; session.Begin(); });
                    Button("Review this skill · Unscored",StartRefresher); break;
                case TrainingStage.Assessment: Assessment(); break;
                case TrainingStage.Result: Result(); break;
                case TrainingStage.Refresher: Refresher(); break;
            }
            if(session.Stage!=TrainingStage.Assessment) {
                if(HubRequested!=null) Button("Return to hub",()=>HubRequested.Invoke());
                Button("My history / Share progress",()=>Go("history"));
                Button("Switch profile / role",()=> { if(AccessRequested!=null) AccessRequested.Invoke(); else Go("profiles"); });
            }
        }
        void Assessment()
        {
            if(session.Paused || session.SavePending) {
                Label("Paused. Active time has stopped.",24);
                if(confirmQuit) {
                    Label("Quitting after assessed interaction saves a Failed, Abandoned attempt, even if earned points reach 60. Earlier results remain in history.");
                    Button("Confirm quit and save",()=>session.Submit(EndReason.Abandoned));
                    Button("Keep this attempt",()=> { confirmQuit=false; });
                } else {
                    if(!session.SavePending) Button("Resume",()=>session.SetPaused(false));
                    Button("Submit / Retry saving",()=>session.Submit());
                    if(!session.SavePending) Button("Quit this attempt…",()=> { confirmQuit=true; });
                }
                return;
            }
            Label("INDEPENDENT CHECK · Choose deliberately; confirmed actions are recorded.",22);
            ButtonRow(
                ("Tools and jobs",()=>taskTab="tools"),
                ("Safety / limits",()=>taskTab="safety"),
                ("Review and submit",()=>taskTab="review"));
            if(taskTab=="safety") {
                SafetyCard(false);
                Button("Back to tools and jobs",()=>taskTab="tools");
                Button("Continue to review",()=>taskTab="review");
                Button("Pause / Quit",()=>session.SetPaused(true));
                return;
            }
            if(taskTab=="review") {
                var assignments=session.Assignments();
                Label("Your placements",24);
                for(int i=0;i<4;i++) Label("Job "+(i+1)+": "+(assignments[i]<0 ? "Empty" : HubToolsAssessment.ToolNames[assignments[i]]));
                int answers=session.Snapshot.events.Where(e=>e.action==TrainingAction.SafetyAnswer).Select(e=>e.target).Distinct().Count();
                Label("Safety responses recorded: "+answers+" / 4. You may submit unfinished work; omitted evidence earns no credit.");
                Button("Review completed tray",()=> { session.Act(TrainingAction.ReviewTray); notice="Tray review recorded."; });
                Button("Submit and save result",()=> { disclosure=""; session.Submit(); });
                Button("Back to tools and jobs",()=>taskTab="tools");
                Button("Return to safety card",()=>taskTab="safety");
                Button("Pause / Quit",()=>session.SetPaused(true));
                return;
            }
            Button("Inspect disconnected practice board",()=>session.Act(TrainingAction.InspectBoard));
            var slots=session.Assignments();
            for(int i=0;i<4;i+=2) {
                int first=i, second=i+1;
                ButtonRow(
                    ("Read job " + (first+1) + " · " + (slots[first]<0 ? "Empty" : "Placed"),()=> { job=first; session.Act(TrainingAction.ReadJob,first.ToString()); }),
                    ("Read job " + (second+1) + " · " + (slots[second]<0 ? "Empty" : "Placed"),()=> { job=second; session.Act(TrainingAction.ReadJob,second.ToString()); }));
            }
            Label("Job " + (job+1) + ": " + HubToolsAssessment.Jobs[job],24);
            for(int i=0;i<4;i++) {
                int tool=i;
                ButtonRow(
                    ("Inspect label · " + HubToolsAssessment.ToolNames[i],()=>session.Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[tool])),
                    ("Choose · " + HubToolsAssessment.ToolNames[i],()=>session.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[tool])));
            }
            Label("Held tool: " + (session.SelectedTool<0 ? "None" : HubToolsAssessment.ToolNames[session.SelectedTool]));
            if(session.SelectedTool>=0) Button("Confirm placement in job " + (job+1),()=>session.Act(TrainingAction.Place,job.ToString(),HubToolsAssessment.ToolIds[session.SelectedTool]));
            if(slots[job]>=0) Button("Return this job's tool to tray",()=>session.Act(TrainingAction.ReturnTool,job.ToString()));
            Button("Continue to safety card",()=>taskTab="safety");
            Button("Give me a hint",()=>session.Act(TrainingAction.Hint));
            Button("Pause / Quit",()=>session.SetPaused(true));
        }
        void Rehearsal()
        {
            int index=session.RehearsalStep;
            var step=WorkshopRehearsal.Steps[index];
            Label("GUIDED WORKSTATION PRACTICE · " + (index+1) + " / " + WorkshopRehearsal.Steps.Length,24);
            Label(step.Instruction);
            Label("Unscored · Saved after each action · You may return to the hub and continue later.",16);
            if(step.Action==TrainingAction.SafetyAnswer) {
                int q=int.Parse(step.Target);
                Label(HubToolsAssessment.SafetyQuestions[q],22);
                for(int i=0;i<3;i++) {
                    int option=(i+q+1)%3;
                    Button(HubToolsAssessment.SafetyOptions[q][option],()=>session.Act(TrainingAction.SafetyAnswer,q.ToString(),option.ToString()));
                }
            } else {
                Button("Inspect disconnected practice board",()=>session.Act(TrainingAction.InspectBoard));
                Button("Read job 1 · Practice fastener",()=>session.Act(TrainingAction.ReadJob,"0"));
                Label("Job 1: " + HubToolsAssessment.Jobs[0],20);
                for(int i=0;i<4;i++) {
                    int tool=i;
                    ButtonRow(
                        ("Inspect label · " + HubToolsAssessment.ToolNames[tool],()=>session.Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[tool])),
                        ("Choose · " + HubToolsAssessment.ToolNames[tool],()=>session.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[tool])));
                }
                Label(session.SelectedTool<0 ? "No tool selected." : "Selected: " + HubToolsAssessment.ToolNames[session.SelectedTool],18);
                if(session.SelectedTool>=0) Button("Place selected tool in job 1",()=>session.Act(TrainingAction.Place,"0",HubToolsAssessment.ToolIds[session.SelectedTool]));
                if(session.Assignments()[0]>=0) Button("Return placed tool to tray",()=>session.Act(TrainingAction.ReturnTool,"0"));
                Button("Review completed tray",()=>session.Act(TrainingAction.ReviewTray));
            }
        }
        void SafetyCard(bool practice)
        {
            Label("Safety / limits card · " + (question+1) + " of 4",24);
            Label(HubToolsAssessment.SafetyQuestions[question]);
            for(int i=0;i<3;i++) {
                int answer=i;
                // Fixed rotation avoids teaching that the first button is always correct.
                int option=(answer+question+1)%3;
                Button(HubToolsAssessment.SafetyOptions[question][option],()=> {
                    if(practice) practiceSafety[question]=option;
                    else session.Act(TrainingAction.SafetyAnswer,question.ToString(),option.ToString());
                    if(question<3) question++;
                    else notice="All four card positions visited. You can revisit answers before finishing.";
                });
            }
            Button("Previous safety question",()=>question=(question+3)%4);
        }
        void Result()
        {
            var a=session.Result;
            if(a==null) return;
            Label(a.IsValid ? a.outcome + " · " + a.score.ToString("0.#") + " / 100" : "Invalid · Technical interruption · Excluded from averages",28);
            Label("Saved attempt " + a.sourceSequence + " · " + a.id);
            Label("Task " + a.task + "/25 · Procedure " + a.procedure + "/25 · Accuracy " + a.accuracy + "/25 · Safety " + a.safety + "/25");
            if(a.failedGates.Length>0) Label("Safety review required");
            else if(a.IsValid) Label(a.outcome==AttemptOutcome.Passed ? (a.score<70 ? "Passed. Another practice can help make this skill more consistent." : "You demonstrated the requirement. Keep building on these skills.") : "This attempt needs another try. Review one skill, then apply it again.");
            var card=a.feedback.FirstOrDefault();
            if(card!=null) {
                Label(card.headline); Label(card.reflection);
                Button("Give me a small hint",()=>Review(a,card,"hint"));
                Button("What happened?",()=>Review(a,card,"evidence"));
                Button("Show the explanation",()=>Review(a,card,"explanation"));
                if(disclosure=="hint") Label(card.hint);
                if(disclosure=="explanation") Label(card.explanation);
                if(disclosure=="evidence") foreach(var item in a.items) Label(item.description + ": " + item.points + " / 5",18);
            }
            bool first=a.missionId==LocationOneAssessment.FirstMissionId && a.contentVersion==LocationOneAssessment.FirstVersion;
            bool boss=a.missionId==ShortCircuitAssessment.MissionId && a.contentVersion==ShortCircuitAssessment.Version;
            if(!first && !boss) {
                Label("Saved result from the earlier route. The current workshop starts with Workshop lamp.",16);
                Button("Return to workshop",()=> { session.SelectMission(LocationOneAssessment.FirstMissionId); Go("workshop"); });
                return;
            }
            if(first && session.FirstLampComplete) Button("Continue to Tools and circuit basics",()=> { session.SelectMission(LocationOneAssessment.IntroMissionId); Go("workshop"); });
            Button("Review this skill · Unscored",StartRefresher);
            if(!session.NeedsRefresher) Button("Retry · New scored attempt",()=> { disclosure=""; job=0; question=0; session.SelectMission(a.missionId); session.Begin(); });
            else Label("Complete your targeted refresher before another scored attempt.");
            if(boss && a.outcome==AttemptOutcome.Passed) Label("Location one complete. The residential location is coming soon.");
        }
        void Review(AttemptRecord a, CoachingCard card, string level)
        {
            provider.LogReview(a.id,card.id,level); disclosure=level;
        }
        void StartRefresher() { question=0; for(int i=0;i<4;i++) practiceSafety[i]=-1; session.BeginRefresher(); }
        void Refresher()
        {
            Label("UNSCORED REFRESHER",24);
            if(session.RefresherSafetyReady) {
                SafetyCard(true);
                Button("Finish safety practice",()=>session.FinishRefresher(practiceSafety.All(x=>x==0)));
            } else {
                int tool=session.RefresherTool;
                if(!session.RefresherTransferQuestion) Label(HubToolsAssessment.Lessons[tool]);
                Label(session.RefresherTransferQuestion ? new[]{"Choose equipment for a compatible screw on another disconnected practice fixture.","Choose equipment for the verification task on another training board.","Choose a tool to grip another disconnected sample.","Choose a tool to prepare insulation on another marked sample."}[tool] : HubToolsAssessment.Jobs[tool]);
                ToolButtons(session.RefresherChoice);
            }
        }
        void History(AttemptRecord[] rows,bool instructor)
        {
            var s=HistorySummary.From(rows);
            var reviews=instructor ? provider.StudentReviews(studentId).ToLookup(r=>r.attemptId) : null;
            Label(instructor ? "Imported student history" : "My history",26);
            // Keep the initial navigation target above long evidence lists.
            Button("Back",()=>Go(instructor ? "roster" : "workshop"));
            Label("Average: " + Number(s.average) + " · Pass rate: " + Number(s.passRate) + " · Valid: " + s.valid + " · Invalid: " + s.invalid);
            Label("Scored missions attempted: " + s.missionsAttempted + " · Passed: " + s.missionsPassed);
            if(rows.Any(a=>a.missionId.StartsWith("HUB-TOOLS",StringComparison.Ordinal) || a.missionId==LocationOneAssessment.BossMissionId))
                Label("Earlier tool and lamp attempts are retained as historical results.",16);
            var learning=instructor ? provider.StudentLearning(studentId) : provider.LearningHistory();
            Label("Preparation history (unscored)",20);
            Button(showPreparation ? "Hide preparation activity" : "Show preparation activity (" + learning.Length + ")",()=> { showPreparation=!showPreparation; dirty=true; });
            if(showPreparation) {
            if(learning.Length==0) Label("No structured preparation history is available. Older files may omit it.",16);
            if(learning.Any(e=>e.kind.StartsWith("legacy-",StringComparison.Ordinal))) Label("Legacy entries report saved state observed during an update; their original completion times are unknown.",16);
            foreach(var entry in learning) Label(entry.utc + " · " + LearningCaption(entry.kind) + (string.IsNullOrEmpty(entry.target) ? "" : " · " + entry.target) + (string.IsNullOrEmpty(entry.outcome) ? "" : " · " + entry.outcome),16);
            }
            foreach(var a in rows) {
                Label(AttemptMissionCaption(a) + " · " + a.startedUtc + " · Attempt " + a.sourceSequence + " · " + a.outcome + " · " + a.score.ToString("0.#") + "/100",20);
                if(instructor) {
                    var choices=reviews[a.id].ToArray();
                    Label(choices.Length==0 ? "No result-review choices in the available history." : "Result-review choices: " + choices.Length + " (unscored)",18);
                    foreach(var choice in choices) Label(choice.utc + " · " + choice.level + " · " + choice.ruleId + " · " + choice.feedbackVersion,16);
                    Label("Task " + a.task + " · Procedure " + a.procedure + " · Accuracy " + a.accuracy + " · Safety " + a.safety + " · " + a.contentVersion + " / " + a.rubricVersion,18);
                    foreach(var item in a.items) Label(item.description + ": " + item.points + "/5",16);
                } else { var id=a.id; Button("Open saved result",()=> { session.ShowHistoryResult(id); Go("workshop"); }); }
            }
            if(!instructor) Button("Export my pseudonymous .ctrain file",()=> {
                var directory=Path.Combine(Application.persistentDataPath,"InternalDevelopment","Exports");
                Directory.CreateDirectory(directory);
                transferPath=Path.Combine(directory,"progress-"+Guid.NewGuid().ToString("N")+".ctrain");
                File.WriteAllText(transferPath,provider.Export()); notice="Saved: " + transferPath;
            });
        }
        static string AttemptMissionCaption(AttemptRecord attempt)
        {
            if(attempt.missionId==LocationOneAssessment.FirstMissionId) return "Workshop lamp";
            if(attempt.missionId==ShortCircuitAssessment.MissionId) return "Madame Short";
            if(attempt.missionId==BoardAssessment.MadameMissionId) return "Madame Short";
            if(attempt.missionId==BoardAssessment.RevengeMissionId) return "Madame Short's revenge";
            if(attempt.missionId==LocationOneAssessment.BossMissionId) return "Madame Short · earlier version ("+attempt.contentVersion+")";
            return attempt.missionId;
        }
        static string LearningCaption(string kind)
        {
            switch(kind) {
                case "legacy-orientation": return "Earlier orientation completion recorded";
                case "legacy-teaching": return "Earlier teaching completion recorded";
                case "legacy-retry-permission": return "Earlier retry permission recorded";
                case "legacy-refresher-required": return "Earlier refresher requirement recorded";
                case "refresher-required": return "Targeted refresher required";
                case "retry-granted": return "Retry permission earned";
                case "retry-consumed": return "Retry permission used by a valid attempt";
                case "refresher-purpose": return "Refresher guided practice";
                case "refresher-transfer": return "Refresher new-job practice";
                default: return kind.Replace('-',' ');
            }
        }
        void Instructor()
        {
            if(provider.InstructorUnlocked) { Go("roster"); return; }
            Label(provider.InstructorConfigured ? "Instructor login" : "Set up local Instructor Mode",26);
            if(!provider.InstructorConfigured) Field("Development setup code",setupCode,v=>setupCode=v,true);
            Field("Local PIN / passphrase",pin,v=>pin=v,true);
            Button(provider.InstructorConfigured ? "Unlock" : "Set up",()=> {
                if(provider.InstructorConfigured) { if(!provider.LoginInstructor(pin)) throw new InvalidOperationException("PIN did not match."); }
                else provider.SetupInstructor(setupCode,pin);
                pin=""; setupCode=""; Go("roster");
            });
            Button("Back",()=> { if(AccessRequested!=null) AccessRequested.Invoke(); else Go("roles"); });
        }
        void Roster()
        {
            Label("Local instructor roster",26);
            foreach(var student in provider.Roster()) { var id=student.id; Button(student.alias,()=> { studentId=id; Go("student"); }); }
            Field("Student test code",alias,v=>alias=v);
            Button(consent ? "Student agreement recorded ✓" : "Record student agreement",()=>consent=!consent);
            Button("Add consenting student",()=> { provider.AddStudent(alias,consent); alias=""; consent=false; });
            Button("Import progress file",()=> { preview=null; importJson=null; Go("import"); });
            Button("Lock Instructor Mode",()=> { provider.LogoutInstructor(); if(AccessRequested!=null) AccessRequested.Invoke(); else Go("roles"); });
        }
        void Import()
        {
            Label("Import progress · Preview before assigning",26);
            Field("Desktop .ctrain file path",transferPath,v=> { transferPath=v; preview=null; importJson=null; });
            Button("Validate and preview",()=> {
                if(!string.Equals(Path.GetExtension(transferPath),".ctrain",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Choose a .ctrain file.");
                if(new FileInfo(transferPath).Length>TrainingRepository.MaxTransferBytes) throw new InvalidDataException("Transfer exceeds 25 MiB.");
                importJson=File.ReadAllText(transferPath); preview=provider.Preview(importJson);
            });
            if(preview!=null) {
                Label("Transfer ID: " + preview.transferId + "\nCreated: " + preview.createdUtc);
                Label("New " + preview.added + " · Unchanged " + preview.unchanged + " · Conflicts " + preview.conflicts);
                Label(preview.includesReviewHistory ? "Result reviews: new " + preview.reviewsAdded + " · Unchanged " + preview.reviewsUnchanged + " · Conflicts " + preview.reviewsConflicting : "Legacy file: result-review history was not included.");
                Label(preview.includesLearningHistory ? "Preparation: new " + preview.learningAdded + " · Unchanged " + preview.learningUnchanged + " · Conflicts " + preview.learningConflicting : "Legacy file: structured preparation history was not included.");
                Label("Select the consenting student and confirm assignment. Conflicting attempts are retained for review.");
                foreach(var student in provider.Roster()) {
                    var id=student.id;
                    Button("Assign and import to " + student.alias,()=> {
                        var result=provider.Import(importJson,id); studentId=id; preview=null; importJson=null;
                        Go("student"); notice="Attempts: imported " + result.added + "; unchanged " + result.unchanged + "; quarantined " + result.conflicts + ". Reviews: imported " + result.reviewsAdded + "; unchanged " + result.reviewsUnchanged + "; quarantined " + result.reviewsConflicting + ".";
                        notice+=" Preparation: imported " + result.learningAdded + "; unchanged " + result.learningUnchanged + "; quarantined " + result.learningConflicting + ".";
                    });
                }
            }
            Button("Cancel",()=>Go("roster"));
        }
        static string Number(float? value)=>value.HasValue ? value.Value.ToString("0.#") : "Not available";
        void ToolButtons(Action<int> action) { for(int i=0;i<4;i++) { int tool=i; Button(HubToolsAssessment.ToolNames[i],()=>action(tool)); } }
        static RectTransform Rect(string name,Transform parent) { var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false); return r; }
        static void Stretch(RectTransform r,float inset) { r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=Vector2.one*inset; r.offsetMax=-Vector2.one*inset; }
        Text TextNode(Transform parent,string text,int size)
        {
            var r=Rect("Text",parent); var t=r.gameObject.AddComponent<Text>(); t.font=font; t.fontSize=size; t.text=text; t.supportRichText=false;
            t.color=style!=null ? style.TextPrimary : Color.white; t.raycastTarget=false; t.horizontalOverflow=HorizontalWrapMode.Wrap;
            return t;
        }
        void Label(string text,int size=20) { var t=TextNode(content,text,size); var l=t.gameObject.AddComponent<LayoutElement>(); l.minHeight=size+12; }
        void ButtonRow(params (string caption, Action action)[] buttons)
        {
            var row=Rect("Task controls",content);
            row.gameObject.AddComponent<LayoutElement>().minHeight=72;
            var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing=8; layout.childControlWidth=true; layout.childForceExpandWidth=true;
            foreach(var button in buttons) Button(button.caption,button.action,row);
        }
        void Button(string caption,Action action,Transform parent=null)
        {
            // The menus' buttons; the open tab is drawn as the primary one.
            bool activeTab=(caption=="Tools and jobs" && taskTab=="tools") || (caption=="Safety / limits" && taskTab=="safety") || (caption=="Review and submit" && taskTab=="review");
            var b=CircuiTrain.UI.Style.GameUi.Button(parent!=null ? parent : content,caption,()=>Command(action),
                activeTab ? CircuiTrain.UI.Style.GameButtonKind.Primary:CircuiTrain.UI.Style.GameButtonKind.Secondary,20);
            var layout=b.gameObject.AddComponent<LayoutElement>(); layout.minHeight=56; layout.flexibleWidth=1;
            var t=b.GetComponentInChildren<Text>(); t.alignment=TextAnchor.MiddleLeft;
            if(firstButton==null) firstButton=b;
        }
        void Field(string caption,string value,Action<string> change,bool secret=false)
        {
            Label(caption,18);
            var r=Rect(caption,content); r.gameObject.AddComponent<LayoutElement>().minHeight=56;
            var plate=r.gameObject.AddComponent<Image>(); plate.color=CircuiTrain.UI.Style.GameUi.Inset;
            var skin=CircuiTrain.UI.Style.GameUi.Skin;
            if(skin.pillFill!=null) { plate.sprite=skin.pillFill; plate.type=Image.Type.Sliced; }
            if(skin.pillBorder!=null) { var line=CircuiTrain.UI.Style.GameUi.Image(r,"Border",skin.pillBorder,CircuiTrain.UI.Style.GameUi.Border); Stretch(line.rectTransform,0); }
            var field=r.gameObject.AddComponent<InputField>(); var t=TextNode(r,value,20); Stretch(t.rectTransform,12);
            field.textComponent=t; field.contentType=secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.text=value; field.onValueChanged.AddListener(v=>change(v));
        }
    }
}
