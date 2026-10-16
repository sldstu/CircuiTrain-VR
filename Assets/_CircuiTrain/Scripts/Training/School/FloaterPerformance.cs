using System;
using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The Floater's body and voice. Its own animation (idle, react, resolved) plays on its rig; on top
    /// of that it hovers off the floor, drifts and turns slowly, and flickers like a bad ground: more
    /// the weaker it gets, hard when a bond is proved, and away to nothing in its defeat. Cinematics
    /// move it by its home position. Presentation only: reactions cannot award damage, health,
    /// score or circuit evidence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FloaterPerformance : MonoBehaviour
    {
        Animator animator;
        Renderer[] renderers=Array.Empty<Renderer>();
        AudioSource voice;
        WorkshopSoundBank soundBank;
        Vector3 home;
        Quaternion homeRotation=Quaternion.identity;
        bool initialized, paused, audible=true, visible=true;
        float health=1, reactionAt=-100, clock;
        BossReaction current;
        public BossReaction CurrentReaction => current;
        public int AudioPlaybackCount { get; private set; }
        public FloaterCue LastCue { get; private set; }
        /// <summary>Stays on its spot: no drifting (the HUD portrait).</summary>
        public bool InPlace { get; set; }
        /// <summary>How far it has faded away: 0 whole, 1 gone (its defeat).</summary>
        public float Fade { get; set; }
        /// <summary>Drawn at all (a cinematic hides it before it seeps out of the metal).</summary>
        public bool Visible { get => visible; set { visible=value; Draw(); } }
        public bool Audible { get => audible; set { audible=value; if(!value && voice!=null) voice.Stop(); } }
        public Vector3 Home => home;
        public event Action<BossReaction> ReactionStarted;

        public void Initialize(GameObject model)
        {
            if(model==null) throw new ArgumentNullException(nameof(model));
            animator=model.GetComponentInChildren<Animator>(true);
            if(animator!=null) animator.applyRootMotion=false;
            renderers=model.GetComponentsInChildren<Renderer>(true);
            soundBank=Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            if(voice==null) voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false; voice.loop=false; voice.spatialBlend=0; voice.priority=80; voice.outputAudioMixerGroup=soundBank?.effectsBus;
            home=transform.position; homeRotation=transform.rotation;
            initialized=true; health=1; paused=false; Fade=0; visible=true;
            SetPresentation(BossReaction.Idle,true);
        }
        /// <summary>Where it hovers: its home, which cinematics move to fly it around.</summary>
        public void SetHome(Vector3 position,Quaternion rotation) { home=position; homeRotation=rotation; }
        public void SetHealth(float normalized) { health=Mathf.Clamp01(normalized); }
        public void SetPaused(bool value)
        {
            paused=value;
            if(animator!=null) animator.speed=value ? 0:1;
            if(voice!=null) { if(value) voice.Pause(); else if(audible && UiSoundDirector.Instance?.Muted!=true) voice.UnPause(); }
        }
        public void SetPresentation(BossReaction reaction,bool restart=false)
        {
            if(!initialized || current==reaction && !restart) return;
            current=reaction; reactionAt=clock;
            ReactionStarted?.Invoke(reaction);
            if(animator!=null && animator.isActiveAndEnabled && animator.runtimeAnimatorController!=null) {
                if(reaction==BossReaction.Defeat) animator.SetTrigger("Resolved");
                else if(reaction!=BossReaction.Idle) animator.SetTrigger("React");
            }
            switch(reaction) {
                case BossReaction.Entrance: Say(FloaterCue.Entrance); break;
                case BossReaction.Laugh: Say(FloaterCue.Laugh); break;
                case BossReaction.Hurt: Say(FloaterCue.Hurt); break;
                case BossReaction.Angry: Say(FloaterCue.Angry); break;
                case BossReaction.Defeat: Say(FloaterCue.Defeat); break;
            }
        }
        public bool Say(FloaterCue cue)
        {
            if(!initialized || !audible || paused || !isActiveAndEnabled || UiSoundDirector.Instance?.Muted==true || voice==null) return false;
            voice.Stop(); voice.clip=FloaterVoice.Clip(cue); voice.pitch=1; voice.volume=.6f*(soundBank==null ? .8f:soundBank.volume); voice.Play();
            AudioPlaybackCount++; LastCue=cue;
            return true;
        }

        void LateUpdate()
        {
            if(!initialized) return;
            if(!paused) clock+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            float t=clock, since=clock-reactionAt, weak=1-health;
            // It hovers: a slow bob and drift and a lazy turn; weaker, it sags and wavers.
            var right=homeRotation*Vector3.right;
            float bob=Mathf.Sin(t*2.6f)*.045f+Mathf.Sin(t*1.1f)*.02f;
            float drift=InPlace ? 0:Mathf.Sin(t*.7f)*.06f;
            float yaw=Mathf.Sin(t*.5f)*10f, tilt=Mathf.Sin(t*1.7f)*4f*(1+weak);
            var offset=Vector3.up*(bob-.08f*weak)+right*drift;
            switch(current) {
                case BossReaction.Laugh:
                    if(since<1.4f) { offset+=Vector3.up*.10f*Mathf.Sin(since/1.4f*Mathf.PI); yaw+=360f*Mathf.SmoothStep(0,1,since/1.4f); }
                    break;
                case BossReaction.Hurt:
                    if(since<.8f) { float k=1-since/.8f; offset+=homeRotation*Vector3.back*.10f*k; tilt+=18f*k*Mathf.Sin(since*40f); }
                    break;
                case BossReaction.Angry: tilt+=Mathf.Sin(t*9f)*6f; break;
                case BossReaction.Entrance: if(since<1.2f) yaw+=540f*(1-Mathf.SmoothStep(0,1,since/1.2f)); break;
                case BossReaction.Defeat: offset+=Vector3.down*Mathf.Min(.45f,since*.11f); tilt+=Mathf.Sin(since*6f)*10f*Mathf.Clamp01(1-since/3f); break;
            }
            transform.SetPositionAndRotation(home+offset,homeRotation*Quaternion.Euler(tilt*.4f,yaw,tilt));
            if(!paused && current!=BossReaction.Defeat && current!=BossReaction.Idle && current!=BossReaction.Angry && since>1.6f)
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
            Draw();
        }
        /// <summary>It flickers like a bad ground: more as it weakens, hard when hurt, then out.</summary>
        void Draw()
        {
            float since=clock-reactionAt, weak=1-health;
            float flicker=.05f+.18f*weak+(current==BossReaction.Hurt && since<.8f ? .22f:0)+Fade*.9f;
            bool show=visible && Fade<.999f && Mathf.PerlinNoise(clock*11f,.37f)>flicker;
            foreach(var r in renderers) if(r!=null && r.enabled!=show) r.enabled=show;
        }
        void OnDisable() { if(voice!=null) voice.Stop(); }
    }
}
