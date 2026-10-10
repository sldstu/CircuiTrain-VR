using System;
using CircuiTrain.Tutorial;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>Short authored workpiece shots. Presentation cannot complete a repair or award points.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class MainShortCircuitCinematic : MonoBehaviour
    {
        MainToolPractice practice;
        Camera view;
        FocusRig rig;
        MainOperationCamera operation;
        Transform boss;
        Action finished;
        float elapsed,homeField;
        bool entrance;
        Camera phoneShot;
        RenderTexture phoneTexture;
        GameObject phonePanel;
        public bool Active { get; private set; }
        public bool Entrance => Active && entrance;
        public float Elapsed => elapsed;
        public int Shot => entrance ? Mathf.Min(2,(int)(elapsed/3)):elapsed<4 ? 0:elapsed<10 ? 1:elapsed<12 ? 2:elapsed<16 ? 3:elapsed<20 ? 4:elapsed<25 ? 5:elapsed<29 ? 6:7;
        public string Caption => entrance ? Shot==0 ? "One careless contact creates a shortcut.":Shot==1 ? "MADAME SHORT · She thrives on faulty connections.":"Find the short. Repair it. Check before restoring power."
            : Shot==0 ? "The intended path goes through the bulb.":Shot==1 ? "Exposed copper touches the other path. Current bypasses the bulb.":Shot==2 ? "Fault current can overheat wiring. The trainer trips and the bulb goes dark."
            : Shot==3 ? "Disconnect the supply. The switch alone is not isolation.":Shot==4 ? "Use the meter on the disconnected contacts to verify isolation.":Shot==5 ? "Grip and carry the unwanted copper clear of both paths.":Shot==6 ? "Check the corrected connection before reconnecting.":"Reconnect after checking. Now practise the response.";

        public void Initialize(MainToolPractice work,Camera camera,FocusRig focus,MainOperationCamera framing,Transform character)
        { practice=work; view=camera; rig=focus; operation=framing; boss=character; }
        public void StartDemonstration(Action complete) => StartShots(false,complete);
        public void StartEntrance(Action complete) => StartShots(true,complete);
        void StartShots(bool introduction,Action complete)
        {
            Stop(); entrance=introduction; finished=complete; elapsed=0; Active=true; homeField=view.fieldOfView;
            practice.CinematicInputBlocked=true; operation.CinematicOwned=true; rig.SuspendFraming(true);
            if(Application.platform==RuntimePlatform.Android) BuildPhonePanel();
        }
        public void SkipEntrance() { if(Entrance) Complete(); }
        void Complete() { var callback=finished; finished=null; Stop(); callback?.Invoke(); }
        public void Stop()
        {
            if(!Active) return;
            Active=false; practice.CinematicInputBlocked=false; practice.EndShortDemonstration();
            operation.CinematicOwned=false; rig.SuspendFraming(false); view.fieldOfView=homeField;
            if(phonePanel!=null) phonePanel.SetActive(false);
            if(phoneShot!=null) phoneShot.enabled=false;
        }
        void Update()
        {
            if(!Active || practice.InputSuspended) return;
            elapsed+=Mathf.Min(.15f,Time.unscaledDeltaTime);
            if(!entrance) practice.ShowShortDemonstration(elapsed);
            if(elapsed>=(entrance ? 9:32)) Complete();
        }
        void LateUpdate()
        {
            if(!Active) return;
            var camera=Application.platform==RuntimePlatform.Android ? phoneShot:view;
            Vector3 target,offset; float field;
            if(entrance && Shot==1 && boss!=null) {
                var renderer=boss.GetComponentInChildren<SkinnedMeshRenderer>();
                target=renderer!=null ? renderer.bounds.center+Vector3.up*.25f:boss.position+Vector3.up;
                offset=new Vector3(.2f,.10f,-1.6f); field=40;
            } else if(!entrance && (Shot==3 || Shot==4)) { target=practice.SupplyPosition; offset=new Vector3(.02f,.30f,-.28f); field=39; }
            else if(Shot==0 || entrance && Shot==2 || !entrance && (Shot==6 || Shot==7)) {
                target=practice.FaultPosition+new Vector3(-.08f,.04f,.06f); offset=new Vector3(0,.87f,-.56f); field=43;
            } else { target=practice.FaultPosition; offset=new Vector3(.025f,.43f,-.32f); field=39; }
            // Each shot has a stable centre; only a small slow push makes the detail readable.
            float push=entrance ? 1:.98f-.025f*Mathf.Clamp01((elapsed%4)/4);
            camera.transform.SetPositionAndRotation(target+offset*push,Quaternion.LookRotation(-offset,Vector3.up));
            camera.fieldOfView=field;
        }
        void BuildPhonePanel()
        {
            if(phoneShot==null) {
                var capture=new GameObject("Stationary phone cinematic capture"); capture.transform.SetParent(transform,false);
                phoneShot=capture.AddComponent<Camera>(); phoneShot.CopyFrom(view); phoneShot.enabled=false;
                phoneTexture=new RenderTexture(640,360,16,RenderTextureFormat.ARGB32) {name="Short circuit demonstration"}; phoneTexture.Create();
                phoneShot.targetTexture=phoneTexture;
                phonePanel=new GameObject("Workpiece cinematic window",typeof(Canvas),typeof(CanvasScaler)); phonePanel.transform.SetParent(transform,false);
                phonePanel.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay; phonePanel.GetComponent<Canvas>().sortingOrder=580;
                var image=new GameObject("Animated close-up",typeof(RectTransform),typeof(RawImage)); image.transform.SetParent(phonePanel.transform,false);
                var rect=image.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(.12f,.28f); rect.anchorMax=new Vector2(.85f,.88f); rect.offsetMin=rect.offsetMax=Vector2.zero;
                image.GetComponent<RawImage>().texture=phoneTexture; image.GetComponent<RawImage>().raycastTarget=false;
            }
            phonePanel.SetActive(true); phoneShot.enabled=true;
        }
        void OnDisable() { Stop(); }
        void OnDestroy() { if(phoneTexture!=null) { phoneTexture.Release(); Destroy(phoneTexture); } }
    }
}
