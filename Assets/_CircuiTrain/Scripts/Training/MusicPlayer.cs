using CircuiTrain.UI;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Background music: the home theme on the menus and the map, each location's own track in its
    /// missions, the boss track for a boss fight (Archibald has his own), and the ending's track for
    /// the ending. Tracks crossfade. It plays quietly under the room's sounds and voices, quieter still
    /// while the game is paused, and follows the Music setting. The tracks stream from Resources/Music.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        /// <summary>The loudest the music ever plays, before the player's Music setting: well under the room and the voices.</summary>
        public const float Ceiling = .32f;
        const float FadeSeconds = 1.6f, PausedLevel = .45f;

        static MusicPlayer instance;
        AudioSource current, previous;
        string currentTrack = "";
        float fade = 1, previousStart;
        ScreenFlowController flow;
        ProductionTrainingProvider provider;
        MainWorkshopExperience room;
        float lookAgain;

        /// <summary>The track playing now ("home", "l1" to "l5", "boss", "arch", "ending"), for checks.</summary>
        public static string Track => instance != null ? instance.currentTrack : "";
        /// <summary>The music's volume right now, after the Music setting and pausing.</summary>
        public static float Level => instance != null && instance.current != null ? instance.current.volume : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null || Resources.Load<AudioClip>("Music/home") == null) return;
            var go = new GameObject("Background music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
        }

        void Awake()
        {
            current = Source(); previous = Source();
        }

        AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true; source.playOnAwake = false; source.spatialBlend = 0; source.priority = 32; source.volume = 0;
            return source;
        }

        void Update()
        {
            if (Time.unscaledTime >= lookAgain)
            {
                // Found again now and then: the screens and the workshop live in the scene, not with the music.
                lookAgain = Time.unscaledTime + 2;
                if (flow == null) flow = FindAnyObjectByType<ScreenFlowController>();
                if (provider == null) provider = FindAnyObjectByType<ProductionTrainingProvider>();
                if (room == null) room = FindAnyObjectByType<MainWorkshopExperience>();
            }
            string wanted = Wanted();
            if (wanted != currentTrack) Switch(wanted);

            fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / FadeSeconds);
            var session = provider != null ? provider.Training : null;
            bool paused = session != null && session.Paused || room != null && room.PauseMenuOpen;
            float level = Ceiling * GameSettings.Music / (float)GameSettings.Steps * (paused ? PausedLevel : 1);
            current.volume = Mathf.MoveTowards(current.volume, level * fade, Time.unscaledDeltaTime * .6f);
            previous.volume = previousStart * (1 - fade);
            if (fade >= 1 && previous.isPlaying) previous.Stop();
        }

        /// <summary>The track for where the player is now.</summary>
        string Wanted()
        {
            // The intro video has its own sound: the music starts after it.
            if (IntroSplash.Playing) return "";
            var cinematic = room != null ? room.BoardCinematic : null;
            if (cinematic != null && cinematic.Current == MainBoardCinematic.Kind.Ending) return "ending";
            if (flow == null || flow.CurrentScreenId != ScreenId.Training) return "home";
            var session = provider != null ? provider.Training : null;
            string mission = session?.MissionId ?? "";
            bool fight = session != null && session.Stage == TrainingStage.Assessment
                || cinematic != null && (cinematic.Current == MainBoardCinematic.Kind.Entrance || cinematic.Current == MainBoardCinematic.Kind.RevvyEntrance
                    || cinematic.Current == MainBoardCinematic.Kind.FloaterEntrance || cinematic.Current == MainBoardCinematic.Kind.OverloadEntrance
                    || cinematic.Current == MainBoardCinematic.Kind.ArchibaldEntrance);
            if (fight && mission == BoardAssessment.ArchibaldMissionId) return "arch";
            if (fight && BoardAssessment.BossName(mission) != null) return "boss";
            if (BoardAssessment.IsPower(mission)) return "l5";
            if (BoardAssessment.IsFactory(mission)) return "l4";
            if (BoardAssessment.IsSchool(mission)) return "l3";
            if (BoardAssessment.IsResidential(mission)) return "l2";
            return "l1";
        }

        void Switch(string track)
        {
            var clip = Resources.Load<AudioClip>("Music/" + track);
            currentTrack = track;
            // The old track fades out on the spare source while the new one fades in.
            (previous, current) = (current, previous);
            previousStart = previous.volume;
            fade = 0;
            current.Stop(); current.clip = clip; current.volume = 0;
            current.loop = track != "ending";
            if (clip != null) current.Play();
        }
    }
}
