using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Replays can skip what the learner has already seen. The first time through a mission its
    /// cinematics and Ohmar's explanations always play in full; once it has been played (Play
    /// again of a guided mission, or a boss with an earlier saved attempt) they can be skipped by
    /// holding A, Space or Enter. Skipping never records anything the learner did not do: a
    /// replay of a guided mission is unrecorded, and a boss's cinematics are presentation only.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        HoldToSkip guideSkip;
        string playedKey = "";
        bool playedValue;

        /// <summary>This learner has played the current mission before, so its cinematics and explanations can be skipped.</summary>
        public bool ReplayingMission
        {
            get
            {
                if (session == null || !session.IsBoardMission) return false;
                if (session.IsBasicsMission) return session.ReplayingBasics;
                if (session.IsConnectMission) return session.ReplayingConnect;
                if (session.IsSchoolIntro) return session.ReplayingBond;
                if (session.IsFactoryIntro) return session.ReplayingLight;
                if (session.IsPowerIntro) return session.ReplayingPanel;
                // The attempt being shown does not count: a first win or Game Over plays in full.
                string current = session.Stage == TrainingStage.Result ? session.Result?.id : session.Snapshot?.id;
                return PlayedBefore(session.MissionId, current);
            }
        }

        /// <summary>True while the skip chip for Ohmar's explanation is on screen.</summary>
        public bool GuideSkipVisible => guideSkip != null && guideSkip.Visible;

        bool PlayedBefore(string missionId, string excluding)
        {
            string key = session.LearnerId + "|" + missionId + "|" + excluding + "|" + (session.Result?.id ?? "");
            if (key == playedKey) return playedValue;
            playedKey = key;
            playedValue = provider.History().Any(a => a.missionId == missionId && a.id != excluding);
            return playedValue;
        }

        bool GuideSkippable =>
            session.IsBasicsMission ? session.Stage == TrainingStage.BasicsTeaching || session.Stage == TrainingStage.BasicsDemonstration
            : session.IsSchoolIntro || session.IsFactoryIntro || session.IsPowerIntro ? session.Stage == TrainingStage.BoardDemonstration
            : session.IsConnectMission && (session.Stage == TrainingStage.BoardSymbolTeaching || session.Stage == TrainingStage.BoardSymbolPractice);

        void BuildGuideSkip()
        {
            // Just above the dialogue's top-right corner, clear of Ohmar's line.
            guideSkip = new HoldToSkip(dialogue, "Skip explanation");
            GameUi.Place(guideSkip.Rect, Vector2.one, new Vector2(1, 0), new Vector2(0, 10), guideSkip.Rect.sizeDelta);
        }

        void UpdateGuideSkip()
        {
            if (guideSkip == null) return;
            bool allowed = session.IsBoardMission && !boardCinematic.Active && !PauseMenuOpen && !session.Paused && GuideSkippable && ReplayingMission;
            if (guideSkip.Tick(allowed)) SkipGuide();
        }

        /// <summary>Jumps past the explanation the learner has seen before, to their own turn.</summary>
        public void SkipGuide()
        {
            if (!ReplayingMission) return;
            VoiceOver.PlayerAdvanced();
            if (session.IsBasicsMission)
            {
                if (session.Stage == TrainingStage.BasicsTeaching) session.BeginBasicsDemonstration();
                if (session.Stage == TrainingStage.BasicsDemonstration)
                {
                    if (boardStation.BasicsDemoPlaying) boardStation.SkipBasicsDemo();
                    else session.BasicsDemonstrationCompleted();
                }
            }
            else if (session.IsConnectMission)
            {
                // The four symbols, shown and found, then straight to the wiring.
                for (int guard = 0; guard < 10 && (session.Stage == TrainingStage.BoardSymbolTeaching || session.Stage == TrainingStage.BoardSymbolPractice); guard++)
                {
                    if (session.Stage == TrainingStage.BoardSymbolTeaching) session.BoardSymbolDemonstrated();
                    else session.ConfirmBoardSymbol(session.BoardSymbolIndex);
                }

                boardStation.ShowSymbol(-1, false);
            }
            else if (session.IsSchoolIntro && session.Stage == TrainingStage.BoardDemonstration)
            {
                // The bond test seen before: straight to the learner's own bonding.
                StopBondDemo();
                session.BoardDemonstrationCompleted();
            }
            else if (session.IsFactoryIntro && session.Stage == TrainingStage.BoardDemonstration)
            {
                // The clamp seen before: straight to the learner's own lockout.
                StopClampDemo();
                session.BoardDemonstrationCompleted();
            }
            else if (session.IsPowerIntro && session.Stage == TrainingStage.BoardDemonstration)
            {
                // The clamp seen before: straight to the learner's own lockout of the main.
                StopPanelDemo();
                session.BoardDemonstrationCompleted();
            }

            WorkshopSoundPlayer.Play(WorkshopCue.Select);
            stageElapsed = 0;
            dirty = true;
        }
    }
}
