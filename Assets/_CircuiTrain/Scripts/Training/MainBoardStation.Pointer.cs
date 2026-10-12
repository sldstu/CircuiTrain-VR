using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The guided missions' "put it here" pointer: a big arrow bobbing over the exact spot, a pulsing
    /// ring on it and a short label, coloured like the probe that goes there (black or red) or the
    /// guide's yellow for any other tool. It shows only while guidance is on and the hand is free.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        public enum PointerKind { Tool, BlackProbe, RedProbe }
        RectTransform pointerRoot, pointerArrow, pointerRing, pointerLabel;
        Image pointerArrowFill, pointerArrowEdge, pointerRingImage, pointerLabelPlate;
        Text pointerLabelText;
        Vector3? pointerWorld;
        PointerKind pointerKind;
        string pointerText="";
        public bool PointerVisible => pointerRoot!=null && pointerRoot.gameObject.activeSelf;
        public string PointerText => PointerVisible ? pointerText:"";
        public Vector3? PointerWorld => PointerVisible ? pointerWorld:null;

        /// <summary>The guidance says where the next action goes; null hides the pointer.</summary>
        void PointAt(Vector3? world,PointerKind kind,string text) { pointerWorld=world; pointerKind=kind; pointerText=text ?? ""; }

        void BuildPointer()
        {
            pointerRoot=Node("Guidance pointer",overlayRoot); pointerRoot.sizeDelta=Vector2.zero;
            var arrowSprite=Sprite.Create(ArrowTexture(),new Rect(0,0,64,96),new Vector2(.5f,0),100);
            pointerRing=Node("Spot ring",pointerRoot);
            pointerRingImage=pointerRing.gameObject.AddComponent<Image>(); pointerRingImage.sprite=ringSprite; pointerRingImage.raycastTarget=false;
            pointerArrow=Node("Arrow",pointerRoot); pointerArrow.pivot=new Vector2(.5f,0); pointerArrow.sizeDelta=new Vector2(58,86);
            pointerArrowEdge=pointerArrow.gameObject.AddComponent<Image>(); pointerArrowEdge.sprite=arrowSprite; pointerArrowEdge.raycastTarget=false;
            var fill=Node("Fill",pointerArrow); fill.pivot=new Vector2(.5f,0); fill.anchorMin=fill.anchorMax=new Vector2(.5f,0);
            fill.anchoredPosition=new Vector2(0,7); fill.sizeDelta=new Vector2(44,68);
            pointerArrowFill=fill.gameObject.AddComponent<Image>(); pointerArrowFill.sprite=arrowSprite; pointerArrowFill.raycastTarget=false;
            pointerLabel=Node("Label",pointerRoot); pointerLabel.pivot=new Vector2(.5f,0);
            pointerLabelPlate=pointerLabel.gameObject.AddComponent<Image>(); pointerLabelPlate.sprite=roundSprite; pointerLabelPlate.type=Image.Type.Sliced; pointerLabelPlate.raycastTarget=false;
            pointerLabelText=Label(pointerLabel,22); Stretch(pointerLabelText.rectTransform,12); pointerLabelText.alignment=TextAnchor.MiddleCenter; pointerLabelText.fontStyle=FontStyle.Bold;
            pointerRoot.gameObject.SetActive(false);
        }
        /// <summary>A downward arrow, tip at the bottom centre: a white shape the images tint.</summary>
        static Texture2D ArrowTexture()
        {
            const int w=64, h=96;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                float cx=Mathf.Abs(x+.5f-w*.5f);
                bool head=y<40 && cx<=(y+.5f)*.8f;
                bool shaft=y>=36 && cx<=12;
                float edge=head ? Mathf.Clamp01(((y+.5f)*.8f-cx)*.9f):shaft ? Mathf.Clamp01((12-cx)*.9f):0;
                pixels[y*w+x]=new Color(1,1,1,Mathf.Clamp01(edge));
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false) {name="Guidance arrow",wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels); texture.Apply(); return texture;
        }
        void UpdatePointer()
        {
            if(pointerRoot==null) { if(overlayRoot==null) return; BuildPointer(); }
            bool show=pointerWorld!=null && Active && (Guided || pointerExplain) && !CinematicOwned && !session.Paused && gesture==Gesture.None;
            Vector3 screen=Vector3.zero;
            if(show) { screen=view.WorldToScreenPoint(pointerWorld.Value); show=screen.z>0 && screen.x>0 && screen.x<Screen.width && screen.y>0 && screen.y<Screen.height; }
            if(pointerRoot.gameObject.activeSelf!=show) pointerRoot.gameObject.SetActive(show);
            if(!show) return;
            Color body=pointerKind==PointerKind.RedProbe ? new Color(.88f,.10f,.08f):pointerKind==PointerKind.BlackProbe ? new Color(.08f,.08f,.09f):new Color(1f,.78f,.18f);
            Color rim=pointerKind==PointerKind.BlackProbe ? Color.white:new Color(.05f,.05f,.06f);
            float t=Time.unscaledTime, bob=Mathf.Abs(Mathf.Sin(t*3.2f))*16, pulse=.5f+.5f*Mathf.Sin(t*5f);
            // Below the dialogue's top or near the screen's top, the arrow points up from underneath instead.
            bool flip=screen.y>Screen.height*.78f;
            Place(pointerRoot,screen,Vector2.zero,false);
            pointerArrow.localRotation=Quaternion.Euler(0,0,flip ? 180:0);
            pointerArrow.anchoredPosition=new Vector2(0,flip ? -(22+bob):22+bob);
            pointerArrowEdge.color=rim; pointerArrowFill.color=body;
            float ring=50+16*pulse;
            pointerRing.sizeDelta=new Vector2(ring,ring); pointerRingImage.color=new Color(body.r,body.g,body.b,.55f+.35f*(1-pulse));
            pointerLabelText.text=pointerText; pointerLabelText.color=pointerKind==PointerKind.Tool ? new Color(.05f,.05f,.06f):Color.white;
            pointerLabelPlate.color=pointerKind==PointerKind.Tool ? new Color(1f,.82f,.30f,.96f):new Color(body.r,body.g,body.b,.96f);
            pointerLabel.sizeDelta=new Vector2(pointerLabelText.preferredWidth+28,40);
            pointerLabel.anchoredPosition=new Vector2(0,flip ? -(128+bob):114+bob);
            pointerLabel.gameObject.SetActive(pointerText.Length>0);
        }
    }
}
