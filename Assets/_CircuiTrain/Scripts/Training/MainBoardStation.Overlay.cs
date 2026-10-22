using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Pointer-side readouts for the board's hands-on work: a progress ring while a screw is
    /// circled, the bare-copper length while insulation is pulled, the next probe colour while
    /// the meter is held, and a short confirmation beside the terminal after each action.
    /// They report what the hands did; right and wrong still come from the board graph.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        enum Tone { Plain, Good, Warn, Bad }
        static readonly Color[] ToneColours={new Color(.94f,.96f,.97f),new Color(.47f,1f,.66f),new Color(1f,.76f,.32f),new Color(1f,.47f,.40f)};
        Canvas overlay;
        RectTransform overlayRoot, ringRoot, readout, bubble, probeIcon;
        Image ringFill, probeDot;
        Text readoutText, bubbleText;
        CanvasGroup bubbleGroup;
        Image bubbleBorder;
        Texture2D ringTexture, discTexture, roundTexture;
        Sprite ringSprite, discSprite, roundSprite;
        float bubbleBorn, bubbleUntil, ringRadius;
        Vector3? bubbleWorld;
        Vector2 bubbleScreen;
        /// <summary>The readout beside the pointer: strip length, what a click does, or the next probe.</summary>
        public string PointerReadout => readout!=null && readout.gameObject.activeSelf ? readoutText.text:"";
        /// <summary>The confirmation currently shown beside the work.</summary>
        public string Confirmation => bubble!=null && bubble.gameObject.activeSelf ? bubbleText.text:"";
        /// <summary>0 to 1: how far the current hook or turn has gone, or the strip pull.</summary>
        public float GestureProgress { get; private set; }

        void BuildOverlay()
        {
            var go=new GameObject("Board pointer readouts",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            go.transform.SetParent(root,false);
            overlay=go.GetComponent<Canvas>(); overlay.renderMode=RenderMode.ScreenSpaceOverlay; overlay.sortingOrder=615;
            var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            overlayRoot=(RectTransform)go.transform;
            ringTexture=Disc(128,.86f,"Board progress ring"); discTexture=Disc(64,-1,"Board probe dot"); roundTexture=Rounded(32,12);
            ringSprite=Sprite.Create(ringTexture,new Rect(0,0,128,128),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            discSprite=Sprite.Create(discTexture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            roundSprite=Sprite.Create(roundTexture,new Rect(0,0,32,32),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));

            ringRoot=Node("Progress ring",overlayRoot);
            var track=ringRoot.gameObject.AddComponent<Image>(); track.sprite=ringSprite; track.color=new Color(0,0,0,.40f); track.raycastTarget=false;
            var fill=Node("Progress",ringRoot); Stretch(fill,0);
            ringFill=fill.gameObject.AddComponent<Image>(); ringFill.sprite=ringSprite; ringFill.type=Image.Type.Filled; ringFill.raycastTarget=false;
            ringFill.fillMethod=Image.FillMethod.Radial360; ringFill.fillOrigin=(int)Image.Origin360.Top;
            ringRoot.gameObject.SetActive(false);

            readout=Node("Pointer readout",overlayRoot); readout.pivot=new Vector2(0,1);
            Panel(readout,new Color(.03f,.07f,.09f,.86f));
            probeIcon=Node("Probe colour",readout); probeIcon.anchorMin=probeIcon.anchorMax=new Vector2(0,.5f);
            probeIcon.anchoredPosition=new Vector2(22,0); probeIcon.sizeDelta=new Vector2(20,20);
            var rim=probeIcon.gameObject.AddComponent<Image>(); rim.sprite=discSprite; rim.color=new Color(.95f,.95f,.95f); rim.raycastTarget=false;
            var dot=Node("Dot",probeIcon); dot.sizeDelta=new Vector2(14,14);
            probeDot=dot.gameObject.AddComponent<Image>(); probeDot.sprite=discSprite; probeDot.raycastTarget=false;
            readoutText=Label(readout,22); Stretch(readoutText.rectTransform,14); readoutText.alignment=TextAnchor.MiddleLeft;
            readout.gameObject.SetActive(false);

            bubble=Node("Confirmation",overlayRoot); bubble.pivot=new Vector2(.5f,0);
            Panel(bubble,new Color(.03f,.07f,.09f,.92f));
            bubbleBorder=bubble.Find("Border")?.GetComponent<Image>();
            bubbleGroup=bubble.gameObject.AddComponent<CanvasGroup>(); bubbleGroup.blocksRaycasts=false; bubbleGroup.interactable=false;
            bubbleText=Label(bubble,24); Stretch(bubbleText.rectTransform,16); bubbleText.alignment=TextAnchor.MiddleCenter;
            bubble.gameObject.SetActive(false);
        }

        void UpdateOverlay()
        {
            if(overlay==null) return;
            // Ohmar's demonstrations show the same readouts the learner's own hands get.
            bool live=Interactive || BasicsDemoPlaying, coach=Guided || BasicsDemoPlaying;
            var cursor=Interactive ? PointerScreen:BasicsDemoPlaying ? DemoCursor:Vector2.zero;
            float scale=Mathf.Max(.01f,overlay.scaleFactor);

            // The ring follows the hand round the screw and fills as the hook or turn goes on.
            bool circling=live && (gesture==Gesture.Hook || gesture==Gesture.Turn || gesture==Gesture.Unhook || gesture==Gesture.Mount);
            if(circling) {
                Vector2 centre=view.WorldToScreenPoint(GestureCentre);
                float radius=Mathf.Clamp((cursor-centre).magnitude/scale,46,150);
                ringRadius=ringRadius<=0 ? radius:Mathf.Lerp(ringRadius,radius,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
                ringRoot.sizeDelta=Vector2.one*(ringRadius*2+16);
                Place(ringRoot,centre,Vector2.zero,false);
                bool tight=gesture==Gesture.Turn && state.Board.Tight(gesturePoint) || gesture==Gesture.Mount && state.Board.Fitted(mountOutlet);
                GestureProgress=Mathf.Clamp01(gesture==Gesture.Unhook ? gestureValue:gesture==Gesture.Hook ? Mathf.Abs(gestureValue)/HookDegrees:tight ? -gestureValue/TurnDegrees:gestureValue/TurnDegrees);
                ringFill.fillAmount=GestureProgress;
                ringFill.fillClockwise=gesture==Gesture.Hook ? gestureValue>=0:!tight;
                ringFill.color=ToneColours[(int)(!coach ? Tone.Plain:gesture==Gesture.Hook && gestureValue<0 ? Tone.Warn:Tone.Good)];
            } else { ringRadius=0; GestureProgress=gesture==Gesture.Strip ? gestureValue:0; }
            if(ringRoot.gameObject.activeSelf!=circling) ringRoot.gameObject.SetActive(circling);

            string text=""; var tone=Tone.Plain; bool probe=false;
            if(live) {
                if(gesture==Gesture.Strip) {
                    // The length that will be recorded on release. Ohmar's lesson also says whether it is right.
                    float recorded=Mathf.Round(gestureValue*100)/100;
                    text=Centimetres(recorded);
                    if(coach && recorded>WiringBoard.LongStripPull) { text+=" · too long"; tone=Tone.Bad; }
                    else if(coach && recorded>=WiringBoard.MinimumStripPull) { text+="  ✓"; tone=Tone.Good; }
                } else if(gesture==Gesture.None && Interactive) {
                    if(SelectedTool==(int)BoardTool.Meter) {
                        if(!padMode && (Hit(cursor,Meter.transform,0) || OverMeterInset(cursor))) text="Click: turn the dial";
                        else if(HasClamp && MeterMode==MeterMode.Amps) text=(padMode ? "✕: ":"")+"Clamp this wire";
                        else { text=(padMode ? "✕: ":"")+(nextProbeRed ? "Red probe":"Black probe"); probe=true; }
                    } else if(SelectedTool>=0) {
                        // Over an outlet's mounting screw the screwdriver takes it out or fits it, as the click does.
                        text=padMode ? "":HouseMountTip(cursor);
                        if(text.Length==0 && HoveredPoint!=null) text=padMode ? PadToolTip((BoardTool)SelectedTool,HoveredPoint.Value):ToolTip((BoardTool)SelectedTool,HoveredPoint.Value);
                    }
                }
            }
            // With the controller, the big prompt beside the amber corners says this instead.
            if(padMode && gesture==Gesture.None) text="";
            bool showReadout=text.Length>0;
            if(readout.gameObject.activeSelf!=showReadout) readout.gameObject.SetActive(showReadout);
            if(showReadout) {
                readoutText.text=text; readoutText.color=ToneColours[(int)tone];
                if(probeIcon.gameObject.activeSelf!=probe) probeIcon.gameObject.SetActive(probe);
                if(probe) probeDot.color=nextProbeRed ? new Color(.86f,.12f,.10f):new Color(.06f,.06f,.07f);
                float left=probe ? 40:14;
                readoutText.rectTransform.offsetMin=new Vector2(left,0);
                readout.sizeDelta=new Vector2(left+14+readoutText.preferredWidth,40);
                Place(readout,cursor,new Vector2(26,-30),true);
            }

            if(bubble.gameObject.activeSelf) {
                float now=Time.unscaledTime, remaining=bubbleUntil-now, age=now-bubbleBorn;
                if(remaining<=0 || !Active || CinematicOwned || session.Paused) bubble.gameObject.SetActive(false);
                else {
                    bubble.sizeDelta=new Vector2(Mathf.Min(760,bubbleText.preferredWidth+44),46);
                    Vector2 at=bubbleScreen;
                    if(bubbleWorld!=null) {
                        var screen=view.WorldToScreenPoint(bubbleWorld.Value);
                        if(screen.z>0 && screen.x>=0 && screen.x<=Screen.width && screen.y>=0 && screen.y<=Screen.height) at=screen;
                    }
                    Place(bubble,at,new Vector2(0,52+Mathf.SmoothStep(0,14,Mathf.Clamp01(age/.35f))),true);
                    bubbleGroup.alpha=Mathf.Clamp01(age/.1f)*Mathf.Clamp01(remaining/.4f);
                }
            }
        }

        string ToolTip(BoardTool tool,BoardPoint point)
        {
            if(OnHouse) return HouseToolTip(tool,point,false);
            var board=state.Board; var end=board.End(point);
            switch(tool) {
                case BoardTool.Stripper: return end.Seated ? "":"Drag to strip";
                case BoardTool.Pliers:
                    if(end.Seated) return board.Tight(point) ? "":"Drag away to unhook";
                    return end.Strip==StripLength.None || board.Tight(point) ? "":"Circle the screw to hook";
                case BoardTool.Screwdriver: return board.Tight(point) ? "Circle counter-clockwise to loosen":"Circle clockwise to tighten";
                default: return "";
            }
        }

        void ShowBubble(string message,Tone tone,Vector3? world)
        {
            if(bubble==null) return;
            bubbleText.text=message; bubbleText.color=ToneColours[(int)tone];
            if(bubbleBorder!=null) bubbleBorder.color=tone==Tone.Plain ? CircuiTrain.UI.Style.GameUi.Border:ToneColours[(int)tone];
            bubbleWorld=world;
            bubbleScreen=controls!=null && controls.enabled ? pointer.ReadValue<Vector2>():new Vector2(Screen.width*.5f,Screen.height*.5f);
            bubbleBorn=Time.unscaledTime; bubbleUntil=bubbleBorn+(tone==Tone.Plain ? 1.8f:2.8f);
            bubble.sizeDelta=new Vector2(Mathf.Min(760,bubbleText.preferredWidth+44),46);
            bubbleGroup.alpha=0;
            if(!bubble.gameObject.activeSelf) bubble.gameObject.SetActive(true);
        }
        void HideBubble() { if(bubble!=null) bubble.gameObject.SetActive(false); }

        /// <summary>Puts a readout at a screen point plus an offset in canvas units, kept on screen when asked.</summary>
        void Place(RectTransform rect,Vector2 screen,Vector2 offset,bool keepOnScreen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRoot,screen,null,out var local);
            var position=local+offset;
            if(keepOnScreen) {
                // Clear of the mission header and the boss health bars at the top.
                var area=overlayRoot.rect; var size=rect.sizeDelta; var pivot=rect.pivot; const float margin=10, top=156;
                position.x=Mathf.Clamp(position.x,area.xMin+margin+size.x*pivot.x,Mathf.Max(area.xMin+margin+size.x*pivot.x,area.xMax-margin-size.x*(1-pivot.x)));
                position.y=Mathf.Clamp(position.y,area.yMin+margin+size.y*pivot.y,Mathf.Max(area.yMin+margin+size.y*pivot.y,area.yMax-top-size.y*(1-pivot.y)));
            }
            rect.anchoredPosition=position;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            return rect;
        }
        static void Stretch(RectTransform rect,float inset)
        {
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(inset,0); rect.offsetMax=new Vector2(-inset,0);
        }
        /// <summary>A readout plate in the menus' style: navy chamfered pill with a hairline border.</summary>
        void Panel(RectTransform rect,Color colour)
        {
            var skin=CircuiTrain.UI.Style.GameUi.Skin;
            var image=rect.gameObject.AddComponent<Image>(); image.sprite=skin.pillFill!=null ? skin.pillFill:roundSprite; image.type=Image.Type.Sliced;
            image.color=CircuiTrain.UI.Style.GameUi.WithAlpha(CircuiTrain.UI.Style.GameUi.PanelColor,colour.a); image.raycastTarget=false;
            if(skin.pillBorder!=null) {
                var line=CircuiTrain.UI.Style.GameUi.Image(rect,"Border",skin.pillBorder,CircuiTrain.UI.Style.GameUi.Border);
                CircuiTrain.UI.Style.GameUi.Stretch(line.rectTransform);
            }
        }
        static Text Label(Transform parent,int size)
        {
            var text=Node("Text",parent).gameObject.AddComponent<Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=size; text.fontStyle=FontStyle.Bold;
            text.horizontalOverflow=HorizontalWrapMode.Overflow; text.verticalOverflow=VerticalWrapMode.Overflow; text.raycastTarget=false;
            var shadow=text.gameObject.AddComponent<Shadow>(); shadow.effectColor=new Color(0,0,0,.65f); shadow.effectDistance=new Vector2(1.5f,-1.5f);
            return text;
        }
        /// <summary>An anti-aliased disc, or a ring when <paramref name="inner"/> is above zero (fraction of the radius).</summary>
        static Texture2D Disc(int size,float inner,string name)
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false) {name=name,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size]; float half=size*.5f, soft=1.5f/half;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float r=new Vector2(x+.5f-half,y+.5f-half).magnitude/half;
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01((1-r)/soft)*Mathf.Clamp01((r-inner)/soft));
            }
            texture.SetPixels32(pixels); texture.Apply(false,false); return texture;
        }
        /// <summary>A white rounded square for nine-sliced readout backgrounds.</summary>
        static Texture2D Rounded(int size,float radius)
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false) {name="Board readout background",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size]; float half=size*.5f;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float dx=Mathf.Max(0,Mathf.Abs(x+.5f-half)-(half-radius)), dy=Mathf.Max(0,Mathf.Abs(y+.5f-half)-(half-radius));
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)+.5f));
            }
            texture.SetPixels32(pixels); texture.Apply(false,false); return texture;
        }
        void DisposeOverlay()
        {
            foreach(var item in new Object[]{ringSprite,discSprite,roundSprite,ringTexture,discTexture,roundTexture}) if(item!=null) Destroy(item);
        }
    }
}
