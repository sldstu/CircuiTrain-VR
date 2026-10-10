using System;
using System.Collections.Generic;
using CircuiTrain.UI.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace CircuiTrain.Training
{
    /// <summary>Presentation only. Reactions cannot award damage, health, score or circuit evidence.</summary>
    [DisallowMultipleComponent]
    public sealed class MadameShortPerformance : MonoBehaviour
    {
        public const string ControllerResource="Characters/MadameShort/MadameShortPerformance";
        static readonly int ReactionParameter=Animator.StringToHash("Reaction");
        readonly List<Joint> joints=new List<Joint>();
        Animator animator;
        RuntimeAnimatorController priorController;
        bool priorAnimatorEnabled,priorRootMotion,usingController,paused,initialized,audible=true;
        AnimatorUpdateMode priorUpdateMode;
        AnimatorCullingMode priorCulling;
        AudioSource sound;
        WorkshopSoundBank soundBank;
        static readonly AudioClip[] reactionSounds=new AudioClip[6];
        float lastSoundAt=-100;
        float elapsed,health=1,height=1.35f;
        BossReaction current;
        public BossReaction CurrentReaction=>current;
        public float ReactionTime=>elapsed;
        public int RiggedJointCount=>joints.Count;
        public bool UsesAuthoredController=>usingController;
        public int AudioPlaybackCount { get; private set; }
        public BossReaction LastSoundReaction { get; private set; }
        public AudioClip LastSoundClip { get; private set; }
        public AudioMixerGroup EffectsBus=>sound?.outputAudioMixerGroup;
        public bool Audible { get=>audible; set { audible=value; if(!value && sound!=null) sound.Stop(); } }
        public event Action<BossReaction> ReactionStarted;

        struct Joint
        {
            public Transform transform;
            public string name;
            public Quaternion rotation;
            public Vector3 position;
            public Matrix4x4 modelToParent;
        }

        public void Initialize(GameObject model)
        {
            if(model==null) throw new ArgumentNullException(nameof(model));
            Restore(); joints.Clear();
            animator=model.GetComponentInChildren<Animator>(true);
            if(animator!=null) {
                priorController=animator.runtimeAnimatorController;
                priorAnimatorEnabled=animator.enabled;
                priorRootMotion=animator.applyRootMotion;
                priorUpdateMode=animator.updateMode;
                priorCulling=animator.cullingMode;
                animator.enabled=false;
            }
            var transforms=model.GetComponentsInChildren<Transform>(true);
            foreach(var name in MadameShortMotion.JointNames) {
                foreach(var bone in transforms) if(bone.name==name) {
                    joints.Add(new Joint { transform=bone,name=name,rotation=bone.localRotation,position=bone.localPosition,
                        modelToParent=bone.parent==null ? model.transform.localToWorldMatrix:bone.parent.worldToLocalMatrix*model.transform.localToWorldMatrix });
                    break;
                }
            }
            var renderers=model.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length>0) {
                var bounds=renderers[0].bounds;
                foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                height=Mathf.Max(.1f,bounds.size.y/Mathf.Max(.0001f,Mathf.Abs(model.transform.lossyScale.y)));
            }
            var controller=Resources.Load<RuntimeAnimatorController>(ControllerResource);
            usingController=animator!=null && controller!=null && joints.Count>=8;
            if(usingController) {
                animator.runtimeAnimatorController=controller;
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode=AnimatorUpdateMode.UnscaledTime;
                animator.enabled=true;
                animator.Rebind();
            }
            initialized=true; health=1; paused=false;
            soundBank=Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            if(sound==null) sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false; sound.loop=false; sound.spatialBlend=0; sound.priority=80;
            sound.outputAudioMixerGroup=soundBank?.effectsBus; sound.pitch=1;
            SetPresentation(BossReaction.Idle,true);
        }

        public void SetHealth(float normalized)
        {
            health=Mathf.Clamp01(normalized);
        }
        public void SetPaused(bool value)
        {
            paused=value;
            if(usingController && animator!=null) animator.speed=value ? 0:1;
            if(sound!=null) { if(value) sound.Pause(); else if(audible && UiSoundDirector.Instance?.Muted!=true) sound.UnPause(); }
        }
        public void SetPresentation(BossReaction reaction,bool restart=false)
        {
            if(!initialized || current==reaction && !restart) return;
            current=reaction; elapsed=0;
            if(usingController && animator!=null) {
                animator.SetInteger(ReactionParameter,(int)reaction);
                // A second hit while the same reaction is playing explicitly restarts its one-shot.
                if(restart && animator.isActiveAndEnabled) animator.CrossFadeInFixedTime(reaction.ToString(),.10f,0,0);
            }
            ReactionStarted?.Invoke(reaction);
            PlayReactionSound(reaction);
        }

        /// <summary>Deterministic electronic character cues; these are synthesized, not recorded voice.</summary>
        public bool PlayReactionSound(BossReaction reaction)
        {
            if(reaction==BossReaction.Idle || !initialized || !audible || paused || !isActiveAndEnabled ||
                UiSoundDirector.Instance?.Muted==true || sound==null || Time.unscaledTime-lastSoundAt<.08f) return false;
            int index=(int)reaction;
            if(reactionSounds[index]==null) reactionSounds[index]=CreateElectronicCue(reaction);
            sound.Stop(); sound.clip=reactionSounds[index]; sound.pitch=1;
            sound.volume=.6f*(soundBank==null ? .8f:soundBank.volume); sound.Play();
            lastSoundAt=Time.unscaledTime; AudioPlaybackCount++; LastSoundReaction=reaction; LastSoundClip=sound.clip;
            return true;
        }
        static AudioClip CreateElectronicCue(BossReaction reaction)
        {
            const int rate=22050;
            float length=reaction==BossReaction.Laugh ? 1.1f:reaction==BossReaction.Entrance ? .85f:
                reaction==BossReaction.Defeat ? 1.2f:reaction==BossReaction.Angry ? .6f:.42f;
            var samples=new float[Mathf.CeilToInt(rate*length)];
            float phase=0;
            for(int i=0;i<samples.Length;i++) {
                float seconds=(float)i/rate,t=seconds/length;
                float frequency=reaction==BossReaction.Laugh ? 170+65*Mathf.Sin(seconds*18):
                    reaction==BossReaction.Hurt ? Mathf.Lerp(210,85,t):
                    reaction==BossReaction.Entrance ? Mathf.Lerp(290,135,t):
                    reaction==BossReaction.Defeat ? Mathf.Lerp(240,55,t):Mathf.Lerp(130,205,t);
                phase+=frequency*Mathf.PI*2/rate;
                float envelope=Mathf.Clamp01(seconds/.025f)*Mathf.Clamp01((length-seconds)/.11f);
                if(reaction==BossReaction.Laugh) {
                    float syllable=Mathf.Repeat(seconds,.245f)/.245f;
                    envelope*=Mathf.Pow(Mathf.Max(0,Mathf.Sin(syllable*Mathf.PI)),2);
                } else envelope*=.75f+.25f*Mathf.Sin(seconds*14);
                samples[i]=envelope*(Mathf.Sin(phase)*.17f+Mathf.Sin(phase*2)*.045f+Mathf.Sin(phase*3)*.02f);
            }
            string label=reaction==BossReaction.Laugh ? "electronic chuckle":reaction.ToString().ToLowerInvariant();
            var clip=AudioClip.Create("Madame Short "+label,samples.Length,1,rate,false);
            clip.SetData(samples,0); return clip;
        }

        void Update()
        {
            if(!initialized || paused) return;
            if(sound!=null && UiSoundDirector.Instance?.Muted==true && sound.isPlaying) sound.Stop();
            elapsed+=Time.unscaledDeltaTime;
            // Defer the health-driven idle change until after the caller has delivered any hit reaction.
            if(current==BossReaction.Idle || current==BossReaction.Angry)
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
            if(current!=BossReaction.Defeat && !MadameShortMotion.Loops(current) && elapsed>=MadameShortMotion.Duration(current))
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
        }
        void LateUpdate()
        {
            if(!initialized || usingController) return;
            float blend=MadameShortMotion.Loops(current) ? 1:Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.12f));
            foreach(var joint in joints) {
                if(joint.transform==null) continue;
                var rotation=joint.rotation*Quaternion.Euler(MadameShortMotion.Rotation(joint.name,current,elapsed));
                var position=joint.position+joint.modelToParent.MultiplyVector(MadameShortMotion.Position(joint.name,current,elapsed,height));
                joint.transform.localRotation=Quaternion.Slerp(joint.transform.localRotation,rotation,blend);
                joint.transform.localPosition=Vector3.Lerp(joint.transform.localPosition,position,blend);
            }
        }
        void Restore()
        {
            if(!initialized) return;
            foreach(var joint in joints) if(joint.transform!=null) {
                joint.transform.localRotation=joint.rotation;
                joint.transform.localPosition=joint.position;
            }
            if(animator!=null) {
                animator.runtimeAnimatorController=priorController;
                animator.speed=1;
                animator.applyRootMotion=priorRootMotion;
                animator.updateMode=priorUpdateMode;
                animator.cullingMode=priorCulling;
                animator.enabled=priorAnimatorEnabled;
            }
            initialized=false;
        }
        void OnDestroy()=>Restore();
        void OnDisable() { if(sound!=null) sound.Stop(); }
    }
}
