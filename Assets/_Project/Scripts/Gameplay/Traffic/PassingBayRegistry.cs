using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Gameplay.Traffic
{
    [Serializable]
    public struct PassingBay
    {
        public int bayIndex;
        public float distanceAlongSpline;
        public float startDistance;
        public float endDistance;
        public float normalizedT;
        public Vector3 centerPosition;
        public Vector3 forwardDirection;
        public Vector3 hillsideDirection; // Vector pointing towards rock cut slope (safe side)
        public Vector3 valleyDirection;   // Vector pointing towards khai / drop
        public float bayWidth;
    }

    /// <summary>
    /// Precomputes and caches all single-lane passing bays along the Himalayan route spline.
    /// Used by AI traffic and player navigation to locate the nearest pull-out when yielding.
    /// </summary>
    public class PassingBayRegistry : MonoBehaviour
    {
        [Header("Spline & Terrain References")]
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private Terrain mountainTerrain;

        [Header("Passing Bay Layout (from Phase 2 Route Config)")]
        [SerializeField] private float bayIntervalMeters = 190f;
        [SerializeField] private float bayStartOffsetMeters = 20f;
        [SerializeField] private float bayEndOffsetMeters = 65f;
        [SerializeField] private float bayWidth = 5.5f;

        [Header("Cached Bays")]
        [SerializeField] private List<PassingBay> cachedBays = new List<PassingBay>();

        public IReadOnlyList<PassingBay> Bays => cachedBays;
        public float SplineTotalLength { get; private set; }

        private void Awake()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (mountainTerrain == null) mountainTerrain = FindAnyObjectByType<Terrain>();
            BuildPassingBayRegistry();
        }

        public void Initialize(SplineContainer spline, Terrain terrain)
        {
            roadSpline = spline;
            mountainTerrain = terrain;
            BuildPassingBayRegistry();
        }

        [ContextMenu("Rebuild Passing Bay Registry")]
        public void BuildPassingBayRegistry()
        {
            cachedBays.Clear();
            if (roadSpline == null || roadSpline.Spline == null) return;

            Spline spline = roadSpline.Spline;
            SplineTotalLength = Mathf.Max(1f, spline.GetLength());

            int bayCount = Mathf.FloorToInt(SplineTotalLength / bayIntervalMeters);
            for (int i = 0; i < bayCount; i++)
            {
                float cycleStart = i * bayIntervalMeters;
                float bayStart = cycleStart + bayStartOffsetMeters;
                float bayEnd = cycleStart + bayEndOffsetMeters;
                float bayCenter = (bayStart + bayEnd) * 0.5f;

                if (bayCenter >= SplineTotalLength - 20f) break;

                float t = Mathf.Clamp01(bayCenter / SplineTotalLength);
                Vector3 localPos = (Vector3)SplineUtility.EvaluatePosition(spline, t);
                Vector3 localTan = (Vector3)SplineUtility.EvaluateTangent(spline, t);

                Vector3 worldPos = roadSpline.transform.TransformPoint(localPos);
                Vector3 worldTan = roadSpline.transform.TransformDirection(localTan).normalized;
                Vector3 flatFwd = new Vector3(worldTan.x, 0f, worldTan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;

                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                // Determine hillside direction by sampling terrain elevation on both sides
                Vector3 checkRight = worldPos + right * 4.5f;
                Vector3 checkLeft = worldPos - right * 4.5f;
                float hRight = mountainTerrain != null ? mountainTerrain.SampleHeight(checkRight) : worldPos.y;
                float hLeft = mountainTerrain != null ? mountainTerrain.SampleHeight(checkLeft) : worldPos.y;

                Vector3 hillDir = (hRight >= hLeft) ? right : -right;
                Vector3 valleyDir = -hillDir;

                cachedBays.Add(new PassingBay
                {
                    bayIndex = i,
                    distanceAlongSpline = bayCenter,
                    startDistance = bayStart,
                    endDistance = bayEnd,
                    normalizedT = t,
                    centerPosition = worldPos,
                    forwardDirection = flatFwd,
                    hillsideDirection = hillDir,
                    valleyDirection = valleyDir,
                    bayWidth = bayWidth
                });
            }

            Debug.Log($"[PassingBayRegistry] Precomputed {cachedBays.Count} passing bays along {SplineTotalLength:F0}m spline route.");
        }

        /// <summary>
        /// Finds the nearest passing bay behind the vehicle relative to its travel direction.
        /// When reversing:
        /// - If travelDirection == +1 (traveling forward along spline), reversing means moving backwards (distance decreases).
        /// - If travelDirection == -1 (traveling backward along spline), reversing means moving forwards (distance increases).
        /// </summary>
        public PassingBay FindNearestBayBehind(float currentDist, int travelDirection)
        {
            if (cachedBays.Count == 0) return default;

            PassingBay bestBay = cachedBays[0];
            float minDistance = float.MaxValue;
            bool foundValidBehind = false;

            for (int i = 0; i < cachedBays.Count; i++)
            {
                PassingBay bay = cachedBays[i];
                float delta = (bay.distanceAlongSpline - currentDist) * travelDirection;

                // If delta < 0, the bay is behind the travel direction
                if (delta < 0f)
                {
                    float dist = Mathf.Abs(delta);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        bestBay = bay;
                        foundValidBehind = true;
                    }
                }
            }

            // Fallback if near end of route: pick closest bay overall
            if (!foundValidBehind)
            {
                for (int i = 0; i < cachedBays.Count; i++)
                {
                    float dist = Mathf.Abs(cachedBays[i].distanceAlongSpline - currentDist);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        bestBay = cachedBays[i];
                    }
                }
            }

            return bestBay;
        }

        /// <summary>
        /// Finds the nearest passing bay ahead of the vehicle.
        /// </summary>
        public PassingBay FindNearestBayAhead(float currentDist, int travelDirection)
        {
            if (cachedBays.Count == 0) return default;

            PassingBay bestBay = cachedBays[0];
            float minDistance = float.MaxValue;
            bool foundAhead = false;

            for (int i = 0; i < cachedBays.Count; i++)
            {
                PassingBay bay = cachedBays[i];
                float delta = (bay.distanceAlongSpline - currentDist) * travelDirection;

                if (delta > 0f)
                {
                    float dist = delta;
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        bestBay = bay;
                        foundAhead = true;
                    }
                }
            }

            if (!foundAhead)
            {
                bestBay = FindNearestBayBehind(currentDist, travelDirection);
            }

            return bestBay;
        }

        /// <summary>
        /// Checks if a position along the spline is inside an active passing bay.
        /// </summary>
        public bool IsInsidePassingBay(float currentDist, out PassingBay activeBay)
        {
            for (int i = 0; i < cachedBays.Count; i++)
            {
                PassingBay b = cachedBays[i];
                if (currentDist >= b.startDistance && currentDist <= b.endDistance)
                {
                    activeBay = b;
                    return true;
                }
            }

            activeBay = default;
            return false;
        }
    }
}
