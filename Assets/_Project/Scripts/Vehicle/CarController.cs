using System;
using UnityEngine;

namespace HillDrive.Vehicle
{
    public enum DriveType
    {
        RearWheelDrive,
        AllWheelDrive,
        FrontWheelDrive
    }

    public enum GripSource
    {
        Surface = 0,
        Tyre = 1,
        Hazard = 2,
        Weather = 3,
        Damage = 4,
        Count = 5
    }

    public enum DriveMode4WD
    {
        TwoWheelDriveHigh,   // 2H: 100% Rear, normal speed
        FourWheelDriveHigh,  // 4H: 40/60 Front/Rear split, normal speed, all-terrain stability
        FourWheelDriveLow    // 4L: 50/50 Front/Rear split, crawl reduction (2.65x torque), max speed ~38 km/h
    }

    [Serializable]
    public struct WheelAxleConfig
    {
        public WheelCollider collider;
        public Transform visualTransform;
        public bool isFront;
    }

    /// <summary>
    /// Realistic Rigidbody + WheelCollider vehicle controller tuned for steep Himalayan mountain roads.
    /// Supports configurable RWD/AWD/FWD, speed-sensitive steering, anti-roll bars, automatic gearbox
    /// with RPM simulation and engine braking, slope auto-hold, and flip recovery.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Wheel References (Assign Any Model)")]
        [SerializeField] private WheelAxleConfig frontLeft;
        [SerializeField] private WheelAxleConfig frontRight;
        [SerializeField] private WheelAxleConfig rearLeft;
        [SerializeField] private WheelAxleConfig rearRight;

        [Header("Vehicle Specification (Data-Driven)")]
        [SerializeField] private CarSpecSO carSpec;
        public CarSpecSO Spec => carSpec;
        public float BrakeFadeMultiplier { get; set; } = 1.0f;
        public float EngineThermalPowerMultiplier { get; set; } = 1.0f;
        public float ChainsSpeedPenalty { get; set; } = 1.0f;
        public float HillStartBrakeTorque { get; set; } = 0f;

        [Header("Drivetrain & Power")]
        [SerializeField] private DriveType driveType = DriveType.AllWheelDrive;
        [SerializeField, Tooltip("Peak motor torque at the wheels (Nm).")]
        private float maxMotorTorque = 2400f;
        [SerializeField, Tooltip("Maximum forward speed (km/h).")]
        private float maxSpeedKmh = 110f;
        [SerializeField, Tooltip("Maximum reverse speed (km/h).")]
        private float maxReverseSpeedKmh = 28f;
        [SerializeField, Tooltip("Torque curve multiplier across normalized RPM (0..1).")]
        private AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(0f, 0.72f),
            new Keyframe(0.35f, 1.0f),
            new Keyframe(0.8f, 0.92f),
            new Keyframe(1.0f, 0.65f));

        [Header("Braking & Steering")]
        [SerializeField] private float maxBrakeTorque = 3800f;
        [SerializeField] private float handbrakeTorque = 4500f;
        [SerializeField] private float lowSpeedMaxSteerAngle = 28f;
        [SerializeField] private float highSpeedMaxSteerAngle = 9.5f;
        [SerializeField] private float highSpeedSteerThresholdKmh = 70f;
        [SerializeField] private float steeringSmoothSpeed = 5.5f;
        [SerializeField, Range(1f, 2.2f)] private float steeringCurveExponent = 1.35f;

        [Header("Stability & Suspension")]
        [SerializeField, Tooltip("Local offset lowering CoM to prevent tipping on mountain hairpins.")]
        private Vector3 centerOfMassOffset = new Vector3(0f, -0.45f, 0.08f);
        [SerializeField] private float antiRollStiffnessFront = 6500f;
        [SerializeField] private float antiRollStiffnessRear = 5500f;
        [SerializeField] private float downforceFactor = 35f;
        [SerializeField] private bool applyRecommendedSuspensionAndFriction = true;
        [SerializeField] private float suspensionSpring = 38000f;
        [SerializeField] private float suspensionDamper = 5200f;
        [SerializeField] private float suspensionDistance = 0.24f;
        [SerializeField] private float forwardGripStiffness = 1.45f;
        [SerializeField] private float sidewaysGripStiffness = 1.55f;

        [Header("Automatic Gearbox & RPM")]
        [SerializeField] private float[] gearRatios = { 3.55f, 2.30f, 1.62f, 1.20f, 0.94f };
        [SerializeField] private float reverseGearRatio = 3.40f;
        [SerializeField] private float finalDriveRatio = 3.85f;
        [SerializeField] private float idleRpm = 900f;
        [SerializeField] private float maxRpm = 6200f;
        [SerializeField] private float upshiftRpm = 5100f;
        [SerializeField] private float downshiftRpm = 2150f;
        [SerializeField] private float gearShiftDuration = 0.30f;
        [SerializeField] private float engineBrakingTorque = 240f;

        [Header("Hill Auto-Hold")]
        [SerializeField] private bool enableSlopeAutoHold = true;
        [SerializeField, Tooltip("Steeper slopes above this angle (deg) allow rollback when brakes are off.")]
        private float autoHoldMaxSlopeAngle = 28f;
        [SerializeField] private float autoHoldBrakeTorque = 2200f;
        [SerializeField] private float autoHoldSpeedThresholdMs = 1.2f;

        [Header("Realistic Mountain Drivetrain (Phase 4)")]
        [SerializeField] private bool realisticDrivetrain = true;
        [SerializeField] private DriveMode4WD mode4WD = DriveMode4WD.FourWheelDriveHigh;
        [SerializeField] private bool diffLockEnabled = false;
        [SerializeField] private bool hillDescentAssistEnabled = false;
        [SerializeField] private bool allowStalling = false;
        [SerializeField] private float[] sixSpeedRatios = { 4.15f, 2.75f, 1.85f, 1.35f, 1.00f, 0.78f };
        [SerializeField] private float transferCaseLowRatio = 2.65f;
        [SerializeField] private float transferCaseHighRatio = 1.00f;
        [SerializeField] private float lowRangeMaxSpeedKmh = 38f;
        [SerializeField] private float rpmRiseRate = 5500f;
        [SerializeField] private float rpmFallRate = 3500f;
        [SerializeField, Range(0.5f, 1.0f)] private float launchTorqueFloor = 0.70f;
        [SerializeField] private float hdcTargetSpeedKmh = 10f;
        [SerializeField] private float hdcMaxBrakeTorque = 3200f;
        [SerializeField] private float engineBrakingCompressionTorque = 650f;
        [SerializeField] private AnimationCurve realisticTorqueCurve = new AnimationCurve(
            new Keyframe(800f, 0.85f),
            new Keyframe(1200f, 0.94f),
            new Keyframe(2200f, 1.00f),
            new Keyframe(3800f, 0.98f),
            new Keyframe(5000f, 0.82f),
            new Keyframe(6200f, 0.55f));

        [Header("Flip Recovery")]
        [SerializeField] private float resetLiftHeight = 1.6f;

        public float SpeedKmh { get; private set; }
        public float CurrentRpm { get; private set; }
        public float NormalizedRpm => Mathf.InverseLerp(idleRpm, maxRpm, CurrentRpm);
        public int CurrentGearIndex { get; private set; } // 0..N-1 forward, -1 = reverse
        public bool IsReversing { get; set; }
        public bool ReverseButtonHeld { get; set; }
        public CarSpecSO ActiveSpec => carSpec;
        public bool IsBraking { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsOnDirtSurface { get; private set; }
        public float MaxWheelSlip { get; private set; }
        public float SteerNormalized => _steerInput;
        public float ThrottleNormalized => _throttleInput;
        public float BrakeNormalized => _brakeInput;
        public float HandbrakeNormalized => _handbrakeInput ? 1f : 0f;
        public bool IsLowRange
        {
            get => mode4WD == DriveMode4WD.FourWheelDriveLow;
            set => mode4WD = value ? DriveMode4WD.FourWheelDriveLow : DriveMode4WD.FourWheelDriveHigh;
        }
        public float ServiceBrakeTorque { get; private set; }
        public DriveType CurrentDriveType => driveType;
        public Rigidbody Rb => _rb;
        public WheelAxleConfig FrontLeft => frontLeft;
        public WheelAxleConfig FrontRight => frontRight;
        public WheelAxleConfig RearLeft => rearLeft;
        public WheelAxleConfig RearRight => rearRight;
        public WheelAxleConfig[] AllWheels => _allWheels ?? new[] { frontLeft, frontRight, rearLeft, rearRight };

        public bool RealisticDrivetrain => realisticDrivetrain;
        public DriveMode4WD Current4WDMode => mode4WD;
        public bool IsDiffLocked => diffLockEnabled;
        public bool IsHdcActive => hillDescentAssistEnabled;
        public bool IsHdcBraking { get; private set; }
        public bool IsEngineBraking { get; private set; }
        public bool IsSlopeAutoHolding { get; private set; }
        public float HandbrakeInput => _handbrakeInput ? 1f : 0f;
        public bool IsEngineStalled { get; private set; }
        public float EngineStrain { get; private set; }
        public float PitchAngle { get; private set; }
        public float RollAngle { get; private set; }
        public float GradePercent { get; private set; }
        public float CurrentTorqueOutput { get; private set; }
        public bool IsWaterFlooded => _isWaterFlooded;
        public float SurfaceGripMultiplier => _surfaceGripMultiplier;
        private bool _isWaterFlooded;

        public string CurrentGearDisplay
        {
            get
            {
                if (IsWaterFlooded) return "FLOOD";
                if (IsEngineStalled) return "STALL";
                if (IsReversing) return "R";
                if (Mathf.Abs(SpeedKmh) < 1f && _throttleInput < 0.05f && _brakeInput < 0.05f) return "N";
                return (CurrentGearIndex + 1).ToString();
            }
        }

        private Rigidbody _rb;
        private WheelAxleConfig[] _allWheels;
        private float _steerInput;
        private float _throttleInput;
        private float _brakeInput;
        private bool _handbrakeInput;
        private float _currentSteerAngle;
        private float _shiftTimer;
        private float _surfaceGripMultiplier = 1f;
        private float _hazardGripMultiplier = 1f;
        private bool _isFuelEmpty;
        private SurfaceDetector _surfaceDetector;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _surfaceDetector = GetComponent<SurfaceDetector>();

            if (carSpec == null)
            {
                carSpec = VehicleCatalog.LoadCarSpec(gameObject.name);
            }
            if (carSpec != null)
            {
                ApplyCarSpec(carSpec);
            }

            _allWheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
            for (int w = 0; w < 4; w++)
            {
                for (int s = 0; s < (int)GripSource.Count; s++)
                {
                    _gripMod[w, s] = 1f;
                }
            }
            _gripDirty = false;
            foreach (var w in _allWheels)
            {
                if (w.collider != null)
                {
                    // Smooth substeps at low/high speeds to keep WheelCollider stable (Task 0.4)
                    w.collider.ConfigureVehicleSubsteps(5f, 12, 8);
                }
            }
            if (applyRecommendedSuspensionAndFriction)
            {
                ApplyWheelTuning();
            }

            CurrentRpm = idleRpm;
        }

        public void ApplyCarSpec(CarSpecSO specToApply)
        {
            if (specToApply != null) carSpec = specToApply;
            if (carSpec == null) return;

            if (_rb != null)
            {
                _rb.mass = carSpec.massKg;
                centerOfMassOffset = carSpec.centerOfMassOffset;
                _rb.centerOfMass = centerOfMassOffset;
            }

            maxMotorTorque = carSpec.maxMotorTorque;
            maxSpeedKmh = carSpec.maxSpeedKmh;
            maxReverseSpeedKmh = carSpec.maxReverseSpeedKmh;
            driveType = carSpec.defaultDriveType;
            maxBrakeTorque = carSpec.maxBrakeTorque;
            handbrakeTorque = carSpec.handbrakeTorque;
            lowSpeedMaxSteerAngle = carSpec.lowSpeedMaxSteerAngle;
            highSpeedMaxSteerAngle = carSpec.highSpeedMaxSteerAngle;
            suspensionSpring = carSpec.suspensionSpring;
            suspensionDamper = carSpec.suspensionDamper;
            suspensionDistance = carSpec.suspensionDistance;
            antiRollStiffnessFront = carSpec.antiRollStiffnessFront;
            antiRollStiffnessRear = carSpec.antiRollStiffnessRear;
            if (carSpec.gearRatios != null && carSpec.gearRatios.Length > 0)
                gearRatios = carSpec.gearRatios;
            if (carSpec.reverseGearRatio > 0.1f)
                reverseGearRatio = carSpec.reverseGearRatio;
            if (carSpec.finalDriveRatio > 0.1f)
                finalDriveRatio = carSpec.finalDriveRatio;
            idleRpm = carSpec.idleRpm;
            maxRpm = carSpec.maxRpm;
            upshiftRpm = carSpec.upshiftRpm;
            downshiftRpm = carSpec.downshiftRpm;
            transferCaseLowRatio = carSpec.transferCaseLowRatio;
            lowRangeMaxSpeedKmh = carSpec.lowRangeMaxSpeedKmh;
            if (carSpec.torqueCurve != null)
                torqueCurve = carSpec.torqueCurve;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"[HD/Spec] Spec applied: {carSpec.carId} (mass={carSpec.massKg:F0}, gears={(carSpec.gearRatios != null ? carSpec.gearRatios.Length : 0)})");
#endif
        }

        public void ApplyPerformanceUpgrades(int engineLevel, int brakeLevel, int suspensionLevel, int tyreLevel)
        {
            int e = Mathf.Clamp(engineLevel, 0, 3);
            int b = Mathf.Clamp(brakeLevel, 0, 3);
            int s = Mathf.Clamp(suspensionLevel, 0, 3);
            int t = Mathf.Clamp(tyreLevel, 0, 3);

            maxMotorTorque *= (1f + e * 0.08f);
            maxSpeedKmh *= (1f + e * 0.04f);
            maxBrakeTorque *= (1f + b * 0.10f);
            handbrakeTorque *= (1f + b * 0.08f);
            antiRollStiffnessFront *= (1f + s * 0.08f);
            antiRollStiffnessRear *= (1f + s * 0.08f);
            suspensionDamper *= (1f + s * 0.06f);
            if (t > 0) SetSurfaceGripMultiplier(1f + t * 0.05f);
        }

        public void ToggleLowRange()
        {
            if (mode4WD == DriveMode4WD.FourWheelDriveLow)
                Set4WDMode(DriveMode4WD.FourWheelDriveHigh);
            else
                Set4WDMode(DriveMode4WD.FourWheelDriveLow);
        }

        public void Cycle4WDMode()
        {
            if (mode4WD == DriveMode4WD.TwoWheelDriveHigh)
                Set4WDMode(DriveMode4WD.FourWheelDriveHigh);
            else if (mode4WD == DriveMode4WD.FourWheelDriveHigh)
                Set4WDMode(DriveMode4WD.FourWheelDriveLow);
            else
                Set4WDMode(DriveMode4WD.TwoWheelDriveHigh);
        }

        public void Set4WDMode(DriveMode4WD mode)
        {
            mode4WD = mode;
            driveType = (mode == DriveMode4WD.TwoWheelDriveHigh) ? DriveType.RearWheelDrive : DriveType.AllWheelDrive;
        }

        public void ToggleDiffLock() => diffLockEnabled = !diffLockEnabled;
        public void SetDiffLock(bool locked) => diffLockEnabled = locked;
        public void ToggleHillDescentAssist() => hillDescentAssistEnabled = !hillDescentAssistEnabled;
        public void SetHillDescentAssist(bool enabled) => hillDescentAssistEnabled = enabled;

        public void SetLowRange(bool low) => Set4WDMode(low ? DriveMode4WD.FourWheelDriveLow : DriveMode4WD.FourWheelDriveHigh);
        public void SetDriveType(DriveType dt)
        {
            driveType = dt;
            if (dt == DriveType.RearWheelDrive) mode4WD = DriveMode4WD.TwoWheelDriveHigh;
            else if (mode4WD == DriveMode4WD.TwoWheelDriveHigh) mode4WD = DriveMode4WD.FourWheelDriveHigh;
        }
        public void SetFuelEmpty(bool empty) => _isFuelEmpty = empty;

        public void SetWaterFlooded(bool flooded)
        {
            _isWaterFlooded = flooded;
            if (flooded)
            {
                IsEngineStalled = true;
            }
        }

        public void StallEngine(bool stalled)
        {
            IsEngineStalled = stalled;
        }

        [System.Obsolete("Use SetGripAllWheels(GripSource.Hazard, mult)")]
        public void SetHazardGripMultiplier(float mult)
        {
            SetGripAllWheels(GripSource.Hazard, Mathf.Clamp(mult, 0.15f, 1.60f));
        }

        public void SetInputs(float steer, float throttle, float brake, bool handbrake)
        {
            _steerInput = Mathf.Clamp(steer, -1f, 1f);
            _throttleInput = Mathf.Clamp01(throttle);
            _brakeInput = Mathf.Clamp01(brake);
            _handbrakeInput = handbrake;
        }

        public void ResetCar()
        {
            Vector3 pos;
            Quaternion rot;
            if (HillDrive.Gameplay.PlayerVehicleSpawner.HasInitialSpawn)
            {
                pos = HillDrive.Gameplay.PlayerVehicleSpawner.InitialSpawnPosition + Vector3.up * 0.45f;
                rot = HillDrive.Gameplay.PlayerVehicleSpawner.InitialSpawnRotation;
            }
            else
            {
                pos = transform.position + Vector3.up * resetLiftHeight;
                float yaw = transform.eulerAngles.y;
                rot = Quaternion.Euler(0f, yaw, 0f);
            }
            ResetToPose(pos, rot);
        }

        public void ResetToPose(Vector3 worldPos, Quaternion worldRot)
        {
            if (_rb != null)
            {
                _rb.position = worldPos;
                _rb.rotation = worldRot;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(worldPos, worldRot);
            Physics.SyncTransforms();

            IsReversing = false;
            CurrentGearIndex = 0;
            CurrentRpm = idleRpm;
            IsEngineStalled = false;
            EngineStrain = 0f;
            IsHdcBraking = false;
            IsEngineBraking = false;
        }

        private readonly float[,] _gripMod = new float[4, (int)GripSource.Count];
        private bool _gripDirty;

        public float ForwardGripStiffness => forwardGripStiffness;
        public float SidewaysGripStiffness => sidewaysGripStiffness;

        public void SetGrip(int wheel, GripSource src, float mul)
        {
            if (wheel < 0 || wheel >= 4) return;
            int s = (int)src;
            if (s < 0 || s >= (int)GripSource.Count) return;
            if (!Mathf.Approximately(_gripMod[wheel, s], mul))
            {
                _gripMod[wheel, s] = mul;
                _gripDirty = true;
            }
        }

        public void SetGripAllWheels(GripSource src, float mul)
        {
            for (int w = 0; w < 4; w++)
            {
                SetGrip(w, src, mul);
            }
        }

        public float GetGripMultiplier(int wheel, GripSource src)
        {
            if (wheel < 0 || wheel >= 4) return 1f;
            int s = (int)src;
            if (s < 0 || s >= (int)GripSource.Count) return 1f;
            return _gripMod[wheel, s];
        }

        public float GetFinalWheelGrip(int wheel)
        {
            if (wheel < 0 || wheel >= 4) return 1f;
            float m = 1f;
            for (int s = 0; s < (int)GripSource.Count; s++)
            {
                m *= _gripMod[wheel, s];
            }
            return Mathf.Clamp(m, 0.15f, 1.60f);
        }

        public void BindWheelVisuals(Transform fl, Transform fr, Transform rl, Transform rr)
        {
            frontLeft.visualTransform = fl;
            frontRight.visualTransform = fr;
            rearLeft.visualTransform = rl;
            rearRight.visualTransform = rr;
            _allWheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
        }

        [System.Obsolete("Use SetGrip / SetGripAllWheels with GripSource")]
        public void SetSurfaceGripMultiplier(float multiplier)
        {
            SetGripAllWheels(GripSource.Surface, Mathf.Clamp(multiplier, 0.15f, 1.60f));
        }

        private void FixedUpdate()
        {
            if (_allWheels == null || _allWheels.Length < 4) return;

            if (_gripDirty)
            {
                ApplyGrip();
            }

            float forwardSpeedMs = Vector3.Dot(_rb.linearVelocity, transform.forward);
            SpeedKmh = _rb.linearVelocity.magnitude * 3.6f;

            UpdateSteering();

            if (realisticDrivetrain)
            {
                UpdateRealisticGearAndRpm(forwardSpeedMs);
                ApplyRealisticDriveAndBrakes(forwardSpeedMs);
            }
            else
            {
                UpdateGearAndReverseState(forwardSpeedMs);
                ApplyDriveAndBrakes(forwardSpeedMs);
            }
            ApplyAntiRollBar(frontLeft.collider, frontRight.collider, antiRollStiffnessFront);
            ApplyAntiRollBar(rearLeft.collider, rearRight.collider, antiRollStiffnessRear);
            ApplyDownforce();
            SampleGroundAndSlip();
        }

        private void LateUpdate()
        {
            SyncAllWheelVisuals();
        }

        private void UpdateSteering()
        {
            float speedFactor = Mathf.Clamp01(SpeedKmh / Mathf.Max(1f, highSpeedSteerThresholdKmh));
            float maxAngle = Mathf.Lerp(lowSpeedMaxSteerAngle, highSpeedMaxSteerAngle, speedFactor);
            float curved = Mathf.Sign(_steerInput) * Mathf.Pow(Mathf.Abs(_steerInput), steeringCurveExponent);
            float targetAngle = curved * maxAngle;

            _currentSteerAngle = Mathf.Lerp(_currentSteerAngle, targetAngle, Time.fixedDeltaTime * steeringSmoothSpeed);
            if (frontLeft.collider != null) frontLeft.collider.steerAngle = _currentSteerAngle;
            if (frontRight.collider != null) frontRight.collider.steerAngle = _currentSteerAngle;
        }

        private void UpdateGearAndReverseState(float forwardSpeedMs)
        {
            // Respect explicit Reverse button hold so CarController never cancels reverse on first throttle frame
            if (ReverseButtonHeld && forwardSpeedMs < 0.8f)
            {
                IsReversing = true;
            }
            else if (!IsReversing)
            {
                if (_brakeInput > 0.15f && _throttleInput < 0.05f && forwardSpeedMs < 0.6f)
                    IsReversing = true;
            }
            else if (!ReverseButtonHeld)
            {
                if (_throttleInput > 0.1f && forwardSpeedMs > -0.8f)
                    IsReversing = false;
            }

            float avgWheelRpm = GetAverageDrivenWheelRpm();
            float ratio = IsReversing
                ? reverseGearRatio
                : gearRatios[Mathf.Clamp(CurrentGearIndex, 0, gearRatios.Length - 1)];

            float wheelDrivenRpm = Mathf.Abs(avgWheelRpm) * ratio * finalDriveRatio;
            float throttleRpmBoost = _throttleInput * 1100f;
            float targetRpm = Mathf.Clamp(Mathf.Max(idleRpm, wheelDrivenRpm + throttleRpmBoost), idleRpm, maxRpm);
            CurrentRpm = Mathf.Lerp(CurrentRpm, targetRpm, Time.fixedDeltaTime * 8f);

            if (_shiftTimer > 0f)
            {
                _shiftTimer -= Time.fixedDeltaTime;
                return;
            }

            if (!IsReversing)
            {
                if (CurrentRpm >= upshiftRpm && CurrentGearIndex < gearRatios.Length - 1 && _throttleInput > 0.1f)
                {
                    CurrentGearIndex++;
                    _shiftTimer = gearShiftDuration;
                }
                else if (CurrentRpm <= downshiftRpm && CurrentGearIndex > 0)
                {
                    CurrentGearIndex--;
                    _shiftTimer = gearShiftDuration;
                }
            }
        }

        private void ApplyDriveAndBrakes(float forwardSpeedMs)
        {
            float motorTorque = 0f;
            float brakeTorque = 0f;

            float effectiveMaxSpeed = (IsLowRange ? Mathf.Min(maxSpeedKmh, 48f) : maxSpeedKmh) * ChainsSpeedPenalty;
            float lowRangeTorqueBoost = IsLowRange ? 1.65f : 1f;

            if (_shiftTimer <= 0f && !_isFuelEmpty)
            {
                if (IsReversing)
                {
                    if (_throttleInput > 0.05f && SpeedKmh < maxReverseSpeedKmh)
                    {
                        motorTorque = -_throttleInput * maxMotorTorque * 0.85f * lowRangeTorqueBoost * EngineThermalPowerMultiplier;
                    }
                    if (_brakeInput > 0.05f)
                    {
                        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
                        // Single brake pedal acts as holding brake when stationary
                        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
                        {
                            brakeTorque = Mathf.Max(brakeTorque, handbrakeTorque);
                        }
                    }
                }
                else
                {
                    if (_throttleInput > 0.05f && SpeedKmh < effectiveMaxSpeed)
                    {
                        float ratioScale = gearRatios[CurrentGearIndex] / gearRatios[0];
                        float curveMult = torqueCurve.Evaluate(NormalizedRpm);
                        motorTorque = _throttleInput * maxMotorTorque * lowRangeTorqueBoost * Mathf.Lerp(0.45f, 1.0f, ratioScale) * curveMult * EngineThermalPowerMultiplier;
                    }

                    if (_brakeInput > 0.05f)
                    {
                        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
                        // Single brake pedal acts as holding brake when stationary
                        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
                        {
                            brakeTorque = Mathf.Max(brakeTorque, handbrakeTorque);
                        }
                    }
                }
            }
            else if (_isFuelEmpty && _brakeInput > 0.05f)
            {
                brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
            }

            float serviceBrakeTorque = (_isFuelEmpty && _brakeInput > 0.05f)
                ? (_brakeInput * maxBrakeTorque * BrakeFadeMultiplier)
                : ((_brakeInput > 0.05f && (!IsReversing ? !(_throttleInput > 0.05f) : forwardSpeedMs > 0.5f || _throttleInput <= 0.05f))
                    ? (_brakeInput * maxBrakeTorque * BrakeFadeMultiplier)
                    : 0f);
            ServiceBrakeTorque = serviceBrakeTorque;

            // Engine braking when off throttle while rolling forward (does NOT heat service brake rotors)
            if (_throttleInput < 0.05f && _brakeInput < 0.05f && forwardSpeedMs > 1.5f)
            {
                brakeTorque += engineBrakingTorque * (CurrentGearIndex == 0 ? 1.2f : 0.85f);
            }

            if (HillStartBrakeTorque > 0f && _throttleInput < 0.05f)
            {
                brakeTorque = Mathf.Max(brakeTorque, HillStartBrakeTorque);
            }

            // Configurable hill slope auto-hold
            float slopeAngle = Vector3.Angle(transform.up, Vector3.up);
            bool shouldAutoHold = enableSlopeAutoHold
                                  && IsGrounded
                                  && _throttleInput < 0.05f
                                  && (!IsReversing || _brakeInput < 0.05f)
                                  && _rb.linearVelocity.magnitude < autoHoldSpeedThresholdMs
                                  && slopeAngle > 2f
                                  && slopeAngle <= autoHoldMaxSlopeAngle;

            IsSlopeAutoHolding = shouldAutoHold && (_surfaceDetector == null || !_surfaceDetector.HasLostSupport);
            if (IsSlopeAutoHolding)
            {
                brakeTorque = Mathf.Max(brakeTorque, autoHoldBrakeTorque);
            }

            IsBraking = brakeTorque > 150f || _handbrakeInput;

            float frontMotor = 0f;
            float rearMotor = 0f;
            switch (driveType)
            {
                case DriveType.AllWheelDrive:
                    frontMotor = motorTorque * 0.45f;
                    rearMotor = motorTorque * 0.55f;
                    break;
                case DriveType.RearWheelDrive:
                    rearMotor = motorTorque;
                    break;
                case DriveType.FrontWheelDrive:
                    frontMotor = motorTorque;
                    break;
            }

            ApplyToWheel(frontLeft.collider, frontMotor, brakeTorque);
            ApplyToWheel(frontRight.collider, frontMotor, brakeTorque);

            float rearBrake = _handbrakeInput ? Mathf.Max(brakeTorque, handbrakeTorque) : brakeTorque;
            ApplyToWheel(rearLeft.collider, rearMotor, rearBrake);
            ApplyToWheel(rearRight.collider, rearMotor, rearBrake);
        }

        private void UpdateRealisticGearAndRpm(float forwardSpeedMs)
        {
            PitchAngle = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            GradePercent = Mathf.Tan(PitchAngle * Mathf.Deg2Rad) * 100f;

            RollAngle = Mathf.Asin(Mathf.Clamp(transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;

            if (ReverseButtonHeld && forwardSpeedMs < 0.8f)
            {
                IsReversing = true;
            }
            else if (!IsReversing)
            {
                if (_brakeInput > 0.15f && _throttleInput < 0.05f && forwardSpeedMs < 0.5f)
                    IsReversing = true;
            }
            else if (!ReverseButtonHeld)
            {
                if ((_throttleInput > 0.1f && forwardSpeedMs > -0.6f) || forwardSpeedMs > 0.56f)
                    IsReversing = false;
            }

            if (allowStalling && !IsReversing && CurrentGearIndex >= 2 && forwardSpeedMs < 0.3f && _brakeInput > 0.5f && _throttleInput < 0.05f)
            {
                IsEngineStalled = true;
            }
            if (IsEngineStalled)
            {
                CurrentRpm = Mathf.MoveTowards(CurrentRpm, 0f, Time.fixedDeltaTime * 1200f);
                if (!_isWaterFlooded && _throttleInput > 0.3f && _brakeInput < 0.1f)
                {
                    IsEngineStalled = false;
                }
                return;
            }

            float avgWheelRpm = GetAverageDrivenWheelRpm();
            float curGearRatio = IsReversing
                ? reverseGearRatio
                : sixSpeedRatios[Mathf.Clamp(CurrentGearIndex, 0, sixSpeedRatios.Length - 1)];

            float transferRatio = (mode4WD == DriveMode4WD.FourWheelDriveLow) ? transferCaseLowRatio : transferCaseHighRatio;
            float wheelDrivenRpm = Mathf.Abs(avgWheelRpm) * curGearRatio * finalDriveRatio * transferRatio;

            // Free-rev engine model + speed-based wheel coupling (Task 1.2)
            float targetFreeRpm = Mathf.Lerp(idleRpm, maxRpm, _throttleInput);
            float revStep = (_throttleInput > 0.05f ? rpmRiseRate : rpmFallRate) * Time.fixedDeltaTime;
            float freeRevRpm = Mathf.MoveTowards(CurrentRpm, targetFreeRpm, revStep);
            float wheelCoupling = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(SpeedKmh / 8f));
            CurrentRpm = Mathf.Clamp(Mathf.Lerp(freeRevRpm, Mathf.Max(idleRpm, wheelDrivenRpm), wheelCoupling), idleRpm, maxRpm);

            if (_shiftTimer > 0f)
            {
                _shiftTimer -= Time.fixedDeltaTime;
                return;
            }

            if (IsReversing) return;

            bool isClimbing = PitchAngle > 4.0f;
            bool isDescending = PitchAngle < -4.0f;

            float dynamicUpshiftRpm = isClimbing ? Mathf.Lerp(upshiftRpm, 5400f, Mathf.Clamp01(PitchAngle / 15f)) : upshiftRpm;
            float dynamicDownshiftRpm = isClimbing ? Mathf.Lerp(downshiftRpm, 3200f, Mathf.Clamp01(PitchAngle / 15f)) : downshiftRpm;

            if (isDescending && _throttleInput < 0.08f)
            {
                if (CurrentGearIndex > 1 && SpeedKmh < 45f)
                {
                    CurrentGearIndex--;
                    _shiftTimer = gearShiftDuration * 1.2f;
                    return;
                }
                else if (CurrentGearIndex > 0 && SpeedKmh < 22f)
                {
                    CurrentGearIndex--;
                    _shiftTimer = gearShiftDuration * 1.2f;
                    return;
                }
            }

            if (isClimbing && _throttleInput > 0.2f)
            {
                if (CurrentGearIndex > 0 && (CurrentRpm < dynamicDownshiftRpm || (PitchAngle > 9f && CurrentGearIndex > 1 && SpeedKmh < 35f)))
                {
                    CurrentGearIndex--;
                    _shiftTimer = gearShiftDuration * 0.8f;
                    return;
                }
            }

            if (CurrentRpm >= dynamicUpshiftRpm && CurrentGearIndex < sixSpeedRatios.Length - 1 && _throttleInput > 0.1f && SpeedKmh >= 12f)
            {
                bool slopeBlocksUpshift = isClimbing && (
                    (CurrentGearIndex >= 1 && SpeedKmh < 24f) ||
                    (CurrentGearIndex >= 2 && SpeedKmh < 40f) ||
                    (CurrentGearIndex >= 3 && SpeedKmh < 58f)
                );

                if (!slopeBlocksUpshift)
                {
                    CurrentGearIndex++;
                    _shiftTimer = gearShiftDuration;
                }
            }
            else if ((CurrentRpm <= dynamicDownshiftRpm || SpeedKmh < 6f) && CurrentGearIndex > 0)
            {
                CurrentGearIndex--;
                _shiftTimer = gearShiftDuration;
            }

            if (isClimbing && _throttleInput > 0.05f)
            {
                float climbSeverity = Mathf.Clamp01((PitchAngle - 2f) / 14f);
                float gearStruggle = Mathf.Clamp01((CurrentGearIndex + 1) / 3f);
                EngineStrain = Mathf.Clamp01(climbSeverity * _throttleInput * (0.35f + 0.65f * gearStruggle));
            }
            else
            {
                EngineStrain = Mathf.MoveTowards(EngineStrain, 0f, Time.fixedDeltaTime * 2.5f);
            }
        }

        private void ApplyRealisticDriveAndBrakes(float forwardSpeedMs)
        {
            float totalMotorTorque = 0f;
            float brakeTorque = 0f;
            IsEngineBraking = false;
            IsHdcBraking = false;

            if (IsEngineStalled)
            {
                brakeTorque = (_brakeInput > 0.05f) ? _brakeInput * maxBrakeTorque : 800f;
                ApplyTorqueToAxles(0f, brakeTorque);
                return;
            }

            float transferMultiplier = (mode4WD == DriveMode4WD.FourWheelDriveLow) ? transferCaseLowRatio : transferCaseHighRatio;
            float topSpeed = ((mode4WD == DriveMode4WD.FourWheelDriveLow) ? lowRangeMaxSpeedKmh : maxSpeedKmh) * ChainsSpeedPenalty;

            if (_shiftTimer <= 0f && !_isFuelEmpty)
            {
                if (IsReversing)
                {
                    if (_throttleInput > 0.05f && SpeedKmh < maxReverseSpeedKmh)
                    {
                        totalMotorTorque = -_throttleInput * maxMotorTorque * 0.90f * EngineThermalPowerMultiplier;
                    }
                    if (_brakeInput > 0.05f)
                    {
                        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
                        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
                            brakeTorque = Mathf.Max(brakeTorque, handbrakeTorque);
                    }
                }
                else
                {
                    if (_throttleInput > 0.05f && SpeedKmh < topSpeed)
                    {
                        float curveMult = realisticTorqueCurve.Evaluate(CurrentRpm);
                        if (SpeedKmh < 10f && CurrentRpm <= 2500f)
                        {
                            curveMult = Mathf.Max(curveMult, launchTorqueFloor);
                        }
                        // Significant low-gear leverage so mountain hill climb accelerates instantly from idle
                        float gearLeverage = (CurrentGearIndex == 0 || IsReversing) ? 1.75f : (CurrentGearIndex == 1 ? 1.35f : 1.0f);
                        float gearMult = sixSpeedRatios[CurrentGearIndex] / sixSpeedRatios[0];
                        float strainTorquePenalty = 1f - (EngineStrain * 0.20f);

                        totalMotorTorque = _throttleInput * maxMotorTorque * transferMultiplier * gearLeverage * Mathf.Lerp(0.65f, 1.0f, gearMult) * curveMult * strainTorquePenalty * EngineThermalPowerMultiplier;
                    }

                    if (_brakeInput > 0.05f)
                    {
                        brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
                        if (forwardSpeedMs < 0.8f && forwardSpeedMs > -0.8f)
                            brakeTorque = Mathf.Max(brakeTorque, maxBrakeTorque);
                    }
                }
            }
            else if (_isFuelEmpty && _brakeInput > 0.05f)
            {
                brakeTorque = _brakeInput * maxBrakeTorque * BrakeFadeMultiplier;
            }

            CurrentTorqueOutput = totalMotorTorque;

            if (_throttleInput < 0.05f && _brakeInput < 0.05f && forwardSpeedMs > 0.8f)
            {
                if (PitchAngle < -3.0f)
                {
                    float descentFactor = Mathf.Clamp01((-PitchAngle - 2f) / 10f);
                    float gearComp = sixSpeedRatios[CurrentGearIndex] / sixSpeedRatios[0];
                    float compBraking = engineBrakingCompressionTorque * gearComp * (0.8f + 0.6f * descentFactor);
                    brakeTorque += compBraking;
                    IsEngineBraking = true;
                }
                else
                {
                    brakeTorque += engineBrakingTorque * (CurrentGearIndex == 0 ? 1.2f : 0.85f);
                }
            }

            if (hillDescentAssistEnabled && PitchAngle < -3.5f && _throttleInput < 0.05f && _brakeInput < 0.05f && forwardSpeedMs > 0.2f)
            {
                float targetSpeed = (mode4WD == DriveMode4WD.FourWheelDriveLow) ? 6f : hdcTargetSpeedKmh;
                if (SpeedKmh > targetSpeed)
                {
                    float overspeed = SpeedKmh - targetSpeed;
                    float hdcBrake = Mathf.Clamp(overspeed * 450f, 400f, hdcMaxBrakeTorque);
                    brakeTorque = Mathf.Max(brakeTorque, hdcBrake);
                    IsHdcBraking = true;
                }
            }

            float slopeAbs = Mathf.Abs(PitchAngle);
            bool shouldAutoHold = enableSlopeAutoHold
                                  && IsGrounded
                                  && _throttleInput < 0.08f
                                  && (!IsReversing || _brakeInput < 0.05f)
                                  && _rb.linearVelocity.magnitude < autoHoldSpeedThresholdMs
                                  && slopeAbs > 2.0f
                                  && slopeAbs <= autoHoldMaxSlopeAngle;

            IsSlopeAutoHolding = shouldAutoHold && (_surfaceDetector == null || !_surfaceDetector.HasLostSupport);
            if (IsSlopeAutoHolding)
            {
                brakeTorque = Mathf.Max(brakeTorque, autoHoldBrakeTorque);
            }

            if (HillStartBrakeTorque > 0f && _throttleInput < 0.05f)
            {
                brakeTorque = Mathf.Max(brakeTorque, HillStartBrakeTorque);
            }

            if (_throttleInput > 0.15f && _brakeInput < 0.05f)
            {
                if (_rb != null && _rb.IsSleeping()) _rb.WakeUp();
                HillStartBrakeTorque = 0f;
                IsHdcBraking = false;
                IsSlopeAutoHolding = false;
                _handbrakeInput = false;
                if (SpeedKmh < 2.0f && brakeTorque > 50f)
                {
                    brakeTorque = 0f;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    Debug.LogWarning("[HD/Stuck] SafetyNet cleared residual brakeTorque while throttle held.");
#endif
                }
            }

            IsBraking = brakeTorque > 150f || _handbrakeInput;

            ApplyTorqueToAxles(totalMotorTorque, brakeTorque);
        }

        private void ApplyTorqueToAxles(float totalMotorTorque, float baseBrakeTorque)
        {
            // Permanent All-Wheel Drive (45/55 split across all 4 wheels, no dead open-diff slip)
            float frontTorque = totalMotorTorque * 0.45f;
            float rearTorque = totalMotorTorque * 0.55f;

            float rearBrake = _handbrakeInput ? Mathf.Max(baseBrakeTorque, handbrakeTorque) : baseBrakeTorque;

            ApplyToWheel(frontLeft.collider, frontTorque * 0.50f, baseBrakeTorque);
            ApplyToWheel(frontRight.collider, frontTorque * 0.50f, baseBrakeTorque);
            ApplyToWheel(rearLeft.collider, rearTorque * 0.50f, rearBrake);
            ApplyToWheel(rearRight.collider, rearTorque * 0.50f, rearBrake);
        }

        private static void DistributeAxleTorque(WheelCollider left, WheelCollider right, float axleTorque, float brake)
        {
            if (left == null && right == null) return;
            if (left == null) { ApplyToWheel(right, axleTorque, brake); return; }
            if (right == null) { ApplyToWheel(left, axleTorque, brake); return; }

            float rpmLeft = Mathf.Abs(left.rpm);
            float rpmRight = Mathf.Abs(right.rpm);
            float rpmDiff = rpmLeft - rpmRight;

            float splitLeft = 0.5f;
            float splitRight = 0.5f;

            if (Mathf.Abs(rpmDiff) > 60f)
            {
                if (rpmLeft > rpmRight)
                {
                    splitLeft = 0.65f;
                    splitRight = 0.35f;
                }
                else
                {
                    splitLeft = 0.35f;
                    splitRight = 0.65f;
                }
            }

            ApplyToWheel(left, axleTorque * splitLeft, brake);
            ApplyToWheel(right, axleTorque * splitRight, brake);
        }

        private static void ApplyToWheel(WheelCollider wc, float motor, float brake)
        {
            if (wc == null) return;
            wc.motorTorque = motor;
            wc.brakeTorque = brake;
        }

        private float GetAverageDrivenWheelRpm()
        {
            float sum = 0f;
            int count = 0;
            foreach (var w in _allWheels)
            {
                if (w.collider == null) continue;
                bool driven = (mode4WD != DriveMode4WD.TwoWheelDriveHigh) || !w.isFront;
                if (driven)
                {
                    sum += w.collider.rpm;
                    count++;
                }
            }
            return count > 0 ? sum / count : 0f;
        }

        private void ApplyAntiRollBar(WheelCollider left, WheelCollider right, float stiffness)
        {
            if (left == null || right == null) return;

            float travelLeft = 1f;
            float travelRight = 1f;

            bool groundedLeft = left.GetGroundHit(out WheelHit hitLeft);
            if (groundedLeft)
                travelLeft = (-left.transform.InverseTransformPoint(hitLeft.point).y - left.radius) / left.suspensionDistance;

            bool groundedRight = right.GetGroundHit(out WheelHit hitRight);
            if (groundedRight)
                travelRight = (-right.transform.InverseTransformPoint(hitRight.point).y - right.radius) / right.suspensionDistance;

            float antiRollForce = (travelLeft - travelRight) * stiffness;

            if (groundedLeft)
                _rb.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            if (groundedRight)
                _rb.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
        }

        private void ApplyDownforce()
        {
            if (!IsGrounded) return;
            _rb.AddForce(-transform.up * (downforceFactor * _rb.linearVelocity.magnitude));
        }

        private void SampleGroundAndSlip()
        {
            bool grounded = false;
            bool dirt = false;
            float maxSlip = 0f;

            foreach (var w in _allWheels)
            {
                if (w.collider == null) continue;
                if (w.collider.GetGroundHit(out WheelHit hit))
                {
                    grounded = true;
                    float slip = Mathf.Max(Mathf.Abs(hit.forwardSlip), Mathf.Abs(hit.sidewaysSlip));
                    if (slip > maxSlip) maxSlip = slip;

                    if (hit.collider != null && (hit.collider is TerrainCollider || hit.collider.CompareTag("SoftShoulder") || hit.collider.name.Contains("Shoulder") || (hit.collider.sharedMaterial != null && hit.collider.sharedMaterial.name.Contains("Shoulder"))))
                    {
                        dirt = true;
                    }
                }
            }

            IsGrounded = grounded;
            IsOnDirtSurface = dirt;
            MaxWheelSlip = maxSlip;
        }

        private readonly float[] _wheelSpinAngles = new float[4];

        private void SyncAllWheelVisuals()
        {
            if (_allWheels == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _allWheels.Length && i < 4; i++)
            {
                var w = _allWheels[i];
                if (w.collider == null || w.visualTransform == null) continue;

                // Keep suspension vertical travel from WheelCollider without corrupting local axle orientation
                w.collider.GetWorldPose(out Vector3 worldPos, out _);
                Vector3 localPos = transform.InverseTransformPoint(worldPos);
                Vector3 colLocal = w.collider.transform.localPosition;
                // Lock X/Z to collider hub so wheel never wobbles sideways or fore-aft; preserve Y suspension travel
                float clampedY = Mathf.Clamp(localPos.y, colLocal.y - w.collider.suspensionDistance, colLocal.y + 0.08f);
                w.visualTransform.position = transform.TransformPoint(new Vector3(colLocal.x, clampedY, colLocal.z));

                // Separate steering (Y) from axle spin (X)
                _wheelSpinAngles[i] = (_wheelSpinAngles[i] + w.collider.rpm * 6f * dt) % 360f;
                float steer = (i < 2) ? w.collider.steerAngle : 0f;
                w.visualTransform.rotation = transform.rotation * Quaternion.Euler(0f, steer, 0f) * Quaternion.Euler(_wheelSpinAngles[i], 0f, 0f);
            }
        }

        private void ApplyGrip()
        {
            if (_allWheels == null) return;
            for (int w = 0; w < _allWheels.Length && w < 4; w++)
            {
                var wc = _allWheels[w].collider;
                if (wc == null) continue;

                float m = GetFinalWheelGrip(w);
                WheelFrictionCurve fwd = wc.forwardFriction;
                fwd.stiffness = forwardGripStiffness * m;
                wc.forwardFriction = fwd;

                WheelFrictionCurve side = wc.sidewaysFriction;
                side.stiffness = (_allWheels[w].isFront ? sidewaysGripStiffness : sidewaysGripStiffness * 0.96f) * m;
                wc.sidewaysFriction = side;
            }
            _gripDirty = false;
        }

        private void ApplyWheelTuning()
        {
            for (int w = 0; w < _allWheels.Length && w < 4; w++)
            {
                var col = _allWheels[w].collider;
                if (col == null) continue;

                JointSpring spring = col.suspensionSpring;
                spring.spring = suspensionSpring;
                spring.damper = suspensionDamper;
                spring.targetPosition = 0.45f;
                col.suspensionSpring = spring;
                col.suspensionDistance = suspensionDistance;

                float combinedGrip = GetFinalWheelGrip(w);
                WheelFrictionCurve fwd = col.forwardFriction;
                fwd.stiffness = forwardGripStiffness * combinedGrip;
                col.forwardFriction = fwd;

                WheelFrictionCurve side = col.sidewaysFriction;
                side.stiffness = (_allWheels[w].isFront ? sidewaysGripStiffness : sidewaysGripStiffness * 0.96f) * combinedGrip;
                col.sidewaysFriction = side;
            }
        }
    }
}
