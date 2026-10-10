using System.Collections.Generic;
using System.Linq;
using CircuiTrain.Graph;
using CircuiTrain.Validation;

namespace CircuiTrain.FSM
{
    /// <summary>Outcome of one connection event: the FSM state, its cause and the PEC violations seen.</summary>
    public sealed class CircuitResolution
    {
        public CircuitState State;
        public CircuitNode FaultNode;
        public string Message;
        public List<PECViolation> Violations = new List<PECViolation>();
        public bool CompliantForLiveSafe => !PecRules.HasCritical(Violations);
    }

    /// <summary>
    /// The transition rule <c>CircuitStateMachine.TriggerConnectionEvent</c> applies, as a pure
    /// function: BFS topology first, then a Critical PEC violation downgrades LiveSafe to
    /// LiveHazardous. Replayed training evidence uses this so its state matches the scene FSM.
    /// </summary>
    public static class CircuitStateRules
    {
        public static CircuitResolution Resolve(ICircuitTopology live, ICircuitTopology wiring, IEnumerable<int> rules, bool deviceTerminals = false)
        {
            var verdict = CircuitTopology.Validate(live);
            var resolution = new CircuitResolution { State = verdict.State, FaultNode = verdict.FaultNode, Message = verdict.FaultMessage };
            // PEC rules judge the installation as wired; switches and breakers do not change it.
            resolution.Violations = PecRules.Run(wiring ?? live, rules, deviceTerminals);
            if (resolution.State == CircuitState.LiveSafe && !resolution.CompliantForLiveSafe)
            {
                var critical = resolution.Violations.First(v => v.Severity == ViolationSeverity.Critical);
                resolution.State = CircuitState.LiveHazardous;
                resolution.FaultNode = critical.FaultyNode;
                resolution.Message = critical.ToString();
            }
            return resolution;
        }
    }
}
