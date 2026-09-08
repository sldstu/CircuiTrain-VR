using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the Options and Credits placeholder screens. They are not part of the six screens in
    /// this pass, but the Main Menu has to navigate somewhere — a marked stub beats a dead button.
    /// </summary>
    public static partial class MainSceneBuilder
    {
        /// <summary>
        /// The Handbook stub, exposed so <see cref="UiKitRetrofit"/> can add it to a scene that was
        /// built before the Hub existed. A stub is honest about not being built yet; the alternative
        /// was a sidebar entry that does nothing when pressed.
        /// </summary>
        public static UiScreen BuildHandbookStub(Transform canvas)
        {
            return BuildStubScreen(canvas, "Screen_Handbook", ScreenId.Handbook, "Handbook",
                "The PEC reference handbook will live here.");
        }

        private static UiScreen BuildStubScreen(Transform canvas, string objectName, ScreenId id, string title, string body)
        {
            var root = UiBuildKit.CreateScreenRoot(canvas, objectName);
            var screen = root.AddComponent<StubScreen>();
            var t = root.transform;

            UiBuildKit.CreateStretchedImage(t, "Background", UiBuildKit.Background);

            UiBuildKit.CreateText(t, "TitleText", title, 60, UiBuildKit.Title, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(900, 80));

            UiBuildKit.CreateImage(t, "AccentLine", UiBuildKit.Accent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -180), new Vector2(360, 6));

            UiBuildKit.CreateText(t, "BodyText", body, 24, UiBuildKit.Subtitle, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 80));

            UiBuildKit.CreateText(t, "StubNotice", "PLACEHOLDER SCREEN — not part of this build pass", 15,
                UiBuildKit.Placeholder, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -56), new Vector2(900, 28));

            var backButton = UiBuildKit.CreateButton(t, "BackButton", "< Back",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24, -24), new Vector2(160, 52));

            UiBuildKit.Configure(screen, so =>
            {
                UiBuildKit.SetEnum(so, "screenId", (int)id);
                UiBuildKit.SetEnum(so, "backTarget", (int)ScreenId.Dashboard);
                UiBuildKit.SetRef(so, "backButton", backButton);
            });

            return screen;
        }
    }
}
