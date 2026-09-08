using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Audio
{
    /// <summary>
    /// Gives every button under one subtree its hover and press sounds, without anybody having to
    /// remember to add <see cref="UiButtonSfx"/> when they add a button.
    ///
    /// <para>
    /// The alternative — attaching the component in each screen builder — was rejected because it
    /// silently fails: a button added later, or spawned from a prefab at runtime, is simply mute and
    /// nothing says so. Binding by sweep means "has a Selectable" is the whole contract.
    /// </para>
    ///
    /// <para>
    /// The sweep runs on <c>Start</c> and again through <see cref="Rebind"/>, which screens call
    /// after they populate a list (objective rows, mission cards, tool slots). It is idempotent:
    /// anything already carrying a <see cref="UiButtonSfx"/> is left alone, so repeated calls cost a
    /// walk and nothing else.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public class UiSoundBinder : MonoBehaviour
    {
        [Header("Scope")]
        [SerializeField]
        [Tooltip("Root of the subtree to bind. Defaults to this object — set it to the Canvas to cover every screen at once.")]
        [Style.OptionalReference("defaults to this component's own transform")]
        private RectTransform root;

        [SerializeField]
        [Tooltip("Include inactive objects. On by default: screens are hidden at build time, so an active-only sweep would miss nearly everything.")]
        private bool includeInactive = true;

        [Header("Cue mapping")]
        [SerializeField]
        [Tooltip("Directs the cues. Falls back to the active director when empty.")]
        [Style.OptionalReference("falls back to UiSoundDirector.Instance")]
        private UiSoundDirector director;

        [SerializeField]
        [Tooltip("Name fragments that mark a button as a toggle-flavoured control, so it gets the switch cue instead of the click cue. Case-insensitive.")]
        private List<string> toggleCueNameHints = new List<string>
        {
            "Toggle",
            "Switch",
            "ToolSlot",
            "Tab"
        };

        private void Start()
        {
            Rebind();
        }

        /// <summary>
        /// Attaches sound to every <see cref="Selectable"/> under the root that does not have it yet,
        /// and returns how many were newly bound. Safe to call as often as a screen likes.
        /// </summary>
        public int Rebind()
        {
            Transform scope = root != null ? root : transform;
            Selectable[] selectables = scope.GetComponentsInChildren<Selectable>(includeInactive);

            int bound = 0;
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable selectable = selectables[i];
                if (selectable == null || selectable.GetComponent<UiButtonSfx>() != null)
                {
                    continue;
                }

                // A Slider or Scrollbar dragged by the pointer would fire a cue on every frame of the
                // drag. Only things that are activated discretely get sound.
                if (!(selectable is Button) && !(selectable is UnityEngine.UI.Toggle))
                {
                    continue;
                }

                var sfx = selectable.gameObject.AddComponent<UiButtonSfx>();
                sfx.Configure(director, WantsToggleCue(selectable));
                bound++;
            }

            return bound;
        }

        private bool WantsToggleCue(Selectable selectable)
        {
            if (selectable is UnityEngine.UI.Toggle)
            {
                return true;
            }

            string name = selectable.name;
            for (int i = 0; i < toggleCueNameHints.Count; i++)
            {
                string hint = toggleCueNameHints[i];
                if (!string.IsNullOrEmpty(hint) &&
                    name.IndexOf(hint, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
