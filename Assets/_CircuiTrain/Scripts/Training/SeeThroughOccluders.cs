using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// In a close-up, whatever stands between the camera and the work (a chair, a desk, a machine, a
    /// person) is drawn part-transparent, so the outlet or screw behind it stays in sight. Only things
    /// in front of the work fade; the wall the work is on, the floor and the room's shell never do.
    /// </summary>
    public sealed class SeeThroughOccluders
    {
        /// <summary>How much of a faded object still shows: enough to see it is there, not enough to hide the work.</summary>
        public const float Alpha=.3f;
        /// <summary>How far in front of the work an object's middle must be to fade: less in a close look.</summary>
        const float FadeSeconds=.25f, GatherSeconds=1.5f, LargestObject=3.2f, InFront=.08f;
        sealed class Faded { public Renderer renderer; public Material[] original, ghost; public float alpha=1; public bool wanted; }
        readonly Dictionary<Renderer,Faded> faded=new Dictionary<Renderer,Faded>();
        readonly List<Renderer> candidates=new List<Renderer>(), finished=new List<Renderer>();
        readonly Vector3[] corners=new Vector3[8];
        static readonly Vector2[] Spread={Vector2.zero,new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(0,1.3f),new Vector2(0,-1.3f),new Vector2(1.3f,0),new Vector2(-1.3f,0)};
        Shader shader;
        float gatheredAt=-99;
        Vector3 gatheredFocus;

        /// <summary>Objects drawn see-through right now.</summary>
        public int FadedCount { get { int n=0; foreach(var f in faded.Values) if(f.wanted) n++; return n; } }
        public bool IsFaded(Renderer renderer) => renderer!=null && faded.TryGetValue(renderer,out var f) && f.wanted;
        /// <summary>What the last pass looked at, for checks: candidates, and how many were behind the work, too near or not in the way.</summary>
        public string Report { get; private set; } = "";

        /// <summary>
        /// Fades what stands between <paramref name="view"/> and <paramref name="focus"/>, never anything
        /// under <paramref name="keep"/> (the work itself, the tools). A null focus brings everything back.
        /// </summary>
        public void Update(Camera view,Vector3? focus,IList<Transform> keep)
        {
            foreach(var f in faded.Values) f.wanted=false;
            if(view==null || focus==null) Report="no focus";
            if(view!=null && focus!=null) {
                if(shader==null) shader=Resources.Load<Shader>("SeeThrough/SeeThrough");
                if(shader!=null) {
                    var target=focus.Value;
                    if(Time.unscaledTime-gatheredAt>GatherSeconds || (target-gatheredFocus).sqrMagnitude>.04f) Gather(view.transform.position,target,keep);
                    Mark(view,target);
                }
            }
            Step();
        }
        /// <summary>Everything back to its own materials at once.</summary>
        public void Clear()
        {
            foreach(var f in faded.Values) Restore(f);
            faded.Clear(); candidates.Clear(); gatheredAt=-99;
        }

        void Gather(Vector3 eye,Vector3 target,IList<Transform> keep)
        {
            gatheredAt=Time.unscaledTime; gatheredFocus=target; candidates.Clear();
            float reach=Vector3.Distance(eye,target)+.3f;
            foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
                if(!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer==5) continue;
                var b=r.bounds;
                if(b.size.x>LargestObject || b.size.y>LargestObject || b.size.z>LargestObject) continue;
                if(b.SqrDistance(eye)>reach*reach || b.SqrDistance(target)>reach*reach) continue;
                if(r.GetComponent<TextMesh>()!=null || Kept(r.transform,keep)) continue;
                candidates.Add(r);
            }
        }
        static bool Kept(Transform t,IList<Transform> keep)
        {
            if(keep==null) return false;
            foreach(var k in keep) if(k!=null && t.IsChildOf(k)) return true;
            return false;
        }

        void Mark(Camera view,Vector3 target)
        {
            var eye=view.transform.position; var forward=view.transform.forward;
            float depth=Vector3.Dot(target-eye,forward);
            if(depth<=.05f) return;
            // The work area: a small patch round the focus, wider the further away it is.
            float patch=Mathf.Clamp(depth*.14f,.03f,.22f);
            int behind=0, near=0, clear=0;
            var right=view.transform.right; var up=view.transform.up;
            foreach(var r in candidates) {
                if(r==null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b=r.bounds;
                // In front of the work, and wholly in front of the camera.
                if(Vector3.Dot(b.center-eye,forward)>depth-Mathf.Min(InFront,depth*.15f)) { behind++; continue; }
                if(NearestDepth(b,eye,forward)<view.nearClipPlane+.02f) { near++; continue; }
                if(Blocks(r,b,eye,target,right,up,patch)) Want(r); else clear++;
            }
            Report="work "+depth.ToString("0.00")+" m away, near clip "+view.nearClipPlane.ToString("0.00")+", "+candidates.Count+" nearby: "+behind+" behind it, "+near+" too near, "+clear+" not in the way";
        }
        float NearestDepth(Bounds b,Vector3 eye,Vector3 forward)
        {
            var min=b.min; var max=b.max; int i=0;
            for(int x=0;x<2;x++) for(int y=0;y<2;y++) for(int z=0;z<2;z++) corners[i++]=new Vector3(x==0 ? min.x:max.x,y==0 ? min.y:max.y,z==0 ? min.z:max.z);
            float nearest=float.MaxValue;
            foreach(var c in corners) nearest=Mathf.Min(nearest,Vector3.Dot(c-eye,forward));
            return nearest;
        }
        /// <summary>A ray from the camera to some part of the work passes through it first.</summary>
        static bool Blocks(Renderer r,Bounds b,Vector3 eye,Vector3 target,Vector3 right,Vector3 up,float patch)
        {
            var collider=r.GetComponent<Collider>();
            bool precise=collider!=null && collider.enabled && !collider.isTrigger;
            foreach(var s in Spread) {
                var end=target+(right*s.x+up*s.y)*patch;
                var ray=new Ray(eye,end-eye); float length=Vector3.Distance(eye,end)-.04f;
                if(length<=0 || !b.IntersectRay(ray,out float enter) || enter>length) continue;
                if(!precise || collider.Raycast(ray,out _,length)) return true;
            }
            return false;
        }

        void Want(Renderer r)
        {
            if(faded.TryGetValue(r,out var f)) { f.wanted=true; return; }
            var original=r.sharedMaterials;
            var ghost=new Material[original.Length];
            for(int i=0;i<original.Length;i++) ghost[i]=Ghost(original[i]);
            f=new Faded{renderer=r,original=original,ghost=ghost,wanted=true};
            r.sharedMaterials=ghost; SetAlpha(f,1);
            faded[r]=f;
        }
        Material Ghost(Material source)
        {
            var ghost=new Material(shader){name=(source!=null ? source.name:"none")+" (see-through)",hideFlags=HideFlags.DontSave};
            if(source==null) return ghost;
            string texture=source.HasProperty("_BaseMap") ? "_BaseMap":source.HasProperty("_MainTex") ? "_MainTex":null;
            if(texture!=null && source.GetTexture(texture)!=null) {
                ghost.SetTexture("_MainTex",source.GetTexture(texture));
                ghost.SetTextureScale("_MainTex",source.GetTextureScale(texture)); ghost.SetTextureOffset("_MainTex",source.GetTextureOffset(texture));
            }
            var colour=source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor"):source.HasProperty("_Color") ? source.GetColor("_Color"):Color.white;
            colour.a=1; ghost.SetColor("_Color",colour);
            return ghost;
        }
        void Step()
        {
            float rate=(1-Alpha)/FadeSeconds*Mathf.Min(Time.unscaledDeltaTime,.1f);
            finished.Clear();
            foreach(var pair in faded) {
                var f=pair.Value;
                if(f.renderer==null) { finished.Add(pair.Key); continue; }
                f.alpha=Mathf.MoveTowards(f.alpha,f.wanted ? Alpha:1,rate);
                if(!f.wanted && f.alpha>=1) { Restore(f); finished.Add(pair.Key); continue; }
                SetAlpha(f,f.alpha);
            }
            foreach(var r in finished) faded.Remove(r);
        }
        static void SetAlpha(Faded f,float alpha) { foreach(var m in f.ghost) if(m!=null) m.SetFloat("_Alpha",alpha); }
        static void Restore(Faded f)
        {
            // Something else may have given it new materials meanwhile; those stay.
            if(f.renderer!=null) {
                var now=f.renderer.sharedMaterials;
                if(now.Length==f.ghost.Length && (now.Length==0 || now[0]==f.ghost[0])) f.renderer.sharedMaterials=f.original;
            }
            foreach(var m in f.ghost) if(m!=null) Object.Destroy(m);
        }
    }
}
