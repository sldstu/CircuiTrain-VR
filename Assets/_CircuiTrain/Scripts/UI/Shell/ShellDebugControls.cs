using CircuiTrain.UI.Mock;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Shell
{
    /// <summary>
    /// SHELL ONLY — delete with the real backend.
    ///
    /// <para>
    /// With no gameplay behind the HUD, nothing would ever change and neither the results screen
    /// nor the failure screen would be reachable by clicking. These buttons drive
    /// <see cref="MockSessionStateProvider"/> directly so the whole flow can be walked end to end.
    /// </para>
    ///
    /// <para>
    /// This is deliberately the only component in the UI layer that names a mock class. The HUD
    /// itself reads <see cref="Data.ISessionStateProvider"/> and knows nothing about this panel, so
    /// removing this object later changes nothing in any screen script.
    /// </para>
    /// </summary>
    public class ShellDebugControls : MonoBehaviour
    {
        [Header("Target (mock only)")]
        [SerializeField]
        [Tooltip("The mock session provider these controls drive. There is no real equivalent — this panel goes away when the backend lands.")]
        private MockSessionStateProvider mockSession;

        [Header("Buttons")]
        [SerializeField]
        private Button completeObjectiveButton;

        [SerializeField]
        private Button raiseViolationButton;

        [SerializeField]
        private Button damageIntegrityButton;

        [SerializeField]
        private Button forceCompleteButton;

        [SerializeField]
        private Button forceFailButton;

        [Header("Tuning")]
        [SerializeField]
        [Tooltip("Integrity removed per press of the damage button, 0-1.")]
        private float damageStep = 0.15f;

        private void Awake()
        {
            if (mockSession == null)
            {
                Debug.LogWarning("[ShellDebugControls] No MockSessionStateProvider assigned — the debug buttons will do nothing.");
            }

            Wire(completeObjectiveButton, CompleteObjective);
            Wire(raiseViolationButton, RaiseViolation);
            Wire(damageIntegrityButton, DamageIntegrity);
            Wire(forceCompleteButton, ForceComplete);
            Wire(forceFailButton, ForceFail);
        }

        /// <summary>Marks the current objective complete, ending the mission once all are done.</summary>
        public void CompleteObjective() => mockSession?.DebugCompleteCurrentObjective();

        /// <summary>Raises the next canned PEC violation and counts it as a hazard incident.</summary>
        public void RaiseViolation() => mockSession?.DebugRaiseViolation();

        /// <summary>Removes a fixed amount of Electrical Integrity.</summary>
        public void DamageIntegrity() => mockSession?.DebugDamageIntegrity(damageStep);

        /// <summary>Ends the attempt as Competent.</summary>
        public void ForceComplete() => mockSession?.DebugForceComplete();

        /// <summary>Ends the attempt as Not Yet Competent.</summary>
        public void ForceFail() => mockSession?.DebugForceFail();

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }
    }
}
