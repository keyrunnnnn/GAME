using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Phase 0.5: Disables verbose Unity logging in Release (non-development) builds
    /// while keeping Editor and Development APK logs active.
    /// </summary>
    public static class BootLogger
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureLogging()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            Debug.unityLogger.logEnabled = false;
#endif
        }
    }
}
