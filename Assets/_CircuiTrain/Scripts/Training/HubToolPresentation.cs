using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Desktop teaching viewport for HUB-TOOLS-01. Deliberately non-electrical blockout geometry.
    /// Reads the session interface; never grades, completes practice or writes assessment events.
    /// </summary>
    public sealed class HubToolPresentation : MonoBehaviour
    {
        readonly List<Material> materials = new List<Material>();
        readonly Transform[] tools = new Transform[4];
        readonly TextMesh[] names = new TextMesh[4];
        readonly Vector3[] tray = new Vector3[4], slots = new Vector3[4];
        readonly ToolDemonstration demo = new ToolDemonstration();
        IHubTrainingSession session;
        GameObject stage;
        Camera view;
        TextMesh heading, caption;
        Transform focus;
        TrainingStage observed;
        int observedLesson = -1;
        bool visible;
        bool workshop;
        HubToolVisualSet visualSet;
        public int SuppliedVisualCount { get; private set; }
        public ToolDemonstration Demonstration => demo;
        public bool ShowingPurpose { get; private set; }
        public Transform DisplayRoot => stage == null ? null : stage.transform;
        public Camera ViewCamera => view;
        public void ConfigureWorkshop() { if(stage != null) throw new InvalidOperationException("Configure before initialization."); workshop = true; }
        public void ConfigureVisuals(HubToolVisualSet value)
        {
            if(stage != null) throw new InvalidOperationException("Configure before initialization.");
            visualSet = value;
        }

        public void Initialize(IHubTrainingSession source)
        {
            if (stage != null) throw new InvalidOperationException("Presentation already initialized.");
            session = source ?? throw new ArgumentNullException(nameof(source));
            Build();
            session.Changed += Refresh;
            Refresh();
            SetVisible(false);
        }
        public void SetVisible(bool value)
        {
            visible = value;
            if(stage != null) stage.SetActive(value && isActiveAndEnabled);
        }
        public void Replay() { demo.Restart(); Refresh(); }
        public void TogglePause() => demo.SetPaused(!demo.Paused);
        void OnEnable() { if(stage != null) stage.SetActive(visible); }
        void OnDisable() { if(stage != null) stage.SetActive(false); }
        void OnDestroy() => DisposePresentation();
        public void DisposePresentation()
        {
            if(session != null) session.Changed -= Refresh;
            session = null;
            if(stage != null) Release(stage);
            foreach(var material in materials) if(material != null) Release(material);
            materials.Clear();
        }
        static void Release(UnityEngine.Object value)
        {
            if(Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
        void Update()
        {
            if(!visible || stage == null || session == null) return;
            // Fixed viewpoint; narrow windows zoom out instead of clipping the tray.
            view.orthographicSize = workshop ? Mathf.Max(2.65f, 2.65f / Mathf.Max(.1f, view.aspect)) : Mathf.Max(1.5f, 1.52f / Mathf.Max(.1f, view.aspect));
            if(session.Stage != TrainingStage.Demonstration) return;
            demo.Advance(Time.unscaledDeltaTime);
            int i = Math.Clamp(session.Lesson, 0, 3);
            float t = Mathf.SmoothStep(0, 1, demo.Placement);
            tools[i].localPosition = Vector3.Lerp(tray[i], slots[i], t) + Vector3.up * (.2f * Mathf.Sin(t * Mathf.PI));
            focus.localPosition = tools[i].localPosition + new Vector3(0, -.32f, .045f);
            caption.text = demo.Caption + (demo.Paused ? "\nPaused" : "");
        }
        void Refresh()
        {
            if(stage == null) return;
            if(observed != session.Stage || observedLesson != session.Lesson) demo.Restart();
            observed = session.Stage; observedLesson = session.Lesson;
            ShowingPurpose = session.Stage == TrainingStage.Teaching || session.Stage == TrainingStage.Demonstration;
            bool demonstrating = session.Stage == TrainingStage.Demonstration;
            bool rehearsal = session.Stage == TrainingStage.WorkstationRehearsal;
            var placements = session.Stage == TrainingStage.Assessment || rehearsal ? session.Assignments() : new[] {-1,-1,-1,-1};
            for(int i=0;i<4;i++) {
                tools[i].gameObject.SetActive(!ShowingPurpose || i == session.Lesson);
                names[i].gameObject.SetActive(!ShowingPurpose || i == session.Lesson);
                tools[i].localPosition = tray[i];
                // Render what the learner placed, including incorrect assignments. Never auto-correct.
                for(int slot=0;slot<4;slot++) if(placements[slot] == i) tools[i].localPosition = slots[slot];
                if((session.Stage == TrainingStage.Assessment || rehearsal) && session.SelectedTool == i)
                    tools[i].localPosition = tray[i] + Vector3.up * .22f;
            }
            heading.text = ShowingPurpose ? "OHMAR'S TOOL LESSON\n" + HubToolsAssessment.ToolNames[Math.Clamp(session.Lesson,0,3)]
                : rehearsal ? "WORKSTATION REHEARSAL\nUnscored practice" : session.Stage == TrainingStage.Assessment ? "YOUR TOOL TRAY\nIndependent check" : "HUB WORKSHOP\nTool-selection trainer";
            caption.text = ShowingPurpose ? (demonstrating ? demo.Caption : "Read the purpose, then choose Show demonstration.")
                : session.Stage == TrainingStage.Assessment ? (session.Paused ? "Paused - your choices are retained." : "Choose, place or return using the controls.\nSlots show your choices, not the correct answers.")
                : rehearsal ? "Follow Ohmar's instruction, then act.\nYour progress is saved. Retries are free."
                : "Disconnected training props only.\nNo installation or live testing is demonstrated.";
            focus.gameObject.SetActive(ShowingPurpose || ((session.Stage == TrainingStage.Assessment || rehearsal) && session.SelectedTool >= 0));
            int focused = ShowingPurpose ? Math.Clamp(session.Lesson,0,3) : Math.Max(0,session.SelectedTool);
            focus.localPosition = tools[focused].localPosition + new Vector3(0,-.32f,.045f);
        }
        Material Mat(string name, Color color, bool lit = true)
        {
            var shader = Shader.Find(lit ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
            if(shader == null) throw new InvalidOperationException("URP shader missing for teaching preview.");
            var material = new Material(shader) { name = "Hub teaching - " + name, color = color };
            materials.Add(material); return material;
        }
        Transform Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, float angle = 0)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.SetParent(parent,false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(0,0,angle);
            var collider = go.GetComponent<Collider>(); collider.enabled = false; Release(collider);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }
        TextMesh Text(string name, string value, Vector3 position, float size)
        {
            var go = new GameObject(name, typeof(TextMesh)); go.transform.SetParent(stage.transform,false);
            go.transform.localPosition = position;
            var text = go.GetComponent<TextMesh>(); text.text = value; text.fontSize = 48; text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = new Color(.9f,.94f,1);
            return text;
        }
        void Build()
        {
            stage = new GameObject("HUB-TOOLS-01 desktop teaching viewport");
            // Isolate this non-interactive display from the room without altering project layers or scene assets.
            // Keep the display independent of whichever shell/room hosts it. Room geometry must
            // not occlude the instruction surface or Ohmar when opened from Main.
            stage.transform.position = new Vector3(1000,0,1000);
            var cameraObject = new GameObject("Fixed teaching camera",typeof(Camera)); cameraObject.transform.SetParent(stage.transform,false);
            view = cameraObject.GetComponent<Camera>(); view.orthographic = true; view.orthographicSize = 1.9f;
            view.rect = workshop ? new Rect(.45f,0,.55f,1) : new Rect(.60f,0,.40f,1); view.depth = 20; view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.035f,.055f,.09f); view.farClipPlane = 12;
            view.transform.localPosition = workshop ? new Vector3(-.65f,-.2f,-5) : new Vector3(0,0,-5); view.transform.localRotation = Quaternion.identity;
            var lightObject = new GameObject("Teaching fill",typeof(Light)); lightObject.transform.SetParent(stage.transform,false);
            var light = lightObject.GetComponent<Light>(); light.type = LightType.Point; light.range = 8; light.intensity = 4;
            light.transform.localPosition = new Vector3(-1,2,-3); light.shadows = LightShadows.None;
            var navy = Mat("tray",new Color(.12f,.18f,.24f));
            var wood = Mat("bench",new Color(.27f,.16f,.09f));
            var metal = Mat("steel",new Color(.55f,.62f,.66f));
            var amber = Mat("insulated grip",new Color(.95f,.57f,.07f));
            var dark = Mat("instrument",new Color(.055f,.075f,.10f));
            var pale = Mat("display",new Color(.38f,.62f,.61f));
            var highlight = Mat("focus",new Color(.98f,.69f,.1f),false);
            Box("Workbench surface",stage.transform,new Vector3(0,-.12f,.23f),new Vector3(2.95f,2.35f,.12f),wood);
            Box("Tool tray",stage.transform,new Vector3(0,-.64f,.1f),new Vector3(2.78f,.72f,.1f),navy);
            heading = Text("Heading","",new Vector3(0,1.4f,-.05f),.04f);
            caption = Text("Demonstration caption","",new Vector3(0,-1.51f,-.05f),.022f);
            Text("Blockout notice","INTERNAL BLOCKOUT - NOT A LIVE CIRCUIT",new Vector3(0,-1.77f,-.05f),.018f);
            for(int i=0;i<4;i++) {
                float x = -.99f + i*.66f; tray[i] = new Vector3(x,-.56f,-.1f); slots[i] = new Vector3(x,.57f,-.1f);
                Box("Job slot " + (i+1),stage.transform,new Vector3(x,.54f,.1f),new Vector3(.57f,.72f,.07f),navy);
                Text("Job " + (i+1),"JOB " + (i+1),new Vector3(x,1.02f,-.02f),.023f);
                names[i] = Text("Tray name " + i,new[] {"Screwdriver","Voltage tester","Pliers","Wire stripper"}[i],new Vector3(x,-1.13f,-.04f),.019f);
                tools[i] = new GameObject(HubToolsAssessment.ToolIds[i]).transform; tools[i].SetParent(stage.transform,false);
                tools[i].localPosition = tray[i];
                var visual = visualSet != null ? visualSet.Find(HubToolsAssessment.ToolIds[i]) : null;
                if(visual != null) {
                    var instance = Instantiate(visual.prefab,tools[i],false);
                    instance.name = "Supplied tool visual";
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.Euler(visual.displayEuler);
                    instance.transform.localScale = Vector3.one * visual.displayScale;
                    // Workstation hitboxes own selection; visual prefabs cannot intercept input.
                    foreach(var collider in instance.GetComponentsInChildren<Collider>(true)) {
                        collider.enabled = false; Release(collider);
                    }
                    SuppliedVisualCount++;
                    continue;
                }
                if(i==0) {
                    Box("Insulated handle",tools[i],new Vector3(0,-.14f,0),new Vector3(.11f,.27f,.10f),amber);
                    Box("Shank",tools[i],new Vector3(0,.09f,0),new Vector3(.027f,.23f,.025f),metal);
                    Box("Tip",tools[i],new Vector3(0,.22f,0),new Vector3(.055f,.045f,.014f),metal);
                } else if(i==1) {
                    Box("Instrument case",tools[i],Vector3.zero,new Vector3(.27f,.39f,.10f),amber);
                    Box("Display - no fabricated reading",tools[i],new Vector3(0,.105f,-.06f),new Vector3(.20f,.11f,.02f),pale);
                    Box("Selector",tools[i],new Vector3(0,-.07f,-.07f),new Vector3(.085f,.09f,.02f),dark,25);
                    Box("Red probe",tools[i],new Vector3(.21f,-.05f,0),new Vector3(.03f,.30f,.03f),amber);
                    Box("Second probe",tools[i],new Vector3(-.21f,-.05f,0),new Vector3(.03f,.30f,.03f),dark);
                } else {
                    for(int side=-1;side<=1;side+=2) {
                        Box("Grip",tools[i],new Vector3(side*.085f,-.12f,0),new Vector3(.07f,.27f,.065f),amber,side*18);
                        Box("Jaw",tools[i],new Vector3(side*.04f,.125f,0),new Vector3(i==2 ? .065f : .10f,.20f,.065f),metal,-side*8);
                    }
                    Box("Pivot",tools[i],Vector3.zero,new Vector3(.14f,.09f,.09f),dark);
                    if(i==3) for(int tooth=0;tooth<3;tooth++)
                        Box("Stripping notch",tools[i],new Vector3(0,.055f+tooth*.054f,-.043f),new Vector3(.045f,.025f,.015f),dark);
                }
            }
            focus = Box("Selection underline",stage.transform,Vector3.zero,new Vector3(.49f,.025f,.025f),highlight);
        }
    }
}
