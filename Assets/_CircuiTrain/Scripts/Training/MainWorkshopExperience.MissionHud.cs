using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    public sealed partial class MainWorkshopExperience
    {
        RectTransform missionSafeArea,missionHeader,missionToast;
        Text missionTitle,missionPhase,toastText,resultScore;
        Image instructionAccent,toastFill,toastLine,toastIcon;
        float toastUntil;
        Rect lastSafeArea;
        Vector2 lastScreen;
        TrainingStage announcedStage=(TrainingStage)(-1);
        string announcedMission="",announcedResult="";
        int announcedContext=-1;
        public string MissionTitle => missionTitle?.text ?? "";
        /// <summary>The dialogue's current line, for checks.</summary>
        public string DialogueLine => line?.text ?? "";
        public string DialogueSpeaker => speaker?.text ?? "";
        /// <summary>The notice on screen now ("" when none).</summary>
        public string ToastShown => missionToast!=null && missionToast.gameObject.activeSelf && toastText!=null ? toastText.text:"";
        /// <summary>The player's HP as the HUD shows it ("?" while a boss fight hides it).</summary>
        public string PlayerHpShown => playerValue?.text ?? "";
        public string MissionPhase => missionPhase?.text ?? "";
        public string MissionToast => missionToast!=null && missionToast.gameObject.activeInHierarchy ? toastText.text:"";
        public string InstructionRole => speaker?.text ?? "";
        public string ResultScore => resultScore!=null && resultScore.gameObject.activeInHierarchy ? resultScore.text:"";

        void BuildMissionPresentation()
        {
            missionHeader=Rect("Mission status",missionSafeArea);
            missionHeader.anchorMin=missionHeader.anchorMax=new Vector2(.5f,1);
            missionHeader.pivot=new Vector2(.5f,1); missionHeader.anchoredPosition=new Vector2(0,-22); missionHeader.sizeDelta=new Vector2(760,74);
            Plate(missionHeader,GameUi.WithAlpha(GameUi.PanelColor,.94f));
            missionHeader.GetComponent<Image>().raycastTarget=false;
            missionTitle=Text("Mission title",missionHeader,24,GameUi.Accent); missionTitle.fontStyle=FontStyle.Bold;
            Position(missionTitle.rectTransform,20,-6,34); missionTitle.alignment=TextAnchor.MiddleCenter;
            missionPhase=Text("Mission phase",missionHeader,17,GameUi.TextDim); missionPhase.fontStyle=FontStyle.Bold;
            Position(missionPhase.rectTransform,20,-40,26); missionPhase.alignment=TextAnchor.MiddleCenter;
            missionToast=Rect("Mission notice",missionSafeArea);
            missionToast.anchorMin=missionToast.anchorMax=new Vector2(.5f,1); missionToast.pivot=new Vector2(.5f,1);
            missionToast.anchoredPosition=new Vector2(0,-108); missionToast.sizeDelta=new Vector2(660,50);
            toastFill=GameUi.Pill(missionToast,"Plate",GameUi.WithAlpha(GameUi.AccentDim,.96f),GameUi.Accent); GameUi.Stretch(toastFill.rectTransform);
            toastLine=toastFill.transform.Find("Border")?.GetComponent<Image>();
            toastIcon=GameUi.Icon(missionToast,"Icon",GameUi.Skin.iconBolt,GameUi.Accent,26);
            GameUi.Place(toastIcon.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(18,0),new Vector2(26,26));
            toastText=Text("Notice",missionToast,21,GameUi.AccentHover); toastText.fontStyle=FontStyle.Bold;
            toastText.alignment=TextAnchor.MiddleCenter; Position(toastText.rectTransform,44,0,50);
            missionToast.gameObject.SetActive(false);
            var accent=Rect("Instruction type accent",dialogue);
            accent.anchorMin=Vector2.zero; accent.anchorMax=new Vector2(0,1); accent.offsetMin=Vector2.zero; accent.offsetMax=new Vector2(5,0);
            instructionAccent=accent.gameObject.AddComponent<Image>(); instructionAccent.raycastTarget=false;
            resultScore=Text("Saved score",dialogue,54,new Color(1,.86f,.48f));
            Position(resultScore.rectTransform,18,-30,80); resultScore.alignment=TextAnchor.MiddleCenter;
            resultScore.gameObject.SetActive(false);
            UpdateMissionLayout();
        }
        void UpdateMissionLayout()
        {
            if(missionSafeArea==null || Screen.width<1 || Screen.height<1) return;
            var size=new Vector2(Screen.width,Screen.height); var safe=Screen.safeArea;
            if(size==lastScreen && safe==lastSafeArea) return;
            lastScreen=size; lastSafeArea=safe;
            missionSafeArea.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height);
            missionSafeArea.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
            missionSafeArea.offsetMin=missionSafeArea.offsetMax=Vector2.zero;
            dirty=true;
        }
        void Notice(string message)
        {
            if(missionToast==null) return;
            // A lost-HP notice is red; everything else is the amber of the menus.
            bool hurt=message.StartsWith("−") || message.StartsWith("-");
            var tone=hurt ? GameUi.Danger:GameUi.Accent;
            toastFill.color=hurt ? GameUi.WithAlpha(GameUi.Hex(0x3A1219),.96f):GameUi.WithAlpha(GameUi.AccentDim,.96f);
            if(toastLine!=null) toastLine.color=tone;
            toastIcon.sprite=hurt ? GameUi.Skin.iconWarning:GameUi.Skin.iconBolt; toastIcon.color=hurt ? Color.white:GameUi.Accent;
            toastText.color=hurt ? GameUi.Hex(0xFF8A92):GameUi.AccentHover;
            toastText.text=message; toastUntil=Time.unscaledTime+3;
            missionToast.gameObject.SetActive(true);
        }
        void ObserveMissionTransition()
        {
            bool missionChanged=announcedMission!=session.MissionId;
            if(AnnounceBoardTransition(missionChanged)) return;
            if(session.IsFirstLampMission && session.Stage==TrainingStage.Ready && missionChanged) { Notice("LOCATION 1 · WORKSHOP LAMP"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart); }
            else if(session.IsLocationOne && session.Stage==TrainingStage.Orientation && (announcedStage!=session.Stage || missionChanged)) {
                Notice("LOCATION 1 · INTRODUCTION"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(session.IsLocationOne && session.Stage==TrainingStage.IntroductionComplete && announcedStage!=session.Stage) {
                Notice("INTRODUCTION COMPLETE · MADAME SHORT UNLOCKED"); WorkshopSoundPlayer.Play(WorkshopCue.MissionEnd);
            }
            if(session.Stage==TrainingStage.Assessment && (announcedStage!=TrainingStage.Assessment || missionChanged)) {
                Notice("MISSION STARTED"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(!session.IsLocationOne && session.Stage==TrainingStage.Teaching && announcedStage==TrainingStage.Orientation) {
                Notice("TUTORIAL STARTED · TRY EACH TOOL"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(session.IsLocationOne && session.Stage==TrainingStage.Ready && announcedStage==TrainingStage.Refresher && !missionChanged) {
                Notice("PRACTICE COMPLETE · READY FOR MADAME SHORT"); WorkshopSoundPlayer.Play(WorkshopCue.MissionEnd);
            } else if(session.Stage==TrainingStage.Ready && announcedStage==TrainingStage.Practice && !missionChanged) {
                Notice("TUTORIAL COMPLETE · READY FOR MISSION 1"); WorkshopSoundPlayer.Play(WorkshopCue.Done);
            } else if(session.Stage==TrainingStage.Refresher && announcedStage!=TrainingStage.Refresher) {
                Notice("RETRY PRACTICE · UNSCORED"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            }
            var result=session.Result;
            if(session.Stage==TrainingStage.Result && result!=null && result.id!=announcedResult) {
                announcedResult=result.id;
                Notice(result.outcome==AttemptOutcome.Passed ? "MISSION COMPLETE":"MISSION ENDED");
                WorkshopSoundPlayer.Play(result.outcome==AttemptOutcome.Passed ? WorkshopCue.MissionEnd:WorkshopCue.Done);
            }
            announcedStage=session.Stage; announcedMission=session.MissionId;
        }
        void UpdateMissionPresentation()
        {
            if(missionHeader==null) return;
            if(session.IsBoardCampaign && BoardAssessment.IsBoardCampaign(session.MissionId)) {
                missionTitle.text=LocationLabel+BoardMissionTitle; missionPhase.text=BoardMissionPhase;
                missionHeader.gameObject.SetActive(!(session.IsScoredBoard && session.Stage==TrainingStage.Assessment) || session.Paused);
                return;
            }
            missionHeader.gameObject.SetActive(true);
            if(session.IsLocationOne) {
                bool intro=session.MissionId==LocationOneAssessment.IntroMissionId;
                missionTitle.text=session.IsFirstLampMission ? "LOCATION 1 · WORKSHOP LAMP":intro ? "LOCATION 1 · TOOLS AND CIRCUIT BASICS":"LOCATION 1 · MADAME SHORT";
                missionPhase.text=session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage==TrainingStage.Orientation ? "MANONG OHMAR · THE JOB":
                    session.Stage==TrainingStage.SymbolTeaching ? "WATCH · SYMBOL "+(session.LocationSymbolIndex+1)+" OF 4":
                    session.Stage==TrainingStage.SymbolPractice ? "YOUR TURN · SYMBOL "+(session.LocationSymbolIndex+1)+" OF 4":
                    session.Stage==TrainingStage.BridgeDemonstration ? "WATCH · REMOVE THE BRIDGE":
                    session.Stage==TrainingStage.BridgePractice ? "YOUR TURN · REMOVE THE BRIDGE":
                    session.Stage==TrainingStage.GuidedLamp ? "GUIDED BUILD":
                    session.Stage==TrainingStage.ShortCircuitTeaching ? "WATCH · HOW A SHORT CIRCUIT HAPPENS":
                    session.Stage==TrainingStage.ShortCircuitPractice ? "YOUR TURN · ISOLATE, REPAIR, CHECK":
                    session.Stage==TrainingStage.IntroductionComplete ? "INTRODUCTION COMPLETE":
                    session.Stage==TrainingStage.Ready ? session.IsFirstLampMission ? "MANONG OHMAR · THE JOB":CinematicActive ? "MADAME SHORT · INTRODUCTION":"READY TO START":session.Stage==TrainingStage.Assessment ? "MISSION ACTIVE":
                    session.Stage==TrainingStage.Refresher ? "RETRY PRACTICE · UNSCORED":session.Stage==TrainingStage.Result ? "SAVED RESULT":
                    (session.Stage==TrainingStage.Teaching ? "MEET THE TOOL":session.Stage==TrainingStage.Demonstration ? "WATCH THE CONTROLS":"YOUR TURN")+" · TOOL "+(Mathf.Clamp(session.Lesson,0,3)+1)+" OF 4";
                return;
            }
            bool first=session.MissionId==HubToolsAssessment.MissionId;
            missionTitle.text=first ? "MISSION 1 · CHOOSE YOUR TOOLS":"MISSION 2 · LIGHT THE BULB";
            string phase=session.Stage==TrainingStage.Assessment ? "MISSION ACTIVE":session.Stage==TrainingStage.Result ? "SAVED RESULT":
                session.Stage==TrainingStage.Ready ? session.IsFirstLampMission ? "MANONG OHMAR · THE JOB":"READY TO START":session.Stage==TrainingStage.Refresher ? "RETRY PRACTICE · UNSCORED":
                session.Stage==TrainingStage.Orientation ? "GETTING STARTED":
                (session.Stage==TrainingStage.Teaching ? "MEET THE TOOL":session.Stage==TrainingStage.Demonstration ? "WATCH THE CONTROLS":"YOUR TURN")+
                " · TOOL "+(Mathf.Clamp(session.Lesson,0,3)+1)+" OF 4";
            if(session.ReviewingTools) phase="UNSCORED REVIEW · "+phase;
            if(session.Paused && session.Stage==TrainingStage.Assessment) phase="PAUSED";
            if(session.SavePending) phase="SAVING RESULT";
            missionPhase.text=phase;
            int context=workbench.OwnsInput ? workbench.SelectedTarget:-1;
            if(context==11 && context!=announcedContext) Notice("SAFETY CHECK · UNKNOWN TEST BOX");
            announcedContext=context;
        }
        void StyleMissionText()
        {
            bool result=session.Stage==TrainingStage.Result;
            bool talk=session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Ready;
            var tint=talk ? new Color(1,.75f,.3f):new Color(.4f,.91f,.83f);
            if(session.Stage==TrainingStage.Demonstration) tint=new Color(.49f,.8f,1);
            speaker.color=tint; instructionAccent.color=tint;
            speaker.text=talk ? "MANONG OHMAR · GUIDANCE":session.Stage==TrainingStage.Refresher ? "RETRY PRACTICE":
                session.Stage==TrainingStage.Demonstration ? "WATCH THE TOOL":session.Stage==TrainingStage.Practice ? "YOUR TURN":Lamp ? "LAMP TASK":"MISSION TASK";
            dialogue.anchorMin=new Vector2(result ? .21f:.12f,0);
            dialogue.anchorMax=new Vector2(result ? .79f:.88f,0);
            dialogue.pivot=new Vector2(.5f,0); dialogue.anchoredPosition=new Vector2(0,24);
            resultScore.gameObject.SetActive(result && resultDisclosure!="evidence");
            line.alignment=result ? TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            speaker.alignment=result ? TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        }
        void DrawMissionResult()
        {
            var result=session.Result;
            if(result==null) { Say("Saving your result."); return; }
            bool passed=result.IsValid && result.outcome==AttemptOutcome.Passed;
            speaker.text=passed ? "MISSION COMPLETE":"MISSION ENDED";
            speaker.color=passed ? new Color(.42f,1,.72f):new Color(1,.78f,.37f);
            instructionAccent.color=speaker.color;
            resultScore.text=result.IsValid ? result.score.ToString("0.#")+" / 100":"NOT SCORED";
            var card=result.feedback.FirstOrDefault();
            if(resultDisclosure=="evidence") {
                Say((result.IsValid ? result.score.ToString("0.#")+" / 100 · ":"")+(card?.evidence ?? "Saved result."));
                Button("Back to result",()=>resultDisclosure="");
                Button("History",()=>HistoryRequested?.Invoke());
                if(session.IsLocationOne) Button("Practice",StartRefresher);
                return;
            }
            Say(result.IsValid ? passed ? (session.IsShortCircuitMission ? "Competent. Madame Short defeated. Location 1 complete.":session.IsFirstLampMission ? "Competent. Workshop lamp complete.":session.IsLocationOne ? "Competent. Saved workshop result.":Lamp ? "Competent. The bulb is on.":"Competent. Tool selection complete."):
                "Not Yet Competent. Practise the missed step, then retry.":"Attempt interrupted. Saved without a score.");
            if(result.failedGates.Length>0) Say("Not Yet Competent."+((result.failedGates[0].id=="TRAINER-INCOMPLETE" || result.failedGates[0].id=="SHORT-TRAINER-INCOMPLETE") ? " ":" Safety review required.\n")+result.failedGates[0].reason);
            bool nextAvailable=session.IsFirstLampMission && session.FirstLampComplete;
            var next=Button("Next mission",()=>session.SelectMission(session.IsFirstLampMission ? LocationOneAssessment.IntroMissionId:ToolSafetyAssessment.MissionId)); next.interactable=nextAvailable;
            Button(passed ? "Replay":"Retry",()=> { if(session.IsShortCircuitMission) StartShortBoss(); else if(session.NeedsRefresher) StartRefresher(); else session.Begin(); });
            Button("Back to missions",()=>MissionsRequested?.Invoke());
            if(card!=null) Button("Details",()=> { provider.LogReview(result.id,card.id,"evidence"); resultDisclosure="evidence"; });
            if(passed && session.IsShortCircuitMission && !nextAvailable) Say(line.text+"\nResidential location · coming soon.");
        }
    }
}
