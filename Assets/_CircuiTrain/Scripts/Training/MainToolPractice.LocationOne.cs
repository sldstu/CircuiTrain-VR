using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        Transform bridgeTray,bridgeGrip;
        LineRenderer bridgeWire;
        WorkshopOperationGuidance symbolGlow;
        bool LocationFixtureVisible => session?.IsLocationOne==true && !ToolLesson && session.Stage!=TrainingStage.Orientation && !(session.IsFirstLampMission && session.Stage==TrainingStage.Ready);
        public bool BridgeVisible => session?.IsLocationOne==true && (session.Stage==TrainingStage.BridgeDemonstration || session.IsBridgePractice || ShortControlsActive && !session.ShortState.Location.BridgeComplete);
        public bool BridgeActive => session?.IsBridgePractice==true;
        public bool SymbolGuideVisible => symbolGlow!=null && symbolGlow.Visible;
        public int SelectedSymbolPart { get; private set; }
        public static readonly string[] CircuitParts={"Battery","Switch","Bulb","Wire"};
        static readonly DemoBeat[] BridgeDemoBeats={
            new DemoBeat(DemoKind.Select,"This bridge joins the two paths. Use pliers to lift it out.",SelectControl,3),
            new DemoBeat(DemoKind.Move,"Move the open jaws onto the bridge.",MoveControl,2),
            new DemoBeat(DemoKind.Action,"Hold grip to take the bridge.",HoldControl,1.8f,ToolPracticeAction.GripHold),
            new DemoBeat(DemoKind.Move,"Keep holding and carry it to the blue recess.",HeldMoveControl,2.4f,x:.65f),
            new DemoBeat(DemoKind.Action,"Confirm to put it down in the recess.",HeldConfirmControl,1.8f,ToolPracticeAction.LockTarget),
            new DemoBeat(DemoKind.Action,"Release grip. The unwanted bridge is removed.","RELEASE · right mouse / RT",1.6f,ToolPracticeAction.GripRelease),
            new DemoBeat(DemoKind.Outcome,"Now the two paths are separate. Try it yourself.","CANCEL · Esc / B",2)
        };
        string BridgeInstruction => State?.Selected!=true ? "Select the pliers to lift out the bridge.":State.Completed ? "Bridge removed.":
            State.PlacedLocked ? "In the recess. Release grip.":State.Grip>.8f ? "Keep holding. Move to the blue recess, then confirm.":"Move onto the bridge. Hold grip.";

        void BuildLocationFixture()
        {
            bridgeTray=Group(lampRoot,"Removed bridge recess",new Vector3(.39f,.016f,.28f));
            Part(bridgeTray,"Recess base",PrimitiveType.Cube,Vector3.down*.018f,new Vector3(.62f,.012f,.08f),dark);
            for(int i=0;i<2;i++) Part(bridgeTray,"Recess lip "+i,PrimitiveType.Cube,new Vector3(0,-.006f,(i==0 ? -1:1)*.042f),new Vector3(.62f,.025f,.006f),ceramic);
            bridgeWire=Lead("Removable copper bridge",copper); bridgeWire.transform.SetParent(lampRoot,false);
            bridgeWire.startWidth=bridgeWire.endWidth=.008f; bridgeWire.numCapVertices=6; bridgeWire.generateLightingData=true;
            bridgeGrip=Part(lampRoot,"Bridge grip section",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.009f,.035f,.009f),copper);
            bridgeGrip.localRotation=Quaternion.Euler(0,0,90);
            var go=new GameObject("Circuit part selection glow"); go.transform.SetParent(transform,false);
            symbolGlow=go.AddComponent<WorkshopOperationGuidance>();
            bridgeTray.gameObject.SetActive(false); bridgeWire.gameObject.SetActive(false); bridgeGrip.gameObject.SetActive(false);
        }
        public Vector3 CircuitPartPosition(int part) => part==0 ? lampRoot.Find("Battery pack").position:part==1 ? lampSwitch.position:
            part==2 ? bulbRenderer.bounds.center:wireEnds[0].position;
        public void ShowCircuitPart(int part,bool visible)
        {
            SelectedSymbolPart=Mathf.Clamp(part,0,3);
            if(!visible) { symbolGlow.Hide(); return; }
            Transform target=part==0 ? lampRoot.Find("Battery pack"):part==1 ? switchLever:part==2 ? bulbRenderer.transform:wireEnds[0];
            symbolGlow.NoMovement(); symbolGlow.Highlight(target,Vector3.zero);
        }
        void PresentLocationFixture()
        {
            if(!session.IsLocationOne) { bridgeTray.gameObject.SetActive(false); bridgeWire.gameObject.SetActive(false); bridgeGrip.gameObject.SetActive(false); symbolGlow.Hide(); return; }
            bool preview=(session.MissionId==LocationOneAssessment.BossMissionId || session.IsShortCircuitMission) && session.Stage==TrainingStage.Ready;
            bool bridge=BridgeVisible || preview;
            bridgeTray.gameObject.SetActive(bridge); bridgeWire.gameObject.SetActive(bridge); bridgeGrip.gameObject.SetActive(bridge);
            if(!bridge) return;
            var p=preview || IsolationMeterActive ? session.BridgeState:State;
            sample.gameObject.SetActive(false); wireJacket.gameObject.SetActive(false);
            guide.gameObject.SetActive(false); screw.gameObject.SetActive(false); slot.gameObject.SetActive(false);
            var centre=preview || IsolationMeterActive || ShortControlsActive && !BridgeActive ? origin+new Vector3(.13f,.025f,0):p?.Grip>.8f || p?.PlacedLocked==true || p?.Completed==true ? sample.position:OperationOrigin;
            bridgeGrip.position=centre;
            var ends=new[]{centre+new Vector3(-.26f,-.019f,0),centre+new Vector3(-.24f,0,0),centre+new Vector3(.24f,0,0),centre+new Vector3(.26f,-.019f,0)};
            DrawLampRoute(bridgeWire,ends);
            // The bridge is the actual grasp target, rather than an extra test box or tag.
            if(p?.Selected==true && !p.Completed && !session.Paused) {
                guidance.Highlight(p.Grip>.8f || p.PlacedLocked ? bridgeTray:bridgeGrip,Vector3.zero);
                if(p.Grip>.8f && !p.PlacedLocked) guidance.PullArrow(centre+Vector3.up*.045f,GuidePosition+Vector3.up*.045f);
            }
        }
    }
}
