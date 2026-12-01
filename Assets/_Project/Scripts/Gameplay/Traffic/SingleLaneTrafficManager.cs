using System;
using System.Collections.Generic;
using HillDrive.Vehicle;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Gameplay.Traffic
{
    /// <summary>
    /// Manages single-lane traffic pooling, dynamic streaming, and oncoming spawns.
    /// Spawns mixed AI vehicles (jeeps, taxis, trucks, buses) driving in both directions
    /// on the single-lane Himalayan mountain route, and recycles them via object pooling.
    /// </summary>
    public class SingleLaneTrafficManager : MonoBehaviour
    {
        [Header("Spline & Scene Systems")]
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private PassingBayRegistry bayRegistry;
        [SerializeField] private CarController playerCar;
        [SerializeField] private AudioClip hornAudioClip;

        [Header("Traffic Prefabs (Jeeps, Taxis, Trucks, Buses)")]
        [SerializeField] private GameObject[] trafficPrefabs;

        [Header("Pooling & Streaming Bounds")]
        [SerializeField] private int maxActiveVehicles = 8; // 7 to 9 oncoming cars across route
        [SerializeField] private float minSpawnDistanceAhead = 65f;
        [SerializeField] private float maxSpawnDistanceAhead = 150f;
        [SerializeField] private float minSpawnDistanceBehind = 75f;
        [SerializeField] private float maxSpawnDistanceBehind = 160f;
        [SerializeField] private float despawnDistance = 270f;
        [SerializeField] private float spawnCheckInterval = 3.0f;

        [Header("Yield Decision Rule (Pluggable)")]
        [SerializeField] private YieldRuleType globalYieldRule = YieldRuleType.AiAlwaysYields;

        [Header("Speed & Distribution")]
        [SerializeField] private float defaultCruiseSpeedMs = 7.5f; // ~27 km/h
        [SerializeField, Range(0f, 1f)] private float oncomingProbability = 0.70f; // 70% oncoming, 30% same direction

        private readonly List<SingleLaneTrafficCar> _activeVehicles = new List<SingleLaneTrafficCar>();
        private readonly Queue<SingleLaneTrafficCar> _poolQueue = new Queue<SingleLaneTrafficCar>();
        private Transform _poolRoot;
        private float _splineTotalLength;
        private float _nextSpawnCheckTime;
        private bool _initialEncounterStaged;

        public IReadOnlyList<SingleLaneTrafficCar> ActiveVehicles => _activeVehicles;

        private void Awake()
        {
            EnsureDependencies();
        }

        private void Start()
        {
            EnsureDependencies();
            InitializeObjectPool();
            StageGuaranteedInitialEncounter();
        }

        public void Initialize(
            SplineContainer spline,
            PassingBayRegistry registry,
            CarController player,
            GameObject[] prefabs,
            AudioClip hornClip)
        {
            roadSpline = spline;
            bayRegistry = registry;
            playerCar = player;
            trafficPrefabs = prefabs;
            hornAudioClip = hornClip;

            EnsureDependencies();
            InitializeObjectPool();
            StageGuaranteedInitialEncounter();
        }

        private void EnsureDependencies()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (bayRegistry == null) bayRegistry = FindAnyObjectByType<PassingBayRegistry>();
            if (playerCar == null) playerCar = FindAnyObjectByType<CarController>();

            if (roadSpline != null && roadSpline.Spline != null)
            {
                _splineTotalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());
            }

            if (_poolRoot == null)
            {
                var poolGo = new GameObject("TrafficPool_Root");
                poolGo.transform.SetParent(transform, false);
                _poolRoot = poolGo.transform;
            }
        }

        private void InitializeObjectPool()
        {
            if (trafficPrefabs == null || trafficPrefabs.Length == 0) return;

            // Mobile-safe pool: pre-warm only up to maxActiveVehicles (7-8) so we never spike RAM with 30+ high-poly cars
            int poolSize = Mathf.Clamp(maxActiveVehicles + 2, 6, 10);
            int startOffset = UnityEngine.Random.Range(0, trafficPrefabs.Length);
            for (int i = 0; i < poolSize; i++)
            {
                GameObject prefab = trafficPrefabs[(startOffset + i * 2) % trafficPrefabs.Length];
                if (prefab == null) continue;

                SingleLaneTrafficCar car = CreatePooledVehicle(prefab);
                if (car != null)
                {
                    car.gameObject.SetActive(false);
                    _poolQueue.Enqueue(car);
                }
            }
        }

        private SingleLaneTrafficCar CreatePooledVehicle(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab, _poolRoot);
            instance.name = $"AI_Traffic_{prefab.name}_{_poolQueue.Count + _activeVehicles.Count + 1}";

            // Ensure SingleLaneTrafficCar component
            var car = instance.GetComponent<SingleLaneTrafficCar>();
            if (car == null) car = instance.AddComponent<SingleLaneTrafficCar>();

            // Clean up legacy OncomingTrafficCar if present
            var legacy = instance.GetComponent<OncomingTrafficCar>();
            if (legacy != null)
            {
                if (Application.isPlaying) Destroy(legacy);
                else DestroyImmediate(legacy);
            }

            // AudioSource for Horn
            var audioSrc = instance.GetComponent<AudioSource>();
            if (audioSrc == null) audioSrc = instance.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 1.0f;
            audioSrc.minDistance = 6.0f;
            audioSrc.maxDistance = 65.0f;
            audioSrc.playOnAwake = false;
            if (hornAudioClip != null) audioSrc.clip = hornAudioClip;

            return car;
        }

        private void StageGuaranteedInitialEncounter()
        {
            if (_initialEncounterStaged || roadSpline == null || playerCar == null) return;

            // Spawn an oncoming Jeep / Car ~85m ahead of player heading downhill towards player
            float playerDist = EstimateDistanceAlongSpline(playerCar.transform.position);
            float spawnDist = Mathf.Clamp(playerDist + 85f, 50f, _splineTotalLength - 50f);

            SingleLaneTrafficCar car = GetFromPool();
            if (car != null)
            {
                // Direction -1 (oncoming downhill)
                car.Configure(roadSpline, bayRegistry, playerCar.transform, spawnDist / _splineTotalLength, -1, defaultCruiseSpeedMs, car.GetComponent<AudioSource>());
                car.SetYieldPolicy(YieldPolicyFactory.CreatePolicy(globalYieldRule));
                car.gameObject.SetActive(true);
                _activeVehicles.Add(car);
                _initialEncounterStaged = true;

                Debug.Log($"[SingleLaneTrafficManager] Staged guaranteed initial encounter at {spawnDist:F0}m (oncoming toward player).");
            }
        }

        private void Update()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<CarController>();
                if (playerCar != null && !_initialEncounterStaged)
                {
                    StageGuaranteedInitialEncounter();
                }
            }

            if (playerCar == null || roadSpline == null) return;

            // Despawn vehicles that are too far
            Vector3 playerPos = playerCar.transform.position;
            for (int i = _activeVehicles.Count - 1; i >= 0; i--)
            {
                SingleLaneTrafficCar car = _activeVehicles[i];
                if (car == null)
                {
                    _activeVehicles.RemoveAt(i);
                    continue;
                }

                float dist = Vector3.Distance(playerPos, car.transform.position);
                if (dist > despawnDistance && (car.CurrentState == TrafficState.Driving || dist > 350f))
                {
                    RecycleVehicle(car, i);
                }
            }

            // Periodic spawn check
            if (Time.time >= _nextSpawnCheckTime && _activeVehicles.Count < maxActiveVehicles)
            {
                _nextSpawnCheckTime = Time.time + spawnCheckInterval;
                TrySpawnTrafficVehicle();
            }
        }

        private void TrySpawnTrafficVehicle()
        {
            if (_activeVehicles.Count >= maxActiveVehicles) return;

            float playerDist = EstimateDistanceAlongSpline(playerCar.transform.position);

            // Decide whether to spawn ahead or behind
            bool spawnAhead = (UnityEngine.Random.value <= 0.65f);
            float targetDist;
            int direction;

            if (spawnAhead)
            {
                targetDist = playerDist + UnityEngine.Random.Range(minSpawnDistanceAhead, maxSpawnDistanceAhead);
                // Oncoming traffic travels towards player (-1 relative to player forward)
                direction = (UnityEngine.Random.value <= oncomingProbability) ? -1 : 1;
            }
            else
            {
                targetDist = playerDist - UnityEngine.Random.Range(minSpawnDistanceBehind, maxSpawnDistanceBehind);
                direction = (UnityEngine.Random.value <= oncomingProbability) ? 1 : -1;
            }

            if (targetDist < 40f || targetDist > _splineTotalLength - 40f) return;

            // Ensure not too close to any existing active vehicle
            foreach (var active in _activeVehicles)
            {
                if (active != null && Mathf.Abs(active.DistanceAlongSpline - targetDist) < 38f)
                    return;
            }

            SingleLaneTrafficCar car = GetFromPool();
            if (car != null)
            {
                float speed = defaultCruiseSpeedMs * UnityEngine.Random.Range(0.85f, 1.25f);
                car.Configure(roadSpline, bayRegistry, playerCar.transform, targetDist / _splineTotalLength, direction, speed, car.GetComponent<AudioSource>());
                car.SetYieldPolicy(YieldPolicyFactory.CreatePolicy(globalYieldRule));
                car.gameObject.SetActive(true);
                _activeVehicles.Add(car);
            }
        }

        private SingleLaneTrafficCar GetFromPool()
        {
            while (_poolQueue.Count > 0)
            {
                SingleLaneTrafficCar car = _poolQueue.Dequeue();
                if (car != null) return car;
            }

            // Create new if pool exhausted
            if (trafficPrefabs != null && trafficPrefabs.Length > 0)
            {
                int idx = UnityEngine.Random.Range(0, trafficPrefabs.Length);
                return CreatePooledVehicle(trafficPrefabs[idx]);
            }

            return null;
        }

        private void RecycleVehicle(SingleLaneTrafficCar car, int activeIndex)
        {
            _activeVehicles.RemoveAt(activeIndex);
            if (car != null)
            {
                car.gameObject.SetActive(false);
                _poolQueue.Enqueue(car);
            }
        }

        private float EstimateDistanceAlongSpline(Vector3 worldPos)
        {
            if (roadSpline == null || roadSpline.Spline == null) return 0f;
            SplineUtility.GetNearestPoint(roadSpline.Spline, roadSpline.transform.InverseTransformPoint(worldPos), out _, out float t);
            return t * _splineTotalLength;
        }
    }
}
