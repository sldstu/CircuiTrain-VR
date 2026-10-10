using UnityEngine;

namespace CircuiTrain.UI.Audio
{
    /// <summary>
    /// The UI's sound palette in one asset: which clips play for hover, press, toggle, objective
    /// confirmation, and PEC violation feedback.
    ///
    /// <para>
    /// Each UI type has one consistent sound. Arrays are retained so existing scene and asset
    /// references remain compatible; only the first assigned clip is used, including in older
    /// palettes that contain several variants.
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

        [Header("One clip per UI type (Kenney, CC0)")]
        [Tooltip("Button hover. The first assigned clip is used for every hover.")]
        public AudioClip[] Hover;

        [Tooltip("Button press. The first assigned clip is used for every press.")]
        public AudioClip[] Press;

        [Tooltip("Toggle / tool selection. The first assigned clip is used for every change.")]
        public AudioClip[] Toggle;

        [Tooltip("Objective complete / correct wiring. The first assigned clip is used every time.")]
        public AudioClip[] Confirm;

        [Tooltip("Rejected action / incorrect wiring. The first assigned clip is used every time.")]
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

        // Retained for compatibility with previously serialized kits. UI playback is fixed at 1.
        [HideInInspector]
        public float PitchJitter;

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
        /// The same first assigned clip for <paramref name="cue"/> on every call. Returns null
        /// when the cue has no assigned clip.
        /// </summary>
        public AudioClip Pick(Cue cue)
        {
            AudioClip[] bank = BankFor(cue);
            if (bank == null || bank.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < bank.Length; i++)
            {
                if (bank[i] != null)
                {
                    return bank[i];
                }
            }
            return null;
        }
    }
}
