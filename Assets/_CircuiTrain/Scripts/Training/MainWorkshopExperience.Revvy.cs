using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Revvy in Aling Kuryenta's house: his body, voice, floating wires and sparks in the sala, his
    /// live portrait under his health bar, and his reactions to the learner's work. Presentation
    /// only; the fight itself is the board station's.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        static readonly Color RevvyTint=new Color(.35f,.85f,1f);
        RevvyPerformance revvyPerformance, revvyPortraitPerformance;
        RevvyNoodles revvyNoodles, revvyPortraitNoodles;
        MadameShortEffects revvyEffects, revvyPortraitEffects;
        GameObject revvyPortraitModel;
        Vector3 madamePortraitAt, revvyPortraitAt;
        Quaternion madamePortraitLook, revvyPortraitLook;
        bool IsRevvy => session.IsResidentialMission && session.MissionId==BoardAssessment.RevvyMissionId;
        public RevvyPerformance RevvyPerformance => revvyPerformance;
        public RevvyNoodles RevvyNoodles => revvyNoodles;
        public bool RevvyInRoom => house!=null && house.Boss!=null && house.Boss.activeInHierarchy;
        public bool RevvyPortraitVisible => BossPortraitVisible && revvyPortraitModel!=null && revvyPortraitModel.activeInHierarchy;

        void BuildRevvyPresentation()
        {
            if(house==null || house.Boss==null || boardCinematic==null) return;
            var revvy=house.Boss;
            bool wasActive=revvy.activeSelf;
            // Effects size themselves from his drawn body, so he is shown while they are made.
            revvy.SetActive(true);
            if(portraitCamera!=null) {
                madamePortraitAt=portraitCamera.transform.position; madamePortraitLook=portraitCamera.transform.rotation;
                // His portrait is a plain copy, made before his own performance is attached.
                revvyPortraitModel=Instantiate(revvy,transform); revvyPortraitModel.name="Revvy portrait actor";
                revvyPortraitModel.transform.SetPositionAndRotation(new Vector3(9000,-9000,9010),Quaternion.Euler(0,180,0));
                revvyPortraitModel.transform.localScale=Vector3.one;
                foreach(var item in revvyPortraitModel.GetComponentsInChildren<Transform>(true)) item.gameObject.layer=31;
                var centre=revvyPortraitModel.transform.position+Vector3.up*.66f;
                revvyPortraitAt=centre+new Vector3(0,.04f,-2.35f); revvyPortraitLook=Quaternion.LookRotation(centre-revvyPortraitAt);
                revvyPortraitPerformance=revvyPortraitModel.AddComponent<RevvyPerformance>();
                revvyPortraitPerformance.Audible=false; revvyPortraitPerformance.InPlace=true; revvyPortraitPerformance.Initialize(revvyPortraitModel);
                revvyPortraitNoodles=RevvyNoodles.Create(transform,revvyPortraitModel,31);
                revvyPortraitEffects=MadameShortEffects.Create(transform,revvyPortraitModel,31,RevvyTint);
                revvyPortraitEffects.Crackled+=()=>portraitFlash=1;
                revvyPortraitModel.SetActive(false);
            }
            revvyPerformance=revvy.AddComponent<RevvyPerformance>(); revvyPerformance.Initialize(revvy);
            revvyEffects=MadameShortEffects.Create(transform,revvy,revvy.layer,RevvyTint);
            revvyNoodles=RevvyNoodles.Create(transform,revvy,revvy.layer);
            boardCinematic.SetRevvy(house,revvy.transform,revvyPerformance,revvyEffects,revvyNoodles);
            revvy.SetActive(wasActive);
        }

        /// <summary>He is in the sala for his whole mission, from his entrance until he vanishes.</summary>
        void ShowRevvy()
        {
            if(house==null || house.Boss==null) return;
            bool cinematic=boardCinematic.Active && boardCinematic.RevvyCinematic;
            bool show=IsRevvy && (session.Stage==TrainingStage.Assessment || cinematic || session.Stage==TrainingStage.Result && !boardCinematic.RevvyGone);
            if(house.Boss.activeSelf!=show) house.Boss.SetActive(show);
        }
        void SyncRevvy()
        {
            ShowRevvy();
            if(IsRevvy && session.Stage==TrainingStage.Ready && !boardCinematic.Active) {
                boardCinematic.ResetRevvy();
                revvyPerformance?.SetHealth(1); revvyPortraitPerformance?.SetHealth(1);
                revvyPerformance?.SetPresentation(BossReaction.Idle); revvyPortraitPerformance?.SetPresentation(BossReaction.Idle);
            }
        }
        /// <summary>
        /// The workshop is closing (back to the missions, the map or the menu): Revvy lives in the house,
        /// outside it, so his body, voice and sparks are put away here, mid-fight or after a loss alike.
        /// </summary>
        void PutRevvyAway()
        {
            revvyPerformance?.SetPaused(true);
            if(revvyEffects!=null) revvyEffects.Ambient=false;
            if(revvyPortraitEffects!=null) revvyPortraitEffects.Ambient=false;
            if(house!=null && house.Boss!=null && house.Boss.activeSelf) house.Boss.SetActive(false);
        }
        /// <summary>His HUD: the health bar, the live portrait in the bar's frame, his ambient crackle.</summary>
        void ApplyRevvyHud(bool fight,bool paused)
        {
            ShowRevvy();
            bool revvy=fight && IsRevvy;
            if(revvyPortraitModel!=null && revvyPortraitModel.activeSelf!=revvy) revvyPortraitModel.SetActive(revvy);
            if(portraitCamera!=null && (revvy || session.IsBoardBoss))
                portraitCamera.transform.SetPositionAndRotation(revvy ? revvyPortraitAt:madamePortraitAt,revvy ? revvyPortraitLook:madamePortraitLook);
            bool live=IsRevvy && RevvyInRoom && !paused;
            if(revvyEffects!=null) revvyEffects.Ambient=revvy && !paused;
            if(revvyPortraitEffects!=null) revvyPortraitEffects.Ambient=revvy && !paused;
            if(revvyNoodles!=null) revvyNoodles.Lively=revvy;
            revvyPerformance?.SetPaused(IsRevvy && paused); revvyPortraitPerformance?.SetPaused(paused);
            if(!live && revvyEffects!=null && !boardCinematic.RevvyCinematic) revvyEffects.Ambient=false;
        }
        void UpdateRevvyHealth(BoardMissionState state)
        {
            bossLabel.text="REVVY"; bossValue.text=Mathf.RoundToInt(state.BossHealth01*100)+"%";
            bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
            revvyPerformance?.SetHealth(state.BossHealth01); revvyPortraitPerformance?.SetHealth(state.BossHealth01);
        }
        void ReactRevvy(BossReaction reaction)
        {
            revvyPerformance?.SetPresentation(reaction,true); revvyPortraitPerformance?.SetPresentation(reaction,true);
            if(reaction==BossReaction.Laugh) { revvyEffects?.Crackle(1.5f); revvyPortraitEffects?.Crackle(1.5f); }
            else if(reaction==BossReaction.Hurt) { revvyEffects?.Burst(.7f); revvyPortraitEffects?.Burst(.6f); }
        }
        /// <summary>Start: he bursts out of the outlet, then the fight begins.</summary>
        void StartRevvy()
        {
            if(boardCinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            boardCinematic.ResetRevvy();
            if(house!=null && house.Boss!=null) house.Boss.SetActive(true);
            revvyPerformance?.SetHealth(1); revvyPortraitPerformance?.SetHealth(1);
            boardCinematic.PlayRevvyEntrance(()=> { Command(session.Begin); BossArrived(); });
            dirty=true;
        }
    }
}
