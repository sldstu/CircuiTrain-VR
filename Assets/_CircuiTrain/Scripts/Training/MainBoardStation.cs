using System;
using System.Globalization;
using System.Linq;
using CircuiTrain.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CircuiTrain.Training
{
    public enum BoardZone { Overview, Supply, Switch, Lamp, Panel,
        // Location 2: an outlet's face (fitted) and its two sides (hanging out of its box).
        OutletA, OutletB, OutletALine, OutletANeutral, OutletBLine, OutletBNeutral,
        /// <summary>A hanging outlet's green screw and green wire, seen from in front and a little below.</summary>
        OutletAGround, OutletBGround,
        // Location 3's lab wall: the run near the panel (coupling 1, strap 1, junction box), the run near
        // the outlet (coupling 2, strap 2, the outlet box), and the open outlet box with its green screws.
        LabRunPanel, LabRunOutlet, LabBox,
        /// <summary>The job's wiring plan on the work wall (Locations 2 and 3), close up.</summary>
        Plan,
        /// <summary>Location 4: circuit 9's box for the machines, with the machines' cable.</summary>
        MachineBox,
        /// <summary>Location 5, with the panel's dead-front off: its main, bus and branch row, and its two bars.</summary>
        PanelBreakers, PanelBars }

    /// <summary>
    /// Location 1's wiring board on Main's real bench. Every hands-on action becomes a recorded
    /// board observation through the session; this component only shows the replayed state,
    /// gathers pointer gestures and frames the work. It never decides right or wrong itself.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed partial class MainBoardStation : MonoBehaviour
    {
        IHubTrainingSession session;
        Camera view;
        FocusRig rig;
        FocusTarget[] tools;
        MainToolPractice practice;
        Renderer[][] toolRenderers;
        PracticeToolArticulation[] jaws;
        Vector3[] toolRest, toolScale;
        Quaternion[] toolRestRotation;
        Vector3 heldOffset;
        /// <summary>The workshop tools are modelled large for the tool lessons; held over the board they are shown at its scale.</summary>
        const float HeldScale=.72f;
        Bounds bench;
        Transform root;
        Vector3 meterRestPosition;
        Quaternion meterRestRotation;
        WorkshopOperationGuidance guidance, hoverGlow;
        public WorkshopWiringBoard Board { get; private set; }
        public WorkshopMultimeter Meter { get; private set; }
        public WorkshopSparks Sparks { get; private set; }
        public bool Active { get; private set; }
        public bool CinematicOwned { get; set; }
        /// <summary>The pause menu is open: the board takes no input and Ohmar's demonstration waits.</summary>
        public bool MenuPaused { get; set; }
        /// <summary>B pressed with nothing left to step back from: the controller's way to the pause menu.</summary>
        public event Action PauseRequested;
        BoardZone zone;
        /// <summary>The camera's work zone. Moving to another zone ends a close look at a terminal.</summary>
        public BoardZone Zone { get => zone; private set { if(value!=zone) Inspecting=null; zone=value; } }
        public int SelectedTool { get; private set; } = -1;
        public BoardPoint? HoveredPoint { get; private set; }
        public BoardPoint? BlackProbe { get; private set; }
        public BoardPoint? RedProbe { get; private set; }
        public MeterMode MeterMode { get; private set; }
        public string MeterDisplay { get; private set; } = "";
        public float LampLevel { get; private set; }
        public BoardMissionState State => state?.Copy();
        public string GuideLine { get; private set; } = "";
        /// <summary>The last confirmation or warning shown beside the work, kept briefly for automation.</summary>
        public string Feedback { get; private set; } = "";
        public event Action<BoardEffect,Vector3> EffectPlayed;
        public event Action Changed;

        BoardMissionState state;
        bool dirty=true;
        string effectOwner="";
        int lastEffectSequence=-1;
        float feedbackUntil, measureAt=-1;
        WiringBoard overrideBoard;
        float overrideLamp=-1;
        ResidentialHouse sala, labRoom;
        /// <summary>The room being worked in: Location 2's house, Location 3's computer lab or Location 4's factory bay.</summary>
        ResidentialHouse house => session!=null && session.IsPowerMission ? powerRoom:session!=null && session.IsFactoryMission ? factoryRoom:session!=null && session.IsSchoolMission ? labRoom:sala;
        HouseOutletFixture houseFixture;
        string houseKey="";
        /// <summary>The fixture being worked on: Location 1's lamp board, or the outlets of the house or the lab.</summary>
        public IBoardFixture Fixture => OnHouse ? houseFixture:(IBoardFixture)Board;
        public HouseOutletFixture HouseFixture => houseFixture;
        public ResidentialHouse House => house;
        /// <summary>Working on a room's wall (Location 2's house or Location 3's lab) rather than Location 1's bench.</summary>
        public bool OnHouse => houseFixture!=null && session!=null && (session.IsResidentialMission || session.IsSchoolMission || session.IsFactoryMission || session.IsPowerMission);
        /// <summary>Location 3's lab wall.</summary>
        public bool OnLab => OnHouse && houseFixture.IsLab;
        string BreakerOffLine => OnPower ? "Main breaker OFF first.":OnFactory ? "Lighting breaker OFF first.":OnLab ? "Lab breaker OFF first.":"House breaker OFF first.";

        bool Interactive => Active && !CinematicOwned && !MenuPaused && !session.Paused && !session.SavePending &&
            (session.IsScoredBoard ? session.Stage==TrainingStage.Assessment
            : session.IsBasicsMission ? session.Stage==TrainingStage.BasicsPractice
            : session.Stage==TrainingStage.BoardGuided || session.Stage==TrainingStage.BoardGuidedFix);
        bool Guided => Active && (session.IsConnectMission && (session.Stage==TrainingStage.BoardGuided || session.Stage==TrainingStage.BoardGuidedFix)
            || (session.IsResidentialIntro || session.IsSchoolIntro || session.IsFactoryIntro || session.IsPowerIntro) && session.Stage==TrainingStage.BoardGuided
            || session.IsBasicsMission && session.Stage==TrainingStage.BasicsPractice);
        public bool SymbolPicking => Active && !CinematicOwned && !MenuPaused && session.IsConnectMission && session.Stage==TrainingStage.BoardSymbolPractice && !session.Paused;
        void RequestPause() => PauseRequested?.Invoke();

        public void Initialize(IHubTrainingSession training,Camera camera,FocusRig focus,FocusTarget[] toolTargets,Bounds benchBounds,Transform room,MainToolPractice toolPractice)
        {
            session=training; view=camera; rig=focus; tools=toolTargets; practice=toolPractice; bench=benchBounds;
            toolRenderers=tools.Select(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
            jaws=tools.Select(t=>t.GetComponentInChildren<PracticeToolArticulation>(true)).ToArray();
            root=new GameObject("Location 1 wiring board").transform; root.SetParent(transform,false);
            sala=ResidentialHouse.Find(false); labRoom=ResidentialHouse.Find(true); factoryRoom=ResidentialHouse.FindFactory(); powerRoom=ResidentialHouse.FindPower();
            var boardObject=new GameObject("Wiring board"); boardObject.transform.SetParent(root,false);
            var centre=new Vector3(bench.center.x,bench.max.y+WorkshopWiringBoard.BoardThickness,bench.center.z+.07f);
            boardObject.transform.position=centre;
            var wall=room.Find("Env_Greybox_ToolWorkshop/Wall_Back")?.GetComponent<Renderer>();
            Board=boardObject.AddComponent<WorkshopWiringBoard>();
            Board.Build(wall!=null ? wall.bounds.min.z-centre.z:.40f);
            var meterObject=new GameObject("Workshop multimeter"); meterObject.transform.SetParent(root,false);
            meterRestPosition=new Vector3(bench.center.x-.66f,bench.max.y,bench.center.z+.02f); meterRestRotation=Quaternion.Euler(0,8,0);
            meterObject.transform.SetPositionAndRotation(meterRestPosition,meterRestRotation);
            Meter=meterObject.AddComponent<WorkshopMultimeter>(); Meter.Build(); Meter.Supports.Add(Board.PlywoodBounds);
            var sparks=new GameObject("Short-circuit effects"); sparks.transform.SetParent(root,false);
            Sparks=sparks.AddComponent<WorkshopSparks>();
            var glow=new GameObject("Ohmar's guidance"); glow.transform.SetParent(root,false); guidance=glow.AddComponent<WorkshopOperationGuidance>();
            var hover=new GameObject("Pointer highlight"); hover.transform.SetParent(root,false); hoverGlow=hover.AddComponent<WorkshopOperationGuidance>();
            hoverGlow.SetTint(new Color(1f,.80f,.32f,.55f));
            BuildControls(); BuildAudio(); BuildOverlay(); BuildMarker(); BuildPrompt(); BuildTouchBack();
            // The bench row is taken from the tools' scene poses now, before any lesson moves them.
            toolRest=new Vector3[tools.Length]; toolRestRotation=new Quaternion[tools.Length];
            toolScale=tools.Select(t=>t.transform.localScale).ToArray();
            for(int i=0;i<tools.Length;i++) {
                if(i==(int)BoardTool.Meter) continue;
                var b=SceneBounds(i);
                toolRestRotation[i]=tools[i].transform.rotation;
                toolRest[i]=tools[i].transform.position+new Vector3(bench.center.x-.78f+i*.52f,b.center.y,bench.center.z-.43f)-b.center;
            }
            root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- lifecycle
        /// <summary>Called whenever the session changes. The scene catches up in LateUpdate.</summary>
        public void Sync()
        {
            if(session==null) return;
            bool active=session.IsBoardMission && isActiveAndEnabled;
            if(active!=Active) {
                Active=active; root.gameObject.SetActive(active); practice.BoardOwnsTools=active;
                if(active) { Zone=BoardZone.Overview; CancelGesture(); SelectTool(-1); ResetMeter(); PlaceToolsAtRest(); Sparks.ClearScorch(); lastEffectSequence=-1; effectOwner=""; HideBubble(); }
                else { StopBasicsDemo(); controls.Disable(); practice.BoardRailVisible=false; guidance.Hide(); hoverGlow.Hide(); ReleaseCamera(); RestoreToolScale(); HideCurrent(); }
            }
            if(Active) {
                // Location 2 works on the house's outlets; Location 1's board stays out of the way.
                EnsureHouse();
                Meter.FitClamp(HasClamp);
                if(Board.gameObject.activeSelf==OnHouse) Board.gameObject.SetActive(!OnHouse);
                if(houseFixture!=null && houseFixture.gameObject.activeSelf!=OnHouse) houseFixture.gameObject.SetActive(OnHouse);
            }
            dirty=true;
        }
        void OnDisable() { if(Active) { Active=false; if(root!=null) root.gameObject.SetActive(false); if(practice!=null) { practice.BoardOwnsTools=false; practice.BoardRailVisible=false; } controls?.Disable(); ReleaseCamera(); RestoreToolScale(); } }
        void RestoreToolScale() { if(tools!=null && toolScale!=null) for(int i=0;i<tools.Length;i++) if(tools[i]!=null) tools[i].transform.localScale=toolScale[i]; }
        void OnDestroy() { controls?.Dispose(); DisposeAudio(); DisposeOverlay(); DisposeMeterInset(); }

        void RefreshState()
        {
            dirty=false;
            var next=session.BoardState; if(next==null) return;
            // Tool basics' last lesson keeps its probes on the board after it is done, so the reading stays in view.
            string owner=session.MissionId+"|"+(session.Snapshot?.id ?? session.Result?.id ?? (session.IsBasicsMission ? "basics"+(session.ReplayingBasics ? "-again-":"-")+Mathf.Min(session.BasicsLesson.Lesson,BoardBasicsProgress.LessonCount-1)
                : session.IsConnectMission ? (session.BoardLesson.Build.Complete && session.BoardLesson.Demonstrated ? "fix":"build")
                : session.IsResidentialIntro ? "outlet-lesson"+(session.ReplayingOutlet ? "-again":"")
                : session.IsSchoolIntro ? "bond-lesson"+(session.ReplayingBond ? "-again":"")
                : session.IsFactoryIntro ? "light-lesson"+(session.ReplayingLight ? "-again":"")
                : session.IsPowerIntro ? "panel-lesson"+(session.ReplayingPanel ? "-again":""):"ready"));
            bool sameRun=owner==effectOwner;
            if(!sameRun) {
                // A different run or lesson phase: start from its board without replaying old effects.
                effectOwner=owner; lastEffectSequence=next.EffectSequence; Sparks.ClearScorch();
                ResetMeter(); CancelGesture(); Inspecting=null;
            }
            state=next;
            if(overrideBoard==null) { Fixture.Apply(state.Board); RefreshCurrent(); }
            if(sameRun && state.EffectSequence>lastEffectSequence) PlayEffect(state.LastEffect,state.LastEffectAt);
            lastEffectSequence=state.EffectSequence;
            UpdateMeterReading();
            Changed?.Invoke();
        }

        void Update()
        {
            if(!Active) return;
            if(dirty) RefreshState();
            if(Interactive || SymbolPicking) { if(!controls.enabled) controls.Enable(); }
            else if(controls.enabled) { controls.Disable(); CancelGesture(); }
            practice.BoardRailVisible=Interactive || BasicsIntroducing;
            practice.BoardRailSelected=SelectedTool;
            if(Interactive) HandleInput();
            else if(!BasicsDemoPlaying) {
                HoveredPoint=null;
                // Symbol practice drives the same highlight from the experience.
                if(!SymbolPicking) hoverGlow.Hide();
            }
            if(measureAt>=0 && Time.unscaledTime>=measureAt) {
                measureAt=-1;
                if(Interactive && BlackProbe!=null && RedProbe!=null && MeterMode!=MeterMode.Off) RecordMeasurement();
            }
            if(Time.unscaledTime>feedbackUntil) Feedback="";
        }

        void LateUpdate()
        {
            if(!Active) return;
            if(!OnHouse) {
                float targetLamp=overrideLamp>=0 ? overrideLamp:state!=null && state.Analysis.Lit ? 1:0;
                LampLevel=Mathf.MoveTowards(LampLevel,targetLamp,Time.unscaledDeltaTime*(targetLamp>LampLevel ? 3.5f:9f));
                Board.SetLamp(LampLevel*(LampLevel>.98f ? 1:.85f+.15f*Mathf.PerlinNoise(Time.unscaledTime*18,0)));
            }
            UpdateBasicsDemo();
            PresentTools();
            PresentGuidance();
            PresentBasics();
            Meter.RedrawLeads();
            UpdateCamera();
            UpdateSeeThrough();
            UpdateOverlay();
            UpdateMarker();
            UpdateTouchBack();
            UpdateMeterInset();
            UpdatePointer();
            UpdateCurrent();
        }

        // ---------------------------------------------------------------- cinematic hooks
        /// <summary>Shows a scripted board (cinematics only). The session's board returns on <see cref="ClearOverride"/>.</summary>
        public void ShowOverride(WiringBoard board,float lamp)
        {
            overrideBoard=board; overrideLamp=lamp;
            if(board!=null) { Fixture.Apply(board); RefreshCurrent(); }
        }
        public void ClearOverride()
        {
            overrideBoard=null; overrideLamp=-1; Board.PreviewStrip(BoardPoint.OutL,-1);
            if(state!=null) { Fixture.Apply(state.Board,true); RefreshCurrent(); }
        }
        public Vector3 ShortSitePosition(BoardPoint point)
        {
            // The bare copper sits between the screw the end is landed on and its neighbour.
            var screw=WiringBoard.Lands(point) && state!=null ? state.Board.End(point).Terminal:point;
            return Vector3.Lerp(Fixture.TerminalPosition(screw),Fixture.TerminalPosition(WiringBoard.Neighbour(screw)),.5f)+Vector3.up*.004f;
        }

        // ---------------------------------------------------------------- feedback
        /// <summary>A short confirmation or warning beside the work. Shown in every mission, bosses included.</summary>
        void Say(string message,Tone tone,Vector3? at)
        {
            Feedback=message; feedbackUntil=Time.unscaledTime+3.2f;
            ShowBubble(message,tone,at);
        }
        void Say(string message,Tone tone,BoardPoint at) => Say(message,tone,(Vector3?)Fixture.TerminalPosition(at));
        void PlayEffect(BoardEffect effect,string at)
        {
            Vector3 where=Board.transform.position;
            switch(effect) {
                case BoardEffect.Trip: {
                    var analysis=state.Analysis;
                    var site=analysis.ShortSite ?? (WiringBoard.TryParsePoint(at,out var p) ? p:(BoardPoint?)null) ?? PointFromNode(at);
                    where=site!=null ? ShortSitePosition(site.Value):OnHouse ? Fixture.BreakerPosition:Board.BulbPosition;
                    Sparks.Burst(where,1.2f); Sparks.Scorch(where+Vector3.down*.003f,.022f);
                    LampLevel=0; PlayBang(); Shake(.45f,.010f);
                    if(!HideMistakes) Say("Short circuit! The breaker tripped.",Tone.Bad,Fixture.BreakerPosition);
                    break;
                }
                case BoardEffect.Shock: {
                    var p=PointFromNode(at);
                    where=p!=null ? Fixture.TerminalPosition(p.Value):Fixture.Root.position;
                    if(OnHouse && p!=null && WiringBoard.RoleOf(p.Value)==BoardRole.Ground && !HideMistakes)
                        Say("Live ground! The line is on the green screw: a metal case would shock.",Tone.Bad,p.Value);
                    Sparks.Shock(where); PlayZap(); Shake(.35f,.008f);
                    break;
                }
                case BoardEffect.Lit: where=Board.BulbPosition; WorkshopSoundPlayer.Play(WorkshopCue.Done); break;
                case BoardEffect.Beep: where=Meter.Display.position; PlayBeep(); break;
                default: return;
            }
            ShowOwnResult(effect);
            EffectPlayed?.Invoke(effect,where);
        }
        static BoardPoint? PointFromNode(string node)
        {
            foreach(BoardPoint point in System.Enum.GetValues(typeof(BoardPoint))) if(WiringBoard.NodeId(point)==node || point.ToString()==node) return point;
            return null;
        }

        // ---------------------------------------------------------------- recorded actions
        bool Act(TrainingAction action,string target,string value="")
        {
            bool accepted=session.BoardAct(action,target,value);
            if(dirty) RefreshState();
            return accepted;
        }
        /// <summary>Touching a terminal with a tool. On a live board this is the shock itself.</summary>
        bool Touch(BoardTool tool,BoardPoint point)
        {
            bool safe=Act(TrainingAction.BoardWork,BoardAssessment.Work(tool,point));
            if(!safe && !HideMistakes) Say(session.IsScoredBoard ? "Zap! That terminal is live.":OnHouse ? "Zap! The wires are live. "+BreakerOffLine:"Zap! The board is live. Breaker OFF first.",Tone.Bad,point);
            return safe;
        }
        public bool ToggleBreaker()
        {
            if(session.IsBasicsMission) { Refuse("The breaker stays OFF in Tool basics.",Fixture.BreakerPosition); return false; }
            var board=state.Board;
            string value=board.BreakerState==BreakerState.On ? "off":board.BreakerState==BreakerState.Tripped ? "off":"on";
            bool accepted=Act(TrainingAction.BoardBreaker,"breaker",value);
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Switch:WorkshopCue.Error);
            PlayClack();
            if(!accepted && value=="on" && board.LockedOut) Say("Your lock and tag are on it. Take them off first.",Tone.Warn,Fixture.BreakerPosition);
            else if(!accepted && board.BreakerState==BreakerState.Tripped) Say("A tripped breaker must go fully OFF first.",Tone.Warn,Fixture.BreakerPosition);
            else if(accepted && state.Board.BreakerState!=BreakerState.Tripped) Say(value=="on" ? "Breaker ON":"Breaker OFF",Tone.Plain,Fixture.BreakerPosition);
            AfterCircuitChange();
            return accepted;
        }
        public bool ToggleSwitch()
        {
            if(session.IsBasicsMission) { Refuse("Leave the switch ON for the circuit test.",Board.SwitchPosition); return false; }
            bool on=!state.Board.SwitchOn;
            bool accepted=Act(TrainingAction.BoardSwitch,"switch",on ? "on":"off");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Switch:WorkshopCue.Error);
            if(accepted && state.Board.BreakerState!=BreakerState.Tripped) Say(on ? "Switch ON":"Switch OFF",Tone.Plain,OnFactory ? houseFixture.SwitchPosition:Board.SwitchPosition);
            AfterCircuitChange();
            return accepted;
        }
        /// <summary>Reading the meter again after the circuit changed is part of the same check.</summary>
        void AfterCircuitChange() { if(BlackProbe!=null && RedProbe!=null && MeterMode!=MeterMode.Off) RecordMeasurement(); }
        public bool Strip(BoardPoint point,float pull)
        {
            if(!Touch(BoardTool.Stripper,point)) return false;
            return CutStrip(point,Mathf.Clamp(pull,WiringBoard.MinimumStripPull,1));
        }
        public bool Hook(BoardPoint point,bool clockwise)
        {
            if(!Touch(BoardTool.Pliers,point)) return false;
            return SeatHook(point,clockwise);
        }
        /// <summary>Location 2: hooks wire end <paramref name="tail"/> onto <paramref name="screw"/>.</summary>
        public bool HookOnto(BoardPoint tail,BoardPoint screw,bool clockwise)
        {
            if(!Touch(BoardTool.Pliers,tail)) return false;
            return SeatHook(tail,clockwise,screw);
        }
        public bool Turn(BoardPoint point,bool tighten)
        {
            if(!Touch(BoardTool.Screwdriver,point)) return false;
            return TurnScrew(point,tighten);
        }
        public bool Unhook(BoardPoint point)
        {
            if(!Touch(BoardTool.Pliers,point)) return false;
            var end=EndAt(point);
            bool accepted=Act(TrainingAction.BoardRemove,end.ToString());
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Grip:WorkshopCue.Error);
            if(accepted) Say("Unhooked",Tone.Plain,point);
            else if(state.Board.Tight(state.Board.End(end).Terminal)) Say("The screw is still tight. Loosen it first.",Tone.Warn,point);
            return accepted;
        }
        public bool Inspect(BoardPoint point) => Act(TrainingAction.BoardInspect,point.ToString());
        /// <summary>A boss fight: a mistake pops up no bubble, only what the learner would see and hear (the sparks, the bang, the breaker).</summary>
        bool HideMistakes => session!=null && session.IsScoredBoard && BoardAssessment.HidesMistakes(session.MissionId);
        /// <summary>The pliers pulled a loose hook off its screw (already touching it).</summary>
        bool PullOff(BoardPoint point)
        {
            bool accepted=Act(TrainingAction.BoardRemove,EndAt(point).ToString());
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Grip:WorkshopCue.Error);
            if(accepted) Say("Unhooked",Tone.Plain,point);
            return accepted;
        }

        /// <summary>Records the cut and confirms the length. The recorded pull is what the bubble reports.</summary>
        bool CutStrip(BoardPoint point,float pull)
        {
            bool coach=Guided;
            float recorded=Mathf.Round(pull*100)/100;
            bool accepted=Act(TrainingAction.BoardStrip,point.ToString(),recorded.ToString("0.00",CultureInfo.InvariantCulture));
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Done:WorkshopCue.Error);
            if(!accepted) return false;
            string length=Centimetres(recorded);
            bool tooLong=recorded>WiringBoard.LongStripPull;
            if(!coach) Say("Stripped "+length,Tone.Plain,point);
            else if(tooLong) Say("Stripped "+length+" · too much bare copper",Tone.Warn,point);
            else Say("✓ Stripped "+length,Tone.Good,point);
            return true;
        }
        bool SeatHook(BoardPoint point,bool clockwise,BoardPoint? onto=null)
        {
            bool coach=Guided;
            bool accepted=Act(TrainingAction.BoardSeat,point.ToString(),onto!=null ? BoardAssessment.Seat(onto.Value,clockwise):clockwise ? "cw":"ccw");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Seat:WorkshopCue.Error);
            if(onto!=null) { if(accepted) Carried=null; point=onto.Value; }
            if(accepted) {
                if(!coach) Say("Hooked",Tone.Plain,point);
                else if(clockwise) Say("✓ Hooked clockwise",Tone.Good,point);
                else Say("Hooked counter-clockwise. Tightening will push it out.",Tone.Warn,point);
            }
            return accepted;
        }
        bool TurnScrew(BoardPoint point,bool tighten)
        {
            bool coach=Guided;
            bool accepted=Act(TrainingAction.BoardTurn,point.ToString(),tighten ? "tighten":"loosen");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Done:WorkshopCue.Error);
            if(!accepted) return false;
            var end=state.Board.End(EndAt(point));
            if(!tighten) Say("Loosened",Tone.Plain,point);
            else if(!coach) Say("Tightened",Tone.Plain,point);
            else if(end.Seated && end.Wrap==WireWrap.CounterClockwise) Say("Tightened, but the hook was pushed out.",Tone.Warn,point);
            else if(end.Seated && end.Strip==StripLength.Long) Say("Tightened, but bare copper sticks out.",Tone.Warn,point);
            else Say("✓ Tightened",Tone.Good,point);
            return true;
        }
        static string Centimetres(float pull) => (pull*WiringBoard.StripCentimetresPerPull).ToString("0.0",CultureInfo.InvariantCulture)+" cm";

        public void SetMeterMode(MeterMode mode)
        {
            if(mode==MeterMode) return;
            SwitchClampMode(MeterMode,mode);
            MeterMode=mode; Meter.SetMode(mode); WorkshopSoundPlayer.Play(WorkshopCue.Select);
            UpdateMeterReading();
            // The reading counts once the dial rests, so turning past Ω on a live board is not a measurement.
            measureAt=BlackProbe!=null && RedProbe!=null && mode!=MeterMode.Off ? Time.unscaledTime+.6f:-1;
        }
        public void PlaceProbe(bool red,BoardPoint point)
        {
            if(red) RedProbe=point; else BlackProbe=point;
            var at=Fixture.TerminalPosition(point); var approach=Fixture.ProbeApproach(point);
            Meter.PlaceProbe(red,at+approach*.003f,(view.transform.position-at).normalized+(red ? view.transform.right:-view.transform.right)*.35f,approach);
            WorkshopSoundPlayer.Play(WorkshopCue.Clip);
            UpdateMeterReading();
            if(BlackProbe!=null && RedProbe!=null && MeterMode!=MeterMode.Off) RecordMeasurement();
        }
        void RecordMeasurement()
        {
            measureAt=-1;
            bool basicsTest=session.IsBasicsMission && session.Stage==TrainingStage.BasicsPractice && session.BasicsLesson.Tool==BoardTool.Meter;
            var at=RedProbe.Value;
            Act(TrainingAction.BoardMeasure,BoardAssessment.Pair(BlackProbe.Value,RedProbe.Value),MeterMode.ToString());
            UpdateMeterReading();
            if(basicsTest && session.Stage==TrainingStage.IntroductionComplete) Say("✓ "+MeterDisplay+" Ω: the lamp. The circuit is complete.",Tone.Good,at);
        }
        void ResetMeter()
        {
            BlackProbe=null; RedProbe=null; MeterMode=MeterMode.Off; nextProbeRed=false; measureAt=-1;
            if(Meter!=null) { Meter.SetMode(MeterMode.Off); Meter.RestProbes(); Meter.Show("",false); }
            MeterDisplay="";
        }
        void UpdateMeterReading()
        {
            if(Meter==null || state==null) return;
            var board=overrideBoard ?? state.Board;
            var reading=board.Measure(MeterMode,BlackProbe,RedProbe);
            MeterDisplay=MeterMode==MeterMode.Off ? "":reading.Display;
            Meter.Show(MeterDisplay,reading.Beep && BlackProbe!=null && RedProbe!=null);
        }
        /// <summary>Shows a scripted meter reading during a cinematic.</summary>
        public void ShowMeter(MeterMode mode,BoardPoint? black,BoardPoint? red,WiringBoard board)
        {
            MeterMode=mode; Meter.SetMode(mode); BlackProbe=black; RedProbe=red; measureAt=-1;
            if(mode==MeterMode.Amps && black!=null && black==red && HasClamp) {
                // The guide's clamp round one conductor.
                Meter.RestProbes(); ShowClamp(black.Value);
                var clamp=board.Measure(mode,black,red); MeterDisplay=clamp.Display; Meter.Show(MeterDisplay,false);
                return;
            }
            if(black!=null) { var at=Fixture.TerminalPosition(black.Value); var approach=Fixture.ProbeApproach(black.Value); Meter.PlaceProbe(false,at+approach*.003f,(view.transform.position-at).normalized-view.transform.right*.35f,approach); } else Meter.RestProbe(false);
            if(red!=null) { var at=Fixture.TerminalPosition(red.Value); var approach=Fixture.ProbeApproach(red.Value); Meter.PlaceProbe(true,at+approach*.003f,(view.transform.position-at).normalized+view.transform.right*.35f,approach); } else Meter.RestProbe(true);
            var reading=board.Measure(mode,black,red); MeterDisplay=mode==MeterMode.Off ? "":reading.Display; Meter.Show(MeterDisplay,reading.Beep);
        }
        public void ResetPresentation() { ResetMeter(); SelectTool(-1); HeldBreaker=0; Zone=BoardZone.Overview; Inspecting=null; CancelGesture(); HideBubble(); HideCurrent(); ResetExplanationProps(); }
        /// <summary>Frames a zone; a pending move to the guide's next step gives way to it.</summary>
        public void Focus(BoardZone zone) { heldZone=null; Zone=zone; }
        public Vector3 ZonePoint(BoardZone zone) => ZoneCentre(zone);

        // ---------------------------------------------------------------- tools
        public void SelectTool(int tool)
        {
            if(tool<-1 || tool>3) return;
            if(tool==SelectedTool) return;
            CancelGesture();
            // A close look stays open when a tool is picked up: the work is done right there.
            if(SelectedTool==(int)BoardTool.Meter && tool!=(int)BoardTool.Meter) { BlackProbe=null; RedProbe=null; nextProbeRed=false; measureAt=-1; Meter.RestProbes(); UpdateMeterReading(); }
            SelectedTool=tool;
            if(tool>=0) WorkshopSoundPlayer.Play(WorkshopCue.Select);
            PlaceToolsAtRest();
        }
        void PlaceToolsAtRest()
        {
            for(int i=0;i<tools.Length;i++) {
                if(i==(int)BoardTool.Meter) { tools[i].gameObject.SetActive(false); continue; }
                tools[i].gameObject.SetActive(true);
                if(i!=SelectedTool) { tools[i].transform.localScale=toolScale[i]; tools[i].transform.SetPositionAndRotation(toolRest[i],toolRestRotation[i]); jaws[i]?.SetGrip(0); }
            }
        }
        Bounds BoundsOf(int index)
        {
            var meshes=toolRenderers[index]; var bounds=meshes[0].bounds;
            for(int i=1;i<meshes.Length;i++) bounds.Encapsulate(meshes[i].bounds); return bounds;
        }
        /// <summary>Bounds of a tool's meshes in its own frame (its long axis is +Y, the working tip at the bottom), measured once.</summary>
        Bounds[] localBounds;
        Bounds LocalBounds(int index)
        {
            localBounds??=new Bounds[tools.Length];
            if(localBounds[index].size!=Vector3.zero) return localBounds[index];
            var t=tools[index].transform; bool any=false; var bounds=new Bounds();
            foreach(var filter in tools[index].GetComponentsInChildren<MeshFilter>(true)) {
                if(filter.sharedMesh==null) continue;
                var local=filter.sharedMesh.bounds;
                for(int c=0;c<8;c++) {
                    var corner=t.InverseTransformPoint(filter.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3((c&1)==0 ? -1:1,(c&2)==0 ? -1:1,(c&4)==0 ? -1:1))));
                    if(!any) { bounds=new Bounds(corner,Vector3.zero); any=true; } else bounds.Encapsulate(corner);
                }
            }
            return localBounds[index]=bounds;
        }
        /// <summary>World bounds from the meshes themselves, valid even while a tool is hidden.</summary>
        Bounds SceneBounds(int index)
        {
            bool any=false; var bounds=new Bounds();
            foreach(var filter in tools[index].GetComponentsInChildren<MeshFilter>(true)) {
                if(filter.sharedMesh==null) continue;
                var local=filter.sharedMesh.bounds; var matrix=filter.transform.localToWorldMatrix;
                for(int c=0;c<8;c++) {
                    var corner=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3((c&1)==0 ? -1:1,(c&2)==0 ? -1:1,(c&4)==0 ? -1:1)));
                    if(!any) { bounds=new Bounds(corner,Vector3.zero); any=true; } else bounds.Encapsulate(corner);
                }
            }
            return any ? bounds:BoundsOf(index);
        }
        void PresentTools()
        {
            for(int i=0;i<tools.Length;i++) if(i!=(int)BoardTool.Meter && tools[i].gameObject.activeSelf==false) tools[i].gameObject.SetActive(true);
            if(tools.Length>1 && tools[1].gameObject.activeSelf) tools[1].gameObject.SetActive(false);
            // The meter is set down beside the work while it is in use.
            // In the house it always rests on the drop cloth below the work.
            var meterTarget=OnHouse || SelectedTool==(int)BoardTool.Meter || BlackProbe!=null || RedProbe!=null ? MeterWorkPose():(meterRestPosition,meterRestRotation);
            var meterTransform=Meter.transform;
            // In the house the meter is out only while it is in use; it appears at its place at once.
            bool meterOut=!OnHouse || MeterInHand;
            if(Meter.gameObject.activeSelf!=meterOut) {
                Meter.gameObject.SetActive(meterOut);
                if(meterOut) { meterTransform.SetPositionAndRotation(meterTarget.Item1,meterTarget.Item2); Meter.RedrawLeads(); }
            }
            if(OnHouse) meterTransform.SetPositionAndRotation(meterTarget.Item1,meterTarget.Item2);
            else meterTransform.SetPositionAndRotation(Vector3.Lerp(meterTransform.position,meterTarget.Item1,1-Mathf.Exp(-10*Time.unscaledDeltaTime)),
                Quaternion.Slerp(meterTransform.rotation,meterTarget.Item2,1-Mathf.Exp(-10*Time.unscaledDeltaTime)));
            if(SelectedTool<0 || SelectedTool==(int)BoardTool.Meter || CinematicOwned) { heldOffset=Vector3.zero; return; }
            // An outlet's screws are small: the hand tools are shown smaller there so the work stays in view.
            tools[SelectedTool].transform.localScale=toolScale[SelectedTool]*(OnHouse ? HeldScale*(Inspecting!=null ? .42f:.55f):HeldScale);
            // Tools work in the frame of the point they are on: flat on the lamp board, sideways on an outlet's side screw.
            var workPoint=gesture!=Gesture.None ? gesturePoint:HoveredPoint;
            bool mounting=OnHouse && gesture==Gesture.Mount;
            var frame=mounting ? house.WorkWall.rotation:workPoint!=null ? Fixture.WorkFrame(workPoint.Value):OnHouse ? Quaternion.LookRotation(Vector3.up,house.WorkWall.up):Board.transform.rotation;
            // Between actions the tool waits just beside the target, so the screw and the wire end
            // stay in view; it moves onto them when the hand grips. On an outlet it waits out along
            // the screw's own axis, never across the receptacle.
            // In a close look the camera is right at the screw, so the tool waits just off its head to stay in the picture.
            var ready=gesture!=Gesture.None ? Vector3.zero:OnHouse ? (Inspecting!=null ? new Vector3(0,.008f,-.004f):new Vector3(0,.03f,-.012f)):new Vector3(.045f,0,-.032f);
            if(gesture==Gesture.Unhook) ready=new Vector3(0,0,-.018f*gestureValue);
            heldOffset=Vector3.Lerp(heldOffset,ready,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
            Vector3 at=(mounting ? houseFixture.MountScrew(mountOutlet):HoveredPoint!=null ? ToolContact(HoveredPoint.Value):PointerOnBoard())+frame*heldOffset;
            var up=frame*Vector3.up;
            float lift=gesture!=Gesture.None ? 0:.02f;
            // Held tools reach in from the right with the handle raised, so only the working
            // tip sits over the terminal and the close-up stays readable.
            var reach=Quaternion.Euler(0,0,16)*Quaternion.Euler(0,-90,0);
            if(SelectedTool==(int)BoardTool.Screwdriver) {
                float turn=gesture==Gesture.Turn || gesture==Gesture.Mount ? gestureValue:0;
                // On the outlet the handle leans out toward the player, so it can never pass into the receptacle or the wall.
                // In a close look the handle swings down and aside, so the screw head stays in sight.
                var tilt=OnHouse ? Quaternion.FromToRotation(up,(up+(view.transform.position-at).normalized*.30f+view.transform.right*.55f-view.transform.up*.45f).normalized)
                    :frame*Quaternion.Euler(16,0,-26)*Quaternion.Inverse(frame);
                PoseHeld(0,frame*Quaternion.Euler(0,180+turn,0),tilt,at+up*(lift+.002f),true);
            } else if(SelectedTool==(int)BoardTool.Pliers) {
                jaws[2]?.SetGrip(gesture==Gesture.Hook || gesture==Gesture.Unhook || Carried!=null ? .9f:.15f);
                PoseHeld(2,frame*Quaternion.Euler(-90,180,0),frame*reach*Quaternion.Inverse(frame),at+up*(lift+.004f),false);
            } else {
                jaws[3]?.SetGrip(gesture==Gesture.Strip ? .9f:.1f);
                // The stripper model's jaws face +x in its lesson pose, so it turns half round instead.
                float pulled=gesture==Gesture.Strip ? gestureValue*WiringBoard.StripCentimetresPerPull*.01f:0;
                PoseHeld(3,frame*Quaternion.Euler(0,0,-90),frame*Quaternion.Euler(0,0,16)*Quaternion.Euler(0,180,0)*Quaternion.Inverse(frame),at+up*(lift+.004f)+frame*Vector3.forward*pulled,false);
            }
        }
        void PoseHeld(int index,Quaternion basePose,Quaternion tilt,Vector3 contact,bool upright)
        {
            var t=tools[index].transform;
            t.rotation=basePose;
            // The working tip in the tool's own frame: on a wall the tool lies sideways, so the lowest
            // point in the world would be its side, not its tip.
            Vector3 localTip;
            if(jaws[index]!=null) localTip=t.InverseTransformPoint(jaws[index].Tip.position);
            else { var b=LocalBounds(index); localTip=upright ? new Vector3(b.center.x,b.min.y,b.center.z):new Vector3(b.center.x,b.center.y,b.max.z); }
            t.rotation=tilt*basePose;
            t.position+=contact-t.TransformPoint(localTip);
        }
        Vector3 ToolContact(BoardPoint point)
        {
            // A screw (an outlet's, the box's green screw, a fitting's) or bare metal: at its head. A wire end where it lies.
            if(WiringBoard.IsOutletScrew(point) || state!=null && !state.Board.HasEnd(point)) return Fixture.TerminalPosition(point);
            var end=state?.Board.End(point);
            return end!=null && !end.Seated ? Fixture.WireEndPosition(point):Fixture.TerminalPosition(point);
        }
        (Vector3,Quaternion) MeterWorkPose()
        {
            if(OnHouse) {
                // In the house the meter is held in the other hand, just below and left of the view,
                // its face to the player; the close-up on screen shows it, the leads rise into view.
                var eye=view.transform;
                // Held low, below the picture: its leads rise into view from the bottom at a natural size.
                return (eye.position+eye.forward*.45f-eye.right*.18f-eye.up*.42f,Quaternion.LookRotation(eye.up,-eye.forward));
            }
            // Set down right beside the device being worked on, display toward the viewer.
            // It stays beside the terminals its probes are on, not wherever the camera went.
            var zone=BlackProbe!=null ? ZoneOf(BlackProbe.Value):RedProbe!=null ? ZoneOf(RedProbe.Value)
                :Zone==BoardZone.Overview || Zone==BoardZone.Panel ? BoardZone.Supply:Zone;
            var focus=ZoneCentre(zone); float side=zone==BoardZone.Supply ? .16f:-.17f;
            return (new Vector3(focus.x+side,Board.PlywoodBounds.max.y,focus.z+.02f),Quaternion.Euler(0,side>0 ? -10:10,0));
        }
    }
}
