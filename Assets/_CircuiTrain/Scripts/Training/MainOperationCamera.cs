using CircuiTrain.Tutorial;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Desktop workshop framing. Two fixed angles keep the work readable without
    /// following the held tool. Phone head tracking remains the owner of its view.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class MainOperationCamera : MonoBehaviour
    {
        IHubTrainingSession session;
        MainToolPractice practice;
        Camera view;
        FocusRig rig;
        float homeFieldOfView;
        Vector3 desiredPosition;
        Quaternion desiredRotation;
        float desiredFieldOfView;
        bool initialized;

        public bool Active { get; private set; }
        public bool CinematicOwned { get; set; }
        public bool DetailView { get; private set; }
        public bool IsSettled => Active && Vector3.Distance(view.transform.position,desiredPosition)<.003f
            && Quaternion.Angle(view.transform.rotation,desiredRotation)<.15f
            && Mathf.Abs(view.fieldOfView-desiredFieldOfView)<.05f;
        public Vector3 FocusPoint { get; private set; }
        public float VerticalSpan => Active ? 2*Vector3.Dot(view.transform.forward,FocusPoint-view.transform.position)
            *Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f):0;

        public void Initialize(IHubTrainingSession training,MainToolPractice controller,Camera camera,FocusRig focus)
        {
            session=training; practice=controller; view=camera; rig=focus;
            homeFieldOfView=view.fieldOfView; initialized=true;
        }

        void LateUpdate()
        {
            if(!initialized || CinematicOwned) return;
            bool lesson=(session.MissionId==HubToolsAssessment.MissionId || session.IsLocationOne || session.IsBasicsMission) &&
                (session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.Practice);
            bool lamp=practice.LampVisible && !(session.IsLocationOne && (session.MissionId==LocationOneAssessment.BossMissionId || session.IsShortCircuitMission || session.IsFirstLampMission) && session.Stage==TrainingStage.Ready);
            // No XR pose is written here. Cardboard/phone looking can be integrated
            // independently of this desktop presentation aid.
            bool owns=Application.platform!=RuntimePlatform.Android && (lesson || lamp);
            if(!owns) { Release(); return; }
            Active=true; rig.SuspendFraming(true);
            FrameWork(lamp);
            // Frame-rate independent easing, with no camera shake or cursor chasing.
            float ease=1-Mathf.Exp(-9*Time.unscaledDeltaTime);
            view.transform.SetPositionAndRotation(Vector3.Lerp(view.transform.position,desiredPosition,ease),
                Quaternion.Slerp(view.transform.rotation,desiredRotation,ease));
            view.fieldOfView=Mathf.Lerp(view.fieldOfView,desiredFieldOfView,ease);
        }

        void FrameWork(bool lamp)
        {
            var state=practice.State;
            bool selected=session.Stage!=TrainingStage.Teaching && state?.Selected==true && !state.Completed;
            int tool=state?.Tool ?? session.Lesson;
            // Stripping is enlarged in a live foreground presentation. Gripping does not zoom this camera.
            DetailView=selected && (tool==0 ? state.Locked : tool==2 && (state.Grip>.8f || state.PlacedLocked));
            bool meter=selected && tool==1;
            Vector3 origin=practice.OperationPoint(0,0);
            float distance,field;
            Vector2 viewport;
            if(DetailView) {
                // The carry/pull view frames the complete route, rather than following
                // the sample. Moving it cannot move the camera or hide its destination.
                FocusPoint=tool==0 ? practice.TargetPosition+Vector3.up*.010f
                    : tool==2 ? (origin+practice.GuidePosition)*.5f+new Vector3(0,.015f,-.050f)
                    : origin+new Vector3(0,.010f,-.045f);
                distance=tool==0 ? .44f:.60f;
                field=tool==0 ? 36:40;
                viewport=new Vector2(.46f,tool==0 ? .43f:.55f);
            } else if(meter) {
                // Leave the left foreground for the meter, and keep both actual
                // contacts between it and the narrow right-hand tool rail.
                FocusPoint=practice.OperationPoint(.325f,0)+new Vector3(0,.045f,.035f);
                distance=lamp ? .84f:.65f; field=44;
                viewport=new Vector2(.59f,.55f);
            } else {
                // Whole trainer fits above the short instruction, without showing
                // a room-sized bench or framing the decorative wall circuit.
                FocusPoint=lamp ? practice.LampFocus.transform.parent.position+new Vector3(0,.065f,.025f)
                    : origin+new Vector3(.060f,.040f,-.045f);
                distance=lamp ? .91f:.72f; field=46;
                viewport=new Vector2(.46f,.56f);
            }
            desiredFieldOfView=field;
            desiredRotation=Quaternion.Euler(DetailView ? 72:62,0,0);
            float height=2*distance*Mathf.Tan(field*Mathf.Deg2Rad*.5f);
            float width=height*Mathf.Max(.6f,view.aspect);
            Vector3 offset=desiredRotation*new Vector3((viewport.x-.5f)*width,(viewport.y-.5f)*height,distance);
            desiredPosition=FocusPoint-offset;
        }

        void Release()
        {
            if(!Active) return;
            Active=false; DetailView=false;
            view.fieldOfView=homeFieldOfView;
            rig.SuspendFraming(false);
        }
        void OnDisable() { if(initialized) Release(); }
        void OnDestroy() { if(initialized) Release(); }
    }
}
