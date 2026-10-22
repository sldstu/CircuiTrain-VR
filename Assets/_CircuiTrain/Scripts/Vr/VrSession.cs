using System.Collections;
using UnityEngine;

namespace CircuiTrain.Vr
{
    /// <summary>
    /// The view for phone VR glasses: the game, exactly as it draws on the flat screen (the 3D view,
    /// menus and HUD), shown once for each eye, side by side, sized and spaced for the lenses. It
    /// works with any phone VR glasses, with nothing to scan. The finished screen is copied at the
    /// end of each frame and drawn twice over it, so the game's own screen positions (the cursor,
    /// labels and HUD) stay exactly where the game puts them. <see cref="Size"/> and
    /// <see cref="Spread"/> fit the picture to the glasses and are kept between sessions. VR is
    /// optional and never starts with the app, because the login is typed on the flat screen: the
    /// card after the login starts it when the player picks the glasses, the pause menu's settings
    /// switch it, and going back to the login stops it.
    /// </summary>
    public sealed class VrSession : MonoBehaviour
    {
        const string SizeKey = "CircuiTrain.VrPictureSize", SpreadKey = "CircuiTrain.VrLensSpread", PreferredKey = "CircuiTrain.VrPreferred",
            LiftKey = "CircuiTrain.VrPictureLift", ShiftKey = "CircuiTrain.VrPictureShift";

        /// <summary>PlayerPrefs switch that shows the glasses view in the Editor too (menu CircuiTrain/VR).</summary>
        public const string EditorPreviewKey = "CircuiTrain.VrInEditor";

        public const float MinSize = .3f, MaxSize = 1f, MinSpread = .25f, MaxSpread = .7f;

        /// <summary>How much one press of a setting changes <see cref="Size"/> and <see cref="Spread"/>.</summary>
        public const float SizeStep = .02f, SpreadStep = .005f;
        /// <summary>How far the pictures can be moved up/down (share of the screen height) and left/right (share of the width), and one press of it.</summary>
        public const float MaxLift = .25f, MaxShift = .15f, AlignStep = .005f;

        static VrSession instance;
        static bool running;
        static RenderTexture frame;
        static Material eyeMaterial;
        static float size = -1, spread = -1, lift = float.NaN, shift = float.NaN;

        /// <summary>True on the phone; in the Editor only when the preview is switched on.</summary>
        public static bool Supported =>
            Application.platform == RuntimePlatform.Android || Application.isEditor && PlayerPrefs.GetInt(EditorPreviewKey, 0) == 1;

        public static bool Running => running;

        /// <summary>The player's last choice: play with the VR glasses (true) or on the phone alone.</summary>
        public static bool Preferred
        {
            get => PlayerPrefs.GetInt(PreferredKey, 0) == 1;
            set => PlayerPrefs.SetInt(PreferredKey, value ? 1 : 0);
        }

        /// <summary>The picture's width as a share of one eye's half of the screen.</summary>
        public static float Size
        {
            get
            {
                if (size < 0) size = Mathf.Clamp(PlayerPrefs.GetFloat(SizeKey, DefaultSize()), MinSize, MaxSize);
                return size;
            }
            set
            {
                size = Mathf.Clamp(value, MinSize, MaxSize);
                PlayerPrefs.SetFloat(SizeKey, size);
            }
        }

        /// <summary>The distance between the two pictures' centres as a share of the screen width; it matches the lenses.</summary>
        public static float Spread
        {
            get
            {
                if (spread < 0) spread = Mathf.Clamp(PlayerPrefs.GetFloat(SpreadKey, DefaultSpread()), MinSpread, MaxSpread);
                return spread;
            }
            set
            {
                spread = Mathf.Clamp(value, MinSpread, MaxSpread);
                PlayerPrefs.SetFloat(SpreadKey, spread);
            }
        }

        /// <summary>Moves both pictures up (positive) or down, for glasses that sit the lenses higher or lower than the screen's middle.</summary>
        public static float Lift
        {
            get { if (float.IsNaN(lift)) lift = Mathf.Clamp(PlayerPrefs.GetFloat(LiftKey, 0), -MaxLift, MaxLift); return lift; }
            set { lift = Mathf.Clamp(value, -MaxLift, MaxLift); PlayerPrefs.SetFloat(LiftKey, lift); }
        }

        /// <summary>Moves both pictures right (positive) or left, for a phone that is not centred in the glasses.</summary>
        public static float Shift
        {
            get { if (float.IsNaN(shift)) shift = Mathf.Clamp(PlayerPrefs.GetFloat(ShiftKey, 0), -MaxShift, MaxShift); return shift; }
            set { shift = Mathf.Clamp(value, -MaxShift, MaxShift); PlayerPrefs.SetFloat(ShiftKey, shift); }
        }

        /// <summary>An alignment as the settings show it: 0 in the middle, + up or right, - down or left.</summary>
        public static string AlignText(float value) { int v = Mathf.RoundToInt(value * 200); return v > 0 ? "+" + v : v.ToString(); }

        public static void Enter()
        {
            if (running || !Supported) return;
            running = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Host.StartCoroutine(Host.Present());
        }

        /// <summary>Back to the flat screen. Nothing happens when VR is not running.</summary>
        public static void Exit()
        {
            if (!running) return;
            running = false;
            if (instance != null) instance.StopAllCoroutines();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            PlayerPrefs.Save();
            if (frame != null)
            {
                frame.Release();
                Destroy(frame);
                frame = null;
            }
        }

        static float Millimetres(float mm) =>
            Application.platform == RuntimePlatform.Android && Screen.dpi > 0 ? mm / 25.4f * Screen.dpi : -1;

        // About 50 mm of the screen shows through each lens of narrow phone VR glasses such as the VR
        // Park (about 68 degrees); the whole picture fits inside that circle.
        static float DefaultSize()
        {
            float circle = Millimetres(50);
            if (circle <= 0) return .8f;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float width = circle * aspect / Mathf.Sqrt(1 + aspect * aspect);
            return width / (Screen.width * .5f);
        }

        // Common phone VR glasses put their lenses about 63 mm apart.
        static float DefaultSpread()
        {
            float apart = Millimetres(63);
            return apart <= 0 ? .5f : apart / Screen.width;
        }

        static VrSession Host
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("VR Session");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<VrSession>();
                }

                return instance;
            }
        }

        // Statics outlive Play mode when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            running = false;
            frame = null;
            eyeMaterial = null;
            size = spread = -1;
        }

        IEnumerator Present()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (running)
            {
                yield return endOfFrame;
                int width = Screen.width, height = Screen.height;
                if (!running || width <= 0 || height <= 0 || !EnsureMaterial()) continue;
                if (frame == null || frame.width != width || frame.height != height)
                {
                    if (frame != null)
                    {
                        frame.Release();
                        Destroy(frame);
                    }

                    frame = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "VR frame" };
                }

                ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                DrawEyes(width, height);
            }
        }

        static bool EnsureMaterial()
        {
            if (eyeMaterial != null) return true;
            var shader = Resources.Load<Shader>("Vr/VrEye");
            if (shader == null)
            {
                Debug.LogError("[VrSession] The VR eye shader is missing from Resources/Vr.");
                running = false;
                return false;
            }

            eyeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        static void DrawEyes(int width, int height)
        {
            float half = width * .5f, pictureWidth = Size * half, pictureHeight = pictureWidth * height / width, apart = Spread * width;
            float bottom = (height - pictureHeight) * .5f + Lift * height;
            half += Shift * width;
            // The copy comes out upside down where texture rows start at the top (Direct3D, Metal, Vulkan).
            bool flip = SystemInfo.graphicsUVStartsAtTop;
            RenderTexture.active = null;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, width, 0, height);
            GL.Clear(true, true, Color.black);
            eyeMaterial.mainTexture = frame;
            eyeMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
            Eye(new Rect(half - apart * .5f - pictureWidth * .5f, bottom, pictureWidth, pictureHeight), new Rect(0, 0, half, height), flip);
            Eye(new Rect(half + apart * .5f - pictureWidth * .5f, bottom, pictureWidth, pictureHeight), new Rect(half, 0, half, height), flip);
            GL.End();
            GL.PopMatrix();
        }

        /// <summary>One eye's copy of the frame, cut to its own half of the screen.</summary>
        static void Eye(Rect picture, Rect half, bool flip)
        {
            var shown = Rect.MinMaxRect(Mathf.Max(picture.xMin, half.xMin), Mathf.Max(picture.yMin, half.yMin),
                Mathf.Min(picture.xMax, half.xMax), Mathf.Min(picture.yMax, half.yMax));
            if (shown.width <= 0 || shown.height <= 0) return;
            float u0 = (shown.xMin - picture.xMin) / picture.width, u1 = (shown.xMax - picture.xMin) / picture.width;
            float v0 = (shown.yMin - picture.yMin) / picture.height, v1 = (shown.yMax - picture.yMin) / picture.height;
            if (flip)
            {
                v0 = 1 - v0;
                v1 = 1 - v1;
            }

            GL.TexCoord2(u0, v0);
            GL.Vertex3(shown.xMin, shown.yMin, 0);
            GL.TexCoord2(u0, v1);
            GL.Vertex3(shown.xMin, shown.yMax, 0);
            GL.TexCoord2(u1, v1);
            GL.Vertex3(shown.xMax, shown.yMax, 0);
            GL.TexCoord2(u1, v0);
            GL.Vertex3(shown.xMax, shown.yMin, 0);
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                Exit();
                instance = null;
            }
        }
    }
}
