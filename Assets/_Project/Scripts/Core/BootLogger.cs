using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Disables verbose Unity debug logging in Release builds (Task 0.5).
    /// </summary>
    public static class BootLogger
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureLogging()
        {
#if !DEVELOPMENT_BUILD && !UNITY_EDITOR
            Debug.unityLogger.logEnabled = false;
#endif
        }
    }
}
