using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The Floater in the school's computer lab: its body, voice and ghostly sparks by the work wall,
    /// its live portrait under its health bar, and its reactions to the learner's work. Presentation
    /// only; the fight itself is the board station's, and only proved bonds weaken it.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        static readonly Color FloaterTint=new Color(.55f,1f,.75f);
        FloaterPerformance floaterPerformance, floaterPortraitPerformance;
        MadameShortEffects floaterEffects, floaterPortraitEffects;
        GameObject floaterPortraitModel;
        Vector3 floaterPortraitAt;
        Quaternion floaterPortraitLook;
        bool IsFloater => session.IsSchoolMission && session.MissionId==BoardAssessment.FloaterMissionId;
        public FloaterPerformance FloaterPerformance => floaterPerformance;
        public bool FloaterInRoom => labRoom!=null && labRoom.Boss!=null && labRoom.Boss.activeInHierarchy;
        public bool FloaterPortraitVisible => BossPortraitVisible && floaterPortraitModel!=null && floaterPortraitModel.activeInHierarchy;

        void BuildFloaterPresentation()
        {
            if(labRoom==null || labRoom.Boss==null || boardCinematic==null) return;
            var floater=labRoom.Boss;
            bool wasActive=floater.activeSelf;
            // Effects size themselves from its drawn body, so it is shown while they are made.
            floater.SetActive(true);
            if(portraitCamera!=null) {
                // Its portrait is a plain copy, made before its own performance is attached.
                floaterPortraitModel=Instantiate(floater,transform); floaterPortraitModel.name="The Floater portrait actor";
                floaterPortraitModel.transform.SetPositionAndRotation(new Vector3(9100,-9000,9010),Quaternion.Euler(0,180,0));
                floaterPortraitModel.transform.localScale=Vector3.one;
                foreach(var item in floaterPortraitModel.GetComponentsInChildren<Transform>(true)) item.gameObject.layer=31;
                var centre=floaterPortraitModel.transform.position+Vector3.up*.8f;
                floaterPortraitAt=centre+new Vector3(0,.05f,-2.6f); floaterPortraitLook=Quaternion.LookRotation(centre-floaterPortraitAt);
                floaterPortraitPerformance=floaterPortraitModel.AddComponent<FloaterPerformance>();
                floaterPortraitPerformance.Audible=false; floaterPortraitPerformance.InPlace=true; floaterPortraitPerformance.Initialize(floaterPortraitModel);
                floaterPortraitEffects=MadameShortEffects.Create(transform,floaterPortraitModel,31,FloaterTint);
                floaterPortraitEffects.Crackled+=()=>portraitFlash=1;
                floaterPortraitModel.SetActive(false);
            }
            floaterPerformance=floater.AddComponent<FloaterPerformance>(); floaterPerformance.Initialize(floater);
            floaterEffects=MadameShortEffects.Create(transform,floater,floater.layer,FloaterTint);
            boardCinematic.SetFloater(labRoom,floater.transform,floaterPerformance,floaterEffects);
            floater.SetActive(wasActive);
        }

        /// <summary>It is in the lab for its whole mission, from its entrance until it fades away.</summary>
        void ShowFloater()
        {
            if(labRoom==null || labRoom.Boss==null) return;
            bool cinematic=boardCinematic.Active && boardCinematic.FloaterCinematic;
            bool show=IsFloater && (session.Stage==TrainingStage.Assessment || cinematic || session.Stage==TrainingStage.Result && !boardCinematic.FloaterGone);
            if(labRoom.Boss.activeSelf!=show) labRoom.Boss.SetActive(show);
        }
        void SyncFloater()
        {
            ShowFloater();
            if(IsFloater && session.Stage==TrainingStage.Ready && !boardCinematic.Active) {
                boardCinematic.ResetFloater();
                floaterPerformance?.SetHealth(1); floaterPortraitPerformance?.SetHealth(1);
                floaterPerformance?.SetPresentation(BossReaction.Idle); floaterPortraitPerformance?.SetPresentation(BossReaction.Idle);
            }
        }
        /// <summary>The workshop is closing: The Floater lives in the lab, so its body, voice and sparks are put away here.</summary>
        void PutFloaterAway()
        {
            floaterPerformance?.SetPaused(true);
            if(floaterEffects!=null) floaterEffects.Ambient=false;
            if(floaterPortraitEffects!=null) floaterPortraitEffects.Ambient=false;
            if(labRoom!=null && labRoom.Boss!=null && labRoom.Boss.activeSelf) labRoom.Boss.SetActive(false);
        }
        /// <summary>Its HUD: the health bar, the live portrait in the bar's frame, its ambient crackle.</summary>
        void ApplyFloaterHud(bool fight,bool paused)
        {
            ShowFloater();
            bool floater=fight && IsFloater;
            if(floaterPortraitModel!=null && floaterPortraitModel.activeSelf!=floater) floaterPortraitModel.SetActive(floater);
            if(portraitCamera!=null && floater) portraitCamera.transform.SetPositionAndRotation(floaterPortraitAt,floaterPortraitLook);
            if(floaterEffects!=null) floaterEffects.Ambient=floater && !paused;
            if(floaterPortraitEffects!=null) floaterPortraitEffects.Ambient=floater && !paused;
            floaterPerformance?.SetPaused(IsFloater && paused); floaterPortraitPerformance?.SetPaused(paused);
            if(!(IsFloater && FloaterInRoom && !paused) && floaterEffects!=null && !boardCinematic.FloaterCinematic) floaterEffects.Ambient=false;
        }
        void UpdateFloaterHealth(BoardMissionState state)
        {
            bossLabel.text="THE FLOATER"; bossValue.text=Mathf.RoundToInt(state.BossHealth01*100)+"%";
            bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
            floaterPerformance?.SetHealth(state.BossHealth01); floaterPortraitPerformance?.SetHealth(state.BossHealth01);
        }
        void ReactFloater(BossReaction reaction)
        {
            floaterPerformance?.SetPresentation(reaction,true); floaterPortraitPerformance?.SetPresentation(reaction,true);
            if(reaction==BossReaction.Laugh) { floaterEffects?.Crackle(1.5f); floaterPortraitEffects?.Crackle(1.5f); }
            else if(reaction==BossReaction.Hurt) { floaterEffects?.Burst(.7f); floaterPortraitEffects?.Burst(.6f); }
        }
        /// <summary>Start: it seeps out of the floating metal, then the fight begins.</summary>
        void StartFloater()
        {
            if(boardCinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            boardCinematic.ResetFloater();
            if(labRoom!=null && labRoom.Boss!=null) labRoom.Boss.SetActive(true);
            floaterPerformance?.SetHealth(1); floaterPortraitPerformance?.SetHealth(1);
            boardCinematic.PlayFloaterEntrance(()=> { Command(session.Begin); BossArrived(); });
            dirty=true;
        }
    }
}
