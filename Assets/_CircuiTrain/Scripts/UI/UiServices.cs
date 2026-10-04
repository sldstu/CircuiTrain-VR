using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI
{
    /// <summary>
    /// Single point where the UI shell's three data providers are resolved. Every screen reads its
    /// data through here, so swapping the mock implementations for real ones is a matter of
    /// dragging different components into three Inspector slots — no screen script changes.
    ///
    /// <para>
    /// Unity cannot serialize an interface reference, so each provider is serialized as a
    /// <see cref="MonoBehaviour"/> and cast on <see cref="Awake"/>. This is the same pattern
    /// <see cref="CircuiTrain.FSM.CircuitStateMachine"/> already uses for its
    /// <c>pecComplianceCheckerSource</c> field.
    /// </para>
    /// </summary>
    public class UiServices : MonoBehaviour
    {
        [Header("Providers (must implement the matching interface)")]
        [SerializeField]
        [Tooltip("Must implement IMissionDataProvider — e.g. MockMissionDataProvider.")]
        private MonoBehaviour missionDataProviderSource;

        [SerializeField]
        [Tooltip("Must implement IPlayerProgressProvider — e.g. MockPlayerProgressProvider.")]
        private MonoBehaviour playerProgressProviderSource;

        [SerializeField]
        [Tooltip("Must implement ISessionStateProvider — e.g. MockSessionStateProvider.")]
        private MonoBehaviour sessionStateProviderSource;

        [SerializeField]
        [Tooltip("Must implement IDailyDrillProvider — e.g. StaticDailyDrillProvider. Only the Hub screen reads this.")]
        private MonoBehaviour dailyDrillProviderSource;

        /// <summary>The static training-module catalog. Null if the assigned source does not implement the interface.</summary>
        public IMissionDataProvider Missions { get; private set; }

        /// <summary>Persistent learner progress. Null if the assigned source does not implement the interface.</summary>
        public IPlayerProgressProvider Progress { get; private set; }

        /// <summary>Live state for the mission being attempted. Null if the assigned source does not implement the interface.</summary>
        public ISessionStateProvider Session { get; private set; }

        /// <summary>The day's practice drills, read only by the Hub screen. Null if the assigned source does not implement the interface.</summary>
        public IDailyDrillProvider Drills { get; private set; }

        /// <summary>Optional durable training workflow; legacy preview shells do not provide it.</summary>
        public ITrainingWorkflowProvider Training => sessionStateProviderSource as ITrainingWorkflowProvider;

        private void Awake()
        {
            Missions = Resolve<IMissionDataProvider>(missionDataProviderSource, nameof(missionDataProviderSource));
            Progress = Resolve<IPlayerProgressProvider>(playerProgressProviderSource, nameof(playerProgressProviderSource));
            Session = Resolve<ISessionStateProvider>(sessionStateProviderSource, nameof(sessionStateProviderSource));
            Drills = Resolve<IDailyDrillProvider>(dailyDrillProviderSource, nameof(dailyDrillProviderSource));
        }

        private static T Resolve<T>(MonoBehaviour source, string fieldName) where T : class
        {
            if (source == null)
            {
                Debug.LogError($"[UiServices] '{fieldName}' is not assigned — screens depending on {typeof(T).Name} will not populate.");
                return null;
            }

            if (source is T resolved)
            {
                return resolved;
            }

            Debug.LogError($"[UiServices] '{fieldName}' is assigned to '{source.GetType().Name}', which does not implement {typeof(T).Name}. It will be ignored.");
            return null;
        }
    }
}
