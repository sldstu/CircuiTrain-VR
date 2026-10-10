using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Short mechanical feedback on a bounded pool, outside the room's navigation lifetime.</summary>
    public sealed class WorkshopSoundPlayer : MonoBehaviour
    {
        public static WorkshopSoundPlayer Instance { get; private set; }
        WorkshopSoundBank bank;
        readonly AudioSource[] voices=new AudioSource[4];
        readonly float[] playedAt=new float[14];
        readonly int[] counts=new int[14];
        int nextVoice;
        public int PlaybackCount { get; private set; }
        public WorkshopCue LastCue { get; private set; }
        public AudioClip LastClip { get; private set; }
        public float LastPitch { get; private set; } = 1f;
        public int Count(WorkshopCue cue) => counts[(int)cue];
        public bool Ready => bank!=null && bank.clips!=null && bank.clips.Length==14 && System.Array.TrueForAll(bank.clips,c=>c!=null);

        public static WorkshopSoundPlayer Ensure(GameObject persistentOwner)
        {
            if(Instance!=null) return Instance;
            return persistentOwner.GetComponent<WorkshopSoundPlayer>() ?? persistentOwner.AddComponent<WorkshopSoundPlayer>();
        }
        void Awake()
        {
            Instance=this;
            bank=Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            for(int i=0;i<playedAt.Length;i++) playedAt[i]=-100;
            for(int i=0;i<voices.Length;i++) {
                voices[i]=gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake=false; voices[i].loop=false; voices[i].spatialBlend=0;
                voices[i].priority=64; voices[i].outputAudioMixerGroup=bank?.effectsBus;
            }
            if(!Ready) Debug.LogError("Workshop sound bank is incomplete. Run the Main mission audio setup.");
        }
        public static void Play(WorkshopCue cue) => Instance?.PlayCue(cue);
        void PlayCue(WorkshopCue cue)
        {
            if(!Ready || UiSoundDirector.Instance?.Muted==true || !isActiveAndEnabled) return;
            int id=(int)cue;
            // Pointer movement can generate many aim events; sound actual movement in small bursts.
            float gap=cue==WorkshopCue.Strip ? .16f:cue==WorkshopCue.ScrewTurn ? .035f:.07f;
            if(Time.unscaledTime-playedAt[id]<gap) return;

            // Tool selection and menu cancel/rejection use the same palette as the rest of the UI.
            // Mechanical feedback stays on this pool and retains its own sound.
            var director = UiSoundDirector.Instance;
            if (director != null && TryGetUiCue(cue, out var uiCue)) {
                if (!director.TryPlay(uiCue)) return;
                playedAt[id] = Time.unscaledTime;
                counts[id]++; PlaybackCount++; LastCue = cue;
                LastClip = director.LastClip; LastPitch = director.LastPitch;
                return;
            }

            var voice=voices[nextVoice++%voices.Length];
            voice.Stop(); voice.clip=bank.clips[id]; voice.volume=bank.volume;
            voice.pitch=TryGetUiCue(cue,out _) || cue==WorkshopCue.MissionStart || cue==WorkshopCue.MissionEnd ? 1:Random.Range(.97f,1.03f);
            voice.Play(); playedAt[id]=Time.unscaledTime;
            counts[id]++; PlaybackCount++; LastCue=cue; LastClip=voice.clip; LastPitch=voice.pitch;
        }
        static bool TryGetUiCue(WorkshopCue cue, out UiSoundKit.Cue uiCue)
        {
            switch (cue) {
                case WorkshopCue.Select: uiCue = UiSoundKit.Cue.Toggle; return true;
                case WorkshopCue.Cancel: uiCue = UiSoundKit.Cue.Press; return true;
                case WorkshopCue.Error: uiCue = UiSoundKit.Cue.Error; return true;
                default: uiCue = default; return false;
            }
        }
        void OnDestroy() { if(Instance==this) Instance=null; }
    }
}
