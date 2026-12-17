using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Gameplay.Traffic
{
    public enum TrafficVehicleClass
    {
        Bike = 0,
        Car = 1,
        Jeep = 2,
        Truck = 3,
        Bus = 4
    }

    [Serializable]
    public struct PassingBayWaypoint
    {
        public float s;
        public float lateralOffset;
        public Vector3 worldPosition;
    }

    [Serializable]
    public class RoadPassingBay
    {
        public int bayIndex;
        public float sStart;
        public float sEnd;
        public float sCenter;
        [Tooltip("+1 = right of uphill tangent, -1 = left of uphill tangent (always hill side)")]
        public int side = 1;
        public float width = 5.6f;
        public float pocketLateralOffset = 1.85f;
        public TrafficVehicleClass maxVehicleClass = TrafficVehicleClass.Bus;
        public Vector3 centerPosition;
        public Vector3 hillsideDirection;
        public List<PassingBayWaypoint> tuckPath = new List<PassingBayWaypoint>();
    }

    /// <summary>
    /// Authoritative spline road representation for the kinematic mountain traffic system.
    /// Provides fast `s` (arc-length meters) queries, hill-side detection, auto-generated
    /// passing bays (~80-150m spacing) with authored tuck paths, and Scene View gizmos.
    /// </summary>
    public class RoadData : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private SplineContainer roadSpline;
        [SerializeField] private Terrain mountainTerrain;

        [Header("Auto-Generation Tuning (80-150m Spacing)")]
        [SerializeField] private float minBaySpacingMeters = 90f;
        [SerializeField] private float maxBaySpacingMeters = 135f;
        [SerializeField] private float bayLengthMeters = 26f;
        [SerializeField] private float defaultBayWidth = 5.6f;
        [SerializeField] private float defaultPocketOffset = 1.85f;
        [SerializeField] private float baseRoadWidth = 3.5f;

        [Header("Gizmo Visualization")]
        [SerializeField] private bool drawAlways = true;
        [SerializeField] private float sTickIntervalMeters = 50f;

        [Header("Passing Bays")]
        [SerializeField] private List<RoadPassingBay> passingBays = new List<RoadPassingBay>();

        public float TotalLength { get; private set; }
        public float BaseRoadWidth => baseRoadWidth;
        public IReadOnlyList<RoadPassingBay> PassingBays => passingBays;
        public SplineContainer RoadSpline => roadSpline;

        // Cached arc-length lookup table for fast O(1)/O(logN) `s` <-> `t` conversion
        private float[] _sampleS;
        private float[] _sampleT;
        private const int LookupResolution = 512;

        private void Awake()
        {
            EnsureReferences();
            BuildArcLengthLookup();
            if (passingBays == null || passingBays.Count == 0)
            {
                AutoGeneratePassingBays();
            }
        }

        private void OnValidate()
        {
            minBaySpacingMeters = Mathf.Clamp(minBaySpacingMeters, 60f, 150f);
            maxBaySpacingMeters = Mathf.Clamp(maxBaySpacingMeters, minBaySpacingMeters, 180f);
            bayLengthMeters = Mathf.Clamp(bayLengthMeters, 14f, 45f);
        }

        public void EnsureReferences()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (mountainTerrain == null) mountainTerrain = FindAnyObjectByType<Terrain>();
            if (roadSpline != null && roadSpline.Spline != null)
            {
                TotalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());
            }
        }

        private void BuildArcLengthLookup()
        {
            if (roadSpline == null || roadSpline.Spline == null) return;
            Spline spline = roadSpline.Spline;
            TotalLength = Mathf.Max(1f, spline.GetLength());

            _sampleS = new float[LookupResolution + 1];
            _sampleT = new float[LookupResolution + 1];
            Vector3 prev = roadSpline.transform.TransformPoint((Vector3)spline.EvaluatePosition(0f));
            float accum = 0f;
            _sampleS[0] = 0f;
            _sampleT[0] = 0f;

            for (int i = 1; i <= LookupResolution; i++)
            {
                float t = (float)i / LookupResolution;
                Vector3 p = roadSpline.transform.TransformPoint((Vector3)spline.EvaluatePosition(t));
                accum += Vector3.Distance(prev, p);
                prev = p;
                _sampleS[i] = accum;
                _sampleT[i] = t;
            }
            TotalLength = Mathf.Max(1f, accum);
        }

        public float SToT(float s)
        {
            if (TotalLength <= 1f) return 0f;
            s = Mathf.Clamp(s, 0f, TotalLength);
            if (_sampleS == null || _sampleS.Length < 2)
                return Mathf.Clamp01(s / TotalLength);

            int idx = Array.BinarySearch(_sampleS, s);
            if (idx >= 0) return _sampleT[idx];
            int next = ~idx;
            if (next <= 0) return 0f;
            if (next >= _sampleS.Length) return 1f;

            float s0 = _sampleS[next - 1];
            float s1 = _sampleS[next];
            float frac = (s1 > s0 + 0.0001f) ? (s - s0) / (s1 - s0) : 0f;
            return Mathf.Lerp(_sampleT[next - 1], _sampleT[next], frac);
        }

        public void EvaluateAtS(float s, out Vector3 position, out Vector3 tangent, out float curvatureDegPerMeter, out float gradePercent)
        {
            position = Vector3.zero;
            tangent = Vector3.forward;
            curvatureDegPerMeter = 0f;
            gradePercent = 0f;

            if (roadSpline == null || roadSpline.Spline == null) return;
            if (_sampleS == null) BuildArcLengthLookup();

            float t = SToT(s);
            Spline spline = roadSpline.Spline;
            position = roadSpline.transform.TransformPoint((Vector3)spline.EvaluatePosition(t));
            tangent = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(t)).normalized;
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;

            Vector3 flatFwd = new Vector3(tangent.x, 0f, tangent.z);
            float horiz = flatFwd.magnitude;
            gradePercent = horiz > 0.001f ? (tangent.y / horiz) * 100f : 0f;

            float step = 4f;
            float tPrev = SToT(Mathf.Max(0f, s - step));
            float tNext = SToT(Mathf.Min(TotalLength, s + step));
            Vector3 tanPrev = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(tPrev)).normalized;
            Vector3 tanNext = roadSpline.transform.TransformDirection((Vector3)spline.EvaluateTangent(tNext)).normalized;
            tanPrev.y = 0f;
            tanNext.y = 0f;
            if (tanPrev.sqrMagnitude > 0.0001f && tanNext.sqrMagnitude > 0.0001f)
            {
                curvatureDegPerMeter = Vector3.Angle(tanPrev.normalized, tanNext.normalized) / (2f * step);
            }
        }

        public Vector3 GetPositionAtS(float s)
        {
            EvaluateAtS(s, out Vector3 pos, out _, out _, out _);
            return pos;
        }

        public Vector3 GetTangentAtS(float s)
        {
            EvaluateAtS(s, out _, out Vector3 tan, out _, out _);
            return tan;
        }

        public float GetCurvatureAtS(float s)
        {
            EvaluateAtS(s, out _, out _, out float curv, out _);
            return curv;
        }

        public Vector3 GetHillsideDirectionAtS(float s, out int sideSign)
        {
            EvaluateAtS(s, out Vector3 pos, out Vector3 tan, out _, out _);
            Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
            if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

            if (mountainTerrain != null)
            {
                // Sample at 5m and 12m on both sides to reliably detect the uphill cut slope vs valley drop
                float hRight = mountainTerrain.SampleHeight(pos + right * 5f) + mountainTerrain.SampleHeight(pos + right * 12f);
                float hLeft = mountainTerrain.SampleHeight(pos - right * 5f) + mountainTerrain.SampleHeight(pos - right * 12f);
                sideSign = (hRight >= hLeft) ? 1 : -1;
            }
            else
            {
                sideSign = 1;
            }

            return right * sideSign;
        }

        public float ProjectToSplineS(Vector3 worldPos)
        {
            if (roadSpline == null || roadSpline.Spline == null) return 0f;
            if (_sampleS == null) BuildArcLengthLookup();

            Vector3 local = roadSpline.transform.InverseTransformPoint(worldPos);
            SplineUtility.GetNearestPoint(roadSpline.Spline, local, out _, out float t);
            return TToS(t);
        }

        public float TToS(float t)
        {
            if (TotalLength <= 1f) return 0f;
            t = Mathf.Clamp01(t);
            if (_sampleT == null || _sampleT.Length < 2)
                return t * TotalLength;

            int idx = Array.BinarySearch(_sampleT, t);
            if (idx >= 0) return _sampleS[idx];
            int next = ~idx;
            if (next <= 0) return 0f;
            if (next >= _sampleT.Length) return TotalLength;

            float t0 = _sampleT[next - 1];
            float t1 = _sampleT[next];
            float frac = (t1 > t0 + 0.00001f) ? (t - t0) / (t1 - t0) : 0f;
            return Mathf.Lerp(_sampleS[next - 1], _sampleS[next], frac);
        }

        [ContextMenu("Auto-Generate Passing Bays (80-150m)")]
        public void AutoGeneratePassingBays()
        {
            EnsureReferences();
            BuildArcLengthLookup();
            if (passingBays == null) passingBays = new List<RoadPassingBay>();
            passingBays.Clear();

            if (roadSpline == null || roadSpline.Spline == null || TotalLength < 60f) return;

            float sCursor = 65f; // Leave start zone clear
            int index = 0;

            while (sCursor < TotalLength - 55f)
            {
                // Search within [sCursor, sCursor + (max - min)] for lowest curvature spot for a natural bay
                float bestS = sCursor;
                float bestCurv = float.MaxValue;
                float searchSpan = Mathf.Max(5f, maxBaySpacingMeters - minBaySpacingMeters);
                for (float probe = sCursor; probe <= Mathf.Min(TotalLength - 45f, sCursor + searchSpan); probe += 6f)
                {
                    float curv = GetCurvatureAtS(probe);
                    if (curv < bestCurv)
                    {
                        bestCurv = curv;
                        bestS = probe;
                    }
                }

                float sStart = Mathf.Max(20f, bestS - bayLengthMeters * 0.5f);
                float sEnd = Mathf.Min(TotalLength - 20f, bestS + bayLengthMeters * 0.5f);
                float sCenter = (sStart + sEnd) * 0.5f;

                EvaluateAtS(sCenter, out Vector3 centerPos, out _, out float centerCurv, out _);
                Vector3 hillDir = GetHillsideDirectionAtS(sCenter, out int hillSign);

                // Tighter mountain bends accommodate up to Jeep; straighter sections allow Truck/Bus
                TrafficVehicleClass maxClass = centerCurv > 3.2f
                    ? TrafficVehicleClass.Jeep
                    : (centerCurv > 1.8f ? TrafficVehicleClass.Truck : TrafficVehicleClass.Bus);

                float bayWidth = maxClass >= TrafficVehicleClass.Truck ? defaultBayWidth : 4.9f;
                float pocketOffset = maxClass >= TrafficVehicleClass.Truck ? defaultPocketOffset : 1.55f;

                var bay = new RoadPassingBay
                {
                    bayIndex = index,
                    sStart = sStart,
                    sEnd = sEnd,
                    sCenter = sCenter,
                    side = hillSign,
                    width = bayWidth,
                    pocketLateralOffset = pocketOffset,
                    maxVehicleClass = maxClass,
                    centerPosition = centerPos,
                    hillsideDirection = hillDir,
                    tuckPath = BuildTuckPath(sStart, sEnd, sCenter, hillSign, pocketOffset)
                };

                passingBays.Add(bay);
                index++;
                sCursor = bestS + UnityEngine.Random.Range(minBaySpacingMeters, maxBaySpacingMeters);
            }

            Debug.Log($"[RoadData] Auto-generated {passingBays.Count} hill-side passing bays along {TotalLength:F0}m spline.");
        }

        private List<PassingBayWaypoint> BuildTuckPath(float sStart, float sEnd, float sCenter, int hillSign, float pocketOffset)
        {
            var path = new List<PassingBayWaypoint>(5);
            float[] sSamples =
            {
                sStart,
                Mathf.Lerp(sStart, sCenter, 0.55f),
                sCenter,
                Mathf.Lerp(sCenter, sEnd, 0.45f),
                sEnd
            };
            float[] latFracs = { 0f, 0.72f, 1.0f, 0.72f, 0f };

            for (int i = 0; i < sSamples.Length; i++)
            {
                EvaluateAtS(sSamples[i], out Vector3 pos, out Vector3 tan, out _, out _);
                Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;
                float lat = hillSign * pocketOffset * latFracs[i];
                path.Add(new PassingBayWaypoint
                {
                    s = sSamples[i],
                    lateralOffset = lat,
                    worldPosition = pos + right * lat
                });
            }
            return path;
        }

        public RoadPassingBay FindNearestBay(float s, int searchSign, float minDist, float maxDist, TrafficVehicleClass requiredClass)
        {
            if (passingBays == null) return null;
            RoadPassingBay best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < passingBays.Count; i++)
            {
                var bay = passingBays[i];
                if (bay.maxVehicleClass < requiredClass) continue;
                float delta = (bay.sCenter - s) * searchSign;
                if (delta >= minDist && delta <= maxDist && delta < bestDist)
                {
                    bestDist = delta;
                    best = bay;
                }
            }
            return best;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!drawAlways) return;
            DrawRoadGizmos();
        }

        private void OnDrawGizmosSelected()
        {
            if (drawAlways) return;
            DrawRoadGizmos();
        }

        private void DrawRoadGizmos()
        {
            if (roadSpline == null) roadSpline = FindAnyObjectByType<SplineContainer>();
            if (roadSpline == null || roadSpline.Spline == null) return;
            if (TotalLength <= 1f) TotalLength = Mathf.Max(1f, roadSpline.Spline.GetLength());

            // 1. Draw `s` ticks every 50m along the spline
            if (sTickIntervalMeters >= 10f)
            {
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
                for (float s = 0f; s <= TotalLength; s += sTickIntervalMeters)
                {
                    EvaluateAtS(s, out Vector3 pos, out Vector3 tan, out _, out _);
                    Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                    if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
                    Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                    Vector3 a = pos - right * (baseRoadWidth * 0.5f) + Vector3.up * 0.15f;
                    Vector3 b = pos + right * (baseRoadWidth * 0.5f) + Vector3.up * 0.15f;
                    Gizmos.DrawLine(a, b);
                    UnityEditor.Handles.Label(pos + Vector3.up * 1.1f, $"s={s:F0}m");
                }
            }

            // 2. Draw Passing Bays on the hill side + tuck path waypoints
            if (passingBays == null) return;
            for (int i = 0; i < passingBays.Count; i++)
            {
                var bay = passingBays[i];
                Gizmos.color = new Color(0.15f, 0.95f, 0.45f, 0.9f);
                Vector3 bayWorld = bay.centerPosition + bay.hillsideDirection * (bay.pocketLateralOffset + 0.5f) + Vector3.up * 0.25f;
                Gizmos.DrawWireCube(bayWorld, new Vector3(1.6f, 0.5f, 2.2f));
                UnityEditor.Handles.Label(bayWorld + Vector3.up * 1.2f, $"Bay#{bay.bayIndex} [{bay.sStart:F0}-{bay.sEnd:F0}m] Max:{bay.maxVehicleClass}");

                if (bay.tuckPath != null && bay.tuckPath.Count >= 2)
                {
                    Gizmos.color = Color.cyan;
                    for (int w = 0; w < bay.tuckPath.Count; w++)
                    {
                        Vector3 wp = bay.tuckPath[w].worldPosition + Vector3.up * 0.35f;
                        Gizmos.DrawSphere(wp, 0.28f);
                        if (w > 0)
                        {
                            Vector3 prev = bay.tuckPath[w - 1].worldPosition + Vector3.up * 0.35f;
                            Gizmos.DrawLine(prev, wp);
                        }
                    }
                }
            }
        }
#endif
    }
}
