using System;
using System.IO;
using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Lightweight local crash/exception capture and FPS/memory budget watchdog.
    /// Logs unhandled exceptions and sustained low-FPS episodes to persistentDataPath/crash_perf.log.
    /// </summary>
    public class CrashAndPerfWatchdog : MonoBehaviour
    {
        private static CrashAndPerfWatchdog _instance;
        private string _logPath;
        private float _accumTime;
        private int _frames;
        private int _lowFpsStreak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (_instance != null) return;
            var go = new GameObject("[CrashAndPerfWatchdog]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CrashAndPerfWatchdog>();
        }

        private void Awake()
        {
            _logPath = Path.Combine(Application.persistentDataPath, "crash_perf.log");
            Application.logMessageReceived += OnLogReceived;

#if UNITY_ANDROID && !UNITY_EDITOR
            // Enable Android sustained performance mode if supported
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                window?.Call("setSustainedPerformanceMode", true);
            }
            catch { }
#endif
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLogReceived;
        }

        private void OnLogReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception) return;
            try
            {
                File.AppendAllText(_logPath, $"[{DateTime.UtcNow:O}] EXCEPTION: {condition}\n{stackTrace}\n---\n");
            }
            catch { }
        }

        private void Update()
        {
            _accumTime += Time.unscaledDeltaTime;
            _frames++;
            if (_accumTime >= 5f)
            {
                float avgFps = _frames / _accumTime;
                if (avgFps < 20f)
                {
                    _lowFpsStreak++;
                    if (_lowFpsStreak >= 2)
                    {
                        try
                        {
                            long memMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
                            File.AppendAllText(_logPath, $"[{DateTime.UtcNow:O}] LOW_FPS: {avgFps:F1} fps, mem={memMb}MB\n");
                        }
                        catch { }
                    }
                }
                else
                {
                    _lowFpsStreak = 0;
                }
                _accumTime = 0f;
                _frames = 0;
            }
        }
    }
}
