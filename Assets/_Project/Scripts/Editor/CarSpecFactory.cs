#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using HillDrive.Vehicle;

namespace HillDrive.Editor
{
    public static class CarSpecFactory
    {
        [MenuItem("HillDrive/Generate Car Spec Assets")]
        public static void GenerateAllSpecs()
        {
            string folder = "Assets/Resources/CarSpecs";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "CarSpecs");
            }

            CreateOrUpdateSpec(folder, "CarSpec_Thar", spec =>
            {
                spec.carId = "TharCar";
                spec.displayName = "Mahindra Thar 4x4";
                spec.tagline = "2400 Nm â€¢ Balanced Himalayan Climber";
                spec.resourcePrefabPath = "Vehicles/TharCar";
                spec.massKg = 1750f;
                spec.centerOfMassOffset = new Vector3(0f, -0.45f, 0.08f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2400f;
                spec.maxSpeedKmh = 110f;
                spec.maxBrakeTorque = 3800f;
                spec.handbrakeTorque = 4500f;
                spec.brakeHeatRate = 28f;
                spec.brakeAirCoolingRate = 0.45f;
                spec.engineHeatRate = 3.2f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 115f;
                spec.engineOverheatTempC = 125f;
                spec.engineShutdownTempC = 135f;
                spec.fuelTankCapacityLiters = 57f;
                spec.fullTankDurationSeconds = 1650f;
                spec.driverEyeOffset = new Vector3(-0.35f, 0.68f, -0.05f);
            });

            CreateOrUpdateSpec(folder, "CarSpec_Bolero", spec =>
            {
                spec.carId = "BoleroCar";
                spec.displayName = "Mahindra Bolero";
                spec.tagline = "2750 Nm â€¢ Heavy Pahadi Torque Legend";
                spec.resourcePrefabPath = "Vehicles/BoleroCar";
                spec.massKg = 1880f;
                spec.centerOfMassOffset = new Vector3(0f, -0.48f, 0.12f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2750f;
                spec.maxSpeedKmh = 102f;
                spec.maxBrakeTorque = 4200f;
                spec.handbrakeTorque = 4800f;
                spec.brakeHeatRate = 32f;
                spec.brakeAirCoolingRate = 0.40f;
                spec.engineHeatRate = 3.5f;
                spec.engineNormalTempC = 92f;
                spec.engineWarningTempC = 116f;
                spec.engineOverheatTempC = 126f;
                spec.engineShutdownTempC = 136f;
                spec.fuelTankCapacityLiters = 60f;
                spec.fullTankDurationSeconds = 1750f;
                spec.driverEyeOffset = new Vector3(-0.38f, 0.72f, -0.10f);
            });

            CreateOrUpdateSpec(folder, "CarSpec_Alto", spec =>
            {
                spec.carId = "AltoCar";
                spec.displayName = "Maruti Alto 800";
                spec.tagline = "1150 Nm â€¢ Agile Mountain Taxi Legend";
                spec.resourcePrefabPath = "Vehicles/AltoCar";
                spec.massKg = 780f;
                spec.centerOfMassOffset = new Vector3(0f, -0.32f, 0.02f);
                spec.defaultDriveType = DriveType.FrontWheelDrive;
                spec.supports4WD = false;
                spec.maxMotorTorque = 1250f;
                spec.maxSpeedKmh = 118f;
                spec.maxBrakeTorque = 2200f;
                spec.handbrakeTorque = 2800f;
                spec.brakeHeatRate = 22f;
                spec.brakeAirCoolingRate = 0.55f;
                spec.engineHeatRate = 2.8f;
                spec.engineNormalTempC = 88f;
                spec.engineWarningTempC = 112f;
                spec.engineOverheatTempC = 122f;
                spec.engineShutdownTempC = 132f;
                spec.fuelTankCapacityLiters = 35f;
                spec.fullTankDurationSeconds = 2050f;
                spec.driverEyeOffset = new Vector3(-0.32f, 0.55f, -0.05f);
            });

            CreateOrUpdateSpec(folder, "CarSpec_Wrangler", spec =>
            {
                spec.carId = "WranglerCar";
                spec.displayName = "Jeep Wrangler Rubicon";
                spec.tagline = "2650 Nm â€¢ Extreme Rock & Mud Crawler";
                spec.resourcePrefabPath = "Vehicles/WranglerCar";
                spec.massKg = 1820f;
                spec.centerOfMassOffset = new Vector3(0f, -0.46f, 0.08f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2650f;
                spec.maxSpeedKmh = 116f;
                spec.maxBrakeTorque = 4000f;
                spec.handbrakeTorque = 4600f;
                spec.brakeHeatRate = 29f;
                spec.brakeAirCoolingRate = 0.44f;
                spec.engineHeatRate = 3.3f;
                spec.engineNormalTempC = 90f;
                spec.fuelTankCapacityLiters = 68f;
                spec.fullTankDurationSeconds = 1600f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.70f, -0.05f);
            });

            CreateOrUpdateSpec(folder, "CarSpec_Duster", spec =>
            {
                spec.carId = "DusterCar";
                spec.displayName = "Renault Duster AWD";
                spec.tagline = "2250 Nm â€¢ Nimble & Fast Mountain SUV";
                spec.resourcePrefabPath = "Vehicles/DusterCar";
                spec.massKg = 1480f;
                spec.centerOfMassOffset = new Vector3(0f, -0.40f, 0.05f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2250f;
                spec.maxSpeedKmh = 122f;
                spec.maxBrakeTorque = 3400f;
                spec.handbrakeTorque = 4000f;
                spec.brakeHeatRate = 26f;
                spec.brakeAirCoolingRate = 0.48f;
                spec.engineHeatRate = 3.0f;
                spec.engineNormalTempC = 89f;
                spec.fuelTankCapacityLiters = 50f;
                spec.fullTankDurationSeconds = 1850f;
                spec.driverEyeOffset = new Vector3(-0.34f, 0.62f, -0.06f);
            });

            CreateOrUpdateSpec(folder, "CarSpec_G63", spec =>
            {
                spec.carId = "G63Car";
                spec.displayName = "Mercedes-AMG G63";
                spec.tagline = "3250 Nm â€¢ Twin-Turbo Mountain Beast";
                spec.resourcePrefabPath = "Vehicles/G63Car";
                spec.massKg = 2350f;
                spec.centerOfMassOffset = new Vector3(0f, -0.52f, 0.10f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 3250f;
                spec.maxSpeedKmh = 134f;
                spec.maxBrakeTorque = 5200f;
                spec.handbrakeTorque = 5500f;
                spec.brakeHeatRate = 34f;
                spec.brakeAirCoolingRate = 0.50f;
                spec.engineHeatRate = 3.8f;
                spec.engineNormalTempC = 93f;
                spec.fuelTankCapacityLiters = 85f;
                spec.fullTankDurationSeconds = 1500f;
                spec.driverEyeOffset = new Vector3(-0.38f, 0.75f, -0.08f);
            });

            // --- 9 Missing Specs (Task 0.1) ---

            // placeholder tuned from Bolero
            CreateOrUpdateSpec(folder, "CarSpec_Scorpio", spec =>
            {
                spec.carId = "ScorpioCar";
                spec.displayName = "Mahindra Scorpio Classic";
                spec.tagline = "2550 Nm â€¢ Rugged Mountain Cruiser";
                spec.resourcePrefabPath = "Vehicles/ScorpioCar";
                spec.massKg = 1820f;
                spec.centerOfMassOffset = new Vector3(0f, -0.46f, 0.10f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2550f;
                spec.maxSpeedKmh = 115f;
                spec.maxBrakeTorque = 4000f;
                spec.handbrakeTorque = 4600f;
                spec.brakeHeatRate = 30f;
                spec.brakeAirCoolingRate = 0.42f;
                spec.engineHeatRate = 3.4f;
                spec.engineNormalTempC = 91f;
                spec.engineWarningTempC = 115f;
                spec.engineOverheatTempC = 125f;
                spec.engineShutdownTempC = 135f;
                spec.fuelTankCapacityLiters = 60f;
                spec.fullTankDurationSeconds = 1750f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.70f, -0.08f);
            });

            // placeholder tuned from Bolero
            CreateOrUpdateSpec(folder, "CarSpec_ScorpioN", spec =>
            {
                spec.carId = "ScorpioNCar";
                spec.displayName = "Mahindra Scorpio N";
                spec.tagline = "2800 Nm â€¢ Modern 4XPLOR Beast";
                spec.resourcePrefabPath = "Vehicles/ScorpioNCar";
                spec.massKg = 1880f;
                spec.centerOfMassOffset = new Vector3(0f, -0.47f, 0.10f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2800f;
                spec.maxSpeedKmh = 120f;
                spec.maxBrakeTorque = 4200f;
                spec.handbrakeTorque = 4800f;
                spec.brakeHeatRate = 31f;
                spec.brakeAirCoolingRate = 0.44f;
                spec.engineHeatRate = 3.4f;
                spec.engineNormalTempC = 91f;
                spec.engineWarningTempC = 115f;
                spec.engineOverheatTempC = 125f;
                spec.engineShutdownTempC = 135f;
                spec.fuelTankCapacityLiters = 57f;
                spec.fullTankDurationSeconds = 1700f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.70f, -0.08f);
            });

            // placeholder tuned from Wrangler
            CreateOrUpdateSpec(folder, "CarSpec_Defender", spec =>
            {
                spec.carId = "DefenderCar";
                spec.displayName = "Land Rover Defender";
                spec.tagline = "3100 Nm â€¢ Luxury All-Terrain Expedition King";
                spec.resourcePrefabPath = "Vehicles/DefenderCar";
                spec.massKg = 2100f;
                spec.centerOfMassOffset = new Vector3(0f, -0.48f, 0.08f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 3100f;
                spec.maxSpeedKmh = 125f;
                spec.maxBrakeTorque = 4800f;
                spec.handbrakeTorque = 5200f;
                spec.brakeHeatRate = 30f;
                spec.brakeAirCoolingRate = 0.46f;
                spec.engineHeatRate = 3.5f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 118f;
                spec.engineOverheatTempC = 128f;
                spec.engineShutdownTempC = 138f;
                spec.fuelTankCapacityLiters = 85f;
                spec.fullTankDurationSeconds = 1750f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.72f, -0.06f);
            });

            // placeholder tuned from Wrangler
            CreateOrUpdateSpec(folder, "CarSpec_Fortuner", spec =>
            {
                spec.carId = "FortunerCar";
                spec.displayName = "Toyota Fortuner 4x4";
                spec.tagline = "2900 Nm â€¢ Unbreakable Mountain Giant";
                spec.resourcePrefabPath = "Vehicles/FortunerCar";
                spec.massKg = 2180f;
                spec.centerOfMassOffset = new Vector3(0f, -0.49f, 0.08f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2900f;
                spec.maxSpeedKmh = 124f;
                spec.maxBrakeTorque = 4800f;
                spec.handbrakeTorque = 5200f;
                spec.brakeHeatRate = 30f;
                spec.brakeAirCoolingRate = 0.45f;
                spec.engineHeatRate = 3.4f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 118f;
                spec.engineOverheatTempC = 128f;
                spec.engineShutdownTempC = 138f;
                spec.fuelTankCapacityLiters = 80f;
                spec.fullTankDurationSeconds = 1750f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.72f, -0.06f);
            });

            // placeholder tuned from Wrangler
            CreateOrUpdateSpec(folder, "CarSpec_Hilux", spec =>
            {
                spec.carId = "HiluxCar";
                spec.displayName = "Toyota Hilux Adventure";
                spec.tagline = "3000 Nm â€¢ Indestructible Expedition Truck";
                spec.resourcePrefabPath = "Vehicles/HiluxCar";
                spec.massKg = 2220f;
                spec.centerOfMassOffset = new Vector3(0f, -0.50f, 0.12f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 3000f;
                spec.maxSpeedKmh = 118f;
                spec.maxBrakeTorque = 4800f;
                spec.handbrakeTorque = 5200f;
                spec.brakeHeatRate = 31f;
                spec.brakeAirCoolingRate = 0.45f;
                spec.engineHeatRate = 3.5f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 118f;
                spec.engineOverheatTempC = 128f;
                spec.engineShutdownTempC = 138f;
                spec.fuelTankCapacityLiters = 80f;
                spec.fullTankDurationSeconds = 1750f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.74f, -0.06f);
            });

            // placeholder tuned from Thar (light)
            CreateOrUpdateSpec(folder, "CarSpec_Gypsy", spec =>
            {
                spec.carId = "GypsyCar";
                spec.displayName = "Suzuki Gypsy 4x4";
                spec.tagline = "1850 Nm â€¢ High-Altitude Rally Champion";
                spec.resourcePrefabPath = "Vehicles/GypsyCar";
                spec.massKg = 1020f;
                spec.centerOfMassOffset = new Vector3(0f, -0.36f, 0.04f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 1850f;
                spec.maxSpeedKmh = 112f;
                spec.maxBrakeTorque = 3000f;
                spec.handbrakeTorque = 3600f;
                spec.brakeHeatRate = 24f;
                spec.brakeAirCoolingRate = 0.50f;
                spec.engineHeatRate = 2.9f;
                spec.engineNormalTempC = 88f;
                spec.engineWarningTempC = 112f;
                spec.engineOverheatTempC = 122f;
                spec.engineShutdownTempC = 132f;
                spec.fuelTankCapacityLiters = 40f;
                spec.fullTankDurationSeconds = 1850f;
                spec.driverEyeOffset = new Vector3(-0.33f, 0.62f, -0.05f);
            });

            // placeholder tuned from Thar (light)
            CreateOrUpdateSpec(folder, "CarSpec_Jimny", spec =>
            {
                spec.carId = "JimnyCar";
                spec.displayName = "Suzuki Jimny AllGrip";
                spec.tagline = "1950 Nm â€¢ Agile Mountain Pass Squeezer";
                spec.resourcePrefabPath = "Vehicles/JimnyCar";
                spec.massKg = 1090f;
                spec.centerOfMassOffset = new Vector3(0f, -0.37f, 0.04f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 1950f;
                spec.maxSpeedKmh = 114f;
                spec.maxBrakeTorque = 3200f;
                spec.handbrakeTorque = 3800f;
                spec.brakeHeatRate = 24f;
                spec.brakeAirCoolingRate = 0.50f;
                spec.engineHeatRate = 2.9f;
                spec.engineNormalTempC = 88f;
                spec.engineWarningTempC = 112f;
                spec.engineOverheatTempC = 122f;
                spec.engineShutdownTempC = 132f;
                spec.fuelTankCapacityLiters = 40f;
                spec.fullTankDurationSeconds = 1850f;
                spec.driverEyeOffset = new Vector3(-0.33f, 0.63f, -0.05f);
            });

            // placeholder tuned from G63
            CreateOrUpdateSpec(folder, "CarSpec_Raptor", spec =>
            {
                spec.carId = "RaptorCar";
                spec.displayName = "Ford Raptor / Endeavour";
                spec.tagline = "3400 Nm â€¢ High-Power Offroad Dominator";
                spec.resourcePrefabPath = "Vehicles/RaptorCar";
                spec.massKg = 2450f;
                spec.centerOfMassOffset = new Vector3(0f, -0.52f, 0.12f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 3400f;
                spec.maxSpeedKmh = 130f;
                spec.maxBrakeTorque = 5200f;
                spec.handbrakeTorque = 5600f;
                spec.brakeHeatRate = 34f;
                spec.brakeAirCoolingRate = 0.50f;
                spec.engineHeatRate = 3.8f;
                spec.engineNormalTempC = 93f;
                spec.engineWarningTempC = 118f;
                spec.engineOverheatTempC = 128f;
                spec.engineShutdownTempC = 138f;
                spec.fuelTankCapacityLiters = 98f;
                spec.fullTankDurationSeconds = 1550f;
                spec.driverEyeOffset = new Vector3(-0.38f, 0.76f, -0.08f);
            });

            // placeholder tuned from Bolero
            CreateOrUpdateSpec(folder, "CarSpec_Safari", spec =>
            {
                spec.carId = "SafariCar";
                spec.displayName = "Tata Safari 4x4";
                spec.tagline = "2600 Nm â€¢ Premium Pahadi Cruiser";
                spec.resourcePrefabPath = "Vehicles/SafariCar";
                spec.massKg = 1825f;
                spec.centerOfMassOffset = new Vector3(0f, -0.46f, 0.09f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2600f;
                spec.maxSpeedKmh = 118f;
                spec.maxBrakeTorque = 4000f;
                spec.handbrakeTorque = 4600f;
                spec.brakeHeatRate = 30f;
                spec.brakeAirCoolingRate = 0.44f;
                spec.engineHeatRate = 3.3f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 115f;
                spec.engineOverheatTempC = 125f;
                spec.engineShutdownTempC = 135f;
                spec.fuelTankCapacityLiters = 57f;
                spec.fullTankDurationSeconds = 1700f;
                spec.driverEyeOffset = new Vector3(-0.35f, 0.69f, -0.06f);
            });

            // placeholder tuned from Hilux
            CreateOrUpdateSpec(folder, "CarSpec_Isuzu", spec =>
            {
                spec.carId = "IsuzuCar";
                spec.displayName = "Isuzu D-Max V-Cross";
                spec.tagline = "2950 Nm â€¢ Rugged Himalayan Pickup";
                spec.resourcePrefabPath = "Vehicles/IsuzuCar";
                spec.massKg = 2050f;
                spec.centerOfMassOffset = new Vector3(0f, -0.49f, 0.10f);
                spec.defaultDriveType = DriveType.AllWheelDrive;
                spec.supports4WD = true;
                spec.maxMotorTorque = 2950f;
                spec.maxSpeedKmh = 120f;
                spec.maxBrakeTorque = 4600f;
                spec.handbrakeTorque = 5000f;
                spec.brakeHeatRate = 30f;
                spec.brakeAirCoolingRate = 0.45f;
                spec.engineHeatRate = 3.4f;
                spec.engineNormalTempC = 90f;
                spec.engineWarningTempC = 118f;
                spec.engineOverheatTempC = 128f;
                spec.engineShutdownTempC = 138f;
                spec.fuelTankCapacityLiters = 76f;
                spec.fullTankDurationSeconds = 1650f;
                spec.driverEyeOffset = new Vector3(-0.36f, 0.72f, -0.06f);
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CarSpecFactory] Successfully generated CarSpec ScriptableObjects!");
        }

        private static void CreateOrUpdateSpec(string folder, string assetName, System.Action<CarSpecSO> configure)
        {
            string path = $"{folder}/{assetName}.asset";
            var spec = AssetDatabase.LoadAssetAtPath<CarSpecSO>(path);
            if (spec == null)
            {
                spec = ScriptableObject.CreateInstance<CarSpecSO>();
                configure(spec);
                AssetDatabase.CreateAsset(spec, path);
            }
            else
            {
                configure(spec);
                EditorUtility.SetDirty(spec);
            }
        }
    }
}
#endif

