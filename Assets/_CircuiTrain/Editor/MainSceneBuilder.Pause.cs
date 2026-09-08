using CircuiTrain.UI;
using CircuiTrain.Session;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the pause overlay and the HUD's pause control.
    ///
    /// <para>
    /// The overlay is a sibling of the screens rather than a <c>UiScreen</c>. Going through
    /// <c>ScreenFlowController</c> would hide the HUD, and hiding the HUD is what tears down the
    /// attempt — pausing has to leave the session standing so Resume can put the learner back
    /// exactly where they were.
    /// </para>
    ///
    /// <para>
    /// The toggle button is built into the HUD's top bar, <b>not</b> under the overlay. The overlay
    /// drives its own <c>CanvasGroup</c> to alpha 0 when closed, so a toggle parented to it would
    /// vanish along with it and there would be no way back in.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const float PausePanelWidth = 760f;
        private const float PausePanelHeight = 540f;

        /// <summary>
        /// Builds <c>PauseOverlay</c> under <paramref name="canvas"/> and its toggle control inside
        /// <paramref name="hudRoot"/>'s top bar, then wires the two together.
        /// </summary>
        public static PauseOverlay BuildPauseOverlay(Transform canvas, Transform hudRoot, UIStyleKit kit,
            UiServices services, CheckpointManager checkpoints, UI.Audio.UiSoundDirector sound = null)
        {
            var go = new GameObject("PauseOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(PauseOverlay));
            go.transform.SetParent(canvas, false);
            UiBuildKit.StretchFull(go.GetComponent<RectTransform>());

            var overlay = go.GetComponent<PauseOverlay>();

            var overlayRoot = new GameObject("OverlayRoot", typeof(RectTransform));
            overlayRoot.transform.SetParent(go.transform, false);
            UiBuildKit.StretchFull(overlayRoot.GetComponent<RectTransform>());

            // Full-screen scrim, and it is a raycast target on purpose: while paused, clicks must not
            // reach the HUD underneath.
            UiBuildKit.CreateStretchedImage(overlayRoot.transform, "Scrim", kit.Scrim);

            var panel = UiBuildKit.CreateImage(overlayRoot.transform, "Panel", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(PausePanelWidth, PausePanelHeight));

            UiKitDressing.DressHud(panel, "large_panel_default", Color.white);
            UiKitDressing.AddCornerFrame(panel.rectTransform, 40f, kit.Amber);

            var p = panel.transform;

            UiComponentFactory.Header(kit, p, "Title", "Paused", kit.SizeH1, kit.Amber, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(-80f, 52f));

            var missionLabel = UiComponentFactory.Body(kit, p, "MissionLabel", string.Empty, kit.SizeBody,
                kit.TextMuted, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(-80f, 26f));

            var checkpointLabel = UiComponentFactory.Body(kit, p, "CheckpointLabel", string.Empty, kit.SizeSmall,
                kit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -136f), new Vector2(-80f, 24f));

            var resume = UiComponentFactory.PrimaryButton(kit, p, "ResumeButton", "Resume",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -190f), new Vector2(560f, kit.ButtonHeight));

            // Two buttons, never one. "Retry from Checkpoint" puts the learner back at the last
            // objective step they reached; "Retry Mission" throws the whole attempt away. Collapsing
            // them into a single "Retry" would silently pick one of those for the learner.
            var retryCheckpoint = UiComponentFactory.SecondaryButton(kit, p, "RetryCheckpointButton",
                "Retry from Checkpoint",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -274f), new Vector2(560f, kit.ButtonHeight), UiComponentFactory.AccentTone.Amber);

            var retryMission = UiComponentFactory.SecondaryButton(kit, p, "RetryMissionButton", "Retry Mission",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -358f), new Vector2(560f, kit.ButtonHeight), UiComponentFactory.AccentTone.Danger);

            UiComponentFactory.Body(kit, p, "RetryMissionNote",
                "Retry Mission clears this attempt's progress. Retry from Checkpoint keeps it up to the last step.",
                kit.SizeMicro, kit.TextDim, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 38f), new Vector2(-80f, 36f));

            Button toggle;
            Image toggleIcon;
            BuildPauseToggle(hudRoot, out toggle, out toggleIcon);

            UiBuildKit.Configure(overlay, so =>
            {
                UiBuildKit.SetRef(so, "services", services);
                UiBuildKit.SetRef(so, "checkpoints", checkpoints);
                UiBuildKit.SetRef(so, "toggleButton", toggle);
                UiBuildKit.SetRef(so, "toggleIcon", toggleIcon);
                UiBuildKit.SetRef(so, "pauseSprite", UiKitSprites.Hud("pause_button"));
                UiBuildKit.SetRef(so, "playSprite", UiKitSprites.Hud("play_button"));
                UiBuildKit.SetRef(so, "overlayRoot", overlayRoot);
                UiBuildKit.SetRef(so, "resumeButton", resume);
                UiBuildKit.SetRef(so, "retryMissionButton", retryMission);
                UiBuildKit.SetRef(so, "retryCheckpointButton", retryCheckpoint);
                UiBuildKit.SetRef(so, "checkpointLabel", checkpointLabel);
                UiBuildKit.SetRef(so, "missionLabel", missionLabel);
                UiBuildKit.SetBool(so, "freezeTimeScale", true);
                UiBuildKit.SetRef(so, "sound", sound);
            });

            return overlay;
        }

        /// <summary>
        /// Puts the pause control in the HUD's top bar, left of the timer. Idempotent: a second run
        /// finds the existing control and reuses it rather than stacking another one on top.
        /// </summary>
        private static void BuildPauseToggle(Transform hudRoot, out Button button, out Image icon)
        {
            button = null;
            icon = null;

            if (hudRoot == null)
            {
                Debug.LogWarning("[Pause] No HUD root supplied — the pause control was not built.");
                return;
            }

            Transform parent = hudRoot.Find("TopBar") ?? hudRoot;

            var existing = parent.Find("PauseToggle");
            if (existing != null)
            {
                button = existing.GetComponent<Button>();
                icon = existing.Find("Icon")?.GetComponent<Image>();
                return;
            }

            var go = new GameObject("PauseToggle", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            UiBuildKit.SetRect(go.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-268f, -18f), new Vector2(60f, 60f));

            var background = go.GetComponent<Image>();
            UiKitDressing.DressHud(background, "small_panel_default", Color.white);

            button = go.GetComponent<Button>();
            button.targetGraphic = background;

            // stop_button is the kit's third transport glyph. It is deliberately unused: there is no
            // "stop" action here that is not already Retry Mission or leaving the screen, and a
            // button that means one of two things is worse than one that is absent.
            icon = UiBuildKit.CreateImage(go.transform, "Icon", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(34f, 34f));

            icon.sprite = UiKitSprites.Hud("pause_button");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }
    }
}
