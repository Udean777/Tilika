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

        /// <summary>
        /// Builds split Android APKs per CPU architecture for CI release workflows when APK size exceeds threshold.
        /// Reads optional CLI arguments: -customBuildPath, -buildVersion, -androidVersionCode.
        /// </summary>
        public static void BuildApkSplitPerAbi()
        {
            string outputPath = GetCliArg("-customBuildPath") ?? OutputApkPath;
            string version = GetCliArg("-buildVersion");
            string versionCodeRaw = GetCliArg("-androidVersionCode");

            string fullOutputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(fullOutputDir) && !Directory.Exists(fullOutputDir))
            {
                Directory.CreateDirectory(fullOutputDir);
            }

            if (!string.IsNullOrEmpty(version))
            {
                PlayerSettings.bundleVersion = version;
            }

            if (int.TryParse(versionCodeRaw, out int versionCode) && versionCode > 0)
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            bool previousSplitSetting = PlayerSettings.Android.buildApkPerCpuArchitecture;
            bool previousAppBundleSetting = EditorUserBuildSettings.buildAppBundle;

            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.buildApkPerCpuArchitecture = true;

                string[] scenes =
                {
                    "Assets/_Project/Scenes/01_MainMenu.unity",
                    "Assets/_Project/Scenes/02_AR_Markerless.unity",
                    "Assets/_Project/Scenes/03_AR_ScanMitra.unity",
                };

                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log($"[TilikaAndroidBuilder] Split ABI APK build succeeded: {outputPath}");
                }
                else
                {
                    Debug.LogError($"[TilikaAndroidBuilder] Split ABI APK build failed: {summary.result}, errors={summary.totalErrors}");
                    if (Application.isBatchMode)
                    {
                        EditorApplication.Exit(1);
                    }
                }
            }
            finally
            {
                PlayerSettings.Android.buildApkPerCpuArchitecture = previousSplitSetting;
                EditorUserBuildSettings.buildAppBundle = previousAppBundleSetting;
            }
        }

        private static string GetCliArg(string argName)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
