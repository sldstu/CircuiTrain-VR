using System.Linq;
using CircuiTrain.UI.HUD;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// "Your controller": in Tool basics' introduction, when a controller is connected, a big
    /// labelled map of the PS4 controller shows what each button does on the board, before the
    /// steps card. The learner reads it at their own pace and presses Got it. Once a session.
    /// The card also turns the controller drawing in the corner on or off (it starts off).
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        string controlsSeenKey = "";
        /// <summary>The "your controller" card is up.</summary>
        public bool ControlsCardVisible => ResultsCardVisible && resultsKey.StartsWith("controls|", System.StringComparison.Ordinal);

        /// <summary>True while the controller card is up.</summary>
        bool ControlsFirst()
        {
            if (Gamepad.current == null) return false;
            string key = session.MissionId + "|" + session.Stage;
            if (controlsSeenKey == key) return false;
            speaker.text = "MANONG OHMAR · YOUR CONTROLLER"; Say("");
            ShowControlsCard(key);
            return true;
        }

        void ShowControlsCard(string key)
        {
            string cardKey = "controls|" + key;
            if (cardKey == resultsKey && ResultsCardVisible) return;
            NewCard(1240, 680, GameUi.Accent);
            ResultsHeadline = "YOUR CONTROLLER";
            ResultsRows = ControllerDiagram.BoardControls.Select(c => c.does).ToArray();
            CardText("Kicker", LocationLabel + BoardMissionTitle, 16, GameUi.TextDim, 48, 30, 1140, 24, FontStyle.Bold);
            CardText("Title", "YOUR CONTROLLER", 36, GameUi.Accent, 48, 54, 1140, 46, FontStyle.Bold);
            CardText("Lead", "What each button does on the board. A copy of it can stay in the corner and light up whatever you press.", 18, GameUi.Text, 48, 100, 1140, 26, FontStyle.Bold);
            var map = ControllerDiagram.Build(resultsCard, 600, 270, ControllerDiagram.BoardControls, 24);
            map.anchorMin = map.anchorMax = new Vector2(.5f, 1); map.pivot = new Vector2(.5f, 1);
            map.anchoredPosition = new Vector2(0, -152);
            Button onScreen = null;
            onScreen = CardButton(OnScreenLabel(), () =>
            {
                GameSettings.ControllerOnScreen = !GameSettings.ControllerOnScreen;
                onScreen.GetComponentInChildren<Text>().text = OnScreenLabel().ToUpperInvariant();
            });
            onScreen.name = "Controller on screen";
            CardButton("Got it", () => { controlsSeenKey = key; HideResults(); dirty = true; }, GameButtonKind.Primary);
            PrimaryName = "Got it";
            FinishCard(cardKey);
        }

        static string OnScreenLabel() => GameSettings.ControllerOnScreen ? "Controller on screen: ON" : "Controller on screen: OFF";
    }
}
