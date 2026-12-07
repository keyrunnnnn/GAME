using System;
using HillDrive.Core;
using HillDrive.Environment;
using HillDrive.Vehicle;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HillDrive.UI
{
    /// <summary>
    /// Global Dev Testing & Debug Cheats Panel.
    /// Provides one-touch buttons to test thermal overheating, brake fade, tyre pressure,
    /// snow chains, hill-start assist, wheel chock, weather cycling, refuel, and language switching.
    /// Uses lightweight OnGUI so it works instantly in any scene without manual Canvas wiring.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [Header("Target References")]
        [SerializeField] private CarController car;
        [SerializeField] private VehicleThermalSystem thermalSystem;
        [SerializeField] private HillStartAndChockSystem chockSystem;
        [SerializeField] private TyreAndSurfaceSystem tyreSystem;
        [SerializeField] private FuelSystem fuelSystem;
        [SerializeField] private WeatherAndAtmosphereController weatherController;

        [Header("State")]
        [SerializeField] private bool showPanel = false;

        private Rect _windowRect = new Rect(20, 70, 310, 480);
        private Vector2 _scrollPos;

        private void Awake()
        {
            FindSystems();
        }

        private void FindSystems()
        {
            if (car == null) car = FindAnyObjectByType<CarController>();
            if (thermalSystem == null && car != null) thermalSystem = car.GetComponent<VehicleThermalSystem>();
            if (chockSystem == null && car != null) chockSystem = car.GetComponent<HillStartAndChockSystem>();
            if (tyreSystem == null && car != null) tyreSystem = car.GetComponent<TyreAndSurfaceSystem>();
            if (fuelSystem == null && car != null) fuelSystem = car.GetComponent<FuelSystem>();
            if (weatherController == null) weatherController = FindAnyObjectByType<WeatherAndAtmosphereController>();
        }

        public void BindCar(CarController newCar)
        {
            car = newCar;
            thermalSystem = newCar != null ? newCar.GetComponent<VehicleThermalSystem>() : null;
            chockSystem = newCar != null ? newCar.GetComponent<HillStartAndChockSystem>() : null;
            tyreSystem = newCar != null ? newCar.GetComponent<TyreAndSurfaceSystem>() : null;
            fuelSystem = newCar != null ? newCar.GetComponent<FuelSystem>() : null;
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.backquoteKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame))
            {
                showPanel = !showPanel;
            }
#endif
        }

        private void OnGUI()
        {
            // Small toggle button always visible in the upper-left (below Menu button)
            GUI.skin.button.fontSize = 12;
            if (GUI.Button(new Rect(10, 115, 68, 28), showPanel ? "HIDE DBG" : "DEBUG"))
            {
                showPanel = !showPanel;
                if (showPanel) FindSystems();
            }

            if (!showPanel) return;

            GUI.backgroundColor = new Color(0.12f, 0.14f, 0.18f, 0.94f);
            _windowRect = GUI.Window(9999, _windowRect, DrawWindowContents, "HIMALAYAN DEV CHEATS");
        }

        private void DrawWindowContents(int windowId)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Space(4);

            // CarSpec Status (Task 0.1)
            if (car != null && car.Spec != null)
            {
                int gearCount = car.Spec.gearRatios != null ? car.Spec.gearRatios.Length : 0;
                GUI.color = Color.green;
                GUILayout.Label($"Spec: {car.Spec.carId} OK (mass {car.Spec.massKg:F0}, {gearCount} gears)");
                GUI.color = Color.white;
            }
            else
            {
                GUI.color = Color.red;
                GUILayout.Label("Spec: MISSING (using defaults)");
                GUI.color = Color.white;
            }
            if (GUILayout.Button("Log Spec Status [HD/Spec]"))
            {
                VehicleCatalog.PreloadAllCarSpecs();
                if (car != null && car.Spec != null)
                {
                    int gearCount = car.Spec.gearRatios != null ? car.Spec.gearRatios.Length : 0;
                    Debug.Log($"[HD/Spec] Active Spec: {car.Spec.carId} OK (mass={car.Spec.massKg:F0}, torque={car.Spec.maxMotorTorque:F0}, gears={gearCount})");
                }
                else
                {
                    Debug.LogWarning("[HD/Spec] Active Spec: MISSING");
                }
            }

            if (GUILayout.Button("Grip Probe [HD/Grip]") && car != null)
            {
                string[] wNames = { "FL", "FR", "RL", "RR" };
                var sb = new System.Text.StringBuilder("[HD/Grip] ");
                for (int w = 0; w < 4; w++)
                {
                    float surf = car.GetGripMultiplier(w, GripSource.Surface);
                    float tyre = car.GetGripMultiplier(w, GripSource.Tyre);
                    float haz = car.GetGripMultiplier(w, GripSource.Hazard);
                    float wea = car.GetGripMultiplier(w, GripSource.Weather);
                    float dmg = car.GetGripMultiplier(w, GripSource.Damage);
                    float fin = car.GetFinalWheelGrip(w);
                    sb.Append($"{wNames[w]}=({surf:F2}*{tyre:F2}*{haz:F2}*{wea:F2}*{dmg:F2}->final {fin:F2}, stiff {car.ForwardGripStiffness * fin:F2}) ");
                }
                Debug.Log(sb.ToString());
            }

            if (GUILayout.Button("Parity Probe [HD/Parity]"))
            {
                ParityProbe.LogParitySnapshot();
            }

            if (GUILayout.Button(DriveDiagnostics.ShowOverlay ? "Hide Diagnostics [HD/Diag]" : "Show Diagnostics [HD/Diag]"))
            {
                DriveDiagnostics.ShowOverlay = !DriveDiagnostics.ShowOverlay;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            GUILayout.Space(6);
            GUILayout.Label("--- CLEAN ROAD TEST MODE (PART A) ---");
            if (GUILayout.Button($"CleanRoad MASTER: {(GameplayTestMode.CleanRoad ? "ON" : "OFF")}"))
                GameplayTestMode.CleanRoad = !GameplayTestMode.CleanRoad;
            if (GUILayout.Button($"1. Roadblocks/Boulders: {(GameplayTestMode.HideRoadblocks ? "HIDDEN" : "SHOWN")}"))
                GameplayTestMode.HideRoadblocks = !GameplayTestMode.HideRoadblocks;
            if (GUILayout.Button($"2. Mud/Broken Hazards: {(GameplayTestMode.DisableHazards ? "OFF" : "ON")}"))
                GameplayTestMode.DisableHazards = !GameplayTestMode.DisableHazards;
            if (GUILayout.Button($"3. Livestock: {(GameplayTestMode.HideLivestock ? "HIDDEN" : "SHOWN")}"))
                GameplayTestMode.HideLivestock = !GameplayTestMode.HideLivestock;
            if (GUILayout.Button($"4. AI Traffic: {(GameplayTestMode.DisableTraffic ? "OFF" : "ON")}"))
                GameplayTestMode.DisableTraffic = !GameplayTestMode.DisableTraffic;
            if (GUILayout.Button($"5. Barrier Colliders: {(GameplayTestMode.DisableBarrierColliders ? "OFF" : "ON")}"))
                GameplayTestMode.DisableBarrierColliders = !GameplayTestMode.DisableBarrierColliders;
            if (GUILayout.Button($"6. Water Drag: {(GameplayTestMode.EnableWaterDrag ? "ON" : "OFF")}"))
                GameplayTestMode.EnableWaterDrag = !GameplayTestMode.EnableWaterDrag;

            GUILayout.Space(4);
            if (GUILayout.Button($"Limiter Pills: {(StuckProbe.ShowLimiterPills ? "ON" : "OFF")}"))
                StuckProbe.ShowLimiterPills = !StuckProbe.ShowLimiterPills;
            if (GUILayout.Button("Run Route Bot [HD/Stuck]"))
                StuckProbe.Instance?.StartRouteBot(60f, 45f);

            GUILayout.Space(4);
            float curLock = GameSettings.WheelMaxAngle;
            if (GUILayout.Button($"Wheel Lock: {curLock:F0} deg (270/360/450/540)"))
            {
                float next = curLock < 300f ? 360f : (curLock < 400f ? 450f : (curLock < 500f ? 540f : 270f));
                var wheel = FindAnyObjectByType<TouchSteeringWheel>();
                if (wheel != null) wheel.SetMaxWheelAngle(next);
                else GameSettings.WheelMaxAngle = next;
                Debug.Log($"[HD/Input] WheelMaxAngle={next:F0} deg ({next * 2f:F0} lock-to-lock)");
            }
#endif

            // Readouts
            if (thermalSystem != null)
            {
                float avgBrake = thermalSystem.AverageBrakeTempC;
                float fadeMult = thermalSystem.BrakeFadeMultiplier;
                float engTemp = thermalSystem.EngineTemperatureC;

                GUI.color = avgBrake > 250f ? Color.red : (avgBrake > 180f ? Color.yellow : Color.white);
                GUILayout.Label($"Brakes: {avgBrake:F0}°C (Fade: {fadeMult * 100f:F0}%)");

                GUI.color = engTemp > 115f ? Color.red : (engTemp > 105f ? Color.yellow : Color.white);
                GUILayout.Label($"Engine: {engTemp:F0}°C (Power: {thermalSystem.EnginePowerMultiplier * 100f:F0}%)");
                GUI.color = Color.white;
            }

            if (tyreSystem != null)
            {
                GUILayout.Label($"Tyres: F {tyreSystem.FrontPressurePsi:F0} / R {tyreSystem.RearPressurePsi:F0} PSI | Chains: {(tyreSystem.ChainsEquipped ? "ON" : "OFF")}");
            }

            if (chockSystem != null)
            {
                GUILayout.Label($"Chock: {(chockSystem.IsChockPlaced ? "PLACED" : "NONE")} | Hill-Start: {(chockSystem.HillStartEnabled ? "ON" : "OFF")}");
            }

            GUILayout.Space(6);
            GUILayout.Label("--- STAGE A1: THERMAL ACTIONS ---");

            if (GUILayout.Button("🔥 Heat Brakes (+120°C)"))
            {
                thermalSystem?.DebugHeatBrakes(120f);
            }

            if (GUILayout.Button("🔥 Heat Engine (+30°C)"))
            {
                thermalSystem?.DebugHeatEngine(30f);
            }

            if (GUILayout.Button("❄️ Cool Down All (Reset)"))
            {
                thermalSystem?.DebugCoolDownAll();
            }

            GUILayout.Space(6);
            GUILayout.Label("--- STAGE A2: CHOCK & HILL-START ---");

            if (GUILayout.Button(chockSystem != null && chockSystem.IsChockPlaced ? "🪨 Remove Chock (पत्थर हटाएं)" : "🪨 Place Chock (पत्थर लगाएं)"))
            {
                chockSystem?.ToggleChock();
            }

            if (GUILayout.Button(chockSystem != null && chockSystem.HillStartEnabled ? "Hill-Start: Turn OFF" : "Hill-Start: Turn ON"))
            {
                if (chockSystem != null) chockSystem.HillStartEnabled = !chockSystem.HillStartEnabled;
            }

            GUILayout.Space(6);
            GUILayout.Label("--- STAGE A3: TYRES & CHAINS ---");

            if (GUILayout.Button(tyreSystem != null && tyreSystem.ChainsEquipped ? "⛓️ Remove Snow Chains" : "⛓️ Equip Snow Chains"))
            {
                tyreSystem?.ToggleChains();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Low PSI (20)")) tyreSystem?.SetTyrePressure(20f, 20f);
            if (GUILayout.Button("Std PSI (32)")) tyreSystem?.SetTyrePressure(32f, 32f);
            if (GUILayout.Button("High PSI (38)")) tyreSystem?.SetTyrePressure(38f, 38f);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("--- GENERAL & ENVIRONMENT ---");

            if (GUILayout.Button("🌐 Toggle Language (EN / HI)"))
            {
                LocalizationManager.ToggleLanguage();
            }

            if (GUILayout.Button("⛽ Refuel (100%)"))
            {
                fuelSystem?.Refuel(1f);
            }

            if (GUILayout.Button("⛅ Cycle Weather"))
            {
                if (weatherController != null)
                {
                    int next = ((int)weatherController.CurrentWeather + 1) % 6;
                    weatherController.ApplyWeather((HimalayanWeatherPreset)next);
                }
            }

            GUILayout.Space(6);
            GUILayout.Label("--- STAGE B HOOKS (TESTING) ---");

            if (GUILayout.Button("⚠️ Test Puncture Event"))
            {
                CarEvents.FireTyrePunctured(0);
            }

            if (GUILayout.Button("💥 Test Breakdown Event"))
            {
                CarEvents.FireVehicleBreakdown("Simulated Breakdown");
            }

            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }
#else
        public void BindCar(CarController newCar) { }
#endif
    }
}
