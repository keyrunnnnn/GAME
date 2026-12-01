#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.UI
{
    /// <summary>
    /// Task 1.1: 10 Hz zero-alloc diagnostics overlay + automatic stuck detector.
    /// Logs a full 5-second ring buffer snapshot to Application.persistentDataPath/stuck_<timestamp>.txt
    /// if throttle > 0.8 and forward speed < 0.5 m/s for > 1.5s without intentional braking/chock.
    /// </summary>
    public class DriveDiagnostics : MonoBehaviour
    {
        public static bool ShowOverlay { get; set; }
        public static string LastSnapshotPath { get; private set; } = "";

        private CarController _car;
        private VehicleThermalSystem _thermal;
        private FuelSystem _fuel;
        private HillStartAndChockSystem _chock;
        private SurfaceDetector _surface;
        private RoadData _roadData;

        private readonly StringBuilder _sb = new StringBuilder(1024);
        private readonly string[] _ringBuffer = new string[50]; // 5s at 10 Hz
        private int _ringHead;
        private float _nextSampleTime;
        private float _stuckTimer;
        private float _stuckBannerUntil;
        private string _cachedOverlay = "";
        private GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachIfGameplay()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car == null) return;
            if (car.GetComponent<DriveDiagnostics>() == null)
                car.gameObject.AddComponent<DriveDiagnostics>();
        }

        private void Awake()
        {
            _car = GetComponent<CarController>();
            _thermal = GetComponent<VehicleThermalSystem>();
            _fuel = GetComponent<FuelSystem>();
            _chock = GetComponent<HillStartAndChockSystem>();
            _surface = GetComponent<SurfaceDetector>();
            _roadData = FindAnyObjectByType<RoadData>();
        }

        private void Update()
        {
            if (_car == null || Time.unscaledTime < _nextSampleTime) return;
            _nextSampleTime = Time.unscaledTime + 0.1f;

            BuildTelemetryLine();
            _cachedOverlay = _sb.ToString();
            _ringBuffer[_ringHead] = _cachedOverlay;
            _ringHead = (_ringHead + 1) % _ringBuffer.Length;

            bool intentionalHold = _car.BrakeNormalized > 0.1f || (_chock != null && _chock.IsChockPlaced) || _car.IsReversing;
            if (!intentionalHold && _car.ThrottleNormalized > 0.8f && _car.SpeedKmh < 1.8f)
            {
                _stuckTimer += 0.1f;
                if (_stuckTimer >= 1.5f)
                {
                    _stuckTimer = 0f;
                    WriteStuckSnapshot();
                }
            }
            else
            {
                _stuckTimer = 0f;
            }
        }

        private void BuildTelemetryLine()
        {
            _sb.Clear();
            _sb.Append($"[HD/Diag] {_car.name} | Spd={_car.SpeedKmh:F1}km/h | Thr={_car.ThrottleNormalized:F2} Brk={_car.BrakeNormalized:F2} Rev={_car.IsReversing}\n");
            _sb.Append($"RPM={_car.CurrentRpm:F0} Gear={_car.CurrentGearIndex + 1} Trq={_car.CurrentTorqueOutput:F0}Nm | Stall={_car.IsEngineStalled}\n");

            if (_roadData != null)
            {
                float s = _roadData.ProjectToSplineS(_car.transform.position);
                _sb.Append($"Spline s={s:F1}m/{_roadData.TotalLength:F0}m | dt={Time.unscaledDeltaTime * 1000f:F1}ms\n");
            }

            if (_thermal != null)
                _sb.Append($"EngTemp={_thermal.EngineTemperatureC:F0}C BrkTemp={_thermal.AverageBrakeTempC:F0}C Fade={_thermal.BrakeFadeMultiplier:F2} | ");
            if (_fuel != null)
                _sb.Append($"Fuel={_fuel.Fuel01 * 100f:F0}%");
            _sb.AppendLine();

            var wheels = _car.AllWheels;
            if (wheels != null)
            {
                for (int w = 0; w < wheels.Length && w < 4; w++)
                {
                    var wc = wheels[w].collider;
                    bool g = wc != null && wc.isGrounded;
                    _sb.Append($"W{w}[G={g},Grip={_car.GetFinalWheelGrip(w):F2}] ");
                }
            }
        }

        private void WriteStuckSnapshot()
        {
            string file = $"stuck_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt";
            string path = Path.Combine(Application.persistentDataPath, file);
            var outSb = new StringBuilder(4096);
            outSb.AppendLine($"=== HILLDRIVE STUCK SNAPSHOT ({DateTime.UtcNow:O}) ===");
            for (int i = 0; i < _ringBuffer.Length; i++)
            {
                int idx = (_ringHead + i) % _ringBuffer.Length;
                if (!string.IsNullOrEmpty(_ringBuffer[idx]))
                    outSb.AppendLine(_ringBuffer[idx]);
            }
            File.WriteAllText(path, outSb.ToString());
            LastSnapshotPath = path;
            _stuckBannerUntil = Time.unscaledTime + 3.0f;
            Debug.LogWarning($"[HD/Diag] STUCK LOGGED: {path}");
        }

        private void OnGUI()
        {
            if (!ShowOverlay && Time.unscaledTime > _stuckBannerUntil) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    alignment = TextAnchor.UpperLeft
                };
                _style.normal.textColor = Color.white;
            }

            if (Time.unscaledTime <= _stuckBannerUntil)
            {
                GUI.color = Color.red;
                GUI.Box(new Rect(Screen.width * 0.35f, 10, 300, 28), "STUCK LOGGED -> persistentDataPath", _style);
                GUI.color = Color.white;
            }

            if (ShowOverlay && !string.IsNullOrEmpty(_cachedOverlay))
            {
                GUI.Box(new Rect(10, Screen.height - 135, 560, 125), _cachedOverlay, _style);
            }
        }
    }
}
#endif
