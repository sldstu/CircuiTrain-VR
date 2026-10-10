using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CircuiTrain.Training
{
    public enum ShortCircuitFault { None, Bridge, ExposedContact, CrossedContact, LooseConnection, OpenCircuit }

    /// <summary>Observed source isolation, diagnosis, manual repair and protected energization of a simulated trainer.</summary>
    public sealed class ShortCircuitState
    {
        readonly bool practice;
        bool unsafeWorkIncident;
        bool unsafePowerIncident;
        public LocationOneState Location { get; private set; }
        public ToolUsePractice IsolationPractice { get; private set; } = new ToolUsePractice(1);
        public bool SourceDisconnected { get; private set; }
        public bool IsolationVerified { get; private set; }
        public bool FaultIdentified { get; private set; }
        public bool RepairVerified { get; private set; }
        public bool ProtectionTripped { get; private set; }
        public bool SwitchOn { get; private set; }
        public bool Demonstrated { get; internal set; }
        public bool Started { get; internal set; }
        public ShortCircuitFault Fault { get; private set; } = ShortCircuitFault.Bridge;
        public int SafetyViolations { get; private set; }
        public int FaultsCreated { get; private set; }
        public int WrongTargets { get; private set; }
        public int RepairErrors { get; private set; }
        public int IsolationErrors { get; private set; }
        public int Mistakes => SafetyViolations+FaultsCreated+WrongTargets+RepairErrors+IsolationErrors;
        public bool Checked => RepairVerified && Fault==ShortCircuitFault.None && Location.Lamp.ReadyToPower;
        public bool Lit => Complete;
        public bool Complete => Checked && !SourceDisconnected && Location.Lamp.Lit;
        public bool Isolated => SourceDisconnected && IsolationVerified;
        public bool Diagnosed => IsolationVerified && FaultIdentified;
        public bool Repaired => Diagnosed && RepairVerified && Fault==ShortCircuitFault.None && Location.Lamp.Step>=6;
        public int CompletedMilestones => (Diagnosed ? 1:0)+(Repaired ? 1:0)+(Complete ? 1:0);
        public float BossHealth01 => 1-CompletedMilestones/3f;
        public float PlayerHealth01 => Math.Max(0,100-SafetyViolations*20-FaultsCreated*10)/100f;
        public bool IsBridgePractice => Isolated && Diagnosed && !Location.BridgeComplete;
        public string Cue => Complete ? "The checked lamp works."
            : !SourceDisconnected ? Checked ? "Switch the checked lamp on." : ProtectionTripped ? "Protection tripped. Disconnect the supply before inspecting."
                : Fault==ShortCircuitFault.LooseConnection ? "The connection is loose. Disconnect the supply and repair it."
                : Fault==ShortCircuitFault.OpenCircuit ? "The circuit is open. Disconnect the supply and repair it."
                : "Disconnect the battery supply. The switch alone does not isolate it."
            : !IsolationVerified ? "Use the meter to check the disconnected trainer-side contacts."
            : !FaultIdentified ? "Find the unwanted contact that bypasses the bulb."
            : !Location.BridgeComplete ? "Grip the unwanted contact with pliers and move it clear."
            : !RepairVerified ? "Confirm the repaired contact is clear."
            : Fault!=ShortCircuitFault.None ? "Repair the faulty connection before testing."
            : Checked ? SwitchOn ? "Switch off before reconnecting the supply.":"Reconnect the supply, then switch the lamp on.":Location.Lamp.Cue;
        public ShortCircuitState(bool practice=false) { this.practice=practice; Location=practice ? LocationOneState.PreassembledPractice():new LocationOneState(true); }
        public ShortCircuitState Copy() => new ShortCircuitState(practice) { Location=Location.Copy(),IsolationPractice=IsolationPractice.Copy(),
            SourceDisconnected=SourceDisconnected,IsolationVerified=IsolationVerified,FaultIdentified=FaultIdentified,RepairVerified=RepairVerified,
            ProtectionTripped=ProtectionTripped,SwitchOn=SwitchOn,Demonstrated=Demonstrated,Started=Started,Fault=Fault,SafetyViolations=SafetyViolations,
            FaultsCreated=FaultsCreated,WrongTargets=WrongTargets,RepairErrors=RepairErrors,IsolationErrors=IsolationErrors,unsafeWorkIncident=unsafeWorkIncident,unsafePowerIncident=unsafePowerIncident };
        void UnsafeWork() { if(unsafeWorkIncident) return; unsafeWorkIncident=true; SafetyViolations++; }
        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!ShortCircuitAssessment.Valid(action,target,value) || Complete) return false;
            if(action==TrainingAction.ShortDemonstration) { if(!practice || Demonstrated) return false; Demonstrated=true; return true; }
            if(action==TrainingAction.ShortDisconnectSource) {
                if(SourceDisconnected) return false;
                SourceDisconnected=true; IsolationVerified=false; IsolationPractice=new ToolUsePractice(1); unsafeWorkIncident=false; unsafePowerIncident=false; return true;
            }
            if(action==TrainingAction.ShortSelectIsolationMeter) return !IsolationVerified && IsolationPractice.Select(1);
            if(action==TrainingAction.ShortIsolationInput) {
                if(IsolationVerified) return false;
                var input=ParseInput(target); bool accepted=IsolationPractice.Apply(input,ParseAmount(value));
                if(!accepted && input!=ToolPracticeAction.AimX && input!=ToolPracticeAction.AimY && input!=ToolPracticeAction.CancelSelection) IsolationErrors++;
                return accepted;
            }
            if(action==TrainingAction.ShortVerifyIsolation) {
                if(!SourceDisconnected || IsolationVerified || !IsolationPractice.Completed) return false;
                IsolationVerified=true; ProtectionTripped=false; unsafeWorkIncident=false; return true;
            }
            if(action==TrainingAction.ShortIdentifyFault) {
                if(!Isolated || FaultIdentified) return false;
                if(target!="0") { WrongTargets++; return false; } FaultIdentified=true; return true;
            }
            if(action==TrainingAction.ShortSetFault) {
                var fault=(ShortCircuitFault)Enum.Parse(typeof(ShortCircuitFault),target);
                if(!Isolated || !Diagnosed || fault==Fault) return false;
                Fault=fault; FaultsCreated++; RepairVerified=false; Location=Location.RepairAndRecheck(); return true;
            }
            if(action==TrainingAction.ShortRepairFault) {
                if(!Isolated || !Diagnosed || !Location.BridgeComplete || RepairVerified) return false;
                Fault=ShortCircuitFault.None; RepairVerified=true; return true;
            }
            if(action==TrainingAction.ShortReconnectSource) {
                if(!SourceDisconnected) return false;
                if(!Checked) {
                    // A deliberate physical reconnection is consequential even though protection rejects the unsafe result.
                    SourceDisconnected=false; SafetyViolations++; unsafePowerIncident=true; IsolationVerified=false; FaultIdentified=false; RepairVerified=false;
                    ProtectionTripped=SwitchOn && (Fault==ShortCircuitFault.Bridge || Fault==ShortCircuitFault.ExposedContact || Fault==ShortCircuitFault.CrossedContact);
                    IsolationPractice=new ToolUsePractice(1); return false;
                }
                if(SwitchOn) return false;
                SourceDisconnected=false; return true;
            }
            if(action==TrainingAction.LampPower) {
                SwitchOn=value=="on";
                if(!SwitchOn) return true; // Rocker position does not prove source disconnection or remove a fault.
                if(SourceDisconnected) return true; // The rocker can move while unplugged; there is no supplied fault current.
                if(Fault==ShortCircuitFault.Bridge || Fault==ShortCircuitFault.ExposedContact || Fault==ShortCircuitFault.CrossedContact) {
                    if(ProtectionTripped) return false; // Once tripped, held/repeated switch input cannot create another current incident.
                    if(!unsafePowerIncident) SafetyViolations++;
                    unsafePowerIncident=true; ProtectionTripped=true; IsolationVerified=false; FaultIdentified=false; RepairVerified=false;
                    IsolationPractice=new ToolUsePractice(1); return false;
                }
                if(!Checked) { if(!unsafePowerIncident) { SafetyViolations++; unsafePowerIncident=true; } return false; }
                return Location.Apply(action,target,value);
            }
            if(action==TrainingAction.LocationBridgeCancel) { Location.BridgePractice.Cancel(); IsolationPractice.Cancel(); return true; }
            if(action==TrainingAction.LampCancel) { Location.Lamp.Practice?.Cancel(); IsolationPractice.Cancel(); return true; }
            if(action==TrainingAction.LocationBridgeSelect) return IsBridgePractice && Location.Apply(action,target,value);
            if(action==TrainingAction.LampSelectTool) return Isolated && Diagnosed && RepairVerified && Location.BridgeComplete && Location.Apply(action,target,value);
            if(action==TrainingAction.LocationBridgeInput || action==TrainingAction.LampInput) {
                var input=ParseInput(target);
                if(!Isolated || !Diagnosed) {
                    if(input!=ToolPracticeAction.AimX && input!=ToolPracticeAction.AimY && input!=ToolPracticeAction.BeginControl) {
                        if(!Isolated) UnsafeWork(); else RepairErrors++;
                    }
                    return false;
                }
                if(action==TrainingAction.LocationBridgeInput && !IsBridgePractice || action==TrainingAction.LampInput && (!RepairVerified || !Location.BridgeComplete)) return false;
                int oldErrors=Location.BridgeErrors; var lamp=Location.Lamp;
                int operation=lamp.Step; int lampErrors=operation<7 ? lamp.Errors(operation):0;
                bool accepted=Location.Apply(action,target,value);
                if(Location.BridgeErrors>oldErrors || operation<7 && Location.Lamp.Errors(operation)>lampErrors) RepairErrors++;
                return accepted;
            }
            return false;
        }
        static ToolPracticeAction ParseInput(string target) => (ToolPracticeAction)Enum.Parse(typeof(ToolPracticeAction),target);
        static float ParseAmount(string value) => float.Parse(value,CultureInfo.InvariantCulture);
    }

    public static class ShortCircuitAssessment
    {
        public const string MissionId="HUB-SHORT-01", Version="hub-madame-short-2", RubricVersion="gdd-0.9-short-2";
        public const string FixtureVersion="protected-battery-fault-trainer-2", FeedbackVersion="madame-short-coaching-2";
        public static bool Valid(TrainingAction action,string target,string value)
        {
            switch(action) {
                case TrainingAction.ShortDisconnectSource: case TrainingAction.ShortReconnectSource: case TrainingAction.ShortSelectIsolationMeter:
                case TrainingAction.ShortVerifyIsolation: case TrainingAction.ShortRepairFault: case TrainingAction.ShortDemonstration: return target=="" && value=="";
                case TrainingAction.ShortIdentifyFault: return (target=="0" || target=="1" || target=="2") && value=="";
                case TrainingAction.ShortSetFault: return Enum.TryParse(target,out ShortCircuitFault fault) && Enum.IsDefined(typeof(ShortCircuitFault),fault)
                    && target==fault.ToString() && fault!=ShortCircuitFault.None && value=="";
                case TrainingAction.ShortIsolationInput: return LocationOneAssessment.Valid(TrainingAction.LampInput,target,value);
                case TrainingAction.LocationSymbolShow: case TrainingAction.LocationSymbolMatch: case TrainingAction.LocationBridgeDemo: return false;
                default: return LocationOneAssessment.Valid(action,target,value);
            }
        }
        public static ShortCircuitState State(IEnumerable<EvidenceEvent> events,bool practice=false)
        {
            var state=new ShortCircuitState(practice);
            foreach(var e in events) {
                if(e==null || !Valid(e.action,e.target,e.value) || state.Complete || !practice && e.action==TrainingAction.ShortDemonstration)
                    throw new InvalidOperationException("Invalid short-circuit evidence.");
                state.Apply(e.action,e.target,e.value);
            }
            return state;
        }
        public static AttemptRecord Evaluate(ActiveRun source,EndReason reason)
        {
            if(source.missionId!=MissionId || source.contentVersion!=Version) throw new InvalidOperationException("Wrong short-circuit evaluator.");
            var run=TrainingJson.Copy(source); var s=State(run.events); var items=new List<RubricScore>();
            var lamp=s.Location.Lamp;
            float Accuracy(bool done,int errors) => !done ? 0:errors==0 ? 5:2.5f;
            void Add(char category,int n,string description,float points,string tag) => items.Add(new RubricScore {
                id=MissionId+"-"+category+n,description=description,points=points,knowledgeTag=tag,feedbackId="FB-SHORT2-"+category+n,
                evidenceIds=run.events.Select(e=>e.id).ToArray() });
            Add('T',1,"Find the unwanted contact with the supply isolated",s.Diagnosed ? 5:0,"FAULT.SHORT");
            Add('T',2,"Remove the unwanted contact using controlled pliers",s.RepairVerified ? 5:0,"TOOL.USE");
            Add('T',3,"Prepare, position and tighten both wire ends",lamp.Step>=6 ? 5:0,"TOOL.USE");
            Add('T',4,"Check the repaired circuit with the meter",s.Checked ? 5:0,"TEST.CONTINUITY");
            Add('T',5,"Restore the checked lamp",s.Complete ? 5:0,"CIRCUIT.COMPLETE");
            Add('P',1,"Disconnect the actual simulated supply",s.SourceDisconnected || s.IsolationVerified ? 5:0,"SAFE.ISOLATION");
            Add('P',2,"Verify isolation with controlled meter contacts",s.IsolationVerified ? 5:0,"SAFE.ISOLATION");
            Add('P',3,"Locate the fault before repair",s.FaultIdentified ? 5:0,"FAULT.SHORT");
            Add('P',4,"Repair before reconnecting the supply",s.Checked ? 5:0,"SAFE.ISOLATION");
            Add('P',5,"Reconnect and operate the switch after checks",s.Complete ? 5:0,"CIRCUIT.COMPLETE");
            Add('A',1,"Choose and grip the faulty contact accurately",Accuracy(s.RepairVerified,s.WrongTargets+s.Location.WrongBridgeSelections+s.Location.BridgeErrors),"TOOL.USE");
            Add('A',2,"Grip, pull, lock and release both stripped ends",Accuracy(lamp.Step>=4, lamp.Errors(0)+lamp.Errors(3)),"TOOL.USE");
            Add('A',3,"Hold, position, lock and release both wires",Accuracy(lamp.Step>=5,lamp.Errors(1)+lamp.Errors(4)),"TOOL.USE");
            Add('A',4,"Lock and turn both terminal screws",Accuracy(lamp.Step>=6,lamp.Errors(2)+lamp.Errors(5)),"TOOL.USE");
            Add('A',5,"Attach both clips and activate each meter check",Accuracy(s.Checked,lamp.Errors(6)+s.Location.Lamp.WrongSelections+s.IsolationErrors),"TEST.CONTINUITY");
            Add('S',1,"Keep the supply isolated during repair",s.Checked && s.SafetyViolations==0 ? 5:0,"SAFE.ISOLATION");
            Add('S',2,"Avoid powering an unchecked or shorted trainer",s.Complete && s.SafetyViolations==0 ? 5:0,"SAFE.ISOLATION");
            Add('S',3,"Avoid exposed or crossed contacts while positioning",s.Checked && s.FaultsCreated==0 ? 5:0,"FAULT.SHORT");
            Add('S',4,"Leave no remaining short, loose or open connection",s.Checked ? 5:0,"CIRCUIT.COMPLETE");
            Add('S',5,"Complete the safe lamp restoration",s.Complete && s.SafetyViolations==0 ? 5:0,"SAFE.ISOLATION");
            var gates=new List<GateEvidence>();
            if(reason!=EndReason.Interrupted && !s.Complete) gates.Add(new GateEvidence {id="SHORT-REPAIR-INCOMPLETE",sourceStatus="Internal protected simulation requirement",
                reason="Disconnect, check, diagnose, repair and verify the lamp before restoring the supply."});
            if(s.SafetyViolations>0) gates.Add(new GateEvidence {id="SHORT-UNSAFE-ENERGIZATION",sourceStatus="Internal protected simulation safety requirement",
                eventId=FirstSafetyIncident(run.events),
                reason="An unchecked supply connection, unsafe power or repair action was observed. Recovery does not erase that action."});
            var result=HubToolsAssessment.Finalize(run,items.OrderBy(i=>i.id).ToArray(),gates.ToArray(),reason);
            result.contentVersion=Version; result.rubricVersion=RubricVersion; result.fixtureVersion=FixtureVersion; result.feedbackVersion=FeedbackVersion;
            result.feedback=items.Where(i=>i.points<5).Select(i=>new CoachingCard {id=i.feedbackId,itemId=i.id,tag=i.knowledgeTag,
                priority=i.id.Contains("-S") ? 1:2,headline="Try this action again",hint=i.description,explanation=i.description,
                evidence=i.description+": "+i.points.ToString("0.#",CultureInfo.InvariantCulture)+" / 5.",nextAction="Repair and check the lamp trainer again."}).OrderBy(c=>c.priority).ThenBy(c=>c.id).ToArray();
            if(result.feedback.Length==0) result.feedback=new[] {new CoachingCard {id="FB-SHORT2-COMPLETE",priority=4,tag="FAULT.SHORT",headline="Madame Short defeated",
                explanation="The unwanted contact is removed and the checked lamp works.",evidence="Isolation, fault diagnosis, controlled repair and restored operation were observed.",nextAction="Continue to the next location."}};
            return result;
        }
        static string FirstSafetyIncident(IEnumerable<EvidenceEvent> events)
        {
            var state=new ShortCircuitState();
            foreach(var e in events) { int previous=state.SafetyViolations; state.Apply(e.action,e.target,e.value); if(state.SafetyViolations>previous) return e.id; }
            return "";
        }
    }
}
