using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI.Audio
{
    /// <summary>
    /// Plays the UI's sound cues, and is the single place that knows a violation sounds different
    /// from a completed objective.
    ///
    /// <para>
    /// Two ways in. Widgets call <see cref="Play"/> directly (that is what <see cref="UiButtonSfx"/>
    /// does for hover and press). Session feedback — objective complete, PEC violation — is not
    /// pushed by any widget: this component subscribes to <see cref="ISessionStateProvider"/>
    /// itself. That matters, because those two cues must fire whether the event came from a button,
    /// from the rig, or from the rule engine, and no screen should have to remember to play them.
    /// </para>
    ///
    /// <para>
    /// Cues play through one pooled <see cref="AudioSource"/> with <c>PlayOneShot</c>, so
    /// overlapping cues mix rather than cutting each other off, and the source is set to 2D
    /// (<c>spatialBlend</c> 0) — UI sound must not attenuate with the listener's position in a VR
    /// scene.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class UiSoundDirector : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("The sound palette. Required — without it this component plays nothing.")]
        private UiSoundKit kit;

        [SerializeField]
        [Tooltip("Supplies the session whose objective and violation events are sounded. Optional: leave empty for a menu-only scene.")]
        [Style.OptionalReference("menu-only scenes have no session to listen to")]
        private UiServices services;

        [Header("Levels")]
        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("Master multiplier over every cue's own volume.")]
        private float masterVolume = 1f;

        [SerializeField]
        [Tooltip("Silences everything. Wired to the options screen's UI-sound toggle when one exists.")]
        private bool muted;

        /// <summary>
        /// The most recently enabled director. Widgets built by the scene builders resolve their
        /// director through their own serialized reference; this is the fallback for anything
        /// spawned at runtime that has no reference to wire.
        /// </summary>
        public static UiSoundDirector Instance { get; private set; }

        private AudioSource source;
        private ISessionStateProvider session;
        private bool isSubscribed;
        private float lastPlay=-100f;
        public int PlaybackCount { get; private set; }
        public UiSoundKit.Cue LastCue { get; private set; }
        public AudioClip LastClip { get; private set; }

        /// <summary>Silences or unsilences every UI cue.</summary>
        public bool Muted
        {
            get => muted;
            set => muted = value;
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;

            if (services == null)
            {
                services = FindAnyObjectByType<UiServices>();
            }

            if (kit == null)
            {
                Debug.LogWarning("[UiSoundDirector] No UiSoundKit assigned — the UI will be silent. " +
                                 "Run CircuiTrain > Setup > Build UI Sound Kit.");
            }
        }

        private void OnEnable()
        {
            Instance = this;
            Subscribe();
        }

        private void Start()
        {
            // UiServices resolves its providers in Awake, which Unity does not order against this
            // component's OnEnable. Subscribe is idempotent.
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Plays one variant of <paramref name="cue"/>. Silent, without warning, if the bank is empty.</summary>
        public void Play(UiSoundKit.Cue cue)
        {
            if (muted || kit == null || source == null)
            {
                return;
            }

            AudioClip clip = kit.Pick(cue);
            if (clip == null)
            {
                return;
            }

            // A world action and the provider can announce the same completion in one frame.
            if(cue==LastCue && Time.unscaledTime-lastPlay<.07f) return;

            // Jitter is applied to the shared source, so it colours this one-shot and any that
            // overlap it. That is acceptable for short UI blips and avoids pooling a source per cue.
            source.pitch = kit.PitchJitter > 0f
                ? 1f + Random.Range(-kit.PitchJitter, kit.PitchJitter)
                : 1f;

            source.PlayOneShot(clip, Mathf.Clamp01(kit.VolumeFor(cue) * masterVolume));
            LastCue=cue; LastClip=clip; lastPlay=Time.unscaledTime; PlaybackCount++;
        }

        /// <summary>Plays <paramref name="cue"/> through the active director, if there is one.</summary>
        public static void PlayGlobal(UiSoundKit.Cue cue)
        {
            if (Instance != null)
            {
                Instance.Play(cue);
            }
        }

        private void HandleObjectiveCompleted(ObjectiveStatus completed)
        {
            Play(UiSoundKit.Cue.Confirm);
        }

        private void HandleViolationRaised(ViolationInfo violation)
        {
            Play(UiSoundKit.Cue.Error);
        }

        private void Subscribe()
        {
            if (isSubscribed || services == null)
            {
                return;
            }

            session = services.Session;
            if (session == null)
            {
                return;
            }

            session.OnObjectiveCompleted += HandleObjectiveCompleted;
            session.OnViolationRaised += HandleViolationRaised;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || session == null)
            {
                return;
            }

            session.OnObjectiveCompleted -= HandleObjectiveCompleted;
            session.OnViolationRaised -= HandleViolationRaised;
            isSubscribed = false;
        }
    }
}
