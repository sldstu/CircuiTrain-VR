using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// A motor that obeys the circuit. The refrigerator and the electric fan only run while the
    /// breaker is closed; kill it and they wind down over about a second, pitch and volume falling
    /// together the way a motor actually coasts to a stop. Restoring power spins them back up.
    ///
    /// <para>
    /// This is the moment the house stops being scenery: switching off one breaker makes the
    /// whole building go quiet, and switching it back on makes it audibly wake up.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class ApplianceAudio : MonoBehaviour
    {
        private const float SpinDownSeconds = 1.2f;
        private const float SpinUpSeconds = 0.8f;

        [SerializeField] private TutorialMission mission;

        [SerializeField]
        [Tooltip("Volume when the motor is at full speed.")]
        private float runningVolume = 0.4f;

        [SerializeField]
        [Tooltip("How far the pitch falls as the motor coasts down.")]
        private float stoppedPitch = 0.25f;

        private AudioSource source;
        private float speed;

        /// <summary>0 while dead, 1 at full speed. The director scales this by the ambience duck.</summary>
        public float CurrentVolume => runningVolume * speed;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (mission == null)
            {
                mission = Object.FindAnyObjectByType<TutorialMission>();
            }

            source.loop = true;
            source.playOnAwake = false;
            speed = 0f;
        }

        private void Update()
        {
            bool powered = mission != null && mission.BreakerOn;
            float rate = powered ? 1f / SpinUpSeconds : 1f / SpinDownSeconds;
            speed = Mathf.MoveTowards(speed, powered ? 1f : 0f, rate * Time.deltaTime);

            if (speed <= 0.001f)
            {
                if (source.isPlaying)
                {
                    source.Stop();
                }

                return;
            }

            if (!source.isPlaying)
            {
                source.Play();
            }

            // Pitch and volume fall together — that is what makes it read as coasting rather
            // than as someone pulling a fader down. The motor owns its own level; the ambience
            // group handles ducking above it.
            source.pitch = Mathf.Lerp(stoppedPitch, 1f, speed);
            source.volume = CurrentVolume;
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, float volume)
        {
            mission = tutorialMission;
            runningVolume = volume;
        }
    }
}
