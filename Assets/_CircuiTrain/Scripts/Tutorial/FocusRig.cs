using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// Drives the camera to FIND a <see cref="FocusTarget"/>, LOCK onto it (holding the framing),
    /// and RELEASE. Builds its own lightweight overlay at runtime — a soft vignette that isolates
    /// the focused thing, and a callout naming it — so a scene only needs this on the camera plus a
    /// FocusTarget on each teachable object.
    ///
    /// <para>VR note: on-device this should become a gentle guided reframe (comfort), not a hard
    /// HMD move; the find/lock/release state machine and overlay stay the same.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class FocusRig : MonoBehaviour
    {
        private enum RigState { Idle, MovingTo, Locked, Releasing }

        [SerializeField] private Camera cam;
        [Tooltip("Seconds to ease from the current view to the target framing.")]
        [SerializeField] private float moveSeconds = 0.6f;
        [Tooltip("Soft dark vignette sprite (transparent centre). Optional.")]
        [SerializeField] private Sprite vignetteSprite;
        [Range(0f, 1f)][SerializeField] private float vignetteStrength = 1f;

        public bool IsLocked => state == RigState.Locked;
        public FocusTarget Current { get; private set; }

        private bool framingSuspended;

        /// <summary>Yield framing to a desktop operation view without changing its target.</summary>
        public void SuspendFraming(bool suspended) { framingSuspended = suspended; }

        private RigState state = RigState.Idle;
        private Vector3 fromPos, toPos, homePos;
        private Quaternion fromRot, toRot, homeRot;
        private float t;
        private System.Action onArrived;

        private CanvasGroup overlayGroup;
        private Text callout;

        private void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            homePos = cam.transform.position;
            homeRot = cam.transform.rotation;
            BuildOverlay();
        }

        /// <summary>Find + lock onto a target.</summary>
        public void FocusOn(FocusTarget target)
        {
            FocusOn(target, Vector3.zero);
        }

        /// <summary>Track a scene target moved from its authored framing position.</summary>
        public void FocusOn(FocusTarget target, Vector3 worldOffset)
        {
            if (target == null || cam == null) return;
            Current = target;
            target.GetFraming(out toPos, out toRot);
            toPos += worldOffset;
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            t = 0f;
            state = RigState.MovingTo;
            onArrived = () => state = RigState.Locked;
            if (callout != null) callout.text = target.Label;
        }

        /// <summary>Release back to the overview pose and clear the overlay.</summary>
        public void Release()
        {
            if (cam == null) return;
            Current = null;
            fromPos = cam.transform.position; fromRot = cam.transform.rotation;
            toPos = homePos; toRot = homeRot;
            t = 0f;
            state = RigState.Releasing;
            onArrived = () => state = RigState.Idle;
        }

        private void LateUpdate()
        {
            if (framingSuspended)
            {
                if (overlayGroup != null) overlayGroup.alpha = 0f;
                if (callout != null) callout.enabled = false;
                return;
            }
            if (state == RigState.MovingTo || state == RigState.Releasing)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, moveSeconds);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                cam.transform.position = Vector3.Lerp(fromPos, toPos, e);
                cam.transform.rotation = Quaternion.Slerp(fromRot, toRot, e);
                if (t >= 1f) { var cb = onArrived; onArrived = null; cb?.Invoke(); }
            }

            float want = (state == RigState.MovingTo || state == RigState.Locked) ? 1f : 0f;
            if (overlayGroup != null)
                overlayGroup.alpha = Mathf.MoveTowards(overlayGroup.alpha, want, Time.deltaTime / 0.35f);

            if (callout != null)
            {
                bool show = Current != null && Current.ShowCallout && (state == RigState.Locked || state == RigState.MovingTo);
                if (show)
                {
                    Vector3 sp = cam.WorldToScreenPoint(Current.LookPoint);
                    show = sp.z > 0f;
                    if (show) callout.transform.position = sp + new Vector3(0f, 70f, 0f);
                }
                callout.enabled = show;
            }
        }

        private void BuildOverlay()
        {
            var go = new GameObject("FocusRig Overlay", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            overlayGroup = go.AddComponent<CanvasGroup>();
            overlayGroup.alpha = 0f; overlayGroup.interactable = false; overlayGroup.blocksRaycasts = false;

            var vg = new GameObject("Vignette", typeof(RectTransform), typeof(Image));
            vg.transform.SetParent(go.transform, false);
            var vrt = vg.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
            var vimg = vg.GetComponent<Image>();
            vimg.raycastTarget = false;
            if (vignetteSprite != null) { vimg.sprite = vignetteSprite; vimg.color = new Color(0f, 0f, 0f, vignetteStrength); }
            else { vimg.color = new Color(0f, 0f, 0f, 0.25f * vignetteStrength); }

            var co = new GameObject("Callout", typeof(RectTransform), typeof(Text), typeof(Outline));
            co.transform.SetParent(go.transform, false);
            callout = co.GetComponent<Text>();
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            callout.font = f;
            callout.fontSize = 34; callout.fontStyle = FontStyle.Bold; callout.alignment = TextAnchor.MiddleCenter;
            callout.color = new Color32(0xF2, 0xA9, 0x00, 0xFF);
            callout.horizontalOverflow = HorizontalWrapMode.Overflow;
            callout.verticalOverflow = VerticalWrapMode.Overflow;
            callout.raycastTarget = false;
            co.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 60f);
            co.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            callout.enabled = false;
        }
    }
}
