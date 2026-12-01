using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Stores build metadata generated at pre-build time in Assets/Resources/BuildInfo.asset.
    /// </summary>
    public class BuildInfo : ScriptableObject
    {
        public string buildTimeUtc = "unbuilt";
        public string gitShortHash = "nogit";
        public int versionCode = 1;
        public string bundleVersion = "0.9.1";
        public string scriptingBackend = "IL2CPP";
        public bool isDevelopment = true;

        public string FormatDisplayString()
        {
            return $"v{bundleVersion} · {gitShortHash} · {buildTimeUtc}";
        }
    }
}
