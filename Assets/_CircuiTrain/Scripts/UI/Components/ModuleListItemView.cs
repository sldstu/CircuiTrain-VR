using System;
using System.Collections;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CircuiTrain.UI.Components
{
    /// <summary>
    /// One row in the Mission Select module list: index, title, difficulty stars, and a lock badge.
    /// Replaces the grid card from the previous pass — the reference lays modules out as a numbered
    /// vertical list, with the selected row carrying an amber highlight border.
    ///
    /// <para>
    /// Every colour and sprite comes from <see cref="UIStyleKit"/>. The row reads no provider
    /// directly; the screen binds it.
    /// </para>
    /// </summary>
    public class ModuleListItemView : MonoBehaviour
    {
        [Header("Style")]
        [SerializeField]
        private UIStyleKit style;

        [Header("Widgets")]
        [SerializeField]
        private Button selectButton;

        [SerializeField]
        private Image rowFill;

        [SerializeField]
        [Tooltip("Border ring drawn over the row, tinted amber when selected.")]
        private Image rowBorder;

        [SerializeField]
        private Text indexLabel;

        [SerializeField]
        private Text titleLabel;

        [SerializeField]
        private StarRatingView difficultyStars;

        [SerializeField]
        [Tooltip("Padlock badge on the right of the row.")]
        private Image lockIcon;

        [SerializeField]
        [Style.OptionalReference("rows without a lock pill leave this null")]
        [Tooltip("Small pill behind the lock icon.")]
        private Image lockBadge;

        /// <summary>The module this row currently shows.</summary>
        public string MissionId { get; private set; }

        /// <summary>True when this row is the highlighted one.</summary>
        public bool IsSelected { get; private set; }
        private UnityAction selectionHandler;

        /// <summary>
        /// Populates the row. Safe to call repeatedly — the click listener is rebuilt rather than
        /// accumulated.
        /// </summary>
        public void Bind(
            int displayIndex,
            MissionInfo mission,
            MissionLockState lockState,
            CompetencyRating? rating,
            bool isSelected,
            Action<string> onSelected)
        {
            if (mission == null)
            {
                Debug.LogWarning("[ModuleListItemView] Bind called with a null mission. Ignoring.");
                return;
            }

            MissionId = mission.MissionId;
            IsSelected = isSelected;

            bool locked = lockState == MissionLockState.Locked;

            if (indexLabel != null)
            {
                indexLabel.text = $"{displayIndex}.";
            }

            if (titleLabel != null)
            {
                titleLabel.text = mission.Title;
            }

            // Missions show no stars: the owner asked for them to go, and a pass is already shown
            // by the check badge.
            if (difficultyStars != null)
            {
                difficultyStars.gameObject.SetActive(false);
            }

            ApplyArt(mission.MissionId);
            ApplyState(locked, isSelected, rating, lockState==MissionLockState.Completed);

            if (selectButton != null)
            {
                selectButton.interactable = !locked;
                ClearSelectionHandler();

                if (!locked)
                {
                    string id = mission.MissionId;
                    selectionHandler=()=>onSelected?.Invoke(id);
                    selectButton.onClick.AddListener(selectionHandler);
                }
            }
        }

        /// <summary>
        /// Populates the row from a <see cref="ModuleInfo"/> (the module level of the popup). Mirrors
        /// the mission overload but shows no difficulty stars, since a module is a group, not a graded
        /// unit. Selecting the row invokes <paramref name="onSelected"/> with the module id.
        /// </summary>
        public void Bind(
            int displayIndex,
            ModuleInfo module,
            MissionLockState lockState,
            CompetencyRating? rating,
            bool isSelected,
            Action<string> onSelected)
        {
            if (module == null)
            {
                Debug.LogWarning("[ModuleListItemView] Bind called with a null module. Ignoring.");
                return;
            }

            MissionId = module.ModuleId;
            IsSelected = isSelected;

            bool locked = lockState == MissionLockState.Locked;

            if (indexLabel != null)
            {
                indexLabel.text = $"{displayIndex}.";
            }

            if (titleLabel != null)
            {
                titleLabel.text = module.Title;
            }

            if (difficultyStars != null)
            {
                difficultyStars.gameObject.SetActive(false);
                difficultyStars.SetRating(0);
            }

            ApplyState(locked, isSelected, rating, lockState==MissionLockState.Completed);

            if (selectButton != null)
            {
                selectButton.interactable = !locked;
                ClearSelectionHandler();

                if (!locked)
                {
                    string id = module.ModuleId;
                    selectionHandler=()=>onSelected?.Invoke(id);
                    selectButton.onClick.AddListener(selectionHandler);
                }
            }
        }

        private void ClearSelectionHandler()
        {
            if(selectionHandler!=null) selectButton.onClick.RemoveListener(selectionHandler);
            selectionHandler=null;
        }

        private bool shownLocked, shownSelected, shownComplete;
        private CompetencyRating? shownRating;
        private Coroutine revealRoutine;

        /// <summary>
        /// The card's moment of opening, shown once when a mission unlocks: it starts locked, the
        /// padlock rattles and bursts into sparks, and the card lights up with a NEW tag.
        /// </summary>
        public void RevealUnlock(float delay)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (revealRoutine != null)
            {
                StopCoroutine(revealRoutine);
            }

            revealRoutine = StartCoroutine(RevealRoutine(delay));
        }

        private IEnumerator RevealRoutine(float delay)
        {
            bool locked = shownLocked, selected = shownSelected, complete = shownComplete;
            var rating = shownRating;
            bool interactable = selectButton != null && selectButton.interactable;
            ApplyState(true, false, null, false);
            if (selectButton != null) selectButton.interactable = false;
            yield return new WaitForSecondsRealtime(delay);
            var badge = lockBadge != null ? lockBadge.rectTransform : lockIcon != null ? lockIcon.rectTransform : null;
            Vector2 home = badge != null ? badge.anchoredPosition : Vector2.zero;
            float start = Time.unscaledTime;
            while (badge != null && Time.unscaledTime - start < .55f)
            {
                float t = Time.unscaledTime - start;
                badge.anchoredPosition = home + new Vector2(Mathf.Sin(t * 70f) * 6f * (1f - t / .55f), 0);
                yield return null;
            }

            if (badge != null) badge.anchoredPosition = home;
            Burst(badge != null ? badge : (RectTransform)transform);
            ApplyState(locked, selected, rating, complete);
            if (selectButton != null) selectButton.interactable = interactable;
            AddNewTag();
            start = Time.unscaledTime;
            while (Time.unscaledTime - start < .4f)
            {
                float t = (Time.unscaledTime - start) / .4f;
                transform.localScale = Vector3.one * (1f + .08f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }

            transform.localScale = Vector3.one;
            revealRoutine = null;
        }

        private void Burst(RectTransform from)
        {
            var skin = HudSkin.Current;
            var root = (RectTransform)transform;
            Vector2 centre = root.InverseTransformPoint(from.TransformPoint(from.rect.center));
            for (int i = 0; i < 16; i++)
            {
                var spark = GameUi.Image(root, "Spark", skin.circle, i % 3 == 0 ? Color.white : GameUi.AccentHover, false);
                spark.rectTransform.sizeDelta = Vector2.one * UnityEngine.Random.Range(5f, 10f);
                spark.rectTransform.anchorMin = spark.rectTransform.anchorMax = root.pivot;
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .8f + .4f) * UnityEngine.Random.Range(180f, 420f);
                // Anchored at the pivot, so local coordinates are anchored positions.
                StartCoroutine(Fly(spark, centre, velocity));
            }
        }

        private IEnumerator Fly(Image spark, Vector2 position, Vector2 velocity)
        {
            float start = Time.unscaledTime;
            spark.rectTransform.anchoredPosition = position;
            while (Time.unscaledTime - start < .8f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                velocity += Vector2.down * 700f * dt;
                spark.rectTransform.anchoredPosition += velocity * dt;
                spark.color = GameUi.WithAlpha(spark.color, 1f - (Time.unscaledTime - start) / .8f);
                yield return null;
            }

            Destroy(spark.gameObject);
        }

        private void AddNewTag()
        {
            if (transform.Find("New tag") != null)
            {
                return;
            }

            var tag = GameUi.Pill(transform, "New tag", GameUi.Accent, GameUi.AccentHover);
            GameUi.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(64, 28));
            var label = GameUi.Label(tag.rectTransform, "Label", "NEW", 15, GameUi.AccentInk, FontStyle.Bold, TextAnchor.MiddleCenter);
            GameUi.Stretch(label.rectTransform);
        }

        private void ApplyState(bool locked, bool isSelected, CompetencyRating? rating, bool complete)
        {
            if (style == null)
            {
                return;
            }

            shownLocked = locked;
            shownSelected = isSelected;
            shownRating = rating;
            shownComplete = complete;

            // Row fill: selected rows carry the reference's dim amber wash.
            if (rowFill != null)
            {
                rowFill.color = isSelected ? style.AmberDim : style.PanelFill;
            }

            if (rowBorder != null)
            {
                rowBorder.color = isSelected ? style.Amber : style.PanelBorder;
            }

            Color textColor = locked
                ? style.TextDim
                : isSelected
                    ? style.TextPrimary
                    : style.TextPrimary;

            if (titleLabel != null)
            {
                titleLabel.color = textColor;
            }

            if (indexLabel != null)
            {
                indexLabel.color = locked ? style.TextDim : style.Amber;
            }

            // Badge: padlock when locked, a check once cleared, a play mark when it is open. On the
            // highlighted card the badge is amber, so its mark is drawn dark to stay visible.
            if (lockIcon != null)
            {
                var skin = HudSkin.Current;
                lockIcon.sprite = locked ? style.LockClosed
                    : complete ? (skin.iconCheck != null ? skin.iconCheck : style.CheckDone)
                    : skin.iconPlay != null ? skin.iconPlay : style.LockOpen;
                lockIcon.preserveAspect = true;
                lockIcon.color = locked
                    ? style.TextDim
                    : isSelected
                        ? style.TextOnAmber
                        : complete
                            ? style.Success
                            : style.Amber;
            }

            if (lockBadge != null)
            {
                lockBadge.color = isSelected && !locked ? style.Amber : style.PanelFillRaised;
            }
        }

        /// <summary>
        /// Shows the mission's picture when one has been rendered into Resources/MissionArt, in
        /// place of the card's "Image coming soon" placeholder.
        /// </summary>
        private void ApplyArt(string missionId)
        {
            var thumb = FindChildImage("Thumb");
            if (thumb == null)
            {
                return;
            }

            var art = Resources.Load<Sprite>("MissionArt/" + missionId);
            var caption = FindChildText("ThumbCaption");
            if (art != null)
            {
                thumb.sprite = art;
                thumb.type = Image.Type.Simple;
                thumb.preserveAspect = false;
                thumb.color = Color.white;
            }

            if (caption != null)
            {
                caption.gameObject.SetActive(art == null);
            }
        }

        private Image FindChildImage(string childName)
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                if (image.name == childName) return image;
            }

            return null;
        }

        private Text FindChildText(string childName)
        {
            foreach (var text in GetComponentsInChildren<Text>(true))
            {
                if (text.name == childName) return text;
            }

            return null;
        }
    }
}
