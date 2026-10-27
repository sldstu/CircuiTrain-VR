using CircuiTrain.UI.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The player's settings from the pause menu: overall volume, music, room ambience, menu sounds and
    /// camera shake. Kept on this device with PlayerPrefs and applied when the game starts. Until
    /// a setting is changed the game sounds exactly as it was mixed.
    /// </summary>
    public static class GameSettings
    {
        const string Prefix = "circuitrain.settings.";
        public const string VolumeKey = Prefix + "volume";
        public const int Steps = 10;

        /// <summary>Overall volume, 0 to 10.</summary>
        public static int Volume
        {
            get => PlayerPrefs.GetInt(Prefix + "volume", 10);
            set { PlayerPrefs.SetInt(Prefix + "volume", Mathf.Clamp(value, 0, Steps)); PlayerPrefs.Save(); Apply(); }
        }

        /// <summary>Room ambience, 0 to 10.</summary>
        public static int Ambience
        {
            get => PlayerPrefs.GetInt(Prefix + "ambience", 7);
            set { PlayerPrefs.SetInt(Prefix + "ambience", Mathf.Clamp(value, 0, Steps)); PlayerPrefs.Save(); Apply(); }
        }

        /// <summary>Background music, 0 to 10. It starts at 6: quiet under the room and the voices.</summary>
        public static int Music
        {
            get => PlayerPrefs.GetInt(Prefix + "music", 6);
            set { PlayerPrefs.SetInt(Prefix + "music", Mathf.Clamp(value, 0, Steps)); PlayerPrefs.Save(); }
        }

        /// <summary>The characters' voices, 0 to 10.</summary>
        public static int Voices
        {
            get => PlayerPrefs.GetInt(Prefix + "voices", 10);
            set { PlayerPrefs.SetInt(Prefix + "voices", Mathf.Clamp(value, 0, Steps)); PlayerPrefs.Save(); }
        }

        /// <summary>Clicks and hover sounds on buttons.</summary>
        public static bool MenuSounds
        {
            get => PlayerPrefs.GetInt(Prefix + "menu-sounds", 1) == 1;
            set { PlayerPrefs.SetInt(Prefix + "menu-sounds", value ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        }

        /// <summary>The camera shakes on sparks and short circuits.</summary>
        public static bool CameraShake
        {
            get => PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            set { PlayerPrefs.SetInt(Prefix + "shake", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The smallest and largest text size, in percent, and one press of the setting.</summary>
        public const int MinTextSize = 100, MaxTextSize = 160, TextSizeStep = 10;
#if UNITY_ANDROID || UNITY_IOS
        // A phone's screen is small: everything starts bigger there.
        const int DefaultTextSize = 130;
#else
        const int DefaultTextSize = 100;
#endif

        /// <summary>How big every screen's text and buttons are, in percent.</summary>
        public static int TextSize
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "text-size", DefaultTextSize), MinTextSize, MaxTextSize);
            set { PlayerPrefs.SetInt(Prefix + "text-size", Mathf.Clamp(value, MinTextSize, MaxTextSize)); PlayerPrefs.Save(); }
        }

        public const string ControllerOnScreenKey = Prefix + "controller-on-screen";

        /// <summary>
        /// A copy of the PS4 controller on the screen while one is connected: its buttons light up when pressed.
        /// Off until the player turns it on (Tool basics' controller card, or Settings), so players who know
        /// the controller keep the whole screen.
        /// </summary>
        public static bool ControllerOnScreen
        {
            get => PlayerPrefs.GetInt(ControllerOnScreenKey, 0) == 1;
            set { PlayerPrefs.SetInt(ControllerOnScreenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Apply()
        {
            AudioListener.volume = Volume / (float)Steps;
            if (UiSoundDirector.Instance != null && PlayerPrefs.HasKey(Prefix + "menu-sounds")) UiSoundDirector.Instance.Muted = !MenuSounds;
            var bank = Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            AudioMixer mixer = bank != null && bank.effectsBus != null ? bank.effectsBus.audioMixer : null;
            // The room's ambience keeps its authored level until the player sets it.
            if (mixer != null && PlayerPrefs.HasKey(Prefix + "ambience"))
            {
                float level = Ambience / (float)Steps;
                mixer.SetFloat("AmbienceVolume", level <= .001f ? -80f : Mathf.Log10(level) * 20f);
            }
        }
    }
}
