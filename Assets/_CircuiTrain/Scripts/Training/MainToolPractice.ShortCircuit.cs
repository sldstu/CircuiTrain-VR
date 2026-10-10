using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        Transform supplyPlug, faultCopper;
        Transform[] supplyContacts=new Transform[2];
        LineRenderer faultPath;
        WorkshopOperationGuidance shortGlow;
        Material faultInk,faultCopperMaterial;
        float shortDemoTime=-1;
        int shortFocused=4;
        bool shortArmed;
        public bool CinematicInputBlocked { get; set; }
        public bool ShortControlsActive => session!=null && (session.IsShortCircuitMission && (session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.Refresher)
            || session.Stage==TrainingStage.ShortCircuitPractice);
        public bool IsolationMeterActive => ShortControlsActive && !session.ShortState.IsolationVerified;
        public bool ShortDemonstrationVisible => shortDemoTime>=0;
        public Vector3 SupplyPosition => supplyPlug.position;
        public Vector3 FaultPosition => origin+new Vector3(.13f,.04f,0);
        public Vector3 SupplyContactPosition(int contact) => supplyContacts[Mathf.Clamp(contact,0,1)].position;
        public bool FaultPathVisible => faultPath!=null && faultPath.enabled;
        public int ShortFocusedTarget => shortFocused;

        void BuildShortCircuitFixture()
        {
            supplyPlug=Group(lampRoot,"Removable trainer supply plug",new Vector3(-.33f,.021f,.055f));
            Part(supplyPlug,"Insulated supply grip",PrimitiveType.Cube,Vector3.zero,new Vector3(.14f,.034f,.034f),black);
            Part(supplyPlug,"Supply grip rib",PrimitiveType.Cube,new Vector3(0,.020f,0),new Vector3(.105f,.005f,.025f),ceramic);
            for(int i=0;i<2;i++) {
                supplyContacts[i]=Part(lampRoot,"Trainer isolated contact "+i,PrimitiveType.Cylinder,new Vector3(-.28f-i*.10f,.025f,.035f),new Vector3(.015f,.004f,.015f),metal);
            }
            faultCopper=Group(lampRoot,"Unwanted exposed copper contact",new Vector3(.13f,.025f,0));
            faultCopperMaterial=new Material(copper) {name="Stray copper with simulated heat"};
            faultCopperMaterial.EnableKeyword("_EMISSION");
            var strand=Part(faultCopper,"Copper touching the adjacent path",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.007f,.24f,.007f),faultCopperMaterial);
            strand.localRotation=Quaternion.Euler(0,0,90);
            for(int side=-1;side<=1;side+=2) {
                var from=new Vector3(side*.24f,0,0); var to=new Vector3(side*.26f,-.019f,0); var delta=to-from;
                var end=Part(faultCopper,"Bent copper contact "+side,PrimitiveType.Cylinder,(from+to)*.5f,new Vector3(.007f,delta.magnitude*.5f,.007f),faultCopperMaterial);
                end.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);
            }
            faultInk=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="Short current path amber",color=new Color(1,.58f,.12f)};
            faultPath=Lead("Animated unintended current path",faultInk); faultPath.transform.SetParent(lampRoot,false);
            faultPath.startWidth=faultPath.endWidth=.007f; faultPath.numCapVertices=5;
            var glow=new GameObject("Selected circuit part glow"); glow.transform.SetParent(transform,false);
            shortGlow=glow.AddComponent<WorkshopOperationGuidance>();
            faultCopper.gameObject.SetActive(false); faultPath.enabled=false; supplyPlug.gameObject.SetActive(false);
        }
        public void ShowShortDemonstration(float seconds) { shortDemoTime=seconds; }
        public void EndShortDemonstration() { shortDemoTime=-1; shortGlow.Hide(); }
        public void ResetShortSelection() { shortFocused=4; shortArmed=false; }
        public Vector3 ShortTargetPosition(int target) => target<4 ? LampToolPosition(target):target==4 ? SupplyPosition:target==5 ? FaultPosition:LampSwitchPosition;
        bool UpdateShortSelection()
        {
            if(!ShortControlsActive || State?.Selected==true) return false;
            if(!shortArmed) { if(!engage.IsPressed() && !lampChoose.IsPressed()) shortArmed=true; return true; }
            var cursor=pointer.ReadValue<Vector2>();
            bool overUi=RailToolAt(cursor)<0 && (EventSystem.current?.IsPointerOverGameObject() ?? false);
            if(lampNext.WasPressedThisFrame() || lampPrevious.WasPressedThisFrame()) {
                shortFocused=(shortFocused+(lampNext.WasPressedThisFrame() ? 1:6))%7;
                lampFocused=shortFocused<4 ? shortFocused:-1; WorkshopSoundPlayer.Play(WorkshopCue.Select); PresentationChanged?.Invoke();
            }
            if((cursor-lastPointer).sqrMagnitude>1 && !overUi) {
                int rail=RailToolAt(cursor); int selected=rail; float best=85*85;
                if(rail<0) for(int i=4;i<7;i++) {
                    var point=view.WorldToScreenPoint(ShortTargetPosition(i)); float d=((Vector2)point-cursor).sqrMagnitude;
                    if(point.z>0 && d<best) { selected=i; best=d; }
                }
                if(selected>=0 && shortFocused!=selected) { shortFocused=selected; lampFocused=selected<4 ? selected:-1; WorkshopSoundPlayer.Play(WorkshopCue.Select); }
            }
            lastPointer=cursor;
            if(overUi || !(engage.WasPressedThisFrame() || lampChoose.WasPressedThisFrame())) return true;
            bool accepted;
            if(shortFocused==4) accepted=session.ShortState.SourceDisconnected ? session.ShortReconnectSource():session.ShortDisconnectSource();
            else if(shortFocused==5) accepted=session.ShortIdentifyFault(0);
            else if(shortFocused==6) accepted=session.LampPower(!session.ShortState.SwitchOn);
            else if(IsolationMeterActive) accepted=shortFocused==1 && session.ShortSelectIsolationMeter();
            else if(BridgeActive) accepted=session.BridgeSelectTool(shortFocused);
            else accepted=session.LampSelectTool(shortFocused);
            if(State?.Selected==true) { Send(ToolPracticeAction.BeginControl); meterNavigation=true; BeginToolMovement(cursor); }
            WorkshopSoundPlayer.Play(accepted ? shortFocused>=4 ? WorkshopCue.Switch:WorkshopCue.Select:WorkshopCue.Error);
            shortArmed=false; PresentationChanged?.Invoke(); return true;
        }
        bool ApplyCommittedCircuitMistake(ToolPracticeAction action,ToolUsePractice before)
        {
            if(!ShortControlsActive || before==null || !before.Controlled || session.ShortState.IsolationVerified==false || BridgeActive) return false;
            // A real release/lock onto the supply contact can connect the loose end to the wrong path.
            if(before.Tool==2 && before.Grip>.8f && !before.PlacedLocked && (action==ToolPracticeAction.LockTarget || action==ToolPracticeAction.GripRelease)) {
                var tip=Point(before.X,before.Y);
                if(Vector3.Distance(tip,SupplyContactPosition(0))<.065f) return session.ShortSetFault(ShortCircuitFault.CrossedContact);
            }
            // Pulling beyond the taught sleeve length and committing it leaves exposed copper.
            if(before.Tool==3 && before.Grip>.8f && before.Y>.70f && action==ToolPracticeAction.LockTarget)
                return session.ShortSetFault(ShortCircuitFault.ExposedContact);
            return false;
        }
        void PresentShortCircuit()
        {
            if(supplyPlug==null) return;
            bool demo=shortDemoTime>=0;
            bool active=ShortControlsActive || session.IsShortCircuitMission && (session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.Result);
            supplyPlug.gameObject.SetActive(demo || active);
            bool disconnected=demo ? shortDemoTime>=12:active && session.ShortState.SourceDisconnected;
            float plugTravel=demo ? shortDemoTime>=29 ? 1-Mathf.SmoothStep(0,1,(shortDemoTime-29)/2):Mathf.SmoothStep(0,1,(shortDemoTime-12)/3):disconnected ? 1:0;
            supplyPlug.localPosition=new Vector3(-.33f,.021f,Mathf.Lerp(.035f,-.065f,plugTravel));
            bool shorted=demo ? shortDemoTime>=4 && shortDemoTime<25:active && (session.ShortState.Fault==ShortCircuitFault.ExposedContact || session.ShortState.Fault==ShortCircuitFault.CrossedContact);
            faultCopper.gameObject.SetActive(shorted);
            if(demo) {
                float carry=Mathf.SmoothStep(0,1,(shortDemoTime-20)/5);
                faultCopper.localPosition=new Vector3(.13f+.28f*carry,.025f+.09f*Mathf.Sin(carry*Mathf.PI),.28f*carry);
                if(shortDemoTime>=20 && shortDemoTime<27) {
                    faultCopper.gameObject.SetActive(true); tools[2].gameObject.SetActive(true);
                    tools[2].transform.rotation=Quaternion.Euler(-90,180,0);
                    jaws[2]?.SetGrip(shortDemoTime<25 ? .9f:0);
                    SetTip(2,faultCopper.position+Vector3.up*(shortDemoTime<25 ? .002f:.10f),false);
                }
            } else faultCopper.localPosition=new Vector3(.13f,.025f,0);
            float heat=demo && shortDemoTime>=4 && shortDemoTime<12 ? Mathf.Clamp01((shortDemoTime-4)/6):0;
            faultCopperMaterial.SetColor("_EmissionColor",new Color(1,.14f,.01f)*heat*2.4f);
            if(active && session.ShortState.ProtectionTripped) { lampLight.enabled=false; bulbMaterial.SetColor("_EmissionColor",Color.black); }
            bool current=demo && shortDemoTime>=5 && shortDemoTime<10;
            faultPath.enabled=current;
            if(current) {
                float reveal=Mathf.Clamp01((shortDemoTime-5)/1.5f);
                var route=new[]{origin+new Vector3(-.38f,.048f,.07f),origin+new Vector3(-.13f,.045f,0),origin+new Vector3(.39f,.045f,0),origin+new Vector3(-.28f,.046f,-.12f)};
                faultPath.positionCount=route.Length;
                for(int i=0;i<route.Length;i++) faultPath.SetPosition(i,Vector3.Lerp(route[0],route[i],reveal));
                faultInk.color=new Color(1,.45f+.15f*Mathf.Sin(shortDemoTime*3),.08f);
            }
            if(demo) {
                bool lit=shortDemoTime<4 || shortDemoTime>=31;
                lampLight.enabled=lit; bulbMaterial.SetColor("_EmissionColor",lit ? new Color(1,.64f,.2f)*2.4f:Color.black);
                switchLever.localRotation=Quaternion.Euler(shortDemoTime<12 || shortDemoTime>=31 ? 14:-14,0,0);
                if(shortDemoTime>=16 && shortDemoTime<20 || shortDemoTime>=25 && shortDemoTime<29) {
                    tools[1].gameObject.SetActive(true); tools[1].transform.rotation=lampRestRotations[1];
                    SetCenter(1,origin+new Vector3(-.12f,.12f,.13f));
                    meterLeads.UseContacts(shortDemoTime<20 ? SupplyContactPosition(0):lampTerminals[0].position+Vector3.up*.003f,
                        shortDemoTime<20 ? SupplyContactPosition(1):lampTerminals[1].position+Vector3.up*.003f);
                    display.gameObject.SetActive(true); reading.gameObject.SetActive(true); reading.text=shortDemoTime<20 ? "0.0 V":"CONTACTS OK";
                    display.position=BoundsOf(1).center+Vector3.up*.09f; reading.transform.position=display.position+Vector3.up*.003f;
                }
                if(shortDemoTime>=12 && shortDemoTime<20) shortGlow.Highlight(supplyPlug,Vector3.zero);
                else if(shortDemoTime>=4 && shortDemoTime<12) shortGlow.Highlight(faultCopper,Vector3.zero);
                else shortGlow.Hide();
            } else if(active && State?.Selected!=true && session.Stage!=TrainingStage.Result && !session.Paused) {
                if(shortFocused>=4) shortGlow.Highlight(shortFocused==4 ? supplyPlug:shortFocused==5 ? session.ShortState.Fault==ShortCircuitFault.Bridge ? bridgeGrip:faultCopper:switchLever,Vector3.zero);
                else shortGlow.Hide();
            } else shortGlow.Hide();
            if(active && !demo) switchLever.localRotation=Quaternion.Euler(session.ShortState.SwitchOn ? 14:-14,0,0);
            if(IsolationMeterActive && State?.Selected==true) {
                controlledMeterReading.text=State.Completed ? session.ShortState.SourceDisconnected ? "0.0 V · ISOLATED":"SUPPLY PRESENT":State.BlackAttached && State.RedAttached ? "DC V · READY":"DC V";
                if(State.MeterChoice>0) guidance.Highlight(supplyContacts[State.MeterChoice==2 ? 1:0],Vector3.zero);
            }
        }
    }
}
