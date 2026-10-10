using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircuiTrain.Training
{
    /// <summary>Visual guidance only. Real part meshes and directional ribbons never grant evidence.</summary>
    public sealed class WorkshopOperationGuidance : MonoBehaviour
    {
        sealed class Shell { public MeshFilter Source; public MeshRenderer Renderer; }
        readonly Dictionary<Transform,List<Shell>> cached=new Dictionary<Transform,List<Shell>>();
        readonly List<Shell> active=new List<Shell>();
        Material shellMaterial, arrowMaterial;
        Mesh arrowMesh;
        MeshRenderer arrowRenderer;
        readonly List<Vector3> vertices=new List<Vector3>(160);
        readonly List<Vector2> uv=new List<Vector2>(160);
        readonly List<int> indices=new List<int>(400);
        readonly Vector3[] route=new Vector3[33];
        Transform target;
        Vector3 targetOffset;
        public string TargetPart => target!=null ? target.name:"";
        public string Movement { get; private set; }="";
        public float Pulse { get; private set; }
        public bool Visible => active.Count>0 && active[0].Renderer.enabled;
        public Renderer ArrowRenderer => arrowRenderer;
        public IEnumerable<Renderer> VisibleRenderers {
            get { foreach(var shell in active) if(shell.Renderer.enabled) yield return shell.Renderer;
                if(arrowRenderer!=null && arrowRenderer.enabled) yield return arrowRenderer; }
        }

        void Awake()
        {
            var shader=Resources.Load<Shader>("WorkshopPresentation/PartGlow");
            shellMaterial=new Material(shader) { name="Blue translucent part guidance" };
            arrowMaterial=new Material(shader) { name="Blue translucent movement arrow" };
            arrowMaterial.SetFloat("_Rim",0); arrowMaterial.SetFloat("_Inflate",0);
            arrowMaterial.SetColor("_Tint",new Color(.13f,.67f,1,.72f));
            var obj=new GameObject("Blue movement arrow"); obj.transform.SetParent(transform,false);
            arrowMesh=new Mesh {name="Soft movement ribbon"}; arrowMesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=arrowMesh;
            arrowRenderer=obj.AddComponent<MeshRenderer>(); arrowRenderer.sharedMaterial=arrowMaterial;
            NoShadows(arrowRenderer); arrowRenderer.enabled=false;
        }
        static void NoShadows(Renderer r) { r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false; }
        public void Highlight(Transform part,Vector3 offset)
        {
            if(target!=part) {
                foreach(var shell in active) shell.Renderer.enabled=false;
                active.Clear(); target=part;
                if(part!=null) {
                    if(!cached.TryGetValue(part,out var shells)) {
                        shells=new List<Shell>();
                        foreach(var source in part.GetComponentsInChildren<MeshFilter>(true)) {
                            if(source.sharedMesh==null || source.GetComponent<Renderer>()==null) continue;
                            var obj=new GameObject("Blue part highlight: "+source.name); obj.transform.SetParent(transform,false);
                            obj.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                            var renderer=obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial=shellMaterial; NoShadows(renderer);
                            shells.Add(new Shell {Source=source,Renderer=renderer});
                        }
                        cached.Add(part,shells);
                    }
                    active.AddRange(shells);
                }
            }
            targetOffset=offset;
            Pulse=.68f+.32f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*Mathf.PI*1.6f));
            shellMaterial.SetFloat("_Pulse",Pulse); arrowMaterial.SetFloat("_Pulse",Pulse);
            foreach(var shell in active) {
                var source=shell.Source.transform;
                shell.Renderer.transform.SetPositionAndRotation(source.position+targetOffset,source.rotation);
                shell.Renderer.transform.localScale=source.lossyScale;
                shell.Renderer.enabled=source.gameObject.activeInHierarchy;
            }
        }
        public void Hide() { Highlight(null,Vector3.zero); arrowRenderer.enabled=false; Movement=""; }
        /// <summary>Recolours the part shells, e.g. a warm pointer highlight beside Ohmar's blue guidance.</summary>
        public void SetTint(Color tint) { if(shellMaterial!=null) shellMaterial.SetColor("_Tint",tint); }
        public void NoMovement() { arrowRenderer.enabled=false; Movement=""; }
        public void PullArrow(Vector3 from,Vector3 to)
        {
            Movement="Pull";
            route[0]=from; route[1]=to;
            Ribbon(2,.0055f);
        }
        public void ClockwiseArrow(Vector3 center)
        {
            Movement="Clockwise";
            for(int i=0;i<route.Length;i++) {
                float angle=(160-i*280f/(route.Length-1)-Time.unscaledTime*24)*Mathf.Deg2Rad;
                route[i]=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.034f;
            }
            Ribbon(route.Length,.0038f);
        }
        void Ribbon(int count,float width)
        {
            vertices.Clear(); uv.Clear(); indices.Clear();
            for(int i=0;i<count;i++) {
                Vector3 direction=i==count-1 ? route[i]-route[i-1]:route[i+1]-route[i];
                var side=Vector3.Cross(Vector3.up,direction.normalized)*width;
                vertices.Add(route[i]-side); vertices.Add(route[i]+side);
                uv.Add(new Vector2((float)i/count,0)); uv.Add(new Vector2((float)i/count,1));
                if(i>0) { int a=(i-1)*2; Triangle(a,a+2,a+1); Triangle(a+1,a+2,a+3); }
            }
            var tangent=(route[count-1]-route[count-2]).normalized;
            var across=Vector3.Cross(Vector3.up,tangent);
            int head=vertices.Count;
            vertices.Add(route[count-1]+tangent*width*3.7f); vertices.Add(route[count-1]-tangent*width+across*width*3);
            vertices.Add(route[count-1]-tangent*width-across*width*3);
            uv.Add(new Vector2(1,.5f)); uv.Add(new Vector2(.85f,0)); uv.Add(new Vector2(.85f,1));
            Triangle(head,head+1,head+2);
            arrowMesh.Clear(); arrowMesh.SetVertices(vertices); arrowMesh.SetUVs(0,uv); arrowMesh.SetTriangles(indices,0);
            arrowMesh.RecalculateNormals(); arrowMesh.RecalculateBounds(); arrowRenderer.enabled=true;
        }
        void Triangle(int a,int b,int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
        void OnDisable() { if(shellMaterial!=null) Hide(); }
        void OnDestroy() { Destroy(shellMaterial); Destroy(arrowMaterial); Destroy(arrowMesh); }
    }
}
