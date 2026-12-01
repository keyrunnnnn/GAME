using System;
using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Core
{
    public enum GameLanguage
    {
        English = 0,
        Hindi = 1
    }

    /// <summary>
    /// Lightweight zero-allocation localization manager for English / Hindi mountain driving UI text.
    /// Persisted in PlayerPrefs under 'HillDrive_Language'.
    /// </summary>
    public static class LocalizationManager
    {
        private const string LanguagePrefKey = "HillDrive_Language";
        public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.English;

        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            // Key: [English, Hindi]
            { "HINT_LOWER_GEAR", new[] { "USE LOWER GEAR - ENGINE BRAKE", "निचला गियर लगाएं - इंजन ब्रेक" } },
            { "WARN_BRAKE_HEAT", new[] { "BRAKE OVERHEAT! REDUCED GRIP", "ब्रेक गरम हो गया! पकड़ कम" } },
            { "WARN_ENGINE_HEAT", new[] { "ENGINE OVERHEATING!", "इंजन बहुत गरम हो रहा है!" } },
            { "WARN_ENGINE_SHUTDOWN", new[] { "ENGINE SHUTDOWN - OVERHEATED", "इंजन बंद - अत्यधिक गरम!" } },
            { "PROMPT_STOPPED_SLOPE", new[] { "STOPPED ON SLOPE - PLACE CHOCK", "ढलान पर गाड़ी रुकी - पत्थर लगाएं" } },
            { "BTN_PLACE_CHOCK", new[] { "PLACE CHOCK (पत्थर)", "पत्थर लगाएं" } },
            { "BTN_REMOVE_CHOCK", new[] { "REMOVE CHOCK", "पत्थर हटाएं" } },
            { "CHOCK_PLACED", new[] { "CHOCK SECURED BEHIND WHEEL", "पहिए के पीछे पत्थर लगा दिया" } },
            { "CHOCK_REMOVED", new[] { "CHOCK REMOVED - READY TO DRIVE", "पत्थर हटा लिया - चलने के लिए तैयार" } },
            { "PANEL_SETUP_TITLE", new[] { "VEHICLE SETUP", "गाड़ी सेटअप" } },
            { "LABEL_FRONT_PSI", new[] { "FRONT TYRES", "आगे के टायर" } },
            { "LABEL_REAR_PSI", new[] { "REAR TYRES", "पीछे के टायर" } },
            { "LABEL_SNOW_CHAINS", new[] { "SNOW CHAINS", "स्नो चेन" } },
            { "LABEL_HILL_START", new[] { "HILL-START ASSIST", "हिल-स्टार्ट असिस्ट" } },
            { "LABEL_DIFF_LOCK", new[] { "DIFF LOCK", "डिफ लॉकर" } },
            { "LABEL_4WD_MODE", new[] { "4x4 MODE", "4x4 मोड" } },
            { "LABEL_HDC", new[] { "HILL DESCENT", "ढलान नियंत्रण" } },
            { "BTN_CLOSE", new[] { "RESUME / APPLY", "लागू करें / वापस" } },
            { "STATUS_CHAINS_ON", new[] { "CHAINS: ON", "चेन: चालू" } },
            { "STATUS_CHAINS_OFF", new[] { "CHAINS: OFF", "चेन: बंद" } },
            { "STATUS_HILLSTART_ON", new[] { "HILL-START: ON", "हिल-स्टार्ट: चालू" } },
            { "STATUS_HILLSTART_OFF", new[] { "HILL-START: OFF", "हिल-स्टार्ट: बंद" } },
            { "DEBUG_TITLE", new[] { "DEBUG CHEATS", "टेस्टिंग मेनू" } }
        };

        static LocalizationManager()
        {
            CurrentLanguage = (GameLanguage)PlayerPrefs.GetInt(LanguagePrefKey, (int)GameLanguage.English);
        }

        public static string Get(string key)
        {
            if (Strings.TryGetValue(key, out string[] translations))
            {
                int idx = (int)CurrentLanguage;
                if (idx >= 0 && idx < translations.Length)
                {
                    return translations[idx];
                }
            }
            return key;
        }

        public static void SetLanguage(GameLanguage lang)
        {
            CurrentLanguage = lang;
            GameSettings.Language = (int)lang;
            OnLanguageChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == GameLanguage.English ? GameLanguage.Hindi : GameLanguage.English);
        }
    }
}
