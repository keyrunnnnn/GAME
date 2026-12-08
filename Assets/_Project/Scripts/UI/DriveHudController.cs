using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Zero-GC driving HUD: updates text/bars only when values change, and drives the collapsible
    /// Settings Drawer (Wheel/Tilt, Sensitivity Slider, 4H/4L Low-Range, Lights, Weather, Map, Main Menu).
    /// </summary>
    public class DriveHudController : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private CarController car;
        [SerializeField] private FuelSystem fuelSystem;
        [SerializeField] private CarLightsController carLights;
        [SerializeField] private InputSystem.CarInputProvider inputProvider;
        [SerializeField] private CameraManager cameraManager;
        [SerializeField] private WeatherAndAtmosphereController weatherController;
        [SerializeField] private RouteProgressManager routeProgress;

        [Header("Telemetry Readouts")]
        [SerializeField] private TextMeshProUGUI speedText;
        [SerializeField] private TextMeshProUGUI gearText;
        [SerializeField] private TextMeshProUGUI progressTimerText;
        [SerializeField] private Image progressFillBar;
        [SerializeField] private TextMeshProUGUI bannerText;
        [SerializeField] private Image fuelFillBar;
        [SerializeField] private TextMeshProUGUI fuelText;

        [Header("Off-Road Inclinometer & Curve Warning")]
        [SerializeField] private TextMeshProUGUI inclinometerText;
        [SerializeField] private GameObject curveWarningRoot;
        [SerializeField] private TextMeshProUGUI curveWarningText;

        [Header("Realistic Mountain Drivetrain HUD (Phase 4)")]
        [SerializeField] private Image rpmFillBar;
        [SerializeField] private TextMeshProUGUI rpmText;
        [SerializeField] private Button mode4WdButton;
        [SerializeField] private TextMeshProUGUI mode4WdLabel;
        [SerializeField] private Button diffLockButton;
        [SerializeField] private TextMeshProUGUI diffLockLabel;
        [SerializeField] private Button hdcButton;
        [SerializeField] private TextMeshProUGUI hdcLabel;

        [Header("Phase 6: River Crossing & Water Wading HUD")]
        [SerializeField] private WaterWadingHandler waterWading;
        [SerializeField] private GameObject waterWadingRoot;
        [SerializeField] private TextMeshProUGUI waterWadingText;

        [Header("Stage A: Vehicle Systems HUD")]
        [SerializeField] private VehicleThermalSystem thermalSystem;
        [SerializeField] private HillStartAndChockSystem chockSystem;
        [SerializeField] private TyreAndSurfaceSystem tyreSystem;
        [SerializeField] private VehicleSetupPanel setupPanel;
        [SerializeField] private Button setupButton;
        [SerializeField] private TextMeshProUGUI thermalReadoutText;
        [SerializeField] private Image brakeWarningIcon;

        [Header("Primary Driving HUD Buttons")]
        [SerializeField] private Button resetButton;
        [SerializeField] private Button cameraButton;
        [SerializeField] private TextMeshProUGUI cameraLabel;
        [SerializeField] private Button menuButton;
        [SerializeField] private GameObject settingsDrawerRoot;

        [Header("Settings Drawer Controls")]
        [SerializeField] private Button closeDrawerButton;
        [SerializeField] private Button steerModeButton;
        [SerializeField] private TextMeshProUGUI steerModeLabel;
        [SerializeField] private Button steerSideButton;
        [SerializeField] private TextMeshProUGUI steerSideLabel;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TextMeshProUGUI sensitivityValueLabel;
        [SerializeField] private Button lowRangeButton;
        [SerializeField] private TextMeshProUGUI lowRangeLabel;
        [SerializeField] private Button lightsButton;
        [SerializeField] private TextMeshProUGUI lightsLabel;
        [SerializeField] private Button weatherButton;
        [SerializeField] private TextMeshProUGUI weatherLabel;
        [SerializeField] private Button mapButton;
        [SerializeField] private TextMeshProUGUI mapLabel;
        [SerializeField] private Button audioButton;
        [SerializeField] private TextMeshProUGUI audioLabel;
        [SerializeField] private Button qualityButton;
        [SerializeField] private TextMeshProUGUI qualityLabel;
        [SerializeField] private QualityPresetController qualityController;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private GameObject steeringWheelGraphicRoot;

        [Header("Summit Finish Modal")]
        [SerializeField] private GameObject summitModalRoot;
        [SerializeField] private TextMeshProUGUI summitSummaryText;
        [SerializeField] private Button summitReplayButton;
        [SerializeField] private Button summitNextMapButton;
        [SerializeField] private Button summitMenuButton;

        private const string AudioMutePrefKey = "HillDrive_AudioMuted";
        private float _bannerHideTime;
        private int _lastSpeedInt = -1;
        private string _lastGear = "";
        private int _lastPct = -1;
        private int _lastSec = -1;
        private int _lastFuelPct = -1;
        private bool _lowFuelWarned;
        private bool _emptyFuelWarned;
        private bool _audioMuted;

        public void BindTarget(CarController newCar)
        {
            car = newCar;
            fuelSystem = newCar != null ? newCar.GetComponent<FuelSystem>() : null;
            carLights = newCar != null ? newCar.GetComponent<CarLightsController>() : null;
            waterWading = newCar != null ? newCar.GetComponent<WaterWadingHandler>() : null;
            thermalSystem = newCar != null ? newCar.GetComponent<VehicleThermalSystem>() : null;
            chockSystem = newCar != null ? newCar.GetComponent<HillStartAndChockSystem>() : null;
            tyreSystem = newCar != null ? newCar.GetComponent<TyreAndSurfaceSystem>() : null;
            if (setupPanel != null) setupPanel.BindCar(newCar);
            var miniMap = GetComponent<MountainMiniMapUI>();
            if (miniMap != null) miniMap.BindCar(newCar);
            var revAssist = GetComponent<ReverseAssistUI>();
            if (revAssist != null) revAssist.BindCar(newCar);

            _lastSpeedInt = -1;
            _lastGear = "";
            _lastFuelPct = -1;
            _lowFuelWarned = false;
            _emptyFuelWarned = false;
            RefreshModeLabels();
        }

        private void OnEnable()
        {
            CarEvents.OnUseLowerGearHint += HandleLowerGearHint;
            CarEvents.OnEngineOverheatWarning += HandleEngineOverheatWarning;
            CarEvents.OnEngineOverheatShutdown += HandleEngineShutdown;
            CarEvents.OnChockPromptChanged += HandleChockPrompt;
        }

        private void OnDisable()
        {
            CarEvents.OnUseLowerGearHint -= HandleLowerGearHint;
            CarEvents.OnEngineOverheatWarning -= HandleEngineOverheatWarning;
            CarEvents.OnEngineOverheatShutdown -= HandleEngineShutdown;
            CarEvents.OnChockPromptChanged -= HandleChockPrompt;
        }

        private void HandleLowerGearHint(bool show)
        {
            if (show) ShowBanner(HillDrive.Core.LocalizationManager.Get("HINT_LOWER_GEAR"), 3.5f);
        }

        private void HandleEngineOverheatWarning()
        {
            ShowBanner(HillDrive.Core.LocalizationManager.Get("WARN_ENGINE_HEAT"), 3.5f);
        }

        private void HandleEngineShutdown()
        {
            ShowBanner(HillDrive.Core.LocalizationManager.Get("WARN_ENGINE_SHUTDOWN"), 5.0f);
        }

        private void HandleChockPrompt(bool shouldPrompt)
        {
            if (shouldPrompt) ShowBanner(HillDrive.Core.LocalizationManager.Get("PROMPT_STOPPED_SLOPE"), 3.0f);
        }

        private void Awake()
        {
            EnsureProgressBarUi();

            if (thermalSystem == null && car != null) thermalSystem = car.GetComponent<VehicleThermalSystem>();
            if (chockSystem == null && car != null) chockSystem = car.GetComponent<HillStartAndChockSystem>();
            if (tyreSystem == null && car != null) tyreSystem = car.GetComponent<TyreAndSurfaceSystem>();
            if (setupPanel == null) setupPanel = FindAnyObjectByType<VehicleSetupPanel>();

            if (setupButton != null && setupPanel != null)
                setupButton.onClick.AddListener(setupPanel.TogglePanel);

            if (resetButton != null && inputProvider != null)
                resetButton.onClick.AddListener(inputProvider.TriggerCarReset);

            if (cameraButton != null && cameraManager != null)
                cameraButton.onClick.AddListener(() => { cameraManager.CycleCamera(); RefreshModeLabels(); });

            if (menuButton != null)
                menuButton.onClick.AddListener(ToggleDrawer);

            if (closeDrawerButton != null)
                closeDrawerButton.onClick.AddListener(() => SetDrawerOpen(false));

            if (steerModeButton != null && inputProvider != null)
                steerModeButton.onClick.AddListener(OnToggleSteerMode);

            if (steerSideButton != null)
            {
                steerSideButton.onClick.AddListener(() =>
                {
                    int curSide = PlayerPrefs.GetInt(InputSystem.CarInputProvider.SteerSidePrefKey, 0);
                    int newSide = curSide == 0 ? 1 : 0;
                    PlayerPrefs.SetInt(InputSystem.CarInputProvider.SteerSidePrefKey, newSide);
                    HillDrive.Core.GameSettings.MarkDirty();
                    if (inputProvider != null) inputProvider.ApplySteeringSideLayout();
                    RefreshModeLabels();
                });
            }

            // Phase 5: Hide 2WD/4WD/4H/4L/DiffLock/HDC UI (all cars use permanent AWD)
            if (lowRangeButton != null) lowRangeButton.gameObject.SetActive(false);
            if (mode4WdButton != null) mode4WdButton.gameObject.SetActive(false);
            if (diffLockButton != null) diffLockButton.gameObject.SetActive(false);
            if (hdcButton != null) hdcButton.gameObject.SetActive(false);

            if (sensitivitySlider != null && inputProvider != null)
            {
                sensitivitySlider.minValue = 0.5f;
                sensitivitySlider.maxValue = 1.8f;
                sensitivitySlider.value = inputProvider.SensitivityMultiplier;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
                UpdateSensitivityLabel(sensitivitySlider.value);
            }

            if (lightsButton != null && carLights != null)
                lightsButton.onClick.AddListener(() => { carLights.ToggleHeadlights(); RefreshModeLabels(); });

            if (weatherButton != null && weatherController != null)
                weatherButton.onClick.AddListener(() => { weatherController.CycleWeather(); RefreshModeLabels(); });

            if (mapButton != null)
                mapButton.onClick.AddListener(SwitchMap);

            if (audioButton != null)
                audioButton.onClick.AddListener(ToggleAudioMute);

            if (qualityController == null)
                qualityController = FindAnyObjectByType<QualityPresetController>();

            if (qualityButton != null && qualityController != null)
                qualityButton.onClick.AddListener(() => { qualityController.CycleQuality(); RefreshModeLabels(); });

            EnsureInGameOncomingTrafficToggle();

            // Attach lightweight pro driving aids (Route Radar + Reverse Assist) across all 5 maps
            if (GetComponent<MountainMiniMapUI>() == null) gameObject.AddComponent<MountainMiniMapUI>();
            if (GetComponent<ReverseAssistUI>() == null) gameObject.AddComponent<ReverseAssistUI>();

            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); });

            if (summitReplayButton != null)
                summitReplayButton.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); });
            if (summitNextMapButton != null)
                summitNextMapButton.onClick.AddListener(SwitchMap);
            if (summitMenuButton != null)
                summitMenuButton.onClick.AddListener(() => { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); });

            if (routeProgress != null)
            {
                routeProgress.OnCheckpointReached += HandleCheckpoint;
                routeProgress.OnSummitCompleted += HandleSummit;
                routeProgress.OnAutoRespawned += () => ShowBanner("RECOVERED TO CHECKPOINT", 2.2f);
            }

            RoadHazardZone.OnAnyHazardEntered += HandleHazardEntered;
            HillDrive.Gameplay.Traffic.KinematicTrafficAgent.OnTrafficAlert += HandleTrafficAlert;
            if (HillDrive.Progression.MissionManager.Instance != null)
                HillDrive.Progression.MissionManager.Instance.OnMissionCompleted += HandleMissionCompleted;

            _audioMuted = PlayerPrefs.GetInt(AudioMutePrefKey, 0) == 1;
            AudioListener.volume = _audioMuted ? 0f : 1f;

            if (summitModalRoot != null) summitModalRoot.SetActive(false);
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            SetDrawerOpen(false);
            RefreshModeLabels();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (routeProgress != null)
            {
                routeProgress.OnCheckpointReached -= HandleCheckpoint;
                routeProgress.OnSummitCompleted -= HandleSummit;
            }
            RoadHazardZone.OnAnyHazardEntered -= HandleHazardEntered;
            HillDrive.Gameplay.Traffic.KinematicTrafficAgent.OnTrafficAlert -= HandleTrafficAlert;
            if (HillDrive.Progression.MissionManager.Instance != null)
                HillDrive.Progression.MissionManager.Instance.OnMissionCompleted -= HandleMissionCompleted;
        }

        private void HandleTrafficAlert(HillDrive.Gameplay.Traffic.KinematicTrafficAgent agent, string message)
        {
            ShowBanner(message, 3.0f);
        }

        private void Update()
        {
            if (car != null)
            {
                int spd = Mathf.RoundToInt(car.SpeedKmh);
                if (spd != _lastSpeedInt && speedText != null)
                {
                    _lastSpeedInt = spd;
                    speedText.text = spd.ToString();
                }

                string g = car.CurrentGearDisplay;
                if (g != _lastGear && gearText != null)
                {
                    _lastGear = g;
                    gearText.text = g;
                }

                if (rpmFillBar != null)
                {
                    float normRpm = car.NormalizedRpm;
                    rpmFillBar.fillAmount = normRpm;
                    if (normRpm > 0.85f) rpmFillBar.color = new Color(1f, 0.22f, 0.18f, 0.95f);
                    else if (normRpm > 0.62f) rpmFillBar.color = new Color(1f, 0.78f, 0.18f, 0.95f);
                    else rpmFillBar.color = new Color(0.22f, 0.85f, 0.44f, 0.95f);
                }

                if (rpmText != null)
                {
                    rpmText.text = $"{Mathf.RoundToInt(car.CurrentRpm)} RPM";
                }

                if (thermalSystem != null && thermalReadoutText != null)
                {
                    float avgBrake = thermalSystem.AverageBrakeTempC;
                    float engTemp = thermalSystem.EngineTemperatureC;
                    string brakeWarn = avgBrake > 230f ? " [BRAKE HOT!]" : "";
                    string engWarn = engTemp > 115f ? " [ENGINE HOT!]" : "";
                    thermalReadoutText.text = $"DISC {avgBrake:F0}°C{brakeWarn} | COOLANT {engTemp:F0}°C{engWarn}";
                    if (avgBrake > 230f || engTemp > 115f)
                        thermalReadoutText.color = new Color(1f, 0.28f, 0.25f);
                    else
                        thermalReadoutText.color = new Color(0.9f, 0.9f, 0.9f, 0.85f);
                }
            }

            if (routeProgress != null)
            {
                if (progressFillBar != null)
                {
                    progressFillBar.fillAmount = routeProgress.Progress01;
                }

                if (progressTimerText != null)
                {
                    int pct = Mathf.RoundToInt(routeProgress.Progress01 * 100f);
                    int totalSec = Mathf.FloorToInt(routeProgress.ElapsedSeconds);
                    if (pct != _lastPct || totalSec != _lastSec)
                    {
                        _lastPct = pct;
                        _lastSec = totalSec;
                        int mins = totalSec / 60;
                        int secs = totalSec % 60;
                        float kmDone = routeProgress.DistanceCoveredMeters / 1000f;
                        float kmTotal = routeProgress.TotalRouteMeters / 1000f;
                        string bestStr = "";
                        if (routeProgress.BestTimeSeconds > 0.1f)
                        {
                            int bMins = Mathf.FloorToInt(routeProgress.BestTimeSeconds) / 60;
                            int bSecs = Mathf.FloorToInt(routeProgress.BestTimeSeconds) % 60;
                            bestStr = $"  |  BEST: {bMins:00}:{bSecs:00}";
                        }
                        progressTimerText.text = $"{kmDone:F1}/{kmTotal:F1} km ({pct}%)  |  {mins:00}:{secs:00}{bestStr}";
                    }
                }
            }

            if (fuelSystem != null)
            {
                int fuelPct = Mathf.RoundToInt(fuelSystem.Fuel01 * 100f);
                if (fuelPct != _lastFuelPct)
                {
                    _lastFuelPct = fuelPct;
                    if (fuelFillBar != null) fuelFillBar.fillAmount = fuelSystem.Fuel01;
                    if (fuelText != null) fuelText.text = fuelPct <= 0 ? "EMPTY!" : $"FUEL {fuelPct}%";

                    if (fuelPct <= 0 && !_emptyFuelWarned)
                    {
                        _emptyFuelWarned = true;
                        ShowBanner("OUT OF FUEL! RESET FOR RESERVE", 4.0f);
                    }
                    else if (fuelPct <= 15 && fuelPct > 0 && !_lowFuelWarned)
                    {
                        _lowFuelWarned = true;
                        ShowBanner("LOW FUEL! COLLECT ROADSIDE JERRYCAN", 3.2f);
                    }
                    else if (fuelPct > 20)
                    {
                        _lowFuelWarned = false;
                        _emptyFuelWarned = false;
                    }
                }
            }

            if (bannerText != null && bannerText.gameObject.activeSelf && Time.unscaledTime > _bannerHideTime)
            {
                bannerText.gameObject.SetActive(false);
            }

            if (car != null && inclinometerText != null)
            {
                float slope = car.RealisticDrivetrain
                    ? Mathf.Round(car.PitchAngle)
                    : Mathf.Round(Mathf.Asin(Mathf.Clamp(car.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg);

                float rollAngle = car.RealisticDrivetrain
                    ? Mathf.Round(car.RollAngle)
                    : Mathf.Round(Mathf.Asin(Mathf.Clamp(car.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg);

                float grade = car.RealisticDrivetrain
                    ? Mathf.Round(car.GradePercent)
                    : Mathf.Round(Mathf.Tan(slope * Mathf.Deg2Rad) * 100f);

                string statusTag = "";
                if (car.RealisticDrivetrain)
                {
                    if (car.IsHdcBraking) statusTag = " [HDC BRAKE]";
                    else if (car.IsEngineBraking) statusTag = " [ENG BRAKE]";
                    else if (car.EngineStrain > 0.35f) statusTag = $" [STRAIN {Mathf.RoundToInt(car.EngineStrain * 100f)}%]";
                }

                int alt = Mathf.RoundToInt(car.transform.position.y + 1450f);
                inclinometerText.text = $"ALT {alt}m  |  SLOPE {slope:+0;-0;0}° ({grade:+0;-0;0}%){statusTag}  |  ROLL {rollAngle:+0;-0;0}°";
            }

            if (routeProgress != null && curveWarningRoot != null && curveWarningText != null && car != null)
            {
                var curve = routeProgress.EvaluateUpcomingCurve(80f);
                if (curve.HasSharpCurve && car.SpeedKmh > 10f)
                {
                    if (!curveWarningRoot.activeSelf) curveWarningRoot.SetActive(true);
                    string arrow = curve.IsRightTurn ? ">>>" : "<<<";
                    string type = curve.IsHairpin ? "HAIRPIN" : "SHARP TURN";
                    int dist = Mathf.RoundToInt(curve.DistanceMeters);
                    curveWarningText.text = $"! {dist}m: {type} {arrow}";
                    curveWarningText.color = curve.IsHairpin ? new Color(1f, 0.28f, 0.22f) : new Color(1f, 0.84f, 0.22f);
                }
                else
                {
                    if (curveWarningRoot.activeSelf) curveWarningRoot.SetActive(false);
                }
            }

            if (waterWading != null && waterWading.IsInWaterCrossing)
            {
                if (waterWadingRoot != null && !waterWadingRoot.activeSelf) waterWadingRoot.SetActive(true);
                if (waterWadingText != null)
                {
                    if (waterWading.IsEngineFlooded)
                    {
                        waterWadingText.text = "! ENGINE FLOODED / STALLED (WATER > 0.60m)";
                        waterWadingText.color = new Color(1f, 0.22f, 0.22f);
                    }
                    else
                    {
                        float depth = waterWading.CurrentMaxWaterDepth;
                        float maxD = waterWading.wadeDepthThreshold;
                        waterWadingText.text = $"RIVER WADING: {depth:F2}m / {maxD:F2}m  |  GO SLOW";
                        waterWadingText.color = depth > (maxD * 0.8f) ? new Color(1f, 0.75f, 0.15f) : new Color(0.35f, 0.85f, 1f);
                    }
                }
            }
            else if (waterWadingRoot != null && waterWadingRoot.activeSelf)
            {
                waterWadingRoot.SetActive(false);
            }
        }

        public void NotifyExternalModeChanged()
        {
            RefreshModeLabels();
        }

        private void ToggleDrawer()
        {
            if (settingsDrawerRoot == null) return;
            SetDrawerOpen(!settingsDrawerRoot.activeSelf);
            RefreshModeLabels();
        }

        private void SetDrawerOpen(bool open)
        {
            if (settingsDrawerRoot != null) settingsDrawerRoot.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
        }

        private void ToggleAudioMute()
        {
            _audioMuted = !_audioMuted;
            AudioListener.volume = _audioMuted ? 0f : 1f;
            PlayerPrefs.SetInt(AudioMutePrefKey, _audioMuted ? 1 : 0);
            HillDrive.Core.GameSettings.MarkDirty();
            RefreshModeLabels();
        }

        private void OnSensitivityChanged(float value)
        {
            if (inputProvider != null) inputProvider.SetSensitivityMultiplier(value);
            UpdateSensitivityLabel(value);
        }

        private void UpdateSensitivityLabel(float value)
        {
            if (sensitivityValueLabel != null)
                sensitivityValueLabel.text = $"STEER SENS: {value:F1}x";
        }

        public void CycleWheelLockAngle()
        {
            float cur = HillDrive.Core.GameSettings.WheelMaxAngle;
            float next = cur < 300f ? 360f : (cur < 400f ? 450f : (cur < 500f ? 540f : 270f));
            var wheel = FindAnyObjectByType<TouchSteeringWheel>();
            if (wheel != null) wheel.SetMaxWheelAngle(next);
            else HillDrive.Core.GameSettings.WheelMaxAngle = next;
            RefreshModeLabels();
        }

        private void OnToggleSteerMode()
        {
            if (inputProvider == null) return;
            inputProvider.ToggleSteeringMode();
            RefreshModeLabels();
        }

        private void RefreshModeLabels()
        {
            if (inputProvider != null)
            {
                if (steerModeLabel != null)
                {
                    steerModeLabel.text = inputProvider.CurrentSteerMode == InputSystem.SteeringControlMode.Wheel
                        ? $"STEER: WHEEL ({HillDrive.Core.GameSettings.WheelMaxAngle:F0}°)"
                        : $"STEER: {inputProvider.SteerModeName}";
                }
                inputProvider.UpdateControlVisuals();
            }

            if (steerSideLabel != null)
            {
                int side = PlayerPrefs.GetInt(InputSystem.CarInputProvider.SteerSidePrefKey, 0);
                steerSideLabel.text = side == 0 ? "STEERING: RIGHT" : "STEERING: LEFT";
            }

            if (car != null && lowRangeLabel != null)
                lowRangeLabel.text = car.IsLowRange ? "4x4 MODE: 4L (CRAWL)" : "4x4 MODE: 4H (HIGH)";

            if (car != null)
            {
                if (mode4WdLabel != null)
                {
                    switch (car.Current4WDMode)
                    {
                        case DriveMode4WD.TwoWheelDriveHigh:
                            mode4WdLabel.text = "2H (RWD)";
                            break;
                        case DriveMode4WD.FourWheelDriveHigh:
                            mode4WdLabel.text = "4H (AWD)";
                            break;
                        case DriveMode4WD.FourWheelDriveLow:
                            mode4WdLabel.text = "4L (CRAWL)";
                            break;
                    }
                }

                if (diffLockLabel != null)
                {
                    diffLockLabel.text = car.IsDiffLocked ? "DIFF: LOCK" : "DIFF: OPEN";
                    diffLockLabel.color = car.IsDiffLocked ? new Color(1f, 0.42f, 0.22f) : Color.white;
                }

                if (hdcLabel != null)
                {
                    hdcLabel.text = car.IsHdcActive ? "HDC: ON" : "HDC: OFF";
                    hdcLabel.color = car.IsHdcActive ? new Color(0.32f, 0.90f, 1f) : Color.white;
                }
            }

            if (cameraManager != null && cameraLabel != null)
                cameraLabel.text = $"CAM: {cameraManager.CurrentModeName}";

            if (carLights != null && lightsLabel != null)
                lightsLabel.text = carLights.HeadlightsOn ? "LIGHTS: ON" : "LIGHTS: OFF";

            if (weatherController != null && weatherLabel != null)
                weatherLabel.text = $"WEATHER: {weatherController.CurrentWeatherDisplay}";

            if (mapLabel != null)
            {
                string activeName = SceneManager.GetActiveScene().name;
                if (activeName == "HillDrive") mapLabel.text = "SWITCH MAP: NAINITAL";
                else if (activeName == "HaldwaniNainital") mapLabel.text = "SWITCH MAP: UTTARAKHAND";
                else if (activeName == "UttarakhandRoute") mapLabel.text = "SWITCH MAP: DEVPRAYAG";
                else if (activeName == "DevprayagRoute") mapLabel.text = "SWITCH MAP: BUGYAL PASS";
                else mapLabel.text = "SWITCH MAP: FOOTHILLS";
            }

            if (audioLabel != null)
                audioLabel.text = _audioMuted ? "AUDIO: MUTED" : "AUDIO: ON";

            if (qualityController != null && qualityLabel != null)
                qualityLabel.text = $"QUALITY: {qualityController.CurrentPresetDisplay}";
        }

        private static void SwitchMap()
        {
            Time.timeScale = 1f;
            string cur = SceneManager.GetActiveScene().name;
            string next = "HillDrive";
            if (cur == "HillDrive") next = "HaldwaniNainital";
            else if (cur == "HaldwaniNainital") next = "UttarakhandRoute";
            else if (cur == "UttarakhandRoute") next = "DevprayagRoute";
            else if (cur == "DevprayagRoute") next = "JoshimathBugyalRoute";
            else if (cur == "JoshimathBugyalRoute") next = "HillDrive";
            SceneManager.LoadScene(next);
        }

        private void HandleHazardEntered(RoadHazardType hazard)
        {
            string msg = hazard == RoadHazardType.MudSlide
                ? "MUD SLIDE ZONE - REDUCED GRIP"
                : "WATER STREAM CROSSING - SLIPPERY!";
            ShowBanner(msg, 2.4f);
        }

        private void HandleCheckpoint(int current, int total)
        {
            if (current > 0 && current < total)
            if (routeProgress != null && !float.IsNaN(routeProgress.LastCheckpointDeltaSeconds))
            {
                float d = routeProgress.LastCheckpointDeltaSeconds;
                string sign = d <= 0f ? "" : "+";
                ShowBanner($"CHECKPOINT {current}/{total}  ({sign}{d:F1}s PB)", 2.5f);
            }
            else
            {
                ShowBanner($"CHECKPOINT {current}/{total}", 2.2f);
            }
        }

        private void EnsureInGameOncomingTrafficToggle()
        {
            var templateBtn = qualityButton != null ? qualityButton : weatherButton;
            if (templateBtn == null || templateBtn.transform.parent == null) return;
            if (templateBtn.transform.parent.Find("OncomingTrafficHudBtn") != null) return;

            var clone = Instantiate(templateBtn.gameObject, templateBtn.transform.parent);
            clone.name = "OncomingTrafficHudBtn";
            var btn = clone.GetComponent<Button>();
            var lbl = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            void Refresh()
            {
                if (lbl != null)
                    lbl.text = HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled
                        ? "TRAFFIC: ONCOMING ON"
                        : "TRAFFIC: ONCOMING OFF";
            }
            Refresh();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled =
                        !HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled;
                    Refresh();
                    ShowBanner(HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled
                        ? "ONCOMING TRAFFIC ENABLED"
                        : "ONCOMING TRAFFIC DISABLED", 2.0f);
                });
            }
        }

        private void HandleMissionCompleted(HillDrive.Progression.MissionConfigSO mission)
        {
            if (mission == null) return;
            ShowBanner($"MISSION COMPLETE: {mission.title} (+{mission.rewardCoins} COINS)", 4.0f);
        }

        private void HandleSummit(float seconds, bool isNewBest)
        {
            int m = Mathf.FloorToInt(seconds / 60f);
            int s = Mathf.FloorToInt(seconds % 60f);
            string tag = isNewBest ? " (NEW BEST!)" : "";
            ShowBanner($"SUMMIT REACHED! {m:00}:{s:00}{tag}", 6f);

            if (summitModalRoot != null)
            {
                if (summitSummaryText != null)
                {
                    int fuelPct = fuelSystem != null ? Mathf.RoundToInt(fuelSystem.Fuel01 * 100f) : 100;
                    int stars = routeProgress != null ? Mathf.Clamp(routeProgress.LastEarnedStars, 1, 3) : 1;
                    int falls = routeProgress != null ? routeProgress.RespawnCount : 0;
                    int earnedCoins = 100 + stars * 50;
                    int earnedXp = 150 + stars * 50;
                    var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
                    string progLine = prog != null
                        ? $"\nREWARD: +{earnedCoins} COINS  |  +{earnedXp} XP  |  LVL {prog.Level}"
                        : $"\nREWARD: +{earnedCoins} COINS  |  +{earnedXp} XP";
                    string starVisual = new string('*', stars) + new string('-', 3 - stars);
                    summitSummaryText.text = $"STARS: [{starVisual}] ({stars}/3)\nCLIMB TIME: {m:00}:{s:00}{tag}\nFALLS: {falls}  |  FUEL: {fuelPct}%{progLine}";
                }
                summitModalRoot.SetActive(true);
                Time.timeScale = 0f;
            }
        }

        private void ShowBanner(string msg, float duration)
        {
            if (bannerText == null) return;
            bannerText.text = msg;
            bannerText.gameObject.SetActive(true);
            _bannerHideTime = Time.unscaledTime + duration;
        }

        private void EnsureProgressBarUi()
        {
            if (progressFillBar != null) return;
            if (progressTimerText == null) return;

            Transform parent = progressTimerText.transform.parent;
            if (parent == null) return;

            var existingFill = parent.Find("ProgressFill")?.GetComponent<Image>();
            if (existingFill != null)
            {
                progressFillBar = existingFill;
                return;
            }

            var barBgGo = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            barBgGo.transform.SetParent(parent, false);
            var barBgRect = barBgGo.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.04f, 0f);
            barBgRect.anchorMax = new Vector2(0.96f, 0f);
            barBgRect.pivot = new Vector2(0.5f, 0f);
            barBgRect.anchoredPosition = new Vector2(0f, 4f);
            barBgRect.sizeDelta = new Vector2(0f, 6f);
            barBgGo.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.25f, 0.85f);

            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBgRect, false);
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = Vector2.zero;

            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.98f, 0.68f, 0.15f, 0.95f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;

            progressFillBar = fillImg;
        }
    }
}
