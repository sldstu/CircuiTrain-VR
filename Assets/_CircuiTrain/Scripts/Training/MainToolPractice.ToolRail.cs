using CircuiTrain.UI.Style;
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
        Text railFooter;
        Vector2 railScreen;
        Rect railSafe;
        int railSelected=-2, railHighlighted=-2;
        bool railWasVisible;
        static readonly string[] RailNames={"Screwdriver","Meter","Pliers","Stripper"};
        static readonly string[] RailIcons={"Screwdriver","Meter","Pliers","Stripper"};
        // The menus' palette: navy panel, amber accents, inset slots.
        static readonly Color RailWood=GameUi.WithAlpha(GameUi.PanelColor,.95f), RailTeal=GameUi.WithAlpha(GameUi.Inset,.96f), RailBrass=GameUi.Accent;
        static readonly Color RailEdge=GameUi.Border;

        public bool ToolRailVisible => toolRail!=null && toolRail.gameObject.activeInHierarchy;
        /// <summary>Location 1's wiring board owns the bench tools and drives this rack while it is active.</summary>
        public bool BoardOwnsTools { get; set; }
        public bool BoardRailVisible { get; set; }
        public int BoardRailSelected { get; set; } = -1;
        public int BoardRailHovered { get; set; } = -1;
        public int BoardRailHint { get; set; } = -1;
        public int RailToolAtScreen(Vector2 point) => RailToolAt(point);
        public Vector2 ToolRailSlotPosition(int tool)
        {
            var slot=railSlots[Mathf.Clamp(tool,0,3)];
            return RectTransformUtility.WorldToScreenPoint(null,slot.TransformPoint(slot.rect.center));
        }
        public bool ToolWorldVisible(int tool) => tools[tool].gameObject.activeInHierarchy;
        public bool ToolRailHasImage(int tool) => railIcons[tool]!=null && railIcons[tool].texture!=null;
        public void ApplyToolVisibility(bool normalVisible)
        {
            if(BoardOwnsTools) return;
            bool operation=LampVisible || ToolLesson;
            int selected=State?.Selected==true && InLesson ? State.Tool:-1;
            if(session.Stage==TrainingStage.Teaching) selected=Mathf.Clamp(session.Lesson,0,3);
            bool opening=session.IsLocationOne && (session.Stage==TrainingStage.Orientation || session.IsFirstLampMission && session.Stage==TrainingStage.Ready || CinematicInputBlocked);
            for(int i=0;i<tools.Length;i++) tools[i].gameObject.SetActive(normalVisible && !opening && (!operation || i==selected));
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
            toolRail=RailPanel(toolRailSafeArea,"Tool rack",RailWood,GameUi.Skin.panelFill);
            toolRail.anchorMin=toolRail.anchorMax=new Vector2(1,1); toolRail.pivot=new Vector2(1,1);
            toolRail.anchoredPosition=new Vector2(-24,-152); toolRail.sizeDelta=new Vector2(174,474);
            if(GameUi.Skin.panelBorder!=null) { var line=RailPanel(toolRail,"Border",RailEdge,GameUi.Skin.panelBorder); line.anchorMin=Vector2.zero; line.anchorMax=Vector2.one; line.offsetMin=line.offsetMax=Vector2.zero; }
            var spine=RailPanel(toolRail,"Brass spine",RailBrass); RailPlace(spine,7,14,3,446);
            var title=RailText(toolRail,"Title","TOOLS",20,TextAnchor.MiddleLeft); RailPlace(title.rectTransform,20,12,144,30);
            title.color=GameUi.Accent; title.fontStyle=FontStyle.Bold;
            for(int i=0;i<4;i++) {
                railSlots[i]=RailPanel(toolRail,"Tool "+i,RailEdge,GameUi.Skin.pillFill); RailPlace(railSlots[i],17,53+i*98,145,87);
                var face=RailPanel(railSlots[i],"Recess",RailTeal,GameUi.Skin.pillFill); face.anchorMin=Vector2.zero; face.anchorMax=Vector2.one;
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
            railFooter=RailText(toolRail,"Rack hint","SELECT · ✕ / ENTER",14,TextAnchor.MiddleCenter);
            RailPlace(railFooter.rectTransform,16,449,147,19); railFooter.color=GameUi.TextDim; railFooter.fontStyle=FontStyle.Bold;
            toolRail.gameObject.SetActive(false); LayoutToolRail();
        }
        static RectTransform RailPanel(Transform parent,string name,Color color,Sprite sprite=null)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false;
            if(sprite!=null) { image.sprite=sprite; image.type=Image.Type.Sliced; }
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
            // A boss's portrait hangs under the bars at top right, so the rail sits lower.
            string mission=session.MissionId;
            bool boss=session.IsShortCircuitMission || session.IsBoardBoss || mission==BoardAssessment.RevvyMissionId
                || mission==BoardAssessment.FloaterMissionId || mission==BoardAssessment.OverloadMissionId || mission==BoardAssessment.ArchibaldMissionId;
            // It hangs a set distance below the pause button (or the boss's portrait), as it does on a 1080 screen,
            // and shrinks if bigger text leaves less room than its height.
            float height=Mathf.Max(1,toolRailSafeArea.rect.height), reserve=boss ? 346:152, room=height-reserve-16;
            float railScale=Mathf.Clamp(room/474f,.55f,1f);
            toolRail.localScale=new Vector3(railScale,railScale,1);
            toolRail.anchorMin=toolRail.anchorMax=new Vector2(1,1); toolRail.pivot=new Vector2(1,1);
            toolRail.anchoredPosition=new Vector2(-24,-reserve);
            bool visible=!CinematicInputBlocked && (ShortControlsActive || LampActive || BridgeVisible || ToolLesson || BoardRailVisible);
            visible&=!session.Paused && !session.SavePending;
            int selected=BoardRailVisible ? BoardRailSelected:State?.Selected==true && InLesson ? State.Tool:-1;
            railFooter.text=session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.BridgeDemonstration ? "WATCH · THEN TRY":"SELECT · ✕ / ENTER";
            ApplyToolVisibility(session.MissionId!=ToolSafetyAssessment.MissionId || LampVisible);
            if(railWasVisible!=visible) { toolRail.gameObject.SetActive(visible); railWasVisible=visible; railHighlighted=-2; }
            int highlighted=BoardRailVisible ? BoardRailHovered>=0 ? BoardRailHovered:BoardRailHint>=0 ? BoardRailHint:selected:selected>=0 ? selected:lampFocused;
            if(BoardRailVisible && BoardRailHint>=0 && BoardRailHint!=selected) {
                // Ohmar's suggested tool pulses on the rack during the guided connection.
                float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*6f);
                railEdges[BoardRailHint].color=Color.Lerp(RailEdge,GameUi.Guide,pulse);
            }
            if(railSelected==selected && railHighlighted==highlighted) return;
            railSelected=selected; railHighlighted=highlighted;
            for(int i=0;i<4;i++) {
                bool current=i==highlighted;
                railEdges[i].color=current ? RailBrass:RailEdge;
                railFaces[i].color=i==selected ? GameUi.WithAlpha(GameUi.AccentDim,.98f):RailTeal;
                railLabels[i].color=current ? GameUi.AccentHover:GameUi.Text;
                railNumbers[i].color=current ? RailBrass:GameUi.TextDim;
            }
        }
    }
}
