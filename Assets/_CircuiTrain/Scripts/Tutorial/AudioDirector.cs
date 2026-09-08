using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Every sound in the house goes through here. Mission cues, tool handling and UI clicks are
    /// one-shots on the SFX and UI buses; ambience runs as looping sources placed in the world.
    /// Ambience ducks while a coaching card is open, so the advice is never competing with a
    /// refrigerator.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioDirector : MonoBehaviour
    {
        /// <summary>How far the Ambience group drops while a card is up.</summary>
        private const float DuckDecibels = -6f;
        private const float DuckSeconds = 0.25f;

        /// <summary>The exposed mixer parameter the Ambience group volume is bound to.</summary>
        public const string AmbienceParameter = "AmbienceVolume";

        /// <summary>The one instance. Set in Awake so the input and belt layers can reach it.</summary>
        public static AudioDirector Instance { get; private set; }

        [SerializeField] private TutorialMission mission;
        [SerializeField] private TutorialHud hud;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private AudioMixer mixer;

        [SerializeField]
        [Tooltip("Trim for the whole ambience bed, in dB. The field recordings are balanced against " +
                 "each other already, so this is the only place their level should be adjusted.")]
        private float ambienceTrimDecibels;

        private readonly Dictionary<string, AudioClip> library = new Dictionary<string, AudioClip>();
        private float duck;

        /// <summary>Master volume, 0..1, driven by the slider in the controls card.</summary>
        public float MasterVolume
        {
            get => AudioListener.volume;
            set => AudioListener.volume = Mathf.Clamp01(value);
        }

        private void Awake()
        {
            Instance = this;

            if (mission == null) mission = Object.FindAnyObjectByType<TutorialMission>();
            if (hud == null) hud = Object.FindAnyObjectByType<TutorialHud>();

            library.Clear();
            if (clips != null)
            {
                foreach (var clip in clips)
                {
                    if (clip != null)
                    {
                        library[clip.name] = clip;
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (mission != null)
            {
                mission.Cued += OnCue;
            }
        }

        private void OnDisable()
        {
            if (mission != null)
            {
                mission.Cued -= OnCue;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // Ambience gets out of the way while the learner is being coached. This happens at the
            // mixer group, not on the sources: the field recordings are balanced against each other
            // in the files, so nothing should be moving their individual volumes.
            float target = hud != null && hud.HasOpenCard ? DuckDecibels : 0f;
            duck = Mathf.MoveTowards(duck, target, Mathf.Abs(DuckDecibels) * Time.unscaledDeltaTime / DuckSeconds);

            if (mixer != null)
            {
                mixer.SetFloat(AmbienceParameter, ambienceTrimDecibels + duck);
            }
        }

        /// <summary>
        /// Trim for the entire ambience bed, in dB. Pull this down if the mix feels loud — never the
        /// individual sources.
        /// </summary>
        public float AmbienceTrimDecibels
        {
            get => ambienceTrimDecibels;
            set => ambienceTrimDecibels = value;
        }

        private void OnCue(MissionCue cue)
        {
            switch (cue)
            {
                case MissionCue.BreakerThrow: PlaySfx("sfx_breaker_throw"); break;
                case MissionCue.SwitchClick: PlaySfx("sfx_switch_click"); break;
                case MissionCue.ScrewTighten: PlaySfx("sfx_screw_tighten"); break;
                case MissionCue.WireStrip: PlaySfx("sfx_wire_strip"); break;
                case MissionCue.SparkArc: PlaySfx("sfx_spark_arc"); break;
                case MissionCue.ErrorBuzz: PlaySfx("sfx_error_buzz"); break;
                case MissionCue.SuccessChime: PlayUi("sfx_success_chime"); break;
                case MissionCue.LampOn: PlaySfx("sfx_lamp_on"); break;
                case MissionCue.MultimeterBeep: PlaySfx("sfx_multimeter_beep"); break;
                case MissionCue.UiConfirm: PlayUi("sfx_ui_confirm"); break;
            }
        }

        /// <summary>Plays a one-shot on the SFX bus.</summary>
        public void PlaySfx(string clipName, float volume = 1f, float pitch = 1f)
        {
            Play(sfxSource, clipName, volume, pitch);
        }

        /// <summary>Plays a one-shot on the UI bus.</summary>
        public void PlayUi(string clipName, float volume = 1f, float pitch = 1f)
        {
            Play(uiSource, clipName, volume, pitch);
        }

        /// <summary>Looks a clip up by file name.</summary>
        public AudioClip Clip(string clipName)
        {
            return library.TryGetValue(clipName, out var clip) ? clip : null;
        }

        private void Play(AudioSource source, string clipName, float volume, float pitch)
        {
            if (source == null || !library.TryGetValue(clipName, out var clip) || clip == null)
            {
                return;
            }

            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(
            TutorialMission tutorialMission,
            TutorialHud tutorialHud,
            AudioSource sfx,
            AudioSource ui,
            AudioClip[] library,
            AudioMixer audioMixer,
            float ambienceTrim)
        {
            mission = tutorialMission;
            hud = tutorialHud;
            sfxSource = sfx;
            uiSource = ui;
            clips = library;
            mixer = audioMixer;
            ambienceTrimDecibels = ambienceTrim;
        }
    }
}
