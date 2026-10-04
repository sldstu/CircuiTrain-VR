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
        static IEnumerator UseSimpleLessons(MainWorkshopExperience room)
        {
            var session=room.Session;
            for(int tool=0;tool<4;tool++) {
                var wait=WaitForRoom(()=>session.Stage==TrainingStage.Practice && session.Lesson==tool,20,"Automatic demonstration did not reach player use "+tool);
                while(wait.MoveNext()) yield return null;
                Check(!session.ToolPractice.Selected && !session.ToolPractice.Completed,"Automatic demonstration grants no player use credit "+tool);
                Check(!room.GetComponentsInChildren<Button>().Any(b=>b.isActiveAndEnabled),"Tutorial has no Show/My turn/Pick up/Next dialogue buttons "+tool);
                wait=RoomInputFor(1.1f,Release); while(wait.MoveNext()) yield return null;
                CheckContextualSafetyProps(room);
                if(tool==0) CheckSmallTerminalHardware(room);
                CheckPermanentMeterLeads(room);
                Check(room.GetComponentsInChildren<LineRenderer>().Single(l=>l.name=="Current lamp selection").enabled,
                    "A tool candidate is highlighted before tutorial confirmation "+tool);
                Check(!room.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Target ring").gameObject.activeInHierarchy,
                    "Tool selection hides the previous demonstration's operation marker "+tool);
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainSimpleSelectTool"+tool+".png"); yield return null;
                if(tool==0) {
                    var wrong=ClickLampTarget(room,3); while(wrong.MoveNext()) yield return null;
                    Check(!session.ToolPractice.Selected && session.Lesson==0,"Wrong tutorial tool cannot grant progress");
                }
                var select=ClickLampTarget(room,tool,tool==1 || tool==3,tool==3); while(select.MoveNext()) yield return null;
                Check(session.ToolPractice.Selected && !session.ToolPractice.Completed,"World tool selection readies use without completing it "+tool);
                wait=RoomInputFor(1.1f,Release); while(wait.MoveNext()) yield return null;
                var invalid=TapSimpleUse(room,false); while(invalid.MoveNext()) yield return null;
                Check(!session.ToolPractice.Completed && !session.ToolPractice.Using,"Use away from its target cannot complete a tutorial action "+tool);
                var use=UseSimpleOperation(room,tool,tool==0 || tool==2,false); while(use.MoveNext()) yield return null;
                Check(session.ToolPractice.Completed && session.Lesson==tool,"A targeted Use and its visible animation complete the tool lesson "+tool);
                if(tool==2) CheckSeatedCopperHook(room,"Disconnected insulated wire","Destination clamp screw","Wire destination terminal clamp");
                CheckPermanentMeterLeads(room);
                ScreenCapture.CaptureScreenshot("Docs/Validation/MainSimpleTool"+tool+".png"); yield return null;
                wait=WaitForRoom(()=>session.Lesson==tool+1,3,"Completed lesson did not advance automatically "+tool); while(wait.MoveNext()) yield return null;
            }
            Check(session.Stage==TrainingStage.Ready,"Four successful tool uses finish preparation without duplicate selection rehearsal");
        }
        static IEnumerator TapSimpleUse(MainWorkshopExperience room,bool mouseControl,Action observe=null)
        {
            var input=RoomInputFor(.12f,()=> {
                if(mouseControl) AimMouse(room,room.PracticeController.TargetPosition,true);
                else Press(GamepadButton.South);
                observe?.Invoke();
            }); while(input.MoveNext()) yield return null;
            input=RoomInputFor(.14f,()=> { Release(); observe?.Invoke(); }); while(input.MoveNext()) yield return null;
        }
        static IEnumerator UseSimpleOperation(MainWorkshopExperience room,int tool,bool mouseControl,bool lamp,bool pauseOnce=false)
        {
            var p=room.PracticeController;
            int phaseCount=tool==1 ? 2:1;
            for(int phase=0;phase<phaseCount;phase++) {
                var input=WaitForRoom(()=>p.State.CanUse,6,"Pointing failed to reach the highlighted use target "+tool,()=> {
                    if(mouseControl) AimMouse(room,p.TargetPosition);
                    else AimGamepad(room,p.State.UseTargetX,0);
                }); while(input.MoveNext()) yield return null;
                input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
                var placement=tool==2 ? new PlacementGeometryProbe(room,lamp):null;
                Action observe=()=> {
                    if(placement!=null && p.State?.Tool==2 && p.State.Using) placement.Sample(p.State.Progress);
                };
                input=TapSimpleUse(room,mouseControl,observe); while(input.MoveNext()) yield return null;
                Check(p.State?.Using==true,"One Use press begins a visible tool action "+tool+" phase "+phase);
                if(pauseOnce) {
                    Press(GamepadButton.Start); yield return null; Release(); yield return null;
                    Check(room.Session.Paused && !p.State.Using && !p.State.Completed,"Pausing an animation cancels it without operation credit");
                    Press(GamepadButton.South); yield return null; Release(); yield return null;
                    input=RoomInputFor(.3f,Release); while(input.MoveNext()) yield return null;
                    Check(!room.Session.Paused,"Controller A resumes the simple-use task");
                    input=TapSimpleUse(room,mouseControl,observe); while(input.MoveNext()) yield return null;
                    Check(p.State.Using,"Use restarts the cancelled animation"); pauseOnce=false;
                }
                int beforeStep=lamp ? room.Session.LampState.Step:0;
                ScreenCapture.CaptureScreenshot("Docs/Validation/"+(lamp ? "MainSimpleLampOperation"+beforeStep:"MainSimpleUsingTool"+tool)+".png"); yield return null;
                input=WaitForRoom(()=>lamp ? room.Session.LampState.Step>beforeStep || p.State?.Phase>phase : p.State.Completed || p.State.Phase>phase,
                    4,"Targeted Use animation did not finish "+tool,()=> { Release(); observe(); }); while(input.MoveNext()) yield return null;
                if(placement!=null) placement.Verify();
                if(tool==1 && phase==0) Check(lamp ? !room.Session.LampState.ReadyToPower:!p.State.Completed,"Meter still requires an explicit Use on the second contact");
            }
        }
        sealed class PlacementGeometryProbe
        {
            readonly MeshFilter copper;
            readonly MeshFilter[] solids;
            readonly Transform screw;
            readonly LineRenderer[] supplies;
            readonly Renderer sampleJacket,otherJacket;
            readonly int wireIndex;
            int samples;
            float firstProgress=1,lastProgress,minimum=float.PositiveInfinity;
            string collision="";
            string cableCollision="";
            public PlacementGeometryProbe(MainWorkshopExperience room,bool lamp)
            {
                copper=HardwareTransform(room,"Disconnected insulated wire").GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Exposed copper strands");
                string name=lamp ? "Lamp terminal screw "+(room.Session.LampState.Step<3 ? 0:1):"Destination clamp screw";
                screw=HardwareTransform(room,name);
                solids=screw.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name=="Bevelled slotted screw head" ||
                    m.name=="Steel screw shank" || m.name=="Helical screw thread").ToArray();
                Check(solids.Length==3,"Placement observes the actual head, shank and thread at "+name);
                if(lamp) {
                    wireIndex=room.Session.LampState.Step<3 ? 0:1;
                    supplies=room.GetComponentsInChildren<LineRenderer>(true).Where(l=>l.name=="Lamp wire 0" || l.name=="Lamp wire 1").OrderBy(l=>l.name).ToArray();
                    sampleJacket=copper.transform.parent.Find("Remaining wire insulation").GetComponent<Renderer>();
                    otherJacket=HardwareTransform(room,"Prepared wire end "+(1-wireIndex)).Find("Remaining wire insulation").GetComponent<Renderer>();
                }
            }
            public void Sample(float progress)
            {
                samples++; firstProgress=Mathf.Min(firstProgress,progress); lastProgress=Mathf.Max(lastProgress,progress);
                if(supplies!=null && (WireEntersBounds(supplies[1-wireIndex],sampleJacket.bounds) || WireEntersBounds(supplies[wireIndex],otherJacket.bounds)))
                    cableCollision="jacket/cable overlap at progress "+progress.ToString("0.000");
                var bounds=new Bounds[solids.Length];
                for(int i=0;i<solids.Length;i++) {
                    var local=solids[i].sharedMesh.bounds; bool first=true;
                    for(int corner=0;corner<8;corner++) {
                        var point=solids[i].transform.TransformPoint(local.center+Vector3.Scale(local.extents,
                            new Vector3((corner&1)==0 ? -1:1,(corner&2)==0 ? -1:1,(corner&4)==0 ? -1:1)));
                        if(first) { bounds[i]=new Bounds(point,Vector3.zero); first=false; } else bounds[i].Encapsulate(point);
                    }
                }
                foreach(var vertex in copper.sharedMesh.vertices) {
                    var point=copper.transform.TransformPoint(vertex);
                    float radius=new Vector2(point.x-screw.position.x,point.z-screw.position.z).magnitude;
                    for(int i=0;i<solids.Length;i++) {
                        // A cable above the head or below its underside is vertically clear.
                        // Within a part's height, the measured outer radius is a conservative solid boundary.
                        if(point.y<bounds[i].min.y+.00002f || point.y>bounds[i].max.y-.00002f) continue;
                        float margin=radius-Mathf.Max(bounds[i].extents.x,bounds[i].extents.z);
                        minimum=Mathf.Min(minimum,margin);
                        if(margin<-.00005f && string.IsNullOrEmpty(collision)) collision=solids[i].name+" at progress "+progress.ToString("0.000");
                    }
                }
            }
            public void Verify()
            {
                Check(samples>=6 && firstProgress<.35f && lastProgress>.85f,
                    "Placement geometry is observed through lift, travel, lowering, tangent approach and bending at "+screw.name);
                Check(string.IsNullOrEmpty(collision) && !float.IsInfinity(minimum) && minimum>.0001f,
                    "Animated copper clears the screw head and threaded shank throughout placement at "+screw.name+
                    " (minimum "+(minimum*1000).ToString("0.000")+" mm; "+(string.IsNullOrEmpty(collision) ? "no intersections":collision)+")");
                if(supplies!=null) Check(string.IsNullOrEmpty(cableCollision),
                    "Moving insulation clears the other supply cable throughout placement at "+screw.name+" "+cableCollision);
            }
        }
        static IEnumerator LegacyBuildSimpleMainLamp(MainWorkshopExperience room,bool verifyInterruption)
        {
            var session=room.Session; var practice=room.PracticeController;
            for(int step=0;step<7;step++) {
                CheckLampControls(room);
                Check(session.LampState.Step==step && !session.LampState.Practice.Selected,"Lamp step waits for tool selection "+step);
                int tool=LampAssemblyAssessment.Tools[step];
                var select=ClickLampTarget(room,tool,step==3); while(select.MoveNext()) yield return null;
                Check(session.LampState.Practice.Selected && session.LampState.Step==step,"Selecting the lamp tool creates no operation credit "+step);
                var input=RoomInputFor(.25f,Release); while(input.MoveNext()) yield return null;
                var use=UseSimpleOperation(room,tool,step%2==1,true,step==0 && verifyInterruption);
                while(use.MoveNext()) yield return null;
                Check(session.LampState.Step==step+1 && !session.LampState.Lit,"Targeted Use completes one operation while battery output remains off "+step);
                CheckPermanentMeterLeads(room);
                CheckLampWireClearance(room);
                CheckContextualSafetyProps(room);
                if(step==2 || step==5) {
                    int wire=step==2 ? 0:1;
                    CheckSeatedCopperHook(room,"Prepared wire end "+wire,"Lamp terminal screw "+wire,"Lamp terminal clamp "+wire);
                }
                input=RoomInputFor(.2f,Release); while(input.MoveNext()) yield return null;
            }
        }
    }
}
