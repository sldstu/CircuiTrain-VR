using System;
using Random=UnityEngine.Random;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Lord Overload's cinematics in the factory's maintenance bay: the row's lights brown out and
    /// flicker as his hum rises, the home run glows hot, and he stomps in through the roll-up door to
    /// his spot and laughs; at the end every proved circuit jolts him, he sags and deflates like a tyre
    /// losing its air, and the row comes back on, steady. On Game Over the bay trips dark and he laughs.
    /// </summary>
    public sealed partial class MainBoardCinematic
    {
        static readonly Color OverloadOrange=new Color(1f,.55f,.15f);
        ResidentialHouse overloadBay;
        Transform overload;
        OverloadPerformance overloadPerformance;
        MadameShortEffects overloadEffects;
        bool overloadGone;
        float nextOverloadHit, nextFlicker;
        /// <summary>Lord Overload has deflated and gone in his defeat.</summary>
        public bool OverloadGone => overloadGone;
        /// <summary>One of Lord Overload's cinematics is playing.</summary>
        public bool OverloadCinematic => Current==Kind.OverloadEntrance || Current==Kind.OverloadVictory || Current==Kind.OverloadGameOver;

        public void SetOverload(ResidentialHouse bay,Transform character,OverloadPerformance performance,MadameShortEffects effects)
        {
            overloadBay=bay; overload=character; overloadPerformance=performance; overloadEffects=effects;
            // Each heavy step in his entrance thuds and shakes the camera.
            if(performance!=null) performance.Stepped+=()=> { if(Current==Kind.OverloadEntrance) { Shake(.16f); station.PlayClack(); } };
        }
        public void PlayOverloadEntrance(Action complete) => Begin(Kind.OverloadEntrance,complete);
        public void PlayOverloadVictory(Action complete) => Begin(Kind.OverloadVictory,complete);
        public void PlayOverloadGameOver(Vector3 lastEffect,Action complete) { effectAt=lastEffect; Begin(Kind.OverloadGameOver,complete); }

        Vector3 OverloadHome => overloadBay!=null && overloadBay.BossPose!=null ? overloadBay.BossPose.position:overload.position;
        Quaternion OverloadHomeRotation => overloadBay!=null && overloadBay.BossPose!=null ? overloadBay.BossPose.rotation:overload.rotation;
        /// <summary>Just inside the roll-up door, where he comes in.</summary>
        Vector3 OverloadDoor => overloadBay!=null ? overloadBay.transform.TransformPoint(new Vector3(4.1f,0,.45f)):OverloadHome;
        FactoryBay Bay => overloadBay!=null ? overloadBay.GetComponent<FactoryBay>():null;
        const float OverloadHeight=2.1f;

        /// <summary>Puts him back on his spot, whole and visible, for his next fight.</summary>
        public void ResetOverload()
        {
            overloadGone=false;
            if(overload==null || overloadPerformance==null) return;
            overloadPerformance.SetHome(OverloadHome,OverloadHomeRotation); overloadPerformance.Deflate=0; overloadPerformance.Walking=false; overloadPerformance.Visible=true;
        }
        void LandOverload()
        {
            if(overloadPerformance==null) return;
            overloadPerformance.Walking=false; overloadPerformance.SetHome(OverloadHome,OverloadHomeRotation); overloadPerformance.Deflate=0; overloadPerformance.Visible=true;
        }
        /// <summary>He is gone: put away, not just drawn invisible. His sparks are separate and finish on their own.</summary>
        void VanishOverload()
        {
            overloadGone=true;
            if(overloadPerformance!=null) { overloadPerformance.Visible=false; overloadPerformance.Walking=false; }
            if(overload!=null) overload.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- entrance
        void OverloadEntrance()
        {
            var fixture=HouseFixture; if(overload==null || fixture==null || overloadPerformance==null || overloadBay==null) { Finish(true); return; }
            var bay=Bay; var homeRun=fixture.HomeRunPosition; var door=OverloadDoor;
            if(Beat(0,0)) {
                overloadPerformance.SetHome(door,Quaternion.LookRotation(OverloadHome-door)); overloadPerformance.Visible=true; overloadPerformance.Deflate=0;
                var board=station.State?.Board; if(board!=null) station.ShowCurrent(board,null,0,false);
                nextFlicker=0;
            }
            // 0 to 1.8: the overloaded home run glows hot and the row's lights brown out and flicker.
            if(elapsed<1.8f && bay!=null && elapsed>=nextFlicker) { nextFlicker=elapsed+Random.Range(.07f,.2f); bay.ShowRow(Random.value>.45f); }
            if(Beat(1,1.0f)) { station.Sparks.Shock(homeRun); station.PlayZap(); Flash(OverloadOrange,.25f); }
            if(Beat(2,1.8f)) {
                bay?.ShowRow(true); station.HideCurrent();
                overloadPerformance.SetPresentation(BossReaction.Entrance,true); overloadEffects?.Crackle(1.4f); overloadPerformance.Walking=true;
            }
            // 1.8 to 4.6: he stomps in from the roll-up door to his spot, turning to the work as he arrives.
            if(elapsed>=1.8f && elapsed<4.6f) {
                float s=Mathf.SmoothStep(0,1,(elapsed-1.8f)/2.8f);
                overloadPerformance.SetHome(Vector3.Lerp(door,OverloadHome,s),Quaternion.Slerp(Quaternion.LookRotation(OverloadHome-door),OverloadHomeRotation,s*s));
            }
            if(Beat(3,4.6f)) { LandOverload(); Shake(.35f); station.PlayBang(); overloadEffects?.Burst(.8f); }
            if(Beat(4,5.0f)) { ShowTitle("LORD OVERLOAD"); Say("He loads every circuit past what it can carry."); overloadEffects?.Crackle(1.5f); }
            if(Beat(5,6.8f)) { ShowTitle(""); Say("The machines tapped onto a light. A hook pushed out loose."); overloadPerformance.SetPresentation(BossReaction.Laugh,true); overloadEffects?.Crackle(1.6f); }
            if(Beat(6,8.4f)) { Say("The breaker holds... for a while. Then the whole bay goes dark."); bay?.ShowRow(false); station.PlayClack(); }
            if(Beat(7,9.2f)) { bay?.ShowRow(true); Say("No help this time. Find it with the clamp, fix it, prove it."); overloadPerformance.SetPresentation(BossReaction.Laugh,true); Shake(.25f); }
            // Camera: the panel's hot home run, his walk in from the door, him, then the bay going dark and back.
            var mid=Vector3.Lerp(door,OverloadHome,.5f)+Vector3.up*1.2f;
            if(elapsed<1.8f) Shot(homeRun,Mathf.Lerp(-12,0,elapsed/1.8f),6,Mathf.Lerp(.95f,.8f,elapsed/1.8f),34,.85f);
            else if(elapsed<5.0f) Shot(mid,Mathf.Lerp(30,18,(elapsed-1.8f)/3.2f),8,3.6f,56,3.6f);
            else if(elapsed<8.4f) OverloadShot(Mathf.Lerp(2.0f,1.6f,(elapsed-5f)/3.4f),Mathf.Lerp(-10,8,(elapsed-5f)/3.4f),-2);
            else Shot(overloadBay.transform.TransformPoint(new Vector3(-.6f,2.2f,3.2f)),Mathf.Lerp(-6,4,(elapsed-8.4f)/2f),10,3.4f,50,3.4f);
        }

        // ---------------------------------------------------------------- defeat
        void OverloadVictory()
        {
            var fixture=HouseFixture; if(overload==null || fixture==null || overloadPerformance==null) { Finish(true); return; }
            var bay=Bay;
            if(Beat(0,0)) {
                Say("0.96 A on the lights' home run, 21.6 A on circuit 9: every circuit carries its own load.");
                var board=station.State?.Board; if(board!=null) station.ShowCurrent(board,null,0,false);
            }
            if(Beat(1,2.4f)) {
                Say(""); station.HideCurrent(); overloadPerformance.SetPresentation(BossReaction.Hurt,true);
                overloadEffects?.SetTimeScale(.5f); overloadEffects?.Burst(1.2f); station.PlayZap();
                Flash(OverloadOrange,.5f); Shake(.45f); nextOverloadHit=elapsed+.45f;
            }
            if(elapsed>=2.4f && elapsed<4.6f && elapsed>=nextOverloadHit) {
                nextOverloadHit=elapsed+Random.Range(.32f,.5f);
                overloadPerformance.SetPresentation(BossReaction.Hurt,true);
                overloadEffects?.Burst(.7f); overloadEffects?.Crackle(1.4f);
                Flash(new Color(1f,.85f,.6f),.2f); Shake(.25f);
            }
            if(Beat(2,3.4f)) Say("LORD OVERLOAD: My overload... it's... running... down!");
            if(Beat(3,4.6f)) { Say(""); overloadEffects?.SetTimeScale(1); overloadPerformance.SetPresentation(BossReaction.Defeat,true); }
            // 4.6 to 8.4: he sags and deflates, wobbling as the air goes.
            if(elapsed>=4.6f && elapsed<8.4f) overloadPerformance.Deflate=Mathf.SmoothStep(0,1,(elapsed-4.6f)/3.8f);
            if(Beat(4,6.0f)) { overloadEffects?.Burst(.9f); station.PlayClack(); }
            if(Beat(5,8.4f)) { VanishOverload(); overloadEffects?.Discharge(); station.PlayBang(); Flash(Color.white,.9f); Shake(.8f); }
            // The bay is safe: the row comes back on, steady, and the machines run on their own circuit.
            if(Beat(6,9.0f)) { ShowTitle("LORD OVERLOAD DEFEATED"); bay?.ShowRow(false); }
            if(Beat(7,9.5f)) { bay?.ShowRow(true); station.PlayClack(); }
            if(elapsed<2.4f) Shot(fixture.HomeRunPosition,Mathf.Lerp(-12,6,elapsed/2.4f),8,.9f,34,.85f);
            else if(elapsed<9.0f) OverloadShot(Mathf.Lerp(1.9f,1.5f,(elapsed-2.4f)/6.6f),Mathf.Lerp(-10,10,(elapsed-2.4f)/6.6f),-3,Mathf.Lerp(.55f,.25f,Mathf.SmoothStep(0,1,(elapsed-4.6f)/3.8f)));
            else if(overloadBay!=null) Shot(overloadBay.transform.TransformPoint(new Vector3(-.4f,2.4f,3.0f)),Mathf.Lerp(-8,4,(elapsed-9f)/3.6f),12,Mathf.Lerp(3.6f,3.3f,(elapsed-9f)/3.6f),50,3.3f);
        }

        // ---------------------------------------------------------------- game over
        void OverloadGameOver()
        {
            var bay=Bay;
            if(Beat(0,0)) { station.Sparks.Burst(effectAt,.8f); station.PlayBang(); Flash(new Color(.9f,.08f,.04f),.55f); Shake(.5f); bay?.ShowRow(false); }
            if(Beat(1,2.0f)) { overloadPerformance?.SetPresentation(BossReaction.Laugh,true); ShowTitle("GAME OVER"); title.color=new Color(1,.28f,.22f); Say("Your HP fell below 60. Lord Overload wins this round."); overloadEffects?.Crackle(1.8f); }
            if(Beat(2,3.1f)) overloadEffects?.Crackle(1.5f);
            if(Beat(3,4.2f)) { overloadEffects?.Crackle(1.7f); overloadPerformance?.SetPresentation(BossReaction.Laugh,true); }
            if(elapsed<2.0f) Shot(effectAt,Mathf.Lerp(-12,12,elapsed/2),24,Mathf.Lerp(.5f,.42f,elapsed/2),32,.45f);
            else OverloadShot(Mathf.Lerp(2.2f,1.8f,(elapsed-2)/4),Mathf.Lerp(-4,8,(elapsed-2)/4),-4);
        }

        /// <summary>A shot of Lord Overload from in front of him, whichever way his spot faces (distance in body heights).</summary>
        void OverloadShot(float distance,float yaw,float pitch,float aim=.55f)
        {
            if(overload==null) return;
            var facing=OverloadHomeRotation*Vector3.forward;
            float front=Mathf.Atan2(-facing.x,-facing.z)*Mathf.Rad2Deg;
            var target=(overloadPerformance!=null ? overloadPerformance.Home:overload.position)+Vector3.up*OverloadHeight*aim;
            Shot(target,front+yaw,pitch,distance*OverloadHeight,30,distance*OverloadHeight);
        }
    }
}
