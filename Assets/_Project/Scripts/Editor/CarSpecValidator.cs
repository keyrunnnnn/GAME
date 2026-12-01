#if UNITY_EDITOR
using System.Text;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Validates all 15 CarSpecSO assets under Assets/Resources/CarSpecs/
    /// and blocks builds if any spec is missing or invalid.
    /// </summary>
    public class CarSpecValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!ValidateAllSpecs(out string summary))
            {
                throw new BuildFailedException($"[HD/Spec] Build blocked by CarSpecValidator:\n{summary}");
            }
        }

        [MenuItem("HillDrive/Validate/CarSpecs")]
        public static void ValidateFromMenu()
        {
            if (ValidateAllSpecs(out string summary))
            {
                Debug.Log($"[HD/Spec] CarSpec validation passed:\n{summary}");
            }
            else
            {
                Debug.LogError($"[HD/Spec] CarSpec validation FAILED:\n{summary}");
            }
        }

        public static bool ValidateAllSpecs(out string summary)
        {
            var sb = new StringBuilder();
            int passed = 0;
            int total = VehicleCatalog.Vehicles.Length;
            bool allValid = true;

            for (int i = 0; i < total; i++)
            {
                var v = VehicleCatalog.Vehicles[i];
                string shortId = v.Id.Replace("Car", "");
                string path = $"Assets/Resources/CarSpecs/CarSpec_{shortId}.asset";
                var spec = AssetDatabase.LoadAssetAtPath<CarSpecSO>(path);

                if (spec == null)
                {
                    allValid = false;
                    sb.AppendLine($"FAIL [{v.Id}]: Missing asset at {path}");
                    continue;
                }

                bool itemOk = true;
                if (spec.carId != v.Id)
                {
                    itemOk = false;
                    sb.AppendLine($"FAIL [{v.Id}]: carId '{spec.carId}' != '{v.Id}'");
                }
                if (spec.massKg < 700f || spec.massKg > 3000f)
                {
                    itemOk = false;
                    sb.AppendLine($"FAIL [{v.Id}]: massKg {spec.massKg} out of [700, 3000]");
                }
                if (spec.torqueCurve == null || spec.torqueCurve.keys == null || spec.torqueCurve.keys.Length < 5)
                {
                    itemOk = false;
                    sb.AppendLine($"FAIL [{v.Id}]: torqueCurve requires 5+ keys");
                }
                if (spec.gearRatios == null || spec.gearRatios.Length != 6)
                {
                    itemOk = false;
                    sb.AppendLine($"FAIL [{v.Id}]: gearRatios.Length must be 6");
                }
                if (spec.fuelTankCapacityLiters <= 0f)
                {
                    itemOk = false;
                    sb.AppendLine($"FAIL [{v.Id}]: fuelTankCapacityLiters must be > 0");
                }

                if (itemOk) passed++;
                else allValid = false;
            }

            sb.Insert(0, $"[HD/Spec] Validated {passed}/{total} CarSpecSO assets.\n");
            summary = sb.ToString().TrimEnd();
            return allValid;
        }
    }
}
#endif
