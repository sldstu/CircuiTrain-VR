using System;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Tool basics on the wiring board. Ohmar demonstrates each tool on the lamp holder's N end with
    /// the same tool motions, readouts and progress ring the learner then uses on the L end. A
    /// demonstration only shows; the session records it once it has finished playing.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        int demoLesson=-1;
        float demoTime;
        int demoBeat;
        Action demoDone;
        /// <summary>Ohmar's demonstration is playing on the board.</summary>
        public bool BasicsDemoPlaying => demoLesson>=0;
        bool BasicsIntroducing => Active && session.IsBasicsMission && (session.Stage==TrainingStage.BasicsTeaching || session.Stage==TrainingStage.BasicsDemonstration);
        static BoardZone BasicsZone(BoardTool tool) => tool==BoardTool.Meter ? BoardZone.Supply:BoardZone.Lamp;

        /// <summary>Plays Ohmar's demonstration of one lesson; <paramref name="done"/> runs once it has been shown.</summary>
        public void PlayBasicsDemo(int lesson,Action done)
        {
            if(lesson<0 || lesson>=BoardBasicsProgress.LessonCount) return;
            CancelGesture(); Inspecting=null; HideBubble(); SelectTool(-1); ResetMeter();
            demoLesson=lesson; demoDone=done; demoTime=0; demoBeat=0;
            Zone=BasicsZone(BoardBasicsProgress.Tools[lesson]);
        }
        /// <summary>Ends Ohmar's demonstration at once, as if it had played; for replays only.</summary>
        public void SkipBasicsDemo()
        {
            if(demoLesson<0) return;
            CancelGesture(); HideBubble();
            FinishDemo();
        }
        void StopBasicsDemo()
        {
            if(demoLesson<0) return;
            demoLesson=-1; demoDone=null;
            CancelGesture(); ClearOverride(); SelectTool(-1); ResetMeter(); HoveredPoint=null;
        }

        /// <summary>Meet-the-tool framing: Ohmar's end (or the meter) glows and the rack shows the tool.</summary>
        void PresentBasics()
        {
            if(!BasicsIntroducing) return;
            var tool=session.BasicsLesson.Tool;
            if(session.Stage==TrainingStage.BasicsTeaching) {
                Zone=BasicsZone(tool);
                practice.BoardRailHint=(int)tool;
                guidance.NoMovement();
                guidance.Highlight(tool==BoardTool.Meter ? Meter.transform:Board.PointTarget(BoardBasicsProgress.OhmarEnd),Vector3.zero);
            } else {
                practice.BoardRailHint=-1; guidance.Hide();
            }
        }

        /// <summary>Advances the demonstration. Runs before the tools are posed each frame.</summary>
        void UpdateBasicsDemo()
        {
            if(demoLesson<0) return;
            if(!Active || !session.IsBasicsMission || session.Stage!=TrainingStage.BasicsDemonstration || CinematicOwned) { StopBasicsDemo(); return; }
            if(session.Paused || MenuPaused) return;
            demoTime+=Mathf.Min(Time.unscaledDeltaTime,.1f);
            var end=BoardBasicsProgress.OhmarEnd;
            switch(BoardBasicsProgress.Tools[demoLesson]) {
                case BoardTool.Stripper: DemoStrip(end); break;
                case BoardTool.Pliers: DemoCircle(end,Gesture.Hook,HookDegrees,2.2f); break;
                case BoardTool.Screwdriver: DemoCircle(end,Gesture.Turn,TurnDegrees,4.5f); break;
                default: DemoMeter(); break;
            }
            if(demoLesson>=0 && SelectedTool>=0 && SelectedTool!=(int)BoardTool.Meter) ShowHover();
        }
        bool DemoBeatAt(int beat,float seconds) { if(demoBeat!=beat || demoTime<seconds) return false; demoBeat++; return true; }

        void DemoPickUp(BoardTool tool,BoardPoint at)
        {
            SelectTool((int)tool); HoveredPoint=at;
        }
        void DemoStrip(BoardPoint end)
        {
            if(DemoBeatAt(0,.1f)) DemoPickUp(BoardTool.Stripper,end);
            if(DemoBeatAt(1,.9f)) StartGesture(Gesture.Strip,end,TerminalScreen(end));
            if(demoBeat==2) {
                SetStripPull(Mathf.Lerp(0,.50f,Mathf.SmoothStep(0,1,(demoTime-.9f)/1.8f)));
                if(demoTime>=2.8f) {
                    demoBeat++; EndGesture();
                    ShowOverride(state.Board.Copy().Termination(end,StripLength.Good,WireWrap.None,false,false),0);
                    Say("✓ Stripped "+Centimetres(.50f),Tone.Good,end);
                }
            }
            if(DemoBeatAt(3,3.9f)) FinishDemo();
        }
        void DemoCircle(BoardPoint end,Gesture kind,float degrees,float seconds)
        {
            var tool=kind==Gesture.Hook ? BoardTool.Pliers:BoardTool.Screwdriver;
            if(DemoBeatAt(0,.1f)) DemoPickUp(tool,end);
            if(DemoBeatAt(1,.9f)) StartGesture(kind,end,TerminalScreen(end));
            if(demoBeat==2) {
                float target=degrees*Mathf.SmoothStep(0,1,(demoTime-.9f)/seconds);
                if(kind==Gesture.Hook) { gestureValue=Mathf.Min(target,degrees-1); PreviewHook(); }
                else {
                    float before=gestureValue; gestureValue=Mathf.Min(target,degrees-1);
                    Board.SetScrew(end,gestureValue,1-Mathf.Clamp01(gestureValue/degrees));
                    if(Mathf.FloorToInt(gestureValue/30)!=Mathf.FloorToInt(before/30)) WorkshopSoundPlayer.Play(WorkshopCue.ScrewTurn);
                }
                if(demoTime>=.9f+seconds+.15f) {
                    demoBeat++; EndGesture();
                    bool hook=kind==Gesture.Hook;
                    ShowOverride(state.Board.Copy().Termination(end,StripLength.Good,WireWrap.Clockwise,true,!hook),0);
                    WorkshopSoundPlayer.Play(hook ? WorkshopCue.Seat:WorkshopCue.Done);
                    Say(hook ? "✓ Hooked clockwise":"✓ Tightened",Tone.Good,end);
                }
            }
            if(DemoBeatAt(3,.9f+seconds+1.2f)) FinishDemo();
        }
        void DemoMeter()
        {
            if(DemoBeatAt(0,.1f)) SelectTool((int)BoardTool.Meter);
            if(DemoBeatAt(1,.8f)) DemoDial(MeterMode.AcVolts);
            if(DemoBeatAt(2,1.5f)) DemoDial(MeterMode.Ohms);
            if(DemoBeatAt(3,2.3f)) DemoProbe(false,BoardPoint.OutN);
            if(DemoBeatAt(4,3.1f)) {
                DemoProbe(true,BoardPoint.OutL);
                Say(MeterDisplay+" Ω: that is the lamp. The circuit is complete.",Tone.Good,BoardPoint.OutL);
            }
            if(DemoBeatAt(5,5.2f)) FinishDemo();
        }
        // The demonstration's meter only shows the board's reading; it records nothing.
        void DemoDial(MeterMode mode) { MeterMode=mode; Meter.SetMode(mode); WorkshopSoundPlayer.Play(WorkshopCue.Select); UpdateMeterReading(); }
        void DemoProbe(bool red,BoardPoint point)
        {
            if(red) RedProbe=point; else BlackProbe=point;
            Meter.PlaceProbe(red,Board.TerminalPosition(point)+Vector3.up*.003f,(view.transform.position-Board.TerminalPosition(point)).normalized+(red ? Vector3.right:Vector3.left)*.35f);
            WorkshopSoundPlayer.Play(WorkshopCue.Clip); UpdateMeterReading();
        }
        void FinishDemo()
        {
            var done=demoDone;
            demoLesson=-1; demoDone=null;
            SelectTool(-1); ResetMeter(); HoveredPoint=null;
            // Recorded first, so the board never flickers back to how it was before Ohmar's work.
            done?.Invoke();
            if(dirty) RefreshState();
            ClearOverride();
        }
        Vector2 DemoCursor => gesture==Gesture.Strip ? (Vector2)view.WorldToScreenPoint(Board.WireEndPosition(gesturePoint)):(Vector2)TerminalScreen(BoardBasicsProgress.OhmarEnd);

        /// <summary>Tool basics keeps the breaker off, and each lesson uses its own tool on the learner's end.</summary>
        bool BasicsRefuses(BoardPoint point)
        {
            if(!session.IsBasicsMission || SelectedTool<0) return false;
            var lesson=session.BasicsLesson;
            if((BoardTool)SelectedTool!=lesson.Tool) { Refuse("This lesson is the "+ToolName(lesson.Tool)+". Pick it up ("+((int)lesson.Tool+1)+").",point); return true; }
            if(lesson.Tool!=BoardTool.Meter && point!=BoardBasicsProgress.LearnerEnd) { Refuse("That is Ohmar's end. Work on yours, the L screw.",point); return true; }
            return false;
        }
    }
}
