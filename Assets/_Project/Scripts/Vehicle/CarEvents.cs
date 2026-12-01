using System;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Global decoupled event bus for vehicle systems (Thermal, Braking, Tyres, Damage, Breakdown).
    /// Allows UI, Audio, and Save systems to subscribe without tight coupling.
    /// </summary>
    public static class CarEvents
    {
        // --- Thermal & Brakes (Stage A1) ---
        public static event Action<float, float> OnBrakeTemperatureChanged; // (avgBrakeTempC, brakeFadeMultiplier)
        public static event Action<float, bool> OnEngineTemperatureChanged; // (engineTempC, isOverheating)
        public static event Action OnEngineOverheatWarning;
        public static event Action OnEngineOverheatShutdown;
        public static event Action<bool> OnUseLowerGearHint; // (showHint)

        // --- Hill-Start & Chock (Stage A2) ---
        public static event Action<bool> OnHillStartAssistChanged; // (isActive)
        public static event Action<Vector3> OnChockPlaced; // (chockPosition)
        public static event Action OnChockRemoved;
        public static event Action<bool> OnChockPromptChanged; // (shouldPrompt)

        // --- Tyres & Chains (Stage A3) ---
        public static event Action<float, float> OnTyrePressureChanged; // (frontPsi, rearPsi)
        public static event Action<bool> OnChainsStateChanged; // (hasChains)
        public static event Action<int, WheelSurfaceType> OnWheelSurfaceChanged; // (wheelIndex, surface)

        // --- Damage & Puncture (Stage B Hooks) ---
        public static event Action<int> OnTyrePunctured; // (wheelIndex)
        public static event Action<int> OnTyreRepaired; // (wheelIndex)
        public static event Action<string, float> OnVehicleDamaged; // (zoneName, damageAmount)
        public static event Action<string> OnVehicleBreakdown; // (breakdownReason)

        // --- Fire Methods ---
        public static void FireBrakeTemperatureChanged(float avgTempC, float fadeMultiplier)
            => OnBrakeTemperatureChanged?.Invoke(avgTempC, fadeMultiplier);

        public static void FireEngineTemperatureChanged(float engineTempC, bool isOverheating)
            => OnEngineTemperatureChanged?.Invoke(engineTempC, isOverheating);

        public static void FireEngineOverheatWarning()
            => OnEngineOverheatWarning?.Invoke();

        public static void FireEngineOverheatShutdown()
            => OnEngineOverheatShutdown?.Invoke();

        public static void FireUseLowerGearHint(bool showHint)
            => OnUseLowerGearHint?.Invoke(showHint);

        public static void FireHillStartAssistChanged(bool isActive)
            => OnHillStartAssistChanged?.Invoke(isActive);

        public static void FireChockPlaced(Vector3 pos)
            => OnChockPlaced?.Invoke(pos);

        public static void FireChockRemoved()
            => OnChockRemoved?.Invoke();

        public static void FireChockPromptChanged(bool shouldPrompt)
            => OnChockPromptChanged?.Invoke(shouldPrompt);

        public static void FireTyrePressureChanged(float frontPsi, float rearPsi)
            => OnTyrePressureChanged?.Invoke(frontPsi, rearPsi);

        public static void FireChainsStateChanged(bool hasChains)
            => OnChainsStateChanged?.Invoke(hasChains);

        public static void FireWheelSurfaceChanged(int wheelIndex, WheelSurfaceType surface)
            => OnWheelSurfaceChanged?.Invoke(wheelIndex, surface);

        public static void FireTyrePunctured(int wheelIndex)
            => OnTyrePunctured?.Invoke(wheelIndex);

        public static void FireTyreRepaired(int wheelIndex)
            => OnTyreRepaired?.Invoke(wheelIndex);

        public static void FireVehicleDamaged(string zone, float amount)
            => OnVehicleDamaged?.Invoke(zone, amount);

        public static void FireVehicleBreakdown(string reason)
            => OnVehicleBreakdown?.Invoke(reason);
    }
}
