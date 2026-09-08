using System;
using CircuiTrain.UI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One line in the Hub's Daily Drills list: which module the drill comes from, the objective's
    /// own text, and whether the learner has already passed it.
    ///
    /// <para>
    /// Every string rendered here comes from <see cref="DailyDrillInfo"/>, which in turn quotes the
    /// module catalog verbatim. The row deliberately has no copy of its own beyond the completion
    /// marker, so a drill can never advertise a task the catalog does not contain.
    /// </para>
    /// </summary>
    public class DailyDrillRowView : MonoBehaviour
    {
        [Header("Widgets")]
        [SerializeField]
        [Tooltip("The source module's title.")]
        private Text moduleText;

        [SerializeField]
        [Tooltip("The objective's description, verbatim from the catalog.")]
        private Text taskText;

        [SerializeField]
        [Tooltip("Filled once the source module has been passed.")]
        private Image completionMarker;

        [SerializeField]
        [Tooltip("Whole row acts as the launch button. Optional: a read-only list leaves it empty.")]
        [Style.OptionalReference("a non-interactive drill list has no button")]
        private Button launchButton;

        [Header("Colors")]
        [SerializeField]
        private Color pendingTextColor = new Color32(0xA3, 0xA6, 0xC2, 0xFF);

        [SerializeField]
        private Color completeTextColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        [SerializeField]
        private Color markerEmptyColor = new Color32(0x23, 0x25, 0x3F, 0xFF);

        [SerializeField]
        private Color markerFilledColor = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        private DailyDrillInfo bound;
        private Action<DailyDrillInfo> launchHandler;

        /// <summary>The drill currently displayed, or null before <see cref="Bind"/> is called.</summary>
        public DailyDrillInfo Drill => bound;

        /// <summary>
        /// Populates the row and, when <paramref name="onLaunch"/> is supplied, makes it clickable.
        /// </summary>
        public void Bind(DailyDrillInfo drill, Action<DailyDrillInfo> onLaunch)
        {
            if (drill == null)
            {
                Debug.LogWarning("[DailyDrillRowView] Bind called with a null drill. Ignoring.");
                return;
            }

            bound = drill;
            launchHandler = onLaunch;

            if (moduleText != null)
            {
                moduleText.text = drill.MissionTitle;
            }

            if (taskText != null)
            {
                taskText.text = drill.ObjectiveDescription;
                taskText.color = drill.IsComplete ? completeTextColor : pendingTextColor;
            }

            if (completionMarker != null)
            {
                completionMarker.color = drill.IsComplete ? markerFilledColor : markerEmptyColor;
            }

            if (launchButton != null)
            {
                launchButton.onClick.RemoveListener(HandleLaunch);
                launchButton.onClick.AddListener(HandleLaunch);
                launchButton.interactable = onLaunch != null;
            }
        }

        private void HandleLaunch()
        {
            if (launchHandler != null && bound != null)
            {
                launchHandler(bound);
            }
        }
    }
}
