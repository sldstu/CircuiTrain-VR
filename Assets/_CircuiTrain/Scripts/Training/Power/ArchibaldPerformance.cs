using System;
using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Archibald the Arc's body and voice. His own animation (idle, react, resolved) plays on his rig; on
    /// top of that he never holds still: he hovers a little off his spot, jitters like a live arc and
    /// flickers out for a frame now and then, faster as he weakens. He leans in when he laughs, a fix
    /// jolts him back, and in his defeat he shrinks, sputters and goes out like an arc whose supply is
    /// cut. Presentation only: reactions cannot award damage, health, score or circuit evidence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArchibaldPerformance : MonoBehaviour
    {
        Animator animator;
        Renderer[] renderers=Array.Empty<Renderer>();
        AudioSource voice;
        WorkshopSoundBank soundBank;
        Vector3 home, baseScale=Vector3.one;
        Quaternion homeRotation=Quaternion.identity;
        bool initialized, paused, audible=true, visible=true, flickeredOut;
        float health=1, reactionAt=-100, clock, nextFlicker;
        BossReaction current;
        public BossReaction CurrentReaction => current;
        public int AudioPlaybackCount { get; private set; }
        public ArchibaldCue LastCue { get; private set; }
        /// <summary>How far he has gone out in his defeat: 0 whole, 1 gone.</summary>
        public float Fade { get; set; }
        /// <summary>He grows out of a spark in his entrance: 0 a point, 1 his full size.</summary>
        public float Grow { get; set; } = 1;
        public bool Visible { get => visible; set { visible=value; ApplyVisible(); } }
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
            home=transform.position; homeRotation=transform.rotation; baseScale=transform.localScale;
            initialized=true; health=1; paused=false; Fade=0; Grow=1; visible=true;
            SetPresentation(BossReaction.Idle,true);
        }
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
                case BossReaction.Entrance: Say(ArchibaldCue.Entrance); break;
                case BossReaction.Laugh: Say(ArchibaldCue.Laugh); break;
                case BossReaction.Hurt: Say(ArchibaldCue.Hurt); break;
                case BossReaction.Angry: Say(ArchibaldCue.Angry); break;
                case BossReaction.Defeat: Say(ArchibaldCue.Defeat); break;
            }
        }
        public bool Say(ArchibaldCue cue)
        {
            if(!initialized || !audible || paused || !isActiveAndEnabled || UiSoundDirector.Instance?.Muted==true || voice==null) return false;
            voice.Stop(); voice.clip=ArchibaldVoice.Clip(cue); voice.pitch=1; voice.volume=.7f*(soundBank==null ? .8f:soundBank.volume); voice.Play();
            AudioPlaybackCount++; LastCue=cue;
            return true;
        }
        void ApplyVisible() { foreach(var r in renderers) if(r!=null) r.enabled=visible && !flickeredOut; }

        void LateUpdate()
        {
            if(!initialized) return;
            float dt=paused ? 0:Mathf.Min(.1f,Time.unscaledDeltaTime);
            clock+=dt;
            float t=clock, since=clock-reactionAt, weak=1-health;
            // A slight lift and a restless jitter, like a live arc; weaker, he jitters harder and flickers more.
            // Just off the floor at most: his tentacles keep touching it.
            var offset=Vector3.up*(.008f+.008f*Mathf.Sin(t*2.3f));
            float jitter=.006f+.012f*weak;
            offset+=new Vector3(Mathf.PerlinNoise(t*23,0)-.5f,Mathf.PerlinNoise(0,t*21)-.5f,Mathf.PerlinNoise(t*19,t*17)-.5f)*jitter*2;
            float yaw=Mathf.Sin(t*.9f)*6f, roll=Mathf.Sin(t*1.7f)*2f, pitch=0;
            var scale=Vector3.one*(1+.01f*Mathf.Sin(t*9f));
            switch(current) {
                case BossReaction.Laugh:
                    if(since<1.6f) { float k=1-since/1.6f; pitch-=10f*k; offset+=homeRotation*Vector3.forward*.08f*k; scale+=Vector3.one*.03f*Mathf.Abs(Mathf.Sin(since*Mathf.PI*6))*k; }
                    break;
                case BossReaction.Hurt:
                    if(since<.8f) { float k=1-since/.8f; offset+=homeRotation*Vector3.back*.2f*Mathf.Sin(Mathf.Min(1,since/.2f)*Mathf.PI*.5f)*k; roll+=18f*k*Mathf.Sin(since*40f); }
                    break;
                case BossReaction.Angry: roll+=Mathf.Sin(t*18f)*3f; scale+=Vector3.one*.02f*Mathf.Abs(Mathf.Sin(t*9f)); break;
                case BossReaction.Entrance: if(since<1f) scale+=Vector3.one*.08f*Mathf.Sin(since*Mathf.PI); break;
            }
            // Going out: he shrinks toward the floor and sputters.
            float grow=Mathf.Clamp01(Grow);
            if(Fade>0) { float d=Mathf.SmoothStep(0,1,Fade); grow*=1-d; roll+=Mathf.Sin(t*30f)*10f*d; }
            scale*=Mathf.Max(.001f,grow);
            transform.SetPositionAndRotation(home+offset*grow,homeRotation*Quaternion.Euler(pitch,yaw,roll));
            transform.localScale=Vector3.Scale(baseScale,scale);
            // Now and then he flickers out for a frame, more often as he weakens or goes out.
            if(!paused && t>=nextFlicker) {
                bool off=!flickeredOut && UnityEngine.Random.value<.35f+.4f*weak+Fade;
                flickeredOut=off; ApplyVisible();
                nextFlicker=t+(off ? .04f:UnityEngine.Random.Range(.3f,1.4f)*(1-.6f*weak));
            }
            if(!paused && current!=BossReaction.Defeat && current!=BossReaction.Idle && current!=BossReaction.Angry && since>2f)
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
        }
        void OnDisable() { if(voice!=null) voice.Stop(); flickeredOut=false; }
    }
}
