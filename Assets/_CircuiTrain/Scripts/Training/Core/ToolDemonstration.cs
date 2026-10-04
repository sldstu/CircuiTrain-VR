using System;

namespace CircuiTrain.Training
{
    /// <summary>Presentation-only timeline. It cannot submit actions or complete learner practice.</summary>
    public sealed class ToolDemonstration
    {
        public const float Duration = 8;
        public float Seconds { get; private set; }
        public bool Paused { get; private set; }
        public int Step => Seconds < 2 ? 0 : Seconds < 4 ? 1 : Seconds < 6 ? 2 : 3;
        public float Placement => Math.Clamp((Seconds - 4) / 2, 0, 1);
        public bool Complete => Seconds >= Duration;
        public string Caption => new[] {
            "1 / 4  Read the job and inspect the tool label.",
            "2 / 4  Choose the tool that matches the purpose.",
            "3 / 4  Confirm placement in the job slot.",
            "4 / 4  Review the placement. Then try it yourself."
        }[Step];
        public void Advance(float seconds)
        {
            if (!Paused && !float.IsNaN(seconds) && !float.IsInfinity(seconds) && seconds > 0)
                Seconds = Math.Min(Duration, Seconds + seconds);
        }
        public void SetPaused(bool value) => Paused = value;
        public void Restart() { Seconds = 0; Paused = false; }
    }
}
