using System;
using HillDrive.Core;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Stage A3: Vehicle Setup Panel.
    /// Allows the player to configure tyre pressure (front/rear PSI), attach/remove snow chains,
    /// toggle hill-start assist, adjust 4x4 drive modes, diff lock, and place/remove the wheel chock.
    /// Available when the vehicle is stationary (speed < 1.5 km/h).
    /// </summary>
    public class VehicleSetupPanel : MonoBehaviour
    {
        [Header("Vehicle Systems")]
        [SerializeField] private CarController car;
        [SerializeField] private TyreAndSurfaceSystem tyreSystem;
        [SerializeField] private HillStartAndChockSystem chockSystem;

        [Header("Panel Root & Modal")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Button closeButton;

        [Header("Tyre Pressure Controls")]
        [SerializeField] private Slider frontPsiSlider;
        [SerializeField] private TextMeshProUGUI frontPsiLabel;
        [SerializeField] private Slider rearPsiSlider;
        [SerializeField] private TextMeshProUGUI rearPsiLabel;

        [Header("Chains & Hill-Start Toggles")]
        [SerializeField] private Button chainsButton;
        [SerializeField] private TextMeshProUGUI chainsLabel;
        [SerializeField] private Button hillStartButton;
        [SerializeField] private TextMeshProUGUI hillStartLabel;

        [Header("Chock Control")]
        [SerializeField] private Button chockButton;
        [SerializeField] private TextMeshProUGUI chockLabel;

        [Header("4WD & HDC")]
        [SerializeField] private Button mode4WdButton;
        [SerializeField] private TextMeshProUGUI mode4WdLabel;
        [SerializeField] private Button diffLockButton;
        [SerializeField] private TextMeshProUGUI diffLockLabel;
        [SerializeField] private Button hdcButton;
        [SerializeField] private TextMeshProUGUI hdcLabel;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (car == null) car = FindAnyObjectByType<CarController>();
            if (tyreSystem == null && car != null) tyreSystem = car.GetComponent<TyreAndSurfaceSystem>();
            if (chockSystem == null && car != null) chockSystem = car.GetComponent<HillStartAndChockSystem>();

            LocalizationManager.OnLanguageChanged += RefreshLocalizedText;
        }

        private void OnDestroy()
        {
            LocalizationManager.OnLanguageChanged -= RefreshLocalizedText;
        }

        private void Start()
        {
            InitializeUiControls();
            RefreshLocalizedText();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void BindCar(CarController newCar)
        {
            car = newCar;
            tyreSystem = newCar != null ? newCar.GetComponent<TyreAndSurfaceSystem>() : null;
            chockSystem = newCar != null ? newCar.GetComponent<HillStartAndChockSystem>() : null;
            SyncValuesFromVehicle();
        }

        public void OpenPanel()
        {
            if (car != null && car.SpeedKmh > 2.0f)
            {
                Debug.Log("[VehicleSetupPanel] Vehicle must be stopped to adjust vehicle setup.");
                return;
            }

            SyncValuesFromVehicle();
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshLocalizedText();
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void TogglePanel()
        {
            if (IsOpen) ClosePanel();
            else OpenPanel();
        }

        private void InitializeUiControls()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

            if (frontPsiSlider != null)
            {
                frontPsiSlider.minValue = 15f;
                frontPsiSlider.maxValue = 40f;
                frontPsiSlider.onValueChanged.AddListener(OnFrontPsiChanged);
            }

            if (rearPsiSlider != null)
            {
                rearPsiSlider.minValue = 15f;
                rearPsiSlider.maxValue = 40f;
                rearPsiSlider.onValueChanged.AddListener(OnRearPsiChanged);
            }

            if (chainsButton != null) chainsButton.onClick.AddListener(OnChainsClicked);
            if (hillStartButton != null) hillStartButton.onClick.AddListener(OnHillStartClicked);
            if (chockButton != null) chockButton.onClick.AddListener(OnChockClicked);
            if (mode4WdButton != null) mode4WdButton.onClick.AddListener(On4WdModeClicked);
            if (diffLockButton != null) diffLockButton.onClick.AddListener(OnDiffLockClicked);
            if (hdcButton != null) hdcButton.onClick.AddListener(OnHdcClicked);
        }

        private void SyncValuesFromVehicle()
        {
            if (tyreSystem != null)
            {
                if (frontPsiSlider != null) frontPsiSlider.value = tyreSystem.FrontPressurePsi;
                if (rearPsiSlider != null) rearPsiSlider.value = tyreSystem.RearPressurePsi;
            }

            UpdateLabels();
        }

        private void OnFrontPsiChanged(float val)
        {
            if (tyreSystem != null)
            {
                tyreSystem.SetTyrePressure(val, tyreSystem.RearPressurePsi);
            }
            UpdateLabels();
        }

        private void OnRearPsiChanged(float val)
        {
            if (tyreSystem != null)
            {
                tyreSystem.SetTyrePressure(tyreSystem.FrontPressurePsi, val);
            }
            UpdateLabels();
        }

        private void OnChainsClicked()
        {
            if (tyreSystem != null)
            {
                tyreSystem.ToggleChains();
            }
            UpdateLabels();
        }

        private void OnHillStartClicked()
        {
            if (chockSystem != null)
            {
                chockSystem.HillStartEnabled = !chockSystem.HillStartEnabled;
            }
            UpdateLabels();
        }

        private void OnChockClicked()
        {
            if (chockSystem != null)
            {
                chockSystem.ToggleChock();
            }
            UpdateLabels();
        }

        private void On4WdModeClicked()
        {
            if (car != null)
            {
                car.Cycle4WDMode();
            }
            UpdateLabels();
        }

        private void OnDiffLockClicked()
        {
            if (car != null)
            {
                car.ToggleDiffLock();
            }
            UpdateLabels();
        }

        private void OnHdcClicked()
        {
            if (car != null)
            {
                car.ToggleHillDescentAssist();
            }
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (frontPsiLabel != null && tyreSystem != null)
            {
                frontPsiLabel.text = $"{LocalizationManager.Get("LABEL_FRONT_PSI")}: {Mathf.RoundToInt(tyreSystem.FrontPressurePsi)} PSI";
            }

            if (rearPsiLabel != null && tyreSystem != null)
            {
                rearPsiLabel.text = $"{LocalizationManager.Get("LABEL_REAR_PSI")}: {Mathf.RoundToInt(tyreSystem.RearPressurePsi)} PSI";
            }

            if (chainsLabel != null)
            {
                bool on = tyreSystem != null && tyreSystem.ChainsEquipped;
                chainsLabel.text = on ? LocalizationManager.Get("STATUS_CHAINS_ON") : LocalizationManager.Get("STATUS_CHAINS_OFF");
                chainsLabel.color = on ? new Color(0.2f, 0.9f, 0.3f) : Color.white;
            }

            if (hillStartLabel != null)
            {
                bool on = chockSystem != null && chockSystem.HillStartEnabled;
                hillStartLabel.text = on ? LocalizationManager.Get("STATUS_HILLSTART_ON") : LocalizationManager.Get("STATUS_HILLSTART_OFF");
                hillStartLabel.color = on ? new Color(0.2f, 0.9f, 0.3f) : Color.white;
            }

            if (chockLabel != null)
            {
                bool placed = chockSystem != null && chockSystem.IsChockPlaced;
                chockLabel.text = placed ? LocalizationManager.Get("BTN_REMOVE_CHOCK") : LocalizationManager.Get("BTN_PLACE_CHOCK");
                chockLabel.color = placed ? new Color(1f, 0.6f, 0.2f) : Color.white;
            }

            if (mode4WdLabel != null && car != null)
            {
                mode4WdLabel.text = $"{LocalizationManager.Get("LABEL_4WD_MODE")}: {car.Current4WDMode switch { DriveMode4WD.TwoWheelDriveHigh => "2H", DriveMode4WD.FourWheelDriveHigh => "4H", DriveMode4WD.FourWheelDriveLow => "4L", _ => "4H" }}";
            }

            if (diffLockLabel != null && car != null)
            {
                diffLockLabel.text = $"{LocalizationManager.Get("LABEL_DIFF_LOCK")}: {(car.IsDiffLocked ? "LOCK" : "OPEN")}";
                diffLockLabel.color = car.IsDiffLocked ? new Color(1f, 0.35f, 0.25f) : Color.white;
            }

            if (hdcLabel != null && car != null)
            {
                hdcLabel.text = $"{LocalizationManager.Get("LABEL_HDC")}: {(car.IsHdcActive ? "ON" : "OFF")}";
                hdcLabel.color = car.IsHdcActive ? new Color(0.3f, 0.85f, 1f) : Color.white;
            }
        }

        public void RefreshLocalizedText()
        {
            if (titleText != null) titleText.text = LocalizationManager.Get("PANEL_SETUP_TITLE");
            UpdateLabels();
        }
    }
}
