using System;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Environment
{
    /// <summary>
    /// Phase 7: Dynamic Himalayan Mountain Ambience Audio System.
    /// Modulates altitude-based mountain wind gusts (louder on high ridges),
    /// distant river canyon rumble (louder in low river valleys),
    /// Himalayan birds chirping (in lower forested zones, silenced during storms),
    /// soft shoulder gravel crunch when tyres hit loose shoulder earth,
    /// and sharp tyre-on-edge danger warning beeps.
    /// </summary>
    public class HimalayanAmbienceController : MonoBehaviour
    {
        [Header("Audio Clips")]
        [SerializeField] private AudioClip windLoopClip;
        [SerializeField] private AudioClip birdsLoopClip;
        [SerializeField] private AudioClip riverRumbleClip;
        [SerializeField] private AudioClip shoulderCrunchClip;
        [SerializeField] private AudioClip edgeWarningClip;

        [Header("Player & Vehicle References")]
        [SerializeField] private CarController car;
        [SerializeField] private SurfaceDetector surfaceDetector;

        [Header("Altitude Tunings (Meters)")]
        [Tooltip("Lowest valley floor altitude where river roar is maximum (meters).")]
        [SerializeField] private float riverMaxAltitude = 110f;

        [Tooltip("Altitude above which distant river roar completely fades out (meters).")]
        [SerializeField] private float riverCutoffAltitude = 185f;

        [Tooltip("Ridge crest altitude where mountain wind howling reaches maximum (meters).")]
        [SerializeField] private float windMaxAltitude = 280f;

        [Tooltip("Base altitude where mountain wind is calm (meters).")]
        [SerializeField] private float windMinAltitude = 100f;

        [Tooltip("Max altitude for forest birds singing (meters).")]
        [SerializeField] private float birdsMaxAltitude = 215f;

        [Header("Volume Balances")]
        [Range(0f, 1f)] [SerializeField] private float maxWindVolume = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float maxBirdsVolume = 0.40f;
        [Range(0f, 1f)] [SerializeField] private float maxRiverVolume = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float maxShoulderCrunchVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float edgeWarningVolume = 0.70f;

        // Audio Sources
        private AudioSource _windSource;
        private AudioSource _birdsSource;
        private AudioSource _riverSource;
        private AudioSource _shoulderSource;
        private AudioSource _edgeWarningSource;

        private HimalayanWeatherPreset _currentWeather = HimalayanWeatherPreset.Day;
        private float _edgeBeepTimer;
        private Transform _trackingTarget;

        private void Awake()
        {
            InitializeAudioSources();
        }

        private void Start()
        {
            FindReferences();
        }

        public void BindCar(CarController newCar)
        {
            car = newCar;
            surfaceDetector = car != null ? car.GetComponent<SurfaceDetector>() : null;
            _trackingTarget = car != null ? car.transform : null;
        }

        public void OnWeatherChanged(HimalayanWeatherPreset preset)
        {
            _currentWeather = preset;
        }

        private void InitializeAudioSources()
        {
            _windSource = CreateChildAudioSource("Ambience_Wind", windLoopClip, true, 0f);
            _birdsSource = CreateChildAudioSource("Ambience_Birds", birdsLoopClip, true, 0f);
            _riverSource = CreateChildAudioSource("Ambience_RiverRumble", riverRumbleClip, true, 0f);
            _shoulderSource = CreateChildAudioSource("Vehicle_ShoulderCrunch", shoulderCrunchClip, true, 0f);
            _edgeWarningSource = CreateChildAudioSource("Vehicle_EdgeWarningBeep", edgeWarningClip, false, edgeWarningVolume);

            if (_windSource != null && windLoopClip != null) _windSource.Play();
            if (_birdsSource != null && birdsLoopClip != null) _birdsSource.Play();
            if (_riverSource != null && riverRumbleClip != null) _riverSource.Play();
            if (_shoulderSource != null && shoulderCrunchClip != null) _shoulderSource.Play();
        }

        private AudioSource CreateChildAudioSource(string childName, AudioClip clip, bool loop, float initialVolume)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D ambient balance for crisp driver immersion
            src.volume = initialVolume;
            return src;
        }

        private void FindReferences()
        {
            if (car == null) car = FindAnyObjectByType<CarController>();
            if (surfaceDetector == null && car != null) surfaceDetector = car.GetComponent<SurfaceDetector>();
            if (surfaceDetector == null) surfaceDetector = FindAnyObjectByType<SurfaceDetector>();

            _trackingTarget = car != null ? car.transform : (Camera.main != null ? Camera.main.transform : null);
        }

        private void Update()
        {
            if (_trackingTarget == null)
            {
                FindReferences();
                if (_trackingTarget == null) return;
            }

            float currentY = _trackingTarget.position.y;

            UpdateWindAmbience(currentY);
            UpdateBirdsAmbience(currentY);
            UpdateRiverAmbience(currentY);
            UpdateShoulderCrunch();
            UpdateEdgeWarning();
        }

        private void UpdateWindAmbience(float currentY)
        {
            if (_windSource == null) return;

            // Higher elevation on ridges = howling wind gusts
            float altFactor = Mathf.InverseLerp(windMinAltitude, windMaxAltitude, currentY);
            float targetVol = Mathf.Lerp(0.12f, maxWindVolume, altFactor);

            // Storms/mist amplify wind
            if (_currentWeather == HimalayanWeatherPreset.MountainRain || _currentWeather == HimalayanWeatherPreset.AlpineSnow)
                targetVol *= 1.35f;
            else if (_currentWeather == HimalayanWeatherPreset.Mist)
                targetVol *= 1.15f;

            _windSource.volume = Mathf.Lerp(_windSource.volume, Mathf.Clamp01(targetVol), Time.deltaTime * 3f);
            _windSource.pitch = Mathf.Lerp(0.92f, 1.14f, altFactor);
        }

        private void UpdateBirdsAmbience(float currentY)
        {
            if (_birdsSource == null) return;

            // Birds sing in lower forested valleys, quiet on high freezing peaks
            float altFactor = 1f - Mathf.InverseLerp(riverMaxAltitude, birdsMaxAltitude, currentY);
            float targetVol = Mathf.Clamp01(altFactor) * maxBirdsVolume;

            // Birds silenced during heavy storms, mist, or low light
            if (_currentWeather == HimalayanWeatherPreset.MountainRain ||
                _currentWeather == HimalayanWeatherPreset.AlpineSnow ||
                _currentWeather == HimalayanWeatherPreset.Mist)
            {
                targetVol = 0f;
            }

            _birdsSource.volume = Mathf.Lerp(_birdsSource.volume, targetVol, Time.deltaTime * 2.5f);
        }

        private void UpdateRiverAmbience(float currentY)
        {
            if (_riverSource == null) return;

            // Deep rumble in low valleys, completely fades away high on mountain ridges
            float valleyFactor = 1f - Mathf.InverseLerp(riverMaxAltitude, riverCutoffAltitude, currentY);
            float targetVol = Mathf.Clamp01(valleyFactor) * maxRiverVolume;

            _riverSource.volume = Mathf.Lerp(_riverSource.volume, targetVol, Time.deltaTime * 3f);
        }

        private void UpdateShoulderCrunch()
        {
            if (_shoulderSource == null) return;

            bool onShoulder = false;
            float speedKmh = car != null ? car.SpeedKmh : 0f;

            if (surfaceDetector != null && surfaceDetector.Wheels != null)
            {
                foreach (var w in surfaceDetector.Wheels)
                {
                    if (w != null && w.surface == WheelSurfaceType.SoftShoulder && w.isGrounded)
                    {
                        onShoulder = true;
                        break;
                    }
                }
            }

            float speedNorm = Mathf.InverseLerp(3f, 45f, speedKmh);
            float targetVol = (onShoulder && speedKmh > 2.5f) ? (speedNorm * maxShoulderCrunchVolume) : 0f;

            _shoulderSource.volume = Mathf.Lerp(_shoulderSource.volume, targetVol, Time.deltaTime * 8f);
            _shoulderSource.pitch = Mathf.Lerp(0.85f, 1.15f, speedNorm);
        }

        private bool _wasEdgeWarningActive;

        private void UpdateEdgeWarning()
        {
            if (_edgeWarningSource == null || edgeWarningClip == null) return;

            bool warningActive = surfaceDetector != null && surfaceDetector.IsWarningActive;

            // Priority 0.4: Replaced rapid repetitive alarm beeping ("too too too")
            // with a single, subtle soft cue upon entering edge proximity
            if (warningActive && !_wasEdgeWarningActive)
            {
                _edgeWarningSource.PlayOneShot(edgeWarningClip, edgeWarningVolume * 0.30f);
            }

            _wasEdgeWarningActive = warningActive;
        }
    }
}
