using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CircuiTrain.Missions;
using CircuiTrain.UI.Components;
using CircuiTrain.UI.Data;
using CircuiTrain.UI.Map;
using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// Mission Select. The map itself is a canvas layer owned by <see cref="MapWorldController"/>;
    /// this screen is the UI chrome over it — back button, rank chip, focus readout, locked
    /// tooltip, and the module picker popup.
    ///
    /// <para>
    /// <b>Locations are a presentation grouping.</b> <see cref="IMissionDataProvider"/> returns a
    /// flat module list and <see cref="MissionInfo"/> has no location field, so the
    /// location-to-module mapping is authored here rather than in the data layer. Lock state,
    /// ratings, and difficulty still come from the providers unchanged.
    /// </para>
    /// </summary>
    public partial class MissionMapScreen : UiScreen
    {
        /// <summary>A location on the map and the modules it contains.</summary>
        [Serializable]
        public class MapLocation
        {
            [Tooltip("Stable identifier, matching a node in the map scene.")]
            public string LocationId;

            [Tooltip("Name shown on focus and as the popup title.")]
            public string DisplayName;

            [Tooltip("Mission ids from IMissionDataProvider that live here, in order.")]
            public string[] MissionIds;
        }

        /// <summary>Which tier of the location popup is visible.</summary>
        private enum PopupLevel { None, Modules, Missions }

        /// <inheritdoc />
        public override ScreenId Id => ScreenId.MissionSelect;

        [Header("Map Scene")]
        [SerializeField]
        [Tooltip("The map layer. Activated when this screen is shown.")]
        private MapWorldController mapWorld;

        [SerializeField]
        [Tooltip("Locations drawn on the map, in route order.")]
        private MapLocation[] locations;

        [Header("Focus Readout")]
        [SerializeField]
        [Tooltip("Panel naming whatever the pointer is currently over.")]
        private GameObject focusPanel;

        [SerializeField]
        private Text focusNameLabel;

        [SerializeField]
        private Text focusDetailLabel;

        [Header("Navigation")]
        [SerializeField]
        private Button backButton;

        [Header("Location Popup")]
        [SerializeField]
        private GameObject locationPopup;

        [SerializeField]
        private Text popupTitleLabel;

        [SerializeField]
        private Transform popupModuleList;

        [SerializeField]
        private ModuleListItemView moduleRowPrefab;

        [SerializeField]
        private Button popupCloseButton;

        [SerializeField]
        [Tooltip("Steps the popup back from a module's mission list to the module list. Hidden on the module list.")]
        private Button popupBackButton;

        [Header("Locked Tooltip")]
        [SerializeField]
        private GameObject lockedTooltip;

        [SerializeField]
        private Text lockedTooltipLabel;

        [SerializeField]
        private float lockedTooltipSeconds = 2f;

        [Header("Progress Strip")]
        [SerializeField]
        private Text rankLabel;

        [SerializeField]
        private Text xpLabel;

        [SerializeField]
        private ProgressBarView rankBarView;

        private readonly List<ModuleListItemView> spawnedPopupRows = new List<ModuleListItemView>();

        /// <summary>Location id of the currently-open popup, or null when none is open. Lets
        /// Back-from-Briefing hand it back to <see cref="ScreenContext.ForLocation"/> so this screen
        /// can reopen the same popup instead of dropping the player on the bare map.</summary>
        private string activePopupLocationId;

        /// <summary>Which level the open popup is showing: the location's modules, or one module's
        /// missions. Drives what Back does inside the popup.</summary>
        private PopupLevel popupLevel = PopupLevel.None;

        /// <summary>Module id whose mission list is open, when <see cref="popupLevel"/> is Missions.</summary>
        private string activePopupModuleId;
        private Coroutine tooltipRoutine;
        private bool isSubscribedToProgress;
        private bool isSubscribedToMap;

        /// <summary>The location the result just played has opened for the first time, held locked until its reveal.</summary>
        private (MapLocation target, MapWorldController.NodeBinding opened, MapLocation previous)? pendingReveal;
        /// <summary>A moment on a location that opens nothing: a boss beaten again, or the last location cleared.</summary>
        private (MapLocation location, string title, string subtitle, string kicker)? pendingMoment;
        /// <summary>The result the pending reveal or moment greets, so it is greeted once.</summary>
        private string arrivalResultId;
        private string revealingId;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackPressed);
            }

            if (popupCloseButton != null)
            {
                popupCloseButton.onClick.AddListener(ClosePopup);
            }

            if (popupBackButton != null)
            {
                popupBackButton.onClick.AddListener(PopupBack);
            }

            if (mapWorld != null && locations != null)
            {
                var ids = new List<string>();
                foreach (var location in locations)
                {
                    ids.Add(location.LocationId);
                }

                mapWorld.SeedIds(ids);
            }
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            // UiScreen initialization runs from ScreenFlowController.Awake. UiServices
            // may not have resolved its interfaces yet, so catalog work belongs here.
            FilterRetiredModules();
            SubscribeToProgress();
            SubscribeToMap();

            ClosePopup();
            HideLockedTooltip();
            SetFocusPanel(null);

            if(Missions==null) {
                mapWorld?.SetInteractionEnabled(false);
                return;
            }

            if (mapWorld != null)
            {
                mapWorld.Activate();
            }

            Refresh();

            if (pendingReveal.HasValue)
            {
                // The mission just played opened a location for the first time: show it opening before anything else.
                var due = pendingReveal.Value;
                GreetResult();
                revealingId = due.target.LocationId;
                StartReveal(due.target, due.opened, due.previous);
            }
            else if (pendingMoment.HasValue)
            {
                var moment = pendingMoment.Value;
                GreetResult();
                StartMoment(moment.location, moment.title, moment.subtitle, moment.kicker);
            }
            else if (!string.IsNullOrEmpty(context.LocationId))
            {
                // Returning from Briefing's Back button or a mission: reopen the popup the
                // player picked this mission from, rather than leaving them on the bare map.
                MapLocation returningLocation = FindLocation(context.LocationId);
                if (returningLocation != null)
                {
                    OpenPopup(returningLocation);
                }
            }
            else if (PadInput.Active)
            {
                mapWorld.SetPadFocus(mapWorld.DefaultNode());
            }
        }

        private void FilterRetiredModules()
        {
            if(Services?.Training==null || Missions==null || locations==null || Missions.GetAllModules().Count==0) return;
            // Keep authored map art and references intact until a catalog is available.
            foreach(var location in locations)
                if(location!=null) location.MissionIds=(location.MissionIds ?? Array.Empty<string>()).Where(id=>Missions.GetModule(id)!=null).ToArray();
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            StopReveal();
            revealingId = null;
            if (hintBar != null) hintBar.gameObject.SetActive(false);
            UnsubscribeFromProgress();
            UnsubscribeFromMap();

            ClosePopup();
            HideLockedTooltip();

            if (mapWorld != null)
            {
                mapWorld.Deactivate();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeFromProgress();
            UnsubscribeFromMap();
        }

        private void Update()
        {
            if (!IsShown)
            {
                return;
            }

            // Escape on desktop (the Android back button surfaces as the same key), B on a
            // controller; the stick and A choose locations and missions.
            HandleInput();
        }

        /// <summary>Back — closes the popup if open, otherwise returns to the Main Menu.</summary>
        public void OnBackPressed()
        {
            if (RevealPlaying)
            {
                return;
            }

            if (locationPopup != null && locationPopup.activeSelf)
            {
                // Inside a module's mission list, Back steps up to the module list rather than
                // closing the popup outright.
                if (popupLevel == PopupLevel.Missions && HasMultipleModules(FindLocation(activePopupLocationId)))
                {
                    MapLocation loc = FindLocation(activePopupLocationId);
                    if (loc != null)
                    {
                        OpenPopup(loc);
                        return;
                    }
                }

                ClosePopup();
                return;
            }

            Debug.Log("[MissionMapScreen] Back pressed.");
            Flow.GoTo(ScreenId.Dashboard);
        }

        // -- Binding -----------------------------------------------------------------------------

        private void Refresh()
        {
            RefreshRank();
            PushMapState();
        }

        private void PushMapState()
        {
            if (mapWorld == null || Missions == null || locations == null)
            {
                return;
            }

            string nextMissionId = ResolveNextMissionId();
            var bindings = new List<MapWorldController.NodeBinding>(locations.Length);

            for (int i = 0; i < locations.Length; i++)
            {
                var location = locations[i];
                CountModules(location, out int total, out int unlocked, out int completed);

                MapLocationNode.NodeState state =
                    total > 0 && completed == total ? MapLocationNode.NodeState.Completed :
                    unlocked > 0 ? MapLocationNode.NodeState.Available :
                    MapLocationNode.NodeState.Locked;
                bool recommended = !string.IsNullOrEmpty(nextMissionId) && LocationContainsMission(location, nextMissionId);
                string status = null;
                bool soon = false;
                if (Services.Training != null)
                {
                    DescribeLocation(i, location, ref state, recommended, out status, out soon);
                }

                bindings.Add(new MapWorldController.NodeBinding
                {
                    LocationId = location.LocationId,
                    DisplayName = location.DisplayName,
                    State = state,
                    Recommended = recommended,
                    Number = i + 1,
                    Status = status,
                    ComingSoon = soon
                });
            }

            // Only a location the result just played opened for the first time is held locked, for its reveal.
            if (Services.Training != null && revealingId == null && !RevealPlaying) PlanArrival(bindings);
            else { pendingReveal = null; pendingMoment = null; }

            string heldId = revealingId ?? pendingReveal?.target.LocationId;
            for (int i = 0; i < bindings.Count && heldId != null; i++)
            {
                if (bindings[i].LocationId != heldId) continue;
                var held = bindings[i];
                held.State = MapLocationNode.NodeState.Locked;
                held.Recommended = false;
                held.Status = "Locked";
                bindings[i] = held;
            }

            mapWorld.Bind(bindings);
            Debug.Log($"[MissionMapScreen] Pushed {bindings.Count} node state(s) to the map.");
        }

        private void CountModules(MapLocation location, out int total, out int unlocked, out int completed)
        {
            total = 0;
            unlocked = 0;
            completed = 0;

            if (location.MissionIds == null)
            {
                return;
            }

            foreach (var moduleId in location.MissionIds)
            {
                ModuleInfo module = Missions.GetModule(moduleId);
                if (module == null)
                {
                    Debug.LogWarning($"[MissionMapScreen] Location '{location.LocationId}' references unknown module '{moduleId}'.");
                    continue;
                }

                total++;

                if (IsModuleUnlocked(module))
                {
                    unlocked++;
                }

                if (IsModuleCompleted(module))
                {
                    completed++;
                }
            }
        }

        /// <summary>A module is unlocked once any mission in it is not Locked.</summary>
        private bool IsModuleUnlocked(ModuleInfo module)
        {
            if (module?.MissionIds == null || module.MissionIds.Count == 0)
            {
                return false;
            }

            if (Progress == null)
            {
                return true;
            }

            foreach (var missionId in module.MissionIds)
            {
                if (Progress.GetLockState(missionId) != MissionLockState.Locked)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A module is complete once its practice and assessed parts are complete.</summary>
        private bool IsModuleCompleted(ModuleInfo module)
        {
            if (module?.MissionIds == null || module.MissionIds.Count == 0 || Progress == null)
            {
                return false;
            }

            foreach (var missionId in module.MissionIds)
            {
                if (Progress.GetLockState(missionId) != MissionLockState.Completed)
                {
                    return false;
                }
            }

            return true;
        }

        private MissionLockState ModuleLockState(ModuleInfo module)
        {
            if (IsModuleCompleted(module))
            {
                return MissionLockState.Completed;
            }

            return IsModuleUnlocked(module) ? MissionLockState.Unlocked : MissionLockState.Locked;
        }

        private static bool ModuleContainsMission(ModuleInfo module, string missionId)
        {
            if (module?.MissionIds == null)
            {
                return false;
            }

            foreach (var id in module.MissionIds)
            {
                if (id == missionId)
                {
                    return true;
                }
            }

            return false;
        }

        private string ResolveNextMissionId()
        {
            IReadOnlyList<MissionInfo> catalog = Missions.GetAllMissions();
            if (catalog == null || Progress == null)
            {
                return null;
            }

            foreach (var mission in catalog)
            {
                if (Progress.GetLockState(mission.MissionId) == MissionLockState.Locked)
                {
                    continue;
                }

                if (Progress.GetLockState(mission.MissionId) != MissionLockState.Completed)
                {
                    return mission.MissionId;
                }
            }

            return null;
        }

        private bool LocationContainsMission(MapLocation location, string missionId)
        {
            if (location.MissionIds == null)
            {
                return false;
            }

            foreach (var moduleId in location.MissionIds)
            {
                ModuleInfo module = Missions.GetModule(moduleId);
                if (ModuleContainsMission(module, missionId))
                {
                    return true;
                }
            }

            return false;
        }

        private MapLocation FindLocation(string locationId)
        {
            foreach (var location in locations)
            {
                if (location.LocationId == locationId)
                {
                    return location;
                }
            }

            Debug.LogWarning($"[MissionMapScreen] Unknown location '{locationId}'.");
            return null;
        }

        // -- Map events --------------------------------------------------------------------------

        private void HandleFocusChanged(MapLocationNode node)
        {
            SetFocusPanel(node);
        }

        private void SetFocusPanel(MapLocationNode node)
        {
            if (focusPanel == null)
            {
                return;
            }

            // In the training route every location carries its own name plate with its progress,
            // so the corner readout would only cover the first location's plate.
            if (node == null || Services?.Training != null)
            {
                focusPanel.SetActive(false);
                return;
            }

            MapLocation location = FindLocation(node.LocationId);

            if (focusNameLabel != null)
            {
                focusNameLabel.text = location != null ? location.DisplayName : node.LocationId;
            }

            if (focusDetailLabel != null && location != null)
            {
                if(Services.Training!=null) {
                    var parts=(location.MissionIds ?? Array.Empty<string>()).Select(Missions.GetModule).Where(m=>m!=null).SelectMany(m=>m.MissionIds).ToArray();
                    int done=parts.Count(id=>Progress?.GetLockState(id)==MissionLockState.Completed);
                    focusDetailLabel.text=parts.Length==0 ? "Coming soon":$"{done} of {parts.Length} parts complete";
                } else {
                CountModules(location, out int total, out _, out int completed);
                focusDetailLabel.text = total > 1
                    ? $"{completed} of {total} modules complete"
                    : total == 1 ? "1 module" : "No modules";
                }
            }

            focusPanel.SetActive(true);
        }

        /// <summary>Called after the camera dolly finishes on an activated location.</summary>
        private void HandleLocationActivated(string locationId)
        {
            MapLocation location = FindLocation(locationId);
            if (location == null)
            {
                return;
            }

            // A location with a single single-mission module skips the popup on the way in — there
            // is nothing to pick — so it goes straight to that mission's briefing, and Back returns
            // straight to the map rather than summoning a one-row popup the player never saw.
            if (location.MissionIds != null && location.MissionIds.Length == 1)
            {
                ModuleInfo only = Missions.GetModule(location.MissionIds[0]);
                if (only != null && only.MissionIds != null && only.MissionIds.Count == 1)
                {
                    string missionId = only.MissionIds[0];
                    if (Progress == null || Progress.GetLockState(missionId) != MissionLockState.Locked)
                    {
                        Debug.Log($"[MissionMapScreen] '{locationId}' → briefing for '{missionId}'.");
                        Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(missionId));
                        return;
                    }
                }
            }

            OpenPopup(location);
        }

        private void HandleLockedTapped(string locationId)
        {
            MapLocation location = FindLocation(locationId);
            if (location != null)
            {
                ShowLockedTooltip(location);
            }
        }

        // -- Popup -------------------------------------------------------------------------------

        /// <summary>Opens the location popup at the module tier: one row per module.</summary>
        private void OpenPopup(MapLocation location)
        {
            ClearPopupRows();
            activePopupLocationId = location.LocationId;
            activePopupModuleId = null;
            popupLevel = PopupLevel.Modules;
            SetPopupSubtitle("Choose a module to train");

            if(Services.Training!=null && !HasMultipleModules(location) && location.MissionIds?.Length==1) {
                var module=Missions.GetModule(location.MissionIds[0]);
                if(module!=null) {
                    int count=module.MissionIds?.Count ?? 0;
                    SetPopupSubtitle(module.ModuleId=="HUB-TOOLS" ? count+" missions: learn the tools, then beat Madame Short"
                        : (module.MissionIds ?? Array.Empty<string>()).All(IsComingSoon) ? count+" missions · coming soon" : count+" missions: learn it, do it alone, then the boss");
                    OpenMissionList(module); return;
                }
            }

            // Module list: nothing to go 'back' to, so hide the Back button (Close still exits).
            if (popupBackButton != null) { popupBackButton.gameObject.SetActive(false); }

            if (locationPopup == null || popupModuleList == null || moduleRowPrefab == null)
            {
                Debug.LogWarning("[MissionMapScreen] Location popup is not wired.");
                return;
            }

            if (popupTitleLabel != null)
            {
                popupTitleLabel.text = location.DisplayName;
            }

            string nextMissionId = ResolveNextMissionId();
            int index = 1;

            foreach (var moduleId in location.MissionIds)
            {
                ModuleInfo module = Missions.GetModule(moduleId);
                if (module == null)
                {
                    continue;
                }

                var row = Instantiate(moduleRowPrefab, popupModuleList);
                row.name = $"PopupModuleRow_{moduleId}";

                CompetencyRating? rating = IsModuleCompleted(module)
                    ? CompetencyRating.Competent
                    : (CompetencyRating?)null;

                bool recommended = !string.IsNullOrEmpty(nextMissionId)
                    && ModuleContainsMission(module, nextMissionId);

                row.Bind(index++, module, ModuleLockState(module), rating, recommended, OnPopupModuleSelected);
                spawnedPopupRows.Add(row);
            }

            locationPopup.SetActive(true);
            mapWorld?.SetInteractionEnabled(false);
        }

        /// <summary>Module row tapped: drill into its mission list, or go straight to the briefing
        /// when the module holds a single mission.</summary>
        private void OnPopupModuleSelected(string moduleId)
        {
            ModuleInfo module = Missions.GetModule(moduleId);
            if (module == null)
            {
                return;
            }

            Debug.Log($"[MissionMapScreen] Module selected from popup: '{moduleId}'.");

            if (module.MissionIds != null && module.MissionIds.Count == 1)
            {
                GoToMissionBriefing(module.MissionIds[0]);
                return;
            }

            OpenMissionList(module);
        }

        /// <summary>Repopulates the popup at the mission tier: the module's missions, in order.</summary>
        private void OpenMissionList(ModuleInfo module)
        {
            ClearPopupRows();
            activePopupModuleId = module.ModuleId;
            popupLevel = PopupLevel.Missions;

            // Mission list: show the Back button so the player can return to the module list.
            if (popupBackButton != null) { popupBackButton.gameObject.SetActive(HasMultipleModules(FindLocation(activePopupLocationId))); }

            if (popupTitleLabel != null)
            {
                popupTitleLabel.text = module.Title;
            }

            string nextMissionId = ResolveNextMissionId();
            int index = 1;

            if (module.MissionIds != null)
            {
                foreach (var missionId in module.MissionIds)
                {
                    MissionInfo mission = Missions.GetMission(missionId);
                    if (mission == null)
                    {
                        continue;
                    }

                    var row = Instantiate(moduleRowPrefab, popupModuleList);
                    row.name = $"PopupMissionRow_{missionId}";

                    MissionLockState lockState = Progress != null
                        ? Progress.GetLockState(missionId)
                        : MissionLockState.Unlocked;

                    row.Bind(index++, mission, lockState, Progress?.GetRating(missionId),
                        missionId == nextMissionId, OnPopupMissionSelected);

                    spawnedPopupRows.Add(row);
                }
            }

            locationPopup.SetActive(true);
            mapWorld?.SetInteractionEnabled(false);
            popupSelectId = nextMissionId;
            if (PadInput.Active) SelectPopupRow(nextMissionId);
            if (Services.Training != null && module.MissionIds != null) RevealNewMissions(module.MissionIds.ToList());
        }

        private void OnPopupMissionSelected(string missionId)
        {
            Debug.Log($"[MissionMapScreen] Mission selected from popup: '{missionId}'.");
            GoToMissionBriefing(missionId);
        }

        private void GoToMissionBriefing(string missionId)
        {
            string locationId = activePopupLocationId;
            ClosePopup();
            Flow.GoTo(ScreenId.Briefing, ScreenContext.ForMission(missionId, locationId));
        }

        /// <summary>Closes the picker, re-enables map interaction, and pulls the camera back out.</summary>
        /// <summary>UI Back button: from a module's mission list, step back to the module list;
        /// from the module list itself, just close the popup.</summary>
        private void PopupBack()
        {
            if (popupLevel == PopupLevel.Missions && HasMultipleModules(FindLocation(activePopupLocationId)))
            {
                MapLocation loc = FindLocation(activePopupLocationId);
                if (loc != null)
                {
                    OpenPopup(loc);
                    return;
                }
            }

            ClosePopup();
        }

        private bool HasMultipleModules(MapLocation location)=>location?.MissionIds!=null && location.MissionIds.Count(id=>Missions.GetModule(id)!=null)>1;

        private void SetPopupSubtitle(string text)
        {
            var label = locationPopup?.GetComponentsInChildren<Text>(true)
                .FirstOrDefault(item => item.name == "PopupSubtitle");
            if (label != null) label.text = text;
        }

        public void ClosePopup()
        {
            ClearPopupRows();
            activePopupLocationId = null;
            activePopupModuleId = null;
            popupLevel = PopupLevel.None;
            if (popupBackButton != null) { popupBackButton.gameObject.SetActive(false); }

            if (locationPopup != null)
            {
                locationPopup.SetActive(false);
            }

            if (mapWorld != null && IsShown)
            {
                mapWorld.SetInteractionEnabled(true);
                mapWorld.ReturnToOverview();
            }
        }

        private void ClearPopupRows()
        {
            foreach (var row in spawnedPopupRows)
            {
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            spawnedPopupRows.Clear();
        }

        // -- Locked tooltip ----------------------------------------------------------------------

        private void ShowLockedTooltip(MapLocation location)
        {
            if (lockedTooltip == null)
            {
                return;
            }

            string requirement = null;
            if (Progress != null && location.MissionIds != null && location.MissionIds.Length > 0)
            {
                ModuleInfo firstModule = Missions.GetModule(location.MissionIds[0]);
                if (firstModule != null && firstModule.MissionIds != null && firstModule.MissionIds.Count > 0)
                {
                    requirement = Progress.GetUnlockRequirement(firstModule.MissionIds[0]);
                }
            }

            if (lockedTooltipLabel != null)
            {
                lockedTooltipLabel.text = string.IsNullOrEmpty(requirement)
                    ? $"{location.DisplayName} — Locked"
                    : $"{location.DisplayName} — {requirement}";
            }

            lockedTooltip.SetActive(true);

            if (tooltipRoutine != null)
            {
                StopCoroutine(tooltipRoutine);
            }

            tooltipRoutine = StartCoroutine(HideTooltipAfterDelay());
        }

        private IEnumerator HideTooltipAfterDelay()
        {
            yield return new WaitForSecondsRealtime(lockedTooltipSeconds);
            HideLockedTooltip();
        }

        private void HideLockedTooltip()
        {
            if (tooltipRoutine != null)
            {
                StopCoroutine(tooltipRoutine);
                tooltipRoutine = null;
            }

            if (lockedTooltip != null)
            {
                lockedTooltip.SetActive(false);
            }
        }

        // -- Subscriptions -----------------------------------------------------------------------

        private void RefreshRank()
        {
            if (Progress == null)
            {
                return;
            }

            if (rankLabel != null)
            {
                rankLabel.text = Progress.RankTitle;
            }

            if (xpLabel != null)
            {
                xpLabel.text = $"{Progress.TotalXp} XP";
            }

            if (rankBarView != null)
            {
                rankBarView.SetValue(Progress.RankProgress01);
            }
        }

        private void SubscribeToMap()
        {
            if (isSubscribedToMap || mapWorld == null)
            {
                return;
            }

            mapWorld.FocusChanged += HandleFocusChanged;
            mapWorld.LocationActivated += HandleLocationActivated;
            mapWorld.LockedLocationTapped += HandleLockedTapped;
            mapWorld.PadFocusChanged += HandlePadFocusChanged;
            isSubscribedToMap = true;
        }

        private void UnsubscribeFromMap()
        {
            if (!isSubscribedToMap || mapWorld == null)
            {
                return;
            }

            mapWorld.FocusChanged -= HandleFocusChanged;
            mapWorld.LocationActivated -= HandleLocationActivated;
            mapWorld.LockedLocationTapped -= HandleLockedTapped;
            mapWorld.PadFocusChanged -= HandlePadFocusChanged;
            isSubscribedToMap = false;
        }

        private void SubscribeToProgress()
        {
            if (isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged += Refresh;
            isSubscribedToProgress = true;
        }

        private void UnsubscribeFromProgress()
        {
            if (!isSubscribedToProgress || Progress == null)
            {
                return;
            }

            Progress.OnProgressChanged -= Refresh;
            isSubscribedToProgress = false;
        }
    }
}
