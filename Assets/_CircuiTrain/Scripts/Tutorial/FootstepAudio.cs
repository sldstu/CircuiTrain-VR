using UnityEngine;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Footsteps driven by distance travelled, not by a timer — a timer desyncs the moment the
    /// learner starts sprinting, and the mismatch between stride and sound is exactly the kind of
    /// thing that makes a space feel fake. A ray straight down picks the surface, so the bedroom
    /// sounds like boards and the rest of the house sounds like concrete.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class FootstepAudio : MonoBehaviour
    {
        private const float WalkStride = 0.55f;
        private const float SprintStride = 0.38f;
        private const float SprintSpeed = 3.4f;

        [SerializeField] private AudioSource source;

        [SerializeField]
        [Tooltip("Kept well under everything else — footsteps should be felt, not listened to.")]
        private float volume = 0.45f;

        [SerializeField] private string[] concreteClips;
        [SerializeField] private string[] woodClips;

        [SerializeField]
        [Tooltip("Anything whose name contains this counts as a boarded floor.")]
        private string woodSurfaceTag = "Bedroom";

        private CharacterController controller;
        private Vector3 lastPosition;
        private float distance;
        private string lastClip;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            lastPosition = transform.position;
        }

        private void Update()
        {
            // Horizontal distance only: standing on a slope must not tick the counter over.
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;

            if (!controller.isGrounded)
            {
                return;
            }

            distance += delta.magnitude;
            float stride = controller.velocity.magnitude > SprintSpeed ? SprintStride : WalkStride;
            if (distance < stride)
            {
                return;
            }

            distance = 0f;
            Step();
        }

        private void Step()
        {
            var director = AudioDirector.Instance;
            if (director == null || source == null)
            {
                return;
            }

            var names = OnWood() ? woodClips : concreteClips;
            if (names == null || names.Length == 0)
            {
                return;
            }

            // Never the same clip twice running — a repeat is the tell that it is a recording.
            string pick = names[Random.Range(0, names.Length)];
            if (names.Length > 1)
            {
                int guard = 0;
                while (pick == lastClip && guard++ < 8)
                {
                    pick = names[Random.Range(0, names.Length)];
                }
            }

            lastClip = pick;

            var clip = director.Clip(pick);
            if (clip == null)
            {
                return;
            }

            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clip, volume * Random.Range(0.8f, 1f));
        }

        private bool OnWood()
        {
            if (!Physics.Raycast(transform.position, Vector3.down, out var hit, 2f))
            {
                return false;
            }

            // The bedroom floor slab is named for the room it is in.
            return hit.collider != null && hit.collider.name.Contains(woodSurfaceTag);
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(AudioSource stepSource, string[] concrete, string[] wood, string woodName)
        {
            source = stepSource;
            concreteClips = concrete;
            woodClips = wood;
            woodSurfaceTag = woodName;
        }
    }
}
