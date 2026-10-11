using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The loose wire "noodles" that float and twirl around Revvy: two coiled insulated wires
    /// circling his head like springs, three bare copper strands curling up from his crown, a
    /// wire whipping round from each hand with a bare copper end, and a copper coil spinning about
    /// his waist. Their tips spit sparks. Each strand is a real tube, rebuilt every frame from his
    /// bones, so it follows his hops and spins. Presentation only.
    /// </summary>
    public sealed class RevvyNoodles : MonoBehaviour
    {
        enum Shape { Halo, Antenna, Whip, Waist }
        sealed class Strand
        {
            public Shape shape;
            public int index;
            public float radius, phase, speed;
            public Mesh mesh;
            public MeshRenderer renderer;
            public Vector3[] points;
            public Vector3[] vertices;
            public Vector3[] normals;
            public bool sparks;
            public Strand tip;
        }
        const int Sides=7;
        readonly List<Strand> strands=new List<Strand>();
        readonly List<Object> owned=new List<Object>();
        Transform model, head, chest, hips, leftHand, rightHand, leftArm, rightArm, leftShoulder, rightShoulder;
        ParticleSystem tipSparks;
        float height=1.15f, nextSpark, scatter;
        int layer;
        bool visible=true;

        /// <summary>0 holds them to him; towards 1 they fly apart and fade, as he comes undone.</summary>
        public float Scatter { get=>scatter; set=>scatter=Mathf.Clamp01(value); }
        /// <summary>Shown or hidden with him.</summary>
        public bool Visible { get=>visible; set { visible=value; foreach(var s in strands) if(s.renderer!=null) s.renderer.enabled=value; } }
        /// <summary>Spark more often while true: the fight.</summary>
        public bool Lively { get; set; }
        public int StrandCount=>strands.Count;
        /// <summary>For checks: where the strands' free ends are now.</summary>
        public IEnumerable<Vector3> Tips { get { foreach(var s in strands) if(s.sparks && s.points!=null) yield return s.points[s.points.Length-1]; } }

        /// <summary>Creates the noodles beside the character, so hiding his body does not hide them by accident.</summary>
        public static RevvyNoodles Create(Transform parent,GameObject character,int renderLayer)
        {
            var go=new GameObject(character.name+" noodles") { layer=renderLayer };
            go.transform.SetParent(parent,false);
            var noodles=go.AddComponent<RevvyNoodles>();
            noodles.Initialize(character,renderLayer);
            return noodles;
        }

        public void Initialize(GameObject character,int renderLayer)
        {
            model=character.transform; layer=renderLayer;
            var bones=character.GetComponentsInChildren<Transform>(true);
            Transform Find(string name) { foreach(var b in bones) if(b.name==name) return b; return null; }
            head=Find("Head"); chest=Find("Chest"); hips=Find("Hips");
            leftHand=Find("LeftHand"); rightHand=Find("RightHand"); leftArm=Find("LeftLowerArm"); rightArm=Find("RightLowerArm");
            leftShoulder=Find("LeftUpperArm"); rightShoulder=Find("RightUpperArm");
            if(head!=null) height=Mathf.Max(.3f,(head.position.y-model.position.y)/.63f);
            var red=Plastic("Revvy red wire",new Color(.82f,.12f,.08f));
            var blue=Plastic("Revvy blue wire",new Color(.10f,.36f,.85f));
            var yellow=Plastic("Revvy yellow wire",new Color(.95f,.78f,.12f));
            var green=Plastic("Revvy green wire",new Color(.12f,.62f,.22f));
            var copper=Track(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name="Revvy copper" });
            copper.SetColor("_BaseColor",new Color(.86f,.47f,.28f)); copper.SetFloat("_Metallic",.9f); copper.SetFloat("_Smoothness",.62f);
            Add(Shape.Halo,0,red,.0075f,90,false);
            Add(Shape.Halo,1,blue,.0075f,90,false);
            for(int i=0;i<3;i++) Add(Shape.Antenna,i,copper,.0032f,26,true);
            var leftWhip=Add(Shape.Whip,0,yellow,.0055f,34,false); leftWhip.tip=Add(Shape.Whip,10,copper,.0026f,8,true);
            var rightWhip=Add(Shape.Whip,1,green,.0055f,34,false); rightWhip.tip=Add(Shape.Whip,11,copper,.0026f,8,true);
            Add(Shape.Waist,0,copper,.0045f,110,false);
            BuildSparks();
        }
        Material Plastic(string name,Color colour)
        {
            var m=Track(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name });
            m.SetColor("_BaseColor",colour); m.SetFloat("_Smoothness",.55f); m.SetFloat("_Metallic",0);
            return m;
        }
        Strand Add(Shape shape,int index,Material material,float radius,int count,bool sparks)
        {
            var go=new GameObject(shape+" strand "+index) { layer=layer };
            go.transform.SetParent(transform,false);
            var mesh=Track(new Mesh { name="Revvy "+shape+" "+index });
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>(); renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off;
            var s=new Strand { shape=shape,index=index,radius=radius*height/1.15f,mesh=mesh,renderer=renderer,points=new Vector3[count],
                vertices=new Vector3[count*Sides],normals=new Vector3[count*Sides],sparks=sparks,phase=index*2.1f,speed=1+.17f*index };
            var triangles=new int[(count-1)*Sides*6];
            for(int i=0,k=0;i<count-1;i++) for(int j=0;j<Sides;j++) {
                int a=i*Sides+j, b=i*Sides+(j+1)%Sides, c=a+Sides, d=b+Sides;
                triangles[k++]=a; triangles[k++]=c; triangles[k++]=b; triangles[k++]=b; triangles[k++]=c; triangles[k++]=d;
            }
            mesh.vertices=s.vertices; mesh.normals=s.normals; mesh.triangles=triangles;
            strands.Add(s); return s;
        }

        // ---------------------------------------------------------------- per frame
        void LateUpdate()
        {
            if(model==null || head==null || !visible) return;
            if(!model.gameObject.activeInHierarchy) { foreach(var s in strands) s.renderer.enabled=false; return; }
            float t=Time.unscaledTime, h=height;
            // His body frame from his bones: up from hips to head, right across his shoulders.
            var up=(head.position-hips.position).normalized;
            var across=rightShoulder!=null && leftShoulder!=null ? rightShoulder.position-leftShoulder.position:model.right;
            var right=Vector3.ProjectOnPlane(across,up).normalized; if(right.sqrMagnitude<.5f) right=model.right;
            var forward=Vector3.Cross(right,up);
            var crown=head.position+up*.30f*h;
            var headCentre=head.position+up*.17f*h;
            foreach(var s in strands) {
                s.renderer.enabled=scatter<.98f;
                switch(s.shape) {
                    case Shape.Halo: Halo(s,headCentre,up,right,forward,t,h); break;
                    case Shape.Antenna: Antenna(s,crown,up,right,forward,t,h); break;
                    case Shape.Whip: if(s.index<10) Whip(s,t,h); break;
                    case Shape.Waist: Waist(s,hips.position+up*.03f*h,up,right,forward,t,h); break;
                }
                if(s.tip!=null) TipOf(s,s.tip);
            }
            foreach(var s in strands) Tube(s);
            Spark(t);
        }
        /// <summary>A coiled wire floating round his head on a tilted ring, turning, part of a loop.</summary>
        void Halo(Strand s,Vector3 centre,Vector3 up,Vector3 right,Vector3 forward,float t,float h)
        {
            float dir=s.index==0 ? 1:-1, R=(.24f+.03f*Mathf.Sin(t*1.3f+s.phase))*h*(1+scatter*1.6f);
            var tilt=Quaternion.AngleAxis(dir*24+8*Mathf.Sin(t*.9f+s.phase),right)*Quaternion.AngleAxis(dir*14,forward);
            var a=tilt*right; var b=tilt*forward; var n=tilt*up;
            float start=dir*t*2.4f+s.phase, sweep=4.6f;
            var c=centre+up*(.03f*h*Mathf.Sin(t*2.1f+s.phase)+scatter*.4f*h*dir);
            int count=s.points.Length;
            for(int i=0;i<count;i++) {
                float u=(float)i/(count-1), angle=start+u*sweep;
                var radial=Mathf.Cos(angle)*a+Mathf.Sin(angle)*b;
                float coil=u*sweep*7+t*9*dir, coilR=.022f*h*(1-.4f*Mathf.Abs(u-.5f));
                s.points[i]=c+radial*R+(Mathf.Cos(coil)*radial+Mathf.Sin(coil)*n)*coilR;
            }
        }
        /// <summary>A bare copper strand curling up from his crown, waving.</summary>
        void Antenna(Strand s,Vector3 crown,Vector3 up,Vector3 right,Vector3 forward,float t,float h)
        {
            float lean=(s.index-1)*.55f;
            var root=crown+right*(s.index-1)*.05f*h;
            var along=(up+right*lean*.6f+forward*.15f).normalized;
            int count=s.points.Length; float length=(.20f+.04f*s.index)*h*(1+scatter);
            for(int i=0;i<count;i++) {
                float u=(float)i/(count-1);
                float wave=u*Mathf.PI*3+t*(5+s.index)+s.phase, curl=.05f*h*u;
                s.points[i]=root+along*u*length+(right*Mathf.Sin(wave)+forward*Mathf.Cos(wave*.8f))*curl+scatter*u*.3f*h*(right*lean+up);
            }
        }
        /// <summary>A wire off his hand, twirling like a lasso as he moves.</summary>
        void Whip(Strand s,float t,float h)
        {
            var hand=s.index==0 ? leftHand:rightHand; var arm=s.index==0 ? leftArm:rightArm;
            if(hand==null || arm==null) return;
            var along=(hand.position-arm.position).normalized;
            var side=Vector3.Cross(along,Vector3.up); if(side.sqrMagnitude<.01f) side=Vector3.Cross(along,Vector3.forward); side.Normalize();
            var other=Vector3.Cross(along,side);
            int count=s.points.Length; float length=.30f*h*(1+scatter*.8f), spin=t*(s.index==0 ? 7.5f:-8.2f);
            for(int i=0;i<count;i++) {
                float u=(float)i/(count-1);
                float angle=spin+u*Mathf.PI*2.6f, r=.07f*h*u*u;
                var droop=Vector3.down*.06f*h*u*u;
                s.points[i]=hand.position+along*u*length+(Mathf.Cos(angle)*side+Mathf.Sin(angle)*other)*r+droop+scatter*u*.25f*h*along;
            }
        }
        /// <summary>A copper coil floating round his waist, spinning slowly and bobbing.</summary>
        void Waist(Strand s,Vector3 centre,Vector3 up,Vector3 right,Vector3 forward,float t,float h)
        {
            float R=.25f*h*(1+scatter*2f);
            var c=centre+up*(.025f*h*Mathf.Sin(t*2.6f)-scatter*.15f*h);
            var tilt=Quaternion.AngleAxis(9*Mathf.Sin(t*1.1f),right);
            var a=tilt*right; var b=tilt*forward; var n=tilt*up;
            int count=s.points.Length; float start=-t*1.2f, sweep=5.4f;
            for(int i=0;i<count;i++) {
                float u=(float)i/(count-1), angle=start+u*sweep;
                var radial=Mathf.Cos(angle)*a+Mathf.Sin(angle)*b;
                float coil=u*sweep*9;
                s.points[i]=c+radial*R+(Mathf.Cos(coil)*radial+Mathf.Sin(coil)*n)*.016f*h;
            }
        }
        /// <summary>The bare copper end of an insulated whip: it carries straight on from the last point.</summary>
        static void TipOf(Strand wire,Strand tip)
        {
            int n=wire.points.Length; var end=wire.points[n-1]; var dir=(end-wire.points[n-2]).normalized;
            for(int i=0;i<tip.points.Length;i++) tip.points[i]=end+dir*(.028f*i/(tip.points.Length-1))+Vector3.up*.002f*Mathf.Sin(i*1.7f);
        }

        // ---------------------------------------------------------------- tube
        void Tube(Strand s)
        {
            int count=s.points.Length;
            var tangent=(s.points[1]-s.points[0]).normalized;
            var normal=Vector3.Cross(tangent,Mathf.Abs(tangent.y)<.9f ? Vector3.up:Vector3.right).normalized;
            for(int i=0;i<count;i++) {
                var next=i<count-1 ? s.points[i+1]-s.points[i]:s.points[i]-s.points[i-1];
                if(next.sqrMagnitude<1e-10f) next=tangent;
                var t=next.normalized;
                // Parallel transport keeps the tube from twisting as it bends.
                normal=Vector3.ProjectOnPlane(normal,t).normalized; if(normal.sqrMagnitude<.5f) normal=Vector3.Cross(t,Vector3.up).normalized;
                var binormal=Vector3.Cross(t,normal);
                float u=(float)i/(count-1);
                float r=s.radius*Mathf.Lerp(1,.55f,Mathf.Clamp01((u-.85f)/.15f))*(1-scatter*.6f);
                var local=transform.InverseTransformPoint(s.points[i]);
                for(int j=0;j<Sides;j++) {
                    float a=j*Mathf.PI*2/Sides;
                    var dir=Mathf.Cos(a)*normal+Mathf.Sin(a)*binormal;
                    s.vertices[i*Sides+j]=local+transform.InverseTransformDirection(dir)*r;
                    s.normals[i*Sides+j]=transform.InverseTransformDirection(dir);
                }
                tangent=t;
            }
            s.mesh.vertices=s.vertices; s.mesh.normals=s.normals; s.mesh.RecalculateBounds();
        }

        // ---------------------------------------------------------------- sparks
        void Spark(float t)
        {
            if(tipSparks==null || t<nextSpark) return;
            nextSpark=t+(Lively ? Random.Range(.08f,.3f):Random.Range(.35f,.9f));
            var tips=new List<Vector3>(Tips);
            if(tips.Count==0) return;
            var at=tips[Random.Range(0,tips.Count)];
            tipSparks.transform.position=at;
            tipSparks.Emit(Random.Range(4,10));
        }
        void BuildSparks()
        {
            var go=new GameObject("Revvy tip sparks") { layer=layer };
            go.transform.SetParent(transform,false);
            tipSparks=go.AddComponent<ParticleSystem>();
            tipSparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=tipSparks.main;
            main.playOnAwake=false; main.loop=false; main.duration=.3f; main.useUnscaledTime=true;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.12f,.35f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.25f*height,.9f*height);
            main.startSize=new ParticleSystem.MinMaxCurve(.004f*height,.009f*height);
            main.gravityModifier=.9f; main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=200;
            var emission=tipSparks.emission; emission.enabled=false;
            var shape=tipSparks.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Sphere; shape.radius=.004f;
            var colour=tipSparks.colorOverLifetime; colour.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.55f,.9f,1f),.4f),new GradientColorKey(new Color(1f,.7f,.3f),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.6f),new GradientAlphaKey(0,1)});
            colour.color=gradient;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Stretch; renderer.velocityScale=.05f; renderer.lengthScale=1.4f;
            var material=Track(new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name="Revvy tip spark" });
            material.SetFloat("_Surface",1); material.SetFloat("_Blend",2);
            material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend",(float)BlendMode.One); material.SetFloat("_ZWrite",0);
            material.SetOverrideTag("RenderType","Transparent"); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue=(int)RenderQueue.Transparent;
            material.SetColor("_BaseColor",Color.white);
            renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        T Track<T>(T item) where T:Object { owned.Add(item); return item; }
        void OnDestroy() { foreach(var item in owned) if(item!=null) Destroy(item); }
    }
}
