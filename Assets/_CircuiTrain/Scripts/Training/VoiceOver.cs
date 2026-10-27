using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The characters' voices. Every spoken line is a file in Resources/Voices named by a hash of the
    /// voice and the line's text, made by Tools/Generate_Voice_Lines.py with the cast's Azure voices.
    /// A line shows on screen exactly as before; its voice plays when there is a file for it. In the
    /// Editor every line that has no file yet is written to Docs/Voices/Voice_Lines.tsv, so playing
    /// (or running the walkthroughs) collects the script for the generator.
    /// One line plays at a time: a new line, a cleared line or a skip stops the one before.
    /// </summary>
    public static class VoiceOver
    {
        const string ListPath = "Docs/Voices/Voice_Lines.tsv";
        static VoicePlayer player;
        static string dialogue = "", caption = "";
        static bool dialogueSpeaking;
        static readonly Dictionary<string, int> lastTaunt = new Dictionary<string, int>();

        /// <summary>A cinematic is playing: the dialogue box's lines stay silent until it ends.</summary>
        public static bool CinematicActive { get; private set; }

        /// <summary>A line is still being spoken (a cinematic waits for it before its next caption).</summary>
        public static bool Holding => player != null && player.Speaking;

        /// <summary>A line in the dialogue box, by the speaker its label names.</summary>
        public static void Dialogue(string voice, string text)
        {
            if (CinematicActive) { dialogue = ""; return; }
            string id = voice + "|" + text;
            if (id == dialogue) return;
            dialogue = id;
            // A cleared box silences only its own line, not a boss's taunt.
            if (string.IsNullOrWhiteSpace(text) && !dialogueSpeaking) return;
            Speak(voice, text);
            dialogueSpeaking = true;
        }

        /// <summary>A cinematic's caption, by the character it names or else the narrator.</summary>
        public static void Caption(string voice, string text)
        {
            string id = voice + "|" + text;
            if (id == caption) return;
            caption = id;
            // A cleared caption does not cut a line short: the cinematic already waited for it.
            if (string.IsNullOrWhiteSpace(text)) return;
            Speak(voice, text);
            dialogueSpeaking = false;
        }

        /// <summary>A boss's taunt, spoken only (nothing shows in a boss fight), after its laugh.</summary>
        public static void Taunt(string voice, string[] lines, float delay)
        {
            if (CinematicActive || lines == null || lines.Length == 0) return;
#if UNITY_EDITOR
            foreach (var line in lines) Clip(voice, line);
#endif
            lastTaunt.TryGetValue(voice, out int last);
            int pick = lines.Length == 1 ? 0 : (last + 1 + Random.Range(0, lines.Length - 1)) % lines.Length;
            lastTaunt[voice] = pick;
            var clip = Clip(voice, lines[pick]);
            if (clip == null) return;
            Player().Play(clip, delay);
            dialogueSpeaking = false;
        }

        public static void BeginCinematic() { CinematicActive = true; caption = ""; Stop(); }
        public static void EndCinematic() { CinematicActive = false; caption = dialogue = ""; Stop(); }
        public static void Stop() { if (player != null) player.Stop(); }

        static void Speak(string voice, string text)
        {
            Stop();
            if (string.IsNullOrEmpty(voice) || string.IsNullOrWhiteSpace(text)) return;
            var clip = Clip(voice, text);
            if (clip != null) Player().Play(clip, 0);
        }

        static AudioClip Clip(string voice, string text)
        {
            string key = Key(voice, text);
            var clip = Resources.Load<AudioClip>("Voices/" + key);
#if UNITY_EDITOR
            if (clip == null) Record(key, voice, text);
#endif
            return clip;
        }

        /// <summary>The file name of a line: FNV-1a (64 bit) of "voice|text" in UTF-8, as 16 hex digits.</summary>
        public static string Key(string voice, string text)
        {
            ulong hash = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(voice + "|" + text)) { hash ^= b; hash *= 1099511628211UL; }
            return hash.ToString("x16");
        }

        static VoicePlayer Player()
        {
            if (player != null) return player;
            var go = new GameObject("Voices");
            Object.DontDestroyOnLoad(go);
            player = go.AddComponent<VoicePlayer>();
            return player;
        }

#if UNITY_EDITOR
        static HashSet<string> recorded;

        static void Record(string key, string voice, string text)
        {
            if (recorded == null)
            {
                recorded = new HashSet<string>();
                if (File.Exists(ListPath))
                    foreach (var row in File.ReadAllLines(ListPath)) recorded.Add(row.Split('\t')[0]);
            }
            if (!recorded.Add(key)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ListPath));
            File.AppendAllText(ListPath, key + "\t" + voice + "\t" + text.Replace("\t", " ").Replace("\n", " ") + "\n");
        }
#endif
    }

    /// <summary>Plays the voice lines: one at a time, quiet while the game is paused, at the Voices setting's level.</summary>
    public sealed class VoicePlayer : MonoBehaviour
    {
        AudioSource source;
        AudioClip clip;
        float startAt = -1;
        bool paused;

        /// <summary>A line is playing, waiting to start, or held by the pause menu.</summary>
        public bool Speaking => clip != null && (startAt >= 0 || paused || (source.isPlaying && source.time < clip.length - .12f));

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0; source.priority = 32;
        }

        public void Play(AudioClip next, float delay)
        {
            Stop();
            clip = next;
            startAt = Time.unscaledTime + delay;
        }

        public void Stop()
        {
            source.Stop();
            startAt = -1; paused = false;
            if (clip != null) { source.clip = null; Resources.UnloadAsset(clip); clip = null; }
        }

        void Update()
        {
            source.volume = GameSettings.Voices / (float)GameSettings.Steps;
            if (clip == null) return;
            bool frozen = Time.timeScale == 0;
            if (startAt >= 0)
            {
                if (frozen || Time.unscaledTime < startAt) return;
                startAt = -1;
                source.clip = clip; source.Play();
                return;
            }
            if (frozen && source.isPlaying) { source.Pause(); paused = true; }
            else if (!frozen && paused) { source.UnPause(); paused = false; }
        }
    }
}
