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
    /// The clip is the home screen's logo loop, Resources/Dashboard/logo_loop.
    /// </summary>
    public sealed class IntroSplash : MonoBehaviour
    {
        const float Shown = 2f, FadeIn = .25f, FadeOut = .45f, PrepareLimit = 3f;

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
            for (float waited = 0; !player.isPrepared && waited < PrepareLimit; waited += Time.unscaledDeltaTime) yield return null;

            if (player.isPrepared)
            {
                player.Play();
                for (float t = 0; t < Shown; t += Time.unscaledDeltaTime)
                {
                    picture.color = new Color(1, 1, 1, Mathf.Clamp01(t / FadeIn));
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
