using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CircuiTrain.UI
{
    /// <summary>
    /// The CircuiTrain logo animation, full screen on black, right after Unity's own splash when the
    /// app starts: about as long as Unity's logo shows (two seconds), then it fades to the login.
    /// Once a launch, in the built app only, so the Editor's walkthroughs start straight away.
    /// The clip is the home screen's logo loop, Resources/Dashboard/logo_loop. A phone can take a few
    /// seconds to get the video ready, so the still wordmark shows at once and the video takes over
    /// when its first frame is drawn; if it never is, the still shows instead.
    /// </summary>
    public sealed class IntroSplash : MonoBehaviour
    {
        const float Shown = 2f, FadeIn = .25f, FadeOut = .45f, PrepareLimit = 5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Application.isEditor) return;
            var clip = Resources.Load<VideoClip>("Dashboard/logo_loop");
            if (clip == null) return;
            var go = new GameObject("CircuiTrain intro", typeof(Canvas), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            go.AddComponent<IntroSplash>().StartCoroutine(go.GetComponent<IntroSplash>().Play(clip));
        }

        IEnumerator Play(VideoClip clip)
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;

            // Black over everything, so the login does not show through while the clip gets ready.
            var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            black.transform.SetParent(transform, false);
            black.color = Color.black;
            Fill(black.rectTransform);

            // The still wordmark, in the middle, until the video draws its first frame.
            var still = new GameObject("Wordmark", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            still.transform.SetParent(transform, false);
            still.texture = Resources.Load<Texture2D>("Dashboard/wordmark");
            still.color = new Color(1, 1, 1, 0);
            var stillRect = still.rectTransform;
            stillRect.anchorMin = new Vector2(.3f, .3f); stillRect.anchorMax = new Vector2(.7f, .7f);
            stillRect.offsetMin = stillRect.offsetMax = Vector2.zero;
            var stillFit = still.GetComponent<AspectRatioFitter>();
            stillFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            stillFit.aspectRatio = still.texture != null && still.texture.height > 0 ? still.texture.width / (float)still.texture.height : 2f;
            still.gameObject.SetActive(still.texture != null);

            var texture = new RenderTexture((int)Mathf.Max(16, clip.width), (int)Mathf.Max(16, clip.height), 0) { name = "Intro logo" };
            var picture = new GameObject("Logo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            picture.transform.SetParent(transform, false);
            picture.texture = texture;
            picture.color = new Color(1, 1, 1, 0);
            var fit = picture.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = clip.height > 0 ? clip.width / (float)clip.height : 16f / 9f;

            var player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false; player.isLooping = true; player.skipOnDrop = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = texture;
            player.source = VideoSource.VideoClip; player.clip = clip;
            player.Prepare();
            float waited = 0;
            for (; !player.isPrepared && waited < PrepareLimit; waited += Time.unscaledDeltaTime)
            {
                still.color = new Color(1, 1, 1, Mathf.Clamp01(waited / FadeIn));
                yield return null;
            }

            if (player.isPrepared)
            {
                player.Play();
                // The render texture is empty until the first frame is decoded.
                for (float t = 0; player.frame < 1 && t < 1f; t += Time.unscaledDeltaTime) yield return null;
                for (float t = 0; t < Shown; t += Time.unscaledDeltaTime)
                {
                    float shown = Mathf.Clamp01(t / FadeIn);
                    picture.color = new Color(1, 1, 1, shown);
                    still.color = new Color(1, 1, 1, Mathf.Min(still.color.a, 1 - shown));
                    yield return null;
                }
            }
            else
            {
                for (float t = waited; t < Shown; t += Time.unscaledDeltaTime)
                {
                    still.color = new Color(1, 1, 1, Mathf.Clamp01(t / FadeIn));
                    yield return null;
                }
            }

            for (float t = 0; t < FadeOut; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - t / FadeOut;
                yield return null;
            }

            player.Stop();
            texture.Release();
            Destroy(texture);
            Destroy(gameObject);
        }

        static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
