using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CircuiTrain.UI.Map
{
    /// <summary>
    /// One location on the mission map: the location artwork, a glow behind it that carries state
    /// and hover, and a lock badge over it while the location is out of reach.
    ///
    /// <para>
    /// State reads as a colour multiply on the art rather than a swapped material or sprite, so a
    /// locked location is the same painting knocked back rather than a different image.
    /// </para>
    ///
    /// <para>
    /// <b>Locked locations are still fully hoverable.</b> They glow and swell exactly like reachable
    /// ones — only in purple rather than amber — because a location that does not respond at all
    /// reads as broken rather than as locked. Only the click is refused.
    /// </para>
    ///
    /// <para>
    /// Purely presentational, and it raises pointer events rather than acting on them —
    /// <see cref="MapWorldController"/> resolves state from the data layer, pushes it here, and
    /// decides what a hover or a click means.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MapLocationNode : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        /// <summary>How this location reads on the map.</summary>
        public enum NodeState
        {
            /// <summary>No module here is available. Knocked back and badged, but still hoverable.</summary>
            Locked,

            /// <summary>At least one module here is playable.</summary>
            Available,

            /// <summary>Every module here has been passed.</summary>
            Completed
        }

        // -- Art tints ---------------------------------------------------------------------------

        /// <summary>
        /// Locked art: solid, fully opaque black. The building reads as a silhouette rather than as
        /// a dimmed painting, so a locked location is unmistakable at a glance.
        /// </summary>
        public static readonly Color LockedTint = new Color32(0x00, 0x00, 0x00, 0xFF);

        /// <summary>Reachable art shows untinted and fully opaque.</summary>
        public static readonly Color ActiveTint = Color.white;

        // -- Glow palette ------------------------------------------------------------------------

        private static readonly Color GlowLocked = new Color32(0x8A, 0x8F, 0xA3, 0xFF);
        private static readonly Color GlowCurrent = new Color32(0xF2, 0xA9, 0x00, 0xFF);
        private static readonly Color GlowCompleted = new Color32(0x4C, 0xAF, 0x50, 0xFF);

        /// <summary>Hover glow on a reachable location — the same amber as the rest of the UI.</summary>
        private static readonly Color HoverGlowUnlocked = new Color32(0xF2, 0xA9, 0x00, 0xFF);

        /// <summary>Hover glow on a locked location. Purple reads as "not yet" rather than "go".</summary>
        private static readonly Color HoverGlowLocked = new Color32(0x8B, 0x3F, 0xD9, 0xFF);

        [Header("Parts")]
        [SerializeField]
        [Tooltip("The location artwork. Tinted by state, and the only raycast target on the node.")]
        private Image art;

        [SerializeField]
        [Tooltip("Same sprite as the art, drawn behind it at a slightly larger scale. Carries state colour and hover.")]
        private Image glow;

        [SerializeField]
        [Tooltip("Padlock badge. Shown only while this location is locked.")]
        private Image lockIcon;

        [Header("Hover")]
        [SerializeField]
        [Tooltip("Scale multiplier while hovered, on top of the authored size.")]
        private float hoverScale = 1.08f;

        [SerializeField]
        [Range(0f, 1f)]
        [Tooltip("Sprite alpha a pixel must exceed to count as a hit, so hover and click follow the " +
                 "building silhouette rather than its bounding box. Needs Read/Write on the art.")]
        private float alphaHitThreshold = 0.1f;

        [SerializeField]
        [Tooltip("Seconds to reach the hovered look.")]
        private float hoverInSeconds = 0.12f;

        [SerializeField]
        [Tooltip("Seconds to settle back to idle. Slower than the way in, so it does not snap away.")]
        private float hoverOutSeconds = 0.18f;

        [SerializeField]
        [Tooltip("Glow alpha while hovered, whatever the state.")]
        private float hoverGlowAlpha = 0.85f;

        [Header("Idle Glow")]
        [SerializeField]
        [Tooltip("Glow alpha on a locked location — off, until hovered.")]
        private float lockedIdleAlpha = 0f;

        [SerializeField]
        [Tooltip("Glow alpha on a completed location.")]
        private float completedIdleAlpha = 0.20f;

        [SerializeField]
        [Tooltip("Low end of the pulse on the current location.")]
        private float currentPulseMin = 0.25f;

        [SerializeField]
        [Tooltip("High end of the pulse on the current location.")]
        private float currentPulseMax = 0.45f;

        [SerializeField]
        [Tooltip("Seconds for one full pulse cycle on the current location.")]
        private float currentPulseSeconds = 1.6f;

        [Header("Locked Feedback")]
        [SerializeField]
        [Tooltip("Sideways travel of the refusal shake, in node-local units.")]
        private float shakeMagnitude = 9f;

        [SerializeField]
        [Tooltip("Seconds the refusal shake lasts.")]
        private float shakeSeconds = 0.28f;

        [SerializeField]
        [Tooltip("Shake oscillations per second.")]
        private float shakeFrequency = 12f;

        private RectTransform rect;

        /// <summary>
        /// The authored size multiplier, captured before any hover animation touches it. Sizing is
        /// carried by sizeDelta rather than scale, so this is normally one — but it is read from the
        /// scene rather than assumed, so scaling a node by hand still works.
        /// </summary>
        private Vector3 baseScale = Vector3.one;

        /// <summary>0 at rest, 1 fully hovered. Drives glow alpha, glow colour, and node scale together.</summary>
        private float hoverBlend;

        private bool isHovered;
        private bool padFocused;
        private Coroutine shake;
        private Coroutine unlock;
        private MapNodeMarker marker;
        private int number;
        private string status;
        private bool comingSoon;

        /// <summary>The name plate, pin and halo drawn for this location.</summary>
        public MapNodeMarker Marker => marker;

        /// <summary>True while an unlock reveal is playing on this location.</summary>
        public bool Unlocking => unlock != null;

        // Shake offsets are applied to the children, never to this node's own RectTransform: the
        // node's position is authored in the scene by dragging, and must not be written by code.
        private Vector2 artBase;
        private Vector2 glowBase;
        private Vector2 lockIconBase;

        /// <summary>Raised when the pointer moves onto this node, whatever its state.</summary>
        public event Action<MapLocationNode> PointerEntered;

        /// <summary>Raised when the pointer leaves this node.</summary>
        public event Action<MapLocationNode> PointerExited;

        /// <summary>Raised when this node is clicked, whatever its state.</summary>
        public event Action<MapLocationNode> Clicked;

        /// <summary>Identifier this node reports when activated.</summary>
        public string LocationId { get; private set; }

        /// <summary>Name shown in UI when this node is focused.</summary>
        public string DisplayName { get; private set; }

        /// <summary>Current lock/completion state.</summary>
        public NodeState State { get; private set; } = NodeState.Locked;

        /// <summary>True for the location holding the learner's next module.</summary>
        public bool IsRecommended { get; private set; }

        /// <summary>Locked locations still hover, but cannot be activated.</summary>
        public bool IsInteractive => State != NodeState.Locked;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            baseScale = rect.localScale;

            ApplyAlphaHitTest();

            artBase = art != null ? art.rectTransform.anchoredPosition : Vector2.zero;
            glowBase = glow != null ? glow.rectTransform.anchoredPosition : Vector2.zero;
            lockIconBase = lockIcon != null ? lockIcon.rectTransform.anchoredPosition : Vector2.zero;

            if (art != null && transform.parent != null)
            {
                marker = MapNodeMarker.Create(this, art);
            }

            ApplyState();
        }

        /// <summary>
        /// Restricts raycast hits to the painted pixels of the building.
        ///
        /// <para>
        /// Without this the hit area is the whole sprite rect, so the power plant's transparent
        /// corner sits on top of the factory and swallows every hover aimed at it. The art is the
        /// only raycast target on the node — the glow and the lock badge are built with
        /// raycastTarget off — so this one call covers the whole node.
        /// </para>
        /// </summary>
        private void ApplyAlphaHitTest()
        {
            if (art == null || art.sprite == null)
            {
                return;
            }

            // The alpha test samples the texture on the CPU, and Unity throws on the first raycast
            // if the texture was imported without Read/Write. Check rather than let that happen at
            // the worst possible moment, and leave box hit-testing in place as the fallback.
            Texture2D texture = art.sprite.texture;
            if (texture == null || !texture.isReadable)
            {
                Debug.LogWarning($"[MapLocationNode] '{name}' art texture is not readable, so hover " +
                                 "falls back to the bounding box. Enable Read/Write on it, or run " +
                                 "CircuiTrain > Configure Map Sprites.");
                return;
            }

            art.alphaHitTestMinimumThreshold = alphaHitThreshold;
        }

        private void OnDisable()
        {
            // A node hidden mid-hover never receives its pointer-exit, so it would come back glowing
            // and offset. Reset rather than resume.
            if (shake != null)
            {
                StopCoroutine(shake);
                shake = null;
            }

            if (unlock != null)
            {
                StopCoroutine(unlock);
                unlock = null;
                if (lockIcon != null) lockIcon.rectTransform.localScale = Vector3.one;
                ApplyState();
            }

            padFocused = false;
            if (marker != null) marker.SetFocused(false);

            ApplyShakeOffset(0f);
            SetHovered(false);
            hoverBlend = 0f;
            ApplyHoverVisuals();
        }

        private void Update()
        {
            AdvanceHoverBlend();
            ApplyHoverVisuals();
        }

        /// <summary>
        /// Assigns identity without touching the art, for seeding before the first real bind.
        /// </summary>
        public void SetIdentity(string locationId, string displayName)
        {
            LocationId = locationId;
            DisplayName = displayName;
        }

        /// <summary>Populates the node's identity and state, and restyles it accordingly.</summary>
        public void Bind(string locationId, string displayName, NodeState state, bool recommended)
        {
            LocationId = locationId;
            DisplayName = displayName;
            State = state;
            IsRecommended = recommended && state != NodeState.Locked;

            ApplyState();
        }

        /// <summary>Sets what the location's name plate says: its number and progress.</summary>
        public void SetPlate(int locationNumber, string progress, bool soon)
        {
            number = locationNumber;
            status = progress;
            comingSoon = soon;
            ApplyState();
        }

        /// <summary>The controller's highlight: the hover look plus a lit name plate.</summary>
        public void SetPadFocused(bool focused)
        {
            padFocused = focused;
            if (marker != null) marker.SetFocused(focused);
        }

        /// <summary>
        /// The reveal when a location opens: the padlock shakes and bursts, the silhouette fills
        /// with colour and the plate lights up. The node shows <paramref name="opened"/> after.
        /// </summary>
        public void PlayUnlock(NodeState opened, bool recommended, string progress, System.Action done)
        {
            if (!isActiveAndEnabled)
            {
                State = opened;
                IsRecommended = recommended;
                status = progress;
                ApplyState();
                done?.Invoke();
                return;
            }

            if (unlock != null) StopCoroutine(unlock);
            unlock = StartCoroutine(UnlockRoutine(opened, recommended, progress, done));
        }

        private IEnumerator UnlockRoutine(NodeState opened, bool recommended, string progress, System.Action done)
        {
            // Hold, then the lock rattles.
            yield return new WaitForSecondsRealtime(.35f);
            PlayLockedFeedback();
            yield return new WaitForSecondsRealtime(.45f);
            PlayLockedFeedback();
            yield return new WaitForSecondsRealtime(.4f);

            // The lock bursts and the location fills with colour.
            if (marker != null) marker.Flare();
            float start = Time.unscaledTime;
            State = opened;
            IsRecommended = recommended;
            status = progress;
            if (lockIcon != null) lockIcon.gameObject.SetActive(true);
            while (Time.unscaledTime - start < 1.1f)
            {
                float t = (Time.unscaledTime - start) / 1.1f;
                if (art != null) art.color = Color.Lerp(LockedTint, ActiveTint, Mathf.SmoothStep(0, 1, t * 1.4f));
                if (lockIcon != null)
                {
                    lockIcon.rectTransform.localScale = Vector3.one * (1f + t * 1.6f);
                    lockIcon.color = new Color(1, 1, 1, 1f - Mathf.Clamp01(t * 2.2f));
                }

                if (rect != null) rect.localScale = baseScale * (1f + .18f * Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI));
                yield return null;
            }

            if (lockIcon != null)
            {
                lockIcon.rectTransform.localScale = Vector3.one;
                lockIcon.color = Color.white;
            }

            unlock = null;
            ApplyState();
            done?.Invoke();
        }

        /// <summary>
        /// Sets the hover look. Applies in every state — a locked location hovers exactly like a
        /// reachable one.
        /// </summary>
        public void SetHovered(bool hovered)
        {
            isHovered = hovered;
        }

        /// <summary>
        /// The refusal shake for a locked location. Offsets this node's children rather than the
        /// node, so the position authored in the scene is never written to.
        /// </summary>
        public void PlayLockedFeedback()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (shake != null)
            {
                StopCoroutine(shake);
            }

            shake = StartCoroutine(ShakeRoutine());
        }

        /// <inheritdoc />
        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);
            PointerEntered?.Invoke(this);
        }

        /// <inheritdoc />
        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);
            PointerExited?.Invoke(this);
        }

        /// <summary>True while the pointer or the controller's highlight is on this location.</summary>
        public bool Highlighted => isHovered || padFocused;

        /// <inheritdoc />
        public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke(this);
        }

        /// <summary>The colour multiply this node's state maps to.</summary>
        public Color StateColor()
        {
            return State == NodeState.Locked ? LockedTint : ActiveTint;
        }

        // -- Presentation ----------------------------------------------------------------------------

        /// <summary>Applies everything that changes only when the state changes.</summary>
        private void ApplyState()
        {
            if (unlock != null)
            {
                return;
            }

            if (art != null)
            {
                art.color = StateColor();
            }

            if (lockIcon != null)
            {
                lockIcon.gameObject.SetActive(State == NodeState.Locked);
            }

            if (marker != null)
            {
                marker.Apply(State, IsRecommended, number > 0 ? number : transform.GetSiblingIndex() + 1, DisplayName, status, comingSoon);
            }

            // Glow colour and alpha are re-evaluated every frame, but push one update now so a node
            // bound while the screen is hidden is already correct on the first frame it is shown.
            ApplyHoverVisuals();
        }

        private void AdvanceHoverBlend()
        {
            bool lit = isHovered || padFocused;
            float duration = lit ? hoverInSeconds : hoverOutSeconds;

            if (duration <= 0f)
            {
                hoverBlend = lit ? 1f : 0f;
                return;
            }

            float direction = lit ? 1f : -1f;
            hoverBlend = Mathf.Clamp01(hoverBlend + (direction * Time.unscaledDeltaTime / duration));
        }

        private void ApplyHoverVisuals()
        {
            if (glow != null)
            {
                Color colour = Color.Lerp(StateGlowColor(), HoverGlowColor(), hoverBlend);
                colour.a = Mathf.Lerp(IdleGlowAlpha(), hoverGlowAlpha, hoverBlend);
                glow.color = colour;
            }

            if (rect != null && unlock == null)
            {
                // The location to play next sits a little larger, so it reads first.
                float emphasis = IsRecommended && !comingSoon ? 1.12f : 1f;
                rect.localScale = baseScale * emphasis * Mathf.Lerp(1f, hoverScale, hoverBlend);
            }
        }

        private Color StateGlowColor()
        {
            switch (State)
            {
                case NodeState.Completed: return GlowCompleted;
                case NodeState.Available: return GlowCurrent;
                case NodeState.Locked:
                default: return GlowLocked;
            }
        }

        private Color HoverGlowColor()
        {
            return IsInteractive ? HoverGlowUnlocked : HoverGlowLocked;
        }

        /// <summary>
        /// The glow alpha this node settles to when nothing is hovering it. The current location
        /// breathes so the eye is drawn to it; the others hold steady.
        /// </summary>
        private float IdleGlowAlpha()
        {
            switch (State)
            {
                case NodeState.Available:
                    if (currentPulseSeconds <= 0f)
                    {
                        return currentPulseMax;
                    }

                    // Open locations breathe strongly enough to be seen across the map.
                    float phase = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / currentPulseSeconds) + 1f) * 0.5f;
                    return comingSoon ? .3f : Mathf.Lerp(Mathf.Max(currentPulseMin, .55f), Mathf.Max(currentPulseMax, .95f), phase);

                case NodeState.Completed:
                    return completedIdleAlpha;

                case NodeState.Locked:
                default:
                    return lockedIdleAlpha;
            }
        }

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;

            while (elapsed < shakeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;

                // Damped so it settles instead of stopping dead mid-swing.
                float decay = 1f - Mathf.Clamp01(elapsed / shakeSeconds);
                float offset = Mathf.Sin(elapsed * Mathf.PI * 2f * shakeFrequency) * shakeMagnitude * decay;

                ApplyShakeOffset(offset);
                yield return null;
            }

            ApplyShakeOffset(0f);
            shake = null;
        }

        private void ApplyShakeOffset(float x)
        {
            SetShake(art, artBase, x);
            SetShake(glow, glowBase, x);
            SetShake(lockIcon, lockIconBase, x);
        }

        private static void SetShake(Image target, Vector2 basePosition, float x)
        {
            if (target != null)
            {
                target.rectTransform.anchoredPosition = basePosition + new Vector2(x, 0f);
            }
        }
    }
}
