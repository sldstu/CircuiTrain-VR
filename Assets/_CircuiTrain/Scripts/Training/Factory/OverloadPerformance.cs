using System;
using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Lord Overload's body and voice. His own animation (idle, react, resolved) plays on his rig; on
    /// top of that he breathes heavily, his weight shifting from foot to foot, his belly bounces when he
    /// laughs, a fix knocks him back a step, and in his defeat he sags and deflates like a tyre losing
    /// its air. He walks with a heavy, thudding step when a cinematic moves his home. Presentation
    /// only: reactions cannot award damage, health, score or circuit evidence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OverloadPerformance : MonoBehaviour
    {
        Animator animator;
        Renderer[] renderers=Array.Empty<Renderer>();
        AudioSource voice;
        WorkshopSoundBank soundBank;
        Vector3 home, baseScale=Vector3.one;
        Quaternion homeRotation=Quaternion.identity;
        bool initialized, paused, audible=true, visible=true;
        float health=1, reactionAt=-100, clock, walkPhase;
        BossReaction current;
        public BossReaction CurrentReaction => current;
        public int AudioPlaybackCount { get; private set; }
        public OverloadCue LastCue { get; private set; }
        /// <summary>How far he has deflated in his defeat: 0 whole, 1 gone flat.</summary>
        public float Deflate { get; set; }
        /// <summary>Walking (a cinematic is moving his home): a heavy step every half second.</summary>
        public bool Walking { get; set; }
        public bool Visible { get => visible; set { visible=value; foreach(var r in renderers) if(r!=null) r.enabled=value; } }
        public bool Audible { get => audible; set { audible=value; if(!value && voice!=null) voice.Stop(); } }
        public Vector3 Home => home;
        public event Action<BossReaction> ReactionStarted;
        /// <summary>A footfall landed (for the cinematic's thud and shake).</summary>
        public event Action Stepped;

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
            initialized=true; health=1; paused=false; Deflate=0; Walking=false; visible=true;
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
                case BossReaction.Entrance: Say(OverloadCue.Entrance); break;
                case BossReaction.Laugh: Say(OverloadCue.Laugh); break;
                case BossReaction.Hurt: Say(OverloadCue.Hurt); break;
                case BossReaction.Angry: Say(OverloadCue.Angry); break;
                case BossReaction.Defeat: Say(OverloadCue.Defeat); break;
            }
        }
        public bool Say(OverloadCue cue)
        {
            if(!initialized || !audible || paused || !isActiveAndEnabled || UiSoundDirector.Instance?.Muted==true || voice==null) return false;
            voice.Stop(); voice.clip=OverloadVoice.Clip(cue); voice.pitch=1; voice.volume=.7f*(soundBank==null ? .8f:soundBank.volume); voice.Play();
            AudioPlaybackCount++; LastCue=cue;
            return true;
        }

        void LateUpdate()
        {
            if(!initialized) return;
            float dt=paused ? 0:Mathf.Min(.1f,Time.unscaledDeltaTime);
            clock+=dt;
            float t=clock, since=clock-reactionAt, weak=1-health;
            // Heavy breathing and his weight shifting from foot to foot; weaker, he sags and breathes harder.
            float breath=Mathf.Sin(t*2*Mathf.PI*(.32f+.25f*weak));
            float sway=Mathf.Sin(t*1.1f);
            var offset=Vector3.zero;
            float yaw=sway*4f, roll=sway*1.6f, pitch=weak*4f;
            var scale=new Vector3(1-.008f*breath,1+.014f*breath-.05f*weak,1-.008f*breath);
            if(Walking) {
                walkPhase+=dt*2;
                float step=Mathf.Abs(Mathf.Sin(walkPhase*Mathf.PI));
                offset+=Vector3.up*.05f*step; roll+=Mathf.Sin(walkPhase*Mathf.PI)*5f;
                if(Mathf.FloorToInt(walkPhase)!=Mathf.FloorToInt(walkPhase-dt*2)) Stepped?.Invoke();
            }
            switch(current) {
                case BossReaction.Laugh:
                    if(since<1.9f) { float k=1-since/1.9f; float bounce=Mathf.Abs(Mathf.Sin(since*Mathf.PI*3.2f)); offset+=Vector3.up*.04f*bounce*k; scale+=new Vector3(.03f,-.04f,.03f)*bounce*k; pitch-=8f*k; }
                    break;
                case BossReaction.Hurt:
                    if(since<.9f) { float k=1-since/.9f; offset+=homeRotation*Vector3.back*.16f*Mathf.Sin(Mathf.Min(1,since/.25f)*Mathf.PI*.5f)*k; pitch+=14f*k*Mathf.Sin(since*30f); }
                    break;
                case BossReaction.Angry: roll+=Mathf.Sin(t*14f)*2.5f; scale+=Vector3.one*.015f*Mathf.Abs(Mathf.Sin(t*7f)); break;
                case BossReaction.Entrance: if(since<1.2f) scale+=new Vector3(.04f,-.06f,.04f)*Mathf.Sin(since/1.2f*Mathf.PI); break;
            }
            // Deflating: he sinks and flattens, wobbling as the air goes.
            if(Deflate>0) {
                float d=Mathf.SmoothStep(0,1,Deflate);
                scale=Vector3.Scale(scale,new Vector3(1+.25f*Mathf.Sin(d*Mathf.PI)-.55f*d,1-.82f*d,1+.25f*Mathf.Sin(d*Mathf.PI)-.55f*d));
                roll+=Mathf.Sin(t*9f)*8f*(1-d)*d; pitch+=20f*d;
            }
            transform.SetPositionAndRotation(home+offset,homeRotation*Quaternion.Euler(pitch,yaw,roll));
            transform.localScale=Vector3.Scale(baseScale,scale);
            if(!paused && current!=BossReaction.Defeat && current!=BossReaction.Idle && current!=BossReaction.Angry && since>2f)
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
        }
        void OnDisable() { if(voice!=null) voice.Stop(); }
    }
}
