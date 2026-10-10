using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CircuiTrain.UI.Audio
{
    /// <summary>
    /// Gives one <see cref="Selectable"/> its hover and press sounds.
    ///
    /// <para>
    /// Pointer hover and keyboard/gamepad selection both provide navigation feedback.
    /// Press is taken from <c>onClick</c>, not
    /// <see cref="IPointerDownHandler"/>, so a press that is dragged off the button and released
    /// elsewhere — a cancelled click — stays silent.
    /// </para>
    ///
    /// <para>
    /// A disabled Selectable is skipped: a dead button that still clicks reads as a bug.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class UiButtonSfx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField]
        [Tooltip("Director the cues are played through. Falls back to the active director when empty.")]
        [Style.OptionalReference("falls back to UiSoundDirector.Instance")]
        private UiSoundDirector director;

        [SerializeField]
        [Tooltip("Play the toggle cue instead of the press cue. Set for switches and tool slots.")]
        private bool useToggleCue;

        private Selectable selectable;
        private Button button;
        private Toggle toggle;
        private bool isHooked;
        private bool pointerInside;
        private bool hasFocus;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            button = selectable as Button;
            toggle = selectable as Toggle;
        }

        private void OnEnable()
        {
            if (isHooked)
            {
                return;
            }

            if (button != null)
            {
                button.onClick.AddListener(PlayActivation);
                isHooked = true;
            }
            else if (toggle != null)
            {
                toggle.onValueChanged.AddListener(PlayToggle);
                isHooked = true;
            }
        }

        private void OnDisable()
        {
            pointerInside = hasFocus = false;
            if (!isHooked)
            {
                return;
            }

            if (button != null)
            {
                button.onClick.RemoveListener(PlayActivation);
            }
            else if (toggle != null)
            {
                toggle.onValueChanged.RemoveListener(PlayToggle);
            }

            isHooked = false;
        }

        /// <summary>
        /// Sets the director and cue flavour. Used by <see cref="UiSoundBinder"/>, which adds this
        /// component at runtime and so cannot assign the serialized fields in the inspector.
        /// </summary>
        public void Configure(UiSoundDirector soundDirector, bool toggleCue)
        {
            director = soundDirector;
            useToggleCue = toggleCue;
        }

        /// <inheritdoc />
        public void OnPointerEnter(PointerEventData eventData)
        {
            bool alreadyHighlighted = pointerInside || hasFocus;
            pointerInside = true;
            if (!IsInteractable())
            {
                return;
            }

            if (!alreadyHighlighted) Play(UiSoundKit.Cue.Hover);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            bool alreadyHighlighted = pointerInside || hasFocus;
            hasFocus = true;
            if (!alreadyHighlighted && IsInteractable()) Play(UiSoundKit.Cue.Hover);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            hasFocus = false;
        }

        private void PlayActivation()
        {
            if (IsInteractable()) Play(useToggleCue ? UiSoundKit.Cue.Toggle : UiSoundKit.Cue.Press);
        }

        private void PlayToggle(bool value)
        {
            if (IsInteractable()) Play(UiSoundKit.Cue.Toggle);
        }

        private void Play(UiSoundKit.Cue cue)
        {
            if (director != null)
            {
                director.Play(cue);
                return;
            }

            UiSoundDirector.PlayGlobal(cue);
        }

        private bool IsInteractable()
        {
            return selectable == null || selectable.IsInteractable();
        }
    }
}
