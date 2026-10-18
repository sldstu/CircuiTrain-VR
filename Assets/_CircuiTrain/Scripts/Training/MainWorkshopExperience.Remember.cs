using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// "Now remember": after the guide's explanation and before Start, the job's steps on one card, in
    /// the order the work goes, each with what it is for. The learner reads at their own pace and
    /// presses Got it. The same steps are on the pause menu's mission page.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        string stepsStageKey="", stepsSeenKey="", saidKey="";
        /// <summary>The "now remember" card is up.</summary>
        public bool StepsCardVisible => ResultsCardVisible && resultsKey.StartsWith("steps|",System.StringComparison.Ordinal);

        /// <summary>Each time a mission's stage begins (a new mission, or Retry), its steps card shows again.</summary>
        void ObserveSteps()
        {
            string key=session.MissionId+"|"+session.Stage;
            if(key==stepsStageKey) return;
            stepsStageKey=key; stepsSeenKey=""; saidKey=""; connectWhyDone=false;
            if(StepsCardVisible) HideResults();
        }
        /// <summary>
        /// Ohmar's (or the guide's) opening line with Next, once per stage, before the steps card.
        /// True while it is up. A mission's Ready screen keeps its way back to the missions.
        /// </summary>
        bool LineFirst(string who,string line)
        {
            string key=session.MissionId+"|"+session.Stage;
            if(saidKey==key || JobSteps.For(session.MissionId)==null || stepsSeenKey==key) return false;
            speaker.text=who; Say(line);
            Button("Next",()=> { saidKey=key; dirty=true; }).interactable=stageElapsed>=1f;
            if(session.Stage==TrainingStage.Ready) Button("Back to missions",()=>MissionsRequested?.Invoke());
            return true;
        }
        /// <summary>True while the steps card is up, after the explanation and before the guide's last line and Start.</summary>
        bool RememberFirst()
        {
            var steps=JobSteps.For(session.MissionId); if(steps==null) return false;
            string key=session.MissionId+"|"+session.Stage;
            if(stepsSeenKey==key) return false;
            speaker.text="GUIDE · NOW REMEMBER"; Say("");
            ShowStepsCard(key,JobSteps.Title(session.MissionId),steps);
            return true;
        }
        void ShowStepsCard(string key,string title,JobSteps.Step[] steps)
        {
            string cardKey="steps|"+key;
            if(cardKey==resultsKey && ResultsCardVisible) return;
            const float top=136, row=74;
            NewCard(1240,top+steps.Length*row+118,GameUi.Guide);
            ResultsHeadline=title;
            ResultsRows=steps.Select(s=>s.Do).ToArray();
            CardText("Kicker",LocationLabel+BoardMissionTitle,16,GameUi.TextDim,48,30,1140,24,FontStyle.Bold);
            CardText("Title",title,36,GameUi.Guide,48,54,1140,46,FontStyle.Bold);
            CardText("Lead","Now remember, in this order:",18,GameUi.Text,48,100,1140,26,FontStyle.Bold);
            for(int i=0;i<steps.Length;i++) {
                var panel=GameUi.Panel(resultsCard,"Step "+(i+1),GameUi.WithAlpha(GameUi.Inset,.9f),GameUi.BorderSoft,false);
                GameUi.TopLeft(panel.rectTransform,48,top+i*row,1144,row-8);
                var number=GameUi.Label(panel.rectTransform,"Number",(i+1).ToString(),28,GameUi.Guide,FontStyle.Bold,TextAnchor.MiddleCenter);
                GameUi.TopLeft(number.rectTransform,8,0,44,row-8);
                var what=GameUi.Label(panel.rectTransform,"Do",steps[i].Do,20,GameUi.Text,FontStyle.Bold,TextAnchor.UpperLeft);
                GameUi.TopLeft(what.rectTransform,62,7,1066,26);
                var why=GameUi.Label(panel.rectTransform,"Why",steps[i].Why,16,GameUi.TextDim,FontStyle.Normal,TextAnchor.UpperLeft);
                why.horizontalOverflow=HorizontalWrapMode.Wrap;
                GameUi.TopLeft(why.rectTransform,62,33,1066,row-44);
            }
            CardButton("Got it",()=> { stepsSeenKey=key; HideResults(); dirty=true; },GameButtonKind.Primary);
            PrimaryName="Got it";
            FinishCard(cardKey);
        }
        /// <summary>The job's steps, one line each, on the pause menu's mission page. Returns the page's next free row.</summary>
        float DrawPauseSteps(float top)
        {
            var steps=JobSteps.For(session.MissionId); if(steps==null) return top;
            DetailText("Steps heading","THE STEPS, IN ORDER",15,GameUi.Guide,top+8,22,FontStyle.Bold);
            for(int i=0;i<steps.Length;i++) DetailText("Step "+(i+1),(i+1)+".  "+steps[i].Do,16,GameUi.Text,top+34+i*27,26);
            return top+40+steps.Length*27;
        }
    }
}
