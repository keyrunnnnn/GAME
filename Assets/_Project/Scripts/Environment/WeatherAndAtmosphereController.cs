using System;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Environment
{
    public enum HimalayanWeatherPreset
    {
        Dawn,
        Day,
        Mist,
        Sunset,
        MountainRain,
        AlpineSnow
    }

    /// <summary>
    /// Phase 7: Atmosphere and Weather Presets for Uttarakhand mountain route.
    /// Cycles Dawn, Day, Mist, Sunset, Rain, and Snow presets with soft lighting,
    /// natural Himalayan fog colors, low-light automatic headlights, wet/snow road grip,
    /// and mobile-optimized camera-anchored rain/snow particle emitters (< 100 particles).
    /// </summary>
    public class WeatherAndAtmosphereController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material daySkybox;
        [SerializeField] private Material sunsetSkybox;
        [SerializeField] private Material dawnSkybox;
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private ParticleSystem snowParticles;
        [SerializeField] private CarController car;
        [SerializeField] private CarLightsController carLights;

        [Header("Initial Preset")]
        [SerializeField] private HimalayanWeatherPreset currentWeather = HimalayanWeatherPreset.Day;

        [Header("Ambient Sound Reference")]
        [SerializeField] private HimalayanAmbienceController ambienceController;

        public HimalayanWeatherPreset CurrentWeather => currentWeather;

        public string CurrentWeatherDisplay => currentWeather switch
        {
            HimalayanWeatherPreset.Dawn => "DAWN",
            HimalayanWeatherPreset.Day => "DAY",
            HimalayanWeatherPreset.Mist => "MIST",
            HimalayanWeatherPreset.Sunset => "SUNSET",
            HimalayanWeatherPreset.MountainRain => "RAIN",
            HimalayanWeatherPreset.AlpineSnow => "SNOW",
            _ => "DAY"
        };

        public bool IsLowLight => currentWeather != HimalayanWeatherPreset.Day;

        private void Awake()
        {
            if (directionalLight == null)
            {
                var lights = FindObjectsByType<Light>();
                foreach (var l in lights)
                {
                    if (l.type == LightType.Directional)
                    {
                        directionalLight = l;
                        break;
                    }
                }
            }

            if (ambienceController == null)
                ambienceController = FindAnyObjectByType<HimalayanAmbienceController>();

            EnsureParticleSystems();
        }

        private void Start()
        {
            if (car == null) car = FindAnyObjectByType<CarController>();
            if (carLights == null) carLights = FindAnyObjectByType<CarLightsController>();
            ApplyWeather(currentWeather);
        }

        public void BindCar(CarController newCar, CarLightsController newLights)
        {
            car = newCar;
            carLights = newLights;
            ApplyWeather(currentWeather);
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 followPos = cam.transform.position + cam.transform.forward * 12f + Vector3.up * 7f;
            if (rainParticles != null && rainParticles.gameObject.activeSelf)
                rainParticles.transform.position = followPos;
            if (snowParticles != null && snowParticles.gameObject.activeSelf)
                snowParticles.transform.position = followPos;
        }

        public void CycleWeather()
        {
            int count = Enum.GetValues(typeof(HimalayanWeatherPreset)).Length;
            int next = ((int)currentWeather + 1) % count;
            ApplyWeather((HimalayanWeatherPreset)next);
        }

        public void ApplyWeather(HimalayanWeatherPreset preset)
        {
            currentWeather = preset;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

            bool enableRain = false;
            bool enableSnow = false;
            bool autoLights = false;
            float gripMult = 1f;

            switch (preset)
            {
                case HimalayanWeatherPreset.Dawn:
                    // Golden Himalayan sunrise with cool indigo valley shadows
                    if (dawnSkybox != null) RenderSettings.skybox = dawnSkybox;
                    else if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.76f, 0.72f, 0.80f);
                    RenderSettings.fogDensity = 0.0012f;
                    SetTrilight(new Color(0.46f, 0.54f, 0.74f), new Color(0.64f, 0.56f, 0.54f), new Color(0.20f, 0.19f, 0.22f));
                    SetLight(new Vector3(16f, 112f, 0f), new Color(1.0f, 0.80f, 0.62f), 1.25f);
                    autoLights = true;
                    gripMult = 0.96f;
                    break;

                case HimalayanWeatherPreset.Day:
                    // Crisp angled Himalayan morning sunlight illuminating gorge, road & cliffs
                    if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.94f);
                    RenderSettings.fogDensity = 0.00055f;
                    SetTrilight(new Color(0.72f, 0.86f, 1.0f), new Color(0.84f, 0.87f, 0.90f), new Color(0.46f, 0.43f, 0.38f));
                    SetLight(new Vector3(50f, -52f, 0f), new Color(1.0f, 0.97f, 0.90f), 1.85f);
                    autoLights = false;
                    gripMult = 1.0f;
                    break;

                case HimalayanWeatherPreset.Mist:
                    // Atmospheric Himalayan cloud-deck mist, soft blue-white depth
                    if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.86f);
                    RenderSettings.fogDensity = 0.0028f;
                    SetTrilight(new Color(0.56f, 0.62f, 0.70f), new Color(0.64f, 0.68f, 0.72f), new Color(0.26f, 0.27f, 0.28f));
                    SetLight(new Vector3(30f, 135f, 0f), new Color(0.90f, 0.93f, 0.96f), 0.95f);
                    autoLights = true;
                    gripMult = 0.90f;
                    break;

                case HimalayanWeatherPreset.Sunset:
                    // Dramatic alpenglow golden hour on peaks + deep teal-violet shadows
                    if (sunsetSkybox != null) RenderSettings.skybox = sunsetSkybox;
                    else if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.84f, 0.56f, 0.40f);
                    RenderSettings.fogDensity = 0.00145f;
                    SetTrilight(new Color(0.50f, 0.44f, 0.62f), new Color(0.78f, 0.52f, 0.40f), new Color(0.22f, 0.16f, 0.16f));
                    SetLight(new Vector3(13f, 238f, 0f), new Color(1.0f, 0.64f, 0.34f), 1.42f);
                    autoLights = true;
                    gripMult = 0.98f;
                    break;

                case HimalayanWeatherPreset.MountainRain:
                    // Monsoon mountain rain, moody slate sky, headlights cutting mist
                    if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.45f, 0.52f, 0.59f);
                    RenderSettings.fogDensity = 0.0027f;
                    SetTrilight(new Color(0.36f, 0.43f, 0.52f), new Color(0.44f, 0.48f, 0.52f), new Color(0.18f, 0.20f, 0.22f));
                    SetLight(new Vector3(38f, 120f, 0f), new Color(0.74f, 0.80f, 0.88f), 0.82f);
                    enableRain = true;
                    autoLights = true;
                    gripMult = 0.76f;
                    break;

                case HimalayanWeatherPreset.AlpineSnow:
                    // High-altitude crisp winter snowfall, luminous cool blue shadows
                    if (daySkybox != null) RenderSettings.skybox = daySkybox;
                    RenderSettings.fogColor = new Color(0.79f, 0.85f, 0.93f);
                    RenderSettings.fogDensity = 0.0029f;
                    SetTrilight(new Color(0.60f, 0.70f, 0.85f), new Color(0.70f, 0.75f, 0.82f), new Color(0.34f, 0.38f, 0.44f));
                    SetLight(new Vector3(34f, 140f, 0f), new Color(0.92f, 0.95f, 1.0f), 1.08f);
                    enableSnow = true;
                    autoLights = true;
                    gripMult = 0.65f;
                    break;
            }

            SetParticleActive(rainParticles, enableRain);
            SetParticleActive(snowParticles, enableSnow);

            if (car != null) car.SetGripAllWheels(GripSource.Weather, gripMult);
            if (carLights != null) carLights.SetHeadlights(autoLights);

            if (ambienceController != null)
                ambienceController.OnWeatherChanged(preset);
        }

        private static void SetTrilight(Color sky, Color equator, Color ground)
        {
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
        }

        private void SetLight(Vector3 euler, Color col, float intensity)
        {
            if (directionalLight == null) return;
            directionalLight.transform.rotation = Quaternion.Euler(euler);
            directionalLight.color = col;
            directionalLight.intensity = intensity;
            directionalLight.shadows = LightShadows.Soft;
            directionalLight.shadowStrength = 0.56f;
            directionalLight.shadowBias = 0.04f;
            directionalLight.shadowNormalBias = 0.35f;
        }

        private static void SetParticleActive(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            ps.gameObject.SetActive(active);
            if (active && !ps.isPlaying) ps.Play();
            else if (!active && ps.isPlaying) ps.Stop();
        }

        private void EnsureParticleSystems()
        {
            // Ultra-lightweight mobile-optimized particle systems (< 90 particles each)
            if (rainParticles == null)
            {
                var rainObj = new GameObject("MobileRainParticles");
                rainObj.transform.SetParent(transform, false);
                rainParticles = rainObj.AddComponent<ParticleSystem>();

                var main = rainParticles.main;
                main.maxParticles = 90;
                main.startLifetime = 0.75f;
                main.startSpeed = 22f;
                main.startSize = 0.12f;
                main.startColor = new Color(0.85f, 0.92f, 1.0f, 0.45f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.playOnAwake = false;

                var emission = rainParticles.emission;
                emission.rateOverTime = 80;

                var shape = rainParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(22f, 1f, 22f);
                shape.rotation = new Vector3(90f, 0f, 0f);

                var ren = rainObj.GetComponent<ParticleSystemRenderer>();
                ren.renderMode = ParticleSystemRenderMode.Stretch;
                ren.velocityScale = 0.04f;
                ren.lengthScale = 1.4f;

                rainObj.SetActive(false);
            }

            if (snowParticles == null)
            {
                var snowObj = new GameObject("MobileSnowParticles");
                snowObj.transform.SetParent(transform, false);
                snowParticles = snowObj.AddComponent<ParticleSystem>();

                var main = snowParticles.main;
                main.maxParticles = 75;
                main.startLifetime = 3.2f;
                main.startSpeed = 3.2f;
                main.startSize = 0.22f;
                main.startColor = new Color(0.95f, 0.97f, 1.0f, 0.75f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.playOnAwake = false;

                var emission = snowParticles.emission;
                emission.rateOverTime = 22;

                var shape = snowParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(22f, 1f, 22f);
                shape.rotation = new Vector3(90f, 0f, 0f);

                snowObj.SetActive(false);
            }
        }
    }
}
