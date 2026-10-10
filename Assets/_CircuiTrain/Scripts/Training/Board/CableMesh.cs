using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Solid round cable geometry along a polyline. Corners become fixed-radius arcs, so a
    /// cable keeps the same shape every frame instead of being re-curved by a line renderer.
    /// Rebuild only when the route actually changes.
    /// </summary>
    public static class CableMesh
    {
        static readonly List<Vector3> Path=new List<Vector3>();
        static readonly List<Vector3> Vertices=new List<Vector3>();
        static readonly List<Vector3> Normals=new List<Vector3>();
        static readonly List<Vector2> Uvs=new List<Vector2>();
        static readonly List<int> Indices=new List<int>();

        /// <summary>Writes a tube of <paramref name="radius"/> along <paramref name="route"/> into <paramref name="mesh"/> (local space).</summary>
        public static void Build(Mesh mesh,IList<Vector3> route,float radius,float bendRadius,int sides=10,bool capEnds=true)
        {
            Path.Clear(); Vertices.Clear(); Normals.Clear(); Uvs.Clear(); Indices.Clear();
            Fillet(route,bendRadius,Path);
            if(Path.Count<2) { mesh.Clear(); return; }
            // Parallel-transport frames avoid the twisting a per-point LookRotation produces.
            Vector3 tangent=(Path[1]-Path[0]).normalized;
            Vector3 normal=Vector3.Cross(tangent,Mathf.Abs(Vector3.Dot(tangent,Vector3.up))>.95f ? Vector3.right:Vector3.up).normalized;
            float length=0;
            for(int i=0;i<Path.Count;i++) {
                Vector3 next=i<Path.Count-1 ? (Path[i+1]-Path[i]).normalized:tangent;
                Vector3 previous=i>0 ? (Path[i]-Path[i-1]).normalized:next;
                Vector3 t=(previous+next).sqrMagnitude<1e-8f ? next:(previous+next).normalized;
                if(i>0) {
                    length+=Vector3.Distance(Path[i],Path[i-1]);
                    var rotation=Quaternion.FromToRotation(tangent,t);
                    normal=(rotation*normal).normalized;
                }
                tangent=t;
                Vector3 binormal=Vector3.Cross(t,normal);
                for(int s=0;s<=sides;s++) {
                    float a=s*Mathf.PI*2/sides;
                    var n=normal*Mathf.Cos(a)+binormal*Mathf.Sin(a);
                    Vertices.Add(Path[i]+n*radius); Normals.Add(n); Uvs.Add(new Vector2((float)s/sides,length/(radius*6.2832f)));
                }
            }
            int ring=sides+1;
            for(int i=0;i<Path.Count-1;i++) for(int s=0;s<sides;s++) {
                int a=i*ring+s,b=a+ring;
                // Clockwise from outside, so faces point away from the cable's axis.
                Indices.Add(a); Indices.Add(a+1); Indices.Add(b);
                Indices.Add(a+1); Indices.Add(b+1); Indices.Add(b);
            }
            if(capEnds) { Cap(0,-(Path[1]-Path[0]).normalized,sides,radius,false); Cap(Path.Count-1,(Path[Path.Count-1]-Path[Path.Count-2]).normalized,sides,radius,true); }
            mesh.Clear();
            mesh.SetVertices(Vertices); mesh.SetNormals(Normals); mesh.SetUVs(0,Uvs); mesh.SetTriangles(Indices,0);
            mesh.RecalculateBounds();
        }

        static void Cap(int pathIndex,Vector3 outward,int sides,float radius,bool end)
        {
            int ring=sides+1, start=pathIndex*ring, center=Vertices.Count;
            Vertices.Add(Path[pathIndex]); Normals.Add(outward); Uvs.Add(new Vector2(.5f,.5f));
            int rim=Vertices.Count;
            for(int s=0;s<=sides;s++) { Vertices.Add(Vertices[start+s]); Normals.Add(outward); Uvs.Add(Vector2.zero); }
            for(int s=0;s<sides;s++) {
                if(end) { Indices.Add(center); Indices.Add(rim+s); Indices.Add(rim+s+1); }
                else { Indices.Add(center); Indices.Add(rim+s+1); Indices.Add(rim+s); }
            }
        }

        /// <summary>Replaces each interior corner with a circular arc that stays inside the corner.</summary>
        public static void Fillet(IList<Vector3> route,float bendRadius,List<Vector3> output)
        {
            output.Clear();
            if(route==null || route.Count==0) return;
            output.Add(route[0]);
            for(int i=1;i<route.Count-1;i++) {
                Vector3 p=route[i], a=route[i-1]-p, b=route[i+1]-p;
                float la=a.magnitude, lb=b.magnitude;
                if(la<1e-5f || lb<1e-5f) continue;
                a/=la; b/=lb;
                float angle=Vector3.Angle(a,b)*Mathf.Deg2Rad;
                if(angle>Mathf.PI-.01f) { output.Add(p); continue; }
                // Distance from the corner to the tangent points of the arc.
                float half=angle*.5f;
                float cut=Mathf.Min(bendRadius/Mathf.Tan(half),la*.48f,lb*.48f);
                float radius=cut*Mathf.Tan(half);
                Vector3 start=p+a*cut, end=p+b*cut;
                Vector3 bisector=(a+b).normalized;
                Vector3 center=p+bisector*(radius/Mathf.Sin(half));
                int steps=Mathf.Clamp(Mathf.CeilToInt((Mathf.PI-angle)/(Mathf.PI/16)),2,16);
                Vector3 from=start-center, to=end-center;
                for(int s=0;s<=steps;s++) output.Add(center+Vector3.Slerp(from,to,(float)s/steps));
            }
            if(route.Count>1) output.Add(route[route.Count-1]);
        }
    }
}
