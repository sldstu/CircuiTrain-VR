using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        void PresentControlled(ToolUsePractice p)
        {
            if(p.Tool==1) { PresentControlledMeter(p); return; }
            targetMarker.transform.position=Point(p.TargetX,p.TargetY)+Vector3.down*.017f;
            targetMarker.sharedMaterial=p.CanLock || p.Locked || p.PlacedLocked || p.Completed ? green:amber;
            if(p.Tool==0) {
                Vector3 contact=Point(p.X,p.Y);
                bool locked=p.Locked || p.Completed;
                float height=LooseScrewHeight*(1-p.Progress);
                if(!LampVisible) {
                    screw.position=Point(0,0)+Vector3.up*(p.Phase>0 ? 0:height);
                    secondPracticeScrew.position=Point(.65f,0)+Vector3.up*(p.Phase>0 ? height:LooseScrewHeight);
                    var turning=p.Phase>0 ? secondPracticeScrew:screw;
                    turning.rotation=Quaternion.Euler(0,p.Progress*720,0);
                } else {
                    screw.position=OperationOrigin+Vector3.up*height;
                    screw.rotation=Quaternion.Euler(0,p.Progress*720,0);
                }
                if(locked) contact=Point(p.TargetX,0);
                tools[0].transform.rotation=Quaternion.Euler(0,180+p.Progress*720,0);
                SetTip(0,contact+Vector3.up*(height-.0007f+(locked ? 0:.065f)),true);
                return;
            }
            if(jaws[p.Tool]!=null) jaws[p.Tool].SetGrip(p.Grip);
            tools[p.Tool].transform.rotation=p.Tool==3 ? Quaternion.Euler(0,0,-90):Quaternion.Euler(-90,180,0);
            if(p.Tool==2) {
                bool secured=p.PlacedLocked || p.Completed;
                // Held wire stays above the hardware until the explicit seating action.
                var carried=Point(p.X,p.Y)+Vector3.up*.035f;
                sample.position=secured ? GuidePosition+WireSeatOffset:p.Grip>.8f ? carried:sampleHome;
                SetPreparedWireBend(sample,secured ? 1:0);
                var tip=p.Grip>.8f || secured ? sample.position:Point(p.X,p.Y)+Vector3.up*.06f;
                if(p.Completed) tip+=Vector3.back*.08f+Vector3.up*.04f;
                SetTip(2,tip+Vector3.back*.030f,false);
            } else {
                sample.position=sampleHome;
                sleeve.position=sampleHome+Vector3.forward*p.Progress*.095f;
                SetPreparedWireBend(sample,0);
                var tip=p.Grip>.8f || p.PlacedLocked || p.Completed ? sleeve.position:Point(p.X,p.Y)+Vector3.up*.06f;
                SetTip(3,tip,false);
            }
        }
    }
}
