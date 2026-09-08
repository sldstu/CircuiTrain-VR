using UnityEngine;

namespace CircuiTrain.UI.Audio
{
    /// <summary>
    /// The UI's sound palette in one asset: which clips play for hover, press, toggle, objective
    /// confirmation, and PEC violation feedback.
    ///
    /// <para>
    /// Each slot is an array rather than a single clip because these are Kenney's numbered variant
    /// sets (rollover1-6, click1-5, switch_001-007, confirmation_001-004, error_001-008). Playing a
    /// random variant, never the same one twice running, is what stops a UI sound turning into a
    /// machine-gun rattle when a learner clicks through a list. The alternative — one fixed clip —
    /// is what makes menu audio grating.
    /// </para>
    ///
    /// <para>
    /// This mirrors how <see cref="Style.UIStyleKit"/> centralises the visual language: nothing
    /// hardcodes a clip, so retuning the UI's sound is editing one asset.
    /// </para>
    ///
    /// <para>Source clips are Kenney's Interface Sounds and UI Audio packs, both CC0.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "UiSoundKit", menuName = "CircuiTrain/UI Sound Kit")]
    public class UiSoundKit : ScriptableObject
    {
        /// <summary>Which sound a caller wants. Kept as an enum so callers never name a clip.</summary>
        public enum Cue
        {
            /// <summary>Pointer entered a button. Quietest cue in the set.</summary>
            Hover,

            /// <summary>Button pressed.</summary>
            Press,

            /// <summary>A toggle, switch, or tool slot changed state.</summary>
            Toggle,

            /// <summary>An objective completed, or wiring was confirmed correct.</summary>
            Confirm,

            /// <summary>A PEC violation was raised, or wiring was rejected.</summary>
            Error
        }

        [Header("Banks (Kenney, CC0)")]
        [Tooltip("Button hover. Kenney ui-audio/rollover1-6.")]
        public AudioClip[] Hover;

        [Tooltip("Button press. Kenney ui-audio/click1-5.")]
        public AudioClip[] Press;

        [Tooltip("Toggle / switch interactions. Kenney interface-sounds/switch_001-007.")]
        public AudioClip[] Toggle;

        [Tooltip("Objective complete / correct wiring. Kenney interface-sounds/confirmation_001-004.")]
        public AudioClip[] Confirm;

        [Tooltip("PEC violation / incorrect wiring. Kenney interface-sounds/error_001-008.")]
        public AudioClip[] Error;

        [Header("Levels")]
        [Tooltip("Hover is the most frequently triggered cue, so it sits well below the others.")]
        [Range(0f, 1f)]
        public float HoverVolume = 0.35f;

        [Range(0f, 1f)]
        public float PressVolume = 0.7f;

        [Range(0f, 1f)]
        public float ToggleVolume = 0.7f;

        [Range(0f, 1f)]
        public float ConfirmVolume = 0.85f;

        [Range(0f, 1f)]
        public float ErrorVolume = 0.9f;

        [Header("Variation")]
        [Tooltip("Random pitch spread applied to each play, widening the variant set further. 0 disables it.")]
        [Range(0f, 0.3f)]
        public float PitchJitter = 0.06f;

        // Index of the variant played last per bank, so the next pick can avoid repeating it.
        private readonly int[] lastPicked = new int[5];

        /// <summary>The clips backing <paramref name="cue"/>, or null when that bank is empty.</summary>
        public AudioClip[] BankFor(Cue cue)
        {
            switch (cue)
            {
                case Cue.Hover: return Hover;
                case Cue.Press: return Press;
                case Cue.Toggle: return Toggle;
                case Cue.Confirm: return Confirm;
                case Cue.Error: return Error;
                default: return null;
            }
        }

        /// <summary>Playback volume for <paramref name="cue"/>.</summary>
        public float VolumeFor(Cue cue)
        {
            switch (cue)
            {
                case Cue.Hover: return HoverVolume;
                case Cue.Press: return PressVolume;
                case Cue.Toggle: return ToggleVolume;
                case Cue.Confirm: return ConfirmVolume;
                case Cue.Error: return ErrorVolume;
                default: return 1f;
            }
        }

        /// <summary>
        /// A random clip from <paramref name="cue"/>'s bank, never the same one twice in a row when
        /// the bank has more than one entry. Returns null if the bank is empty or unassigned.
        /// </summary>
        public AudioClip Pick(Cue cue)
        {
            AudioClip[] bank = BankFor(cue);
            if (bank == null || bank.Length == 0)
            {
                return null;
            }

            if (bank.Length == 1)
            {
                return bank[0];
            }

            int index;
            int guard = 0;
            do
            {
                index = Random.Range(0, bank.Length);
            }
            while (index == lastPicked[(int)cue] && ++guard < 8);

            lastPicked[(int)cue] = index;
            return bank[index];
        }
    }
}
