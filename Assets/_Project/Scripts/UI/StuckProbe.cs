#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HillDrive.Core;
using HillDrive.Gameplay.Traffic;
using HillDrive.InputSystem;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.UI
{
    /// <summary>
    /// Part B Step 1: StuckProbe + Active Limiter Dev Overlay + Automated Route Bot.
    /// Zero per-frame allocations in steady driving; logs one detailed [HD/Stuck] snapshot per event.
    /// </summary>
    public class StuckProbe : MonoBehaviour
    {
        public static bool ShowLimiterPills { get; set; } = true;
        public static StuckProbe Instance { get; private set; }

        public struct StuckEventRecord
        {
            public float s;
            public float speedKmh;
            public float slopeDeg;
            public string causeTag;
        }

        public readonly List<StuckEventRecord> Events = new List<StuckEventRecord>(32);

        private CarController _car;
        private VehicleThermalSystem _thermal;
        private HillStartAndChockSystem _chock;
        private SurfaceDetector _surface;
        private TyreAndSurfaceSystem _tyre;
        private FuelSystem _fuel;
        private WaterWadingHandler _water;
        private RoadData _roadData;
        private BoxCollider _chassisBox;

        private readonly Collider[] _overlapBuf = new Collider[16];
        private readonly StringBuilder _sb = new StringBuilder(1024);
        private float _stuckTimer;
        private bool _eventLoggedForCurrentStuck;
        private bool _botRunning;
        private GUIStyle _pillStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachIfGameplay()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car == null || Instance != null) return;
            car.gameObject.AddComponent<StuckProbe>();
        }

        private void Awake()
        {
            Instance = this;
            _car = GetComponent<CarController>();
            _thermal = GetComponent<VehicleThermalSystem>();
            _chock = GetComponent<HillStartAndChockSystem>();
            _surface = GetComponent<SurfaceDetector>();
            _tyre = GetComponent<TyreAndSurfaceSystem>();
            _fuel = GetComponent<FuelSystem>();
            _water = GetComponent<WaterWadingHandler>();
            _chassisBox = GetComponent<BoxCollider>();
            _roadData = FindAnyObjectByType<RoadData>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void FixedUpdate()
        {
            if (_car == null) return;

            bool gasHeld = _car.ThrottleNormalized > 0.5f;
            bool notBraking = _car.BrakeNormalized < 0.1f;

            if (gasHeld && notBraking && _car.SpeedKmh < 6.0f)
            {
                _stuckTimer += Time.fixedDeltaTime;
                if (_stuckTimer >= 1.5f && !_eventLoggedForCurrentStuck)
                {
                    _eventLoggedForCurrentStuck = true;
                    LogStuckSnapshot();
                }
            }
            else
            {
                _stuckTimer = 0f;
                _eventLoggedForCurrentStuck = false;
            }
        }

        public void StartRouteBot(float maxSeconds = 60f, float speedCapKmh = 45f)
        {
            if (!_botRunning && _car != null && _roadData != null)
                StartCoroutine(RouteBotRoutine(maxSeconds, speedCapKmh));
        }

        private IEnumerator RouteBotRoutine(float maxSeconds, float speedCapKmh)
        {
            _botRunning = true;
            Events.Clear();
            var inputProv = FindAnyObjectByType<CarInputProvider>();
            if (inputProv != null) inputProv.enabled = false;

            float sStart = _roadData.ProjectToSplineS(_car.transform.position);
            float t0 = Time.time;
            float maxS = sStart;

            while (Time.time - t0 < maxSeconds)
            {
                float sCur = _roadData.ProjectToSplineS(_car.transform.position);
                if (sCur > maxS) maxS = sCur;
                if (sCur >= _roadData.TotalLength - 35f) break;

                Vector3 tgt = _roadData.GetPositionAtS(Mathf.Min(_roadData.TotalLength - 5f, sCur + 6f));
                Vector3 local = _car.transform.InverseTransformPoint(tgt);
                float steer = Mathf.Clamp(local.x / 3.2f, -1f, 1f);
                float curv = _roadData.GetCurvatureAtS(sCur);
                float cap = curv > 2.2f ? Mathf.Min(speedCapKmh, 28f) : speedCapKmh;
                float gas = _car.SpeedKmh < cap ? 1f : 0.35f;
                _car.SetInputs(steer, gas, 0f, false);

                yield return new WaitForFixedUpdate();
            }

            _car.SetInputs(0f, 0f, 0.5f, false);
            if (inputProv != null) inputProv.enabled = true;
            _botRunning = false;
            Debug.Log($"[HD/Stuck] RouteBot finished: CleanRoad={GameplayTestMode.CleanRoad} startS={sStart:F0}m maxS={maxS:F0}m/{_roadData.TotalLength:F0}m stuckEvents={Events.Count}");
        }

        private void LogStuckSnapshot()
        {
            float s = _roadData != null ? _roadData.ProjectToSplineS(_car.transform.position) : -1f;
            float engTemp = _thermal != null ? _thermal.EngineTemperatureC : 0f;
            float brkTemp = _thermal != null ? _thermal.AverageBrakeTempC : 0f;
            float fuelPct = _fuel != null ? _fuel.Fuel01 * 100f : 100f;
            bool chock = _chock != null && _chock.IsChockPlaced;
            bool shoulder = _car.GetGripMultiplier(0, GripSource.Surface) < 0.99f || _car.GetGripMultiplier(1, GripSource.Surface) < 0.99f;
            bool water = _water != null && _water.IsInWaterCrossing;

            string cause = DetermineCauseTag(chock, water, shoulder);
            Events.Add(new StuckEventRecord { s = s, speedKmh = _car.SpeedKmh, slopeDeg = _car.PitchAngle, causeTag = cause });

            _sb.Clear();
            _sb.AppendLine($"[HD/Stuck] CAUSE={cause} s={s:F1}m pos={_car.transform.position} slope={_car.PitchAngle:F1}deg spd={_car.SpeedKmh:F2}km/h gear={_car.CurrentGearIndex + 1} rpm={_car.CurrentRpm:F0}");
            _sb.AppendLine($"  Thermal: eng={engTemp:F1}C brk={brkTemp:F1}C pwrMul={_car.EngineThermalPowerMultiplier:F2} brkFade={_car.BrakeFadeMultiplier:F2} strain={_car.EngineStrain:F2} stall={_car.IsEngineStalled} fuel={fuelPct:F0}%");
            _sb.AppendLine($"  Limiters: gas={_car.ThrottleNormalized:F2} brk={_car.BrakeNormalized:F2} rev={_car.IsReversing} hb={_car.HandbrakeInput:F0} HSA={_car.HillStartBrakeTorque:F0} HDC={_car.IsHdcBraking} SlopeHold={_car.IsSlopeAutoHolding} Chock={chock} Shoulder={shoulder} Water={water}");

            var wheels = _car.AllWheels;
            for (int w = 0; w < 4 && wheels != null && w < wheels.Length; w++)
            {
                var wc = wheels[w].collider;
                if (wc == null) continue;
                bool g = wc.GetGroundHit(out WheelHit hit);
                string hitName = g && hit.collider != null ? $"{hit.collider.name}(L{hit.collider.gameObject.layer})" : "none";
                _sb.AppendLine($"  W{w}: mTrq={wc.motorTorque:F0} bTrq={wc.brakeTorque:F0} rpm={wc.rpm:F0} G={g} hit={hitName} slip=({hit.forwardSlip:F2},{hit.sidewaysSlip:F2}) grip={_car.GetFinalWheelGrip(w):F2}");
            }

            if (_chassisBox != null)
            {
                Vector3 center = _car.transform.TransformPoint(_chassisBox.center);
                int hits = Physics.OverlapBoxNonAlloc(center, _chassisBox.size * 0.52f, _overlapBuf, _car.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                _sb.Append("  OverlapBox: ");
                for (int i = 0; i < hits; i++)
                {
                    if (_overlapBuf[i] == null || _overlapBuf[i].transform.IsChildOf(_car.transform) || _overlapBuf[i].transform == _car.transform) continue;
                    _sb.Append($"{_overlapBuf[i].name}(L{_overlapBuf[i].gameObject.layer}), ");
                }
                _sb.AppendLine();
            }

            float nearestAi = float.MaxValue;
            string nearestAiName = "none";
            var activeAi = KinematicTrafficAgent.ActiveAgents;
            for (int i = 0; i < activeAi.Count; i++)
            {
                if (activeAi[i] == null) continue;
                float d = Vector3.Distance(_car.transform.position, activeAi[i].transform.position);
                if (d < nearestAi) { nearestAi = d; nearestAiName = activeAi[i].name; }
            }
            _sb.Append($"  NearestAI={nearestAiName} ({(nearestAi < 9999f ? nearestAi.ToString("F1") : "inf")}m)");
            Debug.LogWarning(_sb.ToString());
        }

        private string DetermineCauseTag(bool chock, bool water, bool shoulder)
        {
            if (_car.IsEngineStalled) return "Stall";
            if (_fuel != null && _fuel.IsEmpty) return "FuelEmpty";
            if (_car.EngineThermalPowerMultiplier < 0.85f) return "ThermalCut";
            if (chock) return "Chock";
            if (_car.HillStartBrakeTorque > 10f) return "HSA";
            if (_car.IsHdcBraking) return "HDC";
            if (_car.IsSlopeAutoHolding) return "SlopeHold";
            if (water) return "WaterDrag";
            if (_car.GetGripMultiplier(0, GripSource.Hazard) < 0.95f) return "HazardDrag";
            if (shoulder) return "ShoulderDrag";
            var wheels = _car.AllWheels;
            if (wheels != null && wheels[0].collider != null && wheels[0].collider.brakeTorque > 50f) return "BrakeStuck";
            return "ColliderOrGrade";
        }

        private void OnGUI()
        {
            if (!ShowLimiterPills || _car == null) return;
            if (_pillStyle == null)
            {
                _pillStyle = new GUIStyle(GUI.skin.box) { fontSize = 10, fontStyle = FontStyle.Bold };
                _pillStyle.normal.textColor = Color.white;
            }

            float x = 10f;
            float y = 148f;
            DrawPill(ref x, y, "HSA", _car.HillStartBrakeTorque > 10f);
            DrawPill(ref x, y, "HDC", _car.IsHdcBraking);
            DrawPill(ref x, y, "SlopeHold", _car.IsSlopeAutoHolding);
            DrawPill(ref x, y, "Chock", _chock != null && _chock.IsChockPlaced);
            DrawPill(ref x, y, "ThermalCut", _car.EngineThermalPowerMultiplier < 0.99f);
            DrawPill(ref x, y, "Stall", _car.IsEngineStalled);
            DrawPill(ref x, y, "Shoulder", _car.GetGripMultiplier(0, GripSource.Surface) < 0.99f || _car.GetGripMultiplier(1, GripSource.Surface) < 0.99f);
            DrawPill(ref x, y, "Hazard", _car.GetGripMultiplier(0, GripSource.Hazard) < 0.99f);
            DrawPill(ref x, y, "Water", _water != null && _water.IsInWaterCrossing);
            DrawPill(ref x, y, "FuelEmpty", _fuel != null && _fuel.IsEmpty);
            bool brkStuck = _car.ThrottleNormalized > 0.5f && _car.BrakeNormalized < 0.1f && _car.AllWheels != null && _car.AllWheels[0].collider != null && _car.AllWheels[0].collider.brakeTorque > 50f;
            DrawPill(ref x, y, "BrakeStuck", brkStuck);
        }

        private void DrawPill(ref float x, float y, string label, bool active)
        {
            if (!active) return;
            float w = label.Length * 7.5f + 12f;
            GUI.color = Color.red;
            GUI.Box(new Rect(x, y, w, 20f), label, _pillStyle);
            GUI.color = Color.white;
            x += w + 4f;
        }
    }
}
#endif
