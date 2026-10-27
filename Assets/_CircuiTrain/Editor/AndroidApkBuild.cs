using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Builds the APK the phone installs, Builds/Android/CircuiTrain.apk, from the scenes in the
    /// build settings. When the project is not on Android yet it switches first (every asset is
    /// imported again for Android, which takes a while) and builds once the Editor has reloaded.
    /// Request file: Temp/circuitrain-android-build.request (progress and result in
    /// Temp/circuitrain-android-build.txt).
    /// </summary>
    [InitializeOnLoad]
    public static class AndroidApkBuild
    {
        const string Request = "Temp/circuitrain-android-build.request";
        const string Pending = "Temp/circuitrain-android-build.pending";
        const string Report = "Temp/circuitrain-android-build.txt";
        const string ApkPath = "Builds/Android/CircuiTrain.apk";

        static AndroidApkBuild() => EditorApplication.update += Poll;

        static void Poll()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(Request))
            {
                File.Delete(Request);
                Begin();
            }
            else if (File.Exists(Pending) && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                File.Delete(Pending);
                Build();
            }
        }

        [MenuItem("CircuiTrain/VR/Build Android APK")]
        public static void Begin()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                Build();
                return;
            }

            File.WriteAllText(Report, "SWITCHING to Android " + DateTime.Now + "\n");
            File.WriteAllText(Pending, "build");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                File.Delete(Pending);
                File.WriteAllText(Report, "FAILED could not switch to Android\n");
            }
        }

        /// <summary>
        /// The videos (the intro and the home screen's logo loop) as VP8 on Android: some phones draw the
        /// H.264 original as black, while Unity's own VP8 copy plays everywhere. Made once, at import.
        /// </summary>
        static void TranscodeLogoForAndroid()
        {
            foreach (var video in new[] { "Assets/_CircuiTrain/Resources/Dashboard/logo_loop.mp4", "Assets/_CircuiTrain/Resources/Dashboard/intro_wordmark.mp4" })
            {
                if (!(AssetImporter.GetAtPath(video) is UnityEditor.VideoClipImporter importer)) continue;
                var current = importer.GetTargetSettings("Android");
                if (current != null && current.enableTranscoding && current.codec == UnityEditor.VideoCodec.VP8) continue;
                var settings = importer.defaultTargetSettings;
                settings.enableTranscoding = true;
                settings.codec = UnityEditor.VideoCodec.VP8;
                importer.SetTargetSettings("Android", settings);
                importer.SaveAndReimport();
            }
        }

        static void Build()
        {
            File.WriteAllText(Report, "BUILDING " + DateTime.Now + "\n");
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                // The bolt is the app's icon on the phone.
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_CircuiTrain/Art/UI/Brand/AppIcon.png");
                if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                // The name under the icon and the version the phone shows. The package id stays
                // com.circuitrain.game, so a new APK installs over the old one and keeps its progress.
                PlayerSettings.productName = "CircuiTrain";
                PlayerSettings.bundleVersion = "1.0.0";
                PlayerSettings.Android.bundleVersionCode = Math.Max(PlayerSettings.Android.bundleVersionCode, 2);
                TranscodeLogoForAndroid();
                Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = ApkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                };
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                var text = new StringBuilder();
                long bytes = File.Exists(ApkPath) ? new FileInfo(ApkPath).Length : 0;
                text.AppendLine($"{(summary.result == BuildResult.Succeeded ? "SUCCEEDED" : "FAILED")} {summary.result} in {summary.totalTime:hh\\:mm\\:ss}, " +
                    $"{bytes / 1048576f:0.0} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings");
                text.AppendLine(Path.GetFullPath(ApkPath));
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error || message.type == LogType.Exception) text.AppendLine("[" + step.name + "] " + message.content);
                    }
                }

                File.WriteAllText(Report, text.ToString());
            }
            catch (Exception ex)
            {
                File.WriteAllText(Report, "FAILED\n" + ex);
            }
        }
    }
}
