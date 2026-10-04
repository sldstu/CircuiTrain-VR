using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        readonly List<Mesh> workpieceMeshes=new List<Mesh>();
        readonly Dictionary<Transform,PreparedWireGeometry> preparedWires=new Dictionary<Transform,PreparedWireGeometry>();
        Transform practiceTerminal;

        const float ExposedWireLength=.058f, WireHookRadius=.008f, WireHookLead=.016f;
        // A wire root is its jacket cut face, with the intact jacket extending along local +Z.
        // At full bend, the hook surrounds a screw at local (+radius, 0, -lead).
        static readonly Vector3 PreparedWireSeatOffset=new Vector3(-WireHookRadius,-.0058f,WireHookLead);

        sealed class PreparedWireGeometry
        {
            public const int Segments=40, Sides=6, Strands=7;
            public const int StrandVertices=(Segments+1)*Sides+2*(Sides+1);
            public readonly Mesh Mesh;
            public readonly Vector3[] Vertices=new Vector3[Strands*StrandVertices];
            public readonly Vector3[] Normals=new Vector3[Strands*StrandVertices];
            public readonly Vector2[] Section=new Vector2[Sides];
            public float Bend=-1;

            public PreparedWireGeometry(Mesh mesh)
            {
                Mesh=mesh;
                for(int i=0;i<Sides;i++) {
                    float angle=i*Mathf.PI*2/Sides;
                    Section[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                }
            }
        }

        Transform Group(Transform parent,string name,Vector3 position)
        {
            var root=new GameObject(name).transform; root.SetParent(parent,false); root.localPosition=position; return root;
        }
        Transform Part(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var part=Shape(name,type,position,scale,material); part.SetParent(parent,false); part.localPosition=position; return part;
        }
        Transform MeshPart(Transform parent,string name,Mesh mesh,Material material,Vector3 position)
        {
            var part=Group(parent,name,position);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material; return part;
        }
        Mesh Geometry(string name,List<Vector3> vertices,List<int> indices)
        {
            var mesh=new Mesh {name=name}; mesh.SetVertices(vertices); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); workpieceMeshes.Add(mesh); return mesh;
        }
        // Closed rotational profile. Used for the washer, hollow jacket and visible cut faces.
        Mesh Revolve(string name,params Vector2[] profile)
        {
            const int segments=40;
            var vertices=new List<Vector3>(); var indices=new List<int>();
            for(int ring=0;ring<profile.Length;ring++) for(int j=0;j<=segments;j++) {
                float a=j*2*Mathf.PI/segments;
                vertices.Add(new Vector3(Mathf.Cos(a)*profile[ring].x,profile[ring].y,Mathf.Sin(a)*profile[ring].x));
            }
            for(int ring=0;ring<profile.Length-1;ring++) for(int j=0;j<segments;j++) {
                int a=ring*(segments+1)+j,b=a+segments+1;
                indices.AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
            return Geometry(name,vertices,indices);
        }
        Mesh SlottedHead()
        {
            const int segments=24;
            const float halfSlot=.0012f;
            var profile=new[]{new Vector2(.0095f,-.0035f),new Vector2(.011f,-.0015f),new Vector2(.011f,.001f),new Vector2(.010f,.0035f)};
            var vertices=new List<Vector3>(); var indices=new List<int>();
            // Two bevelled circular segments, separated by a real recess across the head.
            foreach(int side in new[]{1,-1}) {
                int start=vertices.Count;
                foreach(var layer in profile) {
                    float angle=Mathf.Asin(halfSlot/layer.x);
                    for(int j=0;j<=segments;j++) {
                        float a=Mathf.Lerp(angle,Mathf.PI-angle,(float)j/segments);
                        vertices.Add(new Vector3(layer.x*Mathf.Cos(a),layer.y,side*layer.x*Mathf.Sin(a)));
                    }
                }
                for(int layer=0;layer<profile.Length-1;layer++) for(int j=0;j<=segments;j++) {
                    int a=start+layer*(segments+1)+j,b=start+layer*(segments+1)+(j+1)%(segments+1),c=a+segments+1,d=b+segments+1;
                    if(side==1) indices.AddRange(new[]{a,c,b,b,c,d}); else indices.AddRange(new[]{a,b,c,b,d,c});
                }
                int top=start+(profile.Length-1)*(segments+1),center=vertices.Count;
                vertices.Add(new Vector3(0,.0035f,side*.005f));
                for(int j=0;j<=segments;j++) {
                    int a=top+j,b=top+(j+1)%(segments+1);
                    if(side==1) indices.AddRange(new[]{center,b,a}); else indices.AddRange(new[]{center,a,b});
                }
            }
            return Geometry("Bevelled head with recessed straight slot",vertices,indices);
        }
        Mesh Thread()
        {
            const int steps=168,sides=5;
            var vertices=new List<Vector3>(); var indices=new List<int>();
            for(int i=0;i<=steps;i++) {
                float t=(float)i/steps,a=t*Mathf.PI*28;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var center=radial*.0048f+Vector3.up*Mathf.Lerp(-.028f,-.0045f,t);
                for(int j=0;j<sides;j++) {
                    float b=j*Mathf.PI*2/sides;
                    vertices.Add(center+(radial*Mathf.Cos(b)+Vector3.up*Mathf.Sin(b))*.00045f);
                }
            }
            for(int i=0;i<steps;i++) for(int j=0;j<sides;j++) {
                int a=i*sides+j,b=i*sides+(j+1)%sides;
                indices.AddRange(new[]{a,b,a+sides,b,b+sides,a+sides});
            }
            return Geometry("Continuous helical screw thread",vertices,indices);
        }
        Transform BuildFastener(Transform parent,string name,Vector3 position,out Transform recess)
        {
            var root=Group(parent,name,position);
            MeshPart(root,"Bevelled slotted screw head",SlottedHead(),metal,Vector3.zero);
            Part(root,"Steel screw shank",PrimitiveType.Cylinder,new Vector3(0,-.016f,0),new Vector3(.009f,.0125f,.009f),metal);
            MeshPart(root,"Helical screw thread",Thread(),metal,Vector3.zero);
            recess=Part(root,"Recess floor",PrimitiveType.Cube,new Vector3(0,-.0012f,0),new Vector3(.020f,.001f,.0024f),dark);
            return root;
        }
        Transform BuildTerminal(Transform parent,string name,Vector3 position)
        {
            var root=Group(parent,name,position);
            Part(root,"Terminal insulating foot",PrimitiveType.Cube,new Vector3(0,-.029f,.010f),new Vector3(.047f,.021f,.064f),teal);
            Part(root,"Conductive terminal plate",PrimitiveType.Cube,new Vector3(0,-.0145f,0),new Vector3(.040f,.008f,.032f),metal);
            Part(root,"Rear conductive cable lug",PrimitiveType.Cube,new Vector3(0,-.0145f,-.021f),new Vector3(.010f,.006f,.012f),metal);
            MeshPart(root,"Terminal washer with central bore",Revolve("Bevelled annular terminal washer",
                new Vector2(.0055f,-.001f),new Vector2(.012f,-.001f),new Vector2(.013f,0),new Vector2(.012f,.0015f),new Vector2(.0055f,.0015f),new Vector2(.0055f,-.001f)),metal,Vector3.down*.0095f);
            // A small U-shaped amber guide shows the copper-end destination without a label card.
            Part(root,"Wire guide left",PrimitiveType.Cube,new Vector3(-.0145f,-.0115f,.028f),new Vector3(.0018f,.014f,.026f),amber);
            Part(root,"Wire guide right",PrimitiveType.Cube,new Vector3(-.0015f,-.0115f,.028f),new Vector3(.0018f,.014f,.026f),amber);
            return root;
        }
        Transform BuildPreparedWire(Transform parent,string name,Vector3 position,Material jacketMaterial,out Transform jacket)
        {
            var root=Group(parent,name,position);
            // One reusable mesh retains seven separate strands through the insertion animation.
            var mesh=new Mesh {name="Prepared copper strands: straight to screw hook"}; mesh.MarkDynamic();
            workpieceMeshes.Add(mesh);
            var geometry=new PreparedWireGeometry(mesh);
            mesh.vertices=geometry.Vertices;
            var indices=new List<int>(PreparedWireGeometry.Strands*(PreparedWireGeometry.Segments*PreparedWireGeometry.Sides*6+PreparedWireGeometry.Sides*6));
            for(int strand=0;strand<PreparedWireGeometry.Strands;strand++) {
                int start=strand*PreparedWireGeometry.StrandVertices;
                for(int ring=0;ring<PreparedWireGeometry.Segments;ring++) for(int side=0;side<PreparedWireGeometry.Sides;side++) {
                    int a=start+ring*PreparedWireGeometry.Sides+side,b=start+ring*PreparedWireGeometry.Sides+(side+1)%PreparedWireGeometry.Sides;
                    indices.Add(a); indices.Add(a+PreparedWireGeometry.Sides); indices.Add(b);
                    indices.Add(b); indices.Add(a+PreparedWireGeometry.Sides); indices.Add(b+PreparedWireGeometry.Sides);
                }
                for(int cap=0;cap<2;cap++) {
                    int rim=start+(PreparedWireGeometry.Segments+1)*PreparedWireGeometry.Sides+cap*(PreparedWireGeometry.Sides+1),center=rim+PreparedWireGeometry.Sides;
                    for(int side=0;side<PreparedWireGeometry.Sides;side++) {
                        int a=rim+side,b=rim+(side+1)%PreparedWireGeometry.Sides;
                        indices.Add(center); indices.Add(cap==0 ? a:b); indices.Add(cap==0 ? b:a);
                    }
                }
            }
            mesh.SetTriangles(indices,0);
            MeshPart(root,"Exposed copper strands",mesh,copper,Vector3.zero);
            preparedWires.Add(root,geometry); SetPreparedWireBend(root,0);
            jacket=MeshPart(root,"Remaining wire insulation",Revolve("Wire jacket and annular cut face",
                new Vector2(.002f,0),new Vector2(.0045f,0),new Vector2(.0045f,.20f),new Vector2(.002f,.20f),new Vector2(.002f,0)),jacketMaterial,Vector3.zero);
            jacket.localRotation=Quaternion.Euler(90,0,0);
            return root;
        }

        void SetPreparedWireBend(Transform wire,float amount)
        {
            if(wire==null || !preparedWires.TryGetValue(wire,out var geometry)) return;
            amount=Mathf.Clamp01(amount);
            if(Mathf.Approximately(geometry.Bend,amount)) return;
            geometry.Bend=amount;
            float bentLength=(ExposedWireLength-WireHookLead)*amount;
            for(int ring=0;ring<=PreparedWireGeometry.Segments;ring++) {
                float distance=ExposedWireLength*ring/PreparedWireGeometry.Segments,angle=0;
                var center=new Vector3(0,0,-distance);
                if(distance>WireHookLead) {
                    float exposedDistance=distance-WireHookLead;
                    float arcDistance=Mathf.Min(exposedDistance,bentLength);
                    angle=arcDistance/WireHookRadius;
                    var arcTangent=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                    center=new Vector3(WireHookRadius*(1-Mathf.Cos(angle)),0,-WireHookLead-WireHookRadius*Mathf.Sin(angle))
                        +arcTangent*(exposedDistance-arcDistance);
                }
                var across=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var tangent=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                for(int strand=0;strand<PreparedWireGeometry.Strands;strand++) {
                    float strandAngle=(strand-1)*Mathf.PI/3,strandRadius=strand==0 ? 0:.0012f;
                    var strandCenter=center+across*(Mathf.Cos(strandAngle)*strandRadius)+Vector3.up*(Mathf.Sin(strandAngle)*strandRadius);
                    int start=strand*PreparedWireGeometry.StrandVertices;
                    for(int side=0;side<PreparedWireGeometry.Sides;side++) {
                        var normal=across*geometry.Section[side].x+Vector3.up*geometry.Section[side].y;
                        int index=start+ring*PreparedWireGeometry.Sides+side;
                        geometry.Vertices[index]=strandCenter+normal*.00065f; geometry.Normals[index]=normal;
                        if(ring==0 || ring==PreparedWireGeometry.Segments) {
                            int cap=ring==0 ? 0:1,rim=start+(PreparedWireGeometry.Segments+1)*PreparedWireGeometry.Sides+cap*(PreparedWireGeometry.Sides+1);
                            geometry.Vertices[rim+side]=geometry.Vertices[index]; geometry.Normals[rim+side]=cap==0 ? -tangent:tangent;
                            geometry.Vertices[rim+PreparedWireGeometry.Sides]=strandCenter; geometry.Normals[rim+PreparedWireGeometry.Sides]=cap==0 ? -tangent:tangent;
                        }
                    }
                }
            }
            geometry.Mesh.SetVertices(geometry.Vertices); geometry.Mesh.SetNormals(geometry.Normals); geometry.Mesh.RecalculateBounds();
        }
        Transform BuildSleeve(Transform parent,string name,Vector3 position,Material material,bool marked)
        {
            var sleeveRoot=MeshPart(parent,name,Revolve("Hollow removable insulation sleeve",
                new Vector2(.002f,-ExposedWireLength),new Vector2(.0045f,-ExposedWireLength),new Vector2(.0045f,0),new Vector2(.002f,0),new Vector2(.002f,-ExposedWireLength)),material,position);
            sleeveRoot.localRotation=Quaternion.Euler(90,0,0);
            if(marked) MeshPart(sleeveRoot,"Cut position band",Revolve("Visible insulation cut band",
                new Vector2(.0046f,-.007f),new Vector2(.0050f,-.007f),new Vector2(.0050f,-.002f),new Vector2(.0046f,-.002f),new Vector2(.0046f,-.007f)),amber,Vector3.zero);
            return sleeveRoot;
        }
    }
}
