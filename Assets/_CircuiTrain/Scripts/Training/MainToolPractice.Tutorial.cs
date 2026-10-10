using System;
using UnityEngine;
using CircuiTrain.UI.Audio;

namespace CircuiTrain.Training
{
    public sealed partial class MainToolPractice
    {
        public const float IntroductionSeconds=5;
        public static readonly string[] LessonNames={"Insulated screwdriver","Multimeter","Lineman's pliers","Wire stripper"};
        public static readonly string[] Explanation={
            "Its tip turns screw heads to tighten a terminal and secure the wire.",
            "Its black and red clips check the two contacts on this disconnected trainer.",
            "Its jaws grip and carry a wire into a terminal. Pliers hold the wire in place.",
            "It removes the plastic insulation so the exposed copper can connect to a terminal."
        };
        public static readonly string[] LessonOutcome={"Both screws are tight.","Both trainer contacts checked.","Wire seated in the terminal.","Insulation removed. Copper exposed."};

        enum DemoKind { Select, Move, Action, Turn, Outcome }
        readonly struct DemoBeat
        {
            public readonly DemoKind Kind;
            public readonly string Cue,Controls;
            public readonly float Seconds,X,Y;
            public readonly ToolPracticeAction Action;
            public DemoBeat(DemoKind kind,string cue,string controls,float seconds,ToolPracticeAction action=ToolPracticeAction.BeginControl,float x=0,float y=0)
            { Kind=kind; Cue=cue; Controls=controls; Seconds=seconds; Action=action; X=x; Y=y; }
        }
        const string SelectControl="CHOOSE · arrows / D-pad / stick     CONFIRM · click / Enter / A";
        const string MoveControl="MOVE · mouse / WASD / left stick";
        const string ConfirmControl="CONFIRM · left click / Enter / A";
        const string HoldControl="GRIP · hold right mouse / RT";
        const string HeldMoveControl="KEEP GRIPPING · right mouse / RT     MOVE · mouse / WASD / stick";
        const string HeldConfirmControl="KEEP GRIPPING · right mouse / RT     LOCK · left click / Enter / A";
        static readonly DemoBeat[][] DemoBeats={
            new[]{
                new DemoBeat(DemoKind.Select,"Choose the screwdriver in the rack, then confirm.",SelectControl,2.2f),
                new DemoBeat(DemoKind.Move,"Move its tip onto the highlighted screw.",MoveControl,2),
                new DemoBeat(DemoKind.Action,"Confirm to lock the tip into the screw head.",ConfirmControl,1.6f,ToolPracticeAction.LockTarget),
                new DemoBeat(DemoKind.Turn,"Turn clockwise: ← ↑ → ↓. Repeat to tighten.","TURN · arrows / rotate left stick clockwise",5.8f),
                new DemoBeat(DemoKind.Move,"That screw is tight. Move onto the next screw.",MoveControl,2,x:.65f),
                new DemoBeat(DemoKind.Action,"Confirm to lock onto this screw.",ConfirmControl,1.6f,ToolPracticeAction.LockTarget),
                new DemoBeat(DemoKind.Turn,"Repeat the clockwise movement to tighten it.","TURN · arrows / rotate left stick clockwise",5.8f),
                new DemoBeat(DemoKind.Outcome,LessonOutcome[0],"CANCEL TOOL ANYTIME · Esc / B",2)
            },
            new[]{
                new DemoBeat(DemoKind.Select,"Choose the multimeter in the rack, then confirm.",SelectControl,2.2f),
                new DemoBeat(DemoKind.Action,"Choose Black clip, then confirm.","CHOOSE · arrows / D-pad     CONFIRM · click / Enter / A",1.8f,ToolPracticeAction.ChooseBlackClip),
                new DemoBeat(DemoKind.Move,"Move the black clip onto the black contact.",MoveControl,2),
                new DemoBeat(DemoKind.Action,"Confirm to attach the black clip.",ConfirmControl,1.6f,ToolPracticeAction.AttachClip),
                new DemoBeat(DemoKind.Action,"Choose Red clip, then confirm.","CHOOSE · arrows / D-pad     CONFIRM · click / Enter / A",1.8f,ToolPracticeAction.ChooseRedClip),
                new DemoBeat(DemoKind.Move,"Move the red clip onto the red contact.",MoveControl,2,x:.65f),
                new DemoBeat(DemoKind.Action,"Confirm to attach the red clip.",ConfirmControl,1.6f,ToolPracticeAction.AttachClip),
                new DemoBeat(DemoKind.Action,"Choose Meter and confirm to check both contacts.","CHOOSE METER · arrows / D-pad     ACTIVATE · click / Enter / A",2,ToolPracticeAction.ActivateMeter),
                new DemoBeat(DemoKind.Outcome,LessonOutcome[1],"EXIT · choose Exit + confirm, or Esc / B · removes both clips",2)
            },
            new[]{
                new DemoBeat(DemoKind.Select,"Choose the pliers in the rack, then confirm.",SelectControl,2.2f),
                new DemoBeat(DemoKind.Move,"Move the open jaws onto the wire.",MoveControl,2),
                new DemoBeat(DemoKind.Action,"Hold grip to close the jaws around the wire.",HoldControl,1.8f,ToolPracticeAction.GripHold),
                new DemoBeat(DemoKind.Move,"Keep gripping and carry the wire to the highlighted clamp.",HeldMoveControl,2.4f,x:.65f),
                new DemoBeat(DemoKind.Action,"Still gripping, confirm to lock the wire into the clamp.",HeldConfirmControl,1.8f,ToolPracticeAction.LockTarget),
                new DemoBeat(DemoKind.Action,"Now release grip. The wire stays seated.","RELEASE · let go of right mouse / RT",1.6f,ToolPracticeAction.GripRelease),
                new DemoBeat(DemoKind.Outcome,LessonOutcome[2],"CANCEL TOOL ANYTIME · Esc / B",2)
            },
            new[]{
                new DemoBeat(DemoKind.Select,"Choose the wire stripper in the rack, then confirm.",SelectControl,2.2f),
                new DemoBeat(DemoKind.Move,"Move the open jaws onto the marked insulation.",MoveControl,2),
                new DemoBeat(DemoKind.Action,"Hold grip to close the jaws on the insulation.",HoldControl,1.8f,ToolPracticeAction.GripHold),
                new DemoBeat(DemoKind.Move,"Keep gripping and pull along the blue arrow.",HeldMoveControl,2.4f,y:.4f),
                new DemoBeat(DemoKind.Action,"Still gripping, confirm the completed pull.",HeldConfirmControl,1.8f,ToolPracticeAction.LockTarget),
                new DemoBeat(DemoKind.Action,"Release grip to leave the copper exposed.","RELEASE · let go of right mouse / RT",1.6f,ToolPracticeAction.GripRelease),
                new DemoBeat(DemoKind.Outcome,LessonOutcome[3],"CANCEL TOOL ANYTIME · Esc / B",2)
            }
        };
        DemoBeat[] demoBeats;
        int demoBeatIndex,demoQuarter;
        float demoBeatElapsed;
        Vector2 demoMoveStart;
        bool demoApplied,demoFinished;
        string demoControls="";
        public string DemoInstruction => demoBeats==null ? "":demoBeats[Math.Min(demoBeatIndex,demoBeats.Length-1)].Cue;
        public string DemoControls => demoControls;
        public int DemoStep => demoBeatIndex;
        public Bounds IntroducedToolBounds => BoundsOf(Math.Clamp(session.Lesson,0,3));

        void PresentIntroduction()
        {
            int tool=Math.Clamp(session.Lesson,0,3);
            // A flat presentation shows the whole tool, before framing its working end for use.
            tools[tool].transform.rotation=lampRestRotations[tool];
            if(jaws[tool]!=null) jaws[tool].SetGrip(0);
            SetCenter(tool,origin+new Vector3(-.1f,.06f,-.08f));
            meterLeads.Rest();
        }

        void PrepareIntroduction()
        {
            demonstration=new ToolUsePractice(Math.Clamp(session.Lesson,0,3),true);
            demonstration.Select(demonstration.Tool); demonstration.Apply(ToolPracticeAction.BeginControl);
            demoFinished=false; lampFocused=demonstration.Tool;
        }
        public void Replay()
        {
            ResetControlledMeter();
            // Demonstration never sends input to the learner's durable practice state.
            demonstration=new ToolUsePractice(session.Stage==TrainingStage.BridgeDemonstration ? 2:Math.Clamp(session.Lesson,0,3),true);
            demoBeats=session.Stage==TrainingStage.BridgeDemonstration ? BridgeDemoBeats:DemoBeats[demonstration.Tool]; demoFinished=false; demoBeatIndex=0;
            lampFocused=demonstration.Tool; StartDemoBeat();
        }
        void StartDemoBeat()
        {
            demoBeatElapsed=0; demoApplied=false; demoQuarter=-1;
            demoMoveStart=new Vector2(demonstration.X,demonstration.Y);
            demoControls=demoBeats[demoBeatIndex].Controls;
            PresentationChanged?.Invoke();
        }
        void UpdateDemonstration()
        {
            if(demoFinished || demoBeats==null) return;
            var beat=demoBeats[demoBeatIndex]; var p=demonstration;
            // Focus loss suspends Update. Returning cannot skip a cue or its visible motion.
            demoBeatElapsed+=Mathf.Min(Time.unscaledDeltaTime,.15f);
            float elapsed=demoBeatElapsed;
            // The cue precedes its action; the final part of each beat holds the visible result.
            float progress=Mathf.Clamp01((elapsed-.65f)/(beat.Seconds-1));
            if(beat.Kind==DemoKind.Move && elapsed>=.65f) {
                var next=Vector2.Lerp(demoMoveStart,new Vector2(beat.X,beat.Y),progress);
                ApplyDemoMovement(ToolPracticeAction.AimX,next.x-p.X);
                ApplyDemoMovement(ToolPracticeAction.AimY,next.y-p.Y);
            } else if(beat.Kind==DemoKind.Turn && elapsed>=.65f) {
                int quarter=Mathf.Min(8,Mathf.FloorToInt(progress*9));
                if(quarter>demoQuarter) {
                    // Never skip an ordered input on a slow frame.
                    for(int i=demoQuarter+1;i<=quarter;i++) p.Apply((ToolPracticeAction)((int)ToolPracticeAction.RotateLeft+i%4));
                    demoQuarter=quarter;
                    demoControls="TURN · "+new[]{"← LEFT","↑ UP","→ RIGHT","↓ DOWN"}[quarter%4]+" · arrows / clockwise stick";
                    WorkshopSoundPlayer.Play(WorkshopCue.ScrewTurn); PresentationChanged?.Invoke();
                }
            } else if(!demoApplied && elapsed>=.65f) {
                if(beat.Kind==DemoKind.Select) { p.Select(p.Tool); p.Apply(ToolPracticeAction.BeginControl); WorkshopSoundPlayer.Play(WorkshopCue.Select); }
                else if(beat.Kind==DemoKind.Action) {
                    if(beat.Action==ToolPracticeAction.ActivateMeter) { p.Apply(ToolPracticeAction.ChooseMeter); meterFocusedChoice=0; }
                    if(beat.Action==ToolPracticeAction.ChooseBlackClip) meterFocusedChoice=1;
                    if(beat.Action==ToolPracticeAction.ChooseRedClip) meterFocusedChoice=2;
                    if(p.Apply(beat.Action)) PlayDemoAction(beat.Action,p.Tool);
                } else if(beat.Kind==DemoKind.Outcome) WorkshopSoundPlayer.Play(WorkshopCue.Done);
                demoApplied=true; PresentationChanged?.Invoke();
            }
            if(elapsed<beat.Seconds) return;
            if(demoBeatIndex+1<demoBeats.Length) { demoBeatIndex++; StartDemoBeat(); }
            else if(p.Completed) { demoFinished=true; PresentationChanged?.Invoke(); }
        }
        void ApplyDemoMovement(ToolPracticeAction action,float amount)
        {
            for(int i=0;i<22 && Mathf.Abs(amount)>.00001f;i++) {
                float before=demonstration.Progress;
                float delta=Mathf.Clamp(amount,-.1f,.1f);
                if(!demonstration.Apply(action,delta)) break;
                amount-=delta;
                if(demonstration.Tool==3 && demonstration.Progress>before+.00001f) WorkshopSoundPlayer.Play(WorkshopCue.Strip);
            }
        }
        static void PlayDemoAction(ToolPracticeAction action,int tool)
        {
            WorkshopSoundPlayer.Play(action==ToolPracticeAction.LockTarget ? tool==0 ? WorkshopCue.Lock:WorkshopCue.Seat :
                action==ToolPracticeAction.GripHold ? WorkshopCue.Grip : action==ToolPracticeAction.AttachClip ? WorkshopCue.Clip :
                action==ToolPracticeAction.ActivateMeter ? WorkshopCue.Meter : action==ToolPracticeAction.GripRelease ? WorkshopCue.Done:WorkshopCue.Select);
        }
    }
}
