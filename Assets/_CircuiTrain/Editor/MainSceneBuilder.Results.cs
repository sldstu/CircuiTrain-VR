using System.Collections.Generic;
using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>Builds the Mission Complete and Mission Failed screens.</summary>
    public static partial class MainSceneBuilder
    {
        private static UiScreen BuildCompleteScreen(Transform canvas)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Complete");
            var screen = root.AddComponent<CompleteScreen>();
            var t = root.transform;

            UiBuildKit.CreateStretchedImage(t, "DimBackdrop",
                new Color(UiBuildKit.Background.r, UiBuildKit.Background.g, UiBuildKit.Background.b, 0.9f));

            var panel = UiBuildKit.CreatePanel(t, "Panel", UiBuildKit.Panel,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1120, 780));
            var p = panel.transform;

            UiBuildKit.CreateImage(p, "PanelTopRule", UiBuildKit.Safe,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 5));

            var banner = UiBuildKit.CreateText(p, "ResultBanner", "COMPETENT", 54,
                UiBuildKit.Safe, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -56), new Vector2(900, 64));

            var missionTitle = UiBuildKit.CreateText(p, "MissionTitleText", "Module Title", 24,
                UiBuildKit.Title, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -112), new Vector2(900, 32));

            // -- Stars -----------------------------------------------------------------------------
            var starIcons = new List<Image>();
            for (int i = 0; i < EarnedStarCount; i++)
            {
                float x = (i - 1) * 92f;
                starIcons.Add(UiBuildKit.CreateImage(p, $"StarIcon_{i}", UiBuildKit.Track,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, -166), new Vector2(76, 76)));
            }

            UiBuildKit.CreateText(p, "StarPlaceholderNote", "PLACEHOLDER — star icon art pending", 13,
                UiBuildKit.Placeholder, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -252), new Vector2(600, 20));

            var reason = UiBuildKit.CreateText(p, "ReasonText", "—", 16,
                UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -282), new Vector2(900, 44));

            // -- Stats -----------------------------------------------------------------------------
            var xpValue = StatRow(p, "Xp", "XP EARNED", "+0 XP", -350);
            var integrityValue = StatRow(p, "Integrity", "FINAL INTEGRITY", "0%", -410);
            var timeValue = StatRow(p, "Time", "TIME", "00:00", -470);
            var hazardValue = StatRow(p, "Hazards", "SAFETY INCIDENTS", "0", -530);
            var objectivesValue = StatRow(p, "Objectives", "OBJECTIVES", "0 / 0", -590);

            // -- Rank ------------------------------------------------------------------------------
            var rankLabel = UiBuildKit.CreateText(p, "RankLabel", "—", 18,
                UiBuildKit.Title, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64, -646), new Vector2(400, 24));

            var rankBar = UiBuildKit.CreateProgressBar(p, "RankProgressBar", UiBuildKit.Accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64, -676), new Vector2(600, 14));

            // -- VOLTI -----------------------------------------------------------------------------
            var volti = UiBuildKit.CreateSpriteAt(p, "VoltiCongrats", VoltiCharacterPath,
                new Vector2(1f, 0f), new Vector2(-24, 12), new Vector2(300, 300));
            if (volti != null)
            {
                volti.preserveAspect = true;
                volti.raycastTarget = false;
                volti.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            }

            // -- Buttons ---------------------------------------------------------------------------
            var retryButton = UiBuildKit.CreateButton(p, "RetryButton", "Retry",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(64, 32), new Vector2(240, 60));

            var continueButton = UiBuildKit.CreateButton(p, "ContinueButton", "Continue",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(324, 32), new Vector2(300, 60));

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "bannerText", banner);
                UiBuildKit.SetRef(so, "missionTitleText", missionTitle);
                UiBuildKit.SetRef(so, "reasonText", reason);
                UiBuildKit.SetRef(so, "timeValueText", timeValue);
                UiBuildKit.SetRef(so, "integrityValueText", integrityValue);
                UiBuildKit.SetRef(so, "hazardValueText", hazardValue);
                UiBuildKit.SetRef(so, "objectivesValueText", objectivesValue);
                UiBuildKit.SetRef(so, "retryButton", retryButton);
                UiBuildKit.SetObjectList(so, "starIcons", starIcons);
                UiBuildKit.SetRef(so, "xpValueText", xpValue);
                UiBuildKit.SetRef(so, "rankLabel", rankLabel);
                UiBuildKit.SetRef(so, "rankProgressBar", rankBar);
                UiBuildKit.SetRef(so, "continueButton", continueButton);
            });

            return screen;
        }

        private static UiScreen BuildFailedScreen(Transform canvas)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, "Screen_Failed");
            var screen = root.AddComponent<FailedScreen>();
            var t = root.transform;

            // Red-tinted backdrop, distinct from the Complete screen at a glance.
            UiBuildKit.CreateStretchedImage(t, "DimBackdrop", new Color32(0x1A, 0x06, 0x0A, 0xE6));

            var panel = UiBuildKit.CreatePanel(t, "Panel", UiBuildKit.Panel,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 660));
            var p = panel.transform;

            UiBuildKit.CreateImage(p, "PanelTopRule", UiBuildKit.Critical,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 5));

            var banner = UiBuildKit.CreateText(p, "ResultBanner", "NOT YET COMPETENT", 44,
                UiBuildKit.Critical, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -56), new Vector2(900, 56));

            var missionTitle = UiBuildKit.CreateText(p, "MissionTitleText", "Module Title", 22,
                UiBuildKit.Title, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -108), new Vector2(900, 30));

            var reason = UiBuildKit.CreateText(p, "ReasonText", "—", 18,
                UiBuildKit.Title, FontStyle.Normal, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -158), new Vector2(880, 70));

            var integrityValue = StatRow(p, "Integrity", "INTEGRITY AT FAILURE", "0%", -258);
            var timeValue = StatRow(p, "Time", "TIME", "00:00", -318);
            var hazardValue = StatRow(p, "Hazards", "SAFETY INCIDENTS", "0", -378);
            var objectivesValue = StatRow(p, "Objectives", "OBJECTIVES REACHED", "0 / 0", -438);

            var hintPanel = UiBuildKit.CreateImage(p, "HintPanel", new Color(1f, 1f, 1f, 0.04f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -500), new Vector2(-128, 80));

            var hintText = UiBuildKit.CreateText(hintPanel.transform, "HintText", "—", 16,
                UiBuildKit.Caution, FontStyle.Normal, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -8));

            var abortButton = UiBuildKit.CreateButton(p, "AbortButton", "Abort",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(64, 32), new Vector2(240, 60));

            var retryButton = UiBuildKit.CreateButton(p, "RetryButton", "Retry",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-64, 32), new Vector2(300, 60));

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetRef(so, "bannerText", banner);
                UiBuildKit.SetRef(so, "missionTitleText", missionTitle);
                UiBuildKit.SetRef(so, "reasonText", reason);
                UiBuildKit.SetRef(so, "timeValueText", timeValue);
                UiBuildKit.SetRef(so, "integrityValueText", integrityValue);
                UiBuildKit.SetRef(so, "hazardValueText", hazardValue);
                UiBuildKit.SetRef(so, "objectivesValueText", objectivesValue);
                UiBuildKit.SetRef(so, "retryButton", retryButton);
                UiBuildKit.SetRef(so, "hintText", hintText);
                UiBuildKit.SetRef(so, "abortButton", abortButton);
            });

            return screen;
        }

        /// <summary>
        /// A caption/value pair on a result panel's stat list. Returns the value label, which is
        /// what the screen serializes.
        /// </summary>
        private static Text StatRow(Transform panel, string name, string caption, string initialValue, float y)
        {
            UiBuildKit.CreateText(panel, $"{name}Caption", caption, 14,
                UiBuildKit.Subtitle, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64, y), new Vector2(420, 24));

            UiBuildKit.CreateImage(panel, $"{name}Rule", new Color(1f, 1f, 1f, 0.06f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y - 22), new Vector2(-128, 1));

            return UiBuildKit.CreateText(panel, $"{name}Value", initialValue, 20,
                UiBuildKit.Title, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64, y), new Vector2(360, 24));
        }
    }
}
