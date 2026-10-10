using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        WorkshopOperationGuidance guidance;
        MainStrippingFocus strippingFocus;
        public WorkshopOperationGuidance Guidance => guidance;
        public MainStrippingFocus StrippingFocus => strippingFocus;
        public Vector3 WorkScreenPoint(Vector3 world) => strippingFocus!=null && strippingFocus.Active
            ? strippingFocus.WorldToScreenPoint(world):view.WorldToScreenPoint(world);

        void BuildOperationGuidance()
        {
            var root=new GameObject("Workshop operation guidance"); root.transform.SetParent(transform,false);
            guidance=root.AddComponent<WorkshopOperationGuidance>();
            strippingFocus=gameObject.AddComponent<MainStrippingFocus>(); strippingFocus.Initialize(view);
        }
        void UpdateOperationGuidance()
        {
            // Retain the old object only for historical presentation compatibility. It never draws a solid pad.
            targetMarker.enabled=false;
            var p=State;
            bool active=InLesson && session.Stage!=TrainingStage.Teaching && p?.Selected==true && !p.Completed && !session.Paused && !session.SavePending;
            if(!active) { guidance.Hide(); strippingFocus.Hide(); return; }
            guidance.NoMovement();
            if(p.Tool==0) {
                var fastener=!LampVisible && p.Phase>0 ? secondPracticeScrew:screw;
                guidance.Highlight(fastener.Find("Bevelled slotted screw head"),Vector3.zero);
                if(p.Locked) guidance.ClockwiseArrow(fastener.position+Vector3.up*.024f);
            } else if(p.Tool==1) {
                Transform contact=LampVisible ? lampTerminals[p.MeterChoice==2 ? 1:0].Find("Bevelled slotted screw head")
                    : p.MeterChoice==2 ? secondMarker.transform:firstContact;
                if(p.MeterChoice==0 || p.MeterChoice==1 && p.BlackAttached || p.MeterChoice==2 && p.RedAttached) guidance.Hide();
                else guidance.Highlight(contact,Vector3.zero);
            } else if(p.Tool==2) {
                var destination=BridgeVisible ? bridgeTray:LampVisible ? lampRoot.Find("Lamp terminal clamp "+(session.LampState.Step<3 ? 0:1)):guide;
                guidance.Highlight(p.Grip>.8f || p.PlacedLocked ? destination:wireJacket,Vector3.zero);
                if(p.Grip>.8f && !p.PlacedLocked) guidance.PullArrow(sample.position+Vector3.up*.042f,GuidePosition+Vector3.up*.042f);
            } else {
                bool held=p.Grip>.8f || p.PlacedLocked;
                guidance.Highlight(held ? sleeve:sleeve.Find("Cut position band"),
                    held && !p.PlacedLocked ? Vector3.forward*(.095f*(1-p.Progress)):Vector3.zero);
                if(held && !p.PlacedLocked) guidance.PullArrow(sampleHome+new Vector3(.035f,.018f,.012f),sampleHome+new Vector3(.035f,.018f,.102f));
            }
            if(p.Tool==3) strippingFocus.Show(OperationOrigin,tools[3].transform,sample,sleeve,guidance);
            else strippingFocus.Hide();
        }
    }
}
