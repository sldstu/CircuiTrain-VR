using System;
using Random=UnityEngine.Random;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Archibald the Arc's cinematics in the power plant's distribution room: the room's lights
    /// flicker, an arc jumps out of the open live panel and grows into him; at the end every proved
    /// fix jolts him and he sputters out, and the room's lights come back steady. On Game Over (the
    /// arc flash itself) a white flash and he laughs. After his defeat the campaign's ending: a calm,
    /// non-graphic memory of the accident comes back, then Manong Ohmar's closing words in his garage.
    /// </summary>
    public sealed partial class MainBoardCinematic
    {
        static readonly Color ArcBlue=new Color(.62f,.82f,1f);
        ResidentialHouse archibaldRoom;
        Transform archibald;
        ArchibaldPerformance archibaldPerformance;
        MadameShortEffects archibaldEffects;
        bool archibaldGone;
        float nextArcHit, nextArcFlicker;
        /// <summary>Archibald has gone out in his defeat.</summary>
        public bool ArchibaldGone => archibaldGone;
        /// <summary>One of Archibald's cinematics is playing.</summary>
        public bool ArchibaldCinematic => Current==Kind.ArchibaldEntrance || Current==Kind.ArchibaldVictory || Current==Kind.ArchibaldGameOver;
        public bool EndingPlaying => Current==Kind.Ending;

        public void SetArchibald(ResidentialHouse room,Transform character,ArchibaldPerformance performance,MadameShortEffects effects)
        {
            archibaldRoom=room; archibald=character; archibaldPerformance=performance; archibaldEffects=effects;
        }
        public void PlayArchibaldEntrance(Action complete) => Begin(Kind.ArchibaldEntrance,complete);
        public void PlayArchibaldVictory(Action complete) => Begin(Kind.ArchibaldVictory,complete);
        public void PlayArchibaldGameOver(Vector3 lastEffect,Action complete) { effectAt=lastEffect; Begin(Kind.ArchibaldGameOver,complete); }
        public void PlayEnding(Action complete) => Begin(Kind.Ending,complete);

        PowerRoom Plant => archibaldRoom!=null ? archibaldRoom.GetComponent<PowerRoom>():null;
        Vector3 ArchibaldHome => archibaldRoom!=null && archibaldRoom.BossPose!=null ? archibaldRoom.BossPose.position:archibald.position;
        Quaternion ArchibaldHomeRotation => archibaldRoom!=null && archibaldRoom.BossPose!=null ? archibaldRoom.BossPose.rotation:archibald.rotation;
        const float ArchibaldHeight=1.9f;

        /// <summary>Puts him back on his spot, whole and visible, for his next fight.</summary>
        public void ResetArchibald()
        {
            archibaldGone=false;
            if(archibald==null || archibaldPerformance==null) return;
            archibaldPerformance.SetHome(ArchibaldHome,ArchibaldHomeRotation); archibaldPerformance.Fade=0; archibaldPerformance.Grow=1; archibaldPerformance.Visible=true;
        }
        void LandArchibald()
        {
            if(archibaldPerformance==null) return;
            archibaldPerformance.SetHome(ArchibaldHome,ArchibaldHomeRotation); archibaldPerformance.Fade=0; archibaldPerformance.Grow=1; archibaldPerformance.Visible=true;
        }
        /// <summary>He is gone: put away, not just drawn invisible. His sparks are separate and finish on their own.</summary>
        void VanishArchibald()
        {
            archibaldGone=true;
            if(archibaldPerformance!=null) archibaldPerformance.Visible=false;
            if(archibald!=null) archibald.gameObject.SetActive(false);
        }
        /// <summary>The room's lights flicker while he is near (null: leave them as the circuit has them).</summary>
        void Flicker(bool on) { var plant=Plant; if(plant!=null) plant.ShowLights(on); }

        // ---------------------------------------------------------------- entrance
        void ArchibaldEntrance()
        {
            var fixture=HouseFixture; if(archibald==null || fixture==null || archibaldPerformance==null || archibaldRoom==null) { Finish(true); return; }
            var panel=fixture.PanelCentre;
            if(Beat(0,0)) {
                archibaldPerformance.SetHome(ArchibaldHome,ArchibaldHomeRotation); archibaldPerformance.Visible=true; archibaldPerformance.Grow=0; archibaldPerformance.Fade=0;
                var board=station.State?.Board; if(board!=null) station.ShowCurrent(board,null,0,false);
                nextArcFlicker=0;
            }
            // 0 to 2: the open, live panel crackles and the room's lights flicker.
            if(elapsed<2.2f && elapsed>=nextArcFlicker) { nextArcFlicker=elapsed+Random.Range(.06f,.18f); Flicker(Random.value>.4f); }
            if(Beat(1,.8f)) { station.Sparks.Shock(panel); station.PlayZap(); Flash(ArcBlue,.25f); }
            if(Beat(2,1.6f)) { station.Sparks.Shock(panel+Vector3.up*.1f); station.PlayZap(); }
            // 2.2: the arc jumps out of the panel to his spot and he grows out of it.
            if(Beat(3,2.2f)) {
                Flicker(true); station.HideCurrent(); station.Sparks.Burst(ArchibaldHome+Vector3.up*.9f,.9f); station.PlayBang();
                Flash(Color.white,.7f); Shake(.4f); archibaldPerformance.SetPresentation(BossReaction.Entrance,true); archibaldEffects?.Crackle(1.6f);
            }
            if(elapsed>=2.2f && elapsed<3.6f) archibaldPerformance.Grow=Mathf.SmoothStep(0,1,(elapsed-2.2f)/1.4f);
            if(Beat(4,3.6f)) { LandArchibald(); archibaldEffects?.Burst(.8f); }
            if(Beat(5,4.2f)) { ShowTitle("ARCHIBALD THE ARC"); Say("He is what happens when someone works inside a live panel."); archibaldEffects?.Crackle(1.5f); }
            if(Beat(6,6.4f)) { ShowTitle(""); Say("He brought every trick you have beaten: a short, a swap, a loose bond, an overload, and a breaker that never trips."); archibaldPerformance.SetPresentation(BossReaction.Laugh,true); archibaldEffects?.Crackle(1.6f); }
            if(Beat(7,9.0f)) { Say("The panel is open and live. One touch inside it and he wins. Off, lock, prove it dead."); archibaldPerformance.SetPresentation(BossReaction.Laugh,true); Shake(.2f); }
            // Camera: the open panel crackling, his arc out of it, him, then the room and the panel together.
            if(elapsed<2.2f) Shot(panel,Mathf.Lerp(-10,4,elapsed/2.2f),6,Mathf.Lerp(1.1f,.9f,elapsed/2.2f),34,.95f);
            else if(elapsed<4.2f) Shot(Vector3.Lerp(panel,ArchibaldHome+Vector3.up*1f,.6f),Mathf.Lerp(20,12,(elapsed-2.2f)/2f),6,3.2f,52,3.2f);
            else if(elapsed<9.0f) ArchibaldShot(Mathf.Lerp(2.0f,1.6f,(elapsed-4.2f)/4.8f),Mathf.Lerp(-10,8,(elapsed-4.2f)/4.8f),-2);
            else Shot(archibaldRoom.transform.TransformPoint(new Vector3(-.3f,1.8f,2.2f)),Mathf.Lerp(-6,4,(elapsed-9f)/2.2f),8,3.2f,50,3.2f);
        }

        // ---------------------------------------------------------------- defeat
        void ArchibaldVictory()
        {
            var fixture=HouseFixture; if(archibald==null || fixture==null || archibaldPerformance==null) { Finish(true); return; }
            if(Beat(0,0)) {
                Say("Both circuits on the right breaker, under their 20 A, bonded and proved. The panel is shut and safe.");
                var board=station.State?.Board; if(board!=null) station.ShowCurrent(board,null,0,false);
            }
            if(Beat(1,2.6f)) {
                Say(""); station.HideCurrent(); archibaldPerformance.SetPresentation(BossReaction.Hurt,true);
                archibaldEffects?.SetTimeScale(.5f); archibaldEffects?.Burst(1.2f); station.PlayZap();
                Flash(ArcBlue,.5f); Shake(.45f); nextArcHit=elapsed+.4f;
            }
            if(elapsed>=2.6f && elapsed<4.8f && elapsed>=nextArcHit) {
                nextArcHit=elapsed+Random.Range(.3f,.45f);
                archibaldPerformance.SetPresentation(BossReaction.Hurt,true);
                archibaldEffects?.Burst(.7f); archibaldEffects?.Crackle(1.4f);
                Flash(new Color(.85f,.92f,1f),.2f); Shake(.25f); Flicker(Random.value>.5f);
            }
            if(Beat(2,3.6f)) Say("ARCHIBALD: No live panel... no arc... nothing to... hold... on to...");
            if(Beat(3,4.8f)) { Say(""); Flicker(true); archibaldEffects?.SetTimeScale(1); archibaldPerformance.SetPresentation(BossReaction.Defeat,true); }
            // 4.8 to 8.4: he sputters and goes out.
            if(elapsed>=4.8f && elapsed<8.4f) archibaldPerformance.Fade=Mathf.SmoothStep(0,1,(elapsed-4.8f)/3.6f);
            if(Beat(4,6.2f)) { archibaldEffects?.Burst(.9f); station.PlayClack(); }
            if(Beat(5,8.4f)) { VanishArchibald(); archibaldEffects?.Discharge(); station.PlayBang(); Flash(Color.white,.9f); Shake(.8f); }
            if(Beat(6,9.0f)) { ShowTitle("ARCHIBALD THE ARC DEFEATED"); Flicker(false); }
            if(Beat(7,9.5f)) { Flicker(true); station.PlayClack(); }
            if(elapsed<2.6f) Shot(fixture.PanelCentre,Mathf.Lerp(-12,6,elapsed/2.6f),6,1.0f,34,.95f);
            else if(elapsed<9.0f) ArchibaldShot(Mathf.Lerp(1.9f,1.5f,(elapsed-2.6f)/6.4f),Mathf.Lerp(-10,10,(elapsed-2.6f)/6.4f),-3,Mathf.Lerp(.55f,.25f,Mathf.SmoothStep(0,1,(elapsed-4.8f)/3.6f)));
            else if(archibaldRoom!=null) Shot(archibaldRoom.transform.TransformPoint(new Vector3(-.4f,1.8f,2.4f)),Mathf.Lerp(-8,4,(elapsed-9f)/3.6f),8,Mathf.Lerp(3.4f,3.1f,(elapsed-9f)/3.6f),50,3.1f);
        }

        // ---------------------------------------------------------------- game over: the arc flash
        void ArchibaldGameOver()
        {
            if(Beat(0,0)) { station.Sparks.Burst(effectAt,1.1f); station.PlayBang(); Flash(Color.white,1f); Shake(.7f); Flicker(false); }
            if(Beat(1,.9f)) Flash(ArcBlue,.6f);
            if(Beat(2,2.2f)) {
                Flicker(true); archibaldPerformance?.SetPresentation(BossReaction.Laugh,true); ShowTitle("GAME OVER"); title.color=new Color(1,.28f,.22f);
                Say("You worked inside the live panel. That is how the accident happened. Archibald wins this round."); archibaldEffects?.Crackle(1.8f);
            }
            if(Beat(3,3.6f)) archibaldEffects?.Crackle(1.5f);
            if(Beat(4,4.8f)) { archibaldEffects?.Crackle(1.7f); archibaldPerformance?.SetPresentation(BossReaction.Laugh,true); }
            if(elapsed<2.2f) Shot(effectAt,Mathf.Lerp(-10,10,elapsed/2.2f),10,Mathf.Lerp(.6f,.5f,elapsed/2.2f),34,.55f);
            else ArchibaldShot(Mathf.Lerp(2.2f,1.8f,(elapsed-2.2f)/4.8f),Mathf.Lerp(-4,8,(elapsed-2.2f)/4.8f),-4);
        }

        /// <summary>A shot of Archibald from in front of him, whichever way his spot faces (distance in body heights).</summary>
        void ArchibaldShot(float distance,float yaw,float pitch,float aim=.55f)
        {
            if(archibald==null) return;
            var facing=ArchibaldHomeRotation*Vector3.forward;
            float front=Mathf.Atan2(-facing.x,-facing.z)*Mathf.Rad2Deg;
            var target=(archibaldPerformance!=null ? archibaldPerformance.Home:archibald.position)+Vector3.up*ArchibaldHeight*aim;
            Shot(target,front+yaw,pitch,distance*ArchibaldHeight,30,distance*ArchibaldHeight);
        }

        // ---------------------------------------------------------------- the ending
        /// <summary>
        /// The campaign's end, calm and non-graphic: the shut, safe panel; a white fade into the memory
        /// (the same room a year ago, the panel open and live, a hand reaching in, a white flash); then
        /// Manong Ohmar in his garage, where it all started, and the campaign is complete.
        /// </summary>
        void Ending()
        {
            var fixture=HouseFixture;
            var ohmar=transform.Find("Manong Ohmar");
            var ohmarTalk=ohmar!=null ? ohmar.GetComponentInChildren<Animator>():null;
            if(Beat(0,0)) { Say("The panel is shut, labelled and safe."); }
            if(Beat(1,3.0f)) { Flash(Color.white,1f); Say(""); }
            if(Beat(2,3.8f)) {
                // The memory: the same panel, open and live, a year ago.
                if(fixture!=null) station.ShowOverride(BoardScenarios.Start(BoardScenario.Archibald),0);
                Say("A memory comes back. This room, a year ago. The same panel, open and live.");
            }
            if(Beat(3,7.4f)) Say("No lock on the main. No meter. Just a quick fix, \"it will only take a minute\".");
            if(Beat(4,10.6f)) { Flash(Color.white,1f); station.PlayZap(); Say(""); }
            if(Beat(5,11.6f)) { Flash(Color.white,.9f); station.ClearOverride(); Say("Then nothing... until a garage, and a voice you did not know yet."); }
            if(Beat(6,15.4f)) { Flash(Color.white,.6f); if(ohmarTalk!=null && ohmarTalk.runtimeAnimatorController!=null) ohmarTalk.SetBool("Talk",true);
                Say("OHMAR: So now you remember. That is why I started you on the tools, one at a time."); }
            if(Beat(7,20.2f)) Say("OHMAR: Off. Lock. Prove it dead. Test before power. Every time, for every job. You are an electrician now.");
            if(Beat(8,25.0f)) { if(ohmarTalk!=null && ohmarTalk.runtimeAnimatorController!=null) ohmarTalk.SetBool("Talk",false); Say(""); ShowTitle("CAMPAIGN COMPLETE"); title.color=new Color(.55f,1f,.65f); }
            // Camera: the shut panel; the memory, close on the open panel; Ohmar at his bench.
            if(elapsed<3.8f || fixture==null) { if(fixture!=null) Shot(fixture.PanelCentre,Mathf.Lerp(-8,4,elapsed/3.8f),6,Mathf.Lerp(1.3f,1.0f,elapsed/3.8f),34,1.0f); }
            else if(elapsed<11.6f) Shot(fixture.PanelCentre,Mathf.Lerp(10,-6,(elapsed-3.8f)/7.8f),8,Mathf.Lerp(.95f,.6f,(elapsed-3.8f)/7.8f),32,.6f);
            else if(elapsed<15.4f) Shot(fixture.PanelCentre+Vector3.up*.3f,0,-20,1.6f,60,1.6f);
            else if(ohmar!=null) {
                float s=(elapsed-15.4f)/12.6f;
                var face=ohmar.position+Vector3.up*1.45f;
                var facing=ohmar.forward;
                float front=Mathf.Atan2(-facing.x,-facing.z)*Mathf.Rad2Deg;
                Shot(face,front+Mathf.Lerp(-14,10,s),4,Mathf.Lerp(1.6f,2.4f,s),36,Mathf.Lerp(1.6f,2.4f,s));
            }
        }
    }
}
