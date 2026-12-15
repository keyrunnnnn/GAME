using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.UI;
using HillDrive.Vehicle;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HillDrive.InputSystem
{
    public enum SteeringControlMode
    {
        Wheel = 0,
        Tilt = 1,
        Buttons = 2
    }

    /// <summary>
    /// Combines multi-touch mobile controls (steering wheel, tilt/accelerometer, or left/right arrow buttons
    /// + gas/brake hold buttons) with Editor keyboard testing (WASD / Arrow keys / Space / R / C / L / V) and feeds CarController.
    /// </summary>
    public class CarInputProvider : MonoBehaviour
    {
        [Header("Vehicle & Scene Systems")]
        [SerializeField] private CarController targetCar;
        [SerializeField] private CarLightsController carLights;
        [SerializeField] private CarEffectsController carEffects;
        [SerializeField] private CameraManager cameraManager;
        [SerializeField] private WeatherAndAtmosphereController weatherController;
        [SerializeField] private RouteProgressManager routeProgress;
        [SerializeField] private DriveHudController hudController;

        [Header("Touch Controls")]
        [SerializeField] private TouchSteeringWheel steeringWheel;
        [SerializeField] private HoldButton gasButton;
        [SerializeField] private HoldButton brakeButton;
        [SerializeField] private HoldButton reverseButton;
        [SerializeField] private HoldButton handbrakeButton;
        [SerializeField] private HoldButton hornButton;

        [Header("Control Layout Roots (Steering vs Pedals)")]
        [SerializeField] private RectTransform steeringSideRoot;
        [SerializeField] private RectTransform pedalsSideRoot;

        [Header("Steering Mode (Wheel / Tilt / Buttons)")]
        [SerializeField] private SteeringControlMode steerMode = SteeringControlMode.Wheel;
        [SerializeField] private HoldButton steerLeftButton;
        [SerializeField] private HoldButton steerRightButton;
        [SerializeField] private GameObject arrowButtonsRoot;
        [SerializeField] private GameObject steeringWheelGraphicRoot;
        [SerializeField] private float buttonSteerRate = 4.5f;

        [Header("Tilt / Accelerometer Steering")]
        [SerializeField] private float tiltSensitivity = 1.45f;
        [SerializeField] private float tiltDeadzone = 0.06f;

        public const string SteerSidePrefKey = "HillDrive_SteeringSide"; // 0 = Right (default), 1 = Left
        private const string SteerModePrefKey = "HillDrive_SteeringControlMode";
        private const string TiltPrefKey = "HillDrive_UseTiltSteer";
        private const string SensPrefKey = "HillDrive_SteerSens";
        private float _sensitivityMultiplier = 1f;
        private float _buttonSteerSmooth;
        private float _smoothedSteer;

        public float SensitivityMultiplier => _sensitivityMultiplier;
        public SteeringControlMode CurrentSteerMode => steerMode;
        public string SteerModeName => steerMode == SteeringControlMode.Buttons ? "BUTTONS" : (steerMode == SteeringControlMode.Tilt ? "TILT" : "WHEEL");

        public void BindTarget(CarController newCar)
        {
            targetCar = newCar;
            carLights = newCar != null ? newCar.GetComponent<CarLightsController>() : null;
            carEffects = newCar != null ? newCar.GetComponent<CarEffectsController>() : null;
        }

        private void Start()
        {
            ApplySteeringSideLayout();
            UpdateControlVisuals();
            EnableAccelerometerIfNeeded();
        }

        private void PositionHornOppositeSteering(int steerSide)
        {
            if (hornButton == null) return;
            var rt = hornButton.GetComponent<RectTransform>();
            if (rt == null) return;

            bool steeringOnLeft = steerSide == 1;
            Vector2 anchor = steeringOnLeft ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = steeringOnLeft
                ? new Vector2(-130f, 430f)
                : new Vector2(130f, 430f);
        }

        private void ApplyLeftButtonTransparency()
        {
            const float targetAlpha = 150f / 255f;
            const float fullAlpha = 1f;

            // Non-steering controls: 150/255 alpha (opposite the steering side)
            SetButtonAlpha(hornButton, targetAlpha);
            SetButtonAlpha(gasButton, targetAlpha);
            SetButtonAlpha(brakeButton, targetAlpha);
            SetButtonAlpha(reverseButton, targetAlpha);
            SetButtonAlpha(handbrakeButton, targetAlpha);

            // Keep steering arrow buttons fully visible
            SetButtonAlpha(steerLeftButton, fullAlpha);
            SetButtonAlpha(steerRightButton, fullAlpha);
        }

        private static void SetButtonAlpha(HoldButton btn, float alpha)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img == null) return;
            var c = img.color;
            c.a = alpha;
            img.color = c;
        }

        public void ApplySteeringSideLayout()
        {
            int side = PlayerPrefs.GetInt(SteerSidePrefKey, 0); // 0 = Right, 1 = Left
            PositionHornOppositeSteering(side);
            ApplyLeftButtonTransparency();
            if (steeringSideRoot != null && pedalsSideRoot != null)
            {
                if (side == 0)
                {
                    // Default: Steering on Right, Pedals on Left
                    steeringSideRoot.anchorMin = new Vector2(1f, 0f);
                    steeringSideRoot.anchorMax = new Vector2(1f, 0f);
                    steeringSideRoot.pivot = new Vector2(0.5f, 0.5f);
                    steeringSideRoot.anchoredPosition = new Vector2(-260f, 240f);

                    pedalsSideRoot.anchorMin = new Vector2(0f, 0f);
                    pedalsSideRoot.anchorMax = new Vector2(0f, 0f);
                    pedalsSideRoot.pivot = new Vector2(0.5f, 0.5f);
                    pedalsSideRoot.anchoredPosition = new Vector2(260f, 240f);
                }
                else
                {
                    // Left-hand layout: Steering on Left, Pedals on Right
                    steeringSideRoot.anchorMin = new Vector2(0f, 0f);
                    steeringSideRoot.anchorMax = new Vector2(0f, 0f);
                    steeringSideRoot.pivot = new Vector2(0.5f, 0.5f);
                    steeringSideRoot.anchoredPosition = new Vector2(260f, 240f);

                    pedalsSideRoot.anchorMin = new Vector2(1f, 0f);
                    pedalsSideRoot.anchorMax = new Vector2(1f, 0f);
                    pedalsSideRoot.pivot = new Vector2(0.5f, 0.5f);
                    pedalsSideRoot.anchoredPosition = new Vector2(-260f, 240f);
                }
            }
        }

        public void SetSensitivityMultiplier(float mult)
        {
            _sensitivityMultiplier = Mathf.Clamp(mult, 0.4f, 2.0f);
            PlayerPrefs.SetFloat(SensPrefKey, _sensitivityMultiplier);
            HillDrive.Core.GameSettings.MarkDirty();
            if (steeringWheel != null) steeringWheel.SetSensitivityMultiplier(_sensitivityMultiplier);
        }

        public bool UseTiltSteering
        {
            get => steerMode == SteeringControlMode.Tilt;
            set
            {
                steerMode = value ? SteeringControlMode.Tilt : SteeringControlMode.Wheel;
                UpdateControlVisuals();
            }
        }

        private void Awake()
        {
            if (PlayerPrefs.HasKey(SteerModePrefKey))
            {
                steerMode = (SteeringControlMode)PlayerPrefs.GetInt(SteerModePrefKey, 0);
            }
            else if (PlayerPrefs.GetInt(TiltPrefKey, 0) == 1)
            {
                steerMode = SteeringControlMode.Tilt;
            }
            else
            {
                steerMode = SteeringControlMode.Wheel;
            }

            _sensitivityMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat(SensPrefKey, 0.75f), 0.4f, 1.8f);
            if (steeringWheel != null)
            {
                steeringWheel.SetSensitivityMultiplier(_sensitivityMultiplier);
                steeringWheel.ApplySizeScale(HillDrive.Core.GameSettings.SteeringSize);
            }
            ApplyLeftButtonTransparency();
            UpdateControlVisuals();
        }

        public void ToggleSteeringMode()
        {
            steerMode = (SteeringControlMode)(((int)steerMode + 1) % 3);
            PlayerPrefs.SetInt(SteerModePrefKey, (int)steerMode);
            PlayerPrefs.SetInt(TiltPrefKey, steerMode == SteeringControlMode.Tilt ? 1 : 0);
            HillDrive.Core.GameSettings.MarkDirty();
            UpdateControlVisuals();
            EnableAccelerometerIfNeeded();
        }

        public void UpdateControlVisuals()
        {
            if (steeringWheelGraphicRoot != null)
                steeringWheelGraphicRoot.SetActive(steerMode == SteeringControlMode.Wheel);
            if (arrowButtonsRoot != null)
                arrowButtonsRoot.SetActive(steerMode == SteeringControlMode.Buttons);
        }

        public void TriggerCarReset()
        {
            if (routeProgress != null) routeProgress.RespawnAtLastCheckpoint();
            else if (targetCar != null) targetCar.ResetCar();
        }

        private void Update()
        {
            if (targetCar == null) return;

            float steer = ReadSteerInput();

            // Hold-to-reverse: Gas ALWAYS moves forward; Brake ONLY brakes; Reverse applies negative torque ONLY while held
            bool gasHeld = gasButton != null && gasButton.IsPressed;
            bool wantsReverse = !gasHeld && reverseButton != null && reverseButton.IsPressed;
            bool isMovingForwardFast = targetCar.SpeedKmh > 2.5f && !targetCar.IsReversing;

            targetCar.ReverseButtonHeld = wantsReverse && !isMovingForwardFast;
            targetCar.IsReversing = wantsReverse && !isMovingForwardFast;

            if (reverseButton != null)
            {
                var rImg = reverseButton.GetComponent<UnityEngine.UI.Image>();
                if (rImg != null)
                {
                    if (targetCar.IsReversing)
                        rImg.color = new Color(0.95f, 0.22f, 0.15f, 150f / 255f);
                    else if (isMovingForwardFast)
                        rImg.color = new Color(0.50f, 0.30f, 0.15f, 110f / 255f);
                    else
                        rImg.color = new Color(0.88f, 0.45f, 0.12f, 150f / 255f);
                }
            }

            float throttle = 0f;
            if (gasHeld) throttle = 1f;
            else if (wantsReverse && !isMovingForwardFast) throttle = 1f;

            float brake = (brakeButton != null && brakeButton.IsPressed) || (wantsReverse && isMovingForwardFast) ? 1f : 0f;
            bool handbrake = handbrakeButton != null && handbrakeButton.IsPressed;

            ReadKeyboardOverlay(ref steer, ref throttle, ref brake, ref handbrake, out bool resetKey, out bool camKey, out bool lightKey, out bool weatherKey, out bool hornKey, out bool lowRangeKey);
            if (resetKey) TriggerCarReset();
            if (camKey && cameraManager != null) { cameraManager.CycleCamera(); hudController?.NotifyExternalModeChanged(); }
            if (lightKey && carLights != null) { carLights.ToggleHeadlights(); hudController?.NotifyExternalModeChanged(); }
            if (weatherKey && weatherController != null) { weatherController.CycleWeather(); hudController?.NotifyExternalModeChanged(); }
            if (lowRangeKey) { targetCar.ToggleLowRange(); hudController?.NotifyExternalModeChanged(); }
            if ((hornKey || (hornButton != null && hornButton.IsPressed)) && carEffects != null) carEffects.PlayHorn();

            if (steeringWheel != null)
            {
                steeringWheel.SetVehicleSpeedKmh(targetCar.SpeedKmh);
                if (!steeringWheel.IsHeld && (steerMode != SteeringControlMode.Wheel || Mathf.Abs(steer) > 0.01f))
                {
                    steeringWheel.SetExternalVisualAngle(steer);
                }
            }

            // Continuous progressive steering damping (15 -> 70 km/h, retains 48% authority for hairpins)
            float normalizedSpeed = Mathf.InverseLerp(15f, 70f, Mathf.Abs(targetCar.SpeedKmh));
            float speedDamp = Mathf.SmoothStep(1f, 0.48f, normalizedSpeed);
            float curvedSteer = Mathf.Sign(steer) * Mathf.Lerp(Mathf.Abs(steer), steer * steer, 0.45f);
            float targetSteer = Mathf.Clamp(curvedSteer * speedDamp, -1f, 1f);
            float smoothRate = Mathf.Lerp(7f, 12f, Mathf.Clamp01((_sensitivityMultiplier - 0.4f) / 1.4f));
            _smoothedSteer = Mathf.MoveTowards(_smoothedSteer, targetSteer, Time.deltaTime * smoothRate);

            targetCar.SetInputs(_smoothedSteer, throttle, brake, handbrake);
        }

        private float ReadSteerInput()
        {
            if (steerMode == SteeringControlMode.Tilt)
            {
                float accelX = 0f;
#if ENABLE_INPUT_SYSTEM
                if (Accelerometer.current != null)
                    accelX = Accelerometer.current.acceleration.ReadValue().x;
#endif
                if (Mathf.Abs(accelX) < tiltDeadzone) return 0f;
                float adjusted = accelX - Mathf.Sign(accelX) * tiltDeadzone;
                return Mathf.Clamp(adjusted * tiltSensitivity * _sensitivityMultiplier, -1f, 1f);
            }
            else if (steerMode == SteeringControlMode.Buttons)
            {
                float targetSteer = 0f;
                if (steerLeftButton != null && steerLeftButton.IsPressed) targetSteer -= 1f;
                if (steerRightButton != null && steerRightButton.IsPressed) targetSteer += 1f;

                float speed = buttonSteerRate * _sensitivityMultiplier;
                _buttonSteerSmooth = Mathf.MoveTowards(_buttonSteerSmooth, targetSteer, Time.deltaTime * speed);
                return _buttonSteerSmooth;
            }

            return steeringWheel != null ? steeringWheel.SteerValue : 0f;
        }

        private static void ReadKeyboardOverlay(ref float steer, ref float throttle, ref float brake, ref bool handbrake,
            out bool resetKey, out bool camKey, out bool lightKey, out bool weatherKey, out bool hornKey, out bool lowRangeKey)
        {
            resetKey = false;
            camKey = false;
            lightKey = false;
            weatherKey = false;
            hornKey = false;
            lowRangeKey = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float kbSteer = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbSteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbSteer += 1f;
                if (Mathf.Abs(kbSteer) > 0.01f) steer = kbSteer;

                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) brake = 1f;
                if (kb.spaceKey.isPressed) brake = 1f;
                if (kb.rKey.wasPressedThisFrame) resetKey = true;
                if (kb.cKey.wasPressedThisFrame) camKey = true;
                if (kb.lKey.wasPressedThisFrame) lightKey = true;
                if (kb.vKey.wasPressedThisFrame) weatherKey = true;
                if (kb.hKey.wasPressedThisFrame) hornKey = true;
                return;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            float legacyH = UnityEngine.Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(legacyH) > 0.01f) steer = legacyH;
            float legacyV = UnityEngine.Input.GetAxisRaw("Vertical");
            if (legacyV > 0.05f) throttle = legacyV;
            else if (legacyV < -0.05f) brake = -legacyV;
            if (UnityEngine.Input.GetKey(KeyCode.Space)) brake = 1f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) resetKey = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.C)) camKey = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.L)) lightKey = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.V)) weatherKey = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.H)) hornKey = true;
#endif
        }

        private void EnableAccelerometerIfNeeded()
        {
#if ENABLE_INPUT_SYSTEM
            if (UseTiltSteering && Accelerometer.current != null && !Accelerometer.current.enabled)
            {
                UnityEngine.InputSystem.InputSystem.EnableDevice(Accelerometer.current);
            }
#endif
        }
    }
}
