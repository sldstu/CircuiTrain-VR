using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        RectTransform toolRail, toolRailSafeArea;
        readonly RectTransform[] railSlots=new RectTransform[4];
        readonly Image[] railEdges=new Image[4], railFaces=new Image[4];
        readonly Text[] railLabels=new Text[4], railNumbers=new Text[4];
        readonly RawImage[] railIcons=new RawImage[4];
        Vector2 railScreen;
        Rect railSafe;
        int railSelected=-2, railHighlighted=-2;
        bool railWasVisible;
        static readonly string[] RailNames={"Screwdriver","Meter","Pliers","Stripper"};
        static readonly string[] RailIcons={"Screwdriver","Meter","Pliers","Stripper"};
        static readonly Color RailWood=new Color(.19f,.115f,.065f,.97f), RailTeal=new Color(.035f,.12f,.13f,.97f), RailBrass=new Color(.91f,.66f,.25f);

        public bool ToolRailVisible => toolRail!=null && toolRail.gameObject.activeInHierarchy;
        public Vector2 ToolRailSlotPosition(int tool)
        {
            var slot=railSlots[Mathf.Clamp(tool,0,3)];
            return RectTransformUtility.WorldToScreenPoint(null,slot.TransformPoint(slot.rect.center));
        }
        public bool ToolWorldVisible(int tool) => tools[tool].gameObject.activeInHierarchy;
        public bool ToolRailHasImage(int tool) => railIcons[tool]!=null && railIcons[tool].texture!=null;
        public void ApplyToolVisibility(bool normalVisible)
        {
            bool operation=LampVisible || session.MissionId==HubToolsAssessment.MissionId &&
                (session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.Practice);
            int selected=State?.Selected==true && InLesson ? State.Tool:-1;
            for(int i=0;i<tools.Length;i++) tools[i].gameObject.SetActive(normalVisible && (!operation || i==selected));
        }

        void BuildToolRail()
        {
            var root=new GameObject("Workshop tool rack",typeof(Canvas),typeof(CanvasScaler));
            root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=590;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            toolRailSafeArea=new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();
            toolRailSafeArea.SetParent(root.transform,false);
            toolRail=RailPanel(toolRailSafeArea,"Tool rack",RailWood);
            toolRail.anchorMin=toolRail.anchorMax=new Vector2(1,.64f); toolRail.pivot=new Vector2(1,.5f);
            toolRail.anchoredPosition=new Vector2(-24,0); toolRail.sizeDelta=new Vector2(174,474);
            var spine=RailPanel(toolRail,"Brass spine",RailBrass); RailPlace(spine,7,10,3,454);
            var title=RailText(toolRail,"Title","TOOLS",20,TextAnchor.MiddleLeft); RailPlace(title.rectTransform,20,12,144,30);
            title.color=new Color(.96f,.82f,.59f);
            for(int i=0;i<4;i++) {
                railSlots[i]=RailPanel(toolRail,"Tool "+i,RailBrass); RailPlace(railSlots[i],17,53+i*98,145,87);
                var face=RailPanel(railSlots[i],"Recess",RailTeal); face.anchorMin=Vector2.zero; face.anchorMax=Vector2.one;
                face.offsetMin=new Vector2(2,2); face.offsetMax=new Vector2(-2,-2);
                railEdges[i]=railSlots[i].GetComponent<Image>(); railFaces[i]=face.GetComponent<Image>();
                var icon=new GameObject("Supplied tool image",typeof(RectTransform),typeof(RawImage)); icon.transform.SetParent(face,false);
                railIcons[i]=icon.GetComponent<RawImage>(); railIcons[i].raycastTarget=false;
                railIcons[i].texture=Resources.Load<Texture2D>("WorkshopToolIcons/"+RailIcons[i]);
                RailPlace(icon.GetComponent<RectTransform>(),33,3,82,55);
                railNumbers[i]=RailText(face,"Slot number",(i+1).ToString(),17,TextAnchor.MiddleCenter);
                RailPlace(railNumbers[i].rectTransform,5,7,24,24);
                railLabels[i]=RailText(face,"Tool name",RailNames[i],18,TextAnchor.MiddleCenter);
                RailPlace(railLabels[i].rectTransform,3,57,138,25);
            }
            var footer=RailText(toolRail,"Rack hint","SELECT · A / ENTER",15,TextAnchor.MiddleCenter);
            RailPlace(footer.rectTransform,16,449,147,19); footer.color=new Color(.87f,.75f,.57f);
            toolRail.gameObject.SetActive(false); LayoutToolRail();
        }
        static RectTransform RailPanel(Transform parent,string name,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false;
            return go.GetComponent<RectTransform>();
        }
        static Text RailText(Transform parent,string name,string value,int size,TextAnchor align)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text=value; text.fontSize=size; text.alignment=align; text.color=new Color(.92f,.90f,.80f); text.raycastTarget=false;
            return text;
        }
        static void RailPlace(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(width,height);
        }
        void LayoutToolRail()
        {
            if(railScreen==new Vector2(Screen.width,Screen.height) && railSafe==Screen.safeArea) return;
            railScreen=new Vector2(Screen.width,Screen.height); railSafe=Screen.safeArea;
            if(Screen.width<1 || Screen.height<1) return;
            toolRailSafeArea.anchorMin=new Vector2(railSafe.xMin/Screen.width,railSafe.yMin/Screen.height);
            toolRailSafeArea.anchorMax=new Vector2(railSafe.xMax/Screen.width,railSafe.yMax/Screen.height);
            toolRailSafeArea.offsetMin=toolRailSafeArea.offsetMax=Vector2.zero;
        }
        bool RailContains(Vector2 point) => ToolRailVisible && RectTransformUtility.RectangleContainsScreenPoint(toolRail,point,null);
        int RailToolAt(Vector2 point)
        {
            if(!ToolRailVisible) return -1;
            for(int i=0;i<4;i++) if(RectTransformUtility.RectangleContainsScreenPoint(railSlots[i],point,null)) return i;
            return -1;
        }
        void UpdateToolRailPresentation()
        {
            if(toolRail==null) return;
            LayoutToolRail();
            bool visible=LampActive || session.MissionId==HubToolsAssessment.MissionId &&
                (session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.Practice);
            visible&=!session.Paused && !session.SavePending;
            int selected=State?.Selected==true && InLesson ? State.Tool:-1;
            ApplyToolVisibility(session.MissionId!=ToolSafetyAssessment.MissionId || LampVisible);
            if(railWasVisible!=visible) { toolRail.gameObject.SetActive(visible); railWasVisible=visible; railHighlighted=-2; }
            int highlighted=selected>=0 ? selected:lampFocused;
            if(railSelected==selected && railHighlighted==highlighted) return;
            railSelected=selected; railHighlighted=highlighted;
            for(int i=0;i<4;i++) {
                bool current=i==highlighted;
                railEdges[i].color=current ? RailBrass:new Color(.31f,.26f,.17f);
                railFaces[i].color=i==selected ? new Color(.13f,.27f,.26f,.99f):RailTeal;
                railLabels[i].color=current ? new Color(1,.83f,.46f):new Color(.87f,.88f,.81f);
                railNumbers[i].color=current ? RailBrass:new Color(.5f,.6f,.58f);
            }
        }
    }
}
