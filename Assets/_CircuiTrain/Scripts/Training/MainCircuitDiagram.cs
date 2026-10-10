using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>The four taught symbols arranged as one battery, switch and lamp path.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MainCircuitDiagram : MaskableGraphic
    {
        public MainCircuitDiagram() { useLegacyMeshGeneration=false; }
        int selected=-1;
        bool acSupply;
        public int HighlightedSymbol => selected;
        /// <summary>Draws the trainer's AC supply (a circle with a wave) instead of a battery.</summary>
        public bool AcSupply { get=>acSupply; set { if(acSupply==value) return; acSupply=value; SetVerticesDirty(); } }
        public void Highlight(int symbol) { if(selected==symbol) return; selected=symbol; SetVerticesDirty(); }
        Color Ink(int part) => part==selected ? new Color(.25f,.77f,1):new Color(.88f,.83f,.66f);
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // Normalized diagram coordinates retain readable strokes on every canvas size.
            Stroke(mesh,new Vector2(.12f,.22f),new Vector2(.82f,.22f),3);
            Stroke(mesh,new Vector2(.12f,.22f),new Vector2(.12f,.46f),3);
            Stroke(mesh,new Vector2(.12f,.67f),new Vector2(.12f,.80f),3);
            Stroke(mesh,new Vector2(.12f,.80f),new Vector2(.35f,.80f),3);
            Stroke(mesh,new Vector2(.50f,.80f),new Vector2(.82f,.80f),3);
            Stroke(mesh,new Vector2(.82f,.80f),new Vector2(.82f,.66f),3);
            Stroke(mesh,new Vector2(.82f,.43f),new Vector2(.82f,.22f),3);
            if(acSupply) {
                // AC supply: a circle with one wave inside.
                Circle(mesh,new Vector2(.12f,.565f),.105f,0);
                for(int i=0;i<12;i++) {
                    float a=i/12f,b=(i+1)/12f;
                    Stroke(mesh,new Vector2(.085f+a*.07f,.565f+Mathf.Sin(a*Mathf.PI*2)*.045f),new Vector2(.085f+b*.07f,.565f+Mathf.Sin(b*Mathf.PI*2)*.045f),0,2);
                }
            } else {
                // Battery: long positive plate, short negative plate.
                Stroke(mesh,new Vector2(.055f,.61f),new Vector2(.185f,.61f),0,3);
                Stroke(mesh,new Vector2(.08f,.50f),new Vector2(.16f,.50f),0,3);
                Stroke(mesh,new Vector2(.20f,.66f),new Vector2(.20f,.75f),0,2);
                Stroke(mesh,new Vector2(.18f,.705f),new Vector2(.22f,.705f),0,2);
            }
            // Open switch contact.
            Stroke(mesh,new Vector2(.35f,.80f),new Vector2(.49f,.94f),1,3);
            Circle(mesh,new Vector2(.35f,.80f),.013f,1); Circle(mesh,new Vector2(.50f,.80f),.013f,1);
            // Lamp circle and cross.
            Circle(mesh,new Vector2(.82f,.545f),.105f,2);
            Stroke(mesh,new Vector2(.765f,.47f),new Vector2(.875f,.62f),2,2);
            Stroke(mesh,new Vector2(.765f,.62f),new Vector2(.875f,.47f),2,2);
        }
        Vector2 At(Vector2 p) => new Vector2(rectTransform.rect.xMin+p.x*rectTransform.rect.width,rectTransform.rect.yMin+p.y*rectTransform.rect.height);
        void Stroke(VertexHelper mesh,Vector2 from,Vector2 to,int part,float width=2)
        {
            var a=At(from); var b=At(to); var side=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            int start=mesh.currentVertCount; var c=Ink(part);
            mesh.AddVert(a-side,c,Vector2.zero); mesh.AddVert(a+side,c,Vector2.zero);
            mesh.AddVert(b+side,c,Vector2.zero); mesh.AddVert(b-side,c,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start,start+2,start+3);
        }
        void Circle(VertexHelper mesh,Vector2 centre,float radius,int part)
        {
            for(int i=0;i<32;i++) {
                float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;
                // Symbols stay circular despite the panel's landscape proportions.
                float aspect=rectTransform.rect.height/Mathf.Max(1,rectTransform.rect.width);
                Stroke(mesh,centre+new Vector2(Mathf.Cos(a)*radius*aspect,Mathf.Sin(a)*radius),centre+new Vector2(Mathf.Cos(b)*radius*aspect,Mathf.Sin(b)*radius),part);
            }
        }
    }
}
