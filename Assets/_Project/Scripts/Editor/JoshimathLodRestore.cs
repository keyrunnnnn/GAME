#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Restores / adds LODGroup coverage to JoshimathBugyalRoute.unity.
    /// Note: git log -S "LODGroup:" -- Assets/_Project/Scenes/JoshimathBugyalRoute.unity
    /// returned 0 commits (the scene YAML never had a direct LODGroup; baseline "1" was a doc/prefab artifact).
    /// </summary>
    public static class JoshimathLodRestore
    {
        private const string ScenePath = "Assets/_Project/Scenes/JoshimathBugyalRoute.unity";

        [MenuItem("HillDrive/Restore Joshimath LODGroup")]
        public static void RunMenu()
        {
            var (processed, added, skipped) = UttarakhandLodRetrofit.RetrofitScene(ScenePath);
            Debug.Log($"[JoshimathLodRestore] git log showed 0 prior direct LODGroups in scene YAML. Retrofit result: {processed} props processed, {added} LODGroups added, {skipped} skipped.");
        }
    }
}
#endif
