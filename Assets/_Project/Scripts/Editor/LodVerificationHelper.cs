#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Read-only verification helper reporting LODGroup MeshRenderer coverage across all 5 gameplay scenes.
    /// </summary>
    public static class LodVerificationHelper
    {
        private static readonly string[] GameplayScenes =
        {
            "Assets/_Project/Scenes/UttarakhandRoute.unity",
            "Assets/_Project/Scenes/HaldwaniNainital.unity",
            "Assets/_Project/Scenes/HillDrive.unity",
            "Assets/_Project/Scenes/DevprayagRoute.unity",
            "Assets/_Project/Scenes/JoshimathBugyalRoute.unity"
        };

        [MenuItem("HillDrive/Verify LODGroup Coverage")]
        public static void VerifyAllScenes()
        {
            var sb = new StringBuilder();
            foreach (string path in GameplayScenes)
            {
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int totalMrs = 0;
                var coveredMrs = new HashSet<MeshRenderer>();

                foreach (var rootGo in sc.GetRootGameObjects())
                {
                    var allMrs = rootGo.GetComponentsInChildren<MeshRenderer>(true);
                    totalMrs += allMrs.Length;

                    foreach (var lg in rootGo.GetComponentsInChildren<LODGroup>(true))
                    {
                        foreach (var mr in lg.GetComponentsInChildren<MeshRenderer>(true))
                            coveredMrs.Add(mr);
                    }
                }

                float pct = totalMrs > 0 ? (100f * coveredMrs.Count / totalMrs) : 0f;
                string line = $"{sc.name}: {coveredMrs.Count}/{totalMrs} MRs ({pct:F1}% LODGroup coverage)";
                if (pct < 60f)
                    Debug.LogWarning($"[LodVerificationHelper] LOW COVERAGE (<60%): {line}");
                else
                    Debug.Log($"[LodVerificationHelper] {line}");
                sb.AppendLine(line);
            }

            Debug.Log($"[LodVerificationHelper] Summary:\n{sb}");
        }
    }
}
#endif
