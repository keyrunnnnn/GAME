using System;
using UnityEngine;

namespace HillDrive.Vehicle
{
    [Serializable]
    public class VehicleCustomizationData
    {
        public int bodyColorIndex = 0;
        public int alloyIndex = 0;
        public int tireIndex = 0;
        public int headlightIndex = 0;
        public int grilleIndex = 0;
        public int fenderIndex = 0;
        public int windowTintIndex = 1; // Light Tint default
        public string numberPlateText = "UK 07 HD 01";
        public string rearWindowText = "";

        public VehicleCustomizationData Clone()
        {
            return (VehicleCustomizationData)MemberwiseClone();
        }

        public static VehicleCustomizationData CreateDefault(string carId)
        {
            return new VehicleCustomizationData
            {
                bodyColorIndex = 0,
                alloyIndex = 0,
                tireIndex = 0,
                headlightIndex = 0,
                grilleIndex = 0,
                fenderIndex = 0,
                windowTintIndex = 1,
                numberPlateText = "UK 07 HD 01",
                rearWindowText = ""
            };
        }
    }

    public static class VehicleCustomizationStore
    {
        private const string KeyPrefix = "HillDrive_Cust_";

        public static VehicleCustomizationData Load(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return VehicleCustomizationData.CreateDefault("Default");
            string key = KeyPrefix + carId;
            if (!PlayerPrefs.HasKey(key)) return VehicleCustomizationData.CreateDefault(carId);

            try
            {
                string json = PlayerPrefs.GetString(key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var data = JsonUtility.FromJson<VehicleCustomizationData>(json);
                    if (data != null) return data;
                }
            }
            catch { }
            return VehicleCustomizationData.CreateDefault(carId);
        }

        public static void Save(string carId, VehicleCustomizationData data)
        {
            if (string.IsNullOrEmpty(carId) || data == null) return;
            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(KeyPrefix + carId, json);
            PlayerPrefs.Save();
        }

        public static void Reset(string carId)
        {
            if (string.IsNullOrEmpty(carId)) return;
            PlayerPrefs.DeleteKey(KeyPrefix + carId);
            PlayerPrefs.Save();
        }
    }
}
