using System;
using System.Collections.Generic;
using CircuiTrain.Tutorial;
using Random=UnityEngine.Random;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Letterboxed cinematics for Location 1's wiring board. While one plays, the HUD is hidden,
    /// input is blocked, and the camera follows authored shots with depth of field and slow motion.
    /// Presentation only: a cinematic never records evidence. Its callback does that afterwards.
    /// </summary>
    [DefaultExecutionOrder(45)]
    public sealed partial class MainBoardCinematic : MonoBehaviour
    {
        public enum Kind { None, ShortDemo, Entrance, Victory, GameOver, RevvyEntrance, RevvyVictory, RevvyGameOver, FloaterEntrance, FloaterVictory, FloaterGameOver,
            OverloadEntrance, OverloadVictory, OverloadGameOver, ArchibaldEntrance, ArchibaldVictory, ArchibaldGameOver, Ending }
        MainBoardStation station;
        Camera view;
        FocusRig rig;
        MainOperationCamera operation;
        MainToolPractice practice;
        Transform boss;
        MadameShortPerformance bossPerformance;
        Action finished;
        Canvas canvas;
        RectTransform topBar,bottomBar;
        Text caption,title;
        Image flash;
        Volume volume;
        DepthOfField depth;
        UniversalAdditionalCameraData cameraData;
        bool priorPostProcessing;
        float elapsed,homeField,bars,flashAlpha;
        Color flashColor=Color.white;
        int beat;
        bool revenge;
        Vector3 effectAt;
        MadameShortEffects bossEffects;
        HoldToSkip skip;
        Renderer[] bossRenderers;
        Vector3 bossHome;
        Quaternion bossHomeRotation;
        bool bossPoseSaved, bossGone;
        float shake, nextFizzle, nextBlow;
        public bool Active => Current!=Kind.None;
        public Kind Current { get; private set; }
        public float Elapsed => elapsed;
        public string Caption => caption!=null ? caption.text:"";
        public string Title => title!=null ? title.text:"";
        public float Length => Current switch {
            Kind.ShortDemo => 27.5f, Kind.Entrance => 8.5f, Kind.Victory => 11.6f, Kind.GameOver => 6,
            Kind.RevvyEntrance => 9.6f, Kind.RevvyVictory => 11.6f, Kind.RevvyGameOver => 6,
            Kind.FloaterEntrance => 10.2f, Kind.FloaterVictory => 13.2f, Kind.FloaterGameOver => 6,
            Kind.OverloadEntrance => 11.2f, Kind.OverloadVictory => 13.0f, Kind.OverloadGameOver => 6,
            Kind.ArchibaldEntrance => 11.4f, Kind.ArchibaldVictory => 13.0f, Kind.ArchibaldGameOver => 7, Kind.Ending => 28.5f, _ => 0 };
        /// <summary>Every cinematic can be skipped once the mission has been played before; the experience decides.</summary>
        public bool Skippable => Active && SkipAllowed;
        /// <summary>Set by the experience: true only when this learner has played the mission before.</summary>
        public bool SkipAllowed { get; set; }
        /// <summary>The pause menu is open: the cinematic holds its frame.</summary>
        public bool Paused { get; set; }
        /// <summary>True while the hold-to-skip chip is on screen.</summary>
        public bool SkipPromptVisible => skip!=null && skip.Visible;
        /// <summary>Madame Short has fallen and vanished in her defeat.</summary>
        public bool BossGone => bossGone;

        public void Initialize(MainBoardStation board,Camera camera,FocusRig focus,MainOperationCamera framing,MainToolPractice tools,Transform character,MadameShortPerformance performance)
        {
            station=board; view=camera; rig=focus; operation=framing; practice=tools; boss=character; bossPerformance=performance;
            cameraData=view.GetComponent<UniversalAdditionalCameraData>();
            BuildOverlay(); BuildDepthOfField(); ExtendRoom();
        }

        /// <summary>
        /// The workshop is a set open at the front. Cinematic cameras stand out there, so the
        /// floor, ceiling and side walls are continued past the open front: a shot never shows
        /// where the room stops. Copies only, without colliders; the authored room is untouched.
        /// </summary>
        void ExtendRoom()
        {
            var room=transform.Find("Env_Greybox_ToolWorkshop");
            if(room==null) return;
            foreach(var name in new[]{"Floor","Ceiling","Wall_Left","Wall_Right"}) {
                var part=room.Find(name);
                if(part==null || room.Find(name+" (front)")!=null) continue;
                var shape=part.GetComponentInChildren<Renderer>();
                if(shape==null) continue;
                float depth=shape.bounds.size.z;
                if(depth<.5f) continue;
                var copy=Instantiate(part.gameObject,part.parent);
                copy.name=name+" (front)";
                copy.transform.position=part.position+Vector3.back*depth;
                foreach(var collider in copy.GetComponentsInChildren<Collider>()) Destroy(collider);
            }
            var floor=room.Find("Floor")?.GetComponentInChildren<Renderer>();
            if(floor!=null) { floorY=floor.bounds.max.y; floorKnown=true; }
        }

        /// <summary>Her sparks and arcs, for the entrance, her laugh and her defeat.</summary>
        public void SetBossEffects(MadameShortEffects effects) { bossEffects=effects; }
        public void PlayShortDemo(Action complete) => Begin(Kind.ShortDemo,complete);
        public void PlayEntrance(bool revengeMission,Action complete) { revenge=revengeMission; Begin(Kind.Entrance,complete); }
        public void PlayVictory(Action complete) => Begin(Kind.Victory,complete);
        public void PlayGameOver(Vector3 lastEffect,Action complete) { effectAt=lastEffect; Begin(Kind.GameOver,complete); }
        void Begin(Kind kind,Action complete)
        {
            if(Active) Finish(false);
            Current=kind; finished=complete; elapsed=0; beat=-1; bars=0; flashAlpha=0; shake=0; SkipAllowed=false; Paused=false;
            caption.text=""; title.text="";
            VoiceOver.BeginCinematic();
            if(kind==Kind.Victory) SaveBossPose();
            if(kind==Kind.RevvyVictory) SaveRevvyDetail();
            homeField=view.fieldOfView;
            station.CinematicOwned=true; practice.CinematicInputBlocked=true; operation.CinematicOwned=true; rig.SuspendFraming(true);
            if(cameraData!=null) { priorPostProcessing=cameraData.renderPostProcessing; cameraData.renderPostProcessing=true; }
            canvas.gameObject.SetActive(true);
        }
        public void Skip() { if(Skippable) Finish(true); }
        /// <summary>Stands Madame Short back up where she was, visible, for her next fight.</summary>
        public void ResetBossPose()
        {
            bossGone=false;
            if(boss==null || !bossPoseSaved) return;
            boss.SetPositionAndRotation(bossHome,bossHomeRotation);
            if(bossRenderers!=null) foreach(var r in bossRenderers) if(r!=null) r.enabled=true;
            ReleaseDetail();
        }
        void SaveBossPose()
        {
            if(boss==null) return;
            if(!bossPoseSaved) { bossHome=boss.position; bossHomeRotation=boss.rotation; bossPoseSaved=true; }
            else boss.SetPositionAndRotation(bossHome,bossHomeRotation);
            bossRenderers=boss.GetComponentsInChildren<Renderer>(true);
            foreach(var r in bossRenderers) if(r!=null) r.enabled=true;
            // Her bounds must follow the actual pose so she can be laid on the floor exactly. She has
            // several levels of detail; the defeat shows and measures the full-detail one only.
            foreach(var r in bossRenderers) if(r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
            bossDetail=boss.GetComponentInChildren<LODGroup>(true);
            var levels=bossDetail!=null ? bossDetail.GetLODs():null;
            contactRenderers=levels!=null && levels.Length>0 ? System.Array.FindAll(levels[0].renderers,r=>r!=null)
                : System.Array.FindAll(bossRenderers,r=>r is SkinnedMeshRenderer);
            if(contactRenderers.Length==0) contactRenderers=bossRenderers;
            if(bossDetail!=null) bossDetail.ForceLOD(0);
            bossGone=false;
            bossSize=BossBounds().size;
            fallLift=0;
            if(!floorKnown) floorY=bossHome.y;
        }
        Vector3 bossSize=Vector3.one;
        float floorY, fallLift;
        bool floorKnown;
        LODGroup bossDetail;
        Renderer[] contactRenderers;
        Mesh contactMesh;
        readonly List<Vector3> contactPoints=new List<Vector3>();
        /// <summary>
        /// The lowest point of her body as drawn: the full-detail mesh, skinned to this frame's
        /// pose. A skinned mesh's bounds are only a loose box around its bones, which left her
        /// lying on air, so this reads the posed vertices themselves.
        /// </summary>
        float LowestPoint()
        {
            float lowest=float.MaxValue;
            if(contactRenderers!=null) foreach(var r in contactRenderers) {
                if(r==null) continue;
                if(r is SkinnedMeshRenderer skin && skin.sharedMesh!=null) {
                    if(contactMesh==null) contactMesh=new Mesh { name="Madame Short pose",hideFlags=HideFlags.HideAndDontSave };
                    skin.BakeMesh(contactMesh,true);
                    contactMesh.GetVertices(contactPoints);
                    if(contactPoints.Count>0) {
                        var m=skin.transform.localToWorldMatrix;
                        foreach(var p in contactPoints) lowest=Mathf.Min(lowest,m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13);
                        continue;
                    }
                }
                lowest=Mathf.Min(lowest,r.bounds.min.y);
            }
            return lowest==float.MaxValue ? floorY:lowest;
        }
        /// <summary>
        /// After her animation has posed her for this frame: while she falls and lies on the floor,
        /// her lowest point rests exactly on it. She is never pushed below where she stood.
        /// </summary>
        void LateUpdate()
        {
            RevvyLateUpdate();
            if(Current!=Kind.Victory || Paused || elapsed<4.4f || elapsed>=9.4f || boss==null || !bossPoseSaved || bossGone) return;
            if(contactRenderers==null || contactRenderers.Length==0 || contactRenderers[0]==null || !contactRenderers[0].enabled) return;
            float lift=Mathf.Max(0f,fallLift-(LowestPoint()-floorY));
            boss.position+=Vector3.up*(lift-fallLift);
            fallLift=lift;
        }
        void ReleaseDetail() { if(bossDetail!=null) bossDetail.ForceLOD(-1); }
        public void Stop() { if(Active) Finish(false); }
        void Finish(bool callback)
        {
            var kind=Current; var done=finished; finished=null; Current=Kind.None;
            VoiceOver.EndCinematic();
            station.ClearOverride(); station.Sparks.SetTimeScale(1); station.HideCurrent(); station.CinematicOwned=false; station.ResumeCamera();
            bossEffects?.SetTimeScale(1);
            // A skipped defeat still ends with her gone.
            if(kind==Kind.Victory && callback) Vanish();
            if(kind==Kind.Victory) ReleaseDetail();
            // A skipped entrance still lands him; a skipped defeat still ends with him gone.
            if(kind==Kind.RevvyEntrance) LandRevvy();
            if(kind==Kind.RevvyVictory && callback) VanishRevvy();
            if(kind==Kind.RevvyVictory && revvyDetail!=null) revvyDetail.ForceLOD(-1);
            if(kind==Kind.RevvyEntrance || kind==Kind.RevvyVictory || kind==Kind.RevvyGameOver) revvyEffects?.SetTimeScale(1);
            // A skipped entrance still leaves The Floater at its spot; a skipped defeat still ends with it gone.
            if(kind==Kind.FloaterEntrance) LandFloater();
            if(kind==Kind.FloaterVictory && callback) VanishFloater();
            if(kind==Kind.FloaterEntrance || kind==Kind.FloaterVictory || kind==Kind.FloaterGameOver) floaterEffects?.SetTimeScale(1);
            // A skipped entrance still leaves Lord Overload on his spot; a skipped defeat still ends with him gone.
            if(kind==Kind.OverloadEntrance) LandOverload();
            if(kind==Kind.OverloadVictory && callback) VanishOverload();
            if(kind==Kind.OverloadEntrance || kind==Kind.OverloadVictory || kind==Kind.OverloadGameOver) { overloadEffects?.SetTimeScale(1); Bay?.ShowRow(true); }
            // A skipped entrance still leaves Archibald on his spot; a skipped defeat still ends with him gone.
            if(kind==Kind.ArchibaldEntrance) LandArchibald();
            if(kind==Kind.ArchibaldVictory && callback) VanishArchibald();
            if(kind==Kind.ArchibaldEntrance || kind==Kind.ArchibaldVictory || kind==Kind.ArchibaldGameOver || kind==Kind.Ending) { archibaldEffects?.SetTimeScale(1); Plant?.ShowLights(true); }
            practice.CinematicInputBlocked=false; operation.CinematicOwned=false;
            if(!station.OwnsCamera) rig.SuspendFraming(false);
            view.fieldOfView=homeField;
            if(cameraData!=null) cameraData.renderPostProcessing=priorPostProcessing;
            volume.weight=0; canvas.gameObject.SetActive(false);
            if(kind==Kind.ShortDemo) station.ResetPresentation();
            if(callback) done?.Invoke();
        }
        void OnDisable() { if(Active) Finish(false); }

        void Update()
        {
            if(!Active || Paused) { if(skip!=null && !Active) skip.Tick(false); return; }
            if(skip!=null && skip.Tick(SkipAllowed && elapsed>.4f)) { Skip(); return; }
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            shake=Mathf.MoveTowards(shake,0,dt*1.8f);
            elapsed+=dt;
            bars=Mathf.MoveTowards(bars,elapsed>Length-.45f ? 0:1,dt*2.6f);
            float barHeight=.115f*Mathf.SmoothStep(0,1,bars);
            topBar.anchorMin=new Vector2(0,1-barHeight); bottomBar.anchorMax=new Vector2(1,barHeight);
            flashAlpha=Mathf.MoveTowards(flashAlpha,0,dt*2.2f);
            flash.color=new Color(flashColor.r,flashColor.g,flashColor.b,flashAlpha);
            volume.weight=Mathf.MoveTowards(volume.weight,bars>.5f ? 1:0,dt*2);
            switch(Current) {
                case Kind.ShortDemo: ShortDemo(); break;
                case Kind.Entrance: Entrance(); break;
                case Kind.Victory: Victory(); break;
                case Kind.GameOver: GameOver(); break;
                case Kind.RevvyEntrance: RevvyEntrance(); break;
                case Kind.RevvyVictory: RevvyVictory(); break;
                case Kind.RevvyGameOver: RevvyGameOver(); break;
                case Kind.FloaterEntrance: FloaterEntrance(); break;
                case Kind.FloaterVictory: FloaterVictory(); break;
                case Kind.FloaterGameOver: FloaterGameOver(); break;
                case Kind.OverloadEntrance: OverloadEntrance(); break;
                case Kind.OverloadVictory: OverloadVictory(); break;
                case Kind.OverloadGameOver: OverloadGameOver(); break;
                case Kind.ArchibaldEntrance: ArchibaldEntrance(); break;
                case Kind.ArchibaldVictory: ArchibaldVictory(); break;
                case Kind.ArchibaldGameOver: ArchibaldGameOver(); break;
                case Kind.Ending: Ending(); break;
            }
            if(Active && elapsed>=Length) Finish(true);
        }
        /// <summary>
        /// True once, when the clock reaches <paramref name="at"/>. While a voice line is still being spoken the
        /// clock waits at that moment, so every line is heard to its end before the next caption.
        /// </summary>
        bool Beat(int index,float at)
        {
            if(beat>=index || elapsed<at) return false;
            if(at>0 && VoiceOver.Holding) { elapsed=at-.001f; return false; }
            beat=index; return true;
        }

        // ---------------------------------------------------------------- Ohmar's short-circuit demonstration
        void ShortDemo()
        {
            var board=station.Board;
            var holder=(board.TerminalPosition(BoardPoint.LampL)+board.TerminalPosition(BoardPoint.LampN))*.5f;
            var bridge=station.ShortSitePosition(BoardPoint.LampL);
            var right=WiringBoard.Completed().Power(BreakerState.On,true);
            var careless=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true);
            if(Beat(0,0)) {
                station.ShowOverride(right,1); station.ShowCurrent(right,null,0,false);
                Say("OHMAR: First, the right way. The current goes out on red, through the switch and the lamp, and back on white.");
            }
            if(Beat(1,5.2f)) { station.HideCurrent(); station.ShowOverride(WiringBoard.Completed().Power(BreakerState.Off,true),0); station.PlayClack(); Say("Now watch what one careless strip does. He switches the breaker off and redoes the lamp holder's L wire."); }
            if(Beat(2,7.0f)) station.ShowOverride(WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Good,WireWrap.Clockwise,true,false).Power(BreakerState.Off,true),0);
            if(Beat(3,7.8f)) station.ShowOverride(WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Good,WireWrap.None,false,false).Power(BreakerState.Off,true),0);
            if(Beat(4,8.5f)) Say("He strips far too much insulation off...");
            if(elapsed>=8.5f && elapsed<10.2f) board.PreviewStrip(BoardPoint.LampL,Mathf.Lerp(.45f,1f,Mathf.SmoothStep(0,1,(elapsed-8.5f)/1.5f)));
            if(Beat(5,10.2f)) { board.PreviewStrip(BoardPoint.LampL,-1); station.ShowOverride(WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.None,false,false).Power(BreakerState.Off,true),0); }
            if(Beat(6,10.7f)) { station.ShowOverride(WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,false).Power(BreakerState.Off,true),0); Say("...and the extra bare copper now touches the N screw."); }
            if(elapsed>=10.9f && elapsed<11.9f) board.SetScrew(BoardPoint.LampL,Mathf.Lerp(0,360,(elapsed-10.9f)),1-(elapsed-10.9f));
            if(Beat(7,11.9f)) station.ShowOverride(careless.Copy().Power(BreakerState.Off,true),0);
            if(Beat(8,12.6f)) Say("He skips the test and switches on...");
            if(Beat(9,13.3f)) {
                var on=careless.Copy().Power(BreakerState.On,true);
                station.ShowOverride(on,0); station.ShowCurrent(on,null,0,false);
                station.PlayClack();
            }
            if(Beat(10,13.55f)) {
                station.Sparks.SetTimeScale(.22f); station.CurrentView.TimeScale=.22f;
                station.Sparks.Burst(bridge,1.5f); station.Sparks.Scorch(bridge+Vector3.down*.003f,.024f);
                station.PlayBang(); station.Shake(.5f,.006f); Flash(new Color(1,.92f,.75f),.85f);
                Say("SHORT CIRCUIT! The current skips the lamp and rushes through the bare copper.");
            }
            if(Beat(11,15.2f)) { station.Sparks.SetTimeScale(1); station.CurrentView.TimeScale=1; }
            if(Beat(12,16.0f)) {
                station.HideCurrent(); station.ShowOverride(careless.Copy().Power(BreakerState.Tripped,true),0);
                station.PlayClack(); Say("The breaker trips and the current stops. That's its job: it saves the wire from overheating.");
            }
            if(Beat(13,18.6f)) {
                // Look again, slowly: the same moment, with the current drawn.
                station.ShowOverride(careless.Copy().Power(BreakerState.On,true),0); station.ShowCurrent(careless.Copy().Power(BreakerState.On,true),null,0,false);
                station.CurrentView.TimeScale=.35f;
                Say("Look again, slowly. The lamp is skipped, so nothing holds the current back: it rushes, heats the wire and sparks.");
            }
            if(Beat(14,22.0f)) {
                station.CurrentView.TimeScale=1; station.ShowOverride(right,1); station.ShowCurrent(right,null,0,false);
                Say("The right way, through the lamp: the lamp holds the current to a small, safe flow.");
            }
            if(Beat(15,24.6f)) { station.HideCurrent(); station.ShowOverride(careless.Copy().Power(BreakerState.Tripped,true),0); Say("Never switch on before you test. Your turn: make it safe and fix it."); }
            // Camera: wide on the whole loop, panel, macro orbit, switch-on, slow-motion macro, panel,
            // the short again from a little wider, the whole loop the right way, wide.
            if(elapsed<5.2f) Shot(board.transform.position+new Vector3(-.04f,.10f,.14f),-8+4*elapsed/5.2f,40,Mathf.Lerp(1.6f,1.4f,elapsed/5.2f),36,1.4f);
            else if(elapsed<7.0f) Shot(board.SupplyPanel.position,6,10,.55f,34,.55f);
            else if(elapsed<12.6f) Shot(holder+Vector3.up*.006f,Mathf.Lerp(-28,22,(elapsed-7)/5.6f),46,Mathf.Lerp(.26f,.21f,(elapsed-7)/5.6f),30,.21f);
            else if(elapsed<13.5f) Shot(board.SupplyPanel.position,0,8,.48f,32,.48f);
            else if(elapsed<16.0f) Shot(bridge,Mathf.Lerp(-10,10,(elapsed-13.5f)/2.5f),34,Mathf.Lerp(.17f,.14f,(elapsed-13.5f)/2.5f),28,.15f);
            else if(elapsed<18.6f) Shot(board.SupplyPanel.position,-6,10,.50f,32,.50f);
            else if(elapsed<22.0f) Shot(Vector3.Lerp(board.TerminalPosition(BoardPoint.SwOut),holder,.6f),Mathf.Lerp(-14,8,(elapsed-18.6f)/3.4f),52,.42f,32,.42f);
            else if(elapsed<24.6f) Shot(board.transform.position+new Vector3(-.04f,.10f,.14f),-4,46,1.45f,36,1.45f);
            else Shot(board.transform.position+new Vector3(-.04f,.10f,.14f),6,40,Mathf.Lerp(1.3f,1.45f,(elapsed-24.6f)/2.9f),36,1.35f);
        }

        // ---------------------------------------------------------------- Madame Short
        void Entrance()
        {
            var board=station.Board;
            var fault=revenge ? board.TerminalPosition(BoardPoint.OutL):station.ShortSitePosition(BoardPoint.LampL);
            if(Beat(0,0)) { bossPerformance?.SetPresentation(BossReaction.Entrance,true); ShowTitle(revenge ? "MADAME SHORT'S REVENGE":"MADAME SHORT"); Say("She lives in bad connections."); bossEffects?.Crackle(1.6f); Flash(new Color(.7f,.45f,1f),.35f); }
            if(Beat(1,1.4f)) bossEffects?.Crackle(1.3f);
            if(Beat(2,3.1f)) { ShowTitle(""); Say(revenge ? "This time she hid more than one fault.":"She's been at the trainer board."); station.Sparks.Shock(fault); station.PlayZap(); }
            if(Beat(3,4.6f) && revenge) { var second=station.ShortSitePosition(BoardPoint.LampN); station.Sparks.Shock(second); }
            if(Beat(4,6.0f)) { Say("No help this time. Make it safe. Fix it. Light the lamp."); bossPerformance?.SetPresentation(BossReaction.Laugh,true); bossEffects?.Crackle(1.8f); Shake(.3f); }
            if(elapsed<3.1f) BossShot(Mathf.Lerp(2.6f,1.7f,elapsed/3.1f),Mathf.Lerp(-14,4,elapsed/3.1f),-4);
            else if(elapsed<6.0f) Shot(fault,Mathf.Lerp(-18,12,(elapsed-3.1f)/2.9f),40,.24f,30,.24f);
            else WideWithBoss((elapsed-6)/2.5f);
        }
        /// <summary>
        /// Her defeat: the lamp lights, the current she lives on turns on her, she convulses in a
        /// shower of sparks, falls, lies fizzing on the floor, flickers and vanishes in one last
        /// discharge. Then the title, over the lit board.
        /// </summary>
        void Victory()
        {
            var board=station.Board;
            if(Beat(0,0)) { Say("The lamp is on, and every connection is clean."); }
            // 2.2 to 4.4: the power turns on her.
            if(Beat(1,2.2f)) {
                Say(""); bossPerformance?.SetPresentation(BossReaction.Hurt,true);
                bossEffects?.SetTimeScale(.45f); bossEffects?.Burst(1.4f); station.PlayZap();
                Flash(new Color(.8f,.55f,1f),.6f); Shake(.55f); nextBlow=elapsed+.45f;
            }
            if(elapsed>=2.2f && elapsed<4.4f) Convulse(elapsed-2.2f);
            if(elapsed>=2.2f && elapsed<4.4f && elapsed>=nextBlow) {
                nextBlow=elapsed+Random.Range(.32f,.5f);
                bossPerformance?.SetPresentation(BossReaction.Hurt,true);
                bossEffects?.Burst(.75f); bossEffects?.Crackle(1.5f);
                Flash(new Color(1f,.9f,1f),.22f); Shake(.28f);
            }
            if(Beat(2,3.2f)) Say("MADAME SHORT: No... not my short circuits!");
            // 4.4 to 5.4: she topples over.
            if(Beat(3,4.4f)) { Say(""); bossEffects?.SetTimeScale(1); bossPerformance?.SetPresentation(BossReaction.Defeat,true); }
            if(elapsed>=4.4f && elapsed<9.4f) Fall(elapsed-4.4f);
            if(Beat(4,5.4f)) { bossEffects?.Burst(1.3f); station.PlayClack(); Shake(.7f); Flash(Color.white,.25f); nextFizzle=elapsed+.2f; }
            // 5.4 to 8: she lies fizzing on the floor.
            if(elapsed>=5.4f && elapsed<9.4f && elapsed>=nextFizzle) { nextFizzle=elapsed+Random.Range(.14f,.3f); bossEffects?.Fizzle(); }
            // 8 to 9.4: she flickers out.
            if(elapsed>=8f && elapsed<9.4f) {
                float rate=Mathf.Lerp(7,30,(elapsed-8f)/1.4f);
                bool on=Mathf.Repeat(elapsed*rate,1f)<.55f;
                SetBossVisible(on);
                if(Beat(5,8f)) bossEffects?.Crackle(1.6f);
                if(Beat(6,8.7f)) bossEffects?.Crackle(1.8f);
            }
            if(Beat(7,9.4f)) { Vanish(); bossEffects?.Discharge(); station.PlayBang(); Flash(Color.white,.95f); Shake(.9f); }
            if(Beat(8,10f)) { ShowTitle("MADAME SHORT DEFEATED"); }
            // Camera: the lamp, her, her fall, the floor, then the lit board.
            if(elapsed<2.2f) Shot(board.BulbPosition,Mathf.Lerp(-20,10,elapsed/2.2f),24,Mathf.Lerp(.42f,.34f,elapsed/2.2f),32,.36f);
            else if(elapsed<4.4f) BossShot(Mathf.Lerp(1.55f,1.25f,(elapsed-2.2f)/2.2f),Mathf.Lerp(-10,10,(elapsed-2.2f)/2.2f),-4);
            else if(elapsed<9.4f) FloorShot(elapsed-4.4f);
            else Shot(board.transform.position+Vector3.up*.08f,Mathf.Lerp(-6,6,(elapsed-9.4f)/2.2f),24,Mathf.Lerp(1.5f,1.7f,(elapsed-9.4f)/2.2f),38,1.6f);
        }
        /// <summary>How far she lurches towards the middle of the room, clear of the shelf and the wall.</summary>
        const float Stagger=.25f;
        /// <summary>The current holds her: she jerks and lurches sideways where she stands, still facing the room.</summary>
        void Convulse(float t)
        {
            if(boss==null || !bossPoseSaved) return;
            float k=Mathf.SmoothStep(0,1,t/2.2f);
            float height=Mathf.Max(.3f,bossSize.y);
            // Three lurching steps, each a quick push then a stop.
            float steps=t/2.2f*3f, step=Mathf.Floor(steps)+Mathf.SmoothStep(0,1,Mathf.Clamp01((steps-Mathf.Floor(steps))*2.5f));
            var sideways=Vector3.left*Stagger*Mathf.Clamp01(step/3f);
            var jolt=(Vector3.up*Mathf.Abs(Mathf.Sin(t*23f))*.02f*height+Random.insideUnitSphere*.004f*height)*(1f-k);
            var twitch=Quaternion.AngleAxis(Mathf.Sin(t*41f)*9f*(1f-k),Vector3.up)*Quaternion.AngleAxis(Mathf.Sin(t*29f)*5f*(1f-k),Vector3.forward);
            boss.SetPositionAndRotation(bossHome+sideways+jolt,twitch*bossHomeRotation);
        }
        /// <summary>
        /// She topples sideways from her feet towards the middle of the room, hits the floor,
        /// bounces once and lies across the camera's view, face towards it. Every frame her
        /// lowest point is kept on the floor, so she neither floats nor sinks into it.
        /// </summary>
        void Fall(float t)
        {
            if(boss==null || !bossPoseSaved) return;
            float angle;
            if(t<1f) angle=88f*t*t;
            else { float s=t-1f; angle=88f-7f*Mathf.Exp(-5f*s)*Mathf.Abs(Mathf.Sin(s*14f)); }
            var tip=Quaternion.AngleAxis(angle,Vector3.forward);
            // LateUpdate then rests her on the floor once her animation has posed her.
            boss.SetPositionAndRotation(bossHome+Vector3.left*Stagger+Vector3.up*fallLift,tip*bossHomeRotation);
        }
        /// <summary>From the room: low as she topples, then looking down at her lying across the floor.</summary>
        void FloorShot(float t)
        {
            var target=BossBounds().center;
            float height=Mathf.Max(.3f,bossSize.y);
            if(t<1.2f) Shot(target,Mathf.Lerp(-16,-8,t/1.2f),Mathf.Lerp(10,20,t/1.2f),height*2.3f,38,height*2.3f);
            else Shot(target,Mathf.Lerp(-6,6,(t-1.2f)/3.8f),Mathf.Lerp(34,44,(t-1.2f)/3.8f),Mathf.Lerp(height*2.0f,height*1.6f,(t-1.2f)/3.8f),34,height*1.7f);
        }
        /// <summary>For checks: how far her lowest point is above the floor right now (negative is below).</summary>
        public float BossFloorGap => boss==null ? 0:LowestPoint()-floorY;
        void SetBossVisible(bool visible)
        {
            if(bossRenderers==null) return;
            foreach(var r in bossRenderers) if(r!=null) r.enabled=visible;
        }
        void Vanish()
        {
            SetBossVisible(false); bossGone=true;
        }
        void Shake(float amount) { if(GameSettings.CameraShake) shake=Mathf.Max(shake,amount); }
        void GameOver()
        {
            if(Beat(0,0)) { station.Sparks.Burst(effectAt,.8f); station.PlayBang(); Flash(new Color(.9f,.08f,.04f),.55f); Shake(.5f); }
            if(Beat(1,2.0f)) { bossPerformance?.SetPresentation(BossReaction.Laugh,true); ShowTitle("GAME OVER"); title.color=new Color(1,.28f,.22f); Say("Your HP fell below 60. Madame Short wins this round."); bossEffects?.Crackle(1.8f); }
            if(Beat(2,3.1f)) bossEffects?.Crackle(1.5f);
            if(Beat(3,4.2f)) bossEffects?.Crackle(1.7f);
            if(elapsed<2.0f) Shot(effectAt,Mathf.Lerp(-12,12,elapsed/2),36,Mathf.Lerp(.22f,.18f,elapsed/2),30,.2f);
            else BossShot(Mathf.Lerp(2.4f,1.8f,(elapsed-2)/4),Mathf.Lerp(-4,8,(elapsed-2)/4),-6);
        }
        /// <summary>Madame Short faces the room (-z), so a front shot looks along +z at her. Distance is in body heights.</summary>
        void BossShot(float distance,float yaw,float pitch)
        {
            if(boss==null) { WideWithBoss(.5f); return; }
            var bounds=BossBounds(); float height=Mathf.Max(.3f,bounds.size.y);
            var target=bounds.center+Vector3.up*height*.12f;
            Shot(target,yaw,pitch,distance*height,30,distance*height);
        }
        void WideWithBoss(float t)
        {
            var board=station.Board.transform.position;
            if(boss==null) { Shot(board+Vector3.up*.1f,0,22,2.2f,40,2.2f); return; }
            var bounds=BossBounds();
            var target=Vector3.Lerp(board,bounds.center,.45f)+Vector3.up*.12f;
            float spread=Vector3.Distance(new Vector3(board.x,0,board.z),new Vector3(bounds.center.x,0,bounds.center.z));
            Shot(target,Mathf.Lerp(18,26,Mathf.Clamp01(t)),16,Mathf.Max(2.4f,spread*1.5f+1.2f),40,2.6f);
        }
        Bounds BossBounds()
        {
            var renderers=Current==Kind.Victory && contactRenderers!=null && contactRenderers.Length>0 ? contactRenderers:boss.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0) return new Bounds(boss.position+Vector3.up*.5f,Vector3.one);
            var bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
        }
        Vector3 BossCentre() => BossBounds().center;

        // ---------------------------------------------------------------- shot helpers
        /// <summary>Places the camera on an orbit around <paramref name="target"/> (yaw 0 looks toward the wall).</summary>
        void Shot(Vector3 target,float yaw,float pitch,float distance,float field,float focus)
        {
            var rotation=Quaternion.Euler(pitch,yaw,0);
            var position=target-rotation*Vector3.forward*distance;
            if(shake>0) position+=Random.insideUnitSphere*shake*.035f*Mathf.Max(.25f,distance);
            float ease=1-Mathf.Exp(-9*Mathf.Min(.1f,Time.unscaledDeltaTime));
            bool cut=Vector3.Distance(view.transform.position,position)>distance*1.6f;
            view.transform.SetPositionAndRotation(cut ? position:Vector3.Lerp(view.transform.position,position,ease),
                cut ? rotation:Quaternion.Slerp(view.transform.rotation,rotation,ease));
            view.fieldOfView=cut ? field:Mathf.Lerp(view.fieldOfView,field,ease);
            depth.focusDistance.Override(Mathf.Max(.1f,focus));
            depth.focalLength.Override(Mathf.Lerp(42,85,Mathf.InverseLerp(1.5f,.15f,focus)));
        }
        void Say(string line)
        {
            caption.text=line;
            var (voice,spoken)=VoiceCast.ForCaption(line,LocationOne);
            VoiceOver.Caption(voice,spoken);
        }
        /// <summary>Madame Short's and Ohmar's cinematics, narrated by Ohmar; the other locations' by the guide.</summary>
        bool LocationOne => Current==Kind.ShortDemo || Current==Kind.Entrance || Current==Kind.Victory || Current==Kind.GameOver;
        void ShowTitle(string line) { title.text=line; title.color=new Color(1,.86f,.45f); }
        void Flash(Color color,float alpha) { flashColor=color; flashAlpha=alpha; }

        void BuildOverlay()
        {
            // The raycaster is for the skip chip only; the bars and captions take no clicks.
            var go=new GameObject("Cinematic letterbox",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            go.transform.SetParent(transform,false);
            canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=650;
            var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            flash=Panel("Impact flash",go.transform,new Color(1,1,1,0)); Stretch(flash.rectTransform,0,1);
            topBar=Panel("Top bar",go.transform,Color.black).rectTransform; Stretch(topBar,1,1);
            bottomBar=Panel("Bottom bar",go.transform,Color.black).rectTransform; Stretch(bottomBar,0,0);
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption=Label("Subtitle",bottomBar,font,30,Color.white); caption.rectTransform.anchorMin=Vector2.zero; caption.rectTransform.anchorMax=Vector2.one;
            caption.rectTransform.offsetMin=new Vector2(80,6); caption.rectTransform.offsetMax=new Vector2(-80,-6);
            title=Label("Title",go.transform,font,72,new Color(1,.86f,.45f)); title.fontStyle=FontStyle.Bold;
            title.rectTransform.anchorMin=new Vector2(0,.16f); title.rectTransform.anchorMax=new Vector2(1,.34f); title.rectTransform.offsetMin=title.rectTransform.offsetMax=Vector2.zero;
            var outline=title.gameObject.AddComponent<Outline>(); outline.effectColor=new Color(0,0,0,.85f); outline.effectDistance=new Vector2(3,-3);
            skip=new HoldToSkip(go.transform,"Skip cinematic");
            CircuiTrain.UI.Style.GameUi.Place(skip.Rect,new Vector2(1,0),new Vector2(1,0),new Vector2(-36,20),skip.Rect.sizeDelta);
            go.SetActive(false);
        }
        static Image Panel(string name,Transform parent,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>(); image.color=color; image.raycastTarget=false; return image;
        }
        static void Stretch(RectTransform rect,float bottom,float top)
        {
            rect.anchorMin=new Vector2(0,bottom); rect.anchorMax=new Vector2(1,top); rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        static Text Label(string name,Transform parent,Font font,int size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var text=go.GetComponent<Text>(); text.font=font; text.fontSize=size; text.color=color; text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false; text.horizontalOverflow=HorizontalWrapMode.Wrap; text.verticalOverflow=VerticalWrapMode.Overflow; return text;
        }
        void BuildDepthOfField()
        {
            var go=new GameObject("Cinematic depth of field"); go.transform.SetParent(transform,false);
            volume=go.AddComponent<Volume>(); volume.isGlobal=true; volume.priority=60; volume.weight=0;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>(); profile.name="Cinematic depth of field";
            depth=profile.Add<DepthOfField>(true);
            depth.mode.Override(DepthOfFieldMode.Bokeh); depth.focusDistance.Override(1); depth.aperture.Override(3.2f); depth.focalLength.Override(55);
            volume.sharedProfile=profile;
        }
        void OnDestroy()
        {
            if(volume!=null && volume.sharedProfile!=null) Destroy(volume.sharedProfile);
            if(contactMesh!=null) Destroy(contactMesh);
            if(revvyContactMesh!=null) Destroy(revvyContactMesh);
        }
    }
}
