using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.Training
{
    /// <summary>Short-circuit effects: spark burst, flash, smoke and a scorch mark at the contact.</summary>
    public sealed class WorkshopSparks : MonoBehaviour
    {
        ParticleSystem sparks, smoke, crackle;
        Light flash;
        Transform scorch, floor;
        Material sparkMaterial, smokeMaterial, scorchMaterial, crackleMaterial;
        readonly List<Object> owned=new List<Object>();
        float flashStart=-10, flashPeak;
        // Point lights fall off with distance squared; these peaks light the contact, not the room.
        const float FlashPeak=.012f, ShockPeak=.009f, FlashHeight=.06f;
        bool built;

        void Build()
        {
            if(built) return;
            built=true;
            var soft=Track(SoftDot());
            sparkMaterial=Additive("Spark streaks",new Color(1f,.82f,.45f),soft);
            crackleMaterial=Additive("Shock crackle",new Color(.65f,.82f,1f),soft);
            smokeMaterial=Alpha("Fault smoke",new Color(.18f,.18f,.18f,.55f),soft);
            sparks=MakeSparks("Short-circuit sparks",sparkMaterial,new Color(1f,.95f,.70f),new Color(1f,.42f,.08f),70,1.9f);
            crackle=MakeSparks("Shock crackle",crackleMaterial,new Color(.85f,.95f,1f),new Color(.35f,.55f,1f),40,1.1f);
            smoke=MakeSmoke();
            floor=new GameObject("Spark floor plane").transform; floor.SetParent(transform,false);
            foreach(var system in new[]{sparks,crackle}) { var collision=system.collision; collision.AddPlane(floor); }
            var light=new GameObject("Fault flash"); light.transform.SetParent(transform,false);
            flash=light.AddComponent<Light>(); flash.type=LightType.Point; flash.range=.35f; flash.color=new Color(1f,.86f,.62f);
            flash.shadows=LightShadows.None; flash.enabled=false;
            scorchMaterial=Alpha("Scorch mark",new Color(.04f,.03f,.02f,.72f),soft);
            var mark=GameObject.CreatePrimitive(PrimitiveType.Quad); mark.name="Scorch"; mark.transform.SetParent(transform,false);
            Kill(mark.GetComponent<Collider>()); mark.GetComponent<Renderer>().sharedMaterial=scorchMaterial;
            mark.transform.localRotation=Quaternion.Euler(90,0,0); scorch=mark.transform; mark.SetActive(false);
        }

        /// <summary>Bright sparks, a flash and a puff of smoke at a short-circuit contact.</summary>
        public void Burst(Vector3 position,float strength=1)
        {
            Build();
            sparks.transform.position=position; smoke.transform.position=position;
            var emit=new ParticleSystem.EmitParams();
            sparks.Emit(emit,Mathf.RoundToInt(70*strength));
            smoke.Emit(emit,Mathf.RoundToInt(10*strength));
            flash.transform.position=position+Vector3.up*FlashHeight; flashStart=Time.unscaledTime; flashPeak=FlashPeak*strength; flash.enabled=true;
        }

        /// <summary>Blue-white crackle for touching a live terminal with a tool.</summary>
        public void Shock(Vector3 position)
        {
            Build();
            crackle.transform.position=position; floor.position=position+Vector3.down*.0015f;
            crackle.Emit(new ParticleSystem.EmitParams(),40);
            flash.color=new Color(.7f,.82f,1f); flash.transform.position=position+Vector3.up*FlashHeight;
            flashStart=Time.unscaledTime; flashPeak=ShockPeak; flash.enabled=true;
        }

        /// <summary>Slows the particles for a slow-motion shot; 1 is normal speed.</summary>
        public void SetTimeScale(float scale)
        {
            Build();
            foreach(var system in new[]{sparks,smoke,crackle}) { var main=system.main; main.simulationSpeed=Mathf.Max(.01f,scale); }
        }
        public void Scorch(Vector3 position,float diameter)
        {
            Build();
            scorch.position=position; scorch.localScale=Vector3.one*diameter; scorch.gameObject.SetActive(true);
        }
        public void ClearScorch() { if(scorch!=null) scorch.gameObject.SetActive(false); }

        /// <summary>Freezes the effect at a moment, for still captures outside Play Mode.</summary>
        public void PreviewAt(Vector3 position,float seconds)
        {
            Build();
            sparks.transform.position=position; smoke.transform.position=position; floor.position=position+Vector3.down*.0015f;
            // Emit() particles do not survive an edit-mode Simulate, so stills replay a burst instead.
            foreach(var (system,count) in new[]{(sparks,70),(smoke,10)}) {
                var emission=system.emission; emission.enabled=true; emission.rateOverTime=0;
                emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
                system.Simulate(seconds,true,true);
                emission.enabled=false;
            }
            flash.transform.position=position+Vector3.up*FlashHeight; flash.enabled=true; flash.intensity=FlashPeak*Mathf.Clamp01(1-seconds/.18f);
        }

        void Update()
        {
            if(flash==null || !flash.enabled) return;
            float t=(Time.unscaledTime-flashStart)/.18f;
            if(t>=1) { flash.enabled=false; flash.color=new Color(1f,.86f,.62f); return; }
            flash.intensity=flashPeak*(1-t)*(1-t);
        }

        ParticleSystem MakeSparks(string name,Material material,Color hot,Color cool,int count,float speed)
        {
            var go=new GameObject(name); go.transform.SetParent(transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main; main.playOnAwake=false; main.loop=false; main.duration=.5f;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.55f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.35f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(.0025f,.0055f);
            main.gravityModifier=1.4f; main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=count*3;
            main.useUnscaledTime=true;
            var emission=ps.emission; emission.enabled=false;
            var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Hemisphere; shape.radius=.004f;
            shape.rotation=new Vector3(-90,0,0);
            var colour=ps.colorOverLifetime; colour.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(hot,0),new GradientColorKey(cool,.55f),new GradientColorKey(cool*.6f,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.9f,.6f),new GradientAlphaKey(0,1)});
            colour.color=gradient;
            var collision=ps.collision; collision.enabled=true; collision.type=ParticleSystemCollisionType.Planes;
            collision.bounce=.25f; collision.dampen=.45f; collision.lifetimeLoss=.25f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Stretch; renderer.velocityScale=.035f; renderer.lengthScale=1.4f;
            renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off;
            return ps;
        }

        ParticleSystem MakeSmoke()
        {
            var go=new GameObject("Fault smoke"); go.transform.SetParent(transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main; main.playOnAwake=false; main.loop=false; main.duration=1;
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,2.0f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.05f,.16f);
            main.startSize=new ParticleSystem.MinMaxCurve(.02f,.05f);
            main.gravityModifier=-.05f; main.simulationSpace=ParticleSystemSimulationSpace.World; main.useUnscaledTime=true;
            var emission=ps.emission; emission.enabled=false;
            var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Hemisphere; shape.radius=.006f; shape.rotation=new Vector3(-90,0,0);
            var size=ps.sizeOverLifetime; size.enabled=true; size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.6f,1,2.6f));
            var colour=ps.colorOverLifetime; colour.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(new Color(.25f,.24f,.23f),0),new GradientColorKey(new Color(.55f,.55f,.55f),1)},
                new[]{new GradientAlphaKey(.0f,0),new GradientAlphaKey(.5f,.12f),new GradientAlphaKey(0,1)});
            colour.color=gradient;
            var renderer=go.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=smokeMaterial; renderer.shadowCastingMode=ShadowCastingMode.Off;
            return ps;
        }

        Material Additive(string name,Color color,Texture texture)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) {name=name};
            m.SetFloat("_Surface",1); m.SetFloat("_Blend",2);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)BlendMode.One); m.SetFloat("_ZWrite",0);
            m.SetOverrideTag("RenderType","Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue=(int)RenderQueue.Transparent; m.SetColor("_BaseColor",color); m.SetTexture("_BaseMap",texture);
            return Track(m);
        }
        Material Alpha(string name,Color color,Texture texture)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) {name=name};
            m.SetFloat("_Surface",1); m.SetFloat("_Blend",0);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite",0);
            m.SetOverrideTag("RenderType","Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue=(int)RenderQueue.Transparent; m.SetColor("_BaseColor",color); m.SetTexture("_BaseMap",texture);
            return Track(m);
        }
        static Texture2D SoftDot()
        {
            const int n=64;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false) {name="Soft particle",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                float dx=(x+.5f)/n*2-1, dy=(y+.5f)/n*2-1;
                float a=Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy)); a*=a;
                pixels[y*n+x]=new Color(1,1,1,a);
            }
            texture.SetPixels32(pixels); texture.Apply(); return texture;
        }
        T Track<T>(T item) where T:Object { owned.Add(item); return item; }
        static void Kill(Object item) { if(item==null) return; if(Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
        void OnDestroy() { foreach(var item in owned) if(item!=null) Kill(item); }
    }
}
