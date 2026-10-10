using System;
using System.Collections;
using System.Linq;
using CircuiTrain.Training;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        static IEnumerator ExerciseMainLamp(MainWorkshopExperience room)
        {
            var session=room.Session;
            Check(session.IsLampMission && session.Stage==TrainingStage.Ready,"M2 opens the single bulb task without condition-choice menus");
            RoomClick("Build the lamp"); yield return null;
            Check(room.MissionTitle=="MISSION 2 · LIGHT THE BULB" && room.MissionToast=="MISSION STARTED" && room.InstructionRole=="LAMP TASK","Lamp starts with its mission title, notice and practical task role");
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            CheckLampControls(room);
            CheckPermanentMeterLeads(room);
            CheckSmallTerminalHardware(room);
            CheckLampWireClearance(room);
            CheckContextualSafetyProps(room);
            CheckRockerSwitch(room);
            var rocker=HardwareTransform(room,"Rocker switch paddle");
            float offSlope=Vector3.Dot(rocker.forward,Vector3.up);
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLampStart.png"); yield return null;
            var action=ClickLampTarget(room,4); while(action.MoveNext()) yield return null;
            Check(!session.LampState.Lit && !room.PracticeController.LampIsLit && session.LampState.PrematurePower==1,
                "Pressing the actual switch before assembly records the attempt but leaves the bulb off");
            Check(room.PracticeController.Instruction=="Finish both connections and the meter check first.",
                "An early switch press receives one brief practical correction");
            action=ClickLampTarget(room,0); while(action.MoveNext()) yield return null;
            Check(!session.LampState.Practice.Selected && session.LampState.Step==0,
                "Picking a screwdriver cannot bypass the required wire preparation");
            Check(room.PracticeController.Instruction.Contains("wire stripper"),
                "A wrong tool choice receives one brief correction naming the needed tool");
            action=BuildMainLamp(room,true); while(action.MoveNext()) yield return null;
            Check(session.LampState.ReadyToPower && !session.LampState.Lit && session.Stage==TrainingStage.Assessment,
                "Seven controlled tool operations prepare the circuit without switching it on automatically");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLampReady.png"); yield return null;
            CheckPermanentMeterLeads(room);
            CheckSeatedCopperHook(room,"Prepared wire end 0","Lamp terminal screw 0","Lamp terminal clamp 0");
            CheckSeatedCopperHook(room,"Prepared wire end 1","Lamp terminal screw 1","Lamp terminal clamp 1");
            CheckLampWireClearance(room);
            var detail=CaptureHardwareView(room,HardwareTransform(room,"Lamp terminal clamp 0").position,
                new Vector3(.06f,.05f,-.13f),"MainHardwareTerminal0"); while(detail.MoveNext()) yield return null;
            detail=CaptureHardwareView(room,HardwareTransform(room,"Lamp terminal clamp 1").position,
                new Vector3(.06f,.05f,-.13f),"MainHardwareTerminal1"); while(detail.MoveNext()) yield return null;
            detail=CaptureHardwareView(room,room.PracticeController.LampSwitchPosition,
                new Vector3(.055f,.09f,-.055f),"MainHardwareRockerOff"); while(detail.MoveNext()) yield return null;
            detail=CaptureHardwareView(room,HardwareTransform(room,"Lamp trainer base").position,
                new Vector3(-.10f,1.12f,-.015f),"MainHardwareWireRoutes"); while(detail.MoveNext()) yield return null;
            action=ClickLampTarget(room,4,true); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Passed && session.Result.score<100 &&
                session.LampState.Lit && room.PracticeController.LampIsLit,
                "The physical switch lights the completed bulb and saves the actual corrected assessment score");
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            CheckVisibleWorkTarget(room,HardwareTransform(room,"Lamp bulb").position,"Completed bulb above the saved result");
            ScreenCapture.CaptureScreenshot("Docs/Validation/MainLampLit.png"); yield return null;
            CheckPermanentMeterLeads(room);
            CheckRockerSwitch(room);
            Check(offSlope*Vector3.Dot(rocker.forward,Vector3.up)<-.005f,"The physical rocker changes tilt when the verified lamp switches on");
            detail=CaptureHardwareView(room,room.PracticeController.LampSwitchPosition,
                new Vector3(.055f,.09f,-.055f),"MainHardwareRockerOn"); while(detail.MoveNext()) yield return null;
            CheckCompactMainResult(room,true);
            Check(room.ResultScore==session.Result.score.ToString("0.#")+" / 100","The lamp result shows its saved score immediately");
            Check(WorkshopSoundPlayer.Instance.Count(WorkshopCue.Switch)>0 && WorkshopSoundPlayer.Instance.Count(WorkshopCue.MissionEnd)>=2,"Completed M1 and lamp play their mission-end cues and the lamp switch clicks");
            RoomClick("Details"); yield return null;
            Check(room.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("/ 100")),"Numeric result remains available in optional Details");
            RoomClick("Practice"); yield return null;
            Check(session.Stage==TrainingStage.Refresher && session.IsLampMission,"Lamp retry practice uses the same circuit");
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            action=BuildMainLamp(room,false); while(action.MoveNext()) yield return null;
            action=ClickLampTarget(room,4); while(action.MoveNext()) yield return null;
            Check(session.Stage==TrainingStage.Ready && !session.NeedsRefresher,"Completing the actual circuit and switch grants retry preparation");
            RoomClick("Build the lamp"); yield return null;
            for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
            action=ClickLampTarget(room,3); while(action.MoveNext()) yield return null;
            action=RoomInputFor(.25f,()=> { Release(); AimMouse(room,room.PracticeController.AimPosition); }); while(action.MoveNext()) yield return null;
            action=WaitForRoom(()=>NearPracticeTarget(room,0),6,"Could not align the unfinished lamp wire",()=>AimGamepad(room,0,0)); while(action.MoveNext()) yield return null;
            action=RoomInputFor(.18f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(action.MoveNext()) yield return null;
            Check(session.LampState.Step==0 && session.LampState.Practice.Grip>=.8f && session.LampState.Practice.Engaged && !session.LampState.Lit,
                "The abandoned build contains actual partial tool use, rather than an empty attempt");
            RoomClick("Pause"); yield return null;
            RoomClick("Leave attempt"); yield return null;
            RoomClick("Confirm leave"); yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Failed && !session.LampState.Lit,
                "An unfinished lamp attempt saves as incomplete and cannot display a lit bulb");
            CheckCompactMainResult(room,false);
            string savedId=session.Result.id;
            var flow=UnityEngine.Object.FindAnyObjectByType<CircuiTrain.UI.ScreenFlowController>();
            RoomClick("Back to missions"); yield return null;
            while(flow.IsTransitioning) yield return null;
            Check(flow.CurrentScreenId==CircuiTrain.UI.ScreenId.MissionSelect && !room.gameObject.activeInHierarchy,"Back to missions opens the actual mission map and hides tool controls");
            flow.GoTo(CircuiTrain.UI.ScreenId.Training,CircuiTrain.UI.ScreenContext.ForMission(session.MissionId)); yield return null;
            while(flow.IsTransitioning) yield return null;
            Check(session.Stage==TrainingStage.Result && session.Result.id==savedId,"Returning from missions preserves the saved result without creating an attempt");
            bool practiceRequired=session.NeedsRefresher;
            RoomClick("Retry"); yield return null;
            Check(session.Stage==(practiceRequired ? TrainingStage.Refresher:TrainingStage.Assessment),"Retry follows the existing refresher requirement without adding a new gate");
            Check(practiceRequired ? session.Snapshot==null:session.Snapshot?.id!=savedId,"Retry starts preparation or a new attempt and preserves the earlier result");
            if(!practiceRequired) {
                for(float until=Time.realtimeSinceStartup+1.3f;Time.realtimeSinceStartup<until;) yield return null;
                action=ClickLampTarget(room,3); while(action.MoveNext()) yield return null;
                action=WaitForRoom(()=>NearPracticeTarget(room,0),6,"Retry wire did not align",()=>AimGamepad(room,0,0)); while(action.MoveNext()) yield return null;
                action=RoomInputFor(.18f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(action.MoveNext()) yield return null;
                RoomClick("Pause"); yield return null;
                RoomClick("Leave attempt"); yield return null;
                RoomClick("Confirm leave"); yield return null;
                Check(session.Stage==TrainingStage.Result && session.Result.outcome==AttemptOutcome.Failed && session.NeedsRefresher,"Two consecutive incomplete builds require the existing targeted refresher");
                RoomClick("Retry"); yield return null;
                Check(session.Stage==TrainingStage.Refresher && session.Snapshot==null,"Required Retry opens unscored lamp practice instead of bypassing the gate");
            }
        }
        static void CheckLampControls(MainWorkshopExperience room)
        {
            CheckRoomBounds(room);
            var buttons=room.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled).ToArray();
            Check(buttons.All(b=>b.name=="Pause") && buttons.Length<=1,
                "Lamp assembly has only optional Pause; selected-tool controls use the visible objects");
            Check(!RoomHasControl(room,"Task card") && !RoomHasControl(room,"Quarantine") && !RoomHasControl(room,"Submit"),
                "Retired tool-condition menus do not appear in the new bulb task");
        }
        static void CheckPermanentMeterLeads(MainWorkshopExperience room)
        {
            var leads=room.ToolTargets[1].GetComponent<MeterTestLeads>();
            Check(leads.Complete && leads.NegativeProbe.gameObject.activeSelf && leads.PositiveProbe.gameObject.activeSelf &&
                leads.NegativeWire.enabled && leads.PositiveWire.enabled,"Permanent meter leads remain assembled while the parked tool can be hidden by the rack");
            Check(leads.NegativeProbe.gameObject.activeInHierarchy==room.PracticeController.ToolWorldVisible(1) &&
                leads.PositiveProbe.gameObject.activeInHierarchy==room.PracticeController.ToolWorldVisible(1),
                "Parked permanent leads follow the meter's world visibility");
            Check(Vector3.Distance(leads.NegativeWire.transform.TransformPoint(leads.NegativeWire.GetPosition(0)),leads.NegativeSocket.position)<.001f &&
                Vector3.Distance(leads.PositiveWire.transform.TransformPoint(leads.PositiveWire.GetPosition(0)),leads.PositiveSocket.position)<.001f,
                "Each permanent lead stays connected to its own meter socket");
            foreach(var wire in new[]{leads.NegativeWire,leads.PositiveWire})
                Check(!WireEntersBounds(wire,leads.BodyBounds),wire.name+" clears the meter body along every rendered segment");
        }
        static Transform HardwareTransform(MainWorkshopExperience room,string name) =>
            room.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        static Bounds HardwareBounds(Transform root)
        {
            var meshes=root.GetComponentsInChildren<MeshFilter>(true);
            Check(meshes.Length>0,"Hardware has measurable mesh geometry: "+root.name);
            bool first=true; var result=new Bounds();
            foreach(var filter in meshes) foreach(var vertex in filter.sharedMesh.vertices) {
                var point=filter.transform.TransformPoint(vertex);
                if(first) { result=new Bounds(point,Vector3.zero); first=false; } else result.Encapsulate(point);
            }
            return result;
        }
        static void CheckSmallTerminalHardware(MainWorkshopExperience room)
        {
            var heads=room.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name=="Bevelled slotted screw head").ToArray();
            Check(heads.Length>=4,"Tutorial and lamp retain their actual slotted terminal fasteners");
            foreach(var head in heads) {
                var bounds=HardwareBounds(head.transform); float diameter=Mathf.Max(bounds.size.x,bounds.size.z);
                Check(diameter>=.019f && diameter<=.025f,
                    head.transform.parent.name+" has a proportionate 19–25 mm head (measured "+(diameter*1000).ToString("0.0")+" mm)");
            }
        }
        static void CheckSeatedCopperHook(MainWorkshopExperience room,string wireName,string screwName,string clampName)
        {
            var wire=HardwareTransform(room,wireName); var screw=HardwareTransform(room,screwName); var clamp=HardwareTransform(room,clampName);
            var copper=wire.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Exposed copper strands");
            var head=screw.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Bevelled slotted screw head");
            var thread=screw.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Helical screw thread");
            var washer=clamp.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Terminal washer with central bore");
            Bounds copperBounds=HardwareBounds(copper.transform),headBounds=HardwareBounds(head),washerBounds=HardwareBounds(washer),threadBounds=HardwareBounds(thread);
            var sectors=new bool[24]; float minimumRadius=float.PositiveInfinity;
            foreach(var vertex in copper.sharedMesh.vertices) {
                var offset=copper.transform.TransformPoint(vertex)-headBounds.center;
                float radius=new Vector2(offset.x,offset.z).magnitude;
                minimumRadius=Mathf.Min(minimumRadius,radius);
                if(radius>Mathf.Max(headBounds.extents.x,headBounds.extents.z)+.002f) continue;
                int sector=Mathf.FloorToInt((Mathf.Atan2(offset.z,offset.x)+Mathf.PI)/(Mathf.PI*2)*sectors.Length)%sectors.Length;
                sectors[sector]=true;
            }
            Check(sectors.Count(s=>s)>=17,wireName+" visibly wraps more than 240 degrees around the screw axis");
            Check(minimumRadius>Mathf.Max(threadBounds.extents.x,threadBounds.extents.z)+.0002f,
                wireName+" surrounds the threaded shank with positive clearance");
            Check(copperBounds.min.y>=washerBounds.max.y-.00015f && copperBounds.max.y<=headBounds.min.y+.00015f,
                wireName+" seats between the washer and underside of the screw head");
        }
        static void CheckContextualSafetyProps(MainWorkshopExperience room)
        {
            Check(!room.GetComponentsInChildren<TextMesh>(true).Any(t=>t.text=="STOP" || t.text.Contains("STATE UNKNOWN") || t.text.Contains("TRAINING MOCK")),
                "Main contains no floating STOP or unknown-state paper labels");
            Check(!room.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Red safety tag" || t.name=="Practice board interaction" || t.name=="Board inspection camera"),
                "There is no red tag or interaction route on the decorative wall circuit");
            if(room.Session.IsLocationOne) {
                Check(!room.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Unknown-state training mock"),
                    "The retired unknown-state box is not instantiated in location one");
            } else {
                var mock=HardwareTransform(room,"Unknown-state training mock");
                Check(!mock.gameObject.activeInHierarchy,"The unverified item stays hidden during tool lessons and lamp work");
            }
            Check(!room.WorkbenchController.ContextTargets.Contains(10),"The obsolete tag is never a selectable target");
        }
        static void CheckRockerSwitch(MainWorkshopExperience room)
        {
            var bezel=HardwareTransform(room,"Battery switch bezel"); var paddle=HardwareTransform(room,"Rocker switch paddle");
            var bezelBounds=HardwareBounds(bezel); var paddleBounds=HardwareBounds(paddle);
            Check(bezelBounds.size.x>paddleBounds.size.x && bezelBounds.size.z>paddleBounds.size.z &&
                Mathf.Abs(bezelBounds.center.x-paddleBounds.center.x)<.003f && Mathf.Abs(bezelBounds.center.z-paddleBounds.center.z)<.003f,
                "A close-fitting switch bezel surrounds the centered rocker paddle");
            Check(paddleBounds.size.x<.040f && paddleBounds.size.z<.062f && paddleBounds.size.z>paddleBounds.size.x*1.4f,
                "The rocker is a proportionate rectangular actuator on the small battery pack");
            var paddleMesh=paddle.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(m=>m.name=="Rocker moulded actuator");
            Check(paddleMesh!=null,"The rocker paddle has its own solid surface");
            foreach(string name in new[]{"Rocker on mark","Rocker off mark"}) {
                var mark=HardwareTransform(room,name);
                Check(mark.IsChildOf(paddle) && mark.GetComponent<TextMesh>()==null,"Switch marking moves with the rocker surface: "+name);
                var markBounds=HardwareBounds(mark); var local=paddleMesh.transform.InverseTransformPoint(markBounds.center); var surface=paddleMesh.sharedMesh.bounds;
                float gap=Mathf.Abs(local.y-surface.max.y)*Mathf.Abs(paddleMesh.transform.lossyScale.y);
                Check(gap<.0015f && Mathf.Abs(local.x-surface.center.x)<surface.extents.x && Mathf.Abs(local.z-surface.center.z)<surface.extents.z,
                    name+" lies on the paddle rather than floating above the trainer");
            }
            Check(!room.GetComponentsInChildren<TextMesh>(true).Any(t=>t.text=="OFF" || t.text=="ON"),"Switch state uses physical I/O marks without a floating ON/OFF label");
        }
        static Vector3[] WireWorldPoints(LineRenderer wire)
        {
            var points=new Vector3[wire.positionCount]; wire.GetPositions(points);
            if(!wire.useWorldSpace) for(int i=0;i<points.Length;i++) points[i]=wire.transform.TransformPoint(points[i]);
            return points;
        }
        static bool WireEntersBounds(LineRenderer wire,Bounds solid,float allowStart=0,float allowEnd=0)
        {
            float radius=Mathf.Max(wire.startWidth,wire.endWidth)*.5f;
            solid.Expand(radius*2); var points=WireWorldPoints(wire);
            for(int segment=1;segment<points.Length;segment++) {
                int samples=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(points[segment-1],points[segment])/.0015f));
                for(int i=0;i<=samples;i++) {
                    Vector3 point=Vector3.Lerp(points[segment-1],points[segment],i/(float)samples);
                    if(Vector3.Distance(point,points[0])<allowStart || Vector3.Distance(point,points[points.Length-1])<allowEnd) continue;
                    if(solid.Contains(point)) return true;
                }
            }
            return false;
        }
        static void CheckLampWireClearance(MainWorkshopExperience room)
        {
            var baseTransform=HardwareTransform(room,"Lamp trainer base"); var mat=HardwareBounds(baseTransform);
            var bench=HardwareBounds(HardwareTransform(room,"Repair workbench"));
            var battery=HardwareBounds(HardwareTransform(room,"Battery pack")); var holder=HardwareBounds(HardwareTransform(room,"Ceramic lamp holder"));
            var supply=room.GetComponentsInChildren<LineRenderer>(true).Where(l=>l.name=="Lamp wire 0" || l.name=="Lamp wire 1").OrderBy(l=>l.name).ToArray();
            Check(supply.Length==2,"The battery lamp has two independently routed supply wires");
            foreach(var wire in supply) {
                var points=WireWorldPoints(wire); float radius=Mathf.Max(wire.startWidth,wire.endWidth)*.5f;
                Check(points.All(p=>p.y-radius>=mat.max.y+.001f && p.x-radius>=mat.min.x && p.x+radius<=mat.max.x && p.z-radius>=bench.min.z && p.z+radius<=mat.max.z),
                    wire.name+" stays above the mat and clear of its front edge, within the workbench");
                Check(points.Where(p=>Vector3.Distance(p,points[0])>.05f).All(p=>p.z<baseTransform.position.z-.025f) &&
                    points.Any(p=>p.z<mat.min.z+mat.size.z*.25f),wire.name+" follows the open front lane clear of the workpieces");
                Check(!WireEntersBounds(wire,battery,.03f) && !WireEntersBounds(wire,holder),wire.name+" clears the battery and ceramic holder between its intended endpoints");
            }
            var a=WireWorldPoints(supply[0]); var b=WireWorldPoints(supply[1]); float clearance=float.PositiveInfinity;
            for(int i=1;i<a.Length;i++) for(int j=1;j<b.Length;j++) clearance=Mathf.Min(clearance,HardwareSegmentDistance(a[i-1],a[i],b[j-1],b[j]));
            Check(clearance>=(supply[0].startWidth+supply[1].startWidth)*.5f-.0002f,
                "The two insulated supply paths clear each other at crossings (minimum "+(clearance*1000).ToString("0.00")+" mm)");
            for(int i=0;i<2;i++) {
                var jacket=HardwareTransform(room,"Prepared wire end "+(1-i)).Find("Remaining wire insulation").GetComponent<Renderer>();
                Check(!WireEntersBounds(supply[i],jacket.bounds),supply[i].name+" clears the other wire's straight insulation");
            }
            foreach(var lead in room.GetComponentsInChildren<LineRenderer>(true).Where(l=>l.name.StartsWith("Fixed lamp-holder lead ",StringComparison.Ordinal)))
                Check(!WireEntersBounds(lead,holder,0,.018f) && !WireEntersBounds(lead,battery),lead.name+" approaches the holder jack from outside the solid body");
        }
        static float HardwareSegmentDistance(Vector3 p0,Vector3 p1,Vector3 q0,Vector3 q1)
        {
            var u=p1-p0; var v=q1-q0; var w=p0-q0;
            float a=Vector3.Dot(u,u),b=Vector3.Dot(u,v),c=Vector3.Dot(v,v),d=Vector3.Dot(u,w),e=Vector3.Dot(v,w);
            if(a<.000000001f) return Vector3.Distance(p0,q0+v*(c<.000000001f ? 0:Mathf.Clamp01(e/c)));
            if(c<.000000001f) return Vector3.Distance(q0,p0+u*Mathf.Clamp01(-d/a));
            float denominator=a*c-b*b;
            float s=denominator>.000000000001f ? Mathf.Clamp01((b*e-c*d)/denominator):0;
            float t=(b*s+e)/c;
            if(t<0) { t=0; s=Mathf.Clamp01(-d/a); }
            else if(t>1) { t=1; s=Mathf.Clamp01((b-d)/a); }
            return (w+s*u-t*v).magnitude;
        }
        static IEnumerator CaptureHardwareView(MainWorkshopExperience room,Vector3 target,Vector3 offset,string name)
        {
            var camera=room.ViewCamera; var rig=camera.GetComponent<CircuiTrain.Tutorial.FocusRig>();
            Vector3 position=camera.transform.position; Quaternion rotation=camera.transform.rotation;
            float fov=camera.fieldOfView,near=camera.nearClipPlane; bool rigEnabled=rig!=null && rig.enabled;
            bool operationEnabled=room.OperationCamera!=null && room.OperationCamera.enabled;
            try {
                if(rig!=null) rig.enabled=false;
                if(room.OperationCamera!=null) room.OperationCamera.enabled=false;
                camera.nearClipPlane=.008f; camera.fieldOfView=40;
                camera.transform.position=target+offset;
                camera.transform.rotation=Quaternion.LookRotation(-offset,Vector3.Dot(offset.normalized,Vector3.up)>.98f ? Vector3.forward:Vector3.up);
                yield return null;
                ScreenCapture.CaptureScreenshot("Docs/Validation/"+name+".png"); yield return null;
            } finally {
                camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=fov; camera.nearClipPlane=near;
                if(rig!=null) rig.enabled=rigEnabled;
                if(room.OperationCamera!=null) room.OperationCamera.enabled=operationEnabled;
            }
        }
        static IEnumerator ClickLampTarget(MainWorkshopExperience room,int target,bool controller=false,bool stick=false)
        {
            var practice=room.PracticeController;
            var position=practice.LampSwitchPosition;
            Action pointAtChoice=()=> {
                if(target==4) AimMouse(room,position);
                else InputSystem.QueueStateEvent(mouse,new MouseState {position=practice.ToolRailSlotPosition(target)});
            };
            Action clickChoice=()=> {
                if(target==4) AimMouse(room,position,true);
                else InputSystem.QueueStateEvent(mouse,new MouseState {position=practice.ToolRailSlotPosition(target)}.WithButton(MouseButton.Left));
            };
            var input=RoomInputFor(.2f,()=> {
                Release();
                if(controller) InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(5,5)});
                else pointAtChoice();
            }); while(input.MoveNext()) yield return null;
            if(controller) {
                for(int guard=0;practice.LampFocusedTarget!=target && guard<6;guard++) {
                    input=RoomInputFor(.1f,()=> {
                        if(stick) InputSystem.QueueStateEvent(gamepad,new GamepadState {leftStick=Vector2.right});
                        else Press(GamepadButton.DpadRight);
                    }); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.1f,Release); while(input.MoveNext()) yield return null;
                }
                Check(practice.LampFocusedTarget==target,(stick ? "Joystick":"D-pad")+" selects the actual tool/switch "+target);
                input=RoomInputFor(.15f,()=>Press(GamepadButton.South)); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
            } else {
                input=WaitForRoom(()=>practice.LampFocusedTarget==target,3,"Pointer did not focus the visible tool/switch "+target,pointAtChoice);
                while(input.MoveNext()) yield return null;
                input=RoomInputFor(.15f,clickChoice); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,pointAtChoice); while(input.MoveNext()) yield return null;
            }
        }
        static IEnumerator LegacyBuildMainLamp(MainWorkshopExperience room,bool verifyInterruption)
        {
            var session=room.Session; var practice=room.PracticeController;
            for(int step=0;step<7;step++) {
                CheckLampControls(room);
                Check(session.LampState.Step==step && !session.LampState.Practice.Selected,"Lamp operation "+step+" waits for the player's tool selection");
                int tool=LampAssemblyAssessment.Tools[step];
                var input=ClickLampTarget(room,tool,step==3); while(input.MoveNext()) yield return null;
                Check(session.LampState.Practice.Selected && session.LampState.Step==step,"Selecting the real tool readies operation "+step+" without completing it");
                input=RoomInputFor(.25f,()=> { Release(); AimMouse(room,practice.AimPosition); }); while(input.MoveNext()) yield return null;
                input=WaitForRoom(()=>NearPracticeTarget(room,0),6,"Could not align lamp tool "+tool,()=>AimGamepad(room,0,0)); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
                if(tool==0) {
                    input=RoomInputFor(.35f,()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                    Check(practice.State.Progress==0,"Holding the lamp screwdriver cannot substitute for turning it");
                    input=WaitForRoom(()=>practice.State.Progress>=.999f,5,"Lamp terminal did not tighten",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1,rightStick=Vector2.right}));
                    while(input.MoveNext()) yield return null;
                } else if(tool==1) {
                    input=WaitForRoom(()=>practice.State.Progress>=.999f,5,"First lamp contact did not register",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                    input=WaitForRoom(()=>practice.State.Phase==1,3,"First contact was not released",Release); while(input.MoveNext()) yield return null;
                    Check(session.LampState.Step==step && !session.LampState.ReadyToPower,"One meter contact cannot pass the circuit check");
                    input=WaitForRoom(()=>NearPracticeTarget(room,.65f),5,"Second lamp contact not aligned",()=>AimGamepad(room,.65f,0)); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
                    input=WaitForRoom(()=>practice.State.Progress>=.999f,5,"Second lamp contact did not register",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                } else {
                    input=WaitForRoom(()=>practice.State.Grip>=.8f,5,"Lamp tool did not grip",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                    Check(practice.State.Progress==0,"A grip alone cannot finish wire preparation "+step);
                    if(tool==3) input=WaitForRoom(()=>practice.State.Progress>=.999f,5,"Lamp wire insulation did not strip",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1,leftStick=Vector2.down}));
                    else input=WaitForRoom(()=>NearPracticeTarget(room,.65f),5,"Pliers did not position the lamp wire",()=>AimGamepad(room,.65f,0,true));
                    while(input.MoveNext()) yield return null;
                }
                Check(session.LampState.Step==step && practice.State.Engaged,"Lamp operation waits for deliberate release "+step);
                if(step==0 && verifyInterruption) {
                    RoomClick("Pause"); yield return null;
                    Check(session.Paused && session.LampState.Step==0 && !session.LampState.Practice.Engaged,"Pausing a held lamp tool cancels without creating completion");
                    input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
                    Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name=="Resume","Paused lamp task selects Resume for controller input");
                    input=RoomInputFor(.15f,()=>Press(GamepadButton.South)); while(input.MoveNext()) yield return null;
                    input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
                    Check(!session.Paused,"Controller A resumes the lamp task");
                    input=RoomInputFor(.3f,Release); while(input.MoveNext()) yield return null;
                    input=WaitForRoom(()=>practice.State.Grip>=.8f,5,"Resumed stripper did not grip again",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1})); while(input.MoveNext()) yield return null;
                    input=WaitForRoom(()=>practice.State.Progress>=.999f,5,"Resumed stripper did not pull again",()=>InputSystem.QueueStateEvent(gamepad,new GamepadState {rightTrigger=1,leftStick=Vector2.down})); while(input.MoveNext()) yield return null;
                }
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainLampOperation"+step+".png"); yield return null;
                CheckPermanentMeterLeads(room);
                if(step==6) {
                    var meter=room.ToolTargets[1].GetComponent<MeterTestLeads>().BodyBounds;
                    var battery=room.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Battery pack").bounds;
                    Check(Mathf.Abs(meter.center.x-battery.center.x)>meter.extents.x+battery.extents.x+.10f,"Detector body has clear space beside the battery during the contact check");
                }
                input=WaitForRoom(()=>session.LampState.Step==step+1,4,"Lamp operation failed to advance on release "+step,Release); while(input.MoveNext()) yield return null;
                Check(!session.LampState.Lit,"Completing a tool operation keeps battery output off "+step);
                input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
            }
        }
    }
}
