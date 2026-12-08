using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Audio
{
    /// <summary>
    /// Modular RPM-responsive vehicle audio controller.
    /// Reads per-vehicle VehicleAudioConfigSO, drives smooth pitch/volume from CarController,
    /// triggers gear-shift & impact SFX, and respects AudioManager volume buses.
    /// </summary>
    public class VehicleAudioController : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private VehicleAudioConfigSO config;

        private AudioSource _engineSource;
        private AudioSource _sfxSource;
        private int _lastGear = -1;
        private float _lastGearShiftTime;
        private float _lastImpactTime;
        private float _smoothedPitch = 1f;
        private float _smoothedVol = 0.4f;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            EnsureSources();
        }

        private void Start()
        {
            if (config == null)
            {
                string cleanId = gameObject.name.Replace("(Clone)", "").Trim();
                config = Resources.Load<VehicleAudioConfigSO>($"AudioConfigs/AudioConfig_{cleanId}");
            }

            if (config != null && _engineSource != null && config.idleOrLowClip != null)
            {
                _engineSource.clip = config.idleOrLowClip;
                _engineSource.loop = true;
                _engineSource.Play();

                if (config.ignitionClip != null && _sfxSource != null)
                    _sfxSource.PlayOneShot(config.ignitionClip, EffectiveSfxVol() * 0.7f);
            }

            if (car != null) _lastGear = car.CurrentGearIndex;
        }

        private void Update()
        {
            if (car == null || config == null || _engineSource == null || !_engineSource.isPlaying) return;

            float rpmNorm = Mathf.Clamp01((car.CurrentRpm - config.idleRpm) / Mathf.Max(500f, config.maxRpm - config.idleRpm));
            float targetPitch = Mathf.Lerp(config.minPitch, config.maxPitch, rpmNorm) + car.ThrottleNormalized * config.throttleLoadBoost;
            float targetVol = config.engineVolume * Mathf.Lerp(0.45f, 1.0f, rpmNorm * 0.7f + car.ThrottleNormalized * 0.3f);

            _smoothedPitch = Mathf.Lerp(_smoothedPitch, targetPitch, Time.deltaTime * 8f);
            _smoothedVol = Mathf.Lerp(_smoothedVol, targetVol, Time.deltaTime * 6f);

            _engineSource.pitch = Mathf.Clamp(_smoothedPitch, 0.5f, 2.5f);
            _engineSource.volume = _smoothedVol * EffectiveEngineVol();

            // Gear shift SFX with cooldown and upshift/downshift pitch & volume shaping
            if (car.CurrentGearIndex != _lastGear && Time.time - _lastGearShiftTime > 0.55f)
            {
                bool isUpshift = car.CurrentGearIndex > _lastGear;
                _lastGear = car.CurrentGearIndex;
                _lastGearShiftTime = Time.time;
                if (config.gearShiftClip != null && _sfxSource != null)
                {
                    _sfxSource.pitch = (isUpshift ? 1.06f : 0.88f) + Random.Range(-0.03f, 0.03f);
                    float vol = EffectiveSfxVol() * (isUpshift ? 0.22f : 0.18f);
                    _sfxSource.PlayOneShot(config.gearShiftClip, vol);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time - _lastImpactTime < 0.25f) return;
            if (collision.relativeVelocity.magnitude < 2.5f) return;
            _lastImpactTime = Time.time;
            if (_sfxSource != null && config != null && config.brakeSkidClip != null)
            {
                float vol = Mathf.Clamp01(collision.relativeVelocity.magnitude / 18f) * EffectiveSfxVol();
                _sfxSource.PlayOneShot(config.brakeSkidClip, vol * 0.5f);
            }
        }

        private void EnsureSources()
        {
            _engineSource = gameObject.AddComponent<AudioSource>();
            _engineSource.playOnAwake = false;
            _engineSource.spatialBlend = 0.25f;
            _engineSource.dopplerLevel = 0.2f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0.25f;
        }

        private static float EffectiveEngineVol() => AudioManager.Instance != null ? AudioManager.Instance.EffectiveEngineVolume : 1f;
        private static float EffectiveSfxVol() => AudioManager.Instance != null ? AudioManager.Instance.EffectiveSfxVolume : 1f;
    }
}
