namespace CircuiTrain.Training
{
    /// <summary>
    /// The WATCH demonstrations wait for the learner: each line stays up, its part played, until Next,
    /// so a slow reader is never left behind. Next lights up once that part has played, so it never
    /// skips anything; the demonstration's clock stands still while it waits.
    /// </summary>
    public sealed partial class MainWorkshopExperience
    {
        int demoLineShown=-1, demoLineRead=-1;
        bool demoWaiting;
        /// <summary>A demonstration has played its line and waits for Next.</summary>
        public bool DemoWaitingForNext => demoWaiting && session.Stage==TrainingStage.BoardDemonstration;

        void ResetDemoReading() { demoLineShown=-1; demoLineRead=-1; demoWaiting=false; }
        /// <summary>A demonstration's beat, once, when its time has come and the line before it has been read.</summary>
        bool ReadBeat(ref int beat,int index,float at,float elapsed)
        {
            if(beat>=index || elapsed<at) return false;
            if(index>0 && demoLineRead<demoLineShown) { WaitForNext(); return false; }
            beat=index; demoLineShown=index; demoWaiting=false; dirty=true; return true;
        }
        /// <summary>The demonstration's end, once its time has come and its last line has been read.</summary>
        bool ReadEnd(float at,float elapsed)
        {
            if(elapsed<at) return false;
            if(demoLineRead<demoLineShown) { WaitForNext(); return false; }
            return true;
        }
        void WaitForNext() { if(demoWaiting) return; demoWaiting=true; dirty=true; }
        /// <summary>A demonstration's clock stands still while the menu is open or it waits for Next.</summary>
        bool DemoHeld => menuOpen || session.Paused || demoWaiting;
        /// <summary>Next under a demonstration's line: lit once the line's part has played.</summary>
        void DemoNext()
        {
            Button("Next",()=> { demoLineRead=demoLineShown; demoWaiting=false; dirty=true; }).interactable=demoWaiting;
        }
    }
}
