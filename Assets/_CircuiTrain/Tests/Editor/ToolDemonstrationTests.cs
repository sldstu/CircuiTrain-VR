using NUnit.Framework;
using CircuiTrain.Training;

namespace CircuiTrain.Tests
{
    public sealed class ToolDemonstrationTests
    {
        [TestCase(0,0,0)] [TestCase(2,1,0)] [TestCase(4,2,0)] [TestCase(5,2,.5f)] [TestCase(6,3,1)] [TestCase(30,3,1)]
        public void TimelineHasReadableStepsAndClampedPlacement(float seconds,int step,float placement)
        {
            var demo=new ToolDemonstration(); demo.Advance(seconds);
            Assert.AreEqual(step,demo.Step); Assert.AreEqual(placement,demo.Placement);
            Assert.LessOrEqual(demo.Seconds,ToolDemonstration.Duration);
        }
        [Test] public void PausingAndReplayNeverAdvanceAnAssessment()
        {
            var demo=new ToolDemonstration(); demo.Advance(3); demo.SetPaused(true); demo.Advance(10);
            Assert.AreEqual(3,demo.Seconds); demo.SetPaused(false); demo.Advance(20); Assert.IsTrue(demo.Complete);
            demo.Restart(); Assert.AreEqual(0,demo.Seconds); Assert.IsFalse(demo.Complete); Assert.IsFalse(demo.Paused);
        }
        [Test] public void InvalidTimeIsIgnored()
        {
            var demo=new ToolDemonstration(); demo.Advance(float.NaN); demo.Advance(float.PositiveInfinity); demo.Advance(-1);
            Assert.AreEqual(0,demo.Seconds);
        }
    }
}
