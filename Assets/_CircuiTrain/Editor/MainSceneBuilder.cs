using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CircuiTrain.Session;
using CircuiTrain.UI;
using CircuiTrain.UI.Audio;
using CircuiTrain.UI.Mock;
using CircuiTrain.UI.Screens;
using CircuiTrain.UI.Style;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds (or rebuilds) the single-scene UI shell: every screen as a sibling panel under one
    /// Canvas, driven by a <see cref="ScreenFlowController"/> and fed by the mock data providers.
    /// Safe to re-run — each build starts from a fresh empty scene and overwrites the saved file.
    ///
    /// <para>
    /// Layout lives in code rather than scene YAML so it stays reviewable as a diff. This
    /// superseded an earlier scene-per-screen builder, whose two scenes and controllers have
    /// since been deleted.
    /// </para>
    ///
    /// <para>
    /// Each screen is built by a partial of this class in its own file. Screens not yet built are
    /// simply absent — <see cref="ScreenFlowController"/> logs a warning and stays put when asked
    /// to navigate to one.
    /// </para>
    /// </summary>
    public static partial class MainSceneBuilder
    {
        private const string MainScenePath = "Assets/_CircuiTrain/Scenes/Main.unity";
        private const string UiPrefabFolder = "Assets/_CircuiTrain/Prefabs/UI";

        [MenuItem("CircuiTrain/Setup/Build Main Scene")]
        public static void BuildMainScene()
        {
            // The visual pass drives every colour, sprite, and metric from the style kit, so the
            // scene cannot be built without it. Check before creating the new scene, so a missing
            // kit does not discard whatever the user currently has open.
            if (UiStyleKitBuilder.LoadStyleKit() == null)
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Re-resolve the kit now that the new scene exists. Creating a scene can unload assets
            // that nothing in the outgoing scene referenced, which leaves the earlier handle
            // pointing at a destroyed native object — it still passes a null check from managed
            // code, but every reference serialized from it lands as null.
            var kit = UiStyleKitBuilder.LoadStyleKit();
            if (kit == null)
            {
                Debug.LogError("[MainSceneBuilder] The style kit went missing while creating the scene. Aborting.");
                return;
            }

            try
            {
                BuildSceneContents(scene, kit);
            }
            catch (System.Exception ex)
            {
                // A throw part-way through leaves a new, unsaved scene holding some objects but no
                // ScreenFlowController — every screen sits hidden and Play mode renders nothing at
                // all. That reads as "the UI is broken" rather than "the build failed", so say so.
                Debug.LogException(ex);
                Debug.LogError(
                    "[MainSceneBuilder] BUILD FAILED — the scene is half-built and was NOT saved. " +
                    "Do not press Play on it; the screens exist but nothing shows them. " +
                    "Fix the exception above and re-run CircuiTrain > Setup > Build UI Shell Scene.");
            }
        }

        /// <summary>
        /// Populates the freshly created scene. Separated from the menu entry point so a failure
        /// anywhere in here is caught and reported rather than leaving a silently broken scene.
        /// </summary>
        private static void BuildSceneContents(Scene scene, UIStyleKit kit)
        {
            UiBuildKit.CreateMainCamera();
            UiBuildKit.CreateEventSystem();
            UiBuildKit.EnsureFolder(UiPrefabFolder);

            // -- Services ------------------------------------------------------------------------
            var servicesGo = new GameObject("UiServices",
                typeof(UiServices),
                typeof(MockMissionDataProvider),
                typeof(MockPlayerProgressProvider),
                typeof(MockSessionStateProvider));

            var services = servicesGo.GetComponent<UiServices>();
            var missionProvider = servicesGo.GetComponent<MockMissionDataProvider>();
            var progressProvider = servicesGo.GetComponent<MockPlayerProgressProvider>();
            var sessionProvider = servicesGo.GetComponent<MockSessionStateProvider>();
            var drillProvider = servicesGo.AddComponent<StaticDailyDrillProvider>();

            UiBuildKit.Configure(services, so =>
            {
                UiBuildKit.SetRef(so, "missionDataProviderSource", missionProvider);
                UiBuildKit.SetRef(so, "playerProgressProviderSource", progressProvider);
                UiBuildKit.SetRef(so, "sessionStateProviderSource", sessionProvider);
                UiBuildKit.SetRef(so, "dailyDrillProviderSource", drillProvider);
            });

            UiBuildKit.Configure(progressProvider, so => UiBuildKit.SetRef(so, "missionDataProviderSource", missionProvider));
            UiBuildKit.Configure(sessionProvider, so => UiBuildKit.SetRef(so, "missionDataProviderSource", missionProvider));
            UiBuildKit.Configure(drillProvider, so =>
            {
                UiBuildKit.SetRef(so, "missionDataProviderSource", missionProvider);
                UiBuildKit.SetRef(so, "playerProgressProviderSource", progressProvider);
            });

            // Checkpoints and UI sound live alongside the providers. Both are scene services with no
            // visual of their own, so they belong on the services object rather than the canvas.
            var checkpoints = servicesGo.AddComponent<CheckpointManager>();
            UiBuildKit.Configure(checkpoints, so => UiBuildKit.SetRef(so, "services", services));

            var soundDirector = servicesGo.AddComponent<UiSoundDirector>();
            UiBuildKit.Configure(soundDirector, so =>
            {
                UiBuildKit.SetRef(so, "kit", UiSoundKitBuilder.Build());
                UiBuildKit.SetRef(so, "services", services);
            });

            // -- Screens -------------------------------------------------------------------------
            var canvasRoot = UiBuildKit.CreateCanvasRoot();
            var canvas = canvasRoot.transform;

            // Added before the screens so BuildHubScreen can hold a reference to it: the Hub spawns
            // its drill rows after this sweep runs and has to re-bind them itself.
            var soundBinder = canvasRoot.gameObject.AddComponent<UiSoundBinder>();
            UiBuildKit.Configure(soundBinder, so => UiBuildKit.SetRef(so, "director", soundDirector));

            var screens = new List<UiScreen>
            {
                BuildLoginScreen(canvas),
                BuildMainMenuScreen(canvas, kit),
                BuildMissionMapScreen(canvas, kit),
                BuildBriefingScreen(canvas),
                BuildHudScreen(canvas, sessionProvider),
                BuildHubScreen(canvas, kit, soundBinder),
                BuildCompleteScreen(canvas),
                BuildFailedScreen(canvas),
                BuildStubScreen(canvas, "Screen_Options", ScreenId.Options, "Options",
                    "Audio, comfort, and accessibility settings will live here."),
                BuildStubScreen(canvas, "Screen_Handbook", ScreenId.Handbook, "Handbook",
                    "The PEC reference handbook will live here."),
                BuildStubScreen(canvas, "Screen_Credits", ScreenId.Credits, "Credits",
                    "Project credits and attributions will live here.")
            };

            var hudRoot = screens.Find(screen => screen is HudScreen)?.transform;
            ApplyHudKitSkin(hudRoot, kit);

            // Above the screens, below the fade: pausing must cover the HUD but a screen transition
            // must still be able to fade over the pause overlay.
            BuildPauseOverlay(canvas, hudRoot, kit, services, checkpoints, soundDirector);

            // Last child so it draws over every screen.
            var fadeOverlay = UiBuildKit.CreateFadeOverlay(canvas);

            soundBinder.Rebind();

            // -- Flow controller -----------------------------------------------------------------
            var flowGo = new GameObject("ScreenFlowController", typeof(ScreenFlowController));
            var flow = flowGo.GetComponent<ScreenFlowController>();

            UiBuildKit.Configure(flow, so =>
            {
                UiBuildKit.SetRef(so, "services", services);
                UiBuildKit.SetRef(so, "fadeOverlay", fadeOverlay);
                UiBuildKit.SetEnum(so, "initialScreen", (int)ScreenId.Login);
                UiBuildKit.SetFloat(so, "fadeSeconds", 0.15f);
                UiBuildKit.SetObjectList(so, "screens", screens);
            });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            RegisterSceneInBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MainSceneBuilder] Saved '{MainScenePath}' with {screens.Count} screen(s).");

            ValidateMainScene();

            AssertSceneIsPlayable();
        }

        private static void RegisterSceneInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path))
            {
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log($"[MainSceneBuilder] Registered '{path}' in Build Settings.");
        }

        /// <summary>
        /// Confirms the scene can actually show something. A scene with screens but no controller,
        /// or a controller with no screens, renders completely blank at runtime with no error.
        /// </summary>
        private static void AssertSceneIsPlayable()
        {
            var flows = Object.FindObjectsByType<ScreenFlowController>(FindObjectsInactive.Include);
            var screens = Object.FindObjectsByType<UiScreen>(FindObjectsInactive.Include);

            if (flows.Length == 0)
            {
                Debug.LogError("[MainSceneBuilder] No ScreenFlowController in the built scene — nothing would ever be shown.");
                return;
            }

            if (screens.Length == 0)
            {
                Debug.LogError("[MainSceneBuilder] No screens in the built scene.");
                return;
            }

            Debug.Log($"[MainSceneBuilder] Scene is playable: {screens.Length} screen(s), 1 flow controller.");
        }

        // -- Validation --------------------------------------------------------------------------

        /// <summary>
        /// Checks the currently-open shell scene for the failure this builder is most likely to
        /// produce: a serialized reference the builder forgot to wire, which would otherwise show
        /// up as a silently dead button at runtime.
        ///
        /// <para>
        /// Runs automatically after a build, and available on its own from the menu so it can be
        /// re-run after hand-editing the scene.
        /// </para>
        /// </summary>
        [MenuItem("CircuiTrain/Setup/Validate Main Scene")]
        public static void ValidateMainScene()
        {
            var problems = new List<string>();
            int componentsChecked = 0;

            Scene scene = SceneManager.GetActiveScene();

            var services = Object.FindObjectsByType<UiServices>(FindObjectsInactive.Include);
            if (services.Length != 1)
            {
                problems.Add($"Expected exactly one UiServices in the scene, found {services.Length}.");
            }

            var flows = Object.FindObjectsByType<ScreenFlowController>(FindObjectsInactive.Include);
            if (flows.Length != 1)
            {
                problems.Add($"Expected exactly one ScreenFlowController in the scene, found {flows.Length}.");
            }

            // Every screen present must be registered with the controller, or it is unreachable.
            var screensInScene = Object.FindObjectsByType<UiScreen>(FindObjectsInactive.Include);
            if (flows.Length == 1)
            {
                var registered = new List<UiScreen>();
                var so = new SerializedObject(flows[0]);
                var list = so.FindProperty("screens");

                if (list != null)
                {
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        if (list.GetArrayElementAtIndex(i).objectReferenceValue is UiScreen screen)
                        {
                            registered.Add(screen);
                        }
                    }
                }

                var seenIds = new HashSet<ScreenId>();
                foreach (var screen in registered)
                {
                    if (!seenIds.Add(screen.Id))
                    {
                        problems.Add($"Two screens are registered as '{screen.Id}' — the second is unreachable.");
                    }
                }

                foreach (var screen in screensInScene)
                {
                    if (!registered.Contains(screen))
                    {
                        problems.Add($"Screen '{screen.name}' ({screen.Id}) exists in the scene but is not registered with ScreenFlowController.");
                    }
                }
            }

            // Unassigned serialized references on this project's UI components.
            foreach (var screen in screensInScene)
            {
                componentsChecked += CheckComponentReferences(screen, problems);
            }

            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (behaviour is UiScreen)
                {
                    continue;
                }

                string ns = behaviour.GetType().Namespace;
                if (string.IsNullOrEmpty(ns) || !ns.StartsWith("CircuiTrain.UI"))
                {
                    continue;
                }

                componentsChecked += CheckComponentReferences(behaviour, problems);
            }

            // Row and card prefabs are instantiated at runtime, so the scene sweep never sees them.
            componentsChecked += CheckUiPrefabs(problems);

            Report(scene.name, componentsChecked, screensInScene.Length, problems);
        }

        /// <summary>
        /// Checks every prefab the shell instantiates at runtime. These never appear in the scene,
        /// so an unwired reference on one would otherwise only surface as a broken row in play mode.
        /// </summary>
        private static int CheckUiPrefabs(List<string> problems)
        {
            int checkedCount = 0;

            if (!AssetDatabase.IsValidFolder(UiPrefabFolder))
            {
                problems.Add($"UI prefab folder '{UiPrefabFolder}' does not exist — the builder did not run to completion.");
                return 0;
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { UiPrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null)
                    {
                        problems.Add($"Prefab '{path}' has a missing script component.");
                        continue;
                    }

                    string ns = behaviour.GetType().Namespace;
                    if (string.IsNullOrEmpty(ns) || !ns.StartsWith("CircuiTrain.UI"))
                    {
                        continue;
                    }

                    checkedCount += CheckComponentReferences(behaviour, problems);
                }
            }

            return checkedCount;
        }

        /// <summary>
        /// Walks a component's serialized properties and records every unassigned object reference.
        /// Returns 1 so callers can count how much was actually inspected.
        /// </summary>
        private static int CheckComponentReferences(MonoBehaviour behaviour, List<string> problems)
        {
            var so = new SerializedObject(behaviour);
            var iterator = so.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;

                if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                if (iterator.objectReferenceValue != null)
                {
                    continue;
                }

                if (IsOptional(behaviour.GetType(), iterator.propertyPath))
                {
                    continue;
                }

                problems.Add($"{behaviour.GetType().Name} at '{HierarchyPath(behaviour.transform)}': '{iterator.propertyPath}' is unassigned.");
            }

            return 1;
        }

        /// <summary>
        /// True when the field carries <see cref="OptionalReferenceAttribute"/>. Components declare
        /// their own optional references rather than the validator keeping a list that would drift.
        /// </summary>
        private static bool IsOptional(System.Type componentType, string propertyPath)
        {
            // Array elements arrive as "field.Array.data[0]"; the attribute lives on the field.
            int dot = propertyPath.IndexOf('.');
            string fieldName = dot >= 0 ? propertyPath.Substring(0, dot) : propertyPath;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            for (System.Type type = componentType; type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, flags);
                if (field != null)
                {
                    return field.IsDefined(typeof(OptionalReferenceAttribute), true);
                }
            }

            return false;
        }

        /// <summary>Full scene path to a transform, so two objects sharing a name stay distinguishable.</summary>
        private static string HierarchyPath(Transform transform)
        {
            var sb = new StringBuilder(transform.name);
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
            {
                sb.Insert(0, parent.name + "/");
            }

            return sb.ToString();
        }

        private static void Report(string sceneName, int componentsChecked, int screenCount, List<string> problems)
        {
            if (problems.Count == 0)
            {
                Debug.Log($"[MainSceneBuilder] VALIDATION PASSED — scene '{sceneName}', " +
                          $"{screenCount} screen(s), {componentsChecked} component(s) checked, no unassigned references.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[MainSceneBuilder] VALIDATION FAILED — {problems.Count} problem(s) in scene '{sceneName}':");
            foreach (var problem in problems)
            {
                sb.AppendLine($"  • {problem}");
            }

            Debug.LogError(sb.ToString());
        }
    }
}
