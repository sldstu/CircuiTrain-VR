using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        // Focus is independent of the currently held clip. Merely highlighting a control
        // must never record a contact or change the selected lead.
        int meterFocusedChoice;
        Transform controlledMeterRoot, controlledMeterReadout;
        readonly Transform[] controlledClips=new Transform[2], controlledClipJaws=new Transform[2];
        readonly Transform[] controlledMeterChoices=new Transform[4];
        readonly Renderer[] controlledMeterChoicePads=new Renderer[4];
        readonly TextMesh[] controlledMeterChoiceText=new TextMesh[4];
        readonly LineRenderer[] controlledMeterWires=new LineRenderer[2];
        readonly Vector3[][] controlledMeterRoutes={new Vector3[8],new Vector3[8]};
        readonly List<Renderer> controlledMeterHidden=new List<Renderer>();
        readonly List<bool> controlledMeterHiddenStates=new List<bool>();
        readonly string[] controlledMeterLabels={"Meter","Black","Red","Exit"};
        Material controlledMeterPanel, controlledMeterFocus, controlledMeterInk;
        LineRenderer controlledMeterOutline;
        TextMesh controlledMeterReading;
        Vector3 controlledMeterHomePosition, controlledMeterHomeScale;
        Quaternion controlledMeterHomeRotation;
        bool controlledMeterVisible, controlledMeterLeadsEnabled;
        float controlledMeterDepth;

        public bool ControlledMeterVisible => controlledMeterVisible;
        public int ControlledMeterFocusedChoice => meterFocusedChoice;
        public Vector3 MeterChoicePosition(int choice) => controlledMeterChoices[Mathf.Clamp(choice,0,3)]!=null
            ? controlledMeterChoices[Mathf.Clamp(choice,0,3)].position : Vector3.zero;
        public Vector3 ControlledClipPosition(bool positive) => controlledClips[positive ? 1:0]!=null
            ? controlledClips[positive ? 1:0].position : Vector3.zero;

        void BuildControlledMeter()
        {
            if(controlledMeterRoot!=null) return;
            controlledMeterRoot=Group(transform,"Manual meter controls",Vector3.zero);
            controlledMeterPanel=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {
                name="Meter control charcoal", color=new Color(.045f,.065f,.075f)
            };
            controlledMeterFocus=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {
                name="Meter current control gold", color=new Color(1,.72f,.12f)
            };
            controlledMeterInk=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {
                name="Meter readout dark", color=new Color(.018f,.027f,.022f)
            };
            for(int i=0;i<2;i++) {
                controlledClips[i]=BuildMeterClip(controlledMeterRoot,i==0 ? "Black COM working clip":"Red positive working clip",i==0 ? black:red,out controlledClipJaws[i]);
                var wireObject=new GameObject(i==0 ? "Manual black clip cable":"Manual red clip cable");
                wireObject.transform.SetParent(controlledMeterRoot,false);
                var wire=wireObject.AddComponent<LineRenderer>();
                wire.sharedMaterial=i==0 ? black:red; wire.useWorldSpace=true;
                wire.startWidth=wire.endWidth=.007f; wire.numCornerVertices=4; wire.numCapVertices=4;
                wire.generateLightingData=true; controlledMeterWires[i]=wire;
            }
            for(int i=0;i<4;i++) {
                var item=Group(controlledMeterRoot,"Meter focus "+controlledMeterLabels[i],Vector3.zero);
                controlledMeterChoices[i]=item;
                controlledMeterChoicePads[i]=Part(item,"Focus pad",PrimitiveType.Cube,Vector3.zero,Vector3.one,controlledMeterPanel).GetComponent<Renderer>();
                var labelObject=Group(item,"Label",new Vector3(0,0,-.001f));
                var label=labelObject.gameObject.AddComponent<TextMesh>();
                label.text=controlledMeterLabels[i]; label.fontSize=48; label.characterSize=.0026f;
                label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center; label.color=Color.white;
                controlledMeterChoiceText[i]=label;
            }
            controlledMeterReadout=Group(controlledMeterRoot,"Manual meter readout",Vector3.zero);
            Part(controlledMeterReadout,"Contact readout backing",PrimitiveType.Cube,Vector3.zero,new Vector3(.115f,.046f,.0015f),controlledMeterInk);
            var text=Group(controlledMeterReadout,"Reading",new Vector3(0,0,-.001f));
            controlledMeterReading=text.gameObject.AddComponent<TextMesh>();
            controlledMeterReading.fontSize=48; controlledMeterReading.characterSize=.0023f;
            controlledMeterReading.anchor=TextAnchor.MiddleCenter; controlledMeterReading.alignment=TextAlignment.Center;
            controlledMeterReading.color=new Color(.45f,1,.56f);
            var outlineObject=Group(controlledMeterRoot,"Meter body focus",Vector3.zero);
            controlledMeterOutline=outlineObject.gameObject.AddComponent<LineRenderer>();
            controlledMeterOutline.useWorldSpace=true; controlledMeterOutline.loop=true;
            controlledMeterOutline.positionCount=4; controlledMeterOutline.startWidth=controlledMeterOutline.endWidth=.0025f;
            controlledMeterOutline.sharedMaterial=controlledMeterFocus;
        }

        Transform BuildMeterClip(Transform parent,string name,Material insulation,out Transform jaw)
        {
            var root=Group(parent,name,Vector3.zero);
            Part(root,"Insulated clip grip",PrimitiveType.Capsule,new Vector3(0,0,.048f),new Vector3(.018f,.031f,.018f),insulation).localRotation=Quaternion.Euler(90,0,0);
            Part(root,"Cable strain relief",PrimitiveType.Cylinder,new Vector3(0,0,.075f),new Vector3(.009f,.009f,.009f),insulation).localRotation=Quaternion.Euler(90,0,0);
            Part(root,"Lower contact jaw",PrimitiveType.Cube,new Vector3(0,-.0045f,.011f),new Vector3(.014f,.0024f,.026f),metal);
            jaw=Group(root,"Moving upper jaw",new Vector3(0,.0045f,.024f));
            Part(jaw,"Upper contact jaw",PrimitiveType.Cube,new Vector3(0,0,-.013f),new Vector3(.014f,.0024f,.026f),metal);
            Part(root,"Clip hinge pin",PrimitiveType.Cylinder,new Vector3(0,0,.025f),new Vector3(.006f,.009f,.006f),metal).localRotation=Quaternion.Euler(0,0,90);
            for(int tooth=0;tooth<4;tooth++) {
                float z=.002f+tooth*.003f;
                Part(root,"Lower jaw tooth "+tooth,PrimitiveType.Cube,new Vector3(0,-.0028f,z),new Vector3(.011f,.001f,.001f),metal);
                Part(jaw,"Upper jaw tooth "+tooth,PrimitiveType.Cube,new Vector3(0,-.0017f,z-.024f),new Vector3(.011f,.001f,.001f),metal);
            }
            return root;
        }

        void BeginControlledMeter()
        {
            BuildControlledMeter();
            if(controlledMeterVisible) return;
            var meter=tools[1].transform;
            controlledMeterHomePosition=meter.position; controlledMeterHomeRotation=meter.rotation; controlledMeterHomeScale=meter.localScale;
            controlledMeterLeadsEnabled=meterLeads.enabled;
            meterLeads.Rest(); meterLeads.enabled=false;
            controlledMeterHidden.Clear(); controlledMeterHiddenStates.Clear();
            // The permanent socket geometry stays with the supplied body. Its parked
            // probes, labels and tabletop routes return exactly as they were on exit.
            var accessories=meterLeads.NegativeSocket.parent;
            foreach(var renderer in accessories.GetComponentsInChildren<Renderer>(true)) {
                if(renderer.transform==meterLeads.NegativeSocket || renderer.transform==meterLeads.PositiveSocket) continue;
                controlledMeterHidden.Add(renderer); controlledMeterHiddenStates.Add(renderer.enabled); renderer.enabled=false;
            }
            controlledMeterVisible=true; meterFocusedChoice=0;
            controlledMeterRoot.gameObject.SetActive(true);
        }

        void PresentControlledMeter(ToolUsePractice p)
        {
            BeginControlledMeter();
            if(view==null) return;
            controlledMeterDepth=Mathf.Max(.56f,view.nearClipPlane+.20f);
            var meter=tools[1].transform;
            // The imported meter is authored upright: local Y is its length and +Z
            // is the front face. Keep that face toward the viewer when enlarging it.
            meter.rotation=Quaternion.LookRotation(-view.transform.forward,view.transform.up);
            meter.localScale=controlledMeterHomeScale;
            GetMeterCameraExtents(out _,out float bodyWidth,out float bodyHeight,out _);
            float vertical=2*controlledMeterDepth*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
            float factor=Mathf.Min(vertical*.53f/Mathf.Max(.0001f,bodyHeight),vertical*view.aspect*.28f/Mathf.Max(.0001f,bodyWidth));
            meter.localScale=controlledMeterHomeScale*factor;
            SetCenter(1,view.ViewportToWorldPoint(new Vector3(.20f,.59f,controlledMeterDepth)));
            GetMeterCameraExtents(out Vector3 center,out bodyWidth,out bodyHeight,out float thickness);

            float faceDepth=Vector3.Dot(center-view.transform.position,view.transform.forward)-thickness*.5f-.007f;
            var frontCenter=center-view.transform.forward*(thickness*.5f+.007f);
            controlledMeterReadout.rotation=view.transform.rotation;
            controlledMeterReadout.position=frontCenter+view.transform.up*(bodyHeight*.29f);
            controlledMeterReadout.localScale=Vector3.one*factor;
            controlledMeterReading.text=p.Completed ? "CONTACTS OK":p.BlackAttached && p.RedAttached ? "READY":p.BlackAttached || p.RedAttached ? "ONE CLIP":"OFF";
            reading.gameObject.SetActive(false); display.gameObject.SetActive(false);
            controlledMeterOutline.enabled=meterFocusedChoice==0;
            float w=bodyWidth*.5f+.007f,h=bodyHeight*.5f+.007f;
            controlledMeterOutline.SetPosition(0,frontCenter-view.transform.right*w-view.transform.up*h);
            controlledMeterOutline.SetPosition(1,frontCenter+view.transform.right*w-view.transform.up*h);
            controlledMeterOutline.SetPosition(2,frontCenter+view.transform.right*w+view.transform.up*h);
            controlledMeterOutline.SetPosition(3,frontCenter-view.transform.right*w+view.transform.up*h);
            for(int i=0;i<4;i++) {
                var item=controlledMeterChoices[i]; item.rotation=view.transform.rotation;
                item.position=view.ViewportToWorldPoint(new Vector3(.055f+i*.095f,.295f,faceDepth));
                controlledMeterChoicePads[i].transform.localScale=new Vector3(vertical*view.aspect*.088f,vertical*.044f,.001f);
                controlledMeterChoicePads[i].sharedMaterial=i==meterFocusedChoice ? controlledMeterFocus:controlledMeterPanel;
                controlledMeterChoiceText[i].color=i==meterFocusedChoice ? new Color(.075f,.06f,.015f):Color.white;
            }
            for(int i=0;i<2;i++) {
                bool positive=i==1,attached=positive ? p.RedAttached:p.BlackAttached;
                bool held=p.MeterChoice==i+1 && !attached && !p.Completed;
                var clip=controlledClips[i];
                if(attached) {
                    clip.rotation=Quaternion.LookRotation(new Vector3(0,.30f,-.954f),Vector3.up);
                    // Centre the closed jaws on the contact, accounting for their local forward offset.
                    clip.position=Point(positive ? .65f:0,0)+Vector3.up*.001f-clip.rotation*new Vector3(0,0,.011f);
                } else if(held) {
                    clip.position=Point(p.X,p.Y)+Vector3.up*.045f;
                    clip.rotation=Quaternion.LookRotation(new Vector3(0,.30f,-.954f),Vector3.up);
                } else {
                    clip.position=view.ViewportToWorldPoint(new Vector3(positive ? .345f:.065f,.23f,controlledMeterDepth+.045f));
                    clip.rotation=Quaternion.LookRotation(-view.transform.up,-view.transform.forward);
                }
                controlledClipJaws[i].localRotation=Quaternion.Euler(attached ? 0:24,0,0);
                DrawControlledMeterCable(i,attached || held);
            }
        }

        void GetMeterCameraExtents(out Vector3 center,out float width,out float height,out float depth)
        {
            var min=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            var accessories=meterLeads.NegativeSocket.parent;
            foreach(var renderer in toolRenderers[1]) {
                if(renderer==null || renderer.transform.IsChildOf(accessories)) continue;
                var b=renderer.localBounds;
                for(int corner=0;corner<8;corner++) {
                    var local=b.center+Vector3.Scale(b.extents,new Vector3((corner&1)==0 ? -1:1,(corner&2)==0 ? -1:1,(corner&4)==0 ? -1:1));
                    var world=renderer.transform.TransformPoint(local)-view.transform.position;
                    var point=new Vector3(Vector3.Dot(world,view.transform.right),Vector3.Dot(world,view.transform.up),Vector3.Dot(world,view.transform.forward));
                    min=Vector3.Min(min,point); max=Vector3.Max(max,point);
                }
            }
            var midpoint=(min+max)*.5f;
            center=view.transform.position+view.transform.right*midpoint.x+view.transform.up*midpoint.y+view.transform.forward*midpoint.z;
            width=max.x-min.x; height=max.y-min.y; depth=max.z-min.z;
        }

        void DrawControlledMeterCable(int index,bool onBench)
        {
            var clip=controlledClips[index]; var start=(index==0 ? meterLeads.NegativeSocket:meterLeads.PositiveSocket).position;
            var end=clip.TransformPoint(new Vector3(0,0,.085f)); var route=controlledMeterRoutes[index];
            float lane=index==0 ? .012f:.405f;
            route[0]=start;
            route[1]=start-view.transform.forward*.025f;
            route[2]=view.ViewportToWorldPoint(new Vector3(lane,.305f,controlledMeterDepth-.01f));
            route[3]=view.ViewportToWorldPoint(new Vector3(lane,-.02f,controlledMeterDepth+.08f));
            if(onBench) {
                route[4]=new Vector3(end.x,Mathf.Max(OperationOrigin.y+.06f,end.y+.03f),OperationOrigin.z-.16f);
                route[5]=new Vector3(end.x,end.y+.025f,end.z-.025f);
                route[6]=end+clip.forward*.015f;
            } else {
                route[4]=view.ViewportToWorldPoint(new Vector3(index==0 ? .035f:.375f,.06f,controlledMeterDepth+.06f));
                route[5]=end+clip.forward*.045f;
                route[6]=end+clip.forward*.018f;
            }
            route[7]=end; DrawLampRoute(controlledMeterWires[index],route);
        }

        bool MeterSelectionAtPointer(Vector2 point,out int choice)
        {
            choice=-1;
            if(!controlledMeterVisible || view==null) return false;
            for(int i=0;i<4;i++) {
                var center=view.WorldToScreenPoint(controlledMeterChoices[i].position);
                var viewport=view.pixelRect;
                var rect=new Rect(center.x-viewport.width*.046f,center.y-viewport.height*.026f,viewport.width*.092f,viewport.height*.052f);
                if(rect.Contains(point)) { choice=i; return true; }
            }
            // Clicking the supplied meter's face is the same single Meter control.
            GetMeterCameraExtents(out Vector3 bodyCenter,out float width,out float height,out float thickness);
            var centerPoint=view.WorldToScreenPoint(bodyCenter-view.transform.forward*(thickness*.5f+.008f));
            var left=view.WorldToScreenPoint(bodyCenter-view.transform.right*(width*.5f));
            var top=view.WorldToScreenPoint(bodyCenter+view.transform.up*(height*.5f));
            var bodyRect=new Rect(centerPoint.x-Mathf.Abs(centerPoint.x-left.x),centerPoint.y-Mathf.Abs(top.y-centerPoint.y),Mathf.Abs(centerPoint.x-left.x)*2,Mathf.Abs(top.y-centerPoint.y)*2);
            if(bodyRect.Contains(point)) { choice=0; return true; }
            return false;
        }

        void ResetControlledMeter()
        {
            if(!controlledMeterVisible) return;
            controlledMeterVisible=false;
            if(tools!=null && tools.Length>1 && tools[1]!=null) {
                var meter=tools[1].transform;
                meter.localScale=controlledMeterHomeScale; meter.rotation=controlledMeterHomeRotation; meter.position=controlledMeterHomePosition;
            }
            for(int i=0;i<controlledMeterHidden.Count;i++) if(controlledMeterHidden[i]!=null) controlledMeterHidden[i].enabled=controlledMeterHiddenStates[i];
            if(meterLeads!=null) { meterLeads.enabled=controlledMeterLeadsEnabled; meterLeads.Rest(); }
            if(controlledMeterRoot!=null) controlledMeterRoot.gameObject.SetActive(false);
            meterFocusedChoice=0;
        }

        void DisposeControlledMeter()
        {
            ResetControlledMeter();
            foreach(var material in new[]{controlledMeterPanel,controlledMeterFocus,controlledMeterInk}) if(material!=null) Destroy(material);
            if(controlledMeterRoot!=null) Destroy(controlledMeterRoot.gameObject);
        }
    }
}
