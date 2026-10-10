using System.Collections.Generic;
using CircuiTrain.UI.Audio;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the <see cref="UiSoundKit"/> asset from the Kenney CC0 banks under
    /// <c>Assets/_CircuiTrain/Audio/sfx/</c>.
    ///
    /// <para>
    /// The banks are filled by explicit file name, not by globbing the folders. The sfx drop
    /// contains far more than the UI needs — lasers, impacts, sci-fi stingers — and a glob would
    /// quietly pull a laser into the button-press bank the first time someone added a file.
    /// </para>
    ///
    /// <para>
    /// Rebuilding is safe: an existing asset is refilled in place, so every scene reference to it
    /// survives.
    /// </para>
    /// </summary>
    public static class UiSoundKitBuilder
    {
        public const string KitPath = "Assets/_CircuiTrain/Data/UiSoundKit.asset";

        private const string InterfaceFolder = "Assets/_CircuiTrain/Audio/sfx/interface-sounds";
        private const string UiFolder = "Assets/_CircuiTrain/Audio/sfx/ui-audio";

        [MenuItem("CircuiTrain/Setup/Build UI Sound Kit")]
        public static void BuildMenuItem()
        {
            UiSoundKit kit = Build();
            if (kit != null)
            {
                Selection.activeObject = kit;
                EditorGUIUtility.PingObject(kit);
            }
        }

        /// <summary>Creates or refills the sound kit asset and returns it.</summary>
        public static UiSoundKit Build()
        {
            UiBuildKit.EnsureFolder("Assets/_CircuiTrain/Data");

            var kit = AssetDatabase.LoadAssetAtPath<UiSoundKit>(KitPath);
            bool isNew = kit == null;

            if (isNew)
            {
                kit = ScriptableObject.CreateInstance<UiSoundKit>();
            }

            kit.Hover = LoadBank(UiFolder, "rollover", 1, 1);
            kit.Press = LoadBank(UiFolder, "click", 1, 1);
            kit.Toggle = LoadBank(InterfaceFolder, "switch_", 1, 1, 3);
            kit.Confirm = LoadBank(InterfaceFolder, "confirmation_", 1, 1, 3);
            kit.Error = LoadBank(InterfaceFolder, "error_", 1, 1, 3);
            kit.PitchJitter = 0f;

            if (isNew)
            {
                AssetDatabase.CreateAsset(kit, KitPath);
            }
            else
            {
                EditorUtility.SetDirty(kit);
            }

            AssetDatabase.SaveAssets();

            Debug.Log($"[UiSoundKitBuilder] {(isNew ? "Created" : "Refilled")} '{KitPath}' — " +
                      $"hover {kit.Hover.Length}, press {kit.Press.Length}, toggle {kit.Toggle.Length}, " +
                      $"confirm {kit.Confirm.Length}, error {kit.Error.Length}.");

            return kit;
        }

        /// <summary>
        /// Loads <c>{prefix}{n}.ogg</c> for n in [first, last]. Missing files are reported and
        /// skipped rather than left as null entries — a null clip in a bank would be a silent
        /// button, which is far harder to notice than a warning at build time.
        /// </summary>
        private static AudioClip[] LoadBank(string folder, string prefix, int first, int last, int digits = 0)
        {
            var clips = new List<AudioClip>(last - first + 1);

            for (int n = first; n <= last; n++)
            {
                string number = digits > 0 ? n.ToString().PadLeft(digits, '0') : n.ToString();
                string path = $"{folder}/{prefix}{number}.ogg";

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                {
                    Debug.LogWarning($"[UiSoundKitBuilder] Missing clip '{path}' — that UI type will be silent.");
                    continue;
                }

                clips.Add(clip);
            }

            return clips.ToArray();
        }
    }
}
