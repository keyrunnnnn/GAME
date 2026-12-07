using System;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Stage A1: Realistic Thermodynamic Simulation for Mountain Vehicles.
    /// Simulates per-wheel brake disc heating & fade (torque drop to ~40%),
    /// engine coolant/block temperature dynamics with load/strain heating & airspeed cooling,
    /// high-altitude ambient lapse rate, overheat power loss & forced shutdown,
    /// descent brake-abuse detection with "USE LOWER GEAR" hints, and wheel brake smoke.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class VehicleThermalSystem : MonoBehaviour
    {
        [Header("Vehicle Reference")]
        [SerializeField] private CarController car;
        [SerializeField] private CarSpecSO spec;

        [Header("Ambient & Altitude Settings")]
        [SerializeField, Tooltip("Base sea-level ambient temperature (deg C).")]
        private float seaLevelAmbientC = 25f;
        [SerializeField, Tooltip("Temperature drop per 1000m elevation gain (deg C/km).")]
        private float altitudeLapseRateC = 6.5f;
        [SerializeField, Tooltip("Reference sea-level Y elevation in world space.")]
        private float seaLevelElevationY = 0f;

        [Header("Thermal State (Live Readouts)")]
        [SerializeField] private float[] brakeTemperatures = new float[4]; // 0: FL, 1: FR, 2: RL, 3: RR
        [SerializeField] private float averageBrakeTempC = 50f;
        [SerializeField] private float brakeFadeMultiplier = 1.0f;
        [SerializeField] private float engineTemperatureC = 90f;
        [SerializeField] private float enginePowerMultiplier = 1.0f;
        [SerializeField] private bool isEngineOverheating;
        [SerializeField] private bool isEngineShutdown;
        [SerializeField] private float currentAmbientTempC = 20f;
        [SerializeField] private bool isLowerGearHintActive;

        [Header("Descent Brake Protection Tuning")]
        [SerializeField, Tooltip("Continuous brake application time (s) while descending before warning triggers.")]
        private float continuousBrakingThresholdSec = 4.5f;

        [Header("Brake Smoke Visuals")]
        [SerializeField] private ParticleSystem brakeSmokePrefab;
        private ParticleSystem[] _wheelSmokeSystems = new ParticleSystem[4];

        // Public Accessors
        public float[] BrakeTemperatures => brakeTemperatures;
        public float AverageBrakeTempC => averageBrakeTempC;
        public float BrakeFadeMultiplier => brakeFadeMultiplier;
        public float EngineTemperatureC => engineTemperatureC;
        public float EnginePowerMultiplier => enginePowerMultiplier;
        public bool IsEngineOverheating => isEngineOverheating;
        public bool IsEngineShutdown => isEngineShutdown;
        public float CurrentAmbientTempC => currentAmbientTempC;
        public bool IsLowerGearHintActive => isLowerGearHintActive;

        private float _descentBrakeTimer;
        private float _criticalOverheatTimer;
        private bool _overheatWarningFired;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            if (spec == null && car != null) spec = car.Spec;

            // Initialize wheel temperatures near ambient
            UpdateAmbientTemperature();
            for (int i = 0; i < brakeTemperatures.Length; i++)
            {
                brakeTemperatures[i] = currentAmbientTempC + 25f;
            }
            engineTemperatureC = spec != null ? spec.engineNormalTempC : 90f;
            averageBrakeTempC = brakeTemperatures[0];

            CreateBrakeSmokeEffects();
        }

        public void BindSpec(CarSpecSO newSpec)
        {
            spec = newSpec;
            if (spec != null)
            {
                engineTemperatureC = spec.engineNormalTempC;
            }
        }

        private void UpdateAmbientTemperature()
        {
            float altitudeMeters = Mathf.Max(0f, transform.position.y - seaLevelElevationY);
            currentAmbientTempC = seaLevelAmbientC - (altitudeMeters / 1000f) * altitudeLapseRateC;
            currentAmbientTempC = Mathf.Clamp(currentAmbientTempC, -15f, 42f);
        }

        private void FixedUpdate()
        {
            if (car == null) return;

            UpdateAmbientTemperature();
            UpdateBrakeThermals();
            UpdateEngineThermals();
            CheckDescentBrakeAbuse();
        }

        private void UpdateBrakeThermals()
        {
            float airSpeedMs = car.Rb.linearVelocity.magnitude;
            float heatRate = spec != null ? spec.brakeHeatRate : 28f;
            float airCooling = spec != null ? spec.brakeAirCoolingRate : 0.45f;
            float ambientCooling = spec != null ? spec.brakeAmbientCoolingRate : 0.08f;
            float warmThresh = Mathf.Min(spec != null ? spec.brakeWarmThresholdC : 140f, 140f);
            float overheatThresh = Mathf.Min(spec != null ? spec.brakeOverheatThresholdC : 260f, 260f);
            float minFade = spec != null ? spec.brakeFadeMinMultiplier : 0.40f;

            var wheels = car.AllWheels;
            float tempSum = 0f;
            float worstFade = 1.0f;

            for (int i = 0; i < 4; i++)
            {
                if (i >= wheels.Length || wheels[i].collider == null) continue;
                WheelCollider wc = wheels[i].collider;

                float wheelRadSec = Mathf.Abs(wc.rpm) * (Mathf.PI * 2f / 60f);
                float brakeTorqueNm = car.ServiceBrakeTorque;

                // Heat generated from brake friction: Power = Torque * angular velocity
                // Normalized to realistic thermal rise per physics step
                float heatInput = (brakeTorqueNm / 3800f) * Mathf.Clamp(wheelRadSec / 45f, 0f, 2.5f) * heatRate * 2.8f * Time.fixedDeltaTime;

                // Convective and ambient dissipation
                float deltaFromAmbient = Mathf.Max(0f, brakeTemperatures[i] - currentAmbientTempC);
                float cooling = deltaFromAmbient * (ambientCooling + airCooling * (airSpeedMs / 18f)) * Time.fixedDeltaTime;

                brakeTemperatures[i] = Mathf.Clamp(brakeTemperatures[i] + heatInput - cooling, currentAmbientTempC, 850f);
                tempSum += brakeTemperatures[i];

                // Calculate per-wheel fade multiplier
                float wheelFade = 1.0f;
                if (brakeTemperatures[i] > warmThresh)
                {
                    float fadeFactor = Mathf.Clamp01((brakeTemperatures[i] - warmThresh) / Mathf.Max(10f, overheatThresh - warmThresh));
                    wheelFade = Mathf.Lerp(1.0f, minFade, fadeFactor);
                }
                if (wheelFade < worstFade) worstFade = wheelFade;

                // Smoke emitter update
                if (_wheelSmokeSystems[i] != null)
                {
                    var emission = _wheelSmokeSystems[i].emission;
                    bool shouldSmoke = brakeTemperatures[i] > 360f && airSpeedMs < 20f;
                    emission.enabled = shouldSmoke;
                }
            }

            averageBrakeTempC = tempSum / 4f;
            brakeFadeMultiplier = worstFade;
            car.BrakeFadeMultiplier = brakeFadeMultiplier;

            CarEvents.FireBrakeTemperatureChanged(averageBrakeTempC, brakeFadeMultiplier);
        }

        private void UpdateEngineThermals()
        {
            float airSpeedMs = car.Rb.linearVelocity.magnitude;
            float heatRate = spec != null ? spec.engineHeatRate : 3.2f;
            float coolantCooling = spec != null ? spec.engineCoolantCoolingRate : 1.8f;
            float airCooling = spec != null ? spec.engineAirCoolingRate : 0.06f;
            float normalTemp = spec != null ? spec.engineNormalTempC : 90f;
            float warnTemp = Mathf.Min(spec != null ? spec.engineWarningTempC : 108f, 108f);
            float overheatTemp = Mathf.Min(spec != null ? spec.engineOverheatTempC : 116f, 116f);
            float shutdownTemp = Mathf.Min(spec != null ? spec.engineShutdownTempC : 124f, 124f);

            if (isEngineShutdown)
            {
                // Engine cooling down when off
                float coolRate = (engineTemperatureC - currentAmbientTempC) * 0.15f * Time.fixedDeltaTime;
                engineTemperatureC = Mathf.Max(currentAmbientTempC, engineTemperatureC - coolRate);
                enginePowerMultiplier = 0f;
                car.EngineThermalPowerMultiplier = 0f;
                car.StallEngine(true);

                // Auto-recover after cooling below warning temp
                if (engineTemperatureC < warnTemp)
                {
                    isEngineShutdown = false;
                    car.StallEngine(false);
                    _criticalOverheatTimer = 0f;
                }

                CarEvents.FireEngineTemperatureChanged(engineTemperatureC, isEngineOverheating);
                return;
            }

            // Engine heating: Load = Throttle + Strain factor
            float load = car.ThrottleNormalized * 0.85f + car.EngineStrain * 0.45f;
            float rpmFactor = Mathf.Clamp01(car.CurrentRpm / 5500f);
            if (car.IsLowRange) load *= 1.18f;

            float heatInput = load * (0.4f + 0.6f * rpmFactor) * heatRate * 1.45f * Time.fixedDeltaTime;

            // Radiator + fan airflow cooling (minimum fan airflow prevents low-speed climb false overheat)
            float coolantCirculation = Mathf.Lerp(0.75f, 1.35f, rpmFactor);
            float effectiveAirMs = Mathf.Max(4.5f, airSpeedMs);
            float ramAirCooling = airCooling * (effectiveAirMs / 15f);
            float deltaFromNormal = engineTemperatureC - normalTemp;

            float cooling;
            if (deltaFromNormal > 0f)
            {
                cooling = (deltaFromNormal * 0.04f + 1f) * (coolantCooling * coolantCirculation + ramAirCooling) * Time.fixedDeltaTime;
            }
            else
            {
                // Radiator thermostat stays closed below normal temp to quickly reach optimal operating temp
                cooling = (engineTemperatureC - currentAmbientTempC) * 0.05f * Time.fixedDeltaTime;
            }

            engineTemperatureC = Mathf.Clamp(engineTemperatureC + heatInput - cooling, currentAmbientTempC, 150f);

            // Overheat & Power loss (capped at 30% cut so vehicle can still crawl out of steep climbs)
            isEngineOverheating = engineTemperatureC >= warnTemp;
            if (engineTemperatureC >= overheatTemp)
            {
                float penaltyFactor = Mathf.Clamp01((engineTemperatureC - overheatTemp) / (shutdownTemp - overheatTemp));
                enginePowerMultiplier = Mathf.Lerp(1.0f, 0.70f, penaltyFactor);
            }
            else
            {
                enginePowerMultiplier = 1.0f;
            }
            car.EngineThermalPowerMultiplier = enginePowerMultiplier;

            if (isEngineOverheating && !_overheatWarningFired)
            {
                _overheatWarningFired = true;
                CarEvents.FireEngineOverheatWarning();
            }
            else if (!isEngineOverheating)
            {
                _overheatWarningFired = false;
            }

            // Critical shutdown check
            if (engineTemperatureC >= shutdownTemp)
            {
                _criticalOverheatTimer += Time.fixedDeltaTime;
                if (_criticalOverheatTimer >= 4.0f)
                {
                    isEngineShutdown = true;
                    CarEvents.FireEngineOverheatShutdown();
                }
            }
            else
            {
                _criticalOverheatTimer = Mathf.Max(0f, _criticalOverheatTimer - Time.fixedDeltaTime * 0.5f);
            }

            CarEvents.FireEngineTemperatureChanged(engineTemperatureC, isEngineOverheating);
        }

        private void CheckDescentBrakeAbuse()
        {
            bool isSteepDescent = car.PitchAngle < -4.0f;
            bool isRidingBrakes = car.BrakeNormalized > 0.25f && car.Rb.linearVelocity.magnitude > 2.0f;

            if (isSteepDescent && isRidingBrakes)
            {
                _descentBrakeTimer += Time.fixedDeltaTime;
                if (_descentBrakeTimer >= continuousBrakingThresholdSec && averageBrakeTempC > 190f)
                {
                    if (!isLowerGearHintActive)
                    {
                        isLowerGearHintActive = true;
                        CarEvents.FireUseLowerGearHint(true);
                    }
                }
            }
            else
            {
                _descentBrakeTimer = Mathf.Max(0f, _descentBrakeTimer - Time.fixedDeltaTime * 1.5f);
                if (isLowerGearHintActive && (averageBrakeTempC < 160f || !isSteepDescent))
                {
                    isLowerGearHintActive = false;
                    CarEvents.FireUseLowerGearHint(false);
                }
            }
        }

        public void DebugHeatBrakes(float degreesC = 120f)
        {
            for (int i = 0; i < brakeTemperatures.Length; i++)
            {
                brakeTemperatures[i] = Mathf.Min(800f, brakeTemperatures[i] + degreesC);
            }
        }

        public void DebugHeatEngine(float degreesC = 30f)
        {
            engineTemperatureC = Mathf.Min(145f, engineTemperatureC + degreesC);
        }

        public void DebugCoolDownAll()
        {
            UpdateAmbientTemperature();
            for (int i = 0; i < brakeTemperatures.Length; i++)
            {
                brakeTemperatures[i] = currentAmbientTempC + 20f;
            }
            engineTemperatureC = spec != null ? spec.engineNormalTempC : 90f;
            isEngineShutdown = false;
            if (car != null) car.StallEngine(false);
        }

        private void CreateBrakeSmokeEffects()
        {
            var wheels = car != null ? car.AllWheels : null;
            if (wheels == null) return;

            for (int i = 0; i < 4; i++)
            {
                if (i >= wheels.Length || wheels[i].visualTransform == null) continue;

                var smokeGo = new GameObject($"BrakeSmoke_{i}");
                smokeGo.transform.SetParent(wheels[i].visualTransform, false);
                smokeGo.transform.localPosition = Vector3.zero;

                var ps = smokeGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.8f;
                main.startSpeed = 0.6f;
                main.startSize = 0.35f;
                main.maxParticles = 20; // Mobile cheap
                main.startColor = new Color(0.85f, 0.85f, 0.85f, 0.35f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 12;
                emission.enabled = false;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.18f;

                var renderer = smokeGo.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    var smokeMat = new Material(shader) { name = "BrakeSmoke_Mat" };
                    renderer.material = smokeMat;
                }

                _wheelSmokeSystems[i] = ps;
            }
        }
    }
}
