using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Permanent COM and V/ohm leads belonging to the supplied meter, including its movable probes.</summary>
    [DisallowMultipleComponent]
    public sealed class MeterTestLeads : MonoBehaviour
    {
        [SerializeField] Transform accessories, negativeSocket, positiveSocket, negativeProbe, positiveProbe;
        [SerializeField] LineRenderer negativeWire, positiveWire;
        [SerializeField] Vector3 negativeHome, positiveHome;
        [SerializeField] Quaternion restRotation;
        [System.NonSerialized] Renderer[] body;
        readonly Vector3[] negativeRoute=new Vector3[7], positiveRoute=new Vector3[7];
        const int CornerSamples=4;
        const float CornerRadius=.018f;
        bool inUse;
        public Transform NegativeProbe => negativeProbe;
        public Transform PositiveProbe => positiveProbe;
        public LineRenderer NegativeWire => negativeWire;
        public LineRenderer PositiveWire => positiveWire;
        public Transform NegativeSocket => negativeSocket;
        public Transform PositiveSocket => positiveSocket;
        public bool Complete => accessories!=null && negativeSocket!=null && positiveSocket!=null && negativeWire!=null && positiveWire!=null && negativeProbe!=null && positiveProbe!=null;
        public Bounds BodyBounds {
            get {
                bool missing=body==null || body.Length==0;
                if(!missing) for(int i=0;i<body.Length;i++) if(body[i]==null) { missing=true; break; }
                if(missing) body=GetComponentsInChildren<Renderer>(true).Where(r=>accessories==null || !r.transform.IsChildOf(accessories)).ToArray();
                if(body.Length==0) throw new System.InvalidOperationException("Detector body geometry is missing.");
                var bounds=body[0].bounds;
                for(int i=1;i<body.Length;i++) bounds.Encapsulate(body[i].bounds);
                return bounds;
            }
        }
        public void Build(Material red, Material black, Material metal)
        {
            if(Complete) { AlignSockets(); return; }
            var bounds=BodyBounds;
            accessories=new GameObject("Permanent COM and V-ohm leads").transform; accessories.SetParent(transform,false);
            negativeSocket=Socket("COM negative socket",new Vector3(bounds.center.x,bounds.max.y+.004f,bounds.min.z+.035f),black);
            positiveSocket=Socket("V-ohm positive socket",new Vector3(bounds.center.x+.038f,bounds.max.y+.004f,bounds.min.z+.035f),red);
            Label("COM / -",negativeSocket.position+new Vector3(0,.004f,.025f));
            Label("VΩ / +",positiveSocket.position+new Vector3(0,.004f,.025f));
            negativeProbe=Probe("Black COM probe",new Vector3(bounds.min.x-.060f,bounds.max.y+.006f,bounds.min.z+.065f),black,metal);
            positiveProbe=Probe("Red positive probe",new Vector3(bounds.max.x+.060f,bounds.max.y+.006f,bounds.min.z+.065f),red,metal);
            negativeHome=negativeProbe.localPosition; positiveHome=positiveProbe.localPosition; restRotation=negativeProbe.localRotation;
            negativeWire=Wire("Permanent black lead",black); positiveWire=Wire("Permanent red lead",red);
            Draw();
        }
        void AlignSockets()
        {
            var bounds=BodyBounds;
            negativeSocket.position=new Vector3(bounds.center.x,bounds.max.y+.004f,bounds.min.z+.035f);
            positiveSocket.position=new Vector3(bounds.center.x+.038f,bounds.max.y+.004f,bounds.min.z+.035f);
            foreach(var label in accessories.GetComponentsInChildren<TextMesh>(true)) {
                if(label.text=="COM / -") label.transform.position=negativeSocket.position+new Vector3(0,.004f,.025f);
                if(label.text=="VΩ / +") label.transform.position=positiveSocket.position+new Vector3(0,.004f,.025f);
            }
            Draw();
        }
        Transform Socket(string title,Vector3 position,Material material)
        {
            var socket=Part(title,PrimitiveType.Cylinder,accessories,new Vector3(.011f,.004f,.011f),material);
            socket.position=position; socket.rotation=Quaternion.identity; return socket;
        }
        Transform Probe(string title,Vector3 position,Material grip,Material metal)
        {
            var root=new GameObject(title).transform; root.SetParent(accessories,false); root.position=position; root.rotation=Quaternion.Euler(90,0,0);
            Part(title+" insulated grip",PrimitiveType.Cylinder,root,new Vector3(.014f,.040f,.014f),grip).position=position+root.up*.055f;
            Part(title+" metal contact",PrimitiveType.Cylinder,root,new Vector3(.003f,.013f,.003f),metal).position=position+root.up*.015f;
            return root;
        }
        static Transform Part(string title,PrimitiveType primitive,Transform parent,Vector3 worldSize,Material material)
        {
            var obj=GameObject.CreatePrimitive(primitive); obj.name=title; obj.transform.SetParent(parent,false);
            obj.transform.localScale=new Vector3(worldSize.x/parent.lossyScale.x,worldSize.y/parent.lossyScale.y,worldSize.z/parent.lossyScale.z);
            obj.GetComponent<Renderer>().sharedMaterial=material;
            var collider=obj.GetComponent<Collider>();
            if(Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            return obj.transform;
        }
        void Label(string text,Vector3 position)
        {
            var obj=new GameObject(text); obj.transform.SetParent(accessories,false); obj.transform.position=position; obj.transform.rotation=Quaternion.Euler(90,0,0);
            obj.transform.localScale=Vector3.one/transform.lossyScale.x;
            var label=obj.AddComponent<TextMesh>(); label.text=text; label.fontSize=40; label.characterSize=.0018f; label.anchor=TextAnchor.MiddleCenter; label.color=Color.white;
        }
        LineRenderer Wire(string title,Material material)
        {
            var obj=new GameObject(title); obj.transform.SetParent(accessories,false); var line=obj.AddComponent<LineRenderer>();
            line.useWorldSpace=false; line.positionCount=24; line.startWidth=line.endWidth=.0035f; line.numCornerVertices=3; line.sharedMaterial=material;
            return line;
        }
        public void UseContacts(Vector3 negative, Vector3 positive)
        {
            if(!Complete) return;
            inUse=true; negativeProbe.position=negative; positiveProbe.position=positive;
            // Lay the grips toward the bench front, clear of the screw, holder and battery.
            // Their tip roots stay on the authored contact points.
            negativeProbe.rotation=positiveProbe.rotation=Quaternion.FromToRotation(Vector3.up,new Vector3(0,.25f,-.97f)); Draw();
        }
        public void Rest()
        {
            if(!Complete || !inUse) return;
            inUse=false; negativeProbe.localPosition=negativeHome; positiveProbe.localPosition=positiveHome;
            negativeProbe.localRotation=positiveProbe.localRotation=restRotation; Draw();
        }
        void LateUpdate() { if(Complete) Draw(); }
        void Draw()
        {
            var bounds=BodyBounds;
            DrawWire(negativeWire,negativeSocket,negativeProbe,negativeRoute,bounds,true);
            DrawWire(positiveWire,positiveSocket,positiveProbe,positiveRoute,bounds,false);
        }
        void DrawWire(LineRenderer line,Transform socket,Transform probe,Vector3[] route,Bounds bounds,bool negative)
        {
            var start=socket.position; var end=probe.position+probe.up*.10f;
            float front=bounds.min.z-(negative ? .029f:.018f);
            float raised=Mathf.Max(start.y+.018f,bounds.max.y+.018f);
            float height=Mathf.Max(bounds.min.y+.012f,Mathf.Min(start.y-.008f,end.y+.008f))+(negative ? 0:.005f);
            // First rise out of the jack, then leave the meter above its front edge.
            // Travel in separate lanes in front of the body before approaching the grip's back.
            // Each rounded corner stays inside its control triangle, avoiding spline overshoot
            // through the meter or below the bench. Buffers are reused during probe animation.
            route[0]=start;
            route[1]=new Vector3(start.x,raised,start.z);
            route[2]=new Vector3(start.x,raised,front);
            route[3]=new Vector3(start.x,height,front);
            float probeLane=end.x+(inUse ? 0:negative ? -.032f:.032f);
            route[4]=new Vector3(probeLane,height,front);
            route[5]=end+probe.up*.032f;
            route[6]=end;
            int count=2+(route.Length-2)*(CornerSamples+1);
            if(line.positionCount!=count) line.positionCount=count;
            int index=0;
            SetWirePoint(line,index++,start);
            for(int corner=1;corner<route.Length-1;corner++) {
                var point=route[corner]; var previous=route[corner-1]-point; var next=route[corner+1]-point;
                float previousLength=previous.magnitude, nextLength=next.magnitude;
                var entry=point+previous*(previousLength>.0001f ? Mathf.Min(CornerRadius,previousLength*.45f)/previousLength:0);
                var exit=point+next*(nextLength>.0001f ? Mathf.Min(CornerRadius,nextLength*.45f)/nextLength:0);
                SetWirePoint(line,index++,entry);
                for(int sample=1;sample<=CornerSamples;sample++) {
                    float t=sample/(float)CornerSamples, oneMinus=1-t;
                    SetWirePoint(line,index++,oneMinus*oneMinus*entry+2*oneMinus*t*point+t*t*exit);
                }
            }
            // Exact endpoints preserve each permanent jack-to-probe connection.
            SetWirePoint(line,index,end);
        }
        static void SetWirePoint(LineRenderer line,int index,Vector3 point) => line.SetPosition(index,line.transform.InverseTransformPoint(point));
    }
}
