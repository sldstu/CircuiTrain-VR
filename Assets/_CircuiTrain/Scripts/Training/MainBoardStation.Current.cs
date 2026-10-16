using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainBoardStation
    {
        // ---------------------------------------------------------------- the current, shown
        // A teaching x-ray of where the current goes on the board being worked on. Demonstrations
        // show it as they explain; in play it shows only what the learner just did (the lamp they lit,
        // the short they caused). It never replaces the meter: nothing is shown before a test.
        CurrentFlowView currentView;
        WiringBoard currentBoard;
        PluggedAppliance currentAppliance;
        float currentUntil;
        bool currentLive;
        public CurrentFlowView CurrentView { get { EnsureCurrentView(); return currentView; } }
        /// <summary>What the current drawing shows: "none", "flow", "short" or "shock" (for automated checks).</summary>
        public string CurrentState => currentView==null || !currentView.Visible ? "none"
            : currentView.Path.Short ? "short":currentView.Path.ThroughPerson ? "shock":currentView.Path.Flowing ? "flow":"live";
        void EnsureCurrentView()
        {
            if(currentView!=null) return;
            var go=new GameObject("Current, shown"); go.transform.SetParent(root,false);
            currentView=go.AddComponent<CurrentFlowView>(); currentView.ViewCamera=view;
        }
        /// <summary>
        /// Shows where the current goes on <paramref name="board"/> (as wired on the fixture now), with an
        /// optional appliance plugged in, for <paramref name="seconds"/> or until <see cref="HideCurrent"/>.
        /// <paramref name="live"/> also shimmers live conductors that carry nothing.
        /// </summary>
        public void ShowCurrent(WiringBoard board,PluggedAppliance appliance=null,float seconds=0,bool live=true,string[] trace=null,BoxFault box=null)
        {
            EnsureCurrentView();
            currentBoard=board; currentAppliance=appliance; currentLive=live;
            currentUntil=seconds>0 ? Time.unscaledTime+seconds:float.PositiveInfinity;
            currentView.Width=OnHouse ? .0032f:.0038f; currentView.Alpha=1;
            currentView.Show(CurrentFlow.Of(board,appliance,box),CurrentRoute,live,trace);
        }
        public void HideCurrent()
        {
            currentBoard=null; currentAppliance=null;
            if(currentView!=null) { currentView.Hide(); currentView.TimeScale=1; }
        }
        bool CurrentRoute(CircuitEdge edge,List<Vector3> points) => Fixture.CurrentRoute(edge,points);
        /// <summary>The fixture rebuilt its wires: the drawing follows them.</summary>
        void RefreshCurrent() { if(currentBoard!=null) currentView.Refresh(); }
        /// <summary>Does the drawn current run along this wire (for automated checks)?</summary>
        public int CurrentTraced => currentView!=null && currentView.Visible ? currentView.Traced:0;
        public bool CurrentCarries(string edge) => currentView!=null && currentView.Visible && currentView.Path.Carries(edge);
        void UpdateCurrent()
        {
            // The fan's blades turn while the current runs through its motor (not when a short takes it, nor through a hand alone).
            if(houseFixture!=null && houseFixture.ApplianceShown) {
                var p=currentBoard!=null && currentView!=null ? currentView.Path:null;
                houseFixture.SetFanRunning(p!=null && !p.Short && p.Edges.Exists(e=>e.edge.Id=="fan-switch") && p.Edges.Exists(e=>e.edge.Id=="cord-N"));
            }
            if(currentBoard==null) return;
            float left=currentUntil-Time.unscaledTime;
            if(left<=0) { HideCurrent(); return; }
            currentView.Alpha=Mathf.Clamp01(left/.6f);
        }
        /// <summary>The learner's own result, shown: the current through the lamp they lit, or the shortcut their short took.</summary>
        void ShowOwnResult(BoardEffect effect)
        {
            if(state==null || OnHouse) return;
            if(effect==BoardEffect.Lit) ShowCurrent(state.Board,null,4.5f,false);
            else if(effect==BoardEffect.Trip && !HideMistakes) {
                // The board has tripped by now: show it as it was the moment the power came on.
                var hot=state.Board.Copy().Power(BreakerState.On,state.Board.SwitchOn);
                if(CurrentFlow.Of(hot).Short) ShowCurrent(hot,null,2.8f,false);
            }
        }
    }
}
