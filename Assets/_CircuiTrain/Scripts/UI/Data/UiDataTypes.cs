using System.Collections.Generic;
using CircuiTrain.Graph;
using CircuiTrain.Missions;
using CircuiTrain.Validation;
using UnityEngine;

namespace CircuiTrain.UI.Data
{
    // Plain data types passed from the provider layer to the UI screens. None of these reference
    // scene objects, MonoBehaviours, or live circuit state, so a screen can be rendered from mock
    // data with no gameplay systems present.
    //
    // Where a real backend type already exists and is scene-free, it is reused rather than
    // mirrored — CircuitState (CircuiTrain.Graph), MissionRunState and CompetencyRating
    // (CircuiTrain.Missions), ViolationSeverity and PecViolationType (CircuiTrain.Validation).
    // Sharing those enums removes a mapping layer when the mock providers are swapped for the
    // real implementations.
    //
    // The one deliberate exception is ViolationInfo, which mirrors PECViolation but carries
    // FaultNodeId as a string instead of a CircuitNode reference, keeping the UI layer free of
    // live circuit objects.

    /// <summary>Whether a training module is available to the learner on the Mission Select screen.</summary>
    public enum MissionLockState
    {
        /// <summary>Prerequisites not met. The card renders a lock overlay and cannot be selected.</summary>
        Locked,

        /// <summary>Available to play, whether or not it has been attempted before.</summary>
        Unlocked,

        /// <summary>Previously finished with a <see cref="CompetencyRating.Competent"/> rating.</summary>
        Completed
    }

    /// <summary>
    /// Static definition of one training module. Mirrors what <see cref="MissionManager"/>
    /// serializes today (mission id, title, objectives, time limit, hazard allowance) plus the
    /// presentation-only fields the Mission Select and Briefing screens need.
    ///
    /// There is no mission catalog in the project yet — <see cref="MissionManager"/> is a
    /// per-mission component with Inspector-authored objectives. The mock provider hardcodes the
    /// catalog; a real implementation will need a persistent source (e.g. a MissionCatalog
    /// ScriptableObject) to build these from.
    /// </summary>
    public sealed class MissionInfo
    {
        /// <summary>Stable identifier, matching <c>MissionManager.missionId</c>.</summary>
        public string MissionId;

        /// <summary>Display name shown on the mission card and briefing, e.g. "Wire Termination".</summary>
        public string Title;

        /// <summary>The TESDA EIM NC II unit of competency this module trains, e.g. "EIM NC II — UC2".</summary>
        public string CompetencyUnit;

        /// <summary>Learner-facing briefing copy shown above the objective list.</summary>
        public string BriefingText;

        /// <summary>Authored difficulty rating, 1-5. Presentation only — it does not affect assessment.</summary>
        public int DifficultyStars;

        /// <summary>Seconds allowed for the whole mission, or 0 for untimed. Mirrors <c>MissionManager.timeLimitSeconds</c>.</summary>
        public float TimeLimitSeconds;

        /// <summary>Live-hazard incidents tolerated before auto-fail. Mirrors <c>MissionManager.maxAllowedHazardIncidents</c>.</summary>
        public int MaxAllowedHazardIncidents;

        /// <summary>Identifier for the boss shown in the briefing preview and named on the HUD.</summary>
        public string BossId;

        /// <summary>Display name for <see cref="BossId"/>.</summary>
        public string BossDisplayName;

        /// <summary>Ordered objectives, matching the order <see cref="MissionManager"/> evaluates them in.</summary>
        public IReadOnlyList<ObjectiveInfo> Objectives;

        /// <summary>PPE the learner is expected to have on before starting. Display only this pass.</summary>
        public IReadOnlyList<ChecklistItemInfo> RequiredPpe;

        /// <summary>Tools the mission expects to be available. Display only this pass.</summary>
        public IReadOnlyList<ChecklistItemInfo> RequiredTools;
    }

    /// <summary>
    /// A training module: one TESDA competency taught as an ordered set of missions and closed by a
    /// checkpoint boss. Sits between a map location and its missions. The boss lives here, not on a
    /// mission, because a boss closes a whole competency. Authored by the mission data provider; the
    /// location-to-module grouping is authored on the Mission Select screen.
    /// </summary>
    public sealed class ModuleInfo
    {
        /// <summary>Stable identifier, e.g. "mod-basic-tools". Referenced by a map location.</summary>
        public string ModuleId;

        /// <summary>Display name shown on the module row and popup, e.g. "Basic Tools".</summary>
        public string Title;

        /// <summary>The NC II unit this trains, e.g. "Common Competency — Use Hand Tools".</summary>
        public string CompetencyUnit;

        /// <summary>The unit code, e.g. "ELC311205". Presentation only.</summary>
        public string CompetencyCode;

        /// <summary>Identifier of the checkpoint boss that closes this module.</summary>
        public string BossId;

        /// <summary>Display name of the boss, e.g. "Madame Short".</summary>
        public string BossDisplayName;

        /// <summary>The PEC fault the boss embodies, e.g. "Short circuit". Presentation only.</summary>
        public string BossFaultTheme;

        /// <summary>Ordered mission ids in this module, played in sequence before the boss.</summary>
        public IReadOnlyList<string> MissionIds;
    }

    /// <summary>
    /// One step of a competency, mirroring <see cref="MissionObjective"/> minus its runtime
    /// completion flag — that lives on <see cref="ObjectiveStatus"/> so the static catalog stays
    /// immutable across attempts.
    /// </summary>
    public sealed class ObjectiveInfo
    {
        /// <summary>Stable identifier, matching <c>MissionObjective.Id</c>.</summary>
        public string Id;

        /// <summary>Learner-facing description, e.g. "Terminate the phase conductor at the breaker".</summary>
        public string Description;

        /// <summary>The circuit state that marks this objective complete. Mirrors <c>MissionObjective.RequiredState</c>.</summary>
        public CircuitState RequiredState;

        /// <summary>Whether reaching <see cref="RequiredState"/> also requires zero Critical PEC violations.</summary>
        public bool RequirePecCompliance;
    }

    /// <summary>A single PPE or tool line item on the briefing checklist.</summary>
    public sealed class ChecklistItemInfo
    {
        /// <summary>Stable identifier, e.g. "ppe-insulated-gloves".</summary>
        public string Id;

        /// <summary>Display name, e.g. "Insulated Gloves (Class 0)".</summary>
        public string DisplayName;

        /// <summary>Icon sprite, or null to render the placeholder box.</summary>
        public Sprite Icon;
    }

    /// <summary>Runtime completion state of one objective during an active session.</summary>
    public sealed class ObjectiveStatus
    {
        /// <summary>The static definition this status tracks.</summary>
        public ObjectiveInfo Info;

        /// <summary>Set once the objective's criteria have been met. Mirrors <c>MissionObjective.IsComplete</c>.</summary>
        public bool IsComplete;

        /// <summary>True for the objective currently being evaluated, for HUD highlighting.</summary>
        public bool IsCurrent;
    }

    /// <summary>
    /// UI mirror of <see cref="PECViolation"/>. Carries the faulty node as a string id rather than
    /// a <see cref="CircuitNode"/> reference so no UI script ever holds a live circuit object.
    /// </summary>
    public sealed class ViolationInfo
    {
        /// <summary>PEC rule number, e.g. 2 for a PEC Art. 2.20 conductor ampacity violation.</summary>
        public int RuleNumber;

        /// <summary>The rule text, from <c>PECViolation.RuleDescription</c>.</summary>
        public string RuleDescription;

        /// <summary>Which category of violation this is.</summary>
        public PecViolationType ViolationType;

        /// <summary>How serious it is. Only Critical blocks compliance, matching <see cref="PECRuleEngine"/>.</summary>
        public ViolationSeverity Severity;

        /// <summary>Instance-specific detail (the exact values involved), from <c>PECViolation.Details</c>.</summary>
        public string Details;

        /// <summary>Id of the node at fault, or null if the violation is not node-specific.</summary>
        public string FaultNodeId;
    }

    /// <summary>One slot on the HUD's tool quick-access row.</summary>
    public sealed class ToolSlotInfo
    {
        /// <summary>Stable identifier, e.g. "tool-lineman-pliers".</summary>
        public string ToolId;

        /// <summary>Display name shown on the slot tooltip and the HUD's current-tool label.</summary>
        public string DisplayName;

        /// <summary>Icon sprite, or null to render the placeholder box.</summary>
        public Sprite Icon;

        /// <summary>False when the tool exists in the mission but the learner has not yet earned or picked it up.</summary>
        public bool IsAvailable;
    }

    /// <summary>
    /// Outcome of one completed attempt, consumed by both the Results and Failed screens.
    ///
    /// <see cref="Rating"/> and <see cref="Reason"/> come straight from <see cref="MissionManager"/>
    /// (<c>FinalRating</c> and the pass reason / <c>LastFailureReason</c>). <see cref="StarsEarned"/>
    /// and <see cref="XpEarned"/> are a presentation layer derived from that rating — see
    /// <see cref="IPlayerProgressProvider"/> for the derivation rules, which live behind the
    /// provider so mock and real implementations compute them identically.
    /// </summary>
    public sealed class MissionResultInfo
    {
        /// <summary>Which mission this result belongs to.</summary>
        public string MissionId;

        /// <summary>TESDA competency outcome. Mirrors <c>MissionManager.FinalRating</c>.</summary>
        public CompetencyRating Rating;

        /// <summary>Human-readable explanation of the outcome, shown on both result screens.</summary>
        public string Reason;

        /// <summary>Derived reward rating, 0-3. See <see cref="IPlayerProgressProvider"/>.</summary>
        public int StarsEarned;

        /// <summary>Derived XP award. See <see cref="IPlayerProgressProvider"/>.</summary>
        public int XpEarned;

        /// <summary>Electrical Integrity remaining when the attempt ended, 0-1.</summary>
        public float FinalIntegrity01;

        /// <summary>Seconds the attempt took. Mirrors <c>MissionManager.ElapsedTime</c>.</summary>
        public float ElapsedSeconds;

        /// <summary>Live-hazard incidents recorded. Mirrors <c>MissionManager.HazardIncidentCount</c>.</summary>
        public int HazardIncidentCount;

        /// <summary>How many objectives were completed before the attempt ended.</summary>
        public int ObjectivesCompleted;

        /// <summary>Total objectives in the mission.</summary>
        public int ObjectivesTotal;
    }
}
