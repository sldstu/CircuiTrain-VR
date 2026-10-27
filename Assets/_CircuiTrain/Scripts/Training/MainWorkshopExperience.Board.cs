using System.Linq;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 1 on the wiring board: Tool basics, First connection, Madame Short and her
    /// revenge. Bosses show only the two health bars; Ohmar speaks only in the guided missions.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        MainBoardStation boardStation;
        MainBoardCinematic boardCinematic;
        Image damageFlash;
        string boardAssessmentId="", boardCinematicShown="";
        float boardResultAt=-1, damageAlpha;
        int lastBoardMistakes=-1, lastBoardMilestones=-1;
        bool boardStartReady;
        CanvasGroup dialogueFade;
        Vector3 lastBoardEffect;
        public MainBoardStation BoardStation => boardStation;
        public MainBoardCinematic BoardCinematic => boardCinematic;
        public bool BoardResultReady => session.Stage==TrainingStage.Result && !boardCinematic.Active && boardResultAt<0;
        static readonly string[] BoardSymbolLines={
            "Supply: a circle with a wave. That's 230 V AC from the panel. L is live, N is neutral.",
            "Switch: a break in the line. Flipping it opens or closes the path to the lamp.",
            "Lamp: a circle with a cross. It lights when current flows through it.",
            "Wire: lines join the parts. Red is line, yellow is the switch leg, white is the return."
        };
        static readonly string[] BoardPartNames={"supply","switch","lamp","wire"};
        static readonly string[] BasicsIntroLines={
            "Wire stripper. It cuts the insulation and pulls it off, so bare copper can touch the screw. About 2 cm is right.",
            "Lineman's pliers. They bend the bare copper into a hook around the screw, always clockwise.",
            "Insulated screwdriver. It tightens the screw down on the hook so the wire cannot come loose.",
            "Multimeter. On Ω it tells you the circuit is complete before any power goes on."
        };
        static readonly string[] BasicsWatchLines={
            "Watch. I grip my wire end and pull about 2 cm of insulation off.",
            "Watch. I circle the screw with the pliers so the copper hooks clockwise.",
            "Watch. Three full turns clockwise and the screw holds the hook tight.",
            "Watch. Dial to Ω, black probe on N, red probe on L. About 176 Ω is the lamp: the circuit is complete."
        };
        int BasicsNumber => Mathf.Clamp(session.BasicsLesson.Lesson,0,3)+1;
        /// <summary>
        /// Before Ohmar shows the multimeter: why we measure, what each dial setting is for and why the
        /// probes are black and red. The learner reads each at their own pace; the bench meter turns
        /// to the setting being explained.
        /// </summary>
        static readonly string[] MeterWhyLines={
            "Multimeter. Electricity can't be seen until it hurts you, so we never guess: we measure. The meter tells you if power is there, and if a circuit is complete.",
            "The dial picks what it measures. V~ reads AC voltage: is there power in the wires, and how much? Here that's 230 V. Use it to prove a circuit dead before you touch it.",
            "Ω (ohms) reads resistance: is there a path through the wiring? Only with the power off, or the meter can be damaged. About 176 Ω is the lamp, 0 is a short, OL means open: no path. OFF saves the battery.",
            "Black probe goes in COM, the common reference: on neutral (or ground), never on line. Red goes in VΩ, the side being measured: on line. Same colours every time, so every reading means the same thing."
        };
        static readonly MeterMode[] MeterWhyDial={MeterMode.Off,MeterMode.AcVolts,MeterMode.Ohms,MeterMode.Off};
        static readonly string[] MeterWhyNotes={"The workshop multimeter","V~ · AC voltage: is power there?","Ω · resistance: is there a path? Power off","Black → COM · Red → VΩ"};
        int meterWhy;
        float meterWhyAt;
        bool meterWhyLocked;
        /// <summary>
        /// First connection opens on a finished, powered lamp circuit with its current shown: where the
        /// power comes from, what the red line, the switch and its yellow leg, and the white neutral do.
        /// </summary>
        static readonly string[] CircuitWhyLines={
            "This is a 230 V trainer board, like the ones at TESDA. First, a finished lamp circuit, working. The power comes from the panel's breaker: the current goes out on L and must come back on N.",
            "RED is the LINE. It brings the power from the supply's L terminal to the switch. While the breaker is on it is always live: never touch it.",
            "The SWITCH opens and closes the line. Off: the current stops at the switch and the lamp goes dark, but the red wire before it stays live. On: it flows again, and YELLOW, the switch leg, carries it on to the lamp.",
            "WHITE is the NEUTRAL: the way back to the supply's N terminal. The lamp lights only because the current can get back. Now learn the parts' symbols, then we wire it together."
        };
        int circuitWhy;
        float circuitWhyAt;
        bool circuitWhyLocked, circuitShown, circuitSwitchOn;
        /// <summary>The circuit's explanation has been read; the steps card and Start follow.</summary>
        bool connectWhyDone;
        // Confirmations and warnings appear beside the work itself; this line keeps the controls.
        string BoardHint => boardStation.ControlsHint;

        void BuildBoardPresentation(Bounds bench)
        {
            boardStation=gameObject.AddComponent<MainBoardStation>();
            boardStation.Initialize(session,roomCamera,focusRig,tools,bench,transform,practice);
            boardStation.Changed+=()=>dirty=true;
            boardStation.EffectPlayed+=(effect,at)=>lastBoardEffect=at;
            boardCinematic=gameObject.AddComponent<MainBoardCinematic>();
            boardCinematic.Initialize(boardStation,roomCamera,focusRig,operationCamera,practice,madameShort!=null ? madameShort.transform:null,bossPerformance);
            if(madameShort!=null) { bossEffects=MadameShortEffects.Create(transform,madameShort,madameShort.layer); boardCinematic.SetBossEffects(bossEffects); }
            if(portraitModel!=null) { portraitEffects=MadameShortEffects.Create(transform,portraitModel,31); portraitEffects.Crackled+=()=>portraitFlash=1; }
            var flash=Rect("Damage flash",missionSafeArea); flash.SetAsFirstSibling();
            flash.anchorMin=Vector2.zero; flash.anchorMax=Vector2.one; flash.offsetMin=flash.offsetMax=Vector2.zero;
            damageFlash=flash.gameObject.AddComponent<Image>(); damageFlash.color=new Color(.85f,.05f,.03f,0); damageFlash.raycastTarget=false;
        }

        void SyncBoardPresentation()
        {
            boardStation.Sync();
            SyncHousePresentation();
            SyncSchoolPresentation();
            SyncFactoryPresentation();
            SyncPowerPresentation();
            if(!session.IsBoardCampaign) return;
            bool boss=session.IsBoardBoss;
            // Once she has fallen and vanished, she stays gone on the result screen.
            if(madameShort!=null) madameShort.SetActive(boss && !(session.Stage==TrainingStage.Result && boardCinematic.BossGone));
            if(session.Stage==TrainingStage.Assessment && session.Snapshot!=null) boardAssessmentId=session.Snapshot.id;
            if(session.Stage==TrainingStage.Ready) { lastBoardMistakes=lastBoardMilestones=-1; }
            if(boss && session.Stage==TrainingStage.Ready && !boardCinematic.Active) {
                boardCinematic.ResetBossPose();
                bossPerformance?.SetHealth(1); portraitPerformance?.SetHealth(1);
                bossPerformance?.SetPresentation(BossReaction.Idle); portraitPerformance?.SetPresentation(BossReaction.Idle);
            }
            var result=session.Result;
            if((boss || IsRevvy || IsFloater || IsOverload || IsArchibald) && session.Stage==TrainingStage.Result && result!=null && result.id==boardAssessmentId && result.id!=boardCinematicShown && result.IsValid
                && (result.outcome==AttemptOutcome.Passed || result.failedGates.Any(g=>g.id=="BOARD-HP")))
                boardResultAt=Time.unscaledTime+(result.outcome==AttemptOutcome.Passed ? 1.1f:.9f);
            if(session.IsConnectMission && session.Stage==TrainingStage.BoardDemonstration && !boardCinematic.Active)
                boardCinematic.PlayShortDemo(()=>Command(session.BoardDemonstrationCompleted));
            ApplyBoardHud();
        }
        /// <summary>After her defeat she is gone: the character is put away, not just drawn invisible.</summary>
        void HideDefeatedBoss()
        {
            if(madameShort!=null && madameShort.activeSelf && session.IsBoardBoss && session.Stage==TrainingStage.Result && boardCinematic.BossGone && !boardCinematic.Active)
                madameShort.SetActive(false);
        }
        void ApplyBoardHud()
        {
            if(!session.IsBoardCampaign) return;
            HideDefeatedBoss();
            bool cinematicPlaying=boardCinematic.Active;
            bool fight=session.IsScoredBoard && session.Stage==TrainingStage.Assessment && !cinematicPlaying;
            // Madame Short's bar and portrait only in her fights; the solo outlet job has the player's HP alone.
            bool madame=fight && session.IsBoardBoss, revvy=fight && IsRevvy, floater=fight && IsFloater, overload=fight && IsOverload, arc=fight && IsArchibald;
            bool paused=session.Paused && session.Stage!=TrainingStage.Result;
            bool anyBoss=madame || revvy || floater || overload || arc;
            playerStatus.gameObject.SetActive(fight); bossStatus.gameObject.SetActive(anyBoss); portraitPanel.gameObject.SetActive(anyBoss);
            if(portraitCamera!=null) portraitCamera.enabled=anyBoss && !paused;
            if(portraitModel!=null) portraitModel.SetActive(madame);
            if(bossEffects!=null) bossEffects.Ambient=madame && !paused;
            if(portraitEffects!=null) portraitEffects.Ambient=madame && !paused;
            ApplyRevvyHud(fight,paused);
            ApplyFloaterHud(fight,paused);
            ApplyOverloadHud(fight,paused);
            ApplyArchibaldHud(fight,paused);
            if(anyBoss) AnimatePortraitBackdrop();
            caption.gameObject.SetActive(!session.IsScoredBoard);
            if(HouseMission || SchoolMission || FactoryMission || PowerMission) diagramPanel.gameObject.SetActive(false);
            bool symbols=session.IsConnectMission && (session.Stage==TrainingStage.BoardSymbolTeaching || session.Stage==TrainingStage.BoardSymbolPractice || session.Stage==TrainingStage.BoardGuided);
            if(BoardAssessment.IsLocationOne(session.MissionId) && !session.IsBasicsMission) diagramPanel.gameObject.SetActive(symbols && !cinematicPlaying);
            diagram.AcSupply=session.IsBoardMission;
            // A boss fight shows no instruction panel; the end screens have their own card.
            dialogue.gameObject.SetActive(!(fight && !session.SavePending) && !ResultsCardVisible);
            missionSafeArea.gameObject.SetActive(!cinematicPlaying);
        }

        void UpdateBoardPresentation()
        {
            if(!session.IsBoardCampaign) return;
            ApplyBoardHud();
            // Start buttons unlock after a beat, so a double click cannot skip Ohmar's welcome.
            bool startReady=stageElapsed>=1f;
            if(startReady!=boardStartReady) { boardStartReady=startReady; dirty=true; }
            damageAlpha=Mathf.MoveTowards(damageAlpha,0,Time.unscaledDeltaTime*1.6f);
            // While a strip or a circle is under way the dialogue fades, so the hand's path stays visible.
            if(dialogueFade==null) { dialogueFade=dialogue.gameObject.GetComponent<CanvasGroup>(); if(dialogueFade==null) dialogueFade=dialogue.gameObject.AddComponent<CanvasGroup>(); }
            dialogueFade.alpha=Mathf.MoveTowards(dialogueFade.alpha,boardStation.Gesturing ? .15f:1f,Time.unscaledDeltaTime*6f);
            damageFlash.color=new Color(.85f,.05f,.03f,damageAlpha*.38f);
            UpdateHousePresentation();
            UpdateSchoolPresentation();
            UpdateFactoryPresentation();
            UpdatePowerPresentation();
            if(boardCinematic.Active) {
                // The first time through, cinematics play in full; replays can hold to skip.
                boardCinematic.SkipAllowed=ReplayingMission;
                return;
            }
            if(boardResultAt>=0 && Time.unscaledTime>=boardResultAt) {
                boardResultAt=-1; var result=session.Result;
                if(result!=null && session.Stage==TrainingStage.Result) {
                    boardCinematicShown=result.id;
                    if(IsRevvy) {
                        // Afterwards the camera steps back to the wall he spoiled, now put right.
                        if(result.outcome==AttemptOutcome.Passed) boardCinematic.PlayRevvyVictory(()=> { boardStation.ResetPresentation(); dirty=true; });
                        else boardCinematic.PlayRevvyGameOver(lastBoardEffect==Vector3.zero ? boardStation.Fixture.TerminalPosition(BoardPoint.AL):lastBoardEffect,()=>dirty=true);
                    }
                    else if(IsFloater) {
                        if(result.outcome==AttemptOutcome.Passed) boardCinematic.PlayFloaterVictory(()=> { boardStation.ResetPresentation(); dirty=true; });
                        else boardCinematic.PlayFloaterGameOver(lastBoardEffect==Vector3.zero ? boardStation.Fixture.TerminalPosition(BoardPoint.Box2):lastBoardEffect,()=>dirty=true);
                    }
                    else if(IsOverload) {
                        if(result.outcome==AttemptOutcome.Passed) boardCinematic.PlayOverloadVictory(()=> { boardStation.ResetPresentation(); dirty=true; });
                        else boardCinematic.PlayOverloadGameOver(lastBoardEffect==Vector3.zero ? boardStation.HouseFixture.HomeRunPosition:lastBoardEffect,()=>dirty=true);
                    }
                    else if(IsArchibald) {
                        string id=result.id;
                        if(result.outcome==AttemptOutcome.Passed) boardCinematic.PlayArchibaldVictory(()=>ArchibaldDefeated(id));
                        else boardCinematic.PlayArchibaldGameOver(lastBoardEffect==Vector3.zero ? boardStation.HouseFixture.PanelCentre:lastBoardEffect,()=>dirty=true);
                    }
                    else if(result.outcome==AttemptOutcome.Passed) boardCinematic.PlayVictory(()=> { HideDefeatedBoss(); dirty=true; });
                    else boardCinematic.PlayGameOver(lastBoardEffect==Vector3.zero ? boardStation.Board.BulbPosition:lastBoardEffect,()=>dirty=true);
                }
                dirty=true;
            }
            if(session.IsBasicsMission) {
                // Meet the tool, then Ohmar shows it on his end, then it is the learner's turn.
                // The meter's explanation is read beat by beat (Next); the other tools' run straight into the demonstration.
                bool meterWhyNow=session.Stage==TrainingStage.BasicsTeaching && session.BasicsLesson.Lesson==3;
                if(!meterWhyNow && meterWhy!=0) meterWhy=0;
                // While the meter is explained it is shown big on screen, so the dial can be seen turning.
                boardStation.MeterCloseUp=meterWhyNow ? MeterWhyNotes[meterWhy]:null;
                // Next unlocks a moment after each beat appears, so a double click can't skip one.
                if(meterWhyNow && meterWhyLocked && Time.unscaledTime-meterWhyAt>=1f && stageElapsed>=1f) dirty=true;
                if(session.Stage==TrainingStage.BasicsTeaching && !meterWhyNow && !session.Paused && stageElapsed>=4.5f) Command(session.BeginBasicsDemonstration);
                else if(session.Stage==TrainingStage.BasicsDemonstration && !boardStation.BasicsDemoPlaying && !session.Paused)
                    boardStation.PlayBasicsDemo(session.BasicsLesson.Lesson,()=>Command(session.BasicsDemonstrationCompleted));
                if(session.Stage==TrainingStage.BasicsPractice && RequestedLine!=boardStation.GuideLine) dirty=true;
                if(feedback.text!=BoardHint && string.IsNullOrEmpty(error)) dirty=true;
            }
            if(session.IsConnectMission) PresentCircuitWhy();
            else if(circuitShown) EndCircuitWhy();
            if(session.IsConnectMission) {
                int index=Mathf.Clamp(session.BoardSymbolIndex,0,3);
                bool show=session.Stage==TrainingStage.BoardSymbolTeaching, pick=session.Stage==TrainingStage.BoardSymbolPractice;
                diagram.Highlight(show || pick ? index:-1);
                diagramTitle.text=show || pick ? BoardPartNames[index].ToUpperInvariant()+" SYMBOL":"SUPPLY → SWITCH → LAMP";
                if(show) {
                    boardStation.ShowSymbol(index,true);
                    if(!session.Paused && stageElapsed>=6.5f) Command(session.BoardSymbolDemonstrated);
                } else if(pick) {
                    boardStation.ShowSymbol(-1,false);
                    boardStation.HandleSymbolInput(part=> {
                        bool accepted=session.ConfirmBoardSymbol(part);
                        WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Done:WorkshopCue.Error);
                        if(!accepted) sessionFeedback="That's the "+BoardPartNames[part]+". Find the "+BoardPartNames[index]+".";
                        dirty=true;
                    });
                }
                if(feedback.text!=BoardHint && string.IsNullOrEmpty(error) && session.Stage!=TrainingStage.BoardSymbolPractice) dirty=true;
                if(session.Stage==TrainingStage.BoardGuided || session.Stage==TrainingStage.BoardGuidedFix) { if(RequestedLine!=boardStation.GuideLine) dirty=true; }
            }
            if(session.IsScoredBoard && (session.Stage==TrainingStage.Assessment || session.Stage==TrainingStage.Result)) {
                var state=boardStation.State; if(state==null) return;
                playerLabel.text="YOUR HP"; playerValue.text=state.HP.ToString();
                playerHealth.rectTransform.anchorMax=new Vector2(state.HP01,1);
                playerHealth.color=GameUi.IntegrityColour(state.HP01); playerValue.color=playerHealth.color;
                // In a boss fight a mistake pops up nothing: the boss laughs and the HP bar drops; the end card lists it.
                bool hidden=BoardAssessment.HidesMistakes(session.MissionId);
                if(session.IsBoardBoss) {
                    bossLabel.text="MADAME SHORT"; bossValue.text=Mathf.RoundToInt(state.BossHealth01*100)+"%";
                    bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
                    bossPerformance?.SetHealth(state.BossHealth01); portraitPerformance?.SetHealth(state.BossHealth01);
                } else if(IsRevvy) UpdateRevvyHealth(state);
                else if(IsFloater) UpdateFloaterHealth(state);
                else if(IsOverload) UpdateOverloadHealth(state);
                else if(IsArchibald) UpdateArchibaldHealth(state);
                int mistakes=state.Mistakes.Count, milestones=state.MilestonesReached;
                if(lastBoardMistakes>=0 && mistakes>lastBoardMistakes) {
                    var mistake=state.Mistakes[mistakes-1];
                    if(!hidden) {
                        damageAlpha=mistake.Severity==MistakeSeverity.Dangerous ? 1:.55f;
                        Notice("−"+mistake.Cost+" HP · "+BoardMistake.Describe(mistake.Kind));
                    }
                    if(session.IsBoardBoss || IsRevvy || IsFloater || IsOverload || IsArchibald) React(BossReaction.Laugh);
                } else if((session.IsBoardBoss || IsRevvy || IsFloater || IsOverload || IsArchibald) && lastBoardMilestones>=0 && milestones>lastBoardMilestones && !state.Complete) React(BossReaction.Hurt);
                lastBoardMistakes=mistakes; lastBoardMilestones=milestones;
            }
        }

        bool DrawBoardControls()
        {
            if(boardCinematic.Active) { HideResults(); Say(""); return true; }
            if(session.IsResidentialMission) return DrawHouseControls();
            if(session.IsSchoolMission) return DrawSchoolControls();
            if(session.IsFactoryMission) return DrawFactoryControls();
            if(session.IsPowerMission) return DrawPowerControls();
            var stage=session.Stage;
            if(stage!=TrainingStage.Result && stage!=TrainingStage.IntroductionComplete && !StepsCardVisible && !ControlsCardVisible) HideResults();
            if(session.IsBasicsMission) {
                int index=Mathf.Clamp(session.BasicsLesson.Lesson,0,3);
                string tool=BoardBasicsProgress.Names[index].ToUpperInvariant();
                switch(stage) {
                    case TrainingStage.Orientation:
                        if(LineFirst("MANONG OHMAR","This is the trainer board we wire on. The breaker is off and I proved it dead, so it is safe. Meet your four tools: watch me use each one, then you try.")) return true;
                        if(ControlsFirst()) return true;
                        if(RememberFirst()) return true;
                        speaker.text="MANONG OHMAR";
                        Say("Watch me use each tool first, then you try it on your own end.");
                        Button("Start",session.OrientationCompleted).interactable=stageElapsed>=1f; return true;
                    case TrainingStage.BasicsTeaching when index==3: {
                        speaker.text="MANONG OHMAR · MULTIMETER · WHY "+(meterWhy+1)+" OF "+MeterWhyLines.Length; Say(MeterWhyLines[meterWhy]);
                        boardStation.ShowMeter(MeterWhyDial[meterWhy],null,null,session.BoardState.Board);
                        bool last=meterWhy==MeterWhyLines.Length-1;
                        var next=Button(last ? "Show me":"Next",()=> {
                            if(last) { boardStation.ShowMeter(MeterMode.Off,null,null,session.BoardState.Board); Command(session.BeginBasicsDemonstration); }
                            else { meterWhy++; meterWhyAt=Time.unscaledTime; dirty=true; }
                        });
                        next.interactable=Time.unscaledTime-meterWhyAt>=1f && stageElapsed>=1f; meterWhyLocked=!next.interactable;
                        return true;
                    }
                    case TrainingStage.BasicsTeaching: speaker.text="MANONG OHMAR · "+tool; Say(BasicsIntroLines[index]); return true;
                    case TrainingStage.BasicsDemonstration: speaker.text="WATCH OHMAR · "+tool; Say(BasicsWatchLines[index]); return true;
                    case TrainingStage.BasicsPractice: speaker.text="YOUR TURN · "+tool; Say(boardStation.GuideLine); return true;
                    case TrainingStage.IntroductionComplete:
                        speaker.text="TOOL BASICS COMPLETE"; Say("");
                        ShowLessonResults(); return true;
                }
                return true;
            }
            if(session.IsConnectMission) {
                int index=Mathf.Clamp(session.BoardSymbolIndex,0,3);
                switch(stage) {
                    case TrainingStage.Orientation: {
                        if(connectWhyDone) {
                            if(RememberFirst()) return true;
                            speaker.text="MANONG OHMAR";
                            Say("First the parts' symbols, then we wire it together.");
                            Button("Start",()=>Command(session.OrientationCompleted)); return true;
                        }
                        speaker.text="MANONG OHMAR · HOW THE CIRCUIT WORKS · "+(circuitWhy+1)+" OF "+CircuitWhyLines.Length;
                        Say(CircuitWhyLines[circuitWhy]);
                        bool last=circuitWhy==CircuitWhyLines.Length-1;
                        var next=Button("Next",()=> {
                            if(last) { connectWhyDone=true; dirty=true; }
                            else { circuitWhy++; circuitWhyAt=Time.unscaledTime; dirty=true; }
                        });
                        next.interactable=Time.unscaledTime-circuitWhyAt>=1f && stageElapsed>=1f; circuitWhyLocked=!next.interactable;
                        return true;
                    }
                    case TrainingStage.BoardSymbolTeaching:
                        speaker.text="MANONG OHMAR · SYMBOL "+(index+1)+" OF 4"; Say(BoardSymbolLines[index]); return true;
                    case TrainingStage.BoardSymbolPractice:
                        speaker.text="YOUR TURN · FIND THE PART"; Say("Find the "+BoardPartNames[index]+" on the board and click it."); return true;
                    case TrainingStage.BoardGuided: case TrainingStage.BoardGuidedFix:
                        speaker.text=stage==TrainingStage.BoardGuidedFix ? "MANONG OHMAR · FIX IT":"MANONG OHMAR · WIRE THE LAMP";
                        Say(boardStation.GuideLine); return true;
                    case TrainingStage.BoardDemonstration: Say(""); return true;
                    case TrainingStage.IntroductionComplete:
                        speaker.text="FIRST CONNECTION COMPLETE"; Say("");
                        ShowLessonResults(); return true;
                }
                return true;
            }
            if(session.IsBoardBoss) {
                bool revenge=session.MissionId==BoardAssessment.RevengeMissionId;
                switch(stage) {
                    case TrainingStage.Ready:
                        string brief=revenge ? "She's back, and she hid more than one fault. Every mistake costs HP. Under 60, you start over."
                            :"Madame Short got into the trainer board. No help from me this time. Make it safe, fix it, light the lamp.";
                        if(LineFirst("MANONG OHMAR",brief)) return true;
                        if(RememberFirst()) return true;
                        speaker.text="MANONG OHMAR";
                        Say(brief);
                        Button("Start",StartBoardBoss);
                        Button("Back to missions",()=>MissionsRequested?.Invoke()); return true;
                    case TrainingStage.Assessment: Say(""); return true;
                    case TrainingStage.Result:
                        if(boardResultAt>=0) { HideResults(); Say(""); return true; }
                        Say(""); ShowBossResults(); return true;
                }
            }
            return false;
        }

        /// <summary>The finished circuit, powered, its current shown and each part lit in turn; the switch cycles off and on on its beat.</summary>
        void PresentCircuitWhy()
        {
            if(session.Stage!=TrainingStage.Orientation) { if(circuitShown) EndCircuitWhy(); return; }
            if(circuitWhyLocked && Time.unscaledTime-circuitWhyAt>=1f && stageElapsed>=1f) dirty=true;
            // On the switch's beat: off first (current stops, red stays live), then on, again and again.
            bool switchOn=circuitWhy!=2 || (Time.unscaledTime-circuitWhyAt)%5f>=2.5f;
            if(!circuitShown || switchOn!=circuitSwitchOn) {
                // The whole board in view, nothing left in hand from the mission before.
                if(!circuitShown) boardStation.ResetPresentation();
                circuitShown=true; circuitSwitchOn=switchOn;
                var board=WiringBoard.Completed().Power(BreakerState.On,switchOn);
                boardStation.ShowOverride(board,switchOn ? 1:0); boardStation.ShowCurrent(board,null,0,true);
                if(circuitWhy==2) WorkshopSoundPlayer.Play(WorkshopCue.Select);
            }
            var b=boardStation.Board;
            boardStation.Highlight(circuitWhy==0 ? b.SupplyPanel:circuitWhy==1 ? b.RunTarget(BoardWire.Red):circuitWhy==2 ? b.SwitchBody:b.RunTarget(BoardWire.White));
        }
        void EndCircuitWhy()
        {
            circuitShown=false; circuitWhy=0; circuitWhyAt=0;
            boardStation.Highlight(null); boardStation.HideCurrent(); boardStation.ClearOverride();
        }

        void StartBoardBoss()
        {
            if(boardCinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(session.MissionId);
            boardStation.ResetPresentation();
            lastBoardMistakes=lastBoardMilestones=-1; boardResultAt=-1;
            boardCinematic.PlayEntrance(session.MissionId==BoardAssessment.RevengeMissionId,()=> { Command(session.Begin); BossArrived(); });
            dirty=true;
        }

        string LocationLabel => BoardAssessment.IsPower(session.MissionId) ? "LOCATION 5 · ":BoardAssessment.IsFactory(session.MissionId) ? "LOCATION 4 · ":BoardAssessment.IsSchool(session.MissionId) ? "LOCATION 3 · ":BoardAssessment.IsResidential(session.MissionId) ? "LOCATION 2 · ":BoardAssessment.IsLocationOne(session.MissionId) ? "LOCATION 1 · ":"";
        string BoardMissionTitle => PowerMission ? PowerMissionTitle : FactoryMission ? FactoryMissionTitle : SchoolMission ? SchoolMissionTitle : HouseMission ? HouseMissionTitle : session.MissionId==BoardAssessment.BasicsMissionId ? "MISSION 1 · TOOL BASICS"
            : session.MissionId==BoardAssessment.ConnectMissionId ? "MISSION 2 · FIRST CONNECTION"
            : session.MissionId==BoardAssessment.MadameMissionId ? "MISSION 3 · MADAME SHORT":"MISSION 4 · MADAME SHORT'S REVENGE";
        string BoardMissionPhase => PowerMission ? PowerMissionPhase : FactoryMission ? FactoryMissionPhase : SchoolMission ? SchoolMissionPhase : HouseMission ? HouseMissionPhase : session.SavePending ? "SAVING RESULT":session.Paused && session.Stage==TrainingStage.Assessment ? "PAUSED":session.Stage switch {
            TrainingStage.Orientation => "MANONG OHMAR · THE JOB",
            TrainingStage.Teaching => "MEET THE TOOL · TOOL "+(Mathf.Clamp(session.Lesson,0,3)+1)+" OF 4",
            TrainingStage.Demonstration => "WATCH · TOOL "+(Mathf.Clamp(session.Lesson,0,3)+1)+" OF 4",
            TrainingStage.Practice => "YOUR TURN · TOOL "+(Mathf.Clamp(session.Lesson,0,3)+1)+" OF 4",
            TrainingStage.BasicsTeaching => "MEET THE TOOL · TOOL "+BasicsNumber+" OF 4",
            TrainingStage.BasicsDemonstration => "WATCH · TOOL "+BasicsNumber+" OF 4",
            TrainingStage.BasicsPractice => (session.ReplayingBasics ? "PRACTICE · TOOL ":"YOUR TURN · TOOL ")+BasicsNumber+" OF 4",
            TrainingStage.BoardSymbolTeaching => "WATCH · SYMBOL "+(session.BoardSymbolIndex+1)+" OF 4",
            TrainingStage.BoardSymbolPractice => "YOUR TURN · SYMBOL "+(session.BoardSymbolIndex+1)+" OF 4",
            TrainingStage.BoardGuided => "WIRE THE LAMP WITH OHMAR",
            TrainingStage.BoardDemonstration => "WATCH · A SHORT CIRCUIT",
            TrainingStage.BoardGuidedFix => "FIX THE BAD CONNECTION",
            TrainingStage.IntroductionComplete => "MISSION COMPLETE",
            TrainingStage.Ready => "READY",
            TrainingStage.Assessment => "NO HELP · YOU'RE ON YOUR OWN",
            TrainingStage.Result => "SAVED RESULT",
            _ => "" };
        bool AnnounceBoardTransition(bool missionChanged)
        {
            if(!session.IsBoardCampaign || !BoardAssessment.IsBoardCampaign(session.MissionId)) return false;
            if(missionChanged && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready)) {
                Notice(BoardAssessment.BossName(session.MissionId)!=null ? "BOSS MISSION":"NEW MISSION"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(session.Stage==TrainingStage.IntroductionComplete && announcedStage!=session.Stage) {
                Notice("MISSION COMPLETE · NEXT MISSION UNLOCKED"); WorkshopSoundPlayer.Play(WorkshopCue.MissionEnd);
            } else if(session.Stage==TrainingStage.BoardGuidedFix && announcedStage==TrainingStage.BoardDemonstration) {
                Notice("YOUR TURN · MAKE IT SAFE AND FIX IT"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(session.Stage==TrainingStage.Assessment && announcedStage!=TrainingStage.Assessment) {
                Notice("NO HELP THIS TIME · GOOD LUCK"); WorkshopSoundPlayer.Play(WorkshopCue.MissionStart);
            } else if(session.Stage==TrainingStage.Result && session.Result!=null && session.Result.id!=announcedResult) {
                announcedResult=session.Result.id;
                WorkshopSoundPlayer.Play(session.Result.outcome==AttemptOutcome.Passed ? WorkshopCue.MissionEnd:WorkshopCue.Error);
            }
            announcedStage=session.Stage; announcedMission=session.MissionId;
            return true;
        }
    }
}
