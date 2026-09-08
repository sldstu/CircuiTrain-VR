using System.Collections.Generic;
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
    /// Applies the UI kits, the Hub, the pause system, and UI sound to the scene that is
    /// <b>currently open</b>, additively.
    ///
    /// <para>
    /// This exists because <see cref="MainSceneBuilder"/>'s "Build Main Scene" starts from an empty
    /// scene and overwrites <c>Main.unity</c>. That scene now holds hand-placed work — the mission
    /// map nodes among it — which a rebuild would destroy. So the same builder functions are called
    /// here against the live scene instead, and nothing existing is removed.
    /// </para>
    ///
    /// <para>
    /// Every step checks for what it would add before adding it, so the retrofit can be run twice
    /// without producing two Hubs, two pause overlays, or a stack of duplicate components.
    /// </para>
    /// </summary>
    public static class UiKitRetrofit
    {
        [MenuItem("CircuiTrain/Setup/Retrofit UI Kits Into Open Scene", priority = 40)]
        public static void Retrofit()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[UiKitRetrofit] No saved scene is open. Open Main.unity first.");
                return;
            }

            UIStyleKit kit = UiStyleKitBuilder.LoadStyleKit();
            if (kit == null)
            {
                return;
            }

            // The sprites must be imported with their slice borders before anything is dressed with
            // them, or every panel comes out stretched.
            UiKitSprites.ImportAll();

            var services = Object.FindAnyObjectByType<UiServices>();
            var flow = Object.FindAnyObjectByType<ScreenFlowController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();

            if (services == null || flow == null || canvas == null)
            {
                Debug.LogError("[UiKitRetrofit] The open scene has no UiServices, ScreenFlowController, or Canvas. " +
                               "This tool retrofits the built UI shell; it does not create it.");
                return;
            }

            var log = new List<string>();

            UiSoundDirector director = EnsureSound(services, log);
            CheckpointManager checkpoints = EnsureCheckpoints(services, log);
            EnsureDrillProvider(services, log);

            UiSoundBinder binder = EnsureBinder(canvas, director, log);

            Transform hudRoot = FindScreen<HudScreen>()?.transform;
            if (hudRoot != null && MainSceneBuilder.ApplyHudKitSkin(hudRoot, kit))
            {
                log.Add("HUD re-skinned with the HUD kit");
            }

            var screens = ReadScreens(flow);

            EnsureHub(canvas.transform, kit, binder, screens, log);
            EnsureHandbookStub(canvas.transform, screens, log);
            EnsurePauseOverlay(canvas.transform, hudRoot, kit, services, checkpoints, director, log);

            WriteScreens(flow, screens);
            KeepFadeOverlayLast(canvas.transform);

            int bound = binder != null ? binder.Rebind() : 0;
            log.Add($"{bound} button(s) newly bound to UI sound");

            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log($"[UiKitRetrofit] Retrofitted '{scene.name}':\n  - " + string.Join("\n  - ", log) +
                      "\n\nThe scene is dirty but NOT saved — look it over, then save.");
        }

        // -- Scene services --------------------------------------------------------------------------

        private static UiSoundDirector EnsureSound(UiServices services, List<string> log)
        {
            var director = Object.FindAnyObjectByType<UiSoundDirector>();
            UiSoundKit soundKit = UiSoundKitBuilder.Build();

            if (director == null)
            {
                director = services.gameObject.AddComponent<UiSoundDirector>();
                log.Add("added UiSoundDirector to UiServices");
            }

            UiBuildKit.Configure(director, so =>
            {
                UiBuildKit.SetRef(so, "kit", soundKit);
                UiBuildKit.SetRef(so, "services", services);
            });

            return director;
        }

        private static CheckpointManager EnsureCheckpoints(UiServices services, List<string> log)
        {
            var checkpoints = Object.FindAnyObjectByType<CheckpointManager>();

            if (checkpoints == null)
            {
                checkpoints = services.gameObject.AddComponent<CheckpointManager>();
                log.Add("added CheckpointManager to UiServices");
            }

            UiBuildKit.Configure(checkpoints, so => UiBuildKit.SetRef(so, "services", services));
            return checkpoints;
        }

        /// <summary>
        /// Gives <see cref="UiServices"/> a daily-drill provider. The drills are generated from the
        /// real mission catalog, so the Hub shows actual competency objectives rather than invented
        /// copy — the list is static per day, which is what the adviser asked for.
        /// </summary>
        private static void EnsureDrillProvider(UiServices services, List<string> log)
        {
            var drills = Object.FindAnyObjectByType<StaticDailyDrillProvider>();

            if (drills == null)
            {
                drills = services.gameObject.AddComponent<StaticDailyDrillProvider>();
                log.Add("added StaticDailyDrillProvider to UiServices");
            }

            var missions = Object.FindAnyObjectByType<MockMissionDataProvider>();
            var progress = Object.FindAnyObjectByType<MockPlayerProgressProvider>();

            UiBuildKit.Configure(drills, so =>
            {
                UiBuildKit.SetRef(so, "missionDataProviderSource", missions);
                UiBuildKit.SetRef(so, "playerProgressProviderSource", progress);
            });

            UiBuildKit.Configure(services, so => UiBuildKit.SetRef(so, "dailyDrillProviderSource", drills));
        }

        private static UiSoundBinder EnsureBinder(Canvas canvas, UiSoundDirector director, List<string> log)
        {
            var binder = Object.FindAnyObjectByType<UiSoundBinder>();

            if (binder == null)
            {
                binder = canvas.gameObject.AddComponent<UiSoundBinder>();
                log.Add("added UiSoundBinder to the Canvas");
            }

            UiBuildKit.Configure(binder, so => UiBuildKit.SetRef(so, "director", director));
            return binder;
        }

        // -- Screens ---------------------------------------------------------------------------------

        private static void EnsureHub(Transform canvas, UIStyleKit kit, UiSoundBinder binder,
            List<UiScreen> screens, List<string> log)
        {
            if (FindScreen<HubScreen>() != null || canvas.Find("Screen_Hub") != null)
            {
                log.Add("Screen_Hub already present — left alone");
                return;
            }

            UiScreen hub = MainSceneBuilder.BuildHubScreen(canvas, kit, binder);
            screens.Add(hub);
            log.Add("built Screen_Hub (sidebar: Missions, Handbook, Options, Exit)");
        }

        private static void EnsureHandbookStub(Transform canvas, List<UiScreen> screens, List<string> log)
        {
            if (canvas.Find("Screen_Handbook") != null)
            {
                return;
            }

            UiScreen handbook = MainSceneBuilder.BuildHandbookStub(canvas);
            screens.Add(handbook);
            log.Add("built Screen_Handbook stub (the Hub's HANDBOOK entry needs a destination)");
        }

        private static void EnsurePauseOverlay(Transform canvas, Transform hudRoot, UIStyleKit kit,
            UiServices services, CheckpointManager checkpoints, UiSoundDirector director, List<string> log)
        {
            if (Object.FindAnyObjectByType<PauseOverlay>() != null)
            {
                log.Add("PauseOverlay already present — left alone");
                return;
            }

            MainSceneBuilder.BuildPauseOverlay(canvas, hudRoot, kit, services, checkpoints, director);
            log.Add("built PauseOverlay (Resume / Retry from Checkpoint / Retry Mission) and the HUD pause control");
        }

        // -- Flow controller plumbing ----------------------------------------------------------------

        /// <summary>
        /// Finds a screen anywhere in the open scene, including inactive ones — every screen but the
        /// initial one is inactive at rest, so an active-only search would find almost nothing.
        /// </summary>
        private static T FindScreen<T>() where T : UiScreen
        {
            return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        /// <summary>
        /// Reads <c>ScreenFlowController.screens</c>. The list is private and serialized, so it is
        /// read and written through <see cref="SerializedObject"/> rather than by widening the
        /// field's access just for this tool.
        /// </summary>
        private static List<UiScreen> ReadScreens(ScreenFlowController flow)
        {
            var result = new List<UiScreen>();
            var so = new SerializedObject(flow);
            SerializedProperty list = so.FindProperty("screens");

            if (list == null)
            {
                Debug.LogError("[UiKitRetrofit] ScreenFlowController has no 'screens' field — did it get renamed?");
                return result;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                var screen = list.GetArrayElementAtIndex(i).objectReferenceValue as UiScreen;
                if (screen != null)
                {
                    result.Add(screen);
                }
            }

            return result;
        }

        private static void WriteScreens(ScreenFlowController flow, List<UiScreen> screens)
        {
            UiBuildKit.Configure(flow, so => UiBuildKit.SetObjectList(so, "screens", screens));
        }

        /// <summary>
        /// Puts the fade overlay back at the end of the canvas. Anything added above just now would
        /// otherwise draw over the fade and the transition would look broken.
        /// </summary>
        private static void KeepFadeOverlayLast(Transform canvas)
        {
            for (int i = 0; i < canvas.childCount; i++)
            {
                Transform child = canvas.GetChild(i);
                if (child.name == "Overlay_Fade")
                {
                    child.SetAsLastSibling();
                    return;
                }
            }
        }
    }
}
