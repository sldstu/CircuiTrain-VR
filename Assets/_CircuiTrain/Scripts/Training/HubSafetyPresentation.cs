using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Internal condition-case blockout. Displays evidence; never creates it.</summary>
    public sealed class HubSafetyPresentation : MonoBehaviour
    {
        readonly List<Material> materials=new List<Material>();
        readonly Transform[] originals=new Transform[4], replacements=new Transform[4];
        readonly TextMesh[] labels=new TextMesh[4], quarantineLabels=new TextMesh[4];
        IHubTrainingSession session;
        GameObject stage;
        Camera view;
        Transform highlight;
        TextMesh ppe;
        bool visible;
        int focused;
        public void Initialize(IHubTrainingSession source,GameObject tutorPrefab)
        {
            session=source;
            stage=new GameObject("HUB-TOOLS-02 condition inspection blockout");
            stage.transform.position=new Vector3(1200,0,1200);
            var cameraObject=new GameObject("Inspection camera",typeof(Camera));
            cameraObject.transform.SetParent(stage.transform,false);
            view=cameraObject.GetComponent<Camera>(); view.orthographic=true; view.orthographicSize=2.7f;
            view.rect=new Rect(.45f,0,.55f,1); view.depth=20; view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.035f,.055f,.09f); view.farClipPlane=12;
            view.transform.localPosition=new Vector3(-.5f,0,-6);
            var steel=Mat("steel",new Color(.6f,.67f,.71f));
            var handle=Mat("grip",new Color(.95f,.58f,.12f));
            var damage=Mat("visible damage",new Color(.5f,.16f,.07f));
            var navy=Mat("trays",new Color(.1f,.17f,.23f));
            var amber=Mat("selection",new Color(1,.74f,.18f));
            Box("Active kit",stage.transform,new Vector3(0,.45f,.4f),new Vector3(3.7f,1.15f,.12f),navy);
            Box("Quarantine tray",stage.transform,new Vector3(0,-1.05f,.4f),new Vector3(3.7f,1.15f,.12f),damage);
            Text("Heading","CONDITION INSPECTION",new Vector3(0,2.1f,0),.047f);
            Text("Active label","ACTIVE KIT / INSPECTED REPLACEMENTS",new Vector3(0,1.5f,0),.022f);
            Text("Quarantine label","QUARANTINE - OUT OF SERVICE",new Vector3(0,-.35f,0),.025f);
            Text("Notice","INTERNAL BLOCKOUT - DISCONNECTED HANDLING ONLY",new Vector3(0,-2.2f,0),.018f);
            ppe=Text("PPE","",new Vector3(0,-1.85f,0),.024f);
            for(int i=0;i<4;i++) {
                originals[i]=Model(i,false,steel,handle,damage);
                replacements[i]=Model(i,true,steel,handle,damage);
                labels[i]=Text("Case "+i,"",new Vector3(X(i),1.12f,-.2f),.020f);
                quarantineLabels[i]=Text("Quarantine case "+i,"",new Vector3(X(i),-.62f,-.2f),.018f);
            }
            highlight=Box("Viewed case",stage.transform,new Vector3(X(0),.02f,-.2f),new Vector3(.72f,.035f,.025f),amber);
            if(tutorPrefab!=null) {
                var tutor=Instantiate(tutorPrefab,stage.transform);
                tutor.name="Ohmar - inspection coach";
                tutor.transform.localPosition=new Vector3(-2.65f,-1.6f,.3f);
                tutor.transform.localRotation=Quaternion.Euler(0,180,0);
                tutor.AddComponent<HubWorkshopTutor>().Initialize(session,tutor.GetComponentInChildren<Animator>());
            }
            session.Changed+=Refresh; Refresh(); SetVisible(false);
        }
        static float X(int i)=>-1.35f+i*.9f;
        Transform Model(int item,bool replacement,Material steel,Material grip,Material damage)
        {
            var root=new GameObject(ToolSafetyAssessment.Cases[item]+(replacement ? " inspected replacement":" original")).transform;
            root.SetParent(stage.transform,false);
            if(item<2) {
                Box("Shaft",root,new Vector3(0,.2f,0),new Vector3(.065f,.36f,.065f),steel);
                Box("Handle",root,new Vector3(0,-.1f,0),new Vector3(.18f,.28f,.14f),grip);
                if(item==1 && !replacement) Box("Split handle exposes shank",root,new Vector3(0,-.08f,-.077f),new Vector3(.055f,.28f,.035f),steel);
            } else if(item==2) {
                Box("Probe",root,new Vector3(.12f,.14f,0),new Vector3(.075f,.42f,.08f),steel);
                Box("Lead",root,new Vector3(-.08f,-.13f,0),new Vector3(.08f,.42f,.08f),grip);
                Box("Lead bend",root,new Vector3(.02f,-.3f,0),new Vector3(.27f,.06f,.06f),grip);
                if(!replacement) Box("Split lead jacket",root,new Vector3(-.08f,-.05f,-.05f),new Vector3(.09f,.085f,.035f),damage);
            } else {
                for(int side=-1;side<=1;side+=2) {
                    var part=Box("Pliers half",root,new Vector3(.10f*side,-.07f,0),new Vector3(.1f,.38f,.1f),grip);
                    part.localRotation=Quaternion.Euler(0,0,-18*side);
                    Box("Jaw",root,new Vector3(.08f*side,.22f,0),new Vector3(.12f,.22f,.1f),replacement ? steel:damage);
                }
            }
            return root;
        }
        public void Focus(int item) { focused=Math.Clamp(item,0,3); Refresh(); }
        public void SetVisible(bool value) { visible=value; if(stage!=null) stage.SetActive(value && isActiveAndEnabled); }
        void OnEnable() { if(stage!=null) stage.SetActive(visible); }
        void OnDisable() { if(stage!=null) stage.SetActive(false); }
        void Update() { if(visible && view!=null) view.orthographicSize=Mathf.Max(2.7f,3.25f/Mathf.Max(.1f,view.aspect)); }
        void Refresh()
        {
            if(stage==null) return;
            var state=session.SafetyState;
            for(int i=0;i<4;i++) {
                originals[i].localPosition=new Vector3(X(i),state.quarantined[i] ? -1.08f:.4f,0);
                originals[i].localRotation=Quaternion.Euler(0,state.rotation[i]*90,0);
                replacements[i].gameObject.SetActive(state.replacements[i]!="");
                replacements[i].localPosition=new Vector3(X(i),state.quarantined[i] ? .4f:1.3f,.05f);
                labels[i].text=ToolSafetyAssessment.Cases[i]+"\n"+(state.quarantined[i] ? state.replacements[i]=="" ? "No replacement":state.replacements[i]=="inspected-replacement" ? "Replacement\nInspected":"Spare\nUnchecked":state.tagged[i] ? "Original\nTAGGED":state.inspected[i] ? "Original\nInspected":"Original\nUnchecked");
                quarantineLabels[i].text=state.quarantined[i] ? ((char)('A'+i))+" original\n"+(state.tagged[i] ? "TAGGED":"NOT TAGGED"):"";
            }
            highlight.localPosition=new Vector3(X(focused),state.quarantined[focused] ? -1.48f:0,-.2f);
            ppe.text="PPE: eyes "+(state.eyes ? "ON":"OFF")+" / work gloves "+(state.hands ? "ON":"OFF");
        }
        Material Mat(string name,Color color) { var material=new Material(Shader.Find("Universal Render Pipeline/Unlit")) {name="Condition blockout - "+name,color=color}; materials.Add(material); return material; }
        static void Release(UnityEngine.Object value) { if(Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
        Transform Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=position; go.transform.localScale=scale;
            go.GetComponent<Collider>().enabled=false; Release(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial=material; return go.transform;
        }
        TextMesh Text(string name,string value,Vector3 position,float size)
        {
            var go=new GameObject(name,typeof(TextMesh)); go.transform.SetParent(stage.transform,false); go.transform.localPosition=position;
            var text=go.GetComponent<TextMesh>(); text.text=value; text.fontSize=48; text.characterSize=size;
            text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.color=new Color(.9f,.94f,1); return text;
        }
        void OnDestroy()
        {
            if(session!=null) session.Changed-=Refresh;
            if(stage!=null) Release(stage);
            foreach(var material in materials) if(material!=null) Release(material);
        }
    }
}
