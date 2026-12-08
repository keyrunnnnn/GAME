using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Handles RPM-pitched engine audio, tire skid screech/smoke on hard braking or slip,
    /// and dirt dust particles when wheels leave paved asphalt.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarEffectsController : MonoBehaviour
    {
        [Header("Audio Sources & Clips")]
        [SerializeField] private AudioSource engineAudio;
        [SerializeField] private AudioSource skidAudio;
        [SerializeField] private AudioSource dirtAudio;
        [SerializeField] private AudioSource hornAudio;
        [SerializeField] private AudioSource impactAudio;
        [SerializeField] private AudioSource ignitionAudio;
        [SerializeField] private AudioClip ignitionClip;

        private bool _hasTriggeredIgnition;

        public void TriggerIgnitionOnFirstThrottle()
        {
            if (_hasTriggeredIgnition) return;
            _hasTriggeredIgnition = true;
            if (ignitionAudio != null && ignitionClip != null)
            {
                ignitionAudio.clip = ignitionClip;
                ignitionAudio.Play();
            }
        }

        [Header("Collision SFX")]
        [SerializeField] private float minImpactSpeed = 3.5f;
        [SerializeField] private float impactCooldown = 0.35f;

        private float _lastImpactTime;

        [Header("Engine Pitch & Volume")]
        [SerializeField] private float minEnginePitch = 0.72f;
        [SerializeField] private float maxEnginePitch = 2.05f;
        [SerializeField] private float minEngineVolume = 0.45f;
        [SerializeField] private float maxEngineVolume = 0.88f;

        [Header("Skid & Dust Particles")]
        [SerializeField] private ParticleSystem tireSmokeParticles;
        [SerializeField] private ParticleSystem dirtDustParticles;
        [SerializeField] private float slipThreshold = 0.35f;

        private CarController _car;

        private void Awake()
        {
            _car = GetComponent<CarController>();
            foreach (var src in GetComponentsInChildren<AudioSource>(true))
            {
                src.playOnAwake = false;
                if (src.isPlaying) src.Stop();
            }
        }

        private void Update()
        {
            if (_car == null) return;

            UpdateEngineAudio();
            UpdateSkidEffects();
            UpdateDirtEffects();
        }

        public static event System.Action OnPlayerHornHonked;

        public void PlayHorn()
        {
            if (hornAudio != null && hornAudio.clip != null && !hornAudio.isPlaying)
            {
                hornAudio.Play();
                OnPlayerHornHonked?.Invoke();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.timeSinceLevelLoad < 2.0f) return;
            if (impactAudio == null || impactAudio.clip == null) return;
            if (Time.time - _lastImpactTime < impactCooldown) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minImpactSpeed) return;

            _lastImpactTime = Time.time;
            impactAudio.pitch = Random.Range(0.88f, 1.12f);
            impactAudio.volume = Mathf.Clamp01(impactSpeed / 18f) * 0.7f;
            impactAudio.Play();
        }

        private void UpdateEngineAudio()
        {
            if (engineAudio == null || engineAudio.clip == null) return;

            // Yield engine audio exclusively to VehicleAudioController when present (prevents dual competing loops)
            if (GetComponent<HillDrive.Audio.VehicleAudioController>() != null)
            {
                if (engineAudio.isPlaying) engineAudio.Stop();
                engineAudio.playOnAwake = false;
                return;
            }

            float throttle = _car != null ? _car.ThrottleNormalized : 0f;
            if (!_hasTriggeredIgnition && throttle > 0.05f)
            {
                TriggerIgnitionOnFirstThrottle();
            }

            if (!engineAudio.isPlaying) engineAudio.Play();

            if (ignitionAudio != null && ignitionAudio.isPlaying)
            {
                engineAudio.volume = Mathf.Lerp(engineAudio.volume, minEngineVolume * 0.35f, Time.deltaTime * 6f);
                return;
            }

            float rpmNorm = _car.NormalizedRpm;
            float throttleKick = throttle * 0.14f;

            float strainPitch = _car.RealisticDrivetrain ? _car.EngineStrain * 0.18f : 0f;
            float strainVol = _car.RealisticDrivetrain ? _car.EngineStrain * 0.22f : 0f;

            float targetPitch = Mathf.Lerp(minEnginePitch, maxEnginePitch, rpmNorm) + throttleKick + strainPitch;
            float targetVol = Mathf.Lerp(minEngineVolume, maxEngineVolume, rpmNorm) + (throttle * 0.12f) + strainVol;

            engineAudio.pitch = Mathf.Lerp(engineAudio.pitch, targetPitch, Time.deltaTime * 10f);
            engineAudio.volume = Mathf.Lerp(engineAudio.volume, targetVol, Time.deltaTime * 10f);
        }

        private void UpdateSkidEffects()
        {
            bool braking = _car.BrakeNormalized > 0.05f;
            bool skidding = !braking && _car.IsGrounded && _car.SpeedKmh > 18f && _car.MaxWheelSlip > slipThreshold;
            float skidStrength = skidding ? Mathf.InverseLerp(slipThreshold, 1.0f, _car.MaxWheelSlip) : 0f;

            if (skidAudio != null)
            {
                if (braking || !skidding)
                {
                    skidAudio.volume = 0f;
                    if (skidAudio.isPlaying) skidAudio.Stop();
                }
                else if (skidAudio.clip != null)
                {
                    if (!skidAudio.isPlaying) skidAudio.Play();
                    skidAudio.volume = Mathf.Lerp(skidAudio.volume, skidStrength * 0.35f, Time.deltaTime * 10f);
                }
            }

            if (tireSmokeParticles != null)
            {
                var emission = tireSmokeParticles.emission;
                emission.enabled = skidding;
                if (skidding && !tireSmokeParticles.isPlaying) tireSmokeParticles.Play();
            }
        }

        private void UpdateDirtEffects()
        {
            bool braking = _car.BrakeNormalized > 0.05f;
            bool kickingDust = _car.IsGrounded && _car.IsOnDirtSurface && _car.SpeedKmh > 12f;
            float dustStrength = kickingDust ? Mathf.InverseLerp(12f, 55f, _car.SpeedKmh) : 0f;

            if (dirtAudio != null)
            {
                if (braking || !kickingDust)
                {
                    dirtAudio.volume = 0f;
                    if (dirtAudio.isPlaying) dirtAudio.Stop();
                }
                else if (dirtAudio.clip != null)
                {
                    if (!dirtAudio.isPlaying) dirtAudio.Play();
                    dirtAudio.volume = Mathf.Lerp(dirtAudio.volume, dustStrength * 0.30f, Time.deltaTime * 8f);
                }
            }

            if (dirtDustParticles != null)
            {
                var emission = dirtDustParticles.emission;
                emission.enabled = kickingDust;
                if (kickingDust && !dirtDustParticles.isPlaying) dirtDustParticles.Play();
            }
        }
    }
}
