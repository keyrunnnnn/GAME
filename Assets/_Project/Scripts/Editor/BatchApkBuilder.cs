using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class BatchApkBuilder
    {
        [MenuItem("HillDrive/Build Final Test APK")]
        public static void BuildFinalTestApk()
        {
            string outPath = "Builds/Final_Test/HillDrive_Uttarakhand_Final_Test.apk";
            string dir = Path.GetDirectoryName(outPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BatchApkBuilder] Result={report.summary.result}, Size={report.summary.totalSize}, Errors={report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
