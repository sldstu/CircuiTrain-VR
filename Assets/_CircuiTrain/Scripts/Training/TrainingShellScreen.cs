using CircuiTrain.UI;
using CircuiTrain.UI.Screens;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Hosts the existing interface-driven workflow inside the normal coded shell.</summary>
    public sealed class TrainingShellScreen : UiScreen
    {
        [SerializeField] TrainingWorkflowScreen workflow;
        [SerializeField] MainWorkshopExperience workshop;
        string locationId;
        public override ScreenId Id => ScreenId.Training;
        protected override void OnInitialize()
        {
            workflow.HubRequested += ReturnToHub;
            workflow.AccessRequested += ReturnToAccess;
            if(workshop!=null) workflow.WorkshopRequested+=ShowWorkshop;
            workflow.gameObject.SetActive(false);
            if(workshop!=null) { workshop.HubRequested+=ReturnToHub; workshop.HistoryRequested+=ShowHistory; workshop.MissionsRequested+=ShowMissions; workshop.gameObject.SetActive(false); }
        }
        protected override void OnShow(ScreenContext context)
        {
            bool hasLearner = Services.Training?.Training?.Learner != null;
            bool mission=hasLearner && !string.IsNullOrEmpty(context.MissionId);
            if(!string.IsNullOrEmpty(context.LocationId)) locationId=context.LocationId;
            if(mission && workshop!=null) { workflow.gameObject.SetActive(false); workshop.Open(); return; }
            var rect=workflow.GetComponent<RectTransform>();
            rect.anchorMax=new Vector2(mission ? .45f : 1f,1f);
            workflow.OpenFromShell(mission);
            workflow.gameObject.SetActive(true);
        }
        protected override void OnHide()
        {
            var session=Services.Training?.Training;
            if(session?.Stage==TrainingStage.Assessment && !session.Paused && !session.SavePending)
                session.SetPaused(true);
            workflow.gameObject.SetActive(false);
            if(workshop!=null) workshop.gameObject.SetActive(false);
        }
        void ReturnToHub() => Flow.GoTo(ScreenId.Dashboard);
        // Back to this location's mission list; the map shows a new location's reveal first.
        void ShowMissions() => Flow.GoTo(ScreenId.MissionSelect,string.IsNullOrEmpty(locationId) ? ScreenContext.None:ScreenContext.ForLocation(locationId));
        void ReturnToAccess() => Flow.GoTo(ScreenId.Login);
        void ShowWorkshop() { workflow.gameObject.SetActive(false); workshop.Open(); }
        void ShowHistory() { workshop.gameObject.SetActive(false); workflow.GetComponent<RectTransform>().anchorMax=Vector2.one; workflow.OpenHistoryFromShell(); workflow.gameObject.SetActive(true); }
        void OnDestroy()
        {
            if(workflow!=null) workflow.HubRequested -= ReturnToHub;
            if(workflow!=null) workflow.AccessRequested -= ReturnToAccess;
            if(workflow!=null) workflow.WorkshopRequested -= ShowWorkshop;
            if(workshop!=null) { workshop.HubRequested-=ReturnToHub; workshop.HistoryRequested-=ShowHistory; workshop.MissionsRequested-=ShowMissions; }
        }
    }
}
