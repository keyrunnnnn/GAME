#if UNITY_EDITOR
using System;
using HillDrive.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Task 0.5: Auto-increments bundleVersionCode, writes Resources/BuildInfo.asset,
    /// and provides Dev APK / Release AAB build menu entries.
    /// </summary>
    public class BuildIdentityProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 1;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            int nextCode = PlayerSettings.Android.bundleVersionCode + 1;
            PlayerSettings.Android.bundleVersionCode = nextCode;
            PlayerSettings.bundleVersion = $"0.9.{nextCode}";

            var info = AssetDatabase.LoadAssetAtPath<BuildInfo>("Assets/Resources/BuildInfo.asset");
            if (info == null)
            {
                info = ScriptableObject.CreateInstance<BuildInfo>();
                AssetDatabase.CreateAsset(info, "Assets/Resources/BuildInfo.asset");
            }

            info.versionCode = nextCode;
            info.bundleVersion = PlayerSettings.bundleVersion;
            info.buildTimeUtc = DateTime.UtcNow.ToString("dd-MMM HH:mm") + " UTC";
            info.gitShortHash = ResolveGitShortHash();
            info.scriptingBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android).ToString();
            info.isDevelopment = (report.summary.options & BuildOptions.Development) != 0;

            EditorUtility.SetDirty(info);
            AssetDatabase.SaveAssets();
            Debug.Log($"[HD/Build] Prepared {info.FormatDisplayString()} (Dev={info.isDevelopment})");
        }

        private static string ResolveGitShortHash()
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "rev-parse --short HEAD",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using (var proc = System.Diagnostics.Process.Start(psi))
                {
                    string outStr = proc?.StandardOutput.ReadToEnd()?.Trim();
                    proc?.WaitForExit(1500);
                    if (!string.IsNullOrEmpty(outStr)) return outStr;
                }
            }
            catch { }
            return "local";
        }

        [MenuItem("HillDrive/Build/Dev APK")]
        public static void BuildDevApk()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            string outPath = $"Builds/Android/HillDrive_0.9.{PlayerSettings.Android.bundleVersionCode + 1}_dev.apk";
            var opts = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };
            BuildPipeline.BuildPlayer(opts);
        }

        [MenuItem("HillDrive/Build/Release AAB")]
        public static void BuildReleaseAab()
        {
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            string outPath = $"Builds/Android/HillDrive_0.9.{PlayerSettings.Android.bundleVersionCode + 1}_release.aab";
            var opts = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildPipeline.BuildPlayer(opts);
        }

        public static void BuildReleaseApkBatch()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);

            string outPath = $"Builds/Android/HillDrive_0.9.{PlayerSettings.Android.bundleVersionCode + 1}_release.apk";
            var opts = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[HD/Build] Batch Release APK Result={report.summary.result}, Size={report.summary.totalSize}, Errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        public static void VerifyReleaseScriptsAndBuildDevApkBatch()
        {
            // 1. Verify Release (non-Development) C# script compilation
            var compileSettings = new UnityEditor.Build.Player.ScriptCompilationSettings
            {
                target = BuildTarget.Android,
                group = BuildTargetGroup.Android,
                options = UnityEditor.Build.Player.ScriptCompilationOptions.None
            };
            var compileRes = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(compileSettings, "Temp/ReleaseScriptCheck");
            Debug.Log($"[HD/Build] Release Script Compile: assemblies={compileRes.assemblies.Count}");

            // 2. Build Dev APK (uses cached dev shaders, fast)
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            string outPath = $"Builds/Android/HillDrive_0.9.{PlayerSettings.Android.bundleVersionCode + 1}_dev.apk";
            var opts = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[HD/Build] Batch Dev APK Result={report.summary.result}, Size={report.summary.totalSize}, Errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static string[] GetEnabledScenePaths()
        {
            var scenes = EditorBuildSettings.scenes;
            var list = new System.Collections.Generic.List<string>(scenes.Length);
            foreach (var s in scenes)
            {
                if (s.enabled) list.Add(s.path);
            }
            return list.ToArray();
        }
    }
}
#endif
