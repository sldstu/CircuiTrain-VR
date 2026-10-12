using System.Linq;
using CircuiTrain.Training;
using NUnit.Framework;

namespace CircuiTrain.Tests
{
    /// <summary>
    /// Where the current goes, as the game draws it: the same graph that scores the board decides the
    /// path, its direction, a short, a shock through a person, and what is live with nothing flowing.
    /// </summary>
    public sealed class CurrentFlowTests
    {
        static bool Forward(CurrentPath path,string edge) => path.Edges.Single(e=>e.edge.Id==edge).forward;

        [Test] public void ALitLampCarriesCurrentOutOnRedThroughTheLampAndBackOnWhite()
        {
            var path=CurrentFlow.Of(WiringBoard.Completed().Power(BreakerState.On,true));
            Assert.IsTrue(path.Flowing && !path.Short && !path.ThroughPerson);
            foreach(var edge in new[]{"cb-out","wire-Red","switch-contacts","wire-Yellow","lamp-centre","lamp-shell","wire-White","cb-neutral"})
                Assert.IsTrue(path.Carries(edge),edge);
            Assert.IsTrue(Forward(path,"wire-Red"),"From the supply's L terminal to the switch");
            Assert.IsTrue(Forward(path,"wire-White"),"From the lamp back to the supply's N terminal");
            Assert.AreEqual("cb-line",path.Edges.First().edge.Id); Assert.AreEqual("cb-neutral",path.Edges.Last().edge.Id);
        }

        [Test] public void AnOpenSwitchStopsTheCurrentButTheRedWireStaysLive()
        {
            var path=CurrentFlow.Of(WiringBoard.Completed().Power(BreakerState.On,false));
            Assert.IsFalse(path.Flowing);
            Assert.IsTrue(path.LiveNodes.Contains(WiringBoard.NodeId(BoardPoint.SwIn)),"Up to the switch is still live");
            Assert.IsFalse(path.LiveNodes.Contains(WiringBoard.NodeId(BoardPoint.SwOut)),"Past the open switch is not");
        }

        [Test] public void WithTheBreakerOffNothingFlowsAndNothingIsLive()
        {
            var off=CurrentFlow.Of(WiringBoard.Completed().Power(BreakerState.Off,true));
            Assert.IsFalse(off.Flowing); Assert.IsEmpty(off.LiveNodes);
            Assert.IsFalse(CurrentFlow.Of(WiringBoard.Completed().Power(BreakerState.Tripped,true)).Flowing);
        }

        [Test] public void AShortTakesTheBareCopperAndSkipsTheLamp()
        {
            var path=CurrentFlow.Of(WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true).Power(BreakerState.On,true));
            Assert.IsTrue(path.Flowing && path.Short);
            Assert.IsTrue(path.Edges.Any(e=>e.edge.Id.StartsWith("bare-copper-")),"Through the stray copper");
            Assert.IsFalse(path.Carries("lamp-centre") || path.Carries("lamp-shell"),"Not through the lamp");
        }

        [Test] public void AFanOnAGoodOutletTakesLineInAtTheNarrowSlotAndNeutralBack()
        {
            var board=WiringBoard.Completed(BoardLayout.Outlet).Power(BreakerState.On,false);
            var path=CurrentFlow.Of(board,new PluggedAppliance());
            Assert.IsTrue(path.Flowing && !path.Short);
            Assert.IsTrue(path.Carries("run-ALine") && path.Carries("landed-ALine") && Forward(path,"cord-L"),"Line in at the brass screw and the narrow slot");
            Assert.IsTrue(Forward(path,"cord-N") && path.Carries("landed-ANeutral"),"Back out at the wide slot and the silver screw");
            Assert.IsFalse(path.Carries("cord-G") || path.Carries("run-AGround"),"The green ground carries nothing");
            var off=CurrentFlow.Of(board,new PluggedAppliance {SwitchOn=false});
            Assert.IsFalse(off.Flowing); Assert.IsFalse(off.LiveNodes.Contains(CurrentFlow.Appliance),"Switched off at its own switch: the motor is dead");
        }

        [Test] public void ReversedPolarityStillRunsTheFanButLeavesItLiveWhenSwitchedOff()
        {
            var board=BoardScenarios.Start(BoardScenario.Revvy);
            var on=CurrentFlow.Of(board,new PluggedAppliance {Outlet='A'});
            Assert.IsTrue(on.Flowing && !on.Short,"It still works");
            Assert.IsFalse(Forward(on,"cord-N"),"Line comes in through the wide slot");
            var off=CurrentFlow.Of(board,new PluggedAppliance {Outlet='A',SwitchOn=false});
            Assert.IsFalse(off.Flowing);
            Assert.IsTrue(off.LiveNodes.Contains(CurrentFlow.Appliance),"Its switch cut the neutral side: the motor stays live");
            var cleaning=CurrentFlow.Of(board,new PluggedAppliance {Outlet='A',SwitchOn=false,Touch=TouchPoint.ApplianceMotor});
            Assert.IsTrue(cleaning.Flowing && cleaning.ThroughPerson,"Cleaning the switched-off fan shocks");
        }

        [Test] public void ALiveGroundMakesTheMetalCaseLiveAndAHandOnItCarriesTheCurrent()
        {
            var board=BoardScenarios.Start(BoardScenario.Revvy);
            var fan=CurrentFlow.Of(board,new PluggedAppliance {Outlet='B'});
            Assert.IsFalse(fan.Flowing,"The fan will not run: its slots are ground and neutral");
            Assert.IsTrue(fan.LiveNodes.Contains(CurrentFlow.ApplianceCase),"But its metal case is live");
            var hand=CurrentFlow.Of(board,new PluggedAppliance {Outlet='B',Touch=TouchPoint.ApplianceCase});
            Assert.IsTrue(hand.Flowing && hand.ThroughPerson && hand.Carries("cord-G") && hand.Carries("feet"),"Through the hand to the floor");
        }

        [Test] public void AGroundTurnsAFaultIntoATripInsteadOfAShock()
        {
            var grounded=WiringBoard.Completed(BoardLayout.Outlet).Power(BreakerState.On,false);
            var fault=CurrentFlow.Of(grounded,new PluggedAppliance {CaseFault=true,Touch=TouchPoint.ApplianceCase});
            Assert.IsTrue(fault.Short && !fault.ThroughPerson,"The ground wire takes it: a short, so the breaker trips");
            Assert.IsTrue(fault.Carries("cord-G") && fault.Carries("run-AGround"));
            var noGround=WiringBoard.Completed(BoardLayout.Outlet).Unprepared(BoardPoint.AGround).Power(BreakerState.On,false);
            var unsafeCase=CurrentFlow.Of(noGround,new PluggedAppliance {CaseFault=true});
            Assert.IsTrue(unsafeCase.LiveNodes.Contains(CurrentFlow.ApplianceCase) && !unsafeCase.Short,"With no ground the case just stays live");
            var shock=CurrentFlow.Of(noGround,new PluggedAppliance {CaseFault=true,Touch=TouchPoint.ApplianceCase});
            Assert.IsTrue(shock.ThroughPerson && !shock.Short,"Until someone touches it");
        }
    }
}
