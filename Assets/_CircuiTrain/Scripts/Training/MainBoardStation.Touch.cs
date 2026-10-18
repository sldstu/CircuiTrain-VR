using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Playing with a finger on the phone. Taps and drags work like the mouse; a finger has no right
    /// click, so an on-screen Back does what right click does: put the tool down, step back from a
    /// close look or out to the whole wall. It shows only on a touchscreen, with something to step back from.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        GameObject touchBack;
        bool touchBackPressed;

        void BuildTouchBack()
        {
            var go=new GameObject("Touch back",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            go.transform.SetParent(root,false);
            var canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=616;
            var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var button=GameUi.Button(go.transform,"Back",()=>touchBackPressed=true,GameButtonKind.Secondary,26);
            GameUi.Place((RectTransform)button.transform,new Vector2(0,.30f),new Vector2(0,0),new Vector2(28,0),new Vector2(190,76));
            touchBack=button.gameObject; touchBack.SetActive(false);
        }
        bool ConsumeTouchBack() { bool pressed=touchBackPressed; touchBackPressed=false; return pressed; }
        void UpdateTouchBack()
        {
            if(touchBack==null) return;
            bool show=Touchscreen.current!=null && Active && Interactive && !padMode && !MenuPaused && !CinematicOwned
                && (gesture!=Gesture.None || Carried!=null || HeldBreaker>0 || Inspecting!=null || SelectedTool>=0 || Zone!=BoardZone.Overview);
            if(touchBack.activeSelf!=show) touchBack.SetActive(show);
            if(!show) touchBackPressed=false;
        }
    }
}
