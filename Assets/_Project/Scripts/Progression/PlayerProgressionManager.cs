using System;
using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Progression
{
    [Serializable]
    public class MissionProgressEntry
    {
        public string missionId;
        public float currentValue;
        public bool completed;
        public bool claimed;
    }

    [Serializable]
    public class VehicleUpgradeState
    {
        public string vehicleId;
        public int engineLevel;
        public int brakeLevel;
        public int suspensionLevel;
        public int tyreLevel;
    }

    [Serializable]
    public class PlayerProgressionData
    {
        public int saveVersion = 1;
        public int coins = 500;
        public int xp = 0;
        public float totalDistanceKm = 0f;
        public float totalDriveSeconds = 0f;
        public List<string> ownedVehicleIds = new List<string>();
        public List<MissionProgressEntry> missionProgress = new List<MissionProgressEntry>();
        public List<VehicleUpgradeState> vehicleUpgrades = new List<VehicleUpgradeState>();
    }

    /// <summary>
    /// Central progression & economy manager with versioned JSON persistence in PlayerPrefs.
    /// </summary>
    public class PlayerProgressionManager : MonoBehaviour
    {
        private const string SavePrefKey = "HillDrive_PlayerProgression_v1";
        private const int CurrentSaveVersion = 1;
        private const int XpPerLevel = 500;

        private static readonly string[] StarterVehicles =
        {
            "BoleroCar",
            "TharCar",
            "AltoCar",
            "Alto800Car"
        };

        private static readonly Dictionary<string, int> VehiclePrices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "BoleroCar", 0 },
            { "TharCar", 0 },
            { "AltoCar", 0 },
            { "Alto800Car", 0 },
            { "GypsyCar", 500 },
            { "DusterCar", 650 },
            { "JimnyCar", 750 },
            { "ScorpioNCar", 1200 },
            { "SafariCar", 1450 },
            { "WranglerCar", 1700 },
            { "FortunerCar", 2000 },
            { "HiluxCar", 2200 },
            { "RaptorCar", 2500 },
            { "G63Car", 2800 },
            { "DefenderCar", 3000 },
            { "IsuzuCar", 2400 }
        };

        private static PlayerProgressionManager _instance;
        public static PlayerProgressionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<PlayerProgressionManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("PlayerProgressionManager");
                        _instance = go.AddComponent<PlayerProgressionManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public PlayerProgressionData Data { get; private set; } = new PlayerProgressionData();

        public int Coins => Data.coins;
        public int XP => Data.xp;
        public int Level => 1 + (Data.xp / XpPerLevel);
        public float LevelProgress01 => (Data.xp % XpPerLevel) / (float)XpPerLevel;
        public float TotalDistanceKm => Data.totalDistanceKm;
        public float TotalDriveSeconds => Data.totalDriveSeconds;

        public event Action OnProgressionChanged;
        public event Action<int> OnCoinsChanged;
        public event Action<int> OnLevelUp;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadOrMigrate();
        }

        public void LoadOrMigrate()
        {
            string json = PlayerPrefs.GetString(SavePrefKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<PlayerProgressionData>(json);
                    if (loaded != null)
                    {
                        Data = loaded;
                        EnsureStarterVehicles();
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PlayerProgressionManager] Failed to parse save JSON, migrating fresh: {ex.Message}");
                }
            }

            Data = new PlayerProgressionData
            {
                saveVersion = CurrentSaveVersion,
                coins = 500,
                xp = 0
            };
            EnsureStarterVehicles();
            MigrateLegacyStarsAndTimes();
            Save();
        }

        private void EnsureStarterVehicles()
        {
            if (Data.ownedVehicleIds == null)
                Data.ownedVehicleIds = new List<string>();

            foreach (string id in StarterVehicles)
            {
                if (!Data.ownedVehicleIds.Contains(id))
                    Data.ownedVehicleIds.Add(id);
            }
        }

        private void MigrateLegacyStarsAndTimes()
        {
            string[] knownScenes =
            {
                "UttarakhandDrive",
                "DevprayagRoute",
                "HaldwaniNainital",
                "JoshimathBugyal",
                "MountainDrive"
            };

            int legacyStars = 0;
            foreach (string scene in knownScenes)
            {
                int stars = PlayerPrefs.GetInt($"HillDrive_Stars_{scene}", 0);
                if (stars > 0)
                    legacyStars += stars;
            }

            if (legacyStars > 0)
            {
                Data.coins += legacyStars * 100;
                Data.xp += legacyStars * 120;
            }
        }

        public void Save()
        {
            Data.saveVersion = CurrentSaveVersion;
            string json = JsonUtility.ToJson(Data);
            PlayerPrefs.SetString(SavePrefKey, json);
            PlayerPrefs.Save();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            Save();
            OnCoinsChanged?.Invoke(Data.coins);
            OnProgressionChanged?.Invoke();
        }

        public bool SpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            OnCoinsChanged?.Invoke(Data.coins);
            OnProgressionChanged?.Invoke();
            return true;
        }

        public void AddXP(int amount)
        {
            if (amount <= 0) return;
            int prevLevel = Level;
            Data.xp += amount;
            int newLevel = Level;
            Save();
            if (newLevel > prevLevel)
                OnLevelUp?.Invoke(newLevel);
            OnProgressionChanged?.Invoke();
        }

        public void AddDriveStats(float distanceKm, float seconds)
        {
            if (distanceKm > 0f) Data.totalDistanceKm += distanceKm;
            if (seconds > 0f) Data.totalDriveSeconds += seconds;
            Save();
            OnProgressionChanged?.Invoke();
        }

        public int GetVehiclePrice(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId)) return 0;
            return VehiclePrices.TryGetValue(vehicleId, out int price) ? price : 1000;
        }

        public bool IsVehicleOwned(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId)) return false;
            if (GetVehiclePrice(vehicleId) <= 0) return true;
            return Data.ownedVehicleIds != null && Data.ownedVehicleIds.Contains(vehicleId);
        }

        public bool TryPurchaseVehicle(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId)) return false;
            if (IsVehicleOwned(vehicleId)) return true;

            int price = GetVehiclePrice(vehicleId);
            if (!SpendCoins(price)) return false;

            if (!Data.ownedVehicleIds.Contains(vehicleId))
                Data.ownedVehicleIds.Add(vehicleId);

            Save();
            OnProgressionChanged?.Invoke();
            return true;
        }

        public MissionProgressEntry GetOrCreateMissionProgress(string missionId)
        {
            if (Data.missionProgress == null)
                Data.missionProgress = new List<MissionProgressEntry>();

            for (int i = 0; i < Data.missionProgress.Count; i++)
            {
                if (Data.missionProgress[i].missionId == missionId)
                    return Data.missionProgress[i];
            }

            var entry = new MissionProgressEntry { missionId = missionId };
            Data.missionProgress.Add(entry);
            return entry;
        }

        public const int MaxUpgradeLevel = 3;

        public VehicleUpgradeState GetVehicleUpgrades(string vehicleId)
        {
            if (Data.vehicleUpgrades == null)
                Data.vehicleUpgrades = new List<VehicleUpgradeState>();

            for (int i = 0; i < Data.vehicleUpgrades.Count; i++)
            {
                if (string.Equals(Data.vehicleUpgrades[i].vehicleId, vehicleId, StringComparison.OrdinalIgnoreCase))
                    return Data.vehicleUpgrades[i];
            }

            var st = new VehicleUpgradeState { vehicleId = vehicleId };
            Data.vehicleUpgrades.Add(st);
            return st;
        }

        public int GetUpgradeCost(int currentLevel)
        {
            return currentLevel switch
            {
                0 => 200,
                1 => 450,
                2 => 800,
                _ => 0
            };
        }

        public bool TryUpgradeVehicle(string vehicleId, string statName)
        {
            if (string.IsNullOrEmpty(vehicleId) || !IsVehicleOwned(vehicleId)) return false;
            var st = GetVehicleUpgrades(vehicleId);
            int cur = statName switch
            {
                "engine" => st.engineLevel,
                "brakes" => st.brakeLevel,
                "suspension" => st.suspensionLevel,
                "tyres" => st.tyreLevel,
                _ => MaxUpgradeLevel
            };
            if (cur >= MaxUpgradeLevel) return false;
            int cost = GetUpgradeCost(cur);
            if (!SpendCoins(cost)) return false;

            switch (statName)
            {
                case "engine": st.engineLevel++; break;
                case "brakes": st.brakeLevel++; break;
                case "suspension": st.suspensionLevel++; break;
                case "tyres": st.tyreLevel++; break;
            }
            Save();
            OnProgressionChanged?.Invoke();
            return true;
        }
    }
}
