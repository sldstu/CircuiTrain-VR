using System;
using Random=UnityEngine.Random;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Revvy's cinematics in Aling Kuryenta's house: he bursts out of the second outlet, flips
    /// across the sala and lands at his spot; at the end the correct wiring turns on him, he spins
    /// dizzy, his springs give out, his wires fly apart and he vanishes in a last discharge.
    /// </summary>
    public sealed partial class MainBoardCinematic
    {
        static readonly Color RevvyCyan=new Color(.45f,.88f,1f);
        ResidentialHouse revvyHouse;
        Transform revvy;
        RevvyPerformance revvyPerformance;
        MadameShortEffects revvyEffects;
        RevvyNoodles revvyNoodles;
        Renderer[] revvyRenderers=new Renderer[0], revvyContact;
        LODGroup revvyDetail;
        Mesh revvyContactMesh;
        Vector3 revvyScale=Vector3.one;
        bool revvyGone;
        float revvyLift, nextRevvyHit, nextRevvyFizzle;
        /// <summary>Revvy has come undone and vanished in his defeat.</summary>
        public bool RevvyGone => revvyGone;
        /// <summary>One of Revvy's cinematics is playing.</summary>
        public bool RevvyCinematic => Current==Kind.RevvyEntrance || Current==Kind.RevvyVictory || Current==Kind.RevvyGameOver;

        public void SetRevvy(ResidentialHouse house,Transform character,RevvyPerformance performance,MadameShortEffects effects,RevvyNoodles noodles)
        {
            revvyHouse=house; revvy=character; revvyPerformance=performance; revvyEffects=effects; revvyNoodles=noodles;
            if(revvy!=null) { revvyScale=revvy.localScale; revvyRenderers=revvy.GetComponentsInChildren<Renderer>(true); revvyDetail=revvy.GetComponentInChildren<LODGroup>(true); }
        }
        public void PlayRevvyEntrance(Action complete) => Begin(Kind.RevvyEntrance,complete);
        public void PlayRevvyVictory(Action complete) => Begin(Kind.RevvyVictory,complete);
        public void PlayRevvyGameOver(Vector3 lastEffect,Action complete) { effectAt=lastEffect; Begin(Kind.RevvyGameOver,complete); }

        Vector3 RevvyHome => revvyHouse!=null && revvyHouse.BossPose!=null ? revvyHouse.BossPose.position:revvy.position;
        Quaternion RevvyHomeRotation => revvyHouse!=null && revvyHouse.BossPose!=null ? revvyHouse.BossPose.rotation:revvy.rotation;
        float RevvyHeight => 1.15f*Mathf.Abs(revvyScale.y);
        HouseOutletFixture HouseFixture => station.Fixture as HouseOutletFixture;

        /// <summary>Stands him back at his place, whole and visible, for his next fight.</summary>
        public void ResetRevvy()
        {
            revvyGone=false; revvyLift=0;
            if(revvy==null) return;
            revvy.SetPositionAndRotation(RevvyHome,RevvyHomeRotation); revvy.localScale=revvyScale;
            SetRevvyVisible(true);
            if(revvyNoodles!=null) revvyNoodles.Scatter=0;
            if(revvyDetail!=null) revvyDetail.ForceLOD(-1);
        }
        void SetRevvyVisible(bool visible)
        {
            foreach(var r in revvyRenderers) if(r!=null) r.enabled=visible;
            if(revvyNoodles!=null) revvyNoodles.Visible=visible;
        }
        /// <summary>He is gone: put away, not just drawn invisible. His sparks are separate and finish on their own.</summary>
        void VanishRevvy()
        {
            SetRevvyVisible(false); revvyGone=true;
            if(revvyNoodles!=null) revvyNoodles.Scatter=1;
            if(revvy!=null) revvy.gameObject.SetActive(false);
        }
        /// <summary>A skipped entrance still leaves him standing at his spot.</summary>
        void LandRevvy() { if(revvy==null) return; revvy.SetPositionAndRotation(RevvyHome,RevvyHomeRotation); revvy.localScale=revvyScale; SetRevvyVisible(true); }

        // ---------------------------------------------------------------- entrance
        void RevvyEntrance()
        {
            var fixture=HouseFixture; if(revvy==null || fixture==null) { Finish(true); return; }
            var outB=fixture.OutletCentre('B'); var outA=fixture.OutletCentre('A');
            var wallOut=revvyHouse.WorkWall.up;
            if(Beat(0,0)) { revvy.SetPositionAndRotation(outB+wallOut*.05f,RevvyHomeRotation); revvy.localScale=revvyScale*.25f; SetRevvyVisible(false); }
            if(Beat(1,.45f)) { revvyEffects?.Crackle(1.2f); station.Sparks.Shock(outB); station.PlayZap(); }
            if(Beat(2,.95f)) { station.Sparks.Shock(outB); station.PlayZap(); Flash(RevvyCyan,.3f); Shake(.2f); }
            if(Beat(3,1.2f)) { SetRevvyVisible(true); revvyPerformance?.SetPresentation(BossReaction.Entrance,true); revvyEffects?.Burst(.8f); Flash(Color.white,.35f); }
            // 1.2 to 2.2: out of the outlet in a tucked flip, across to his spot.
            if(elapsed>=1.2f && elapsed<2.2f) Flight((elapsed-1.2f)/1f,outB+wallOut*.10f);
            if(Beat(4,2.2f)) { LandRevvy(); revvyPerformance?.Say(RevvyCue.Boing); station.PlayClack(); Shake(.35f); }
            if(Beat(5,2.6f)) { ShowTitle("REVVY"); Say("He reverses things."); revvyEffects?.Crackle(1.4f); }
            if(Beat(6,4.4f)) { ShowTitle(""); Say("He's been inside Aling Kuryenta's outlets."); revvyPerformance?.SetPresentation(BossReaction.Laugh,true); revvyEffects?.Crackle(1.6f); }
            if(Beat(7,6.1f)) { Say("Wires swapped, and a live ground. Nothing has tripped yet."); station.Sparks.Shock(outA); station.PlayZap(); Flash(RevvyCyan,.25f); }
            if(Beat(8,6.8f)) { station.Sparks.Shock(outB); station.PlayZap(); }
            if(Beat(9,7.7f)) { Say("No help this time. Make it safe, find every fault, check every outlet."); revvyPerformance?.SetPresentation(BossReaction.Laugh,true); revvyEffects?.Crackle(1.8f); Shake(.3f); }
            // Camera: the outlet he comes out of, his flight, him, the outlets he spoiled, then the wall.
            var home=RevvyHome+Vector3.up*RevvyHeight*.5f;
            if(elapsed<1.2f) Shot(outB,Mathf.Lerp(-12,0,elapsed/1.2f),10,Mathf.Lerp(.95f,.7f,elapsed/1.2f),34,.8f);
            else if(elapsed<2.6f) Shot(Vector3.Lerp(outB,home,.5f)+Vector3.up*.25f,16,12,2.5f,42,2.5f);
            else if(elapsed<6.1f) RevvyShot(Mathf.Lerp(2.3f,1.8f,(elapsed-2.6f)/3.5f),Mathf.Lerp(-12,6,(elapsed-2.6f)/3.5f),-4);
            else if(elapsed<7.7f) Shot(outA,Mathf.Lerp(-16,10,(elapsed-6.1f)/1.6f),12,.48f,32,.48f);
            else Shot(Vector3.Lerp((outA+outB)*.5f,home,.4f)+Vector3.up*.35f,Mathf.Lerp(12,20,(elapsed-7.7f)/1.8f),14,3.0f,42,3.0f);
        }
        /// <summary>His leap: a high arc from the outlet to his spot, growing to full size as he comes out, flipping once.</summary>
        void Flight(float s,Vector3 from)
        {
            s=Mathf.Clamp01(s);
            float ease=Mathf.SmoothStep(0,1,s), grow=Mathf.Lerp(.25f,1,Mathf.SmoothStep(0,1,s/.3f));
            var home=RevvyHome; var homeRotation=RevvyHomeRotation;
            var centre=Vector3.Lerp(from,home+Vector3.up*RevvyHeight*.5f,ease)+Vector3.up*.9f*Mathf.Sin(s*Mathf.PI);
            var rotation=Quaternion.AngleAxis(360*ease,homeRotation*Vector3.right)*homeRotation;
            revvy.localScale=revvyScale*grow;
            revvy.SetPositionAndRotation(centre-rotation*Vector3.up*RevvyHeight*.5f*grow,rotation);
        }

        // ---------------------------------------------------------------- defeat
        void RevvyVictory()
        {
            var fixture=HouseFixture; if(revvy==null || fixture==null) { Finish(true); return; }
            var outB=fixture.OutletCentre('B');
            if(Beat(0,0)) { SaveRevvyDetail(); Say("Every outlet reads right: line, neutral and ground where they belong."); }
            if(Beat(1,2.2f)) {
                Say(""); revvyPerformance?.SetPresentation(BossReaction.Hurt,true);
                revvyEffects?.SetTimeScale(.45f); revvyEffects?.Burst(1.4f); station.PlayZap();
                Flash(RevvyCyan,.6f); Shake(.55f); nextRevvyHit=elapsed+.45f;
            }
            if(elapsed>=2.2f && elapsed<4.4f) ConvulseRevvy(elapsed-2.2f);
            if(elapsed>=2.2f && elapsed<4.4f && elapsed>=nextRevvyHit) {
                nextRevvyHit=elapsed+Random.Range(.32f,.5f);
                revvyPerformance?.SetPresentation(BossReaction.Hurt,true);
                revvyEffects?.Burst(.75f); revvyEffects?.Crackle(1.5f);
                Flash(new Color(.85f,.97f,1f),.22f); Shake(.28f);
            }
            if(revvyNoodles!=null) revvyNoodles.Scatter=elapsed<2.2f ? 0:elapsed<4.4f ? .25f*Mathf.Abs(Mathf.Sin(elapsed*9)):Mathf.Lerp(.25f,1,Mathf.SmoothStep(0,1,(elapsed-4.4f)/4f));
            if(Beat(2,3.2f)) Say("REVVY: Nooo! Not my backwards wires!");
            if(Beat(3,4.4f)) { Say(""); revvy.SetPositionAndRotation(RevvyHome,RevvyHomeRotation); revvyEffects?.SetTimeScale(1); revvyPerformance?.SetPresentation(BossReaction.Defeat,true); }
            if(Beat(4,5.6f)) { revvyEffects?.Burst(1.1f); station.PlayClack(); Shake(.5f); nextRevvyFizzle=elapsed+.2f; }
            if(elapsed>=5.6f && elapsed<9.4f && elapsed>=nextRevvyFizzle) { nextRevvyFizzle=elapsed+Random.Range(.14f,.3f); revvyEffects?.Fizzle(); }
            if(elapsed>=8f && elapsed<9.4f) {
                float rate=Mathf.Lerp(7,30,(elapsed-8f)/1.4f);
                SetRevvyVisible(Mathf.Repeat(elapsed*rate,1f)<.55f);
                if(Beat(5,8f)) revvyEffects?.Crackle(1.6f);
                if(Beat(6,8.7f)) revvyEffects?.Crackle(1.8f);
            }
            if(Beat(7,9.4f)) { VanishRevvy(); revvyEffects?.Discharge(); station.PlayBang(); Flash(Color.white,.95f); Shake(.9f); }
            if(Beat(8,10f)) ShowTitle("REVVY DEFEATED");
            // Camera: the last outlet, him zapped, him coming undone, then the wall put right.
            if(elapsed<2.2f) Shot(outB,Mathf.Lerp(-14,8,elapsed/2.2f),10,Mathf.Lerp(.55f,.45f,elapsed/2.2f),32,.5f);
            else if(elapsed<4.4f) RevvyShot(Mathf.Lerp(1.9f,1.6f,(elapsed-2.2f)/2.2f),Mathf.Lerp(-10,10,(elapsed-2.2f)/2.2f),-4);
            else if(elapsed<9.4f) RevvyShot(Mathf.Lerp(2.0f,1.75f,(elapsed-4.4f)/5f),Mathf.Lerp(-6,8,(elapsed-4.4f)/5f),Mathf.Lerp(3,7,(elapsed-4.4f)/5f),
                Mathf.Lerp(.62f,.42f,Mathf.SmoothStep(0,1,(elapsed-5.6f)/1.4f)));
            // The wall put right: both outlets above the title, where he stood at the side.
            else Shot(Vector3.Lerp(HouseFixture.OutletCentre('A'),outB,.5f)+Vector3.down*.12f,Mathf.Lerp(-14,-6,(elapsed-9.4f)/2.2f),20,Mathf.Lerp(2.0f,2.3f,(elapsed-9.4f)/2.2f),40,2.1f);
        }
        /// <summary>The current holds him: he jerks where he stands, still facing the room.</summary>
        void ConvulseRevvy(float t)
        {
            float k=Mathf.SmoothStep(0,1,t/2.2f), h=RevvyHeight;
            var jolt=(Vector3.up*Mathf.Abs(Mathf.Sin(t*23f))*.03f*h+Random.insideUnitSphere*.006f*h)*(1f-k);
            jolt.y=Mathf.Max(0,jolt.y);
            var twitch=Quaternion.AngleAxis(Mathf.Sin(t*41f)*12f*(1f-k),Vector3.up);
            revvy.SetPositionAndRotation(RevvyHome+jolt,twitch*RevvyHomeRotation);
        }
        void SaveRevvyDetail()
        {
            revvyLift=0; revvyGone=false;
            foreach(var r in revvyRenderers) if(r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
            var levels=revvyDetail!=null ? revvyDetail.GetLODs():null;
            revvyContact=levels!=null && levels.Length>0 ? Array.FindAll(levels[0].renderers,r=>r!=null):Array.FindAll(revvyRenderers,r=>r is SkinnedMeshRenderer);
            if(revvyDetail!=null) revvyDetail.ForceLOD(0);
        }
        /// <summary>The lowest point of his body as drawn now: the full-detail mesh, skinned to this frame's pose.</summary>
        float RevvyLowest()
        {
            float lowest=float.MaxValue;
            if(revvyContact!=null) foreach(var r in revvyContact) {
                if(r is SkinnedMeshRenderer skin && skin.sharedMesh!=null) {
                    if(revvyContactMesh==null) revvyContactMesh=new Mesh { name="Revvy pose",hideFlags=HideFlags.HideAndDontSave };
                    skin.BakeMesh(revvyContactMesh,true);
                    revvyContactMesh.GetVertices(contactPoints);
                    var m=skin.transform.localToWorldMatrix;
                    foreach(var p in contactPoints) lowest=Mathf.Min(lowest,m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13);
                } else if(r!=null) lowest=Mathf.Min(lowest,r.bounds.min.y);
            }
            return lowest==float.MaxValue ? RevvyHome.y:lowest;
        }
        /// <summary>For checks: how far his lowest point is above the floor right now (negative is below).</summary>
        public float RevvyFloorGap
        {
            get {
                if(revvy==null) return 0;
                if(revvyContact==null) SaveRevvyDetail();
                return RevvyLowest()-RevvyHome.y;
            }
        }
        /// <summary>While his springs give out, nothing of him goes through the floor.</summary>
        void RevvyLateUpdate()
        {
            if(Current!=Kind.RevvyVictory || Paused || elapsed<4.4f || elapsed>=9.4f || revvy==null || revvyGone || revvyContact==null) return;
            float lift=Mathf.Max(0f,revvyLift-(RevvyLowest()-RevvyHome.y));
            revvy.position+=Vector3.up*(lift-revvyLift);
            revvyLift=lift;
        }

        // ---------------------------------------------------------------- game over
        void RevvyGameOver()
        {
            if(Beat(0,0)) { station.Sparks.Burst(effectAt,.8f); station.PlayBang(); Flash(new Color(.9f,.08f,.04f),.55f); Shake(.5f); }
            if(Beat(1,2.0f)) { revvyPerformance?.SetPresentation(BossReaction.Laugh,true); ShowTitle("GAME OVER"); title.color=new Color(1,.28f,.22f); Say("Your HP fell below 60. Revvy wins this round."); revvyEffects?.Crackle(1.8f); }
            if(Beat(2,3.1f)) revvyEffects?.Crackle(1.5f);
            if(Beat(3,4.2f)) { revvyEffects?.Crackle(1.7f); revvyPerformance?.SetPresentation(BossReaction.Laugh,true); }
            if(elapsed<2.0f) Shot(effectAt,Mathf.Lerp(-12,12,elapsed/2),24,Mathf.Lerp(.42f,.36f,elapsed/2),30,.4f);
            else RevvyShot(Mathf.Lerp(2.4f,1.8f,(elapsed-2)/4),Mathf.Lerp(-4,8,(elapsed-2)/4),-6);
        }

        /// <summary>
        /// A shot of Revvy from in front of him, whichever way his spot faces. Distance is in body
        /// heights; <paramref name="aim"/> is how high up him to look (lower as he slumps).
        /// </summary>
        void RevvyShot(float distance,float yaw,float pitch,float aim=.62f)
        {
            if(revvy==null) return;
            var facing=RevvyHomeRotation*Vector3.forward;
            float front=Mathf.Atan2(-facing.x,-facing.z)*Mathf.Rad2Deg;
            float h=RevvyHeight;
            var target=new Vector3(revvy.position.x,RevvyHome.y,revvy.position.z)+Vector3.up*h*aim;
            Shot(target,front+yaw,pitch,distance*h,30,distance*h);
        }
    }
}
