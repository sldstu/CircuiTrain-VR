using System;
using System.Collections.Generic;
using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Revvy's body and voice. His model's animator is set aside and <see cref="RevvyMotion"/> poses
    /// his bones every frame, eased so one reaction flows into the next. Presentation only:
    /// reactions cannot award damage, health, score or circuit evidence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RevvyPerformance : MonoBehaviour
    {
        readonly List<Joint> joints=new List<Joint>();
        Animator animator;
        bool priorAnimatorEnabled,paused,initialized,audible=true;
        AudioSource sound,steps;
        WorkshopSoundBank soundBank;
        float elapsed,lastAt,health=1,height=1.15f,lastSoundAt=-100;
        BossReaction current;
        public BossReaction CurrentReaction=>current;
        public float ReactionTime=>elapsed;
        public int RiggedJointCount=>joints.Count;
        public int AudioPlaybackCount { get; private set; }
        public RevvyCue LastCue { get; private set; }
        /// <summary>His height in model units, measured from his bones.</summary>
        public float Height=>height;
        /// <summary>Keeps him on his spot: no sideways hops (the HUD portrait).</summary>
        public bool InPlace { get; set; }
        public bool Audible { get=>audible; set { audible=value; if(!value) { if(sound!=null) sound.Stop(); if(steps!=null) steps.Stop(); } } }
        public event Action<BossReaction> ReactionStarted;

        struct Joint
        {
            public Transform transform;
            public string name;
            public float side;
            public Quaternion rest, toParent;
            public Vector3 restPosition;
            public Matrix4x4 modelToParent;
        }

        public void Initialize(GameObject model)
        {
            if(model==null) throw new ArgumentNullException(nameof(model));
            Restore(); joints.Clear();
            animator=model.GetComponentInChildren<Animator>(true);
            if(animator!=null) { priorAnimatorEnabled=animator.enabled; animator.enabled=false; }
            var transforms=model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name) { foreach(var t in transforms) if(t.name==name) return t; return null; }
            // Which way is his left in the model's own axes? His hands say.
            var leftHand=Find("LeftHand"); var head=Find("Head");
            float left=leftHand!=null ? Mathf.Sign(model.transform.InverseTransformPoint(leftHand.position).x):-1;
            if(head!=null) height=Mathf.Max(.2f,model.transform.InverseTransformPoint(head.position).y/.63f);
            foreach(var name in RevvyMotion.JointNames) {
                var bone=Find(name);
                if(bone==null) continue;
                var parent=bone.parent!=null ? bone.parent:model.transform;
                joints.Add(new Joint {
                    transform=bone,name=name,
                    side=name.StartsWith("Left") ? left:name.StartsWith("Right") ? -left:0,
                    rest=bone.localRotation,restPosition=bone.localPosition,
                    toParent=Quaternion.Inverse(parent.rotation)*model.transform.rotation,
                    modelToParent=parent.worldToLocalMatrix*model.transform.localToWorldMatrix });
            }
            soundBank=Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            sound=Source(sound,80); steps=Source(steps,110);
            initialized=true; health=1; paused=false;
            SetPresentation(BossReaction.Idle,true);
        }
        AudioSource Source(AudioSource existing,int priority)
        {
            var source=existing!=null ? existing:gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false; source.loop=false; source.spatialBlend=0; source.priority=priority;
            source.outputAudioMixerGroup=soundBank?.effectsBus;
            return source;
        }

        public void SetHealth(float normalized) { health=Mathf.Clamp01(normalized); }
        public void SetPaused(bool value)
        {
            paused=value;
            if(sound!=null) { if(value) sound.Pause(); else if(audible && UiSoundDirector.Instance?.Muted!=true) sound.UnPause(); }
        }
        public void SetPresentation(BossReaction reaction,bool restart=false)
        {
            if(!initialized || current==reaction && !restart) return;
            current=reaction; elapsed=0; lastAt=0;
            ReactionStarted?.Invoke(reaction);
            switch(reaction) {
                case BossReaction.Entrance: Say(RevvyCue.Entrance); break;
                case BossReaction.Laugh: Say(RevvyCue.Laugh); break;
                case BossReaction.Hurt: Say(RevvyCue.Hurt); break;
                case BossReaction.Angry: Say(RevvyCue.Angry); break;
                case BossReaction.Defeat: Say(RevvyCue.Defeat); break;
            }
        }

        /// <summary>Plays one of his cues; voice lines cut each other, hops play underneath.</summary>
        public bool Say(RevvyCue cue)
        {
            bool step=cue==RevvyCue.Boing || cue==RevvyCue.Whee;
            var source=step ? steps:sound;
            if(!initialized || !audible || paused || !isActiveAndEnabled || UiSoundDirector.Instance?.Muted==true || source==null) return false;
            if(!step && Time.unscaledTime-lastSoundAt<.08f) return false;
            float volume=soundBank==null ? .8f:soundBank.volume;
            if(step) {
                source.pitch=UnityEngine.Random.Range(.92f,1.12f);
                source.PlayOneShot(RevvyVoice.Clip(cue),(cue==RevvyCue.Boing ? .22f:.4f)*volume);
            } else {
                source.Stop(); source.clip=RevvyVoice.Clip(cue); source.pitch=1; source.volume=.65f*volume; source.Play();
                lastSoundAt=Time.unscaledTime;
            }
            AudioPlaybackCount++; LastCue=cue;
            return true;
        }

        void Update()
        {
            if(!initialized || paused) return;
            if(UiSoundDirector.Instance?.Muted==true && sound!=null && sound.isPlaying) sound.Stop();
            lastAt=elapsed; elapsed+=Time.unscaledDeltaTime;
            HopSounds();
            if(current==BossReaction.Idle || current==BossReaction.Angry)
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
            if(current!=BossReaction.Defeat && !RevvyMotion.Loops(current) && elapsed>=RevvyMotion.Duration(current))
                SetPresentation(health>0 && health<=.34f ? BossReaction.Angry:BossReaction.Idle);
        }
        /// <summary>A boing each time his springs leave the floor, and a whoop when he spins.</summary>
        void HopSounds()
        {
            float length=RevvyMotion.Duration(current);
            float from=RevvyMotion.Loops(current) ? Mathf.Repeat(lastAt,length):lastAt, to=RevvyMotion.Loops(current) ? Mathf.Repeat(elapsed,length):elapsed;
            foreach(var start in RevvyMotion.HopStarts(current)) {
                bool crossed=to>=from ? start>from && start<=to:start>from || start<=to;
                if(!crossed) continue;
                Say(RevvyCue.Boing);
                if(RevvyMotion.SpinsAt(current,start)) Say(RevvyCue.Whee);
            }
        }
        void LateUpdate()
        {
            if(!initialized || paused) return;
            float ease=1-Mathf.Exp(-22*Mathf.Min(.1f,Time.unscaledDeltaTime));
            foreach(var joint in joints) {
                if(joint.transform==null) continue;
                var turn=Quaternion.Euler(RevvyMotion.Rotation(joint.name,joint.side,current,elapsed));
                var rotation=joint.toParent*turn*Quaternion.Inverse(joint.toParent)*joint.rest;
                var position=joint.restPosition+joint.modelToParent.MultiplyVector(RevvyMotion.Position(joint.name,current,elapsed,height,InPlace));
                joint.transform.localRotation=Quaternion.Slerp(joint.transform.localRotation,rotation,ease);
                joint.transform.localPosition=Vector3.Lerp(joint.transform.localPosition,position,ease);
            }
        }
        /// <summary>Snaps every joint to the current reaction's pose at once (after a cut, or before a check).</summary>
        public void Settle()
        {
            if(!initialized) return;
            foreach(var joint in joints) {
                if(joint.transform==null) continue;
                joint.transform.localRotation=joint.toParent*Quaternion.Euler(RevvyMotion.Rotation(joint.name,joint.side,current,elapsed))*Quaternion.Inverse(joint.toParent)*joint.rest;
                joint.transform.localPosition=joint.restPosition+joint.modelToParent.MultiplyVector(RevvyMotion.Position(joint.name,current,elapsed,height,InPlace));
            }
        }
        void Restore()
        {
            if(!initialized) return;
            foreach(var joint in joints) if(joint.transform!=null) { joint.transform.localRotation=joint.rest; joint.transform.localPosition=joint.restPosition; }
            if(animator!=null) animator.enabled=priorAnimatorEnabled;
            initialized=false;
        }
        void OnDestroy()=>Restore();
        void OnDisable() { if(sound!=null) sound.Stop(); if(steps!=null) steps.Stop(); }
    }
}
