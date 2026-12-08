using System;
using UnityEngine;

namespace HillDrive.Vehicle
{
    [CreateAssetMenu(fileName = "CarSpec_New", menuName = "HillDrive/Car Specification")]
    public class CarSpecSO : ScriptableObject
    {
        [Header("Vehicle Identification")]
        public string carId = "TharCar";
        public string displayName = "Mahindra Thar 4x4";
        public string tagline = "2400 Nm • Balanced Himalayan Climber";
        public string resourcePrefabPath = "Vehicles/TharCar";

        [Header("Chassis & Physics")]
        public float massKg = 1750f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.45f, 0.08f);
        public DriveType defaultDriveType = DriveType.AllWheelDrive;
        public bool supports4WD = true;
        public float maxMotorTorque = 2400f;
        public float maxSpeedKmh = 110f;
        public float maxReverseSpeedKmh = 28f;

        [Header("Suspension & Steering")]
        public float suspensionSpring = 38000f;
        public float suspensionDamper = 5200f;
        public float suspensionDistance = 0.24f;
        public float antiRollStiffnessFront = 6500f;
        public float antiRollStiffnessRear = 5500f;
        public float lowSpeedMaxSteerAngle = 28f;
        public float highSpeedMaxSteerAngle = 9.5f;

        [Header("Gearbox & Torque Curve")]
        public float[] gearRatios = { 4.15f, 2.75f, 1.85f, 1.35f, 1.00f, 0.78f };
        public float reverseGearRatio = 3.40f; // UNUSED (CarController uses fixed reverse ratio)
        public float finalDriveRatio = 3.85f;  // UNUSED (CarController uses serialized finalDriveRatio)
        public float transferCaseLowRatio = 2.65f;
        public float lowRangeMaxSpeedKmh = 38f;
        public float idleRpm = 850f;
        public float maxRpm = 6200f;
        public float upshiftRpm = 5100f;
        public float downshiftRpm = 2150f;
        public AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(800f, 0.85f),
            new Keyframe(1200f, 0.94f),
            new Keyframe(2200f, 1.00f),
            new Keyframe(3800f, 0.98f),
            new Keyframe(5000f, 0.82f),
            new Keyframe(6200f, 0.55f));

        [Header("Braking & Thermal Model (Stage A1)")]
        [Tooltip("Nominal peak brake torque per wheel (Nm).")]
        public float maxBrakeTorque = 3800f;
        [Tooltip("Handbrake torque applied to rear wheels (Nm).")]
        public float handbrakeTorque = 4500f;
        [Tooltip("Rate at which braking energy converts to disc heat (deg C per sec at full brake & wheel speed).")]
        public float brakeHeatRate = 28f;
        [Tooltip("Airspeed convective cooling coefficient for brake discs.")]
        public float brakeAirCoolingRate = 0.45f;
        [Tooltip("Passive radiant cooling rate to ambient air.")]
        public float brakeAmbientCoolingRate = 0.08f;
        [Tooltip("Temperature at which brake fade begins reducing torque (deg C).")]
        public float brakeWarmThresholdC = 230f;
        [Tooltip("Temperature of critical brake overheating / maximum fade (deg C).")]
        public float brakeOverheatThresholdC = 480f;
        [Tooltip("Minimum remaining brake torque multiplier under worst-case fade (0.35 - 0.50).")]
        [Range(0.20f, 0.60f)]
        public float brakeFadeMinMultiplier = 0.40f;

        [Header("Engine Thermal Model (Stage A1)")]
        [Tooltip("Heat generated per second at maximum engine load and peak RPM.")]
        public float engineHeatRate = 3.2f;
        [Tooltip("Cooling rate provided by radiator coolant circulation.")]
        public float engineCoolantCoolingRate = 1.8f;
        [Tooltip("Additional cooling gained from ram-air airflow across the radiator.")]
        public float engineAirCoolingRate = 0.06f;
        [Tooltip("Ideal operating temperature (deg C).")]
        public float engineNormalTempC = 90f;
        [Tooltip("Warning threshold temperature (deg C).")]
        public float engineWarningTempC = 115f;
        [Tooltip("Overheat threshold temperature causing power loss (deg C).")]
        public float engineOverheatTempC = 125f;
        [Tooltip("Critical temperature causing emergency engine shutdown (deg C).")]
        public float engineShutdownTempC = 135f;

        [Header("Hill-Start & Wheel Chock (Stage A2)")]
        [Tooltip("Hill-start assist brake hold duration after releasing pedal (seconds).")]
        public float hillStartHoldDuration = 1.5f;
        [Tooltip("Minimum road gradient angle required to trigger hill-start assist (degrees).")]
        public float hillStartMinSlope = 5.0f;

        [Header("Tyres & Chains (Stage A3)")]
        public float defaultTyrePressureFrontPsi = 32f;
        public float defaultTyrePressureRearPsi = 32f;
        public float minTyrePressurePsi = 15f;
        public float maxTyrePressurePsi = 40f;
        public bool supportsChains = true;

        [Header("Fuel & Tank (Stage B)")]
        public float fuelTankCapacityLiters = 57f; // UNUSED (validated only; FuelSystem uses fullTankDurationSeconds)
        public float fullTankDurationSeconds = 420f;

        [Header("Cabin & Interior (Stage C)")]
        public Vector3 driverEyeOffset = new Vector3(0.32f, 1.38f, 0.35f);
        public Vector3 fpvCameraLocalOffset = Vector3.zero;
        public Vector3 fpvCameraLocalEuler = new Vector3(3f, 0f, 0f);
        public float cockpitFov = 68f;

        [Header("Audio Set Placeholders (Stage D)")]
        public AudioClip engineIdleClip;   // UNUSED (Phase 5)
        public AudioClip engineLowClip;    // UNUSED (Phase 5)
        public AudioClip engineHighClip;   // UNUSED (Phase 5)
        public AudioClip brakeSquealClip;  // UNUSED (Phase 5)
        public AudioClip hornClip;         // UNUSED (Phase 5)
    }
}
