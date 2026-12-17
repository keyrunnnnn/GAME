using System;
using System.Collections.Generic;
using HillDrive.Vehicle;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;

namespace HillDrive.Gameplay
{
    /// <summary>
    /// Tracks hill-climb progress along the mountain spline, manages checkpoints, timer/best time,
    /// and automatically recovers the car to the last passed checkpoint if it drops off a cliff or flips.
    /// </summary>
    public class RouteProgressManager : MonoBehaviour
    {
        private const string BestTimePrefKey = "HillDrive_BestClimbSeconds";

        [Header("References")]
        [SerializeField] private CarController car;
        [SerializeField] private SplineContainer roadSpline;

        [Header("Checkpoints & Safety")]
        [SerializeField] private int checkpointCount = 10;
        [SerializeField] private float cliffDropThresholdMeters = 18f;
        [SerializeField] private float upsideDownTimeoutSeconds = 3.2f;
        [SerializeField] private float respawnHeightOffset = 0.85f;
        [SerializeField] private GameObject checkpointMarkerPrefab;

        public float Progress01 { get; private set; }
        public float TotalRouteMeters { get; private set; }
        public float DistanceCoveredMeters => Progress01 * TotalRouteMeters;
        public float ElapsedSeconds { get; private set; }
        public float BestTimeSeconds { get; private set; }
        public int CurrentCheckpointIndex { get; private set; }
        public int TotalCheckpoints => _checkpoints.Count;
        public bool SummitReached { get; private set; }
        public int RespawnCount { get; private set; }
        public int LastEarnedStars { get; private set; }
        public int BestStars { get; private set; }
        public float LastCheckpointDeltaSeconds { get; private set; } = float.NaN;

        public event Action<int, int> OnCheckpointReached;
        public event Action<float, bool> OnSummitCompleted;
        public event Action OnAutoRespawned;

        private struct SamplePoint
        {
            public Vector3 Position;
            public Vector3 Forward;
            public float NormalizedT;
        }

        private readonly List<SamplePoint> _samples = new List<SamplePoint>();
        private readonly List<SamplePoint> _checkpoints = new List<SamplePoint>();
        private readonly List<Renderer> _checkpointRenderers = new List<Renderer>();
        private int _nearestSampleIdx;
        private float _upsideDownTimer;
        private bool _timerStarted;
        private Vector3 _lastOdometerPos;
        private bool _hasOdometerPos;
        private float _pendingOdometerMeters;

        private string SceneBestTimeKey => $"{BestTimePrefKey}_{SceneManager.GetActiveScene().name}";

        private void Awake()
        {
            if (car == null) car = FindAnyObjectByType<CarController>();
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            BestTimeSeconds = PlayerPrefs.GetFloat(SceneBestTimeKey, 0f);
            BuildRouteLookup();
        }

        private void Update()
        {
            if (car == null || _samples.Count == 0) return;

            UpdateProgressAndCheckpoints();
            CheckCliffOrFlipRecovery(Time.deltaTime);
        }

        public void BindCar(CarController newCar)
        {
            car = newCar;
        }

        public void RespawnAtLastCheckpoint()
        {
            if (car == null) return;
            if (_checkpoints != null && _checkpoints.Count > 0)
            {
                SamplePoint cp = _checkpoints[Mathf.Clamp(CurrentCheckpointIndex, 0, _checkpoints.Count - 1)];
                Vector3 pos = cp.Position + Vector3.up * respawnHeightOffset;
                Quaternion rot = Quaternion.LookRotation(new Vector3(cp.Forward.x, 0f, cp.Forward.z).normalized, Vector3.up);
                car.ResetToPose(pos, rot);
            }
            else
            {
                car.ResetCar();
            }
            var fuel = car.GetComponent<FuelSystem>();
            if (fuel != null && fuel.Fuel01 <= 0.01f)
            {
                // Emergency limp reserve only when completely dry, with a 15s time penalty so falling/resetting is never a free refuel
                fuel.EnsureMinimumFuel(0.08f);
                ElapsedSeconds += 15f;
            }
            _upsideDownTimer = 0f;
            RespawnCount++;
            OnAutoRespawned?.Invoke();
        }

        private void BuildRouteLookup()
        {
            _samples.Clear();
            _checkpoints.Clear();
            if (roadSpline == null || roadSpline.Spline == null || roadSpline.Spline.Count < 2) return;

            Spline spline = roadSpline.Spline;
            TotalRouteMeters = spline.GetLength();
            int sampleCount = Mathf.Max(200, Mathf.CeilToInt(TotalRouteMeters / 8f));

            for (int i = 0; i <= sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                Vector3 pos = roadSpline.transform.TransformPoint((Vector3)spline.EvaluatePosition(t));
                Vector3 tan = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(t)).normalized;
                if (tan.sqrMagnitude < 0.001f) tan = Vector3.forward;

                _samples.Add(new SamplePoint
                {
                    Position = pos,
                    Forward = tan,
                    NormalizedT = t
                });
            }

            int cpCount = Mathf.Max(2, checkpointCount);
            var markersRoot = new GameObject("CheckpointMarkers").transform;
            markersRoot.SetParent(transform, false);

            for (int i = 0; i < cpCount; i++)
            {
                // Fix7: last checkpoint 98.5% par tha, finish se pehle trigger miss hota tha.
                float t = i == 0 ? Mathf.Min(0.01f, 18f / Mathf.Max(1f, TotalRouteMeters))
                        : (float)i / (cpCount - 1) * 0.97f;
                int idx = Mathf.Clamp(Mathf.RoundToInt(t * sampleCount), 0, _samples.Count - 1);
                _checkpoints.Add(_samples[idx]);

                if (i > 0 && checkpointMarkerPrefab != null)
                {
                    var cp = _samples[idx];
                    Quaternion rot = Quaternion.LookRotation(new Vector3(cp.Forward.x, 0f, cp.Forward.z).normalized, Vector3.up);
                    var marker = Instantiate(checkpointMarkerPrefab, cp.Position, rot, markersRoot);
                    marker.name = $"Checkpoint_{i}";
                    var mr = marker.GetComponentInChildren<Renderer>();
                    _checkpointRenderers.Add(mr);
                }
                else
                {
                    _checkpointRenderers.Add(null);
                }
            }
        }

        private void UpdateProgressAndCheckpoints()
        {
            Vector3 carPos = car.transform.position;

            // Search local window around nearest index first, then fallback to global if needed
            int bestIdx = _nearestSampleIdx;
            float bestDistSq = float.MaxValue;
            int minWindow = Mathf.Max(0, _nearestSampleIdx - 45);
            int maxWindow = Mathf.Min(_samples.Count - 1, _nearestSampleIdx + 45);

            for (int i = minWindow; i <= maxWindow; i++)
            {
                float d2 = (carPos - _samples[i].Position).sqrMagnitude;
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    bestIdx = i;
                }
            }

            if (bestDistSq > 45f * 45f)
            {
                for (int i = 0; i < _samples.Count; i++)
                {
                    float d2 = (carPos - _samples[i].Position).sqrMagnitude;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        bestIdx = i;
                    }
                }
            }

            _nearestSampleIdx = bestIdx;
            Progress01 = Mathf.Max(Progress01, _samples[bestIdx].NormalizedT);

            if (!_timerStarted && car.SpeedKmh > 3f)
            {
                _timerStarted = true;
            }
            if (_timerStarted && !SummitReached)
            {
                ElapsedSeconds += Time.deltaTime;
                if (!_hasOdometerPos)
                {
                    _lastOdometerPos = carPos;
                    _hasOdometerPos = true;
                }
                else
                {
                    float stepM = Vector3.Distance(carPos, _lastOdometerPos);
                    if (stepM > 0.25f && stepM < 50f)
                    {
                        _pendingOdometerMeters += stepM;
                        _lastOdometerPos = carPos;
                        if (_pendingOdometerMeters >= 100f)
                        {
                            float deltaKm = _pendingOdometerMeters / 1000f;
                            _pendingOdometerMeters = 0f;
                            HillDrive.Progression.PlayerProgressionManager.Instance?.AddDriveStats(deltaKm, 0f);
                            HillDrive.Progression.MissionManager.Instance?.RecordDistance(deltaKm);
                        }
                    }
                    else if (stepM >= 50f)
                    {
                        _lastOdometerPos = carPos; // Respawn teleport; do not count as driven distance
                    }
                }
            }

            // Check next checkpoint (Fix7: while, taaki tez progress me koi checkpoint atke nahi)
            int nextCp = CurrentCheckpointIndex + 1;
            while (nextCp < _checkpoints.Count)
            {
                float distToNext = Vector3.Distance(carPos, _checkpoints[nextCp].Position);
                if (distToNext < 22f || Progress01 >= _checkpoints[nextCp].NormalizedT)
                {
                    CurrentCheckpointIndex = nextCp;
                    if (nextCp < _checkpointRenderers.Count && _checkpointRenderers[nextCp] != null)
                    {
                        var r = _checkpointRenderers[nextCp];
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", new Color(0.18f, 0.92f, 0.35f));
                        if (r.material.HasProperty("_EmissionColor")) r.material.SetColor("_EmissionColor", new Color(0.25f, 1.8f, 0.45f));
                    }
                    string splitKey = $"HillDrive_CpSplit_{SceneManager.GetActiveScene().name}_{CurrentCheckpointIndex}";
                    float prevSplit = PlayerPrefs.GetFloat(splitKey, 0f);
                    if (prevSplit > 0.1f)
                    {
                        LastCheckpointDeltaSeconds = ElapsedSeconds - prevSplit;
                        if (ElapsedSeconds < prevSplit) PlayerPrefs.SetFloat(splitKey, ElapsedSeconds);
                    }
                    else
                    {
                        LastCheckpointDeltaSeconds = float.NaN;
                        PlayerPrefs.SetFloat(splitKey, ElapsedSeconds);
                    }
                    OnCheckpointReached?.Invoke(CurrentCheckpointIndex, _checkpoints.Count - 1);

                    if (CurrentCheckpointIndex == _checkpoints.Count - 1 && !SummitReached)
                    {
                        SummitReached = true;
                        float parSeconds = Mathf.Max(120f, TotalRouteMeters / 7.2f);
                        LastEarnedStars = (ElapsedSeconds <= parSeconds && RespawnCount == 0) ? 3
                            : (ElapsedSeconds <= parSeconds * 1.45f && RespawnCount <= 2) ? 2 : 1;

                        string starKey = $"HillDrive_Stars_{SceneManager.GetActiveScene().name}";
                        BestStars = Mathf.Max(PlayerPrefs.GetInt(starKey, 0), LastEarnedStars);
                        PlayerPrefs.SetInt(starKey, BestStars);

                        bool isNewBest = BestTimeSeconds <= 0.1f || ElapsedSeconds < BestTimeSeconds;
                        if (isNewBest)
                        {
                            BestTimeSeconds = ElapsedSeconds;
                            PlayerPrefs.SetFloat(SceneBestTimeKey, BestTimeSeconds);
                        }
                        HillDrive.Core.GameSettings.MarkDirty();
                        HillDrive.Core.GameSettings.FlushIfDirty("Summit");
                        OnSummitCompleted?.Invoke(ElapsedSeconds, isNewBest);

                        var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
                        if (prog != null)
                        {
                            int earnedCoins = 100 + LastEarnedStars * 50;
                            int earnedXp = 150 + LastEarnedStars * 50;
                            prog.AddCoins(earnedCoins);
                            prog.AddXP(earnedXp);
                            float remainingKm = (_pendingOdometerMeters > 1f ? _pendingOdometerMeters : TotalRouteMeters) / 1000f;
                            _pendingOdometerMeters = 0f;
                            prog.AddDriveStats(remainingKm, ElapsedSeconds);
                            HillDrive.Progression.MissionManager.Instance?.RecordDistance(remainingKm);
                        }
                        HillDrive.Progression.MissionManager.Instance?.RecordRouteCompleted(
                            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                            ElapsedSeconds,
                            RespawnCount);
                    }
                    nextCp++;
                }
                else break;
            }
        }

        private void CheckCliffOrFlipRecovery(float deltaTime)
        {
            Vector3 carPos = car.transform.position;
            float roadY = _samples[_nearestSampleIdx].Position.y;

            if (carPos.y < roadY - cliffDropThresholdMeters)
            {
                RespawnAtLastCheckpoint();
                return;
            }

            bool upsideDown = Vector3.Dot(car.transform.up, Vector3.up) < 0.25f && car.SpeedKmh < 8f;
            if (upsideDown)
            {
                _upsideDownTimer += deltaTime;
                if (_upsideDownTimer >= upsideDownTimeoutSeconds)
                {
                    RespawnAtLastCheckpoint();
                }
            }
            else
            {
                _upsideDownTimer = 0f;
            }
        }

        public struct CurveWarning
        {
            public bool HasSharpCurve;
            public bool IsHairpin;
            public bool IsRightTurn;
            public float DistanceMeters;
        }

        public CurveWarning EvaluateUpcomingCurve(float lookaheadMeters = 85f)
        {
            var warning = new CurveWarning();
            if (_samples.Count < 5 || TotalRouteMeters <= 0f) return warning;

            Vector3 currentFwd = car != null ? car.transform.forward : _samples[_nearestSampleIdx].Forward;
            currentFwd.y = 0f;
            if (currentFwd.sqrMagnitude < 0.001f) currentFwd = Vector3.forward;
            else currentFwd.Normalize();

            float accDist = 0f;
            int maxIdx = Mathf.Min(_samples.Count - 1, _nearestSampleIdx + 45);

            for (int i = _nearestSampleIdx + 1; i <= maxIdx; i++)
            {
                accDist += Vector3.Distance(_samples[i - 1].Position, _samples[i].Position);
                if (accDist > lookaheadMeters) break;

                Vector3 futureFwd = _samples[i].Forward;
                futureFwd.y = 0f;
                if (futureFwd.sqrMagnitude < 0.001f) continue;
                futureFwd.Normalize();

                float angle = Vector3.Angle(currentFwd, futureFwd);
                if (angle > 32f)
                {
                    warning.HasSharpCurve = true;
                    warning.IsHairpin = angle > 62f;
                    warning.DistanceMeters = Mathf.Max(5f, accDist);
                    float crossY = Vector3.Cross(currentFwd, futureFwd).y;
                    warning.IsRightTurn = crossY > 0f;
                    return warning;
                }
            }

            return warning;
        }
    }
}
