using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CircuiTrain.UI
{
    /// <summary>
    /// The CircuiTrain intro video, the first thing after Unity's own splash. It lives in the tiny Intro
    /// scene, the first scene of the build: that scene is ready at once, so the video plays right after
    /// the splash while the big Main scene loads behind it, and then fades into the login like a
    /// transition, with its own sound. A tap, a click, a key or a controller button skips it. The clip is
    /// Resources/Dashboard/intro_wordmark. The still wordmark is on screen the moment the splash ends and
    /// the video takes over once it draws its first picture, so the screen is never left blank, even on a
    /// phone that is slow to start the video or never draws it at all.
    /// </summary>
    public sealed class IntroSplash : MonoBehaviour
    {
        const string MainScene = "Main";
        const float FadeIn = .3f, FadeOut = .5f, PrepareLimit = 3f, SplashLimit = 15f, StillAfter = 2f, StillShown = 2.5f, LongestIntro = 12f, SkipAfter = .6f;
        /// <summary>A loading hitch counts as one short frame, so it cannot use up the intro's time on screen.</summary>
        const float LongestFrame = 1 / 20f;

        static float Step => Mathf.Min(Time.unscaledDeltaTime, LongestFrame);

        /// <summary>
        /// The part of the home screen's logo loop that is shown: a strip off the bottom hides the video tool's
        /// sparkle watermark in the bottom right corner, and a thinner strip off the top keeps the logo in the
        /// middle. The bolt, the letters and the glow line all stay inside.
        /// </summary>
        public static readonly Rect LogoCrop = new Rect(0, .21f, 1, .69f);

        /// <summary>The width over the height of the shown part of a clip.</summary>
        public static float CroppedAspect(VideoClip clip) => (clip != null && clip.height > 0 ? clip.width / (float)clip.height : 16f / 9f) * LogoCrop.width / LogoCrop.height;

        /// <summary>The intro is on screen (the menu music waits for it, so the intro's own sound is heard alone).</summary>
        public static bool Playing { get; private set; }

        void Start() { Playing = true; StartCoroutine(Play()); }
        void OnDestroy() => Playing = false;

        IEnumerator Play()
        {
            // The Main scene starts loading at once, while Unity's splash is still showing, but gently, so the
            // video gets the phone's attention first; it loads at full speed once the video has played.
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            var load = SceneManager.LoadSceneAsync(MainScene);
            load.allowSceneActivation = false;

            // This object outlives the Intro scene, so the intro stays on screen while Main comes in.
            DontDestroyOnLoad(gameObject);
            var view = new GameObject("Intro camera").AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = Color.black; view.cullingMask = 0;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = true;

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            black.transform.SetParent(transform, false);
            black.color = Color.black;
            Fill(black.rectTransform);

            var clip = Resources.Load<VideoClip>("Dashboard/intro_wordmark");
            RenderTexture texture = null;
            RawImage picture = null;
            VideoPlayer player = null;
            if (clip != null)
            {
                texture = new RenderTexture((int)Mathf.Max(16, clip.width), (int)Mathf.Max(16, clip.height), 0) { name = "Intro video" };
                texture.Create();
                var active = RenderTexture.active; RenderTexture.active = texture; GL.Clear(true, true, Color.black); RenderTexture.active = active;
                picture = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
                picture.transform.SetParent(transform, false);
                picture.texture = texture;
                picture.color = new Color(1, 1, 1, 0);
                var fit = picture.GetComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = clip.height > 0 ? clip.width / (float)clip.height : 16f / 9f;

                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false; player.isLooping = false; player.skipOnDrop = true;
                player.source = VideoSource.VideoClip; player.clip = clip;
                // The intro's own sound, at the game's Volume setting.
                player.audioOutputMode = VideoAudioOutputMode.Direct;
                player.controlledAudioTrackCount = 1;
                player.EnableAudioTrack(0, true);
                player.SetDirectAudioVolume(0, AudioListener.volume);
                player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = texture;
                player.Prepare();
            }

            // The still wordmark, in the middle: on screen from the moment Unity's splash ends, until the video
            // draws its first picture (a phone can take a few seconds to start a video), and for good if it never does.
            var still = Centred<RawImage>("Wordmark");
            still.texture = Resources.Load<Texture2D>("Dashboard/wordmark");
            still.color = new Color(1, 1, 1, 0);
            still.GetComponent<AspectRatioFitter>().aspectRatio = still.texture != null && still.texture.height > 0 ? still.texture.width / (float)still.texture.height : 2f;
            still.gameObject.SetActive(still.texture != null);
            if (picture != null)
            {
                // Inside the video's frame, as wide and as placed as the logo in the video, so the change
                // from the still to the video does not jump.
                var rect = still.rectTransform;
                rect.SetParent(picture.transform, false);
                var fitStill = still.GetComponent<AspectRatioFitter>();
                fitStill.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                rect.anchorMin = new Vector2(.075f, .546f); rect.anchorMax = new Vector2(.933f, .546f);
                rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero;
            }

            // Unity's splash is drawn on top until it ends; the video gets ready behind it meanwhile.
            for (float t = 0; !SplashScreen.isFinished && t < SplashLimit; t += Time.unscaledDeltaTime) yield return null;
            still.color = Color.white;
            float waited = 0;
            for (; player != null && !player.isPrepared && waited < PrepareLimit; waited += Step) yield return null;
            bool prepared = player != null && player.isPrepared;
            if (prepared) player.Play();

            // The video takes over from the still once it really draws a picture (some phones decode the clip
            // but draw only black); until then, or if it never does, the still stays.
            bool seen = false;
            float length = prepared ? Mathf.Min((float)clip.length, LongestIntro) : 0, seenAt = 0;
            for (float t = 0; ; t += Step)
            {
                if (prepared && !seen && player.frame >= 1 && Time.frameCount % 3 == 0) { seen = ShowsPicture(texture); seenAt = t; }
                if (seen)
                {
                    float shown = Mathf.Clamp01((t - seenAt) / FadeIn);
                    picture.color = new Color(1, 1, 1, shown);
                    still.color = new Color(1, 1, 1, 1 - shown);
                }
                bool done = prepared && (t >= length || t > 1 && !player.isPlaying) || !prepared && waited + t >= StillAfter + StillShown;
                if (done || t > SkipAfter && Pressed()) break;
                yield return null;
            }
            if (player != null && player.isPlaying) player.Pause();

            // The last picture stays until Main is loaded, then Main comes in under it and the intro fades away.
            Application.backgroundLoadingPriority = ThreadPriority.High;
            while (load.progress < .9f) yield return null;
            load.allowSceneActivation = true;
            while (!load.isDone) yield return null;
            Application.backgroundLoadingPriority = ThreadPriority.Normal;
            yield return null; yield return null;

            for (float t = 0; t < FadeOut; t += Step)
            {
                group.alpha = 1 - t / FadeOut;
                yield return null;
            }

            if (player != null) player.Stop();
            if (texture != null) { texture.Release(); Destroy(texture); }
            Destroy(gameObject);
        }

        /// <summary>A tap, a click, a key or a controller button, to skip the intro.</summary>
        static bool Pressed()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            foreach (var pad in Gamepad.all)
                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) return true;
            return false;
        }

        T Centred<T>(string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T), typeof(AspectRatioFitter));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(.3f, .3f); rect.anchorMax = new Vector2(.7f, .7f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            return go.GetComponent<T>();
        }

        /// <summary>The video's picture has something brighter than black in it (read back at a tiny size).</summary>
        static bool ShowsPicture(RenderTexture texture)
        {
            var small = RenderTexture.GetTemporary(16, 9, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(texture, small);
            var active = RenderTexture.active;
            RenderTexture.active = small;
            var probe = new Texture2D(16, 9, TextureFormat.RGBA32, false);
            probe.ReadPixels(new Rect(0, 0, 16, 9), 0, 0);
            probe.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(small);
            float brightest = 0;
            foreach (var pixel in probe.GetPixels()) brightest = Mathf.Max(brightest, pixel.maxColorComponent);
            Destroy(probe);
            return brightest > .12f;
        }

        static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
