using System;
using System.Collections;
using HillDrive.Environment;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Phase 6: Vehicle Water Wading & River Crossing Handler.
    /// Manages hydrodynamic drag per wheel, reduced tire grip, river flow push,
    /// tire splash particles, wading audio, and engine hydro-lock stall when water
    /// exceeds the maximum safe wading depth (~0.60m).
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class WaterWadingHandler : MonoBehaviour
    {
        [Header("Vehicle & Component References")]
        [SerializeField] private CarController car;
        [SerializeField] private Rigidbody rb;

        [Header("Wading Limits (Inspector-Exposed)")]
        [Tooltip("Maximum water depth (meters) before engine intake floods and stalls (default 0.60m).")]
        [Range(0.30f, 1.20f)]
        public float wadeDepthThreshold = 0.60f;

        [Tooltip("Duration in seconds of deep submersion (>0.60m) before engine stalls.")]
        [Range(0.2f, 2.5f)]
        public float deepWaterStallDelay = 0.65f;

        [Tooltip("Minimum drying time (seconds) in shallow water before engine can restart.")]
        public float engineRestartDryTime = 1.8f;

        [Header("Hydrodynamics & Grip")]
        [Tooltip("Hydrodynamic drag multiplier opposing wheel movement through water.")]
        public float wheelWaterDrag = 480f;

        [Tooltip("Tire grip multiplier when fording slippery riverbed stones.")]
        [Range(0.2f, 0.9f)]
        public float wetRiverbedGrip = 0.48f;

        [Tooltip("Gentle lateral flow push force (Newtons) exerted by river current.")]
        public float riverFlowPushForce = 2200f;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource localAudioSource;
        [SerializeField] private AudioClip splashSound;
        [SerializeField] private AudioClip wadingLoopSound;
        [SerializeField] private AudioClip engineStallSound;
        [SerializeField] private GameObject splashParticlePrefab;

        [Header("Live Debug Telemetry")]
        [SerializeField] private bool isInWaterCrossing;
        [SerializeField] private float currentMaxWaterDepth;
        [SerializeField] private float averageWheelDepth;
        [SerializeField] private int submergedWheelCount;
        [SerializeField] private bool isEngineFlooded;
        [SerializeField] private float deepWaterTimer;
        [SerializeField] private float shallowDryTimer;

        // Events
        public event Action<float> OnWaterDepthChanged;
        public event Action<bool> OnWaterSubmersionStateChanged;
        public event Action OnEngineFlooded;
        public event Action OnEngineRecovered;

        // Public Properties
        public bool IsInWaterCrossing => isInWaterCrossing;
        public float CurrentMaxWaterDepth => currentMaxWaterDepth;
        public float AverageWheelDepth => averageWheelDepth;
        public int SubmergedWheelCount => submergedWheelCount;
        public bool IsEngineFlooded => isEngineFlooded;

        private WaterCrossingVolume _currentVolume;
        private ParticleSystem[] _wheelSplashParticles = new ParticleSystem[4];
        private AudioSource _wadingLoopSource;
        private float _lastWaterDepth;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            if (rb == null) rb = GetComponent<Rigidbody>();

            SetupAudioSources();
            SetupSplashParticles();
        }

        private void SetupAudioSources()
        {
            if (localAudioSource == null)
            {
                localAudioSource = gameObject.AddComponent<AudioSource>();
                localAudioSource.spatialBlend = 0.5f;
                localAudioSource.playOnAwake = false;
            }

            _wadingLoopSource = gameObject.AddComponent<AudioSource>();
            _wadingLoopSource.spatialBlend = 0.6f;
            _wadingLoopSource.loop = true;
            _wadingLoopSource.playOnAwake = false;
            _wadingLoopSource.volume = 0f;
        }

        private void SetupSplashParticles()
        {
            if (splashParticlePrefab == null)
            {
                splashParticlePrefab = Resources.Load<GameObject>("WaterSplashParticles");
            }

            if (splashParticlePrefab != null && car != null)
            {
                var axles = car.AllWheels;
                for (int i = 0; i < 4 && i < axles.Length; i++)
                {
                    if (axles[i].collider != null)
                    {
                        var pGo = Instantiate(splashParticlePrefab, axles[i].collider.transform);
                        pGo.name = $"WheelSplash_{i}";
                        pGo.transform.localPosition = Vector3.zero;
                        _wheelSplashParticles[i] = pGo.GetComponent<ParticleSystem>();
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var volume = other.GetComponent<WaterCrossingVolume>();
            if (volume != null)
            {
                _currentVolume = volume;
                isInWaterCrossing = true;

                // Sync audio & properties from volume if available
                if (volume.SplashClip != null) splashSound = volume.SplashClip;
                if (volume.WadingLoopClip != null) wadingLoopSound = volume.WadingLoopClip;
                if (volume.EngineStallClip != null) engineStallSound = volume.EngineStallClip;

                if (wadingLoopSound != null)
                {
                    _wadingLoopSource.clip = wadingLoopSound;
                    _wadingLoopSource.Play();
                }

                // Initial plunge splash
                if (rb.linearVelocity.magnitude > 2.0f && splashSound != null)
                {
                    localAudioSource.PlayOneShot(splashSound, Mathf.Clamp01(rb.linearVelocity.magnitude / 8f));
                }

                OnWaterSubmersionStateChanged?.Invoke(true);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_currentVolume == null)
            {
                var volume = other.GetComponent<WaterCrossingVolume>();
                if (volume != null)
                {
                    _currentVolume = volume;
                    isInWaterCrossing = true;
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var volume = other.GetComponent<WaterCrossingVolume>();
            if (volume != null && volume == _currentVolume)
            {
                ExitWaterCrossing();
            }
        }

        private void ExitWaterCrossing()
        {
            isInWaterCrossing = false;
            _currentVolume = null;
            currentMaxWaterDepth = 0f;
            averageWheelDepth = 0f;
            submergedWheelCount = 0;
            deepWaterTimer = 0f;

            if (_wadingLoopSource != null && _wadingLoopSource.isPlaying)
            {
                _wadingLoopSource.Stop();
            }

            // Restore normal grip
            if (car != null)
            {
                car.SetHazardGripMultiplier(1.0f);
            }

            // Stop particles
            for (int i = 0; i < _wheelSplashParticles.Length; i++)
            {
                if (_wheelSplashParticles[i] != null && _wheelSplashParticles[i].isPlaying)
                {
                    _wheelSplashParticles[i].Stop();
                }
            }

            OnWaterSubmersionStateChanged?.Invoke(false);
        }

        private void FixedUpdate()
        {
            if (isInWaterCrossing && (_currentVolume == null || !_currentVolume.gameObject.activeInHierarchy || !_currentVolume.enabled))
            {
                ExitWaterCrossing();
                return;
            }
            if (!isInWaterCrossing || _currentVolume == null) return;

            float waterY = _currentVolume.WaterSurfaceY;
            Vector3 flowDir = _currentVolume.FlowDirection;
            float dragCoeff = _currentVolume.WaterDragCoefficient > 0 ? _currentVolume.WaterDragCoefficient : wheelWaterDrag;
            float pushForce = _currentVolume.FlowPushForce > 0 ? _currentVolume.FlowPushForce : riverFlowPushForce;
            float grip = _currentVolume.WetGripMultiplier > 0 ? _currentVolume.WetGripMultiplier : wetRiverbedGrip;

            submergedWheelCount = 0;
            float totalDepth = 0f;
            currentMaxWaterDepth = 0f;

            var axles = car.AllWheels;
            for (int i = 0; i < 4 && i < axles.Length; i++)
            {
                var col = axles[i].collider;
                if (col == null) continue;

                Vector3 wheelContact = col.transform.position - Vector3.up * col.radius;
                if (col.GetGroundHit(out WheelHit hit))
                {
                    wheelContact = hit.point;
                }

                float wheelDepth = Mathf.Max(0f, waterY - wheelContact.y);
                if (wheelDepth > 0.02f)
                {
                    submergedWheelCount++;
                    totalDepth += wheelDepth;
                    currentMaxWaterDepth = Mathf.Max(currentMaxWaterDepth, wheelDepth);

                    // 1. Hydrodynamic drag opposite wheel motion
                    Vector3 wheelVel = rb.GetPointVelocity(wheelContact);
                    Vector3 dragForce = -wheelVel * (dragCoeff * wheelDepth);
                    rb.AddForceAtPosition(dragForce, wheelContact, ForceMode.Force);

                    // 2. Tire splash particle emission
                    UpdateWheelSplashParticles(i, wheelVel.magnitude, wheelDepth);
                }
                else
                {
                    StopWheelSplashParticles(i);
                }
            }

            averageWheelDepth = submergedWheelCount > 0 ? totalDepth / submergedWheelCount : 0f;

            // Also check chassis / engine intake height (lower grille)
            Vector3 engineIntakePos = transform.position + transform.forward * 1.5f + Vector3.up * 0.15f;
            float intakeWaterDepth = Mathf.Max(0f, waterY - (engineIntakePos.y - 0.35f));
            currentMaxWaterDepth = Mathf.Max(currentMaxWaterDepth, intakeWaterDepth);

            // 3. Reduced tire grip in wet stream
            if (submergedWheelCount > 0)
            {
                car.SetHazardGripMultiplier(grip);
            }

            // 4. Gentle flow push downstream
            if (submergedWheelCount > 0)
            {
                float submergedRatio = (float)submergedWheelCount / 4f;
                Vector3 flowPush = flowDir * (pushForce * submergedRatio * Mathf.Clamp01(averageWheelDepth / 0.5f));
                rb.AddForce(flowPush, ForceMode.Force);
            }

            // 5. Deep water engine hydro-lock stall logic
            HandleEngineWadingDepth(Time.fixedDeltaTime);

            // 6. Update Wading Audio
            UpdateWadingAudio();

            OnWaterDepthChanged?.Invoke(currentMaxWaterDepth);
        }

        private void HandleEngineWadingDepth(float dt)
        {
            float maxAllowed = _currentVolume != null && _currentVolume.MaxSafeWadeDepth > 0
                ? _currentVolume.MaxSafeWadeDepth
                : wadeDepthThreshold;

            if (currentMaxWaterDepth >= maxAllowed)
            {
                deepWaterTimer += dt;
                shallowDryTimer = 0f;

                if (deepWaterTimer >= deepWaterStallDelay && !isEngineFlooded)
                {
                    // Engine floods & stalls!
                    isEngineFlooded = true;
                    car.SetWaterFlooded(true);
                    car.StallEngine(true);

                    if (engineStallSound != null)
                    {
                        localAudioSource.PlayOneShot(engineStallSound, 0.95f);
                    }

                    OnEngineFlooded?.Invoke();
                    Debug.Log($"[HillDrive] Engine flooded! Water depth: {currentMaxWaterDepth:F2}m > safe limit {maxAllowed:F2}m");
                }
            }
            else
            {
                deepWaterTimer = Mathf.Max(0f, deepWaterTimer - dt * 2f);

                // If flooded but now pulled/rolled into shallow water (< 0.38m)
                if (isEngineFlooded && currentMaxWaterDepth < (maxAllowed * 0.65f))
                {
                    if (car.ThrottleNormalized > 0.3f)
                    {
                        shallowDryTimer += dt;
                        if (shallowDryTimer >= engineRestartDryTime)
                        {
                            // Engine recovers and cranks to life
                            isEngineFlooded = false;
                            car.SetWaterFlooded(false);
                            car.StallEngine(false);
                            shallowDryTimer = 0f;
                            OnEngineRecovered?.Invoke();
                            Debug.Log("[HillDrive] Engine dried out and restarted in shallow water!");
                        }
                    }
                }
            }
        }

        private void UpdateWadingAudio()
        {
            if (_wadingLoopSource == null || !_wadingLoopSource.isPlaying) return;

            float speed = rb.linearVelocity.magnitude;
            float targetVol = Mathf.Clamp01(speed / 6f) * 0.70f + Mathf.Clamp01(averageWheelDepth / 0.4f) * 0.25f;
            _wadingLoopSource.volume = Mathf.MoveTowards(_wadingLoopSource.volume, targetVol, Time.deltaTime * 3f);
            _wadingLoopSource.pitch = Mathf.Lerp(0.85f, 1.25f, Mathf.Clamp01(speed / 10f));
        }

        private void UpdateWheelSplashParticles(int index, float speed, float depth)
        {
            if (index < 0 || index >= _wheelSplashParticles.Length) return;
            var ps = _wheelSplashParticles[index];
            if (ps == null) return;

            if (speed > 0.6f && depth > 0.04f)
            {
                if (!ps.isPlaying) ps.Play();
                var emission = ps.emission;
                emission.rateOverTime = Mathf.Clamp(speed * 12f * (depth / 0.3f), 8f, 55f);
            }
            else
            {
                if (ps.isPlaying) ps.Stop();
            }
        }

        private void StopWheelSplashParticles(int index)
        {
            if (index < 0 || index >= _wheelSplashParticles.Length) return;
            var ps = _wheelSplashParticles[index];
            if (ps != null && ps.isPlaying) ps.Stop();
        }
    }
}
