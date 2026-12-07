using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Vehicle
{
    public enum CustomizationCategory
    {
        BodyColor,
        AlloyWheels,
        Tires,
        Headlights,
        FrontGrille,
        Fender,
        WindowTint,
        NumberPlate,
        RearWindowText
    }

    public class VehicleCustomizationProfile
    {
        public string carId;
        public bool supportsBodyColor = true;
        public bool supportsAlloyWheels = true;
        public bool supportsTires = true;
        public bool supportsHeadlights = true;
        public bool supportsFrontGrille = false;
        public bool supportsFender = false;
        public bool supportsWindowTint = true;
        public bool supportsNumberPlate = true;
        public bool supportsRearWindowText = true;

        public Vector3 frontPlateLocalPos = new Vector3(0f, 0.45f, 2.15f);
        public Vector3 rearPlateLocalPos = new Vector3(0f, 0.55f, -2.15f);
        public Vector3 rearGlassLocalPos = new Vector3(0f, 1.38f, -1.75f);
        public float rearGlassTiltDeg = -22f;
        public float plateScale = 1.0f;

        public bool Supports(CustomizationCategory cat) => cat switch
        {
            CustomizationCategory.BodyColor => supportsBodyColor,
            CustomizationCategory.AlloyWheels => supportsAlloyWheels,
            CustomizationCategory.Tires => supportsTires,
            CustomizationCategory.Headlights => supportsHeadlights,
            CustomizationCategory.FrontGrille => supportsFrontGrille,
            CustomizationCategory.Fender => supportsFender,
            CustomizationCategory.WindowTint => supportsWindowTint,
            CustomizationCategory.NumberPlate => supportsNumberPlate,
            CustomizationCategory.RearWindowText => supportsRearWindowText,
            _ => false
        };
    }

    public static class VehicleCustomizationCatalog
    {
        public static readonly Color[] BodyColors =
        {
            new Color(0.76f, 0.10f, 0.10f), // Red
            new Color(0.10f, 0.34f, 0.78f), // Blue
            new Color(0.08f, 0.08f, 0.09f), // Black
            new Color(0.92f, 0.93f, 0.94f), // White
            new Color(0.92f, 0.74f, 0.10f), // Yellow
            new Color(0.14f, 0.40f, 0.18f), // Green
            new Color(0.90f, 0.38f, 0.08f), // Orange
            new Color(0.76f, 0.78f, 0.81f), // Silver
            new Color(0.36f, 0.38f, 0.41f), // Grey
            new Color(0.68f, 0.58f, 0.42f)  // Desert Sand
        };

        public static readonly string[] BodyColorNames =
        {
            "Red", "Blue", "Black", "White", "Yellow", "Green", "Orange", "Silver", "Grey", "Desert Sand"
        };

        public static readonly string[] AlloyWheelNames =
        {
            "Stock Silver", "Matte Black", "Gunmetal Grey", "Bronze Gold", "Chrome"
        };

        public static readonly Color[] AlloyWheelColors =
        {
            new Color(0.80f, 0.82f, 0.85f),
            new Color(0.11f, 0.11f, 0.12f),
            new Color(0.32f, 0.34f, 0.38f),
            new Color(0.68f, 0.52f, 0.24f),
            new Color(0.94f, 0.95f, 0.97f)
        };

        public static readonly string[] TireNames =
        {
            "Standard Road", "All-Terrain", "Off-Road Mud"
        };

        public static readonly Color[] TireColors =
        {
            new Color(0.14f, 0.14f, 0.15f),
            new Color(0.10f, 0.10f, 0.11f),
            new Color(0.07f, 0.07f, 0.08f)
        };

        public static readonly string[] HeadlightNames =
        {
            "Standard Halogen", "White LED", "Cool White LED"
        };

        public static readonly Color[] HeadlightColors =
        {
            new Color(1.00f, 0.88f, 0.65f),
            new Color(0.98f, 0.98f, 1.00f),
            new Color(0.75f, 0.90f, 1.00f)
        };

        public static readonly string[] GrilleNames =
        {
            "Standard", "Matte Black", "Chrome", "Sport Dark"
        };

        public static readonly string[] WindowTintNames =
        {
            "Clear Glass", "Light Tint", "Medium Tint", "Dark Tint", "Black Tint"
        };

        public static readonly float[] WindowTintAlphas = { 0.18f, 0.38f, 0.58f, 0.78f, 0.94f };

        private static readonly Dictionary<string, VehicleCustomizationProfile> Profiles = new Dictionary<string, VehicleCustomizationProfile>
        {
            ["BoleroCar"]   = new VehicleCustomizationProfile { carId = "BoleroCar",   supportsFrontGrille = true },
            ["ScorpioNCar"] = new VehicleCustomizationProfile { carId = "ScorpioNCar", supportsFrontGrille = false },
            ["WranglerCar"] = new VehicleCustomizationProfile { carId = "WranglerCar", supportsFrontGrille = false },
            ["FortunerCar"] = new VehicleCustomizationProfile { carId = "FortunerCar", supportsFrontGrille = true },
            ["HiluxCar"]    = new VehicleCustomizationProfile { carId = "HiluxCar",    supportsFrontGrille = false },
            ["GypsyCar"]    = new VehicleCustomizationProfile { carId = "GypsyCar",    supportsFrontGrille = false },
            ["JimnyCar"]    = new VehicleCustomizationProfile { carId = "JimnyCar",    supportsFrontGrille = false },
            ["RaptorCar"]   = new VehicleCustomizationProfile { carId = "RaptorCar",   supportsFrontGrille = false },
            ["SafariCar"]   = new VehicleCustomizationProfile { carId = "SafariCar",   supportsFrontGrille = true },
            ["DusterCar"]   = new VehicleCustomizationProfile { carId = "DusterCar",   supportsFrontGrille = false },
            ["G63Car"]      = new VehicleCustomizationProfile { carId = "G63Car",      supportsFrontGrille = true },
            ["AltoCar"]     = new VehicleCustomizationProfile { carId = "AltoCar",     supportsFrontGrille = true },
            ["TharCar"]     = new VehicleCustomizationProfile { carId = "TharCar",     supportsFrontGrille = false }
        };

        public static VehicleCustomizationProfile GetProfile(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return Profiles["TharCar"];
            string clean = carId.Replace("(Clone)", "").Replace("Showcase_", "").Trim();
            if (Profiles.TryGetValue(clean, out var p)) return p;
            return new VehicleCustomizationProfile { carId = clean };
        }
    }
}
