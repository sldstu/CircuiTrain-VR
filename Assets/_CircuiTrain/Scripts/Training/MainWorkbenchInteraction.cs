using System;
using System.Linq;
using System.Collections.Generic;
using CircuiTrain.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    /// <summary>Highlighted world selection and explicit confirmation on Main's original workbench.</summary>
    public sealed class MainWorkbenchInteraction : MonoBehaviour
    {
        IHubTrainingSession session;
        Camera view;
        MeterTestLeads meterLeads;
        FocusTarget[] tools;
        Transform[] destinations;
        Transform fixtures;
        readonly Dictionary<Collider,int> targets=new Dictionary<Collider,int>();
        readonly RaycastHit[] hits=new RaycastHit[48];
        readonly Vector3[] positions=new Vector3[13], homes=new Vector3[4], homeCenters=new Vector3[4];
        readonly Transform[] props=new Transform[13];
        readonly Quaternion[] rotations=new Quaternion[4];
        readonly Renderer[][] renderers=new Renderer[4][];
        InputActionMap controls;
        InputAction select, confirm, inspect, pointer, next, previous, stick, undo;
        FocusTarget overheadFocus, safetyCheckFocus, unknownItemFocus;
        float nextStick;
        Material safetyIcon, accent, hoverAccent, mock, inset, trainerBase, trainerMetal;
        LineRenderer highlight, selectionHighlight;
        Mesh iconMesh;
        Bounds bench;
        bool requested, armed, focusedWindow=true, inputHeld, pointerMode=true, unknownMarked, confirming;
        int focused=-1, selected=-1;
        int confirmationFrame=-1;
        Vector2 lastPointer;
        string feedback="";

        public event Action Changed;
        public bool OwnsInput => requested && isActiveAndEnabled && focusedWindow && CanInteract;
        // Retained for diagnostics and existing integrations; M1 selection never carries a prop.
        public bool IsCarrying => false;
        public int FocusedTarget => focused;
        public int SelectedTarget => selected;
        public int HeldTarget => -1;
        public int HeldTool => -1;
        public bool CanConfirm => OwnsInput && armed && selected>=0 && !confirming;
        public FocusTarget Focus => selected==8 ? safetyCheckFocus:selected==11 || selected==9 ? unknownItemFocus:overheadFocus;
        public int[] ContextTargets => selected<4 ? new[]{0,1,2,3}:new[]{selected};
        public int CurrentJob => session.Stage==TrainingStage.Assessment ? Array.FindIndex(session.Assignments(),t=>t<0) :
            session.Stage==TrainingStage.Refresher ? session.RefresherTool:0;
        bool ChoosingTool => selected<4 && CurrentJob>=0 || session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep>=2 && session.RehearsalStep<8;
        static readonly string[] purposes={"Turn the screw", "Check voltage", "Grip and position the wire", "Remove wire insulation"};
        bool CanInteract => session!=null && session.MissionId==HubToolsAssessment.MissionId && !session.Paused && !session.SavePending &&
            (session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.WorkstationRehearsal || session.Stage==TrainingStage.Refresher);
        public string SelectionLabel {
            get {
                if(selected<0) return "Choose a tool.";
                if(selected<4) {
                    if(session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==2) return "Inspect the screwdriver.";
                    if(session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==5 || session.Stage==TrainingStage.Refresher && session.RefresherStep==2)
                        return "Confirm to clear this choice.";
                    int job=Mathf.Clamp(CurrentJob,0,3);
                    return purposes[job]+" · "+HubToolsAssessment.ToolNames[selected];
                }
                if(selected<8) return purposes[selected-4]+" · Confirm to begin.";
                if(selected==8) return "Check: this trainer has no power source connected.";
                if(selected==9 || selected==12) return "Tell Ohmar you left the unknown box disconnected. Confirm to finish.";
                return "This test box has no safety check. Leave it disconnected and ask Ohmar.";
            }
        }
        public string Cue => !string.IsNullOrEmpty(feedback) ? feedback : SelectionLabel;
        public string ControlsHint => "Select: arrows / stick · Confirm: Enter / A · Inspect: right click / Y";

        public void Initialize(IHubTrainingSession training,Camera camera,FocusTarget[] toolTargets,Transform[] slots,Bounds benchBounds,Transform board)
        {
            session=training; view=camera; tools=toolTargets; destinations=slots; bench=benchBounds;
            meterLeads=tools[1].GetComponent<MeterTestLeads>();
            for(int i=0;i<4;i++) {
                homes[i]=tools[i].transform.position; rotations[i]=tools[i].transform.rotation;
                renderers[i]=tools[i].GetComponentsInChildren<Renderer>(true);
                homeCenters[i]=ToolBounds(i).center;
                foreach(var collider in tools[i].GetComponentsInChildren<Collider>(true)) targets[collider]=i;
            }
            BuildFixtures(board); BuildControls(); session.Changed+=SessionChanged;
        }
        public Vector3 TargetPosition(int target)
        {
            if(target<0 || target>=positions.Length) throw new ArgumentOutOfRangeException(nameof(target));
            return target<4 ? ToolBounds(target).center : props[target]!=null ? props[target].position : positions[target];
        }
        public Vector3 HomePosition(int tool)
        {
            if(tool<0 || tool>=4) throw new ArgumentOutOfRangeException(nameof(tool));
            return homeCenters[tool];
        }
        public void SetActive(bool value)
        {
            if(requested==value) { UpdateEnabled(); return; }
            requested=value; selected=-1; focused=-1;
            armed=false; inputHeld=false; feedback="";
            if(value) { SyncPaperwork(); AdvanceContext(); }
            UpdateEnabled();
        }
        void BuildControls()
        {
            controls=new InputActionMap("MainWorkbench");
            select=controls.AddAction("Select",InputActionType.Button,"<Mouse>/leftButton"); select.AddBinding("<Gamepad>/rightTrigger");
            confirm=controls.AddAction("Confirm",InputActionType.Button,"<Keyboard>/enter"); confirm.AddBinding("<Gamepad>/buttonSouth");
            inspect=controls.AddAction("Inspect",InputActionType.Button,"<Mouse>/rightButton"); inspect.AddBinding("<Gamepad>/buttonNorth");
            pointer=controls.AddAction("Pointer",InputActionType.PassThrough,"<Mouse>/position");
            next=controls.AddAction("NextTarget",InputActionType.Button,"<Gamepad>/dpad/right"); next.AddBinding("<Gamepad>/dpad/up"); next.AddBinding("<Keyboard>/rightArrow");
            previous=controls.AddAction("PreviousTarget",InputActionType.Button,"<Gamepad>/dpad/left"); previous.AddBinding("<Gamepad>/dpad/down"); previous.AddBinding("<Keyboard>/leftArrow");
            next.AddBinding("<Keyboard>/upArrow"); previous.AddBinding("<Keyboard>/downArrow");
            stick=controls.AddAction("ToolStick",InputActionType.Value,"<Gamepad>/leftStick");
            undo=controls.AddAction("ClearLastChoice",InputActionType.Button,"<Keyboard>/backspace"); undo.AddBinding("<Gamepad>/buttonEast");
        }
        void UpdateEnabled()
        {
            if(controls==null) return;
            if(OwnsInput) {
                if(!controls.enabled) { controls.Enable(); armed=false; inputHeld=false; lastPointer=pointer.ReadValue<Vector2>(); }
            } else {
                if(controls.enabled) controls.Disable();
                armed=false; inputHeld=false;
            }
            if(fixtures!=null) fixtures.gameObject.SetActive(requested && isActiveAndEnabled && CanInteract);
            UpdateSafetyVisibility();
            DrawHighlight();
        }
        void OnEnable() => UpdateEnabled();
        void OnDisable() { controls?.Disable(); armed=false; inputHeld=false; UpdateEnabled(); }
        void OnApplicationFocus(bool value) { focusedWindow=value; UpdateEnabled(); }
        void OnApplicationPause(bool value) { focusedWindow=!value; UpdateEnabled(); }
        void OnDestroy()
        {
            if(session!=null) session.Changed-=SessionChanged;
            controls?.Dispose();
            if(fixtures!=null) Destroy(fixtures.gameObject);
            foreach(var material in new[]{safetyIcon,accent,hoverAccent,mock,inset,trainerBase,trainerMetal}) if(material!=null) Destroy(material);
            if(iconMesh!=null) Destroy(iconMesh);
        }
        void SessionChanged()
        {
            SyncPaperwork();
            if(!confirming && requested && CanInteract) AdvanceContext();
            if(!CanInteract) UpdateEnabled();
            Changed?.Invoke();
        }
        void Update()
        {
            if(!OwnsInput) return;
            if(!armed) {
                if(!select.IsPressed() && !inspect.IsPressed() && !confirm.IsPressed()) { armed=true; lastPointer=pointer.ReadValue<Vector2>(); Changed?.Invoke(); }
                return;
            }
            var cursor=pointer.ReadValue<Vector2>();
            bool overUi=EventSystem.current?.IsPointerOverGameObject() ?? false;
            if((cursor-lastPointer).sqrMagnitude>1) pointerMode=true;
            lastPointer=cursor;
            var direction=stick.ReadValue<Vector2>();
            float axis=Mathf.Abs(direction.x)>=Mathf.Abs(direction.y) ? direction.x:direction.y;
            if(Mathf.Abs(axis)<.3f) nextStick=0;
            bool stickStep=Mathf.Abs(axis)>.6f && Time.unscaledTime>=nextStick;
            if(ChoosingTool && (next.WasPressedThisFrame() || previous.WasPressedThisFrame() || stickStep)) {
                pointerMode=false;
                int step=next.WasPressedThisFrame() || stickStep && axis>0 ? 1:-1;
                focused=(Mathf.Clamp(selected,0,3)+step+4)%4;
                if(stickStep) nextStick=Time.unscaledTime+.28f;
                SelectTarget(focused);
            }
            if(pointerMode && !overUi) focused=HitTarget(view.ScreenPointToRay(cursor));
            if(select.WasPressedThisFrame() && !(overUi && select.activeControl?.device is Mouse)) SelectTarget(focused);
            if(inspect.WasPressedThisFrame() && !(overUi && inspect.activeControl?.device is Mouse)) InspectTarget();
            if(confirm.WasPressedThisFrame()) ConfirmSelection();
            if(undo.WasPressedThisFrame() && session.Stage==TrainingStage.Assessment) ClearLastChoice();
            inputHeld=select.IsPressed() || confirm.IsPressed();
            DrawHighlight();
        }
        void SelectTarget(int target)
        {
            if(target<0 || target>=4 && target!=selected || target<4 && !ChoosingTool) return;
            if(selected!=target) WorkshopSoundPlayer.Play(WorkshopCue.Select);
            selected=target; feedback="";
            DrawHighlight(); Changed?.Invoke();
        }
        int HitTarget(Ray ray)
        {
            int count=Physics.RaycastNonAlloc(ray,hits,15f); int best=-1; float distance=float.PositiveInfinity;
            for(int i=0;i<count;i++) {
                if(hits[i].distance>=distance || !targets.TryGetValue(hits[i].collider,out var target)) continue;
                best=target; distance=hits[i].distance;
            }
            return best;
        }
        public void ConfirmSelection()
        {
            if(!CanConfirm || confirmationFrame==Time.frameCount) return;
            confirmationFrame=Time.frameCount;
            confirming=true; feedback="";
            try {
                if(selected<4) ConfirmTool(selected);
                else if(selected<8) {
                    int job=selected-4;
                    Act(TrainingAction.ReadJob,job.ToString());
                } else if(selected==8) {
                    Act(TrainingAction.InspectBoard);
                } else if(selected==11) {
                    if(!unknownMarked) Act(session.UnknownStateAction,"unknown-fixture");
                } else ConfirmHandIn();
            }
            finally { confirming=false; AdvanceContext(); WorkshopSoundPlayer.Play(string.IsNullOrEmpty(feedback) ? WorkshopCue.Lock:WorkshopCue.Error); DrawHighlight(); Changed?.Invoke(); }
        }
        void ConfirmTool(int tool)
        {
            if(session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==2) {
                feedback="Inspect first: right click / Y.";
                return;
            }
            int job=CurrentJob;
            if(job<0) return;
            var assignments=session.Assignments();
            int oldSlot=Array.IndexOf(assignments,tool);
            bool clear=session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==5 || session.Stage==TrainingStage.Refresher && session.RefresherStep==2;
            if(clear) {
                if(Act(TrainingAction.ReturnTool,job.ToString())) Restore(tool);
                return;
            }
            if(session.Stage==TrainingStage.Assessment && !Act(TrainingAction.ReadJob,job.ToString())) return;
            if(oldSlot>=0 && !Act(TrainingAction.ReturnTool,oldSlot.ToString())) return;
            int replaced=assignments[job];
            if(replaced>=0) {
                if(!Act(TrainingAction.ReturnTool,job.ToString())) return;
                Restore(replaced);
            }
            // These are the existing durable selection/confirmation observations; no prop is dragged.
            if(session.Stage==TrainingStage.Assessment && !session.Snapshot.events.Any(e=>e.action==TrainingAction.InspectTool && e.value==HubToolsAssessment.ToolIds[tool]))
                if(!Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[tool])) return;
            if(session.SelectedTool!=tool && !Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[tool])) return;
            if(Act(TrainingAction.Place,job.ToString(),HubToolsAssessment.ToolIds[tool])) {
                Restore(tool);
            }
        }
        void ConfirmHandIn()
        {
            bool reviewed=session.Stage==TrainingStage.WorkstationRehearsal && session.RehearsalStep==10 ||
                session.Stage==TrainingStage.Refresher && session.RefresherStep==7;
            if(!reviewed && !Act(TrainingAction.ReviewTray)) return;
            if(!Act(TrainingAction.ReportUnknownState,"ohmar")) return;
            if(session.Stage==TrainingStage.Assessment) {
                try { session.Submit(); }
                catch(Exception ex) { feedback=ex.Message; }
            }
        }
        void InspectTarget()
        {
            // Inspect the highlighted choice, including while the camera is easing into place.
            int target=selected;
            if(target<0) return;
            SelectTarget(target);
            if(target<4) {
                if(Act(TrainingAction.InspectTool,value:HubToolsAssessment.ToolIds[target])) feedback="";
            } else if(target==8) {
                if(Act(TrainingAction.InspectBoard)) feedback="Disconnected tabletop trainer checked.";
            }
            Changed?.Invoke();
        }
        void ClearLastChoice()
        {
            var assignments=session.Assignments();
            int job=Array.FindLastIndex(assignments,t=>t>=0);
            if(job<0) return;
            int tool=assignments[job];
            if(Act(TrainingAction.ReturnTool,job.ToString())) { Restore(tool); selected=focused=tool; feedback=""; AdvanceContext(); UiSoundDirector.PlayGlobal(UiSoundKit.Cue.Toggle); Changed?.Invoke(); }
        }
        bool BoardInspected()
        {
            if(session.Snapshot==null) return false;
            foreach(var entry in session.Snapshot.events) if(entry.action==TrainingAction.InspectBoard) return true;
            return false;
        }
        void AdvanceContext()
        {
            if(!CanInteract) return;
            int context=-1;
            if(session.Stage==TrainingStage.WorkstationRehearsal) {
                int step=session.RehearsalStep;
                context=step==0 ? 8:step==1 ? 4:step<8 ? -1:step==8 ? 11:9;
            } else if(session.Stage==TrainingStage.Refresher) context=!session.RefresherSafetyReady ? -1:session.RefresherStep==5 ? 11:9;
            else context=!BoardInspected() ? 8:CurrentJob>=0 ? -1:unknownMarked ? 9:11;
            if(context>=0) selected=focused=context;
            else if(selected<0 || selected>=4) selected=focused=0;
            UpdateSafetyVisibility();
        }
        void UpdateSafetyVisibility()
        {
            // The safety prop belongs to the independent set-aside/report observation. It is not
            // scenery for the tool lessons, identification row, idle workshop or lamp trainer.
            bool visible=requested && isActiveAndEnabled && CanInteract && (selected==11 || selected==9);
            if(props[8]!=null) props[8].gameObject.SetActive(requested && isActiveAndEnabled && CanInteract && selected==8);
            if(props[11]!=null) props[11].gameObject.SetActive(visible);
        }
        bool Act(TrainingAction action,string target="",string value="")
        {
            try {
                bool rehearsal=session.Stage==TrainingStage.WorkstationRehearsal;
                bool refresher=session.Stage==TrainingStage.Refresher;
                int step=session.RehearsalStep;
                int refresherStep=session.RefresherStep, refresherTool=session.RefresherTool;
                bool recorded=session.Act(action,target,value);
                if(rehearsal && session.RehearsalStep==step) { feedback=session.Message; return false; }
                if(refresher && session.Stage==TrainingStage.Refresher && session.RefresherStep==refresherStep && session.RefresherTool==refresherTool) { feedback=session.Message; return false; }
                return recorded;
            }
            catch(Exception ex) { feedback=ex.Message; return false; }
        }
        void Restore(int tool)
        {
            if(tools==null || tools[tool]==null) return;
            tools[tool].transform.SetPositionAndRotation(homes[tool],rotations[tool]);
        }
        void SyncPaperwork()
        {
            if(props[11]==null) return;
            bool marked=session.Stage==TrainingStage.WorkstationRehearsal ? session.RehearsalStep>=9 :
                session.Stage==TrainingStage.Refresher ? session.RefresherStep>=6 : false;
            if(session.Stage==TrainingStage.Assessment && session.Snapshot!=null)
                foreach(var entry in session.Snapshot.events) if(entry.action==session.UnknownStateAction && entry.target=="unknown-fixture") marked=true;
            unknownMarked=marked;
            if(props[9]!=null && CanInteract) props[9].position=positions[9];
            UpdateSafetyVisibility();
        }
        Bounds ToolBounds(int tool)
        {
            // Cable curves update independently; select and frame the stable instrument body.
            if(tool==1 && meterLeads!=null) return meterLeads.BodyBounds;
            var meshes=renderers[tool];
            if(meshes==null || meshes.Length==0) return new Bounds(tools[tool].transform.position,Vector3.one*.1f);
            Bounds result=meshes[0].bounds;
            for(int i=1;i<meshes.Length;i++) result.Encapsulate(meshes[i].bounds);
            return result;
        }
        void DrawHighlight()
        {
            DrawTargetOutline(highlight,focused,OwnsInput && focused>=0 && focused!=selected);
            DrawTargetOutline(selectionHighlight,selected,OwnsInput && selected>=0 && (selected<4 || selected==8 || selected==11));
        }
        void DrawTargetOutline(LineRenderer line,int target,bool visible)
        {
            if(line==null) return;
            line.enabled=visible;
            if(!visible) return;
            Vector3 center=TargetPosition(target);
            Bounds bounds=target<4 ? ToolBounds(target):new Bounds(center,target==8 ? new Vector3(.25f,.045f,.15f):
                target==10 ? new Vector3(.11f,.003f,.08f):new Vector3(.21f,.048f,.14f));
            float width=target==10 ? .035f:.055f, height=target==10 ? .025f:.045f;
            for(int i=0;i<8;i++) {
                var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0 ? -1:1,(i&2)==0 ? -1:1,(i&4)==0 ? -1:1));
                Vector3 offset=corner-center;
                width=Mathf.Max(width,Mathf.Abs(Vector3.Dot(offset,view.transform.right))+.018f);
                height=Mathf.Max(height,Mathf.Abs(Vector3.Dot(offset,view.transform.up))+.018f);
            }
            // Camera-facing, inset toward the viewer so the imported geometry cannot hide the selection.
            float inset=target<4 || target==8 ? bounds.extents.magnitude+.025f:.035f;
            // Move along this target's viewing ray: a parallel camera offset shifts an off-center
            // tool's outline sideways under a perspective overhead camera.
            center=Vector3.MoveTowards(center,view.transform.position,inset);
            for(int i=0;i<4;i++) line.SetPosition(i,center+view.transform.right*((i==0 || i==3 ? -1:1)*width)+view.transform.up*((i<2 ? -1:1)*height));
        }
        void BuildFixtures(Transform board)
        {
            safetyIcon=PropMaterial("Small safety indicator",new Color(.95f,.61f,.10f));
            accent=Material("Workbench selected choice",new Color(1f,.75f,.08f));
            hoverAccent=Material("Workbench pointer focus",new Color(.37f,.90f,1f));
            mock=PropMaterial("Non-energizable task mock",new Color(.16f,.20f,.22f));
            inset=PropMaterial("Mock enclosure recess",new Color(.045f,.055f,.06f));
            trainerBase=PropMaterial("Disconnected trainer timber",new Color(.38f,.23f,.12f));
            trainerMetal=PropMaterial("Disconnected trainer terminals",new Color(.61f,.62f,.58f));
            trainerMetal.SetFloat("_Metallic",.72f);
            fixtures=new GameObject("Overhead tool selection and safety target").transform; fixtures.SetParent(transform,false);
            for(int i=0;i<4;i++) {
                Vector3 slot=destinations[i].position; slot.y=bench.max.y+.025f;
                Vector3 card=slot+Vector3.forward*.20f; card.z=Mathf.Min(card.z,bench.max.z-.085f);
                positions[i+4]=card+Vector3.up*.008f;
            }
            // The supplied wall circuit is decoration. The authored InspectBoard event now
            // observes this explicitly disconnected tabletop fixture without a wall-camera cut.
            positions[8]=new Vector3(bench.center.x,bench.max.y+.022f,bench.center.z+.28f);
            BuildDisconnectedTrainer();
            positions[9]=new Vector3(bench.min.x+.14f,bench.max.y+.025f,bench.min.z+.23f);
            positions[11]=new Vector3(bench.max.x-.28f,bench.max.y+.023f,bench.min.z+.16f);
            positions[10]=positions[11]; // Historical diagnostic index; no red tag is created.
            var ohmar=transform.Find("Manong Ohmar");
            positions[12]=new Vector3(bench.min.x-.30f,bench.max.y+.035f,ohmar!=null ? Mathf.Clamp(ohmar.position.z-.22f,bench.min.z+.20f,bench.max.z-.20f) : bench.center.z);
            BuildSafetyProps();
            var focusObject=new GameObject("Workbench practical focus"); focusObject.transform.SetParent(fixtures,false);
            focusObject.transform.position=new Vector3(bench.center.x-.20f,bench.max.y+.06f,bench.center.z);
            var pose=new GameObject("Workbench practical camera").transform; pose.SetParent(fixtures,false);
            pose.position=new Vector3(bench.center.x,bench.max.y+1.42f,bench.center.z-.10f);
            pose.rotation=Quaternion.Euler(90,0,0);
            overheadFocus=focusObject.AddComponent<FocusTarget>(); overheadFocus.Configure("Workbench",pose,Vector3.zero,false);
            safetyCheckFocus=CloseTableFocus("Disconnected tabletop check",positions[8]);
            unknownItemFocus=CloseTableFocus("Unverified item set aside",positions[11]);
            highlight=Line("Hovered world target",4); highlight.sharedMaterial=hoverAccent; highlight.startWidth=highlight.endWidth=.004f;
            selectionHighlight=Line("Selected world choice",4); selectionHighlight.startWidth=selectionHighlight.endWidth=.008f;
            fixtures.gameObject.SetActive(false);
        }
        FocusTarget CloseTableFocus(string label,Vector3 position)
        {
            var target=new GameObject(label+" focus"); target.transform.SetParent(fixtures,false);
            target.transform.position=position;
            var pose=new GameObject(label+" camera").transform; pose.SetParent(fixtures,false);
            pose.position=position+Vector3.up*.55f; pose.rotation=Quaternion.Euler(90,0,0);
            var focus=target.AddComponent<FocusTarget>(); focus.Configure(label,pose,Vector3.zero,false); return focus;
        }
        void BuildSafetyProps()
        {
            // A sealed enclosure has no terminals, source, wires or energizing control.
            // The contextual cue identifies its unknown state; the prop needs no floating words.
            var enclosure=new GameObject("Unknown-state training mock").transform; enclosure.SetParent(fixtures,false);
            enclosure.position=positions[11]; props[11]=enclosure;
            SafetyPart(enclosure,"Enclosure",Vector3.zero,new Vector3(.21f,.042f,.14f),mock,11);
            SafetyPart(enclosure,"Inset lid",Vector3.up*.022f,new Vector3(.18f,.004f,.11f),inset,11);
            var icon=new GameObject("Warning symbol").transform; icon.SetParent(enclosure,false); icon.localPosition=new Vector3(.068f,.025f,.034f);
            iconMesh=new Mesh { name="Small warning triangle" };
            iconMesh.vertices=new[]{new Vector3(-.011f,0,-.008f),new Vector3(0,0,.011f),new Vector3(.011f,0,-.008f)};
            iconMesh.triangles=new[]{0,1,2}; iconMesh.RecalculateNormals(); iconMesh.RecalculateBounds();
            icon.gameObject.AddComponent<MeshFilter>().sharedMesh=iconMesh;
            icon.gameObject.AddComponent<MeshRenderer>().sharedMaterial=safetyIcon;
            SafetyPart(icon,"Warning stroke",new Vector3(0,.0007f,.001f),new Vector3(.002f,.001f,.007f),inset,11);
            SafetyPart(icon,"Warning dot",new Vector3(0,.0007f,-.0045f),new Vector3(.002f,.001f,.002f),inset,11);
            enclosure.gameObject.SetActive(false);
        }
        void BuildDisconnectedTrainer()
        {
            var trainer=new GameObject("Disconnected tabletop trainer").transform;
            trainer.SetParent(fixtures,false); trainer.position=positions[8]; props[8]=trainer;
            SafetyPart(trainer,"Unpowered timber base",Vector3.zero,new Vector3(.25f,.02f,.15f),trainerBase,8);
            // Two bare, visibly unconnected terminal posts: no cable, battery or switch.
            foreach(float x in new[]{-.065f,.065f}) {
                var terminal=GameObject.CreatePrimitive(PrimitiveType.Cylinder); terminal.name="Disconnected terminal";
                terminal.transform.SetParent(trainer,false); terminal.transform.localPosition=new Vector3(x,.017f,0);
                terminal.transform.localScale=new Vector3(.023f,.007f,.023f);
                terminal.GetComponent<Renderer>().sharedMaterial=trainerMetal; targets[terminal.GetComponent<Collider>()]=8;
                SafetyPart(trainer,"Recessed screw slot",new Vector3(x,.0242f,0),new Vector3(.017f,.0006f,.0025f),inset,8);
            }
            trainer.gameObject.SetActive(false);
        }
        void SafetyPart(Transform root,string name,Vector3 position,Vector3 size,Material material,int target)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube); part.name=name; part.transform.SetParent(root,false);
            part.transform.localPosition=position; part.transform.localScale=size;
            part.GetComponent<Renderer>().sharedMaterial=material; targets[part.GetComponent<Collider>()]=target;
        }
        static Material PropMaterial(string name,Color color)
        {
            var value=new Material(Shader.Find("Universal Render Pipeline/Lit")); value.name=name; value.color=color;
            value.SetFloat("_Smoothness",.24f); return value;
        }
        LineRenderer Line(string name,int count)
        {
            var obj=new GameObject(name); obj.transform.SetParent(fixtures,false); var line=obj.AddComponent<LineRenderer>();
            line.sharedMaterial=accent; line.useWorldSpace=true; line.startWidth=line.endWidth=.003f; line.positionCount=count; line.loop=true; line.enabled=false; line.numCornerVertices=2; return line;
        }
        static Material Material(string name,Color color)
        {
            var value=new Material(Shader.Find("Universal Render Pipeline/Unlit")); value.name=name; value.color=color; return value;
        }
    }
}

