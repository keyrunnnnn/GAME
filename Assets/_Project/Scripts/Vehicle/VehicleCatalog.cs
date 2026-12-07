using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Vehicle
{
    public struct VehicleSpec
    {
        public string Id;
        public string DisplayName;
        public string Tagline;
        public string ResourcePath;
        public string ShowcasePath;
        public string SourceModelPath;
        public bool IsAvailable;
        public float MaxMotorTorque;
        public float MaxSpeedKmh;
        public float MassKg;
        public bool DefaultAllWheelDrive;
    }

    /// <summary>
    /// Central catalog of playable vehicles stored under Assets/Resources/Vehicles/.
    /// Order matches final menu order (circular: Bolero -> Scorpio N -> ... -> Thar -> Isuzu -> Bolero).
    /// </summary>
    public static class VehicleCatalog
    {
        public const string VehiclePrefKey = "HillDrive_VehicleIndex";
        private const string CatalogVersionPrefKey = "HillDrive_VehicleCatalogVer";
        private const int CurrentCatalogVersion = 2;

        // Legacy v1 index -> v2 index (Classic Scorpio index 2 migrates to Scorpio N index 1; unavailable Defender 5 -> Bolero 0)
        private static readonly int[] LegacyV1ToV2Index = { 13, 0, 1, 1, 2, 0, 4, 5, 6, 7, 8, 9, 10, 11, 12 };

        public static readonly VehicleSpec[] Vehicles =
        {
            new VehicleSpec
            {
                Id = "BoleroCar",
                DisplayName = "MAHINDRA BOLERO",
                Tagline = "2750 Nm • Heavy Pahadi Torque Legend",
                ResourcePath = "Vehicles/BoleroCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_BoleroCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Bolero/BoleroToolbag.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2750f,
                MaxSpeedKmh = 102f,
                MassKg = 1880f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "ScorpioNCar",
                DisplayName = "MAHINDRA SCORPIO N",
                Tagline = "2800 Nm • Modern 4XPLOR Beast",
                ResourcePath = "Vehicles/ScorpioNCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_ScorpioNCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/ScorpioN/scorpio_n.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2800f,
                MaxSpeedKmh = 120f,
                MassKg = 1880f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "WranglerCar",
                DisplayName = "JEEP WRANGLER RUBICON",
                Tagline = "2650 Nm • Extreme Rock & Mud Crawler",
                ResourcePath = "Vehicles/WranglerCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_WranglerCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Wrangler/FIANL_MODEL.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2650f,
                MaxSpeedKmh = 116f,
                MassKg = 1820f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "DefenderCar",
                DisplayName = "LAND ROVER DEFENDER",
                Tagline = "3100 Nm • Luxury All-Terrain Expedition King",
                ResourcePath = "Vehicles/DefenderCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_DefenderCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Defender/defender .glb",
                IsAvailable = false, // .glb not imported by Unity (needs FBX conversion/download)
                MaxMotorTorque = 3100f,
                MaxSpeedKmh = 125f,
                MassKg = 2100f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "FortunerCar",
                DisplayName = "TOYOTA FORTUNER 4x4",
                Tagline = "2900 Nm • Unbreakable Mountain Giant",
                ResourcePath = "Vehicles/FortunerCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_FortunerCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Fortuner/fortuner_2021.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2900f,
                MaxSpeedKmh = 124f,
                MassKg = 2180f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "HiluxCar",
                DisplayName = "TOYOTA HILUX ADVENTURE",
                Tagline = "3000 Nm • Indestructible Expedition Truck",
                ResourcePath = "Vehicles/HiluxCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_HiluxCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Hilux/hilux.fbx",
                IsAvailable = true,
                MaxMotorTorque = 3000f,
                MaxSpeedKmh = 118f,
                MassKg = 2220f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "GypsyCar",
                DisplayName = "SUZUKI GYPSY 4x4",
                Tagline = "1850 Nm • High-Altitude Rally Champion",
                ResourcePath = "Vehicles/GypsyCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_GypsyCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Gypsy/Suzuki_Gypsy_2016.obj",
                IsAvailable = true,
                MaxMotorTorque = 1850f,
                MaxSpeedKmh = 112f,
                MassKg = 1020f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "JimnyCar",
                DisplayName = "SUZUKI JIMNY ALLGRIP",
                Tagline = "1950 Nm • Agile Mountain Pass Squeezer",
                ResourcePath = "Vehicles/JimnyCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_JimnyCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Jimny/model.dae",
                IsAvailable = true,
                MaxMotorTorque = 1950f,
                MaxSpeedKmh = 114f,
                MassKg = 1090f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "RaptorCar",
                DisplayName = "FORD ENDEAVOUR",
                Tagline = "3400 Nm • High-Power Offroad Dominator",
                ResourcePath = "Vehicles/RaptorCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_RaptorCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Endeavour/everest/everest.fbx",
                IsAvailable = true,
                MaxMotorTorque = 3400f,
                MaxSpeedKmh = 130f,
                MassKg = 2450f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "SafariCar",
                DisplayName = "TATA SAFARI 4x4",
                Tagline = "2600 Nm • Premium Pahadi Cruiser",
                ResourcePath = "Vehicles/SafariCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_SafariCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Safari/safari.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2600f,
                MaxSpeedKmh = 118f,
                MassKg = 1825f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "DusterCar",
                DisplayName = "RENAULT DUSTER AWD",
                Tagline = "2250 Nm • Nimble & Fast Mountain SUV",
                ResourcePath = "Vehicles/DusterCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_DusterCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Duster/duster-11.fbx",
                IsAvailable = true,
                MaxMotorTorque = 2250f,
                MaxSpeedKmh = 122f,
                MassKg = 1480f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "G63Car",
                DisplayName = "MERCEDES-AMG G63",
                Tagline = "3250 Nm • Twin-Turbo Mountain Beast",
                ResourcePath = "Vehicles/G63Car",
                ShowcasePath = "Prefabs/Showcase/Showcase_G63Car",
                SourceModelPath = "Assets/_Project/Models/Vehicles/G63/FINAL_MODEL_20.fbx",
                IsAvailable = true,
                MaxMotorTorque = 3250f,
                MaxSpeedKmh = 134f,
                MassKg = 2350f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "AltoCar",
                DisplayName = "MARUTI ALTO 800",
                Tagline = "1250 Nm • Agile Mountain Taxi Legend",
                ResourcePath = "Vehicles/AltoCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_AltoCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Alto800/Maruti 800 AC.fbx",
                IsAvailable = true,
                MaxMotorTorque = 1250f,
                MaxSpeedKmh = 118f,
                MassKg = 780f,
                DefaultAllWheelDrive = false
            },
            new VehicleSpec
            {
                Id = "TharCar",
                DisplayName = "MAHINDRA THAR 4x4",
                Tagline = "2400 Nm • Balanced Himalayan Climber",
                ResourcePath = "Vehicles/TharCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_TharCar",
                SourceModelPath = "Assets/_Project/Models/Thar/0627thar_.obj",
                IsAvailable = true,
                MaxMotorTorque = 2400f,
                MaxSpeedKmh = 110f,
                MassKg = 1750f,
                DefaultAllWheelDrive = true
            },
            new VehicleSpec
            {
                Id = "IsuzuCar",
                DisplayName = "ISUZU D-MAX V-CROSS",
                Tagline = "2950 Nm • Rugged Himalayan Pickup",
                ResourcePath = "Vehicles/IsuzuCar",
                ShowcasePath = "Prefabs/Showcase/Showcase_IsuzuCar",
                SourceModelPath = "Assets/_Project/Models/Vehicles/Isuzu/isuzu_dmax.fbx",
                IsAvailable = false, // Model not present in project assets yet
                MaxMotorTorque = 2950f,
                MaxSpeedKmh = 120f,
                MassKg = 2050f,
                DefaultAllWheelDrive = true
            }
        };

        private static readonly Dictionary<string, CarSpecSO> _specCache = new Dictionary<string, CarSpecSO>(16);
        private static bool _indexMigrated;
        private const string VehicleIdPrefKey = "HillDrive_SelectedCarId";

        public static void SaveSelectedIndex(int idx)
        {
            idx = Mathf.Clamp(idx, 0, Vehicles.Length - 1);
            PlayerPrefs.SetInt(VehiclePrefKey, idx);
            PlayerPrefs.SetString(VehicleIdPrefKey, Vehicles[idx].Id);
        }

        public static int GetSavedIndex()
        {
            if (!_indexMigrated)
            {
                _indexMigrated = true;
                int ver = PlayerPrefs.GetInt(CatalogVersionPrefKey, 1);
                if (ver < CurrentCatalogVersion)
                {
                    int oldIdx = PlayerPrefs.GetInt(VehiclePrefKey, 0);
                    int mapped = (oldIdx >= 0 && oldIdx < LegacyV1ToV2Index.Length) ? LegacyV1ToV2Index[oldIdx] : 0;
                    PlayerPrefs.SetInt(VehiclePrefKey, mapped);
                    PlayerPrefs.SetInt(CatalogVersionPrefKey, CurrentCatalogVersion);
                }
            }

            string savedId = PlayerPrefs.GetString(VehicleIdPrefKey, "");
            if (!string.IsNullOrEmpty(savedId))
            {
                for (int i = 0; i < Vehicles.Length; i++)
                {
                    if (Vehicles[i].Id == savedId && Vehicles[i].IsAvailable)
                        return i;
                }
            }

            int idx = Mathf.Clamp(PlayerPrefs.GetInt(VehiclePrefKey, 0), 0, Vehicles.Length - 1);
            if (!Vehicles[idx].IsAvailable)
            {
                idx = FindNextAvailableIndex(idx, 1);
                PlayerPrefs.SetInt(VehiclePrefKey, idx);
            }
            return idx;
        }

        public static int FindNextAvailableIndex(int currentIdx, int delta)
        {
            int count = Vehicles.Length;
            int step = delta >= 0 ? 1 : -1;
            for (int i = 1; i <= count; i++)
            {
                int candidate = ((currentIdx + i * step) % count + count) % count;
                if (Vehicles[candidate].IsAvailable)
                    return candidate;
            }
            return 0;
        }

        public static VehicleSpec GetSavedSpec() => Vehicles[GetSavedIndex()];

        public static void PreloadAllCarSpecs()
        {
            int loaded = 0;
            for (int i = 0; i < Vehicles.Length; i++)
            {
                if (LoadCarSpec(Vehicles[i].Id) != null)
                    loaded++;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"[HD/Spec] loaded {loaded}/{Vehicles.Length}");
#endif
        }

        public static CarSpecSO LoadCarSpec(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return null;

            string cleanId = carId.Replace("(Clone)", "").Trim();
            if (cleanId == "ScorpioCar") cleanId = "ScorpioNCar";

            if (_specCache.TryGetValue(cleanId, out var cached) && cached != null)
                return cached;

            string shortId = cleanId.Replace("Car", "");
            string assetPath = $"CarSpecs/CarSpec_{shortId}";
            var spec = Resources.Load<CarSpecSO>(assetPath);
            if (spec != null)
            {
                _specCache[cleanId] = spec;
            }
            else
            {
                Debug.LogWarning($"[HD/Spec] MISSING {cleanId}, using defaults");
            }
            return spec;
        }
    }
}
