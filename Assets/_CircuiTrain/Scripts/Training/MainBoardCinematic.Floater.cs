using System;
using Random=UnityEngine.Random;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The Floater's cinematics in the school's computer lab: sparks crawl along the floating pipe and
    /// it seeps out of the outlet box, drifts to its spot and laughs; at the end every proved bond jolts
    /// it, it flickers, sinks and fades to nothing, and the lab's PCs boot again. It never touches the
    /// floor: it is a thing of floating metal.
    /// </summary>
    public sealed partial class MainBoardCinematic
    {
        static readonly Color FloaterGreen=new Color(.55f,1f,.75f);
        ResidentialHouse floaterLab;
        Transform floater;
        FloaterPerformance floaterPerformance;
        MadameShortEffects floaterEffects;
        bool floaterGone;
        float nextFloaterHit;
        /// <summary>The Floater has faded away in its defeat.</summary>
        public bool FloaterGone => floaterGone;
        /// <summary>One of The Floater's cinematics is playing.</summary>
        public bool FloaterCinematic => Current==Kind.FloaterEntrance || Current==Kind.FloaterVictory || Current==Kind.FloaterGameOver;

        public void SetFloater(ResidentialHouse lab,Transform character,FloaterPerformance performance,MadameShortEffects effects)
        {
            floaterLab=lab; floater=character; floaterPerformance=performance; floaterEffects=effects;
        }
        public void PlayFloaterEntrance(Action complete) => Begin(Kind.FloaterEntrance,complete);
        public void PlayFloaterVictory(Action complete) => Begin(Kind.FloaterVictory,complete);
        public void PlayFloaterGameOver(Vector3 lastEffect,Action complete) { effectAt=lastEffect; Begin(Kind.FloaterGameOver,complete); }

        Vector3 FloaterHome => floaterLab!=null && floaterLab.BossPose!=null ? floaterLab.BossPose.position:floater.position;
        Quaternion FloaterHomeRotation => floaterLab!=null && floaterLab.BossPose!=null ? floaterLab.BossPose.rotation:floater.rotation;
        const float FloaterHeight=1.35f;

        /// <summary>Puts it back at its spot, whole and visible, for its next fight.</summary>
        public void ResetFloater()
        {
            floaterGone=false;
            if(floater==null || floaterPerformance==null) return;
            floaterPerformance.SetHome(FloaterHome,FloaterHomeRotation); floaterPerformance.Fade=0; floaterPerformance.Visible=true;
        }
        void LandFloater() { if(floaterPerformance==null) return; floaterPerformance.SetHome(FloaterHome,FloaterHomeRotation); floaterPerformance.Fade=0; floaterPerformance.Visible=true; }
        /// <summary>It is gone: put away, not just drawn invisible. Its sparks are separate and finish on their own.</summary>
        void VanishFloater()
        {
            floaterGone=true;
            if(floaterPerformance!=null) floaterPerformance.Visible=false;
            if(floater!=null) floater.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- entrance
        void FloaterEntrance()
        {
            var fixture=HouseFixture; if(floater==null || fixture==null || floaterPerformance==null) { Finish(true); return; }
            var box=fixture.OutletBoxCentre; var coupling=station.Fixture.TerminalPosition(BoardPoint.Coupling2);
            var wallOut=fixture.WallOut; var from=box+wallOut*.30f-Vector3.up*.55f;
            if(Beat(0,0)) { floaterPerformance.SetHome(from,FloaterHomeRotation); floaterPerformance.Visible=false; }
            if(Beat(1,.5f)) { station.Sparks.Shock(coupling); station.PlayZap(); }
            if(Beat(2,1.0f)) { station.Sparks.Shock(Vector3.Lerp(coupling,box,.6f)); station.PlayZap(); floaterEffects?.Crackle(1.2f); Flash(FloaterGreen,.3f); }
            if(Beat(3,1.4f)) { floaterPerformance.Visible=true; floaterPerformance.Fade=0; floaterPerformance.SetPresentation(BossReaction.Entrance,true); floaterEffects?.Burst(.7f); Flash(Color.white,.3f); }
            // 1.4 to 3.2: it seeps out of the box and drifts to its spot in a slow arc.
            if(elapsed>=1.4f && elapsed<3.2f) {
                float s=Mathf.SmoothStep(0,1,(elapsed-1.4f)/1.8f);
                floaterPerformance.SetHome(Vector3.Lerp(from,FloaterHome,s)+Vector3.up*.3f*Mathf.Sin(s*Mathf.PI),FloaterHomeRotation);
            }
            if(Beat(4,3.2f)) LandFloater();
            if(Beat(5,3.5f)) { ShowTitle("THE FLOATER"); Say("It hides where metal only looks joined."); floaterEffects?.Crackle(1.4f); }
            if(Beat(6,5.3f)) { ShowTitle(""); Say("A coupling that never bit. A green wire on the wrong screw."); floaterPerformance.SetPresentation(BossReaction.Laugh,true); floaterEffects?.Crackle(1.6f); }
            if(Beat(7,7.0f)) { Say("Everything looks finished and nothing trips. Only the meter can find it."); station.Sparks.Shock(box); station.PlayZap(); Flash(FloaterGreen,.25f); }
            if(Beat(8,8.6f)) { Say("No help this time. Trace it, bond it, prove it."); floaterPerformance.SetPresentation(BossReaction.Laugh,true); floaterEffects?.Crackle(1.8f); Shake(.25f); }
            // Camera: the pipe and box it comes out of, its drift, it, the loose coupling, then the wall.
            var home=FloaterHome+Vector3.up*FloaterHeight*.5f;
            if(elapsed<1.4f) Shot(Vector3.Lerp(coupling,box,.5f),Mathf.Lerp(-14,0,elapsed/1.4f),8,Mathf.Lerp(.9f,.75f,elapsed/1.4f),34,.8f);
            else if(elapsed<3.5f) Shot(Vector3.Lerp(box,home,.5f)+Vector3.up*.15f,18,10,2.3f,42,2.3f);
            else if(elapsed<7.0f) FloaterShot(Mathf.Lerp(2.0f,1.7f,(elapsed-3.5f)/3.5f),Mathf.Lerp(-12,6,(elapsed-3.5f)/3.5f),-2);
            else if(elapsed<8.6f) Shot(coupling,Mathf.Lerp(-12,10,(elapsed-7f)/1.6f),10,.45f,32,.45f);
            else Shot(Vector3.Lerp(box,home,.45f)+Vector3.up*.2f,Mathf.Lerp(10,18,(elapsed-8.6f)/1.6f),12,2.9f,42,2.9f);
        }

        // ---------------------------------------------------------------- defeat
        void FloaterVictory()
        {
            var fixture=HouseFixture; if(floater==null || fixture==null || floaterPerformance==null) { Finish(true); return; }
            var box=fixture.OutletBoxCentre;
            if(Beat(0,0)) Say("Every metal part reads about 0 Ω to the ground bar. Every bond is proved.");
            if(Beat(1,2.2f)) {
                Say(""); floaterPerformance.SetPresentation(BossReaction.Hurt,true);
                floaterEffects?.SetTimeScale(.5f); floaterEffects?.Burst(1.2f); station.PlayZap();
                Flash(FloaterGreen,.55f); Shake(.45f); nextFloaterHit=elapsed+.45f;
            }
            if(elapsed>=2.2f && elapsed<4.4f && elapsed>=nextFloaterHit) {
                nextFloaterHit=elapsed+Random.Range(.32f,.5f);
                floaterPerformance.SetPresentation(BossReaction.Hurt,true);
                floaterEffects?.Burst(.7f); floaterEffects?.Crackle(1.4f);
                Flash(new Color(.85f,1f,.9f),.2f); Shake(.25f);
            }
            if(Beat(2,3.2f)) Say("THE FLOATER: No... the ground... it holds me!");
            if(Beat(3,4.4f)) { Say(""); floaterEffects?.SetTimeScale(1); floaterPerformance.SetPresentation(BossReaction.Defeat,true); }
            // 4.4 to 8: it sinks and fades, flickering out.
            if(elapsed>=4.4f && elapsed<8f) floaterPerformance.Fade=Mathf.SmoothStep(0,.97f,(elapsed-4.4f)/3.6f);
            if(Beat(4,5.6f)) { floaterEffects?.Burst(.9f); station.PlayClack(); }
            if(Beat(5,8.0f)) { VanishFloater(); floaterEffects?.Discharge(); station.PlayBang(); Flash(Color.white,.9f); Shake(.8f); }
            // The lab is safe: every PC boots again.
            if(Beat(6,8.6f)) {
                ShowTitle("THE FLOATER DEFEATED");
                var lab=floaterLab!=null ? floaterLab.GetComponent<SchoolLab>():null;
                if(lab!=null && lab.Computers!=null) { lab.Computers.SetPowered(false,true); lab.Computers.SetPowered(true); }
            }
            // Camera: the outlet box, it jolted, it fading, then the rows of PCs coming back to life.
            if(elapsed<2.2f) Shot(box,Mathf.Lerp(-14,8,elapsed/2.2f),10,Mathf.Lerp(.6f,.5f,elapsed/2.2f),32,.55f);
            else if(elapsed<8.6f) FloaterShot(Mathf.Lerp(1.9f,1.6f,(elapsed-2.2f)/6.4f),Mathf.Lerp(-10,10,(elapsed-2.2f)/6.4f),-3,Mathf.Lerp(.55f,.4f,Mathf.SmoothStep(0,1,(elapsed-4.4f)/3.6f)));
            else if(floaterLab!=null) Shot(floaterLab.transform.TransformPoint(new Vector3(0,1.0f,2.3f)),Mathf.Lerp(-8,4,(elapsed-8.6f)/4.4f),12,Mathf.Lerp(2.7f,2.5f,(elapsed-8.6f)/4.4f),46,2.5f);
        }

        // ---------------------------------------------------------------- game over
        void FloaterGameOver()
        {
            if(Beat(0,0)) { station.Sparks.Burst(effectAt,.8f); station.PlayBang(); Flash(new Color(.9f,.08f,.04f),.55f); Shake(.5f); }
            if(Beat(1,2.0f)) { floaterPerformance?.SetPresentation(BossReaction.Laugh,true); ShowTitle("GAME OVER"); title.color=new Color(1,.28f,.22f); Say("Your HP fell below 60. The Floater wins this round."); floaterEffects?.Crackle(1.8f); }
            if(Beat(2,3.1f)) floaterEffects?.Crackle(1.5f);
            if(Beat(3,4.2f)) { floaterEffects?.Crackle(1.7f); floaterPerformance?.SetPresentation(BossReaction.Laugh,true); }
            if(elapsed<2.0f) Shot(effectAt,Mathf.Lerp(-12,12,elapsed/2),24,Mathf.Lerp(.42f,.36f,elapsed/2),30,.4f);
            else FloaterShot(Mathf.Lerp(2.3f,1.8f,(elapsed-2)/4),Mathf.Lerp(-4,8,(elapsed-2)/4),-4);
        }

        /// <summary>A shot of The Floater from in front of it, whichever way its spot faces (distance in body heights).</summary>
        void FloaterShot(float distance,float yaw,float pitch,float aim=.5f)
        {
            if(floater==null) return;
            var facing=FloaterHomeRotation*Vector3.forward;
            float front=Mathf.Atan2(-facing.x,-facing.z)*Mathf.Rad2Deg;
            var target=floaterPerformance!=null ? floaterPerformance.Home:floater.position;
            target+=Vector3.up*FloaterHeight*aim;
            Shot(target,front+yaw,pitch,distance*FloaterHeight,30,distance*FloaterHeight);
        }
    }
}
