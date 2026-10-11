using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// A simple low-poly digital multimeter: rubber holster, LCD with live digits, a rotary
    /// selector (OFF / V~ / Ω) and permanently attached black COM and red VΩ probe leads.
    /// It lies face-up: local +Y is the face normal and local +Z points to the display end.
    /// </summary>
    public sealed class WorkshopMultimeter : MonoBehaviour
    {
        public const float Width=.086f, Length=.165f, Thickness=.034f;
        const float LeadRadius=.0026f, ProbeLength=.085f, LeadLength=.90f;
        static readonly float[] DialAngles={-58f,0f,58f}; // Off, AcVolts, Ohms

        Material holster, face, lcd, dial, blackLead, redLead, metal, jackBlack, jackRed, labelInk;
        readonly List<Object> owned=new List<Object>();
        Transform pointer, displayRoot;
        TextMesh digits, unit, modeTag;
        MeshFilter blackCable, redCable;
        readonly Transform[] probes=new Transform[2];
        readonly Transform[] jacks=new Transform[2];
        readonly Vector3[] lastProbe=new Vector3[2];
        readonly Quaternion[] lastProbeRotation=new Quaternion[2];
        readonly Vector3[] restPosition=new Vector3[2];
        /// <summary>A placed probe stays where it was put in the world, even while the meter body is moved.</summary>
        readonly bool[] placed=new bool[2];
        readonly Pose[] placedPose=new Pose[2];
        readonly Quaternion[] restRotation=new Quaternion[2];
        Renderer[] bodyRenderers;
        public MeterMode Mode { get; private set; }
        public bool Built { get; private set; }
        public Transform BlackProbe => probes[0];
        public Transform RedProbe => probes[1];
        public Transform ComJack => jacks[0];
        public Transform VoltOhmJack => jacks[1];
        public Transform Display => displayRoot;
        public Transform Dial => pointer;
        /// <summary>World tip of a probe (index 0 black, 1 red).</summary>
        public Vector3 ProbeTip(bool red) => probes[red ? 1:0].TransformPoint(new Vector3(0,0,ProbeLength*.5f+.009f));
        public Bounds BodyBounds {
            get {
                var b=bodyRenderers[0].bounds;
                for(int i=1;i<bodyRenderers.Length;i++) b.Encapsulate(bodyRenderers[i].bounds);
                return b;
            }
        }

        public void Build()
        {
            if(Built) return;
            holster=Lit("Meter holster orange",new Color(.93f,.47f,.10f),.25f);
            face=Lit("Meter face",new Color(.16f,.17f,.18f),.35f);
            lcd=Lit("LCD glass",new Color(.66f,.72f,.62f),.75f); lcd.EnableKeyword("_EMISSION"); lcd.SetColor("_EmissionColor",new Color(.10f,.13f,.09f));
            dial=Lit("Selector knob",new Color(.10f,.10f,.11f),.45f);
            blackLead=Lit("Black lead",new Color(.03f,.03f,.035f),.42f);
            redLead=Lit("Red lead",new Color(.75f,.04f,.03f),.42f);
            metal=Lit("Probe tip steel",new Color(.78f,.80f,.82f),.75f); metal.SetFloat("_Metallic",.9f);
            jackBlack=blackLead; jackRed=redLead;
            labelInk=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="Meter ink",color=Color.white}; owned.Add(labelInk);

            var body=Group(transform,"Meter body",Vector3.zero);
            Box(body,"Rubber holster",new Vector3(0,Thickness*.5f,0),new Vector3(Width,Thickness,Length),holster);
            Box(body,"Holster bumper top",new Vector3(0,Thickness*.5f,Length*.5f-.004f),new Vector3(Width+.004f,Thickness+.003f,.010f),holster);
            Box(body,"Holster bumper bottom",new Vector3(0,Thickness*.5f,-Length*.5f+.004f),new Vector3(Width+.004f,Thickness+.003f,.010f),holster);
            Box(body,"Face plate",new Vector3(0,Thickness+.0006f,0),new Vector3(Width-.012f,.0016f,Length-.022f),face);
            displayRoot=Group(body,"Display",new Vector3(0,Thickness+.0016f,.045f));
            Box(displayRoot,"LCD bezel",Vector3.zero,new Vector3(.066f,.0012f,.040f),face);
            Box(displayRoot,"LCD",new Vector3(0,.0007f,0),new Vector3(.060f,.0010f,.033f),lcd);
            digits=Label(displayRoot,"Digits","",new Vector3(.013f,.0014f,-.002f),.0040f,new Color(.05f,.06f,.05f),TextAnchor.MiddleRight);
            unit=Label(displayRoot,"Unit","",new Vector3(.022f,.0014f,-.008f),.0018f,new Color(.05f,.06f,.05f),TextAnchor.MiddleLeft);
            modeTag=Label(displayRoot,"Mode","",new Vector3(-.022f,.0014f,.012f),.0013f,new Color(.05f,.06f,.05f),TextAnchor.MiddleLeft);
            Label(body,"Brand","WORKSHOP DMM",new Vector3(0,Thickness+.0016f,.073f),.0011f,new Color(.95f,.75f,.4f),TextAnchor.MiddleCenter);
            // Rotary selector with printed positions.
            var selector=Group(body,"Selector",new Vector3(0,Thickness+.0016f,-.012f));
            Cylinder(selector,"Dial ring",new Vector3(0,.0005f,0),.026f,.001f,face);
            pointer=Group(selector,"Selector knob",Vector3.zero);
            Cylinder(pointer,"Knob",new Vector3(0,.004f,0),.0185f,.008f,dial);
            Box(pointer,"Knob grip",new Vector3(0,.0085f,0),new Vector3(.006f,.003f,.034f),dial);
            Box(pointer,"Pointer mark",new Vector3(0,.0102f,.012f),new Vector3(.0022f,.0006f,.010f),Lit("Pointer white",Color.white,.5f));
            string[] marks={"OFF","V~","Ω"};
            for(int i=0;i<3;i++) {
                float a=DialAngles[i]*Mathf.Deg2Rad;
                Label(selector,"Mark "+marks[i],marks[i],new Vector3(Mathf.Sin(a)*.0315f,.0012f,Mathf.Cos(a)*.0315f),.0016f,Color.white,TextAnchor.MiddleCenter);
            }
            // Input jacks at the bottom edge.
            for(int i=0;i<2;i++) {
                var jack=Group(body,i==0 ? "COM jack":"VΩ jack",new Vector3(i==0 ? -.018f:.018f,Thickness+.0016f,-.062f));
                Cylinder(jack,"Jack collar",new Vector3(0,.0015f,0),.0058f,.003f,i==0 ? jackBlack:jackRed);
                Cylinder(jack,"Jack bore",new Vector3(0,.0031f,0),.0026f,.0004f,face);
                Label(body,"Jack label "+i,i==0 ? "COM":"VΩ",new Vector3(i==0 ? -.018f:.018f,Thickness+.0017f,-.072f),.0011f,Color.white,TextAnchor.MiddleCenter);
                jacks[i]=jack;
            }
            bodyRenderers=body.GetComponentsInChildren<Renderer>();
            for(int i=0;i<2;i++) {
                probes[i]=BuildProbe(i==1);
                restPosition[i]=new Vector3(i==0 ? -.070f:.070f,.0075f,-.045f);
                restRotation[i]=Quaternion.Euler(0,i==0 ? 196:164,0);
            }
            blackCable=MeshObject("Black COM lead",blackLead);
            redCable=MeshObject("Red VΩ lead",redLead);
            var hit=gameObject.AddComponent<BoxCollider>(); hit.center=new Vector3(0,Thickness*.5f,0); hit.size=new Vector3(Width,Thickness,Length);
            Built=true;
            RestProbes();
            SetMode(MeterMode.Off);
            Show("",false);
        }

        Transform BuildProbe(bool red)
        {
            var probe=new GameObject(red ? "Red probe":"Black probe").transform; probe.SetParent(transform,false);
            var material=red ? redLead:blackLead;
            // Local +Z is toward the tip.
            Cylinder(probe,"Handle",Vector3.zero,.0048f,ProbeLength,material,new Vector3(90,0,0));
            Cylinder(probe,"Finger guard",new Vector3(0,0,ProbeLength*.5f-.016f),.0072f,.003f,material,new Vector3(90,0,0));
            Cylinder(probe,"Tip",new Vector3(0,0,ProbeLength*.5f+.004f),.0011f,.012f,metal,new Vector3(90,0,0));
            Cylinder(probe,"Strain relief",new Vector3(0,0,-ProbeLength*.5f-.004f),.0035f,.010f,material,new Vector3(90,0,0));
            return probe;
        }

        /// <summary>Turns the selector. The reading is set separately by whoever owns the circuit.</summary>
        public void SetMode(MeterMode mode)
        {
            Mode=mode;
            pointer.localRotation=Quaternion.Euler(0,DialAngles[(int)mode],0);
            modeTag.text=mode==MeterMode.AcVolts ? "AC":mode==MeterMode.Ohms ? "Ω  •))":"";
            unit.text=mode==MeterMode.AcVolts ? "V":mode==MeterMode.Ohms ? "Ω":"";
            if(mode==MeterMode.Off) digits.text="";
            lcd.SetColor("_EmissionColor",mode==MeterMode.Off ? new Color(.04f,.05f,.04f):new Color(.16f,.20f,.13f));
        }

        public void Show(string value,bool beep)
        {
            if(Mode==MeterMode.Off) { digits.text=""; return; }
            digits.text=value;
            unit.text=value==WiringBoard.OpenDisplay || value=="Err" ? "":Mode==MeterMode.AcVolts ? "V":"Ω";
        }

        /// <summary>
        /// Places a probe tip at a world point, coming in along <paramref name="surface"/> (straight
        /// down onto a bench by default; into a wall outlet's slots from the room) and leaning back toward the viewer.
        /// </summary>
        public void PlaceProbe(bool red,Vector3 worldTip,Vector3 towardViewer,Vector3? surface=null)
        {
            var probe=probes[red ? 1:0];
            var lean=Vector3.Slerp(surface ?? Vector3.up,towardViewer.normalized,.32f).normalized;
            var rotation=Quaternion.LookRotation(-lean,Mathf.Abs(Vector3.Dot(lean,Vector3.forward))>.95f ? Vector3.up:Vector3.forward);
            probe.rotation=rotation;
            probe.position=worldTip-rotation*new Vector3(0,0,ProbeLength*.5f+.009f);
            int i=red ? 1:0; placed[i]=true; placedPose[i]=new Pose(probe.position,probe.rotation);
            RedrawLeads();
        }

        public void RestProbe(bool red)
        {
            int i=red ? 1:0;
            placed[i]=false;
            probes[i].localPosition=restPosition[i]; probes[i].localRotation=restRotation[i];
            RedrawLeads();
        }
        public void RestProbes() { RestProbe(false); RestProbe(true); }
        /// <summary>Puts the meter body (not its probes and leads) on a render layer of its own.</summary>
        public void SetBodyLayer(int layer)
        {
            foreach(var r in bodyRenderers) if(r!=null) r.gameObject.layer=layer;
            foreach(var t in transform.Find("Meter body").GetComponentsInChildren<Transform>(true)) t.gameObject.layer=layer;
        }

        Vector3 lastBody; Quaternion lastBodyRotation;
        void LateUpdate()
        {
            if(!Built || !placed[0] && !placed[1]) return;
            for(int i=0;i<2;i++) if(placed[i]) probes[i].SetPositionAndRotation(placedPose[i].position,placedPose[i].rotation);
            RedrawLeads();
        }
        public void RedrawLeads()
        {
            // Moving the meter body moves both jacks, so every lead follows it.
            bool bodyMoved=transform.position!=lastBody || transform.rotation!=lastBodyRotation;
            lastBody=transform.position; lastBodyRotation=transform.rotation;
            for(int i=0;i<2;i++) {
                if(!bodyMoved && probes[i].position==lastProbe[i] && probes[i].rotation==lastProbeRotation[i] && (i==0 ? blackCable:redCable).sharedMesh.vertexCount>0) continue;
                lastProbe[i]=probes[i].position; lastProbeRotation[i]=probes[i].rotation;
                DrawLead(i);
            }
        }

        void DrawLead(int i)
        {
            var jack=jacks[i];
            Vector3 start=transform.InverseTransformPoint(jack.TransformPoint(new Vector3(0,.003f,0)));
            Vector3 tail=transform.InverseTransformPoint(probes[i].TransformPoint(new Vector3(0,0,-ProbeLength*.5f-.009f)));
            Vector3 tailOut=transform.InverseTransformDirection(probes[i].TransformDirection(Vector3.back));
            float span=Vector3.Distance(start,tail);
            // A leaded cable leaves the jack upward, then the slack of a 90 cm lead drapes onto
            // whatever is underneath it before rising into the probe. Hung on a wall, the meter's
            // leads sag toward the floor and lie against the wall instead.
            bool level=Vector3.Dot(transform.up,Vector3.up)>.7f;
            var down=level ? Vector3.down:transform.InverseTransformDirection(Vector3.down);
            Vector3 c1=start+Vector3.up*Mathf.Min(.05f,span*.25f)+Vector3.back*Mathf.Min(.06f,span*.3f);
            Vector3 c2=tail+tailOut*Mathf.Min(.08f,span*.35f);
            float slack=Mathf.Min(level ? .30f:.16f,.5f*Mathf.Sqrt(Mathf.Max(0,LeadLength*LeadLength-span*span)));
            var points=new List<Vector3>(50);
            for(int s=0;s<=48;s++) {
                float t=s/48f, u=1-t;
                var p=u*u*u*start+3*u*u*t*c1+3*u*t*t*c2+t*t*t*tail+down*Mathf.Sin(t*Mathf.PI)*slack;
                p.y=Mathf.Max(p.y,FloorAt(p,level)+LeadRadius);
                points.Add(p);
            }
            CableMesh.Build((i==0 ? blackCable:redCable).sharedMesh,points,LeadRadius,.012f,8);
        }

        /// <summary>Raised surfaces the leads rest on (world bounds), such as the wiring board.</summary>
        public readonly List<Bounds> Supports=new List<Bounds>();
        /// <summary>
        /// Height a lead can rest at above this point (meter-local). Edges ramp down instead of
        /// stepping, so a lead drapes over the meter body or the board edge rather than through it.
        /// </summary>
        float FloorAt(Vector3 local,bool level)
        {
            const float ramp=1.2f;
            // The meter's back is on its bench (or wall), so that surface is local y = 0.
            float floor=Mathf.Max(0,Thickness+.002f-Outside(Mathf.Abs(local.x)-Width*.5f,Mathf.Abs(local.z)-Length*.5f)*ramp);
            if(!level) return floor;
            var world=transform.TransformPoint(local);
            foreach(var b in Supports) {
                float height=b.max.y-Outside(Mathf.Max(b.min.x-world.x,world.x-b.max.x),Mathf.Max(b.min.z-world.z,world.z-b.max.z))*ramp;
                floor=Mathf.Max(floor,transform.InverseTransformPoint(new Vector3(world.x,height,world.z)).y);
            }
            return floor;
        }
        static float Outside(float dx,float dz) => new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dz)).magnitude;

        // ---------------------------------------------------------------- helpers
        Material Lit(string name,Color color,float smoothness)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=name,color=color};
            m.SetFloat("_Smoothness",smoothness); owned.Add(m); return m;
        }
        Transform Group(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=position; return t;
        }
        Transform Box(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material; Kill(go.GetComponent<Collider>()); return go.transform;
        }
        Transform Cylinder(Transform parent,string name,Vector3 position,float radius,float height,Material material,Vector3 euler=default)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            go.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=material; Kill(go.GetComponent<Collider>()); return go.transform;
        }
        MeshFilter MeshObject(string name,Material material)
        {
            var go=new GameObject(name); go.transform.SetParent(transform,false);
            var filter=go.AddComponent<MeshFilter>(); var mesh=new Mesh {name=name}; mesh.MarkDynamic(); owned.Add(mesh); filter.sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=material; return filter;
        }
        TextMesh Label(Transform parent,string name,string text,Vector3 position,float size,Color color,TextAnchor anchor)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=new Vector3(90,0,0);
            var label=go.AddComponent<TextMesh>(); label.text=text; label.fontSize=64; label.characterSize=size; label.anchor=anchor;
            label.alignment=TextAlignment.Center; label.color=color; label.fontStyle=FontStyle.Bold;
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
            return label;
        }
        static void Kill(Object item) { if(item==null) return; if(Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
        void OnDestroy() { foreach(var item in owned) if(item!=null) Kill(item); }
    }
}
