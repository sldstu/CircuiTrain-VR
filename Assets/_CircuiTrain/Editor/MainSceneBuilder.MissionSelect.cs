using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the shared module row prefab.
    ///
    /// <para>
    /// Mission Select itself is now the world map (see the MissionMap partial); this row is what
    /// its multi-module location popup lists. The vertical-list screen and the earlier card grid
    /// are both retired.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string MissionSelectBackgroundPath = "Assets/Art/Backgrounds/MissionSelect_Background.png";
        private const string ModuleRowPrefabPath = UiPrefabFolder + "/ModuleListItem.prefab";

        private const int DifficultyStarCount = 5;
        private const int EarnedStarCount = 3;

        private const float ListPanelWidth = 1020f;
        // Sized to hug six rows exactly: header block + 6 rows + gaps + bottom padding.
        private const float ListPanelHeight = 610f;

        /// <summary>
        /// One module row: "N. Title" on the left, difficulty stars centre-right, padlock badge on
        /// the right. Single-line and compact, matching the reference's list density.
        /// </summary>
        private static ModuleListItemView BuildModuleRowPrefab(UIStyleKit kit)
        {
            float h = kit.ListRowHeight;

            var go = new GameObject("ModuleListItem",
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ModuleListItemView));

            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, h));

            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = h;
            element.flexibleHeight = 0f;

            var rowFill = go.GetComponent<Image>();
            rowFill.sprite = kit.PanelR8;
            rowFill.type = Image.Type.Sliced;
            rowFill.color = kit.PanelFill;

            var t = go.transform;

            var rowBorder = UiBuildKit.CreateStretchedImage(t, "RowBorder", kit.PanelBorder);
            rowBorder.sprite = kit.PanelR8Border;
            rowBorder.type = Image.Type.Sliced;
            rowBorder.raycastTarget = false;

            var indexLabel = UiComponentFactory.Header(kit, t, "IndexLabel", "1.", kit.SizeH3,
                kit.TextMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(24, 0), new Vector2(52, 0));

            // Title Case, not caps — the reference reserves caps for section headers.
            var titleLabel = UiComponentFactory.Label(kit, t, "TitleLabel", "Module Title", kit.SizeH3,
                kit.TextPrimary, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(84, 0), new Vector2(520, 0));

            var stars = UiComponentFactory.StarRating(kit, t, "DifficultyStars", DifficultyStarCount, 22f, 6f,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-104, 0));

            var lockBadge = UiBuildKit.CreateImage(t, "LockBadge", kit.PanelFillRaised,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(44, 44));
            lockBadge.sprite = kit.Circle;
            lockBadge.raycastTarget = false;

            var lockIcon = UiBuildKit.CreateImage(lockBadge.transform, "LockIcon", kit.TextDim,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            lockIcon.sprite = kit.LockClosed;
            lockIcon.raycastTarget = false;

            // Hover tint sits on its own graphic so Bind() can recolour the row fill by state
            // without fighting the Button's ColorBlock.
            var hover = UiBuildKit.CreateStretchedImage(t, "HoverOverlay", Color.white);
            hover.sprite = kit.PanelR8;
            hover.type = Image.Type.Sliced;
            hover.raycastTarget = false;

            var button = go.GetComponent<Button>();
            button.targetGraphic = hover;

            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(kit.Amber.r, kit.Amber.g, kit.Amber.b, 0.14f);
            colors.pressedColor = new Color(kit.Amber.r, kit.Amber.g, kit.Amber.b, 0.28f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0f, 0f, 0f, 0f);
            button.colors = colors;

            var view = go.GetComponent<ModuleListItemView>();
            UiBuildKit.Configure(view, so =>
            {
                UiBuildKit.SetRef(so, "style", kit);
                UiBuildKit.SetRef(so, "selectButton", button);
                UiBuildKit.SetRef(so, "rowFill", rowFill);
                UiBuildKit.SetRef(so, "rowBorder", rowBorder);
                UiBuildKit.SetRef(so, "indexLabel", indexLabel);
                UiBuildKit.SetRef(so, "titleLabel", titleLabel);
                UiBuildKit.SetRef(so, "difficultyStars", stars);
                UiBuildKit.SetRef(so, "lockIcon", lockIcon);
                UiBuildKit.SetRef(so, "lockBadge", lockBadge);
            });

            return SavePrefab(go, ModuleRowPrefabPath)?.GetComponent<ModuleListItemView>();
        }
    }
}
