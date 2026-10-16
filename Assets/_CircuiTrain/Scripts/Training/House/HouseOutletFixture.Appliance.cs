using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// What the guide's explanations show around an outlet: a desk fan plugged into it (its switch on
    /// the base, a metal case wired to the plug's round ground pin, blades that turn while current runs
    /// through its motor), a hand that reaches out and touches it, and a cutaway that takes the cover
    /// plate and the box's walls away so the screws and their wires can be seen. The current is drawn
    /// along the plug, cord, stem and case; the hand carries it down to the floor.
    /// </summary>
    public sealed partial class HouseOutletFixture
    {
        const float FanHeadHeight=.27f, GuardRadius=.115f;
        Transform fan, fanHead, fanBlades, fanSwitch, plug, hand;
        MeshFilter cord;
        readonly List<Vector3> cordRoute=new List<Vector3>();
        Material fanBody, fanMetal, fanBladeMat, fanSwitchMat, cordMat, skin, sleeve;
        char fanOutlet='A';
        float bladeSpeed, bladeTarget, floorY;
        Vector3 handTarget;
        public bool ApplianceShown => fan!=null && fan.gameObject.activeSelf;
        public bool HandShown => hand!=null && hand.gameObject.activeSelf;
        public bool FanRunning => bladeTarget>0;
        public char ApplianceOutlet => fanOutlet;
        /// <summary>A spot on top of the fan's metal motor case: where a worn wire touches it, and where a hand does.</summary>
        public Vector3 FanCasePoint => fanHead.TransformPoint(new Vector3(0,.046f,-.035f));
        /// <summary>The motor's hub behind the guard, where a hand cleaning the fan reaches in.</summary>
        public Vector3 FanMotorPoint => fanHead.TransformPoint(new Vector3(.03f,.02f,.03f));
        public Vector3 FanSwitchPoint => fanSwitch.position;
        public Bounds ApplianceBounds
        {
            get {
                var bounds=new Bounds(fan.position+Vector3.up*.18f,new Vector3(.3f,.36f,.3f));
                if(plug!=null) bounds.Encapsulate(plug.position);
                if(HandShown) bounds.Encapsulate(hand.position);
                return bounds;
            }
        }

        // ---------------------------------------------------------------- showing it
        /// <summary>Plugs the fan into <paramref name="outlet"/> (fitted): on the trainer board it stands on the ledge, in the sala on the floor.</summary>
        public void ShowAppliance(char outlet)
        {
            var u=Find(outlet); if(u==null) return;
            if(fan==null) BuildFan();
            fanOutlet=outlet;
            var out_=u.Anchor.up; var right=u.Anchor.right;
            out_.y=0; out_.Normalize(); right.y=0; right.Normalize();
            Vector3 foot;
            if(u.Surface && support!=null) {
                // The trainer board's ledge, left of the learner's outlet.
                var top=support.bounds.max.y;
                foot=u.Anchor.position-right*.20f+out_*.075f; foot.y=top;
                floorY=house!=null ? house.WorkWall.position.y:top-1f;
            } else {
                floorY=house!=null ? house.WorkWall.position.y:u.Anchor.position.y-.3f;
                foot=u.Anchor.position-right*.30f+out_*.24f; foot.y=floorY;
            }
            // Facing the room, turned a little toward its outlet.
            fan.SetPositionAndRotation(foot,Quaternion.LookRotation((out_*.85f+right*.45f).normalized,Vector3.up));
            fan.gameObject.SetActive(true);
            // The plug in the top module's slots, its cord down and over to the fan's base.
            var lineSlot=u.Slot[0].position; var neutralSlot=u.Slot[1].position; var groundHole=u.Slot[2].position;
            var face=(lineSlot+neutralSlot)*.5f;
            var centre=Vector3.Lerp(face,groundHole,.45f)+u.Anchor.up*.011f;
            plug.SetPositionAndRotation(centre,u.Anchor.rotation);
            plug.gameObject.SetActive(true);
            cordRoute.Clear();
            var exit=centre-u.Anchor.forward*.02f+u.Anchor.up*.004f;
            var baseIn=fan.TransformPoint(new Vector3(0,.012f,-.07f));
            cordRoute.Add(exit);
            cordRoute.Add(exit-Vector3.up*.05f+u.Anchor.up*.02f);
            var drop=new Vector3(exit.x,baseIn.y+.006f,exit.z)+u.Anchor.up*.04f;
            cordRoute.Add(Vector3.Lerp(exit,drop,.7f)+u.Anchor.up*.02f);
            cordRoute.Add(drop);
            cordRoute.Add(Vector3.Lerp(drop,baseIn,.5f)+Vector3.up*.003f);
            cordRoute.Add(baseIn-fan.forward*.03f);
            cordRoute.Add(baseIn);
            var local=new List<Vector3>(); foreach(var p in cordRoute) local.Add(transform.InverseTransformPoint(p));
            CableMesh.Build(cord.sharedMesh,local,.0028f,.02f,8);
            cord.gameObject.SetActive(true);
            SetFanSwitch(true); SetFanRunning(false); bladeSpeed=0;
        }
        public void HideAppliance()
        {
            if(fan==null) return;
            fan.gameObject.SetActive(false); plug.gameObject.SetActive(false); cord.gameObject.SetActive(false); HideHand();
        }
        public void SetFanSwitch(bool on) { if(fanSwitch!=null) fanSwitch.localRotation=Quaternion.Euler(on ? -22:22,0,0); }
        /// <summary>The motor has current: the blades spin up (and coast down when it stops).</summary>
        public void SetFanRunning(bool running) { bladeTarget=running ? 1440:0; }
        void Update()
        {
            UpdateFlicker();
            if(fanBlades==null || !fanBlades.gameObject.activeInHierarchy) return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            bladeSpeed=Mathf.MoveTowards(bladeSpeed,bladeTarget,dt*(bladeTarget>bladeSpeed ? 900:420));
            fanBlades.Rotate(0,0,-bladeSpeed*dt,Space.Self);
        }

        /// <summary>
        /// The hand reaching for <paramref name="target"/> from <paramref name="from"/>: <paramref name="reach"/>
        /// 0 is a hand's length back, 1 has the fingertip on it.
        /// </summary>
        public void ShowHand(Vector3 target,Vector3 from,float reach)
        {
            if(fan==null) BuildFan();
            handTarget=target;
            var direction=(target-from).normalized;
            hand.SetPositionAndRotation(target-direction*(.22f*(1-Mathf.Clamp01(reach))),Quaternion.LookRotation(direction,Vector3.up));
            hand.gameObject.SetActive(true);
        }
        public void HideHand() { if(hand!=null) hand.gameObject.SetActive(false); }

        /// <summary>The plate and the box's walls taken away (or put back), so the screws and wires inside show.</summary>
        public void SetCutaway(char outlet,bool on)
        {
            var u=Find(outlet); if(u==null) return;
            u.Cutaway=on;
            // A batten's end cover is taken off for the cutaway; nothing else on it hides the block.
            if(factory) { u.Plate.gameObject.SetActive(!on); return; }
            u.Plate.gameObject.SetActive(u.FittedShown && !on);
            foreach(Transform part in u.Box) if(part.name!="Box back") part.gameObject.SetActive(!on);
        }

        // ---------------------------------------------------------------- the current on it
        /// <summary>The fan's and the hand's wires, from node A to node B: in through the slots and plug, along the cord, up the stem.</summary>
        bool ApplianceRoute(CircuitEdge edge,List<Vector3> world)
        {
            var u=Find(fanOutlet); if(u==null || !ApplianceShown) return false;
            Vector3 Screw(BoardRole role) => ScrewPosition(WiringBoard.Screw(fanOutlet,role));
            Vector3 Pin(int r) => u.Slot[r].position+u.Anchor.up*.006f;
            var side=Vector3.Cross(Vector3.up,(cordRoute[cordRoute.Count-1]-cordRoute[0]).normalized).normalized;
            void Cord(float offset,bool reverse)
            {
                int n=cordRoute.Count;
                for(int i=0;i<n;i++) world.Add(cordRoute[reverse ? n-1-i:i]+side*offset);
            }
            var stemFoot=fan.TransformPoint(new Vector3(0,.03f,0)); var stemTop=fan.TransformPoint(new Vector3(0,FanHeadHeight-.02f,0));
            var motor=fanHead.TransformPoint(new Vector3(0,0,-.03f));
            switch(edge.Id) {
                case "cord-L": world.Add(Screw(BoardRole.Line)); world.Add(u.Slot[0].position); world.Add(Pin(0)); Cord(.003f,false); world.Add(fanSwitch.position); return true;
                case "fan-switch": world.Add(fanSwitch.position); world.Add(stemFoot); world.Add(stemTop); world.Add(motor); return true;
                case "cord-N": world.Add(motor); world.Add(stemTop+fan.right*.004f); world.Add(stemFoot+fan.right*.004f); Cord(-.003f,true); world.Add(Pin(1)); world.Add(u.Slot[1].position); world.Add(Screw(BoardRole.Neutral)); return true;
                case "cord-G": world.Add(FanCasePoint); world.Add(stemTop-fan.right*.004f); world.Add(stemFoot-fan.right*.004f); Cord(0,true); world.Add(Pin(2)); world.Add(u.Slot[2].position); world.Add(Screw(BoardRole.Ground)); return true;
                case "case-fault": world.Add(fanSwitch.position); world.Add(stemFoot+fan.forward*.004f); world.Add(stemTop+fan.forward*.004f); world.Add(FanCasePoint); return true;
                case "hand":
                    if(!HandShown) return false;
                    world.Add(handTarget); world.Add(hand.TransformPoint(new Vector3(0,0,-.08f))); world.Add(hand.TransformPoint(new Vector3(.02f,-.012f,-.17f)));
                    return true;
                case "feet": {
                    if(!HandShown) return false;
                    var wrist=hand.TransformPoint(new Vector3(.02f,-.012f,-.17f)); var elbow=hand.TransformPoint(new Vector3(.02f,-.015f,-.42f));
                    world.Add(wrist); world.Add(elbow); world.Add(new Vector3(elbow.x,floorY+.01f,elbow.z));
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- the fan and the hand, built once
        void BuildFan()
        {
            fanBody=Lit("Fan body",new Color(.16f,.18f,.21f),.45f);
            fanMetal=Lit("Fan metal case",new Color(.74f,.78f,.82f),.7f,.85f);
            fanBladeMat=Lit("Fan blades",new Color(.38f,.66f,.92f),.6f);
            fanSwitchMat=Lit("Fan switch",new Color(.92f,.42f,.12f),.5f);
            cordMat=Lit("Fan cord",new Color(.93f,.93f,.90f),.35f);
            skin=Lit("Hand skin",new Color(.66f,.47f,.34f),.35f);
            sleeve=Lit("Shirt sleeve",new Color(.20f,.38f,.66f),.25f);
            fan=new GameObject("Electric fan").transform; fan.SetParent(transform,false);
            Cylinder(fan,"Base",new Vector3(0,.012f,0),.075f,.024f,fanBody,Vector3.zero);
            Cylinder(fan,"Base rim",new Vector3(0,.0245f,0),.068f,.002f,fanMetal,Vector3.zero);
            fanSwitch=Group(fan,"Switch pivot",new Vector3(0,.026f,.048f));
            Box(fanSwitch,"Switch",new Vector3(0,.004f,0),new Vector3(.03f,.008f,.016f),fanSwitchMat);
            Cylinder(fan,"Stem",new Vector3(0,(.024f+FanHeadHeight)*.5f,0),.009f,FanHeadHeight-.024f,fanMetal,Vector3.zero);
            fanHead=Group(fan,"Head",new Vector3(0,FanHeadHeight,0));
            // The metal motor case: the part a live ground makes dangerous.
            Cylinder(fanHead,"Motor case",new Vector3(0,0,-.035f),.046f,.085f,fanMetal,new Vector3(90,0,0));
            Cylinder(fanHead,"Motor back cap",new Vector3(0,0,-.082f),.036f,.012f,fanMetal,new Vector3(90,0,0));
            fanBlades=Group(fanHead,"Blades",new Vector3(0,0,.035f));
            Cylinder(fanBlades,"Hub",Vector3.zero,.018f,.022f,fanBody,new Vector3(90,0,0));
            for(int i=0;i<3;i++) {
                var arm=Group(fanBlades,"Blade "+i,Vector3.zero); arm.localRotation=Quaternion.Euler(0,0,i*120);
                var blade=GameObject.CreatePrimitive(PrimitiveType.Sphere); blade.name="Blade"; Kill(blade.GetComponent<Collider>());
                blade.transform.SetParent(arm,false); blade.transform.localPosition=new Vector3(0,.058f,0);
                blade.transform.localRotation=Quaternion.Euler(0,24,0); blade.transform.localScale=new Vector3(.058f,.098f,.006f);
                blade.GetComponent<Renderer>().sharedMaterial=fanBladeMat;
            }
            // The guard: two rings, spokes front and round the rim, a badge in the middle.
            var guard=MeshObject(fanHead,"Guard",fanMetal); var routes=new List<List<Vector3>>();
            routes.Add(Ring(GuardRadius,.075f)); routes.Add(Ring(GuardRadius,-.005f)); routes.Add(Ring(GuardRadius*.55f,.08f));
            for(int i=0;i<12;i++) {
                float a=i*Mathf.PI*2/12; var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                routes.Add(new List<Vector3>{dir*.022f+Vector3.forward*.082f,dir*GuardRadius*.55f+Vector3.forward*.08f,dir*GuardRadius+Vector3.forward*.075f});
                routes.Add(new List<Vector3>{dir*GuardRadius+Vector3.forward*.075f,dir*(GuardRadius+.006f)+Vector3.forward*.035f,dir*GuardRadius-Vector3.forward*.005f});
            }
            Combine(guard.sharedMesh,routes,.0012f);
            Cylinder(fanHead,"Badge",new Vector3(0,0,.083f),.022f,.004f,fanBladeMat,new Vector3(90,0,0));
            fan.gameObject.SetActive(false);

            plug=new GameObject("Fan plug").transform; plug.SetParent(transform,false);
            // Plug frame: like the outlet's anchor, +Y out of the wall, +Z up.
            Box(plug,"Plug body",new Vector3(0,.006f,-.004f),new Vector3(.03f,.022f,.038f),cordMat);
            Box(plug,"Plug grip",new Vector3(0,.019f,-.004f),new Vector3(.026f,.006f,.03f),Lit("Plug grip",new Color(.82f,.82f,.78f),.3f));
            plug.gameObject.SetActive(false);
            cord=MeshObject(transform,"Fan cord",cordMat); cord.gameObject.SetActive(false);

            hand=new GameObject("Hand").transform; hand.SetParent(transform,false);
            // The fingertip at the origin, pointing down +Z; the arm runs back along -Z.
            Capsule(hand,"Index finger",new Vector3(0,0,-.036f),.0085f,.075f,skin,new Vector3(90,0,0));
            Capsule(hand,"Middle finger",new Vector3(.019f,-.012f,-.062f),.0088f,.05f,skin,new Vector3(140,0,0));
            Capsule(hand,"Ring finger",new Vector3(.036f,-.014f,-.066f),.0084f,.046f,skin,new Vector3(140,0,0));
            Capsule(hand,"Little finger",new Vector3(.051f,-.016f,-.072f),.0074f,.04f,skin,new Vector3(140,0,0));
            Capsule(hand,"Thumb",new Vector3(-.022f,-.012f,-.088f),.0095f,.05f,skin,new Vector3(70,-35,0));
            Box(hand,"Palm",new Vector3(.022f,-.014f,-.112f),new Vector3(.072f,.028f,.08f),skin);
            Capsule(hand,"Forearm",new Vector3(.022f,-.016f,-.29f),.03f,.28f,skin,new Vector3(90,0,0));
            Capsule(hand,"Sleeve",new Vector3(.022f,-.016f,-.43f),.04f,.16f,sleeve,new Vector3(90,0,0));
            hand.gameObject.SetActive(false);
        }
        static List<Vector3> Ring(float radius,float z)
        {
            var ring=new List<Vector3>();
            for(int i=0;i<=32;i++) { float a=i*Mathf.PI*2/32; ring.Add(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,z)); }
            return ring;
        }
        void Combine(Mesh mesh,List<List<Vector3>> routes,float radius)
        {
            var combine=new CombineInstance[routes.Count]; var temp=new Mesh[routes.Count];
            for(int i=0;i<routes.Count;i++) { temp[i]=new Mesh(); CableMesh.Build(temp[i],routes[i],radius,.004f,5); combine[i]=new CombineInstance {mesh=temp[i],transform=Matrix4x4.identity}; }
            mesh.Clear(); mesh.CombineMeshes(combine,true,true);
            foreach(var m in temp) Kill(m);
        }
        Transform Capsule(Transform parent,string name,Vector3 position,float radius,float length,Material material,Vector3 euler)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Capsule); go.name=name; Kill(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localEulerAngles=euler;
            go.transform.localScale=new Vector3(radius*2,length*.5f,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=material;
            return go.transform;
        }
    }
}
