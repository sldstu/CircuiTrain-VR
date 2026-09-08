using CircuiTrain.UI;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Main Menu to match panel 1 of the reference storyboard: two-tone CircuiTrain
    /// wordmark at the top, a tight vertical stack with PLAY as the single amber primary and the
    /// rest as dark outlined secondaries, over the darkened background plate.
    ///
    /// <para>
    /// Every colour, sprite, size, and gap comes from <see cref="UIStyleKit"/> via
    /// <see cref="UiComponentFactory"/> — there is no one-off styling in this file beyond layout
    /// positions.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string MainMenuBackgroundPath = "Assets/Art/Backgrounds/MainMenu_Background.png";
        private const string VoltiCharacterPath = "Assets/Art/Characters/VOLTI_Character.png";

        private static UiScreen BuildMainMenuScreen(Transform canvas, UIStyleKit kit)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_MainMenu");
            var screen = root.AddComponent<MainMenuScreen>();
            var t = root.transform;

            UiBuildKit.CreateBackgroundSprite(t, "Background_Image", MainMenuBackgroundPath);
            UiBuildKit.CreateStretchedImage(t, "Scrim", kit.Scrim);

            BuildWordmark(kit, t);

            // -- Button stack --------------------------------------------------------------------
            // Tightly stacked and centred, matching the reference's narrow column. PLAY is the only
            // primary; everything else is a dark outlined secondary.
            const float buttonWidth = 560f;
            float h = kit.ButtonHeight;
            float gap = kit.StackGap;
            float top = 40f;

            var playButton = UiComponentFactory.PrimaryButton(kit, t, "PlayButton", "Play",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, top), new Vector2(buttonWidth, h));

            var modulesButton = SecondaryStackButton(kit, t, "ModulesButton", "Modules", buttonWidth, h, top - (h + gap));
            var optionsButton = SecondaryStackButton(kit, t, "OptionsButton", "Options", buttonWidth, h, top - 2f * (h + gap));
            var creditsButton = SecondaryStackButton(kit, t, "CreditsButton", "Credits", buttonWidth, h, top - 3f * (h + gap));
            var exitButton = SecondaryStackButton(kit, t, "ExitButton", "Exit", buttonWidth, h, top - 4f * (h + gap));

            // -- Rank chip -----------------------------------------------------------------------
            // Not present in the storyboard panel; kept because it is live provider data and proves
            // the mock chain is wired. Deliberately quiet so it does not compete with the wordmark.
            BuildRankChip(kit, t, out Text rankLabel, out Text xpLabel, out ProgressBarView rankBar);

            // -- VOLTI ---------------------------------------------------------------------------
            // The flow outline specifies "Volti greets and gives motivation" at the main menu, so he
            // stays even though the small storyboard mockup omits him.
            var volti = UiBuildKit.CreateSpriteAt(t, "VoltiPortrait", VoltiCharacterPath,
                new Vector2(1f, 0f), new Vector2(-56, 0), new Vector2(400, 400));
            if (volti != null)
            {
                volti.preserveAspect = true;
                volti.raycastTarget = false;
                volti.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            }

            UiComponentFactory.Body(kit, t, "VersionText", "v0.1.0 — CircuiTrain-VR", kit.SizeSmall,
                kit.TextDim, TextAnchor.LowerLeft,
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(32, 24), new Vector2(420, 26));

            UiComponentFactory.Header(kit, t, "AlignmentText", "TESDA EIM NC II Aligned", kit.SizeSmall,
                kit.TextDim, TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(600, 26));

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "playButton", playButton);
                UiBuildKit.SetRef(so, "modulesButton", modulesButton);
                UiBuildKit.SetRef(so, "optionsButton", optionsButton);
                UiBuildKit.SetRef(so, "creditsButton", creditsButton);
                UiBuildKit.SetRef(so, "exitButton", exitButton);
                UiBuildKit.SetRef(so, "rankLabel", rankLabel);
                UiBuildKit.SetRef(so, "xpLabel", xpLabel);
                UiBuildKit.SetRef(so, "rankBarView", rankBar);
            });

            return screen;
        }

        private static Button SecondaryStackButton(UIStyleKit kit, Transform parent, string name, string label,
            float width, float height, float y)
        {
            return UiComponentFactory.SecondaryButton(kit, parent, name, label,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, y), new Vector2(width, height));
        }

        /// <summary>
        /// The two-tone CircuiTrain wordmark: "CIRCUI" in white, "TRAIN" in amber, bold italic —
        /// approximating the reference logo's treatment with type until the real logotype lands.
        ///
        /// <para>
        /// <paramref name="scale"/> and <paramref name="includeSubtitle"/> exist so the Hub can show
        /// the same mark smaller without a second copy of the treatment. When the real logotype
        /// lands it replaces this one function and every screen picks it up.
        /// </para>
        /// </summary>
        private static void BuildWordmark(UIStyleKit kit, Transform parent, float scale = 1f, float top = -215f,
            bool includeSubtitle = true)
        {
            var holder = new GameObject("Wordmark", typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            UiBuildKit.SetRect(holder.GetComponent<RectTransform>(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, top), new Vector2(1400 * scale, 150 * scale));

            int size = Mathf.RoundToInt(kit.SizeDisplay * scale);

            var circui = UiComponentFactory.Header(kit, holder.transform, "WordmarkCircui", "Circui", size,
                kit.TextPrimary, TextAnchor.MiddleRight,
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            circui.fontStyle = FontStyle.BoldAndItalic;

            var train = UiComponentFactory.Header(kit, holder.transform, "WordmarkTrain", "Train", size,
                kit.Amber, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            train.fontStyle = FontStyle.BoldAndItalic;

            UiBuildKit.CreateImage(holder.transform, "AccentUnderline", kit.Amber,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0, -8 * scale), new Vector2(420 * scale, 5 * scale));

            if (!includeSubtitle)
            {
                return;
            }

            UiComponentFactory.Body(kit, parent, "SubtitleText", "Electrical Wiring Simulator", kit.SizeH3,
                kit.TextMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -332), new Vector2(1000, 36));

            UiComponentFactory.Body(kit, parent, "WordmarkPlaceholderNote", "placeholder wordmark — final logotype pending",
                kit.SizeMicro, kit.Caution, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -368), new Vector2(900, 20));
        }

        /// <summary>
        /// Rank/XP chip, shared by Main Menu and Mission Select. Built from PanelBase and a
        /// ProgressBar so it picks up the same radius, border, and bar styling as everything else.
        /// </summary>
        private static RectTransform BuildRankChip(UIStyleKit kit, Transform parent,
            out Text rankLabel, out Text xpLabel, out ProgressBarView rankBar)
        {
            var chip = UiComponentFactory.PanelBase(kit, parent, "RankChip",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40, -40), new Vector2(400, 104));

            rankLabel = UiComponentFactory.Header(kit, chip, "RankLabel", "—", kit.SizeH3,
                kit.Amber, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20, -16), new Vector2(260, 26));

            xpLabel = UiComponentFactory.Header(kit, chip, "XpLabel", "— XP", kit.SizeSmall,
                kit.TextMuted, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20, -16), new Vector2(140, 26));

            rankBar = UiComponentFactory.ProgressBar(kit, chip, "RankProgressBar",
                ProgressBarView.BarMode.Accent, null, false,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(-40, kit.BarHeight));

            return chip;
        }
    }
}
