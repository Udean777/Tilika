using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tilika.Editor
{
    /// <summary>
    /// Scripted Android APK builder for batchmode and menu builds.
    /// </summary>
    public static class TilikaAndroidBuilder
    {
        private const string OutputApkPath = "Builds/Tilika_AR_Test.apk";

        /// <summary>
        /// Builds the Android APK containing all Tilika scenes to Builds/Tilika_AR_Test.apk.
        /// </summary>
        [MenuItem("Tilika/Build Android APK")]
        public static void BuildApk()
        {
            string fullOutputDir = Path.GetDirectoryName(Path.GetFullPath(OutputApkPath));
            if (!string.IsNullOrEmpty(fullOutputDir) && !Directory.Exists(fullOutputDir))
            {
                Directory.CreateDirectory(fullOutputDir);
            }

            string[] scenes =
            {
                "Assets/_Project/Scenes/01_MainMenu.unity",
                "Assets/_Project/Scenes/02_AR_Markerless.unity",
                "Assets/_Project/Scenes/03_AR_ScanMitra.unity",
            };

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[TilikaAndroidBuilder] APK build succeeded: {OutputApkPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                Debug.LogError($"[TilikaAndroidBuilder] APK build failed: {summary.result}, errors={summary.totalErrors}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
