using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// A row of stars: filled amber for earned, outlined muted for empty — matching the
    /// "DIFFICULTY: ★★☆" and mission-complete star displays in the reference.
    /// </summary>
    public class StarRatingView : MonoBehaviour
    {
        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [Header("Widgets")]
        [SerializeField]
        [Tooltip("All star graphics in this row, left to right.")]
        private Image[] stars;

        [Header("Colors")]
        [SerializeField]
        [Tooltip("Dim the empty stars further than the style kit's muted colour.")]
        private bool dimEmptyStars = true;

        private int filledCount;
        private int visibleCount = -1;

        /// <summary>Stars currently shown as earned.</summary>
        public int Filled => filledCount;

        private void Awake()
        {
            Refresh();
        }

        /// <summary>Sets how many stars read as earned.</summary>
        public void SetRating(int filled)
        {
            filledCount = Mathf.Max(0, filled);
            Refresh();
        }

        /// <summary>
        /// Sets how many stars are visible at all, for ratings out of fewer than the row's capacity
        /// (a 3-star difficulty in a 5-star row, for instance). Pass -1 to show every star.
        /// </summary>
        public void SetRating(int filled, int outOf)
        {
            filledCount = Mathf.Max(0, filled);
            visibleCount = outOf;
            Refresh();
        }

        private void Refresh()
        {
            if (stars == null)
            {
                return;
            }

            Sprite filledSprite = style != null ? style.StarFilled : null;
            Sprite emptySprite = style != null ? style.StarOutline : null;

            Color filledColor = style != null ? style.Amber : Color.yellow;
            Color emptyColor = style != null
                ? (dimEmptyStars ? style.TextDim : style.Muted)
                : Color.gray;

            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null)
                {
                    continue;
                }

                bool visible = visibleCount < 0 || i < visibleCount;
                stars[i].gameObject.SetActive(visible);

                if (!visible)
                {
                    continue;
                }

                bool isFilled = i < filledCount;

                if (isFilled && filledSprite != null)
                {
                    stars[i].sprite = filledSprite;
                }
                else if (!isFilled && emptySprite != null)
                {
                    stars[i].sprite = emptySprite;
                }

                stars[i].color = isFilled ? filledColor : emptyColor;
            }
        }
    }
}
