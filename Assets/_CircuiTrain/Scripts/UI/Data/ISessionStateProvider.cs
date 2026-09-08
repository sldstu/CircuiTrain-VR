using System;
using System.Collections.Generic;
using CircuiTrain.FSM;
using CircuiTrain.Graph;
using CircuiTrain.Missions;
using CircuiTrain.Validation;

namespace CircuiTrain.UI.Data
{
    /// <summary>
    /// Supplies live state for the mission currently being attempted. This is the contract the
    /// In-Level HUD and both result screens read from, and it is shaped to mirror what
    /// <see cref="CircuitStateMachine"/>, <see cref="PECRuleEngine"/>, and
    /// <see cref="MissionManager"/> will collectively produce once they are wired in:
    ///
    /// <list type="bullet">
    ///   <item><description>Lifecycle, objectives, timer, hazard count → <see cref="MissionManager"/></description></item>
    ///   <item><description><see cref="CircuitState"/> and transitions → <see cref="CircuitStateMachine"/></description></item>
    ///   <item><description><see cref="ActiveViolation"/> → <see cref="PECRuleEngine"/></description></item>
    ///   <item><description>Tool slots → <c>VRToolInteraction</c></description></item>
    /// </list>
    ///
    /// <para>
    /// <b>Polled vs. evented.</b> Continuously-varying values (<see cref="ElapsedSeconds"/>,
    /// <see cref="ElectricalIntegrity01"/>, <see cref="BossHealth01"/>) are read from properties
    /// each frame by the HUD. Discrete changes raise events. Implementations must not raise a
    /// per-frame event for the former.
    /// </para>
    /// </summary>
    public interface ISessionStateProvider
    {
        // -- Lifecycle (mirrors MissionManager) ---------------------------------------------------

        /// <summary>Current lifecycle state of the attempt. Mirrors <c>MissionManager.CurrentState</c>.</summary>
        MissionRunState RunState { get; }

        /// <summary>Id of the mission being attempted, or null when no session is active.</summary>
        string ActiveMissionId { get; }

        /// <summary>Seconds elapsed since the session began. Mirrors <c>MissionManager.ElapsedTime</c>.</summary>
        float ElapsedSeconds { get; }

        /// <summary>Seconds allowed for the mission, or 0 when untimed. Mirrors <c>MissionManager.timeLimitSeconds</c>.</summary>
        float TimeLimitSeconds { get; }

        // -- Circuit (mirrors CircuitStateMachine / PECRuleEngine) --------------------------------

        /// <summary>Present electrical state of the rig. Mirrors <c>CircuitStateMachine.CurrentState</c>.</summary>
        CircuitState CircuitState { get; }

        /// <summary>Live-hazard incidents this attempt. Mirrors <c>MissionManager.HazardIncidentCount</c>.</summary>
        int HazardIncidentCount { get; }

        /// <summary>
        /// The violation currently being surfaced on the HUD, or null when there is none to show.
        /// </summary>
        ViolationInfo ActiveViolation { get; }

        // -- Derived presentation values ----------------------------------------------------------

        /// <summary>
        /// Electrical Integrity, 0-1. Derived rather than stored by the backend: starts at 1,
        /// loses 0.05 per Warning, 0.15 per Major, and 0.30 per Critical violation, and drains
        /// 0.05/sec while the circuit is <see cref="CircuitState.LiveHazardous"/>. Reaching 0
        /// fails the mission.
        /// </summary>
        float ElectricalIntegrity01 { get; }

        /// <summary>
        /// Boss health, 0-1, as a reskin of objective progress:
        /// <c>1 - (completed / total)</c>. Completing an objective damages the boss; there is no
        /// separate combat model behind it.
        /// </summary>
        float BossHealth01 { get; }

        /// <summary>Display name of the boss for the current mission. Mirrors <c>MissionInfo.BossDisplayName</c>.</summary>
        string BossDisplayName { get; }

        // -- Objectives (mirrors MissionManager) --------------------------------------------------

        /// <summary>
        /// Objectives with their live completion state, in evaluation order. Never null; empty when
        /// no session is active.
        /// </summary>
        IReadOnlyList<ObjectiveStatus> Objectives { get; }

        /// <summary>
        /// Index into <see cref="Objectives"/> of the objective being evaluated. Mirrors
        /// <c>MissionManager.CurrentObjectiveIndex</c>; equals <c>Objectives.Count</c> once all are done.
        /// </summary>
        int CurrentObjectiveIndex { get; }

        // -- Tool bar -----------------------------------------------------------------------------

        /// <summary>Tools available on the HUD quick-access row. Never null.</summary>
        IReadOnlyList<ToolSlotInfo> ToolSlots { get; }

        /// <summary>Index into <see cref="ToolSlots"/> of the selected tool, or -1 when none is held.</summary>
        int SelectedToolIndex { get; }

        // -- Result -------------------------------------------------------------------------------

        /// <summary>
        /// Outcome of the attempt, or null while <see cref="RunState"/> is NotStarted or InProgress.
        /// Both result screens read this rather than receiving it through the screen transition, so
        /// a re-shown screen cannot go stale.
        /// </summary>
        MissionResultInfo Result { get; }

        // -- Events -------------------------------------------------------------------------------

        /// <summary>
        /// Raised on every completed circuit state transition. Mirrors
        /// <c>CircuitStateMachine.OnStateChanged</c>.
        /// </summary>
        event Action OnCircuitStateChanged;

        /// <summary>Raised as each objective completes. Mirrors <c>MissionManager.onObjectiveCompleted</c>.</summary>
        event Action<ObjectiveStatus> OnObjectiveCompleted;

        /// <summary>Raised when a violation should be surfaced. Sourced from <see cref="PECRuleEngine"/> results.</summary>
        event Action<ViolationInfo> OnViolationRaised;

        /// <summary>Raised when the active violation is dismissed or resolved, so the HUD can hide its alert.</summary>
        event Action OnViolationCleared;

        /// <summary>
        /// Raised once the attempt ends, passed or failed. Mirrors
        /// <c>MissionManager.OnMissionResult</c>. The flow controller listens to this to route to
        /// the Results or Failed screen.
        /// </summary>
        event Action<MissionResultInfo> OnSessionEnded;

        // -- Commands -----------------------------------------------------------------------------

        /// <summary>
        /// Begins (or restarts) an attempt at the given mission, resetting objectives, timer,
        /// integrity, and hazard count. Mirrors <c>MissionManager.StartMission</c>.
        /// </summary>
        void BeginSession(string missionId);

        /// <summary>
        /// Ends the attempt without a result and clears session state. Mirrors
        /// <c>MissionManager.ResetMission</c>. Used by the Failed screen's Abort button.
        /// </summary>
        void AbortSession();

        /// <summary>
        /// Selects a tool by index into <see cref="ToolSlots"/>. Out-of-range indices and
        /// unavailable slots are ignored.
        /// </summary>
        void SelectTool(int slotIndex);
    }
}
