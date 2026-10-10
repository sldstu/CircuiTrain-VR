using System;

namespace CircuiTrain.Training
{
    public enum ToolPracticeAction {
        AimX, AimY, Engage, Operate, Pull, Release, Use, AdvanceUse, CancelUse,
        BeginControl, LockTarget, GripHold, GripRelease, RotateLeft, RotateUp, RotateRight, RotateDown,
        ChooseMeter, ChooseBlackClip, ChooseRedClip, AttachClip, ActivateMeter, CancelSelection
    }

    /// <summary>Deterministic disconnected-board practice, shared by demonstration and player input.</summary>
    public sealed class ToolUsePractice
    {
        public const string LegacyVersion = "hub-tools-hands-on.1", SimpleVersion = "hub-tools-hands-on.2", Version = "hub-tools-hands-on.3";
        public const float Tolerance = .12f;
        public int Tool { get; }
        public bool Selected { get; private set; }
        public float X { get; private set; } = -.45f;
        public float Y { get; private set; } = .30f;
        public bool Engaged { get; private set; }
        public bool Using { get; private set; }
        public float Progress { get; private set; }
        public float Grip { get; private set; }
        public bool Completed { get; private set; }
        public int Phase { get; private set; }
        public bool Controlled { get; private set; }
        public bool Locked { get; private set; }
        public bool PlacedLocked { get; private set; }
        public bool BlackAttached { get; private set; }
        public bool RedAttached { get; private set; }
        public int MeterChoice { get; private set; }
        public int ClockwiseSteps { get; private set; }
        readonly bool repeatDriver;
        int lastDirection=-1;
        public float TargetX => Controlled ? Tool==0 && Phase==1 || Tool==1 && MeterChoice==2 || Tool==2 && Grip>=.8f ? .65f : 0 : Tool==1 && Phase==1 ? .65f : 0;
        public float TargetY => Controlled && Tool==3 && Grip>=.8f ? .4f : 0;
        public float UseTargetX => Tool==2 ? .65f : TargetX;
        public bool CanUse => !Controlled && Selected && !Completed && !Using && Near(X,UseTargetX) && Near(Y,0);
        public bool CanLock => Controlled && Selected && !Completed && !Locked && (Tool==0 ? Aligned : Tool==2 ? Grip>=.8f && Near(X,.65f) && Near(Y,0) : Tool==3 && Grip>=.8f && Progress>=.999f && Near(X,0));
        public bool CanActivateMeter => Controlled && Selected && !Completed && Tool==1 && BlackAttached && RedAttached;
        public bool Aligned => Near(X,TargetX) && Near(Y,0);
        public string Cue {
            get {
                if(Controlled) return ControlledCue;
                if(Completed) return "Done. Choose Next tool when ready.";
                if(!Selected) return "Pick up the tool.";
                if(!Engaged) return Tool==1 && Phase==1 ? "Move to the second marked contact, then engage." : "Move the tool onto the marked target, then engage.";
                if(Tool==0) return Progress>=.999f ? "Fastener turned. Release the tool." : "Turn the screwdriver while its tip stays in the slot.";
                if(Tool==1) return Progress>=.999f ? "Contact held. Release the probe." : "Keep the probe on this marked trainer contact.";
                if(Tool==2) return Grip<.8f ? "Squeeze the pliers around the sample." : "Keep the grip; move the sample to the right-hand guide and release.";
                return Grip<.8f ? "Squeeze the stripper on the marked insulation." : Progress>=.999f ? "Insulation removed. Release the tool." : "Keep the grip; pull along the disconnected sample.";
            }
        }
        string ControlledCue => Completed ? "Done." : !Selected ? "Select the tool." : Tool==0 ? Locked ? "Turn clockwise: Left, Up, Right, Down." : Phase==1 ? "Point at the next screw and lock." : "Point at the screw and lock."
            : Tool==1 ? CanActivateMeter ? "Select the meter to check." : MeterChoice==0 ? "Select and attach each clip." : "Point the clip at its contact and attach."
            : PlacedLocked ? "Release the grip." : Grip<.8f ? "Point at the wire and hold grip."
            : Tool==2 ? "Hold grip, move to the terminal, then lock." : "Hold grip, pull forward, then lock.";
        public ToolUsePractice(int tool,bool repeatDriver=false) { if(tool<0 || tool>3) throw new ArgumentOutOfRangeException(nameof(tool)); Tool=tool; this.repeatDriver=repeatDriver; }
        public ToolUsePractice Copy() => (ToolUsePractice)MemberwiseClone();
        // Focus/pause cancellation never grants the credit associated with a deliberate release.
        public void Cancel() {
            Using=false; Engaged=false; Grip=0;
            if(Controlled) { Selected=false; Locked=false; PlacedLocked=false; BlackAttached=false; RedAttached=false; MeterChoice=0; ClockwiseSteps=0; lastDirection=-1; if(Tool!=0) Phase=0; }
            if(!Completed) Progress=0;
        }
        static bool Near(float a,float b) => Math.Abs(a-b)<=Tolerance;
        public bool Select(int tool) { if(tool!=Tool || Completed) return false; Selected=true; return true; }
        public static bool ValidInput(ToolPracticeAction action,float amount)
        {
            if(!Enum.IsDefined(typeof(ToolPracticeAction),action) || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            bool delta=action==ToolPracticeAction.AimX || action==ToolPracticeAction.AimY || action==ToolPracticeAction.Operate || action==ToolPracticeAction.Pull || action==ToolPracticeAction.AdvanceUse;
            return delta ? Math.Abs(amount)>.000001f && Math.Abs(amount)<=.100001f : amount==0;
        }
        public bool Apply(ToolPracticeAction action,float amount=0)
        {
            if(!Selected || Completed || !ValidInput(action,amount)) return false;
            if(action==ToolPracticeAction.BeginControl) {
                if(Controlled && (Using || Engaged)) return false;
                // A resumed older lesson can be holding a grip or awaiting assisted
                // playback. This recorded mode switch cancels that unfinished work;
                // the new manual operation must still be performed in full.
                if(!Controlled) { Using=false; Engaged=false; Grip=0; Progress=0; Phase=0; ClockwiseSteps=0; lastDirection=-1; }
                Controlled=true; return true;
            }
            if(Controlled) return ApplyControlled(action,amount);
            // The append-only enum preserves the exact meaning of earlier recorded inputs.
            if(action>ToolPracticeAction.CancelUse) return false;
            if(action==ToolPracticeAction.Use) {
                if(!CanUse) return false;
                Using=true; Engaged=true; Grip=0; Progress=0; return true;
            }
            if(action==ToolPracticeAction.CancelUse) { if(!Using) return false; Cancel(); return true; }
            if(action==ToolPracticeAction.AdvanceUse) {
                if(!Using || amount<=0) return false;
                Progress=Math.Clamp(Progress+amount,0,1);
                Grip=Tool>=2 ? Math.Clamp(Progress/.2f,0,1):0;
                if(Progress>=.999f) {
                    Using=false; Engaged=false; Grip=0;
                    if(Tool==1 && Phase==0) { Phase=1; Progress=0; }
                    else { Completed=true; Progress=1; }
                }
                return true;
            }
            if(Using) return false;
            if(action==ToolPracticeAction.AimX || action==ToolPracticeAction.AimY) {
                if(action==ToolPracticeAction.AimX) X=Math.Clamp(X+amount,-1,1); else Y=Math.Clamp(Y+amount,-1,1);
                if(Engaged && !(Tool==2 && Grip>=.8f) && !Aligned) {
                    Engaged=false; Grip=0; if(Tool!=0) Progress=0;
                }
                if(Tool==2 && Engaged && Grip>=.8f) Progress=Math.Clamp(X/.65f,0,1);
                return true;
            }
            if(action==ToolPracticeAction.Engage) {
                if(Engaged || !Aligned) return false;
                Engaged=true; return true;
            }
            if(!Engaged) return false;
            if(action==ToolPracticeAction.Operate) {
                if(Tool!=0 && amount<0) return false;
                if(Tool<2) Progress=Math.Clamp(Progress+amount,0,1);
                else Grip=Math.Clamp(Grip+amount,0,1);
                return true;
            }
            if(action==ToolPracticeAction.Pull) {
                if(Tool!=3 || Grip<.8f || amount<0) return false;
                Progress=Math.Clamp(Progress+amount,0,1); return true;
            }
            if(action!=ToolPracticeAction.Release) return false;
            bool finished=Tool==2 ? Grip>=.8f && Near(X,.65f) && Near(Y,0) : Progress>=.999f;
            Engaged=false; Grip=0;
            if(finished && Tool==1 && Phase==0) { Phase=1; Progress=0; }
            else if(finished) { Completed=true; Progress=1; }
            else if(Tool!=0) Progress=0;
            return true;
        }

        bool ApplyControlled(ToolPracticeAction action,float amount)
        {
            if(action==ToolPracticeAction.CancelSelection) { Cancel(); return true; }
            if(action==ToolPracticeAction.AimX || action==ToolPracticeAction.AimY) {
                if(Locked || PlacedLocked || Tool==1 && MeterChoice==0) return false;
                if(action==ToolPracticeAction.AimX) X=Math.Clamp(X+amount,-1,1); else Y=Math.Clamp(Y+amount,-1,1);
                if(Tool==2 && Grip>=.8f) Progress=Math.Clamp(X/.65f,0,1);
                if(Tool==3 && Grip>=.8f) Progress=Math.Clamp(Y/.4f,0,1);
                return true;
            }
            if(Tool==0) {
                if(action==ToolPracticeAction.LockTarget) {
                    if(!CanLock) return false;
                    Locked=true; Engaged=true; X=TargetX; Y=0; lastDirection=-1; ClockwiseSteps=0; return true;
                }
                int direction=action==ToolPracticeAction.RotateLeft ? 0 : action==ToolPracticeAction.RotateUp ? 1 : action==ToolPracticeAction.RotateRight ? 2 : action==ToolPracticeAction.RotateDown ? 3 : -1;
                if(direction<0 || !Locked) return false;
                if(lastDirection<0) { lastDirection=direction; return true; }
                if(direction!=(lastDirection+1)%4) return false;
                lastDirection=direction; ClockwiseSteps++; Progress=Math.Clamp(ClockwiseSteps*.125f,0,1);
                if(Progress>=.999f) {
                    Locked=false; Engaged=false; lastDirection=-1;
                    if(repeatDriver && Phase==0) { Phase=1; Progress=0; ClockwiseSteps=0; }
                    else Completed=true;
                }
                return true;
            }
            if(Tool==1) {
                if(action==ToolPracticeAction.ChooseMeter || action==ToolPracticeAction.ChooseBlackClip || action==ToolPracticeAction.ChooseRedClip) {
                    MeterChoice=action==ToolPracticeAction.ChooseMeter ? 0 : action==ToolPracticeAction.ChooseBlackClip ? 1 : 2;
                    return true;
                }
                if(action==ToolPracticeAction.AttachClip) {
                    if(MeterChoice==0 || !Aligned || MeterChoice==1 && BlackAttached || MeterChoice==2 && RedAttached) return false;
                    if(MeterChoice==1) BlackAttached=true; else RedAttached=true;
                    Phase=(BlackAttached ? 1:0)+(RedAttached ? 1:0); Progress=Phase*.5f; return true;
                }
                if(action!=ToolPracticeAction.ActivateMeter || MeterChoice!=0 || !CanActivateMeter) return false;
                Completed=true; Progress=1; return true;
            }
            if(action==ToolPracticeAction.GripHold) {
                if(Engaged || PlacedLocked || !Aligned) return false;
                Engaged=true; Grip=1; Progress=0; return true;
            }
            if(action==ToolPracticeAction.LockTarget) {
                if(!CanLock) return false;
                PlacedLocked=true; Locked=true; Progress=1; return true;
            }
            if(action!=ToolPracticeAction.GripRelease || Grip<.8f) return false;
            Engaged=false; Grip=0; Locked=false;
            if(PlacedLocked) { Completed=true; Progress=1; }
            else { Progress=0; X=0; Y=0; }
            return true;
        }

        internal static bool SupportedVersion(string version) => version==Version || version==SimpleVersion || version==LegacyVersion;
        internal static bool ActionInVersion(string version,ToolPracticeAction action) => SupportedVersion(version) && Enum.IsDefined(typeof(ToolPracticeAction),action)
            && (version==Version || version==SimpleVersion && action<=ToolPracticeAction.CancelUse || version==LegacyVersion && action<=ToolPracticeAction.Release);
    }

    public sealed class ToolTeachingProgress
    {
        public int Lesson { get; internal set; }
        public bool Demonstrated { get; internal set; }
        public bool SimpleUse { get; internal set; }
        public bool ManualUse { get; internal set; }
        internal bool[] ManualLessons = new bool[4];
        public bool ManualPrepared => Complete && Array.TrueForAll(ManualLessons,completed=>completed);
        public bool PreparedToolUse => SimpleUse || ManualUse;
        public ToolUsePractice Practice { get; internal set; } = new ToolUsePractice(0,true);
        public bool Complete => Lesson>=4;
        public ToolTeachingProgress Copy() => new ToolTeachingProgress { Lesson=Lesson,Demonstrated=Demonstrated,SimpleUse=SimpleUse,ManualUse=ManualUse,ManualLessons=(bool[])ManualLessons.Clone(),Practice=Practice?.Copy() };
    }
}
