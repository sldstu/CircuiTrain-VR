using System.Collections.Generic;
using CircuiTrain.Training;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Style
{
    /// <summary>
    /// Makes every screen's text and buttons bigger by the Text size setting. Every canvas is laid
    /// out for a 1920 × 1080 screen; each one that scales with the screen is given a smaller
    /// reference size instead, so the same layout is drawn larger. Big centred panels that would no
    /// longer fit shrink back inside the screen with <see cref="FitToCanvas"/>.
    /// </summary>
    public sealed class UiScale : MonoBehaviour
    {
        static UiScale instance;
        static readonly Dictionary<CanvasScaler, Vector2> designed = new Dictionary<CanvasScaler, Vector2>();
        float lookAgain;
        int applied = -1;

        /// <summary>How much bigger than designed every screen is drawn: 1 is as designed.</summary>
        public static float Factor => GameSettings.TextSize / 100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("Text size");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<UiScale>();
            Apply();
        }

        void Update()
        {
            // Canvases are made all through play (missions, cinematics, menus), so they are looked for again now and then.
            int size = GameSettings.TextSize;
            if (size == applied && Time.unscaledTime < lookAgain) return;
            lookAgain = Time.unscaledTime + .5f;
            applied = size;
            Apply();
        }

        /// <summary>Gives every canvas the size the setting asks for now.</summary>
        public static void Apply()
        {
            float factor = Factor;
            var gone = new List<CanvasScaler>();
            foreach (var pair in designed) if (pair.Key == null) gone.Add(pair.Key);
            foreach (var scaler in gone) designed.Remove(scaler);
            foreach (var scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
                if (!designed.TryGetValue(scaler, out var reference))
                {
                    reference = scaler.referenceResolution;
                    designed[scaler] = reference;
                }

                var wanted = reference / factor;
                if (scaler.referenceResolution != wanted) scaler.referenceResolution = wanted;
            }
        }
    }
}
