using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Centralized, dirty-flagged wrapper around PlayerPrefs so sliders/toggles never stall
    /// gameplay with synchronous disk writes. Flushes only on pause, quit, scene switch, or summit.
    /// </summary>
    public static class GameSettings
    {
        public const int CurrentSchemaVersion = 2;

        private const string SchemaKey = "HillDrive_SchemaVersion";
        private const string LegacyQualityKey = "HillDrive_MobileQualityPreset";

        public const string KeyVehicleIndex = "HillDrive_VehicleIndex";
        public const string KeySteeringSide = "HillDrive_SteeringSide";
        public const string KeySteeringControlMode = "HillDrive_SteeringControlMode";
        public const string KeyUseTiltSteer = "HillDrive_UseTiltSteer";
        public const string KeySteerSens = "HillDrive_SteerSens";
        public const string KeyQualityPreset = "HillDrive_QualityPreset";
        public const string KeyLanguage = "HillDrive_Language";
        public const string KeyHillStartAssist = "HillDrive_HillStartAssist";
        public const string KeyTyrePsiFront = "HillDrive_TyrePsiFront";
        public const string KeyTyrePsiRear = "HillDrive_TyrePsiRear";
        public const string KeyChainsEquipped = "HillDrive_ChainsEquipped";
        public const string KeyPaintIndex = "HillDrive_PaintIndex";
        public const string KeyDriveIndex = "HillDrive_DriveIndex";
        public const string KeyAudioMuted = "HillDrive_AudioMuted";
        public const string KeyWheelMaxAngle = "HillDrive_WheelMaxAngle";
        public const string KeySteeringSize = "HillDrive_SteeringSize";

        private static bool _migrated;
        private static bool _dirty;

        public static bool IsDirty => _dirty;

        public static void MigrateIfNeeded()
        {
            if (_migrated) return;
            _migrated = true;

            int ver = PlayerPrefs.GetInt(SchemaKey, 1);
            if (ver < CurrentSchemaVersion)
            {
                if (!PlayerPrefs.HasKey(KeyQualityPreset) && PlayerPrefs.HasKey(LegacyQualityKey))
                {
                    int legacyVal = PlayerPrefs.GetInt(LegacyQualityKey, 1);
                    PlayerPrefs.SetInt(KeyQualityPreset, legacyVal);
                    PlayerPrefs.DeleteKey(LegacyQualityKey);
                    _dirty = true;
                }
                else if (PlayerPrefs.HasKey(LegacyQualityKey))
                {
                    PlayerPrefs.DeleteKey(LegacyQualityKey);
                    _dirty = true;
                }

                PlayerPrefs.SetInt(SchemaKey, CurrentSchemaVersion);
                _dirty = true;
                FlushIfDirty("SchemaMigration");
            }
        }

        public static void MarkDirty() => _dirty = true;

        public static void FlushIfDirty(string reason = null)
        {
            if (!_dirty) return;
            PlayerPrefs.Save();
            _dirty = false;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!string.IsNullOrEmpty(reason))
                Debug.Log($"[HD/Save] Flushed settings ({reason})");
#endif
        }

        public static int VehicleIndex
        {
            get => PlayerPrefs.GetInt(KeyVehicleIndex, 0);
            set { PlayerPrefs.SetInt(KeyVehicleIndex, value); _dirty = true; }
        }

        public static int SteeringSide
        {
            get => PlayerPrefs.GetInt(KeySteeringSide, 0);
            set { PlayerPrefs.SetInt(KeySteeringSide, value); _dirty = true; }
        }

        public static int QualityPreset
        {
            get { MigrateIfNeeded(); return PlayerPrefs.GetInt(KeyQualityPreset, 1); }
            set { MigrateIfNeeded(); PlayerPrefs.SetInt(KeyQualityPreset, value); _dirty = true; }
        }

        public static int Language
        {
            get => PlayerPrefs.GetInt(KeyLanguage, 0);
            set { PlayerPrefs.SetInt(KeyLanguage, value); _dirty = true; }
        }

        public static bool HillStartAssist
        {
            get => PlayerPrefs.GetInt(KeyHillStartAssist, 1) == 1;
            set { PlayerPrefs.SetInt(KeyHillStartAssist, value ? 1 : 0); _dirty = true; }
        }

        public static float TyrePsiFront
        {
            get => PlayerPrefs.GetFloat(KeyTyrePsiFront, 32f);
            set { PlayerPrefs.SetFloat(KeyTyrePsiFront, value); _dirty = true; }
        }

        public static float TyrePsiRear
        {
            get => PlayerPrefs.GetFloat(KeyTyrePsiRear, 32f);
            set { PlayerPrefs.SetFloat(KeyTyrePsiRear, value); _dirty = true; }
        }

        public static bool ChainsEquipped
        {
            get => PlayerPrefs.GetInt(KeyChainsEquipped, 0) == 1;
            set { PlayerPrefs.SetInt(KeyChainsEquipped, value ? 1 : 0); _dirty = true; }
        }

        public static float WheelMaxAngle
        {
            get => PlayerPrefs.GetFloat(KeyWheelMaxAngle, 360f);
            set { PlayerPrefs.SetFloat(KeyWheelMaxAngle, Mathf.Clamp(value, 270f, 540f)); _dirty = true; }
        }

        public static float SteeringSize
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(KeySteeringSize, 1.0f), 0.8f, 1.2f);
            set { PlayerPrefs.SetFloat(KeySteeringSize, Mathf.Clamp(value, 0.8f, 1.2f)); _dirty = true; }
        }
    }

    /// <summary>
    /// DontDestroyOnLoad host that initializes GameSettings migration and flushes dirty prefs on pause/quit.
    /// </summary>
    public class GameSettingsHost : MonoBehaviour
    {
        private static GameSettingsHost _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureHost()
        {
            GameSettings.MigrateIfNeeded();
            if (_instance != null) return;
            var go = new GameObject("GameSettingsHost");
            _instance = go.AddComponent<GameSettingsHost>();
            DontDestroyOnLoad(go);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) GameSettings.FlushIfDirty("OnApplicationPause");
        }

        private void OnApplicationQuit()
        {
            GameSettings.FlushIfDirty("OnApplicationQuit");
        }
    }
}
