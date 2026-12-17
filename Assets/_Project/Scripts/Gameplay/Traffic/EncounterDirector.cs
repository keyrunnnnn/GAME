using System.Collections.Generic;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Gameplay.Traffic
{
    /// <summary>
    /// Phase R5: Kinematic Traffic Encounter Director.
    /// Replaces legacy SingleLaneTrafficManager on UttarakhandRoute.
    /// Computes player spline (s, lateralOffset) once per FixedUpdate, pools/streams 7-9
    /// KinematicTrafficAgent vehicles (converting legacy Traffic_* prefabs cleanly at spawn),
    /// and guarantees clean oncoming/passing encounters without deadlocks.
    /// </summary>
    public class EncounterDirector : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private RoadData roadData;
        [SerializeField] private CarController playerCar;
        [SerializeField] private AudioClip hornAudioClip;
        [SerializeField] private GameObject[] trafficPrefabs;
        [SerializeField] private MapTrafficConfigSO mapTrafficConfig;

        [Header("Streaming & Pool Bounds")]
        [SerializeField] private int maxActiveVehicles = 8;
        [SerializeField] private float minSpawnAhead = 65f;
        [SerializeField] private float maxSpawnAhead = 155f;
        [SerializeField] private float minSpawnBehind = 75f;
        [SerializeField] private float maxSpawnBehind = 165f;
        [SerializeField] private float despawnDistance = 260f;
        [SerializeField] private float spawnCheckInterval = 2.5f;

        [Header("Traffic Mix")]
        [SerializeField, Range(0f, 1f)] private float oncomingProbability = 0.75f;

        public const string OncomingTrafficPrefKey = "HillDrive_OncomingTraffic";
        public static event System.Action<bool> OnOncomingTrafficToggled;
        public static bool IsOncomingTrafficEnabled
        {
            get => PlayerPrefs.GetInt(OncomingTrafficPrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(OncomingTrafficPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
                OnOncomingTrafficToggled?.Invoke(value);
            }
        }
        [SerializeField] private float defaultCruiseSpeedMs = 7.5f; // ~27 km/h

        private readonly List<KinematicTrafficAgent> _activeAgents = new List<KinematicTrafficAgent>(12);
        private readonly Queue<KinematicTrafficAgent> _pool = new Queue<KinematicTrafficAgent>(12);
        private Transform _poolRoot;
        private float _nextSpawnCheckTime;
        private bool _initialEncounterStaged;

        private float _playerS;
        private float _playerLat;

        public IReadOnlyList<KinematicTrafficAgent> ActiveAgents => _activeAgents;

        private void Awake()
        {
            ApplyTrafficConfig();
            RetireLegacyTrafficManager();
            EnsureDependencies();
        }

        private void OnEnable()
        {
            OnOncomingTrafficToggled += HandleOncomingToggled;
        }

        private void OnDisable()
        {
            OnOncomingTrafficToggled -= HandleOncomingToggled;
        }

        private void HandleOncomingToggled(bool enabled)
        {
            if (!enabled) DespawnAllOncomingAgents();
        }

        public void DespawnAllOncomingAgents()
        {
            for (int i = _activeAgents.Count - 1; i >= 0; i--)
            {
                var agent = _activeAgents[i];
                if (agent == null)
                {
                    _activeAgents.RemoveAt(i);
                    continue;
                }
                if (agent.TravelDirection < 0)
                {
                    agent.gameObject.SetActive(false);
                    _activeAgents.RemoveAt(i);
                    _pool.Enqueue(agent);
                }
            }
        }

        public void ApplyTrafficConfig()
        {
            if (mapTrafficConfig == null)
            {
                string sName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                string shortName = sName.Replace("Route", "");
                mapTrafficConfig = Resources.Load<MapTrafficConfigSO>($"TrafficConfigs/TrafficConfig_{shortName}")
                                ?? Resources.Load<MapTrafficConfigSO>($"TrafficConfigs/TrafficConfig_{sName}");
            }
            if (mapTrafficConfig == null) return;
            maxActiveVehicles = Mathf.Max(1, Mathf.RoundToInt(mapTrafficConfig.maxActiveTraffic * mapTrafficConfig.trafficDensity));
            oncomingProbability = Mathf.Clamp01(mapTrafficConfig.oncomingPercentage);
            defaultCruiseSpeedMs = ((mapTrafficConfig.minSpeedKmh + mapTrafficConfig.maxSpeedKmh) * 0.5f) / 3.6f;
            maxSpawnAhead = Mathf.Max(minSpawnAhead + 20f, mapTrafficConfig.spawnDistanceMeters);
            despawnDistance = Mathf.Max(maxSpawnAhead + 30f, mapTrafficConfig.despawnDistanceMeters);
        }

        private void Start()
        {
            EnsureDependencies();
            BuildPool();
            StageInitialEncounter();
        }

        public void Initialize(RoadData road, CarController player, GameObject[] prefabs, AudioClip hornClip)
        {
            roadData = road;
            playerCar = player;
            trafficPrefabs = prefabs;
            hornAudioClip = hornClip;

            RetireLegacyTrafficManager();
            EnsureDependencies();
            BuildPool();
            StageInitialEncounter();
        }

        private void RetireLegacyTrafficManager()
        {
            var legacyMgr = FindAnyObjectByType<SingleLaneTrafficManager>();
            if (legacyMgr != null && legacyMgr.gameObject != gameObject)
            {
                legacyMgr.enabled = false;
                legacyMgr.gameObject.SetActive(false);
            }
            else if (legacyMgr != null && legacyMgr.gameObject == gameObject)
            {
                legacyMgr.enabled = false;
            }
        }

        private CarController FindPlayerCar()
        {
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null)
            {
                var taggedCar = playerGo.GetComponent<CarController>();
                if (taggedCar != null) return taggedCar;
            }
            foreach (var c in FindObjectsByType<CarController>(FindObjectsSortMode.None))
            {
                if (!c.name.StartsWith("Traffic_") && !c.name.StartsWith("AI_"))
                    return c;
            }
            return FindAnyObjectByType<CarController>();
        }

        private void EnsureDependencies()
        {
            if (roadData == null) roadData = FindAnyObjectByType<RoadData>();
            if (playerCar == null) playerCar = FindPlayerCar();

            if (_poolRoot == null)
            {
                var go = new GameObject("KinematicTrafficPool");
                go.transform.SetParent(transform, false);
                _poolRoot = go.transform;
            }
        }

        private void BuildPool()
        {
            if (trafficPrefabs == null || trafficPrefabs.Length == 0 || _pool.Count + _activeAgents.Count >= maxActiveVehicles)
                return;

            for (int i = 0; i < maxActiveVehicles; i++)
            {
                var prefab = trafficPrefabs[i % trafficPrefabs.Length];
                if (prefab == null) continue;

                var instance = Instantiate(prefab, _poolRoot);
                instance.name = $"{prefab.name}_Kin_{i}";
                instance.SetActive(false);

                var agent = ConvertToKinematicAgent(instance, prefab.name);
                _pool.Enqueue(agent);
            }
        }

        private KinematicTrafficAgent ConvertToKinematicAgent(GameObject instance, string prefabName)
        {
            Transform[] wheels = null;
            Renderer[] dippers = null;
            AudioSource horn = instance.GetComponent<AudioSource>();

            var legacy = instance.GetComponent<SingleLaneTrafficCar>();
            if (legacy != null)
            {
                // Extract serialized references before removing legacy component
                var legacyRends = instance.GetComponentsInChildren<Renderer>(true);
                var dipperList = new List<Renderer>(2);
                for (int i = 0; i < legacyRends.Length; i++)
                {
                    if (legacyRends[i].name.StartsWith("Dipper_"))
                        dipperList.Add(legacyRends[i]);
                }
                if (dipperList.Count > 0) dippers = dipperList.ToArray();
                Destroy(legacy);
            }

            // Strip any accidental player-only physics/audio/controller components (dependents before CarController)
            foreach (var wc in instance.GetComponentsInChildren<WheelCollider>(true)) DestroyImmediate(wc);
            var straySurf = instance.GetComponent<SurfaceDetector>(); if (straySurf != null) DestroyImmediate(straySurf);
            var strayTherm = instance.GetComponent<VehicleThermalSystem>(); if (strayTherm != null) DestroyImmediate(strayTherm);
            var strayChock = instance.GetComponent<HillStartAndChockSystem>(); if (strayChock != null) DestroyImmediate(strayChock);
            var strayTyre = instance.GetComponent<TyreAndSurfaceSystem>(); if (strayTyre != null) DestroyImmediate(strayTyre);
            var strayWad = instance.GetComponent<WaterWadingHandler>(); if (strayWad != null) DestroyImmediate(strayWad);
            var strayWvb = instance.GetComponent<WheelVisualBinder>(); if (strayWvb != null) DestroyImmediate(strayWvb);
            var strayFx = instance.GetComponent<CarEffectsController>(); if (strayFx != null) DestroyImmediate(strayFx);
            var strayVac = instance.GetComponent<HillDrive.Audio.VehicleAudioController>(); if (strayVac != null) DestroyImmediate(strayVac);
            var strayFuel = instance.GetComponent<FuelSystem>(); if (strayFuel != null) DestroyImmediate(strayFuel);
            var strayCust = instance.GetComponent<CarCustomizationApplier>(); if (strayCust != null) DestroyImmediate(strayCust);
            var strayLights = instance.GetComponent<CarLightsController>(); if (strayLights != null) DestroyImmediate(strayLights);
            var strayCar = instance.GetComponent<CarController>(); if (strayCar != null) DestroyImmediate(strayCar);

            // Guarantee no traffic AudioSource ever blasts PlayOnAwake when enabled from pool
            foreach (var src in instance.GetComponentsInChildren<AudioSource>(true))
            {
                src.playOnAwake = false;
                if (src.isPlaying) src.Stop();
            }

            if (horn == null)
            {
                horn = instance.AddComponent<AudioSource>();
                horn.spatialBlend = 1.0f;
                horn.minDistance = 4f;
                horn.maxDistance = 55f;
                horn.playOnAwake = false;
            }
            else
            {
                horn.playOnAwake = false;
            }
            if (horn.clip == null && hornAudioClip != null)
            {
                horn.clip = hornAudioClip;
            }

            var agent = instance.GetComponent<KinematicTrafficAgent>();
            if (agent == null) agent = instance.AddComponent<KinematicTrafficAgent>();
            agent.ConfigureVisualsAndAudio(wheels, dippers, horn);

            return agent;
        }

        private void StageInitialEncounter()
        {
            if (_initialEncounterStaged || roadData == null || roadData.TotalLength <= 50f) return;
            if (_pool.Count == 0) return;

            UpdatePlayerSplineCoords();
            int dir = IsOncomingTrafficEnabled ? -1 : 1;
            float spawnS = Mathf.Clamp(_playerS + 95f, 40f, roadData.TotalLength - 30f);
            SpawnAgentAtS(spawnS, dir);
            _initialEncounterStaged = true;
        }

        private void FixedUpdate()
        {
            if (roadData == null || roadData.TotalLength <= 1f) return;
            if (playerCar == null)
            {
                playerCar = FindPlayerCar();
                if (playerCar == null) return;
            }

            UpdatePlayerSplineCoords();

            float playerSpeedMs = playerCar.SpeedKmh / 3.6f;
            for (int i = 0; i < _activeAgents.Count; i++)
            {
                if (_activeAgents[i] != null)
                    _activeAgents[i].SetPlayerState(playerCar.transform, _playerS, _playerLat, playerSpeedMs);
            }

            if (Time.fixedTime >= _nextSpawnCheckTime)
            {
                _nextSpawnCheckTime = Time.fixedTime + spawnCheckInterval;
                RecycleFarAgents();
                FillActiveTraffic();
            }
        }

        private void UpdatePlayerSplineCoords()
        {
            if (playerCar == null || roadData == null) return;
            Vector3 pPos = playerCar.transform.position;
            _playerS = roadData.ProjectToSplineS(pPos);
            roadData.EvaluateAtS(_playerS, out Vector3 splinePos, out Vector3 tan, out _, out _);

            Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
            if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;
            _playerLat = Vector3.Dot(pPos - splinePos, right);
        }

        private void RecycleFarAgents()
        {
            for (int i = _activeAgents.Count - 1; i >= 0; i--)
            {
                var agent = _activeAgents[i];
                if (agent == null)
                {
                    _activeAgents.RemoveAt(i);
                    continue;
                }

                if (Mathf.Abs(agent.S - _playerS) > despawnDistance)
                {
                    agent.gameObject.SetActive(false);
                    _activeAgents.RemoveAt(i);
                    _pool.Enqueue(agent);
                }
            }
        }

        private void FillActiveTraffic()
        {
            int attempts = 0;
            while (_activeAgents.Count < maxActiveVehicles && _pool.Count > 0 && attempts < 24) // Fix7
            {
                attempts++;
                bool oncoming = IsOncomingTrafficEnabled && (Random.value <= oncomingProbability);
                int dir = oncoming ? -1 : 1;
                float spawnS;
                if (oncoming)
                {
                    spawnS = _playerS + Random.Range(minSpawnAhead, maxSpawnAhead);
                }
                else
                {
                    // Fix7: same-direction traffic hamesha aage spawn karo (overtake encounter);
                    // peeche spawn wala cruise speed par player ko kabhi catch nahi karta tha,
                    // isliye pehle 15% ke baad poora route khaali milta tha.
                    spawnS = _playerS + Random.Range(minSpawnAhead + 25f, maxSpawnAhead + 45f);
                }

                spawnS = Mathf.Clamp(spawnS, 30f, roadData.TotalLength - 30f);
                if (IsSpaceFree(spawnS, 22f)) // Fix7
                {
                    SpawnAgentAtS(spawnS, dir);
                }
            }
        }

        private bool IsSpaceFree(float candidateS, float minSpacing)
        {
            if (Mathf.Abs(candidateS - _playerS) < 42f) return false;
            for (int i = 0; i < _activeAgents.Count; i++)
            {
                if (_activeAgents[i] != null && Mathf.Abs(_activeAgents[i].S - candidateS) < minSpacing)
                    return false;
            }
            return true;
        }

        private void SpawnAgentAtS(float s, int dir)
        {
            if (_pool.Count == 0) return;
            var agent = _pool.Dequeue();
            TrafficVehicleClass vClass = InferVehicleClass(agent.name);
            float speed = defaultCruiseSpeedMs + Random.Range(-0.8f, 0.8f);
            if (vClass == TrafficVehicleClass.Truck || vClass == TrafficVehicleClass.Bus)
                speed *= 0.82f;

            agent.gameObject.SetActive(true);
            agent.ConfigureForRoute(roadData, s, dir, speed, vClass);
            if (playerCar != null)
                agent.SetPlayerState(playerCar.transform, _playerS, _playerLat, playerCar.SpeedKmh / 3.6f);

            _activeAgents.Add(agent);
        }

        private static TrafficVehicleClass InferVehicleClass(string objName)
        {
            if (string.IsNullOrEmpty(objName)) return TrafficVehicleClass.Jeep;
            if (objName.Contains("Truck")) return TrafficVehicleClass.Truck;
            if (objName.Contains("Bus")) return TrafficVehicleClass.Bus;
            if (objName.Contains("Alto") || objName.Contains("WagonR") || objName.Contains("Ambassador") || objName.Contains("AutoRickshaw"))
                return TrafficVehicleClass.Car;
            return TrafficVehicleClass.Jeep;
        }
    }
}
