using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CircuiTrain.Training
{
    /// <summary>Desktop pointer and controller target selection for the disconnected workshop.
    /// All observations pass through IHubTrainingSession. Never grades or supplies correct matches.</summary>
    public sealed class HubWorkshopInteraction : MonoBehaviour
    {
        IHubTrainingSession session;
        HubToolPresentation presentation;
        HubWorkstationCommands commands;
        readonly Collider[] targets = new Collider[HubWorkstationCommands.TargetCount];
        InputAction toggle, navigate, select, inspect, place, returnTool;
        Transform marker;
        TextMesh prompt;
        TrainingStage previousStage;
        string previousLearner;
        bool visible;
        public bool OwnsNavigation { get; private set; }
        public HubWorkstationCommands Commands => commands;
        public event Action Changed;

        public void Initialize(IHubTrainingSession source, HubToolPresentation display)
        {
            session = source; presentation = display; commands = new HubWorkstationCommands(source);
            var root = display.DisplayRoot;
            for(int i=0;i<4;i++) {
                // Hitboxes follow the actual chosen/placed tool, not an invisible copy in the tray.
                targets[i] = Target(root.Find(HubToolsAssessment.ToolIds[i]), "Tool target", Vector3.zero, new Vector3(.49f,.64f,.18f));
                targets[i+4] = Target(root, "Job target " + (i+1), new Vector3(-.99f+i*.66f,.98f,-.1f), new Vector3(.57f,.24f,.18f));
            }
            targets[8] = Target(root,"Inspect board target",new Vector3(-.73f,1.83f,-.1f),new Vector3(1.35f,.28f,.18f));
            targets[9] = Target(root,"Review tray target",new Vector3(.73f,1.83f,-.1f),new Vector3(1.35f,.28f,.18f));
            Label(root,"Board command","INSPECT BOARD",new Vector3(-.73f,1.83f,-.22f),.020f);
            Label(root,"Review command","REVIEW TRAY",new Vector3(.73f,1.83f,-.22f),.020f);
            marker = Label(root,"Workstation focus","[                  ]",Vector3.zero,.04f).transform;
            marker.GetComponent<TextMesh>().color = new Color(1,.7f,.15f);
            prompt = Label(root,"Workstation action prompt","",new Vector3(0,-2.15f,-.25f),.022f);
            toggle = Button("WorkshopNavigation","<Keyboard>/f2","<Gamepad>/leftShoulder");
            navigate = new InputAction("WorkshopNextTarget",InputActionType.Value);
            navigate.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/leftArrow").With("Positive","<Keyboard>/rightArrow");
            navigate.AddCompositeBinding("1DAxis").With("Negative","<Gamepad>/dpad/left").With("Positive","<Gamepad>/dpad/right");
            select = Button("WorkshopSelect","<Mouse>/leftButton","<Keyboard>/enter","<Gamepad>/buttonSouth");
            inspect = Button("WorkshopInspect","<Mouse>/rightButton","<Keyboard>/i","<Gamepad>/buttonNorth");
            place = Button("WorkshopPlace","<Keyboard>/p","<Gamepad>/rightTrigger");
            returnTool = Button("WorkshopReturn","<Keyboard>/delete","<Gamepad>/leftTrigger");
            session.Changed += Refresh;
            SetVisible(false);
        }
        static InputAction Button(string name,params string[] bindings)
        {
            var action=new InputAction(name,InputActionType.Button);
            foreach(var binding in bindings) action.AddBinding(binding);
            return action;
        }
        static Collider Target(Transform parent,string name,Vector3 position,Vector3 size)
        {
            var go=new GameObject(name,typeof(BoxCollider)); go.transform.SetParent(parent,false); go.transform.localPosition=position;
            var collider=go.GetComponent<BoxCollider>(); collider.size=size; return collider;
        }
        static TextMesh Label(Transform parent,string name,string text,Vector3 position,float size)
        {
            var go=new GameObject(name,typeof(TextMesh)); go.transform.SetParent(parent,false); go.transform.localPosition=position;
            var label=go.GetComponent<TextMesh>(); label.text=text; label.characterSize=size; label.fontSize=48;
            label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center; label.color=Color.white; return label;
        }
        public void SetVisible(bool value)
        {
            visible=value;
            foreach(var action in new[]{toggle,navigate,select,inspect,place,returnTool}) {
                if(action==null) continue;
                if(value && isActiveAndEnabled) action.Enable(); else action.Disable();
            }
            if(!value) SetNavigation(false);
            Refresh();
        }
        public void SetNavigation(bool value)
        {
            bool next=value && visible && commands!=null && commands.CanInteract;
            if(next==OwnsNavigation) return;
            OwnsNavigation=next;
            if(OwnsNavigation && EventSystem.current!=null) EventSystem.current.SetSelectedGameObject(null);
            Changed?.Invoke();
        }
        void OnDisable() { SetVisible(false); }
        void OnDestroy()
        {
            if(session!=null) session.Changed-=Refresh;
            foreach(var action in new[]{toggle,navigate,select,inspect,place,returnTool}) action?.Dispose();
        }
        void Refresh()
        {
            if(commands==null) return;
            if(previousStage!=session.Stage || previousLearner!=session.LearnerId) commands.Reset();
            previousStage=session.Stage; previousLearner=session.LearnerId;
            if(!commands.CanInteract && OwnsNavigation) SetNavigation(false);
            foreach(var target in targets) if(target!=null) target.enabled=visible && commands.CanInteract;
            if(marker!=null) marker.gameObject.SetActive(visible && commands.CanInteract);
        }
        void Update()
        {
            if(!visible || commands==null) return;
            if(toggle.WasPressedThisFrame()) SetNavigation(!OwnsNavigation);
            if(!commands.CanInteract) { prompt.text=""; return; }
            if(OwnsNavigation && navigate.WasPerformedThisFrame()) {
                int step=navigate.ReadValue<float>() > 0 ? 1 : -1;
                commands.Focus((commands.FocusedTarget+step+HubWorkstationCommands.TargetCount)%HubWorkstationCommands.TargetCount);
            }
            bool pointerHit=false;
            if(Mouse.current!=null && presentation.ViewCamera.pixelRect.Contains(Mouse.current.position.ReadValue())) {
                var ray=presentation.ViewCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                float nearest=float.PositiveInfinity; int found=-1;
                for(int i=0;i<targets.Length;i++) if(targets[i].enabled && targets[i].gameObject.activeInHierarchy && targets[i].Raycast(ray,out var hit,12) && hit.distance<nearest) { nearest=hit.distance; found=i; }
                pointerHit=found>=0;
                // Mouse motion or a click can focus; a stationary cursor never steals controller focus.
                if(pointerHit && (!OwnsNavigation || Mouse.current.delta.ReadValue().sqrMagnitude>0 || Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) commands.Focus(found);
            }
            bool pointerSelect=Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
            bool pointerInspect=Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame;
            try {
                bool changed=false;
                if(select.WasPressedThisFrame() && (pointerSelect ? pointerHit : OwnsNavigation)) changed=commands.Activate();
                else if(inspect.WasPressedThisFrame() && (pointerInspect ? pointerHit : OwnsNavigation)) changed=commands.Inspect();
                else if(OwnsNavigation && place.WasPressedThisFrame()) changed=commands.Place();
                else if(OwnsNavigation && returnTool.WasPressedThisFrame()) changed=commands.Return();
                if(changed) Changed?.Invoke();
            } catch(Exception ex) { Debug.LogWarning("Workshop action: " + ex.Message); prompt.text="Action could not be saved. Retry using the task controls."; return; }
            marker.position=targets[commands.FocusedTarget].bounds.center+new Vector3(0,0,-.22f);
            string job=commands.SelectedJob<0 ? "Read a job card to choose a slot." : "Job " + (commands.SelectedJob+1) + ": " + Wrap(HubToolsAssessment.Jobs[commands.SelectedJob]);
            prompt.text=commands.FocusLabel+"\n"+(session.Stage==TrainingStage.Practice ? "Choose the tool for the practice task." : job)+"\n"+
                (OwnsNavigation ? "Left/Right: focus | Enter/A: choose | I/Y: inspect\nP/RT: place | Del/LT: return | F2/LB: task controls" : "Click: choose/read | Right click: inspect\nF2 / LB: control workstation");
        }
        static string Wrap(string text) => text.Length>38 ? text.Insert(text.LastIndexOf(' ',38),'\n'.ToString()) : text;
    }
}
