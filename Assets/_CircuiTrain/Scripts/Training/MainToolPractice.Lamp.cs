using System;
using CircuiTrain.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        Transform lampRoot, lampSwitch, switchLever;
        readonly Transform[] lampTerminals=new Transform[2], lampSlots=new Transform[2], wireEnds=new Transform[2];
        readonly Transform[] unpreparedSleeves=new Transform[2];
        readonly LineRenderer[] lampWires=new LineRenderer[2];
        Renderer bulbRenderer;
        Material bulbMaterial,ceramic;
        Light lampLight;
        readonly Vector3[][] lampWireRoutes={new Vector3[8],new Vector3[8]};
        LineRenderer lampSelection;
        Material selectionMaterial;
        InputAction lampNext,lampPrevious,lampChoose;
        Quaternion[] lampRestRotations;
        int lampFocused=-1;
        bool lampPointer=true,lampSelectionArmed;
        string lampFeedback="";
        Vector2 lampLastPointer;
        public FocusTarget LampFocus { get; private set; }
        public bool LampVisible => session?.IsLampMission==true || LocationFixtureVisible;
        public bool LampActive => session?.IsLampMission==true && (session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.Refresher || session.Stage==TrainingStage.GuidedLamp || session.Stage==TrainingStage.ShortCircuitPractice);
        public Vector3 LampSwitchPosition => lampSwitch.position;
        public bool LampIsLit => lampLight!=null && lampLight.enabled;
        public int LampFocusedTarget => lampFocused;
        public Vector3 LampToolPosition(int tool) => BoundsOf(tool).center;
        Vector3 LampOperationOrigin {
            get {
                int step=session.LampState.Step;
                float x=step<2 ? -.39f : step==2 || step>=6 ? -.13f : step<5 ? .13f : .39f;
                return origin+new Vector3(x,0,0);
            }
        }
        string LampInstruction {
            get {
                var state=session.LampState;
                if(state.Lit) return "The bulb is on. Connection complete.";
                if(state.ReadyToPower) return "Contacts checked. Flip the switch on the battery pack.";
                if(!Controlling) return string.IsNullOrEmpty(lampFeedback) ? state.Cue:lampFeedback;
                return State.Controlled ? ControlledInstruction(State):State.Using ? "Using the tool…" : "Point at the highlighted target, then Use.";
            }
        }
        void BuildLampFixture()
        {
            lampRestRotations=new Quaternion[tools.Length];
            for(int i=0;i<tools.Length;i++) lampRestRotations[i]=tools[i].transform.rotation;
            ceramic=Mat("Lamp ceramic",new Color(.84f,.82f,.74f));
            bulbMaterial=Mat("Training bulb",new Color(.58f,.60f,.57f));
            bulbMaterial.EnableKeyword("_EMISSION");
            lampRoot=new GameObject("Single battery lamp assembly").transform; lampRoot.SetParent(fixture,false);
            LampShape("Lamp trainer base",PrimitiveType.Cube,new Vector3(0,-.043f,.06f),new Vector3(1.04f,.035f,.55f),teal);
            LampShape("Ceramic lamp holder",PrimitiveType.Cylinder,new Vector3(.10f,.025f,.16f),new Vector3(.19f,.035f,.19f),ceramic);
            LampShape("Bulb screw base",PrimitiveType.Cylinder,new Vector3(.10f,.09f,.16f),new Vector3(.075f,.04f,.075f),metal);
            for(int i=0;i<4;i++) LampShape("Bulb base thread "+i,PrimitiveType.Cylinder,new Vector3(.10f,.065f+i*.015f,.16f),new Vector3(.083f,.003f,.083f),dark);
            LampShape("Bulb neck",PrimitiveType.Sphere,new Vector3(.10f,.135f,.16f),new Vector3(.10f,.14f,.10f),bulbMaterial);
            bulbRenderer=LampShape("Lamp bulb",PrimitiveType.Sphere,new Vector3(.10f,.225f,.16f),new Vector3(.18f,.20f,.18f),bulbMaterial).GetComponent<Renderer>();
            var lightObject=new GameObject("Bulb glow"); lightObject.transform.SetParent(lampRoot,false); lightObject.transform.localPosition=new Vector3(.10f,.27f,.16f);
            lampLight=lightObject.AddComponent<Light>(); lampLight.type=LightType.Point; lampLight.range=1.4f; lampLight.intensity=.18f; lampLight.color=new Color(1,.76f,.36f); lampLight.shadows=LightShadows.None; lampLight.enabled=false;
            LampShape("Battery pack",PrimitiveType.Cube,new Vector3(-.33f,.018f,.17f),new Vector3(.22f,.09f,.19f),black);
            LampShape("Battery cap",PrimitiveType.Cube,new Vector3(-.33f,.066f,.17f),new Vector3(.19f,.01f,.16f),ceramic);
            LampText("Battery label","BATTERY TRAINER",new Vector3(-.33f,.073f,.215f),.0025f);
            BuildRockerSwitch();
            for(int i=0;i<2;i++) {
                float x=-.13f+i*.52f;
                BuildTerminal(lampRoot,"Lamp terminal clamp "+i,new Vector3(x,0,0)).localRotation=WireRotation;
                lampTerminals[i]=BuildFastener(lampRoot,"Lamp terminal screw "+i,new Vector3(x,LooseScrewHeight,0),out lampSlots[i]);
                wireEnds[i]=BuildPreparedWire(lampRoot,"Prepared wire end "+i,Vector3.zero,i==0 ? red:black,out _);
                wireEnds[i].localRotation=WireRotation;
                unpreparedSleeves[i]=BuildSleeve(wireEnds[i],"Unprepared wire insulation "+i,Vector3.zero,i==0 ? red:black,false);
                lampWires[i]=Lead("Lamp wire "+i,i==0 ? red:black); lampWires[i].transform.SetParent(lampRoot,false);
                lampWires[i].startWidth=lampWires[i].endWidth=.009f;
                LampShape("Battery output socket "+i,PrimitiveType.Cylinder,new Vector3(-.38f+i*.10f,.017f,.073f),new Vector3(.026f,.006f,.026f),i==0 ? red:black).localRotation=Quaternion.Euler(90,0,0);
                var holderLead=Lead("Fixed lamp-holder lead "+i,i==0 ? red:black); holderLead.transform.SetParent(lampRoot,false);
                holderLead.startWidth=holderLead.endWidth=.006f;
                float side=i==0 ? -.022f:.222f, socket=i==0 ? .003f:.197f;
                var holderSocket=LampShape("Lamp-holder side socket "+i,PrimitiveType.Cylinder,new Vector3(socket,.029f,.16f),new Vector3(.012f,.003f,.012f),metal);
                holderSocket.localRotation=Quaternion.Euler(0,0,90);
                DrawLampRoute(holderLead,new[]{
                    origin+new Vector3(x,-.010f,.024f),origin+new Vector3(x,-.010f,.05f),
                    origin+new Vector3(side,-.010f,.05f),origin+new Vector3(side,-.010f,.16f),
                    origin+new Vector3(side,.029f,.16f),origin+new Vector3(socket-.003f*(i==0 ? 1:-1),.029f,.16f)
                });
            }
            lampSelection=Lead("Current lamp selection",amber); lampSelection.transform.SetParent(fixture,false);
            selectionMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            selectionMaterial.name="Workshop tool selection gold"; selectionMaterial.color=new Color(1,.76f,.18f);
            lampSelection.sharedMaterial=selectionMaterial;
            lampSelection.loop=true; lampSelection.positionCount=4; lampSelection.startWidth=lampSelection.endWidth=.004f; lampSelection.enabled=false;
            var focusObject=new GameObject("Lamp assembly focus"); focusObject.transform.SetParent(fixture,false); focusObject.transform.localPosition=new Vector3(0,.08f,0);
            var pose=new GameObject("Lamp close camera").transform; pose.SetParent(fixture,false); pose.localPosition=new Vector3(0,1.08f,-1.16f); pose.LookAt(origin+new Vector3(0,.04f,-.04f));
            LampFocus=focusObject.AddComponent<FocusTarget>(); LampFocus.Configure("One bulb connection",pose,Vector3.zero,false);
            lampNext=controls.AddAction("NextLampTool",InputActionType.Button,"<Gamepad>/dpad/right");
            lampNext.AddBinding("<Keyboard>/rightArrow"); lampNext.AddBinding("<Keyboard>/upArrow");
            lampNext.AddBinding("<Gamepad>/leftStick/right"); lampNext.AddBinding("<Gamepad>/leftStick/up");
            lampPrevious=controls.AddAction("PreviousLampTool",InputActionType.Button,"<Gamepad>/dpad/left");
            lampPrevious.AddBinding("<Keyboard>/leftArrow"); lampPrevious.AddBinding("<Keyboard>/downArrow");
            lampPrevious.AddBinding("<Gamepad>/leftStick/left"); lampPrevious.AddBinding("<Gamepad>/leftStick/down");
            lampChoose=controls.AddAction("ChooseLampTool",InputActionType.Button,"<Gamepad>/buttonSouth"); lampChoose.AddBinding("<Keyboard>/enter");
            lampRoot.gameObject.SetActive(false);
        }
        void BuildRockerSwitch()
        {
            lampSwitch=Group(lampRoot,"Battery power switch target",new Vector3(-.33f,.076f,.13f));
            var hit=lampSwitch.gameObject.AddComponent<BoxCollider>(); hit.size=new Vector3(.055f,.035f,.075f);
            MeshPart(lampSwitch,"Battery switch bezel",BevelledBox("Moulded switch flange",new Vector3(.044f,.007f,.066f),.002f),black,new Vector3(0,-.003f,0));
            Part(lampSwitch,"Switch panel recess",PrimitiveType.Cube,new Vector3(0,.001f,0),new Vector3(.032f,.003f,.054f),dark);
            switchLever=Group(lampSwitch,"Rocker switch paddle",new Vector3(0,.003f,0));
            MeshPart(switchLever,"Rocker moulded actuator",BevelledBox("Bevelled rocker actuator",new Vector3(.027f,.011f,.050f),.002f),ceramic,Vector3.zero);
            Part(switchLever,"Rocker on mark",PrimitiveType.Cube,new Vector3(0,.0058f,-.013f),new Vector3(.0012f,.0004f,.006f),black);
            MeshPart(switchLever,"Rocker off mark",Revolve("Recessed rocker O mark",new Vector2(.0021f,0),new Vector2(.0029f,0),new Vector2(.0029f,.0003f),new Vector2(.0021f,.0003f),new Vector2(.0021f,0)),black,new Vector3(0,.0056f,.013f));
        }
        Mesh BevelledBox(string name,Vector3 size,float bevel)
        {
            var vertices=new System.Collections.Generic.List<Vector3>(); var indices=new System.Collections.Generic.List<int>();
            // Separate faces retain the crisp moulded bevels under workshop lighting.
            var rings=new Vector3[4][];
            for(int ring=0;ring<4;ring++) {
                float inset=ring==0 || ring==3 ? bevel:0;
                float x=size.x*.5f-inset,z=size.z*.5f-inset;
                float y=ring==0 ? -size.y*.5f:ring==1 ? -size.y*.5f+bevel:ring==2 ? size.y*.5f-bevel:size.y*.5f;
                rings[ring]=new[]{new Vector3(-x+bevel,y,-z),new Vector3(x-bevel,y,-z),new Vector3(x,y,-z+bevel),new Vector3(x,y,z-bevel),new Vector3(x-bevel,y,z),new Vector3(-x+bevel,y,z),new Vector3(-x,y,z-bevel),new Vector3(-x,y,-z+bevel)};
            }
            for(int ring=0;ring<3;ring++) for(int corner=0;corner<8;corner++) {
                int next=(corner+1)%8,start=vertices.Count;
                vertices.AddRange(new[]{rings[ring][corner],rings[ring+1][corner],rings[ring+1][next],rings[ring][next]});
                indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            for(int cap=0;cap<2;cap++) for(int corner=0;corner<8;corner++) {
                int start=vertices.Count; var ring=rings[cap==0 ? 0:3];
                vertices.AddRange(new[]{new Vector3(0,ring[0].y,0),ring[corner],ring[(corner+1)%8]});
                indices.AddRange(cap==0 ? new[]{start,start+1,start+2}:new[]{start,start+2,start+1});
            }
            return Geometry(name,vertices,indices);
        }
        // Rounded polyline corners stay inside their control triangles, with exact connector endpoints.
        void DrawLampRoute(LineRenderer line,Vector3[] route)
        {
            const int samples=4; const float radius=.018f;
            int count=2+(route.Length-2)*(samples+1);
            if(line.positionCount!=count) line.positionCount=count;
            int index=0; line.SetPosition(index++,route[0]);
            for(int corner=1;corner<route.Length-1;corner++) {
                var point=route[corner]; var before=route[corner-1]-point; var after=route[corner+1]-point;
                float a=before.magnitude,b=after.magnitude;
                var entry=point+before*(a>.0001f ? Mathf.Min(radius,a*.45f)/a:0);
                var exit=point+after*(b>.0001f ? Mathf.Min(radius,b*.45f)/b:0);
                line.SetPosition(index++,entry);
                for(int sample=1;sample<=samples;sample++) {
                    float t=sample/(float)samples,u=1-t;
                    line.SetPosition(index++,u*u*entry+2*u*t*point+t*t*exit);
                }
            }
            line.SetPosition(index,route[route.Length-1]);
        }
        Transform LampShape(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var shape=Shape(name,type,position,scale,material); shape.SetParent(lampRoot,false); shape.localPosition=position; return shape;
        }
        TextMesh LampText(string name,string value,Vector3 position,float size)
        {
            var obj=new GameObject(name); obj.transform.SetParent(lampRoot,false); obj.transform.localPosition=position; obj.transform.localRotation=Quaternion.Euler(90,0,0);
            var label=obj.AddComponent<TextMesh>(); label.text=value; label.fontSize=48; label.characterSize=size; label.anchor=TextAnchor.MiddleCenter; label.color=Color.white; return label;
        }
        void ArrangeLampTools()
        {
            lampFeedback="";
            for(int i=0;i<tools.Length;i++) {
                tools[i].transform.rotation=lampRestRotations[i];
                var bounds=BoundsOf(i);
                SetCenter(i,origin+new Vector3(-.78f+i*.52f,bounds.extents.y-.035f,-.34f));
            }
            lampFocused=0;
            if(jaws[2]!=null) jaws[2].SetGrip(0); if(jaws[3]!=null) jaws[3].SetGrip(0);
        }
        void SyncLampFixture()
        {
            if(lampRoot==null) return;
            foreach(Transform part in guide) part.gameObject.SetActive(!LampVisible || part.name.StartsWith("Wire guide",StringComparison.Ordinal));
            lampRoot.gameObject.SetActive(LampVisible);
            fixture.Find("Practice mat").gameObject.SetActive(!LampVisible);
            if(!LampVisible) {
                sampleHome=origin;
                targetMarker.transform.position=origin+Vector3.down*.017f;
                guide.position=GuidePosition;
                firstContact.position=origin+Vector3.down*.011f; secondMarker.transform.position=origin+new Vector3(.195f,-.011f,0);
                sleeve.GetComponent<Renderer>().sharedMaterial=red; wireJacket.GetComponent<Renderer>().sharedMaterial=red;
                return;
            }
            int step=session.LampState.Step;
            sampleHome=OperationOrigin;
            targetMarker.transform.position=OperationOrigin+Vector3.down*.017f;
            guide.position=GuidePosition;
            firstContact.position=Point(0,0); secondMarker.transform.position=Point(.65f,0);
            // The lamp's real screw heads are the contacts; practice-pad meshes would cover them.
            firstContact.gameObject.SetActive(false); secondMarker.gameObject.SetActive(false);
            screw.position=OperationOrigin+Vector3.up*LooseScrewHeight;
            practiceTerminal.gameObject.SetActive(false);
            sample.position=sampleHome; sleeve.position=sampleHome;
            sleeve.GetComponent<Renderer>().sharedMaterial=step<3 ? red:black;
            wireJacket.GetComponent<Renderer>().sharedMaterial=step<3 ? red:black;
            bool operating=(LampActive && step<7 || BridgeVisible) && !session.Paused;
            targetMarker.gameObject.SetActive(operating);
            if(LocationFixtureVisible && !InLesson)
                foreach(var part in new[]{screw,slot,sample,sleeve,wireJacket,guide,display,firstContact,secondMarker.transform,reading.transform}) part.gameObject.SetActive(false);
            if(step>=7 || session.Stage==TrainingStage.Result) {
                foreach(var part in new[]{screw,slot,sample,sleeve,wireJacket,guide,display,firstContact,secondMarker.transform,reading.transform}) part.gameObject.SetActive(false);
                meterLeads.Rest();
            }
        }
        void UpdateLampSelection()
        {
            if(session.Paused || session.SavePending) return;
            // Resume and stage-transition confirms belong to their prior screen. A fresh
            // release is required before selecting another tool or powering the trainer.
            if(!lampSelectionArmed) {
                if(!lampChoose.IsPressed() && !(Mouse.current?.leftButton.isPressed ?? false)) lampSelectionArmed=true;
                return;
            }
            var cursor=pointer.ReadValue<Vector2>();
            int railTarget=RailToolAt(cursor);
            // The visible rack is a selection surface even if a stale UI raycast reports a HUD hit.
            bool overUi=railTarget<0 && (EventSystem.current?.IsPointerOverGameObject() ?? false);
            if((cursor-lampLastPointer).sqrMagnitude>1) lampPointer=true;
            lampLastPointer=cursor;
            if(lampNext.WasPressedThisFrame() || lampPrevious.WasPressedThisFrame()) {
                lampPointer=false; int step=lampNext.WasPressedThisFrame() ? 1:-1;
                int count=LampActive ? 5:4;
                lampFocused=lampFocused<0 ? (step>0 ? 0:count-1):(lampFocused+step+count)%count;
                WorkshopSoundPlayer.Play(WorkshopCue.Select);
                PresentationChanged?.Invoke();
            }
            int pointerTarget=-1;
            if(lampPointer && !overUi) {
                int target=railTarget; float nearest=float.PositiveInfinity;
                foreach(var hit in Physics.RaycastAll(view.ScreenPointToRay(cursor),15f)) {
                    int item=LampActive && hit.collider.transform==lampSwitch ? 4:Array.IndexOf(tools,hit.collider.GetComponentInParent<FocusTarget>());
                    if(railTarget<0 && item>=0 && hit.distance<nearest) { target=item; nearest=hit.distance; }
                }
                pointerTarget=target;
                if(target>=0 && lampFocused!=target) { lampFocused=target; WorkshopSoundPlayer.Play(WorkshopCue.Select); }
            }
            bool mousePress=Mouse.current?.leftButton.wasPressedThisFrame==true && !overUi && pointerTarget>=0;
            if(lampFocused>=0 && (mousePress || lampChoose.WasPressedThisFrame())) {
                lampFeedback="";
                if(lampFocused==4) {
                    bool accepted=session.LampPower(true);
                    WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Switch:WorkshopCue.Error);
                    if(!accepted) lampFeedback="Finish both connections and the meter check first.";
                } else if(BridgeActive && !session.BridgeSelectTool(lampFocused)) {
                    WorkshopSoundPlayer.Play(WorkshopCue.Error); lampFeedback="Choose the pliers to lift out the bridge.";
                } else if(LampActive && !session.LampSelectTool(lampFocused)) {
                    WorkshopSoundPlayer.Play(WorkshopCue.Error);
                    lampFeedback="Use the "+HubToolsAssessment.ToolNames[session.LampState.Tool].ToLowerInvariant()+" for this step.";
                } else {
                    if(!LampActive && !BridgeActive) session.PracticeChoice(lampFocused);
                    if(State?.Selected==true) { Send(ToolPracticeAction.BeginControl); meterNavigation=true; BeginToolMovement(cursor); }
                    WorkshopSoundPlayer.Play(State?.Selected==true ? WorkshopCue.Select:WorkshopCue.Error);
                }
                PresentationChanged?.Invoke();
            }
        }
        void PresentLamp()
        {
            lampRoot.Find("Battery label").gameObject.SetActive(!ControlledMeterVisible);
            var state=session.LampState; int step=state.Step;
            for(int i=0;i<2;i++) {
                bool stripped=step>i*3, placed=step>i*3+1, tightened=step>i*3+2;
                Vector3 end=origin+new Vector3(-.39f+i*.52f+(placed ? .26f:0),0,0)+(placed ? WireSeatOffset:Vector3.zero);
                if(step==i*3+1 && State?.Using==true) end=sample.position;
                else if(step==i*3+1 && State?.Engaged==true && State.Grip>=.8f) end=sample.position;
                wireEnds[i].position=end;
                SetPreparedWireBend(wireEnds[i],placed ? 1:0);
                bool activeWire=(step==i*3 || step==i*3+1) && LampActive;
                wireEnds[i].gameObject.SetActive(!activeWire);
                unpreparedSleeves[i].gameObject.SetActive(!stripped);
                Vector3 tail=end+WireRotation*Vector3.forward*.20f;
                // The black run passes beneath the moving red jacket; the red supply
                // stays above it at cable crossings, including while the pliers lower.
                float lane=i==0 ? -.135f:-.190f,height=i==0 ? .007f:-.017f;
                var route=lampWireRoutes[i];
                route[0]=origin+new Vector3(-.38f+i*.10f,.017f,.071f);
                route[1]=origin+new Vector3(-.38f+i*.10f,.017f,.025f);
                route[2]=origin+new Vector3(-.38f+i*.10f,height,.025f);
                route[3]=origin+new Vector3(-.38f+i*.10f,height,lane);
                route[4]=new Vector3(tail.x,origin.y+height,origin.z+lane);
                route[5]=new Vector3(tail.x,origin.y+height,tail.z-.025f);
                route[6]=tail+Vector3.back*.012f;
                route[7]=tail;
                DrawLampRoute(lampWires[i],route);
                lampTerminals[i].localPosition=new Vector3(-.13f+i*.52f,tightened ? 0:LooseScrewHeight,0);
                bool activeDriver=step==i*3+2 && State?.Selected==true;
                lampTerminals[i].gameObject.SetActive(!activeDriver); lampSlots[i].gameObject.SetActive(!activeDriver);
            }
            lampLight.enabled=state.Lit;
            bulbMaterial.color=state.Lit ? new Color(1,.91f,.57f):new Color(.58f,.60f,.57f);
            bulbMaterial.SetColor("_EmissionColor",state.Lit ? new Color(1,.64f,.20f)*2.4f:Color.black);
            switchLever.localRotation=Quaternion.Euler(state.Lit ? 14:-14,0,0);
            DrawToolSelection();
        }
        void DrawToolSelection()
        {
            lampSelection.enabled=(LampActive || BridgeActive || session.Stage==TrainingStage.Practice) && State?.Selected!=true && lampFocused>=0 && !session.Paused &&
                (!ToolRailVisible || lampFocused==4);
            if(lampSelection.enabled) {
                var bounds=lampFocused==4 ? new Bounds(lampSwitch.position,new Vector3(.055f,.035f,.075f)):BoundsOf(lampFocused);
                var center=bounds.center+Vector3.up*(bounds.extents.y+.015f); var ext=bounds.extents+new Vector3(.018f,0,.018f);
                lampSelection.SetPosition(0,center+new Vector3(-ext.x,0,-ext.z)); lampSelection.SetPosition(1,center+new Vector3(ext.x,0,-ext.z));
                lampSelection.SetPosition(2,center+new Vector3(ext.x,0,ext.z)); lampSelection.SetPosition(3,center+new Vector3(-ext.x,0,ext.z));
            }
        }
    }
}
