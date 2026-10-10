using CircuiTrain.Session;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The in-mission pause overlay: Resume, Retry Mission, and Retry from Checkpoint.
    ///
    /// <para>
    /// <b>The two retries are deliberately separate actions.</b> "Retry Mission" throws the whole
    /// attempt away and begins it again from the start — every objective, the timer, integrity, and
    /// the hazard count all reset. "Retry from Checkpoint" rewinds to the last checkpoint inside
    /// the attempt, keeping the progress before it. Collapsing them into one button would force a
    /// learner who wants to redo one termination to redo the entire module, which is exactly the
    /// friction that stops people practising the step they are actually weak at.
    /// </para>
    ///
    /// <para>
    /// <b>This is an overlay, not a <see cref="UiScreen"/>.</b> It sits above the HUD and the HUD
    /// stays visible behind it, so pausing does not tear down the session the way a screen
    /// transition would. It is therefore not registered with
    /// <see cref="ScreenFlowController"/>.
    /// </para>
    ///
    /// <para>
    /// <b>Input.</b> The overlay is opened by its own button. The project is set to the new Input
    /// System exclusively (<c>activeInputHandler: 1</c>), so no legacy key polling is done here; a
    /// keyboard or controller binding would need an action added to
    /// <c>InputSystem_Actions.inputactions</c> and routed in.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PauseOverlay : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        [Tooltip("Supplies the session being paused. Required.")]
        private UiServices services;

        [SerializeField]
        [Tooltip("Supplies the checkpoint that 'Retry from Checkpoint' returns to. Required for that button to be usable.")]
        private CheckpointManager checkpoints;

        [Header("Toggle")]
        [SerializeField]
        [Tooltip("HUD button that opens the overlay. Uses the kit's pause_button art.")]
        private Button toggleButton;

        [SerializeField]
        [Tooltip("Icon on the toggle button, swapped between the pause and play sprites.")]
        [Style.OptionalReference("a static pause icon is acceptable")]
        private Image toggleIcon;

        [SerializeField]
        [Style.OptionalReference("only needed when toggleIcon is set")]
        private Sprite pauseSprite;

        [SerializeField]
        [Style.OptionalReference("only needed when toggleIcon is set")]
        private Sprite playSprite;

        [Header("Overlay")]
        [SerializeField]
        [Tooltip("Root of the dimmed overlay. Toggled active with the pause state.")]
        private GameObject overlayRoot;

        [SerializeField]
        [Tooltip("RESUME — closes the overlay and lets the attempt continue. Uses the kit's play_button art.")]
        private Button resumeButton;

        [SerializeField]
        [Tooltip("RETRY MISSION — restarts the whole attempt from the beginning. Uses the kit's stop_button art.")]
        private Button retryMissionButton;

        [SerializeField]
        [Tooltip("RETRY FROM CHECKPOINT — rewinds to the last checkpoint inside this attempt.")]
        private Button retryCheckpointButton;

        [SerializeField]
        [Tooltip("Names the checkpoint that would be restored, quoting its own label.")]
        [Style.OptionalReference("the checkpoint button can stand alone")]
        private Text checkpointLabel;

        [SerializeField]
        [Tooltip("Names the mission being paused.")]
        [Style.OptionalReference("the overlay heading may be static")]
        private Text missionLabel;

        [Header("Behaviour")]
        [SerializeField]
        [Tooltip("Freeze the game clock while paused. The session timer runs on scaled time, so this is what actually stops it counting.")]
        private bool freezeTimeScale = true;

        [Header("Audio")]
        [SerializeField]
        [Tooltip("Plays the same button press cue for pause, resume, and retry.")]
        [Style.OptionalReference("falls back to UiSoundDirector.Instance")]
        private Audio.UiSoundDirector sound;

        private CanvasGroup canvasGroup;
        private ISessionStateProvider session;
        private float timeScaleBeforePause = 1f;

        /// <summary>True while the overlay is showing and the attempt is held.</summary>
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();

            if (services == null)
            {
                services = FindAnyObjectByType<UiServices>();
            }

            if (checkpoints == null)
            {
                checkpoints = FindAnyObjectByType<CheckpointManager>();
            }

            Bind(toggleButton, TogglePause, nameof(toggleButton));
            Bind(resumeButton, Resume, nameof(resumeButton));
            Bind(retryMissionButton, RetryMission, nameof(retryMissionButton));
            Bind(retryCheckpointButton, RetryFromCheckpoint, nameof(retryCheckpointButton));
        }

        private void Start()
        {
            // UiServices resolves its providers in Awake; reading Session here avoids depending on
            // component execution order.
            session = services != null ? services.Session : null;

            SetOverlayVisible(false);
        }

        private void OnDisable()
        {
            // A disabled overlay must not leave the game frozen.
            if (IsPaused)
            {
                RestoreTimeScale();
                IsPaused = false;
            }
        }

        /// <summary>Opens the overlay if it is closed, closes it if it is open.</summary>
        public void TogglePause()
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        /// <summary>Holds the attempt and shows the overlay.</summary>
        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }

            IsPaused = true;

            if (freezeTimeScale)
            {
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
            }

            RefreshOverlayContents();
            SetOverlayVisible(true);
            Play(Audio.UiSoundKit.Cue.Press);
        }

        /// <summary>Closes the overlay and lets the attempt continue exactly where it was.</summary>
        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            IsPaused = false;
            RestoreTimeScale();
            SetOverlayVisible(false);
            Play(Audio.UiSoundKit.Cue.Press);
        }

        /// <summary>
        /// Restarts the attempt from the very beginning: every objective, the timer, Electrical
        /// Integrity, and the hazard count reset, and this attempt's checkpoints are discarded.
        /// </summary>
        public void RetryMission()
        {
            string missionId = ResolveSession()?.ActiveMissionId;
            if (string.IsNullOrEmpty(missionId))
            {
                Debug.LogWarning("[PauseOverlay] Retry Mission pressed with no active mission — nothing to restart.");
                return;
            }

            Debug.Log($"[PauseOverlay] Retry Mission — restarting '{missionId}' from the beginning.");

            // Order matters: clear first, so the manager treats the new BeginSession as a fresh
            // attempt and captures its own mission-start checkpoint rather than keeping the old run's.
            if (checkpoints != null)
            {
                checkpoints.Clear();
            }

            session.BeginSession(missionId);

            IsPaused = false;
            RestoreTimeScale();
            SetOverlayVisible(false);
            Play(Audio.UiSoundKit.Cue.Press);
        }

        /// <summary>
        /// Rewinds to the last checkpoint captured inside this attempt, keeping the progress made
        /// before it. Does nothing but warn if the session cannot be rewound — it deliberately does
        /// <i>not</i> silently fall back to a full restart, because a learner who asked for a
        /// checkpoint retry and got their whole attempt wiped would have no way to tell what
        /// happened.
        /// </summary>
        public void RetryFromCheckpoint()
        {
            if (checkpoints == null)
            {
                Debug.LogWarning("[PauseOverlay] No CheckpointManager assigned — 'Retry from Checkpoint' cannot work.");
                return;
            }

            if (!checkpoints.RestoreLatest())
            {
                Debug.LogWarning("[PauseOverlay] Checkpoint restore was refused. Staying paused; use Retry Mission to start over.");
                RefreshOverlayContents();
                Play(Audio.UiSoundKit.Cue.Error);
                return;
            }

            IsPaused = false;
            RestoreTimeScale();
            SetOverlayVisible(false);
            Play(Audio.UiSoundKit.Cue.Press);
        }

        private void RefreshOverlayContents()
        {
            ISessionStateProvider active = ResolveSession();

            if (missionLabel != null)
            {
                string missionId = active?.ActiveMissionId;
                MissionInfo info = !string.IsNullOrEmpty(missionId) && services != null && services.Missions != null
                    ? services.Missions.GetMission(missionId)
                    : null;

                // The mission's own title, never a paraphrase.
                missionLabel.text = info != null ? info.Title : string.Empty;
            }

            bool canRestore = checkpoints != null && checkpoints.CanRestore;

            if (retryCheckpointButton != null)
            {
                // Disabled rather than hidden: the learner should be able to see that checkpoint
                // retry exists and is simply not available yet.
                retryCheckpointButton.interactable = canRestore;
            }

            if (checkpointLabel != null)
            {
                MissionCheckpoint latest = checkpoints != null ? checkpoints.Latest : null;
                checkpointLabel.text = canRestore && latest != null
                    ? latest.Label
                    : "No checkpoint reached yet";
            }

            if (retryMissionButton != null)
            {
                retryMissionButton.interactable = active != null && !string.IsNullOrEmpty(active.ActiveMissionId);
            }
        }

        private void SetOverlayVisible(bool visible)
        {
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(visible);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }

            if (toggleIcon != null)
            {
                Sprite next = visible ? playSprite : pauseSprite;
                if (next != null)
                {
                    toggleIcon.sprite = next;
                }
            }
        }

        private void RestoreTimeScale()
        {
            if (freezeTimeScale)
            {
                Time.timeScale = timeScaleBeforePause <= 0f ? 1f : timeScaleBeforePause;
            }
        }

        private ISessionStateProvider ResolveSession()
        {
            if (session == null && services != null)
            {
                session = services.Session;
            }

            return session;
        }

        private void Play(Audio.UiSoundKit.Cue cue)
        {
            if (sound != null)
            {
                sound.Play(cue);
                return;
            }

            Audio.UiSoundDirector.PlayGlobal(cue);
        }

        private void Bind(Button button, UnityEngine.Events.UnityAction action, string fieldName)
        {
            if (button == null)
            {
                Debug.LogWarning($"[PauseOverlay] '{fieldName}' is not assigned — that action is unavailable.");
                return;
            }

            button.onClick.AddListener(action);
            var sfx = button.GetComponent<Audio.UiButtonSfx>() ?? button.gameObject.AddComponent<Audio.UiButtonSfx>();
            sfx.Configure(sound, false);
        }
    }
}
