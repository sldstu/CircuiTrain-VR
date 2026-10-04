using System;
using System.Linq;
using CircuiTrain.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    /// <summary>Direct tool manipulation on Main's workbench; demonstration uses the same mechanics in a separate state.</summary>
    public sealed partial class MainToolPractice : MonoBehaviour
    {
        IHubTrainingSession session;
        Camera view;
        FocusTarget[] tools;
        Renderer[][] toolRenderers;
        PracticeToolArticulation[] jaws;
        InputActionMap controls;
        InputAction aim, pointer, engage, grip, cancel, turn;
        Transform fixture, screw, slot, sample, sleeve, guide, probe, blackProbe, display, firstContact, wireJacket;
        Transform secondPracticeTerminal, secondPracticeScrew;
        LineRenderer redLead, blackLead;
        Renderer targetMarker, secondMarker;
        TextMesh reading;
        Material teal, amber, dark, metal, copper, red, black, green;
        MeterTestLeads meterLeads;
        Vector3 origin, sampleHome;
        static readonly Quaternion WireRotation=Quaternion.Euler(0,180,0);
        static Vector3 WireSeatOffset => WireRotation*PreparedWireSeatOffset;
        const float LooseScrewHeight=.008f;
        ToolUsePractice demonstration;
        ToolUsePractice practiceState;
        TrainingStage previousStage;
        int previousLesson=-1;
        float nextInput, nextDemo, demoPause;
        bool inputArmed, pointerActive, inputSuspended;
        Vector2 lastPointer;
        FocusTarget operationFocus, selectionFocus;
        public FocusTarget Focus => session?.Stage==TrainingStage.Practice && State?.Selected!=true ? selectionFocus:operationFocus;
        public bool DemoComplete => demonstration?.Completed==true;
        public bool InLesson => LampActive || session!=null && session.MissionId==HubToolsAssessment.MissionId &&
            (session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.Practice);
        public bool Controlling => InLesson && !session.Paused && !session.SavePending &&
            (LampActive || session.Stage==TrainingStage.Practice) && practiceState?.Selected==true && !practiceState.Completed;
        public Vector3 TargetPosition => Point(State?.Controlled==true ? State.TargetX:State?.UseTargetX ?? 0,0);
        public Vector3 GuidePosition => Point(.65f,0);
        public Vector3 OperationPoint(float x,float y) => Point(x,y);
        public Vector3 AimPosition => Point(State?.X ?? 0,State?.Y ?? 0);
        public ToolUsePractice State => session?.Stage==TrainingStage.Demonstration ? demonstration : practiceState;
        public event Action PresentationChanged;
        public string Instruction => LampVisible ? LampInstruction : State?.Completed==true ? "Done." :
            State?.Selected!=true ? "Select the tool." : State.Controlled ? ControlledInstruction(State):State.Using ? "Using the tool…" : "Point at the highlighted target, then Use.";
        public string ControlsHint => State?.Completed==true ? "" : Controlling ? ControlledHint(State):"Choose: arrows / stick · Select: click / A";
        public static readonly string[] Explanation = {
            "Screwdriver: tighten the screw.", "Meter: check both marked contacts.",
            "Pliers: position the wire in the clamp.", "Wire stripper: remove insulation to expose copper."
        };

        public void Initialize(IHubTrainingSession training, Camera camera, FocusTarget[] targets, Bounds bench)
        {
            session=training; view=camera; tools=targets;
            toolRenderers=tools.Select(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
            jaws=tools.Select(t=>t.GetComponentInChildren<PracticeToolArticulation>(true)).ToArray();
            origin=new Vector3(bench.center.x,bench.max.y+.075f,bench.center.z-.08f);
            meterLeads=tools[1].GetComponent<MeterTestLeads>();
            if(meterLeads==null || !meterLeads.Complete) throw new InvalidOperationException("Main requires the meter's permanent red and black leads.");
            BuildFixture(); BuildControls(); BuildLampFixture(); BuildToolRail();
        }
        void BuildControls()
        {
            controls=new InputActionMap("WorkshopToolUse");
            aim=controls.AddAction("Aim",InputActionType.Value); aim.expectedControlType="Vector2";
            aim.AddBinding("<Gamepad>/leftStick");
            aim.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            pointer=controls.AddAction("Pointer",InputActionType.PassThrough,"<Mouse>/position"); pointer.expectedControlType="Vector2";
            engage=controls.AddAction("Confirm",InputActionType.Button,"<Mouse>/leftButton"); engage.AddBinding("<Gamepad>/buttonSouth"); engage.AddBinding("<Keyboard>/enter");
            grip=controls.AddAction("Grip",InputActionType.Button,"<Mouse>/rightButton"); grip.AddBinding("<Gamepad>/rightTrigger");
            cancel=controls.AddAction("CancelTool",InputActionType.Button,"<Keyboard>/escape"); cancel.AddBinding("<Gamepad>/buttonEast");
            turn=controls.AddAction("Rotate",InputActionType.Value); turn.expectedControlType="Vector2"; turn.AddBinding("<Gamepad>/leftStick");
            turn.AddCompositeBinding("2DVector").With("Left","<Keyboard>/leftArrow").With("Up","<Keyboard>/upArrow").With("Right","<Keyboard>/rightArrow").With("Down","<Keyboard>/downArrow");
        }
        public void Sync()
        {
            if(fixture==null) return;
            bool hadSelection=practiceState?.Selected==true;
            practiceState=LampVisible ? session.LampState.Practice : session.ToolPractice;
            fixture.gameObject.SetActive(InLesson || LampVisible);
            int presentationStep=LampVisible ? 10+session.LampState.Step : session.Lesson;
            if(previousStage!=session.Stage || previousLesson!=presentationStep) {
                ResetControlledMeter();
                previousStage=session.Stage; previousLesson=presentationStep;
                inputArmed=false; pointerActive=false; pointerAimPending=false;
                lastPointer=Mouse.current?.position.ReadValue() ?? Vector2.zero;
                if(session.Stage==TrainingStage.Demonstration) Replay();
                if(session.Stage==TrainingStage.Practice || LampActive) controls.Enable(); else controls.Disable();
                ConfigureFixture(LampVisible ? session.LampState.Tool : Math.Clamp(session.Lesson,0,3));
                if(LampVisible) ArrangeLampTools();
            }
            SyncLampFixture();
            if(State?.Selected!=true) {
                ResetControlledMeter();
                if(hadSelection && InLesson) ArrangeLampTools();
            }
            if(isActiveAndEnabled && InLesson && (session.Stage==TrainingStage.Practice || LampActive) && !controls.enabled) controls.Enable();
        }
        public void Replay()
        {
            ResetControlledMeter();
            demonstration=new ToolUsePractice(Math.Clamp(session.Lesson,0,3),true);
            demonstration.Select(demonstration.Tool); demonstration.Apply(ToolPracticeAction.BeginControl);
            demoTurn=0; demoPause=Time.unscaledTime+.85f; nextDemo=demoPause;
            PresentationChanged?.Invoke();
        }
        void OnEnable() { if(session!=null) Sync(); }
        void OnDisable()
        {
            controls?.Disable();
            ReleaseForInterruption();
        }
        void ReleaseForInterruption()
        {
            if(LampActive) session.LampCancel();
            else if(session!=null && session.Stage==TrainingStage.Practice && session.ToolPractice.Selected)
                session.PracticeInput(session.ToolPractice.Controlled ? ToolPracticeAction.CancelSelection:ToolPracticeAction.CancelUse);
            ResetControlledMeter();
            if(session!=null && InLesson) ArrangeLampTools();
            inputArmed=false;
        }
        void OnApplicationFocus(bool focused) { inputSuspended=!focused; if(!focused) ReleaseForInterruption(); }
        void OnApplicationPause(bool paused) { inputSuspended=paused; if(paused) ReleaseForInterruption(); }
        void OnDestroy()
        {
            controls?.Dispose();
            DisposeControlledMeter();
            foreach(var mesh in workpieceMeshes) if(mesh!=null) Destroy(mesh);
            foreach(var material in new[]{teal,amber,dark,metal,copper,red,black,green,bulbMaterial,ceramic,selectionMaterial}) if(material!=null) Destroy(material);
        }
        bool Send(ToolPracticeAction action,float amount=0)
        {
            int beforePhase=State?.Phase ?? 0;
            bool accepted=LampActive ? session.LampInput(action,Mathf.Clamp(amount,-.10f,.10f))
                : session.PracticeInput(action,Mathf.Clamp(amount,-.10f,.10f));
            if(action==ToolPracticeAction.Use || action==ToolPracticeAction.Engage) UiSoundDirector.PlayGlobal(accepted ? UiSoundKit.Cue.Toggle:UiSoundKit.Cue.Error);
            if(action==ToolPracticeAction.AdvanceUse && accepted && (State?.Completed==true || State?.Phase>beforePhase || State?.Selected!=true)) UiSoundDirector.PlayGlobal(UiSoundKit.Cue.Confirm);
            if(action==ToolPracticeAction.Release) UiSoundDirector.PlayGlobal(accepted ?
                (State?.Completed==true || State?.Phase>beforePhase ? UiSoundKit.Cue.Confirm:UiSoundKit.Cue.Press):UiSoundKit.Cue.Error);
            if(action>=ToolPracticeAction.LockTarget && action<=ToolPracticeAction.ActivateMeter && action!=ToolPracticeAction.GripRelease)
                UiSoundDirector.PlayGlobal(accepted ? UiSoundKit.Cue.Toggle:UiSoundKit.Cue.Error);
            if(accepted && (State?.Completed==true || State?.Phase>beforePhase)) UiSoundDirector.PlayGlobal(UiSoundKit.Cue.Confirm);
            return accepted;
        }
        Vector3 PointerPoint(Vector2 point)
        {
            var ray=view.ScreenPointToRay(point);
            return new Plane(Vector3.up,OperationOrigin).Raycast(ray,out float distance) ? ray.GetPoint(distance):AimPosition;
        }
        public Vector3 VisualToolTip(int tool)
        {
            if(jaws[tool]!=null) return jaws[tool].Tip.position;
            var bounds=BoundsOf(tool);
            return new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        }
        void LateUpdate()
        {
            UpdateToolRailPresentation();
            targetMarker.gameObject.SetActive(InLesson && State?.Selected==true);
            if(InLesson && State?.Selected==true) Present(State);
            else { ResetControlledMeter(); meterLeads.Rest(); }
            if(LampVisible) PresentLamp();
            else DrawToolSelection();
        }
        Vector3 OperationOrigin => LampVisible ? LampOperationOrigin : origin;
        float AimWidth => LampVisible ? session.LampState.Tool==1 ? .80f:.40f : .30f;
        Vector3 Point(float x,float y) => OperationOrigin+new Vector3(x*AimWidth,0,y*.24f);
        void Present(ToolUsePractice p)
        {
            if(p.Controlled) { PresentControlled(p); return; }
            targetMarker.transform.position=Point(p.UseTargetX,0)+Vector3.down*.017f;
            targetMarker.sharedMaterial=p.CanUse || p.Using || p.Completed ? green:amber;
            Vector3 contact=Point(p.X,p.Y);
            if(p.Tool==2 && p.Using) contact=PlacementPosition(p.Progress);
            float lift=p.Using ? .075f*Mathf.Clamp01(1-p.Progress/.18f) : p.Engaged || p.Completed ? 0:.075f;
            if(p.Tool==0) {
                var t=tools[0].transform; t.rotation=Quaternion.Euler(0,180+p.Progress*720,0);
                SetTip(0,contact+Vector3.up*(lift-.0007f+LooseScrewHeight*(1-p.Progress)),true);
                screw.position=OperationOrigin+Vector3.up*(LooseScrewHeight*(1-p.Progress)); screw.localRotation=Quaternion.Euler(0,p.Progress*720,0);
            } else if(p.Tool==1) {
                SetCenter(1,origin+(LampVisible ? new Vector3(-.70f,.055f,-.34f):new Vector3(-.33f,.055f,.10f)));
                if(LampVisible) SetCenter(0,origin+new Vector3(-.90f,BoundsOf(0).extents.y-.035f,-.34f));
                meterLeads.UseContacts(p.Phase==0 ? contact+Vector3.up*(lift+.0028f):Point(0,0)+Vector3.up*.0028f,
                    p.Phase==1 ? contact+Vector3.up*(lift+.0028f):Point(.8f,-.65f)+Vector3.up*.025f);
                reading.text=p.Completed ? "CONTACTS OK" : p.Engaged ? "CONTACT" : "TRAINER";
                secondMarker.sharedMaterial=p.Phase==1 && p.Aligned ? green:red;
                var meter=BoundsOf(1);
                display.position=new Vector3(meter.center.x,meter.max.y+.001f,meter.center.z+meter.size.z*.30f);
                reading.transform.position=display.position+Vector3.up*.002f;
            } else {
                var t=tools[p.Tool].transform;
                if(jaws[p.Tool]!=null) jaws[p.Tool].SetGrip(p.Grip);
                // These imported meshes are laid flat with their working end toward the sample.
                t.rotation=p.Tool==3 ? Quaternion.Euler(0,0,-90) : Quaternion.Euler(-90,180,0);
                var tip=contact+Vector3.up*lift;
                if(p.Tool==2) tip+=Vector3.back*.030f;
                if(p.Tool==2 && p.Completed) tip+=Vector3.back*.08f+Vector3.up*.04f;
                if(p.Tool==3) tip+=Vector3.forward*p.Progress*.095f;
                SetTip(p.Tool,tip,false);
                if(p.Tool==2) {
                    sample.position=p.Using && p.Progress>=.2f || p.Engaged && p.Grip>=.8f ? contact : p.Completed ? GuidePosition+WireSeatOffset:sampleHome;
                    SetPreparedWireBend(sample,p.Completed ? 1:Mathf.Clamp01((p.Progress-.72f)/.28f));
                } else { sample.position=sampleHome; sleeve.position=sampleHome+Vector3.forward*p.Progress*.095f; SetPreparedWireBend(sample,0); }
            }
        }
        Vector3 PlacementPosition(float progress)
        {
            var seat=GuidePosition+WireSeatOffset;
            var side=seat+Vector3.right*.020f;
            // Carry the straight end above the head, lower outside it, slide the straight
            // copper alongside the shaft, then form the hook beneath the loosened head.
            if(progress<.28f) return sampleHome+Vector3.up*(.025f*Mathf.Clamp01((progress-.20f)/.08f));
            if(progress<.48f) return Vector3.Lerp(sampleHome+Vector3.up*.025f,side+Vector3.up*.025f,(progress-.28f)/.20f);
            if(progress<.60f) return side+Vector3.up*(.025f*(1-(progress-.48f)/.12f));
            return Vector3.Lerp(side,seat,Mathf.Clamp01((progress-.60f)/.12f));
        }
        void SetCenter(int index,Vector3 center)
        {
            var bounds=BoundsOf(index); tools[index].transform.position+=center-bounds.center;
        }
        void SetTip(int index,Vector3 tip,bool upright)
        {
            if(jaws[index]!=null) { tools[index].transform.position+=tip-jaws[index].Tip.position; return; }
            var bounds=BoundsOf(index);
            tools[index].transform.position+=tip-(upright ? new Vector3(bounds.center.x,bounds.min.y,bounds.center.z) : new Vector3(bounds.center.x,bounds.center.y,bounds.max.z));
        }
        Bounds BoundsOf(int index)
        {
            if(index==1 && meterLeads!=null) return meterLeads.BodyBounds;
            var meshes=toolRenderers[index]; var bounds=meshes[0].bounds;
            for(int i=1;i<meshes.Length;i++) bounds.Encapsulate(meshes[i].bounds); return bounds;
        }
        void BuildFixture()
        {
            teal=Mat("Practice mat",new Color(.04f,.24f,.24f)); amber=Mat("Target amber",new Color(1,.66f,.12f));
            dark=Mat("Fixture charcoal",new Color(.055f,.07f,.08f)); metal=Mat("Practice steel",new Color(.6f,.66f,.68f));
            copper=Mat("Disconnected sample copper",new Color(.75f,.36f,.12f)); red=Mat("Red probe",new Color(.8f,.045f,.03f));
            black=Mat("Black probe",new Color(.015f,.02f,.025f)); green=Mat("Aligned",new Color(.22f,.9f,.5f));
            metal.SetFloat("_Metallic",.85f); metal.SetFloat("_Smoothness",.62f);
            copper.SetFloat("_Metallic",.8f); copper.SetFloat("_Smoothness",.45f);
            fixture=new GameObject("Hands-on trainer").transform; fixture.SetParent(transform,false); fixture.position=origin;
            Shape("Practice mat",PrimitiveType.Cube,new Vector3(0,-.055f,0),new Vector3(.83f,.025f,.55f),teal);
            var focusObject=new GameObject("Tool practice focus"); focusObject.transform.SetParent(fixture,false); focusObject.transform.localPosition=new Vector3(0,.09f,0);
            var pose=new GameObject("Practice camera pose").transform; pose.SetParent(fixture,false); pose.localPosition=new Vector3(.07f,.62f,-.60f);
            pose.rotation=Quaternion.LookRotation(origin+Vector3.up*.06f-pose.position,Vector3.up);
            operationFocus=focusObject.AddComponent<FocusTarget>(); operationFocus.Configure("Disconnected practice board",pose,Vector3.zero,false);
            var row=Group(fixture,"Tool row focus",Vector3.zero);
            var rowPose=Group(fixture,"Tool row overhead camera",new Vector3(0,1.34f,-.12f)); rowPose.rotation=Quaternion.Euler(90,0,0);
            selectionFocus=row.gameObject.AddComponent<FocusTarget>(); selectionFocus.Configure("Choose a tool",rowPose,Vector3.zero,false);
            targetMarker=Shape("Target ring",PrimitiveType.Cylinder,new Vector3(0,-.017f,0),new Vector3(.09f,.003f,.09f),amber).GetComponent<Renderer>();
            firstContact=Shape("First trainer contact",PrimitiveType.Cylinder,new Vector3(0,-.011f,0),new Vector3(.055f,.013f,.055f),black);
            practiceTerminal=BuildTerminal(fixture,"Practice terminal clamp",Vector3.zero);
            practiceTerminal.localRotation=WireRotation;
            screw=BuildFastener(fixture,"Practice fastener",Vector3.up*LooseScrewHeight,out slot);
            secondPracticeTerminal=BuildTerminal(fixture,"Second practice terminal clamp",new Vector3(.195f,0,0));
            secondPracticeTerminal.localRotation=WireRotation;
            secondPracticeScrew=BuildFastener(fixture,"Second practice fastener",new Vector3(.195f,LooseScrewHeight,0),out _);
            sampleHome=origin;
            sample=BuildPreparedWire(fixture,"Disconnected insulated wire",Vector3.zero,red,out wireJacket);
            sample.localRotation=WireRotation;
            sleeve=BuildSleeve(fixture,"Marked insulation sleeve",Vector3.zero,red,true);
            sleeve.localRotation=WireRotation*Quaternion.Euler(90,0,0);
            guide=BuildTerminal(fixture,"Wire destination terminal clamp",new Vector3(.195f,0,0));
            guide.localRotation=WireRotation;
            BuildFastener(guide,"Destination clamp screw",Vector3.zero,out _);
            secondMarker=Shape("Second trainer contact",PrimitiveType.Cylinder,new Vector3(.195f,-.011f,0),new Vector3(.065f,.013f,.065f),red).GetComponent<Renderer>();
            probe=meterLeads.PositiveProbe; blackProbe=meterLeads.NegativeProbe;
            redLead=meterLeads.PositiveWire; blackLead=meterLeads.NegativeWire;
            display=Shape("Trainer contact indicator",PrimitiveType.Cube,new Vector3(-.28f,.035f,.02f),new Vector3(.125f,.001f,.045f),black);
            // Keep text outside the thin, nonuniformly scaled screen mesh; rotating under it stretches the glyphs.
            var text=new GameObject("Contact indicator text"); text.transform.SetParent(fixture,false); text.transform.localRotation=Quaternion.Euler(90,0,0);
            reading=text.AddComponent<TextMesh>(); reading.fontSize=48; reading.characterSize=.004f; reading.anchor=TextAnchor.MiddleCenter; reading.color=Color.green;
            fixture.gameObject.SetActive(false);
        }
        void ConfigureFixture(int tool)
        {
            screw.gameObject.SetActive(tool==0); slot.gameObject.SetActive(tool==0);
            secondPracticeTerminal.gameObject.SetActive(tool==0 && !LampVisible); secondPracticeScrew.gameObject.SetActive(tool==0 && !LampVisible);
            practiceTerminal.gameObject.SetActive(tool==0 && !LampVisible);
            sample.gameObject.SetActive(tool>=2); sleeve.gameObject.SetActive(tool==3); guide.gameObject.SetActive(tool==2);
            wireJacket.gameObject.SetActive(tool>=2);
            firstContact.gameObject.SetActive(tool==1);
            reading.gameObject.SetActive(tool==1);
            if(tool!=1) meterLeads.Rest();
            display.gameObject.SetActive(tool==1); secondMarker.gameObject.SetActive(tool==1);
            sample.position=sampleHome; sleeve.position=sampleHome;
        }
        LineRenderer Lead(string name,Material material)
        {
            var obj=new GameObject(name); obj.transform.SetParent(fixture,false); var line=obj.AddComponent<LineRenderer>();
            line.sharedMaterial=material; line.startWidth=line.endWidth=.004f; line.positionCount=12; line.numCornerVertices=2; return line;
        }
        Material Mat(string name,Color color) { var material=new Material(Shader.Find("Universal Render Pipeline/Lit")); material.name=name; material.color=color; return material; }
        Transform Shape(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var obj=GameObject.CreatePrimitive(type); obj.name=name; obj.transform.SetParent(fixture,false); obj.transform.localPosition=position; obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=material; Destroy(obj.GetComponent<Collider>()); return obj.transform;
        }
    }
}
