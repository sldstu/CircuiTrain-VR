using UnityEngine;

namespace CircuiTrain.FSM
{
    /// <summary>
    /// Finite state machine governing the electrical state of a circuit or panel during a
    /// training scenario: PowerOff, LiveSafe (energized within safe parameters), and
    /// LiveHazardous (energized with a fault/hazard condition present).
    /// </summary>
    public class CircuitStateMachine : MonoBehaviour
    {
        // TODO: Define the CircuitState enum (PowerOff, LiveSafe, LiveHazardous) and the transition rules between states.
    }
}
