using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace HillDrive.UI
{
    /// <summary>
    /// Controls the Main Menu: left-side rotating 3D vehicle turntable with async/cached switcher (< >),
    /// and right-side floating vertical action menu (Start Expedition, Select Route, Settings, Quit).
    /// Optimized for 60 FPS mobile: preview-only prefabs, LRU pool (no Destroy/Instantiate on repeat switch),
    /// preloaded CarSpecSO dictionary, deferred PlayerPrefs.Save(), and zero per-frame Update allocations.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("3D Vehicle Turntable & Showcase")]
        [SerializeField] private Transform previewTurntable;
        [SerializeField] private Button prevVehicleButton;
        [SerializeField] private Button nextVehicleButton;
        [SerializeField] private TextMeshProUGUI vehicleNameLabel;
        [SerializeField] private TextMeshProUGUI vehicleTaglineLabel;

        [Header("Floating Vertical Menu (Right Edge)")]
        [SerializeField] private Button startExpeditionButton;
        [SerializeField] private Button selectRouteButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button customizeButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject rightMenuPanel;
        [SerializeField] private VehicleCustomizeUI customizePanel;

        [Header("Route Selection Drawer / Cards")]
        [SerializeField] private GameObject routeSelectionDrawer;
        [SerializeField] private Button closeRouteDrawerButton;
        [SerializeField] private Button playUttarakhandButton;
        [SerializeField] private Button playNainitalButton;
        [SerializeField] private Button playFoothillsButton;
        [SerializeField] private Button playDevprayagButton;
        [SerializeField] private Button playBugyalButton;
        [SerializeField] private TextMeshProUGUI uttarakhandBestText;
        [SerializeField] private TextMeshProUGUI nainitalBestText;
        [SerializeField] private TextMeshProUGUI foothillsBestText;
        [SerializeField] private TextMeshProUGUI devprayagBestText;
        [SerializeField] private TextMeshProUGUI bugyalBestText;

        [Header("Settings Drawer")]
        [SerializeField] private GameObject settingsDrawer;
        [SerializeField] private Button closeSettingsDrawerButton;
        [SerializeField] private Button toggleSteeringSideButton;
        [SerializeField] private TextMeshProUGUI steeringSideLabel;

        [Header("Performance & Caching")]
        [SerializeField] private int maxPooledPreviews = 4;
        [SerializeField] private float mobileMenuRenderScale = 0.80f;

        private int _vehicleIdx;
        private bool _prefsDirty;
        private float _savedRenderScale = 1f;
        private bool _renderScaleModified;

        // Preloaded catalog & CarSpecSO cache (loaded once in Awake)
        private readonly Dictionary<int, CarSpecSO> _cachedCarSpecs = new Dictionary<int, CarSpecSO>(16);

        // Small LRU preview cache: avoids Destroy/Instantiate freeze while capping mobile RAM
        private readonly Dictionary<int, GameObject> _previewPool = new Dictionary<int, GameObject>(6);
        private readonly List<int> _lruOrder = new List<int>(6);
        private GameObject _activePreview;
        private Coroutine _activeLoadRoutine;
        private AsyncOperation _unloadOp;
        private string _baseTagline = "";

        private const string SteerSidePrefKey = "HillDrive_SteeringSide"; // 0 = Right (default), 1 = Left

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private bool _showDevPerf;
        private float _fpsTimer;
        private int _fpsFrames;
        private float _currentFps = 60f;
        private double _lastSwitchMs;
        private long _lastSwitchGcKb;
        private string _perfDisplayText = "FPS: -- | Switch: --";
        private GUIStyle _perfStyle;
#endif

        private void Awake()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var swMenu = Stopwatch.StartNew();
            long gcStart = System.GC.GetTotalMemory(false);
#endif
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            ApplyMenuRenderScale();

            _vehicleIdx = VehicleCatalog.GetSavedIndex();
            PreloadCarSpecs();

            if (startExpeditionButton != null)
                startExpeditionButton.onClick.AddListener(() => LoadMapScene("UttarakhandRoute"));

            if (selectRouteButton != null)
                selectRouteButton.onClick.AddListener(ToggleRouteDrawer);

            if (closeRouteDrawerButton != null)
                closeRouteDrawerButton.onClick.AddListener(() => routeSelectionDrawer?.SetActive(false));

            if (settingsButton != null)
                settingsButton.onClick.AddListener(ToggleSettingsDrawer);

            if (customizeButton != null)
                customizeButton.onClick.AddListener(OpenCustomizePanel);

            if (closeSettingsDrawerButton != null)
                closeSettingsDrawerButton.onClick.AddListener(() => settingsDrawer?.SetActive(false));

            if (quitButton != null)
                quitButton.onClick.AddListener(Application.Quit);

            if (playUttarakhandButton != null)
                playUttarakhandButton.onClick.AddListener(() => LoadMapScene("UttarakhandRoute"));
            if (playNainitalButton != null)
                playNainitalButton.onClick.AddListener(() => LoadMapScene("HaldwaniNainital"));
            if (playFoothillsButton != null)
                playFoothillsButton.onClick.AddListener(() => LoadMapScene("HillDrive"));
            if (playDevprayagButton != null)
                playDevprayagButton.onClick.AddListener(() => LoadMapScene("DevprayagRoute"));
            if (playBugyalButton != null)
                playBugyalButton.onClick.AddListener(() => LoadMapScene("JoshimathBugyalRoute"));

            if (prevVehicleButton != null)
                prevVehicleButton.onClick.AddListener(() => StepVehicle(-1));
            if (nextVehicleButton != null)
                nextVehicleButton.onClick.AddListener(() => StepVehicle(1));

            if (toggleSteeringSideButton != null)
                toggleSteeringSideButton.onClick.AddListener(CycleSteeringSide);

            if (previewTurntable != null && previewTurntable.GetComponent<InteractiveTurntable>() == null)
                previewTurntable.gameObject.AddComponent<InteractiveTurntable>();

            ClearTurntableChildren();
            RefreshShowcaseDisplay();
            RefreshBestTimes();
            RefreshSettingsLabels();
            EnsureOncomingTrafficToggleButton();
            EnsureSteeringSizeSlider();
            EnsureMapARouteButton();
            EnsureProgressionHudUi();

            // Load initial vehicle asynchronously so first frame never stalls
            _activeLoadRoutine = StartCoroutine(ShowVehicleAsync(_vehicleIdx, isInitialLoad: true));

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            swMenu.Stop();
            long gcDeltaKb = (System.GC.GetTotalMemory(false) - gcStart) / 1024;
            Debug.Log($"[MenuPerf][OPT] MenuAwake={swMenu.Elapsed.TotalMilliseconds:F2}ms | GC={gcDeltaKb}KB | MonoHeap={Profiler.GetMonoUsedSizeLong() / 1024}KB");
#endif
        }

        private void EnsureMapARouteButton()
        {
            if (playBugyalButton == null) return;
            var parent = playBugyalButton.transform.parent;
            if (parent.Find("PlayMapAButton") != null) return;

            var clone = Instantiate(playBugyalButton.gameObject, parent);
            clone.name = "PlayMapAButton";
            var rt = clone.GetComponent<RectTransform>();
            var srcRt = playBugyalButton.GetComponent<RectTransform>();
            if (rt != null && srcRt != null)
                rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -110f);

            var label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "MAP A (NEW 6.7 KM)";

            var btn = clone.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => LoadMapScene("MapA_Route"));
            }
        }

        private void EnsureOncomingTrafficToggleButton()
        {
            if (settingsDrawer == null || toggleSteeringSideButton == null) return;
            if (settingsDrawer.transform.Find("OncomingTrafficToggleBtn") != null) return;

            var clone = Instantiate(toggleSteeringSideButton.gameObject, toggleSteeringSideButton.transform.parent);
            clone.name = "OncomingTrafficToggleBtn";
            var rt = clone.GetComponent<RectTransform>();
            var srcRt = toggleSteeringSideButton.GetComponent<RectTransform>();
            if (rt != null && srcRt != null)
                rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -110f);

            var btn = clone.GetComponent<Button>();
            var label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            void RefreshLabel()
            {
                if (label != null)
                    label.text = HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled
                        ? "ONCOMING TRAFFIC: ON"
                        : "ONCOMING TRAFFIC: OFF";
            }

            RefreshLabel();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled =
                        !HillDrive.Gameplay.Traffic.EncounterDirector.IsOncomingTrafficEnabled;
                    RefreshLabel();
                });
            }
        }

        private void EnsureSteeringSizeSlider()
        {
            if (settingsDrawer == null || toggleSteeringSideButton == null) return;
            var parent = toggleSteeringSideButton.transform.parent;
            if (parent.Find("SteeringSizeSliderGroup") != null) return;

            var srcRt = toggleSteeringSideButton.GetComponent<RectTransform>();
            var groupGo = new GameObject("SteeringSizeSliderGroup", typeof(RectTransform));
            groupGo.transform.SetParent(parent, false);
            var groupRt = groupGo.GetComponent<RectTransform>();
            if (srcRt != null)
            {
                groupRt.anchorMin = srcRt.anchorMin;
                groupRt.anchorMax = srcRt.anchorMax;
                groupRt.pivot = srcRt.pivot;
                groupRt.sizeDelta = new Vector2(Mathf.Max(srcRt.sizeDelta.x, 320f), 84f);
                groupRt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -215f);
            }

            // Label
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(groupGo.transform, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0.52f);
            labelRt.anchorMax = new Vector2(1f, 1f);
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            var srcTmp = toggleSteeringSideButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (srcTmp != null) label.font = srcTmp.font;
            label.fontSize = 20f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;

            // Slider
            var sliderGo = new GameObject("SteeringSizeSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(groupGo.transform, false);
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0.08f, 0.08f);
            sliderRt.anchorMax = new Vector2(0.92f, 0.46f);
            sliderRt.offsetMin = Vector2.zero;
            sliderRt.offsetMax = Vector2.zero;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.28f, 0.9f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRt.offsetMin = Vector2.zero;
            fillAreaRt.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = new Color(0.95f, 0.62f, 0.14f, 1f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            var handleAreaRt = handleArea.GetComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(10f, 0f);
            handleAreaRt.offsetMax = new Vector2(-10f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(28f, 28f);
            handleGo.GetComponent<Image>().color = Color.white;

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleGo.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0.8f;
            slider.maxValue = 1.2f;
            slider.wholeNumbers = false;

            float initial = Core.GameSettings.SteeringSize;
            slider.value = initial;
            label.text = $"STEERING SIZE: {initial:F2}x";

            slider.onValueChanged.AddListener(val =>
            {
                float clamped = Mathf.Clamp(val, 0.8f, 1.2f);
                Core.GameSettings.SteeringSize = clamped;
                Core.GameSettings.FlushIfDirty("SteeringSize");
                label.text = $"STEERING SIZE: {clamped:F2}x";
            });
        }

        private TextMeshProUGUI _progressionBadgeLabel;
        private GameObject _missionsPopupRoot;
        private TextMeshProUGUI _missionsListLabel;
        private GameObject _garageActionBtnGo;
        private TextMeshProUGUI _garageActionLabel;
        private GameObject _upgradePopupRoot;
        private TextMeshProUGUI[] _upgradeRowLabels;
        private AudioSource _uiAudioSource;

        private void PlayUiSfx(string clipName)
        {
            if (_uiAudioSource == null)
            {
                _uiAudioSource = gameObject.AddComponent<AudioSource>();
                _uiAudioSource.playOnAwake = false;
                _uiAudioSource.spatialBlend = 0f;
            }
            var clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            if (clip != null) _uiAudioSource.PlayOneShot(clip, 0.55f);
        }

        private void EnsureProgressionHudUi()
        {
            var canvas = GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            if (canvas.transform.Find("ProgressionHudBar") != null)
            {
                RefreshProgressionHud();
                return;
            }

            // Compact top-center Coin / Level / Missions badge (avoids overlapping top-left HILLDRIVE title & top-right PERF pill)
            var barGo = new GameObject("ProgressionHudBar", typeof(RectTransform), typeof(Image), typeof(Button));
            barGo.transform.SetParent(canvas.transform, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 1f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, -18f);
            barRt.sizeDelta = new Vector2(460f, 48f);
            barGo.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.17f, 0.90f);

            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(barGo.transform, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(14f, 4f);
            lblRt.offsetMax = new Vector2(-14f, -4f);
            _progressionBadgeLabel = lblGo.AddComponent<TextMeshProUGUI>();
            _progressionBadgeLabel.fontSize = 20f;
            _progressionBadgeLabel.fontStyle = FontStyles.Bold;
            _progressionBadgeLabel.alignment = TextAlignmentOptions.Center;
            _progressionBadgeLabel.color = new Color(0.98f, 0.84f, 0.34f, 1f);

            // Collapsible Missions Panel when badge is tapped
            _missionsPopupRoot = new GameObject("MissionsPopup", typeof(RectTransform), typeof(Image));
            _missionsPopupRoot.transform.SetParent(canvas.transform, false);
            var popRt = _missionsPopupRoot.GetComponent<RectTransform>();
            popRt.anchorMin = new Vector2(0.5f, 1f);
            popRt.anchorMax = new Vector2(0.5f, 1f);
            popRt.pivot = new Vector2(0.5f, 1f);
            popRt.anchoredPosition = new Vector2(0f, -72f);
            popRt.sizeDelta = new Vector2(520f, 340f);
            _missionsPopupRoot.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.96f);

            var mTxtGo = new GameObject("MissionsText", typeof(RectTransform));
            mTxtGo.transform.SetParent(_missionsPopupRoot.transform, false);
            var mRt = mTxtGo.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.one;
            mRt.offsetMin = new Vector2(18f, 14f);
            mRt.offsetMax = new Vector2(-18f, -14f);
            _missionsListLabel = mTxtGo.AddComponent<TextMeshProUGUI>();
            _missionsListLabel.fontSize = 18f;
            _missionsListLabel.alignment = TextAlignmentOptions.TopLeft;
            _missionsListLabel.color = new Color(0.92f, 0.95f, 1f, 1f);
            _missionsPopupRoot.SetActive(false);

            barGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_missionsPopupRoot != null)
                {
                    _missionsPopupRoot.SetActive(!_missionsPopupRoot.activeSelf);
                    if (_missionsPopupRoot.activeSelf) RefreshProgressionHud();
                }
            });

            if (HillDrive.Progression.PlayerProgressionManager.Instance != null)
                HillDrive.Progression.PlayerProgressionManager.Instance.OnProgressionChanged += RefreshProgressionHud;

            EnsureGarageUnlockAndUpgradeUi(canvas);
            RefreshProgressionHud();
            RefreshGarageActionUi();
        }

        private void EnsureGarageUnlockAndUpgradeUi(Canvas canvas)
        {
            if (canvas == null || canvas.transform.Find("GarageActionBtn") != null) return;

            // Bottom-left action pill positioned cleanly ABOVE the vehicle selector bar (< ... >)
            _garageActionBtnGo = new GameObject("GarageActionBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            _garageActionBtnGo.transform.SetParent(canvas.transform, false);
            var rt = _garageActionBtnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(28f, 174f);
            rt.sizeDelta = new Vector2(310f, 52f);
            _garageActionBtnGo.GetComponent<Image>().color = new Color(0.92f, 0.54f, 0.10f, 0.96f);

            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(_garageActionBtnGo.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            _garageActionLabel = lblGo.AddComponent<TextMeshProUGUI>();
            _garageActionLabel.fontSize = 22f;
            _garageActionLabel.fontStyle = FontStyles.Bold;
            _garageActionLabel.alignment = TextAlignmentOptions.Center;
            _garageActionLabel.color = new Color(0.06f, 0.08f, 0.12f, 1f);
            _garageActionLabel.text = "GARAGE UPGRADES";

            // Compact 4-stat Upgrade Popup above the button
            _upgradePopupRoot = new GameObject("GarageUpgradePopup", typeof(RectTransform), typeof(Image));
            _upgradePopupRoot.transform.SetParent(canvas.transform, false);
            var pRt = _upgradePopupRoot.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0f);
            pRt.anchorMax = new Vector2(0f, 0f);
            pRt.pivot = new Vector2(0f, 0f);
            pRt.anchoredPosition = new Vector2(28f, 234f);
            pRt.sizeDelta = new Vector2(360f, 250f);
            _upgradePopupRoot.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.96f);

            var vlg = _upgradePopupRoot.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            string[] stats = { "engine", "brakes", "suspension", "tyres" };
            _upgradeRowLabels = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                string capturedStat = stats[i];
                var rowGo = new GameObject($"Upg_{capturedStat}", typeof(RectTransform), typeof(Image), typeof(Button));
                rowGo.transform.SetParent(_upgradePopupRoot.transform, false);
                rowGo.GetComponent<Image>().color = new Color(0.14f, 0.20f, 0.30f, 0.96f);
                var rLblGo = new GameObject("Text", typeof(RectTransform));
                rLblGo.transform.SetParent(rowGo.transform, false);
                var rRt = rLblGo.GetComponent<RectTransform>();
                rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
                rRt.offsetMin = new Vector2(12f, 0f); rRt.offsetMax = new Vector2(-12f, 0f);
                var tmp = rLblGo.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 19f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.color = Color.white;
                _upgradeRowLabels[i] = tmp;

                rowGo.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (_vehicleIdx < 0 || _vehicleIdx >= VehicleCatalog.Vehicles.Length) return;
                    string carId = VehicleCatalog.Vehicles[_vehicleIdx].Id;
                    if (HillDrive.Progression.PlayerProgressionManager.Instance != null &&
                        HillDrive.Progression.PlayerProgressionManager.Instance.TryUpgradeVehicle(carId, capturedStat))
                    {
                        PlayUiSfx("UI_Unlock");
                        RefreshGarageActionUi();
                    }
                });
            }
            _upgradePopupRoot.SetActive(false);

            _garageActionBtnGo.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_vehicleIdx < 0 || _vehicleIdx >= VehicleCatalog.Vehicles.Length) return;
                var spec = VehicleCatalog.Vehicles[_vehicleIdx];
                var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
                if (prog == null) return;

                if (!prog.IsVehicleOwned(spec.Id))
                {
                    if (prog.TryPurchaseVehicle(spec.Id))
                    {
                        PlayUiSfx("UI_Unlock");
                        RefreshShowcaseDisplay();
                        RefreshGarageActionUi();
                    }
                    else
                    {
                        PlayUiSfx("UI_Click");
                    }
                }
                else if (_upgradePopupRoot != null)
                {
                    PlayUiSfx("UI_Click");
                    _upgradePopupRoot.SetActive(!_upgradePopupRoot.activeSelf);
                    if (_upgradePopupRoot.activeSelf) RefreshGarageActionUi();
                }
            });
        }

        private void RefreshGarageActionUi()
        {
            if (_garageActionBtnGo == null || _vehicleIdx < 0 || _vehicleIdx >= VehicleCatalog.Vehicles.Length) return;
            var spec = VehicleCatalog.Vehicles[_vehicleIdx];
            var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
            if (prog == null) return;

            bool owned = prog.IsVehicleOwned(spec.Id);
            if (!owned)
            {
                int price = prog.GetVehiclePrice(spec.Id);
                bool canAfford = prog.Coins >= price;
                if (_garageActionLabel != null)
                    _garageActionLabel.text = canAfford ? $"UNLOCK ({price} COINS)" : $"NEED {price} COINS";
                _garageActionBtnGo.GetComponent<Image>().color = canAfford
                    ? new Color(0.95f, 0.62f, 0.12f, 0.98f)
                    : new Color(0.32f, 0.34f, 0.40f, 0.92f);
                if (_upgradePopupRoot != null) _upgradePopupRoot.SetActive(false);
            }
            else
            {
                if (_garageActionLabel != null)
                    _garageActionLabel.text = _upgradePopupRoot != null && _upgradePopupRoot.activeSelf ? "CLOSE UPGRADES" : "GARAGE UPGRADES";
                _garageActionBtnGo.GetComponent<Image>().color = new Color(0.18f, 0.68f, 0.44f, 0.96f);

                if (_upgradeRowLabels != null && _upgradeRowLabels.Length == 4)
                {
                    var u = prog.GetVehicleUpgrades(spec.Id);
                    int[] lvls = { u.engineLevel, u.brakeLevel, u.suspensionLevel, u.tyreLevel };
                    string[] names = { "ENGINE", "BRAKES", "SUSPENSION", "TYRES" };
                    for (int i = 0; i < 4; i++)
                    {
                        if (_upgradeRowLabels[i] == null) continue;
                        string costTxt = lvls[i] >= 3 ? "MAX" : $"+{prog.GetUpgradeCost(lvls[i])}c";
                        _upgradeRowLabels[i].text = $"{names[i]}   Lv {lvls[i]}/3   [{costTxt}]";
                    }
                }
            }
        }

        private void RefreshProgressionHud()
        {
            var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
            var mm = HillDrive.Progression.MissionManager.Instance;
            if (prog == null) return;

            int doneMissions = 0;
            int totalMissions = mm != null ? mm.Missions.Count : 0;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"<b>EXPEDITION MISSIONS</b>   (LVL {prog.Level}  •  {prog.XP} XP  •  {prog.TotalDistanceKm:F1} km)\n");
            if (mm != null)
            {
                for (int i = 0; i < mm.Missions.Count; i++)
                {
                    var m = mm.Missions[i];
                    if (m == null) continue;
                    var e = prog.GetOrCreateMissionProgress(m.missionId);
                    if (e.completed) doneMissions++;
                    string status = e.completed ? "<color=#4ADE80>[DONE]</color>" : "<color=#FBBF24>[OPEN]</color>";
                    sb.AppendLine($"{status} <b>{m.title}</b> (+{m.rewardCoins}c) — {m.description}");
                }
            }
            if (_progressionBadgeLabel != null)
                _progressionBadgeLabel.text = $"LVL {prog.Level}  •  {prog.Coins} COINS  •  MISSIONS {doneMissions}/{totalMissions}";
            if (_missionsListLabel != null)
                _missionsListLabel.text = sb.ToString();
        }

        private void Update()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _currentFps = _fpsFrames / _fpsTimer;
                _fpsFrames = 0;
                _fpsTimer = 0f;
                if (_showDevPerf)
                {
                    _perfDisplayText = $"Menu FPS: {_currentFps:F0} | Switch: {_lastSwitchMs:F1}ms | GC: {_lastSwitchGcKb}KB | Pool: {_previewPool.Count}/{maxPooledPreviews}";
                }
            }
#endif
        }

        private void PreloadCarSpecs()
        {
            _cachedCarSpecs.Clear();
            for (int i = 0; i < VehicleCatalog.Vehicles.Length; i++)
            {
                var spec = VehicleCatalog.Vehicles[i];
                var so = VehicleCatalog.LoadCarSpec(spec.Id);
                if (so != null) _cachedCarSpecs[i] = so;
            }
        }

        private void ClearTurntableChildren()
        {
            if (previewTurntable == null) return;
            for (int i = previewTurntable.childCount - 1; i >= 0; i--)
            {
                var child = previewTurntable.GetChild(i);
                // Preserve cached fake blob shadow quad
                if (child.name == "MenuBlobShadow") continue;
                Destroy(child.gameObject);
            }
        }

        public void StepVehicle(int delta)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var swTotal = Stopwatch.StartNew();
            long gcBefore = System.GC.GetTotalMemory(false);
#endif
            int count = VehicleCatalog.Vehicles.Length;
            _vehicleIdx = VehicleCatalog.FindNextAvailableIndex(_vehicleIdx, delta);

            // Update in memory only; flush to disk once when leaving menu or pausing
            PlayerPrefs.SetInt(VehicleCatalog.VehiclePrefKey, _vehicleIdx);
            _prefsDirty = true;

            RefreshShowcaseDisplay();

            if (_activeLoadRoutine != null)
            {
                StopCoroutine(_activeLoadRoutine);
                _activeLoadRoutine = null;
            }

            if (_previewPool.TryGetValue(_vehicleIdx, out GameObject cachedGo) && cachedGo != null)
            {
                ActivatePooledPreview(_vehicleIdx, cachedGo);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                swTotal.Stop();
                long gcKb = (System.GC.GetTotalMemory(false) - gcBefore) / 1024;
                _lastSwitchMs = swTotal.Elapsed.TotalMilliseconds;
                _lastSwitchGcKb = gcKb;
                Debug.Log($"[MenuPerf][OPT] Switch (CACHED) -> {VehicleCatalog.Vehicles[_vehicleIdx].Id} | Total={_lastSwitchMs:F2}ms | GC={gcKb}KB");
#endif
                return;
            }

            _activeLoadRoutine = StartCoroutine(ShowVehicleAsync(_vehicleIdx, isInitialLoad: false
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                , swTotal, gcBefore
#endif
            ));
        }

        private IEnumerator ShowVehicleAsync(int targetIdx, bool isInitialLoad
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            , Stopwatch swTotal = null, long gcBefore = 0
#endif
        )
        {
            if (previewTurntable == null || targetIdx < 0 || targetIdx >= VehicleCatalog.Vehicles.Length)
                yield break;

            var spec = VehicleCatalog.Vehicles[targetIdx];
            if (vehicleTaglineLabel != null)
                vehicleTaglineLabel.text = "LOADING PREVIEW...";

            string path = $"Prefabs/Showcase/Showcase_{spec.Id}";
            ResourceRequest req = Resources.LoadAsync<GameObject>(path);
            while (!req.isDone)
            {
                yield return null;
            }

            // User already clicked to a different car while async load was in flight
            if (targetIdx != _vehicleIdx) yield break;

            GameObject prefab = req.asset as GameObject;
#if UNITY_EDITOR
            if (prefab == null)
            {
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Prefabs/Showcase/Showcase_{spec.Id}.prefab");
            }
#endif
            if (prefab != null)
            {
                GameObject inst = Instantiate(prefab, previewTurntable, false);
                inst.name = spec.Id;
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;

                _previewPool[targetIdx] = inst;
                ActivatePooledPreview(targetIdx, inst);
                EnforcePoolLimit(targetIdx);
            }

            if (vehicleTaglineLabel != null)
                vehicleTaglineLabel.text = _baseTagline;

            _activeLoadRoutine = null;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (swTotal != null)
            {
                swTotal.Stop();
                long gcKb = (System.GC.GetTotalMemory(false) - gcBefore) / 1024;
                _lastSwitchMs = swTotal.Elapsed.TotalMilliseconds;
                _lastSwitchGcKb = gcKb;
                Debug.Log($"[MenuPerf][OPT] Switch (ASYNC) -> {spec.Id} | Total={_lastSwitchMs:F2}ms | GC={gcKb}KB | Initial={isInitialLoad}");
            }
#endif
        }

        private void ActivatePooledPreview(int idx, GameObject targetGo)
        {
            if (_activePreview != null && _activePreview != targetGo)
                _activePreview.SetActive(false);

            targetGo.SetActive(true);
            _activePreview = targetGo;

            _lruOrder.Remove(idx);
            _lruOrder.Add(idx);

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (previewTurntable != null)
            {
                int activeRoots = 0;
                for (int i = 0; i < previewTurntable.childCount; i++)
                {
                    var ch = previewTurntable.GetChild(i);
                    if (ch.name != "MenuBlobShadow" && ch.gameObject.activeInHierarchy)
                        activeRoots++;
                }
                if (activeRoots > 1)
                {
                    Debug.LogError($"[HD/Menu] More than 1 showcase root active on turntable ({activeRoots})!");
                }
            }
#endif
        }

        private void EnforcePoolLimit(int keepIdx)
        {
            bool evicted = false;
            while (_lruOrder.Count > maxPooledPreviews)
            {
                int oldestIdx = _lruOrder[0];
                _lruOrder.RemoveAt(0);
                if (oldestIdx == keepIdx) continue;

                if (_previewPool.TryGetValue(oldestIdx, out GameObject oldGo))
                {
                    _previewPool.Remove(oldestIdx);
                    if (oldGo != null) Destroy(oldGo);
                    evicted = true;
                }
            }

            if (evicted && (_unloadOp == null || _unloadOp.isDone))
            {
                _unloadOp = Resources.UnloadUnusedAssets();
            }
        }

        private AsyncOperation _sceneLoadOp;
        private string _loadingSceneName;

        private void RefreshShowcaseDisplay()
        {
            if (_vehicleIdx < 0 || _vehicleIdx >= VehicleCatalog.Vehicles.Length) return;
            var spec = VehicleCatalog.Vehicles[_vehicleIdx];
            _baseTagline = spec.Tagline;
            int availPos = 0, availTotal = 0;
            for (int i = 0; i < VehicleCatalog.Vehicles.Length; i++)
            {
                if (!VehicleCatalog.Vehicles[i].IsAvailable) continue;
                availTotal++;
                if (i == _vehicleIdx) availPos = availTotal;
            }
            if (vehicleNameLabel != null) vehicleNameLabel.text = $"{spec.DisplayName}  ({availPos}/{availTotal})";
            if (vehicleTaglineLabel != null)
            {
                var prog = HillDrive.Progression.PlayerProgressionManager.Instance;
                if (prog != null)
                {
                    bool owned = prog.IsVehicleOwned(spec.Id);
                    int price = prog.GetVehiclePrice(spec.Id);
                    string badge = owned ? "OWNED" : $"LOCKED ({price} COINS)";
                    vehicleTaglineLabel.text = $"{_baseTagline}  •  {badge}";
                }
                else
                {
                    vehicleTaglineLabel.text = _baseTagline;
                }
            }
            RefreshGarageActionUi();
        }

        private void LoadMapScene(string sceneName)
        {
            if (_sceneLoadOp != null) return;
            FlushPrefsIfDirty();
            RestoreRenderScale();
            _loadingSceneName = sceneName;
            _sceneLoadOp = SceneManager.LoadSceneAsync(sceneName);
        }

        private void FlushPrefsIfDirty()
        {
            if (!_prefsDirty) return;
            HillDrive.Core.GameSettings.VehicleIndex = _vehicleIdx;
            VehicleCatalog.SaveSelectedIndex(_vehicleIdx);
            HillDrive.Core.GameSettings.FlushIfDirty("MainMenu");
            _prefsDirty = false;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) FlushPrefsIfDirty();
        }

        private void OnDisable()
        {
            if (HillDrive.Progression.PlayerProgressionManager.Instance != null)
                HillDrive.Progression.PlayerProgressionManager.Instance.OnProgressionChanged -= RefreshProgressionHud;
            FlushPrefsIfDirty();
            RestoreRenderScale();
        }

        private void ApplyMenuRenderScale()
        {
            if (!Application.isMobilePlatform) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                _savedRenderScale = urp.renderScale;
                urp.renderScale = Mathf.Clamp(mobileMenuRenderScale, 0.6f, 1.0f);
                _renderScaleModified = true;
            }
        }

        private void RestoreRenderScale()
        {
            if (!_renderScaleModified) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = _savedRenderScale;
            }
            _renderScaleModified = false;
        }

        private void ToggleRouteDrawer()
        {
            if (routeSelectionDrawer != null)
            {
                bool active = !routeSelectionDrawer.activeSelf;
                routeSelectionDrawer.SetActive(active);
                if (active && settingsDrawer != null) settingsDrawer.SetActive(false);
            }
        }

        private void ToggleSettingsDrawer()
        {
            if (settingsDrawer != null)
            {
                bool active = !settingsDrawer.activeSelf;
                settingsDrawer.SetActive(active);
                if (active && routeSelectionDrawer != null) routeSelectionDrawer.SetActive(false);
            }
        }

        private void CycleSteeringSide()
        {
            int side = PlayerPrefs.GetInt(SteerSidePrefKey, 0);
            side = (side + 1) % 2;
            PlayerPrefs.SetInt(SteerSidePrefKey, side);
            _prefsDirty = true;
            RefreshSettingsLabels();
            EnsureOncomingTrafficToggleButton();
            EnsureSteeringSizeSlider();
            EnsureMapARouteButton();
            EnsureProgressionHudUi();
        }

        public void OpenCustomizePanel()
        {
            if (routeSelectionDrawer != null) routeSelectionDrawer.SetActive(false);
            if (settingsDrawer != null) settingsDrawer.SetActive(false);
            if (rightMenuPanel != null) rightMenuPanel.SetActive(false);
            if (customizePanel != null)
            {
                string carId = VehicleCatalog.Vehicles[_vehicleIdx].Id;
                customizePanel.OpenForVehicle(carId, _activePreview, () =>
                {
                    if (rightMenuPanel != null) rightMenuPanel.SetActive(true);
                });
            }
        }

        private void RefreshSettingsLabels()
        {
            int side = PlayerPrefs.GetInt(SteerSidePrefKey, 0);
            if (steeringSideLabel != null)
                steeringSideLabel.text = side == 1 ? "STEERING: LEFT SIDE" : "STEERING: RIGHT SIDE (RECOMMENDED)";
        }

        private void RefreshBestTimes()
        {
            float bestUk = PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds_UttarakhandRoute", 0f);
            float bestNaini = PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds_HaldwaniNainital", 0f);
            float bestHill = PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds_HillDrive",
                PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds", 0f));
            float bestDev = PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds_DevprayagRoute", 0f);
            float bestBugyal = PlayerPrefs.GetFloat("HillDrive_BestClimbSeconds_JoshimathBugyalRoute", 0f);

            if (uttarakhandBestText != null) uttarakhandBestText.text = FormatBestWithStars("UttarakhandRoute", bestUk);
            if (nainitalBestText != null) nainitalBestText.text = FormatBestWithStars("HaldwaniNainital", bestNaini);
            if (foothillsBestText != null) foothillsBestText.text = FormatBestWithStars("HillDrive", bestHill);
            if (devprayagBestText != null) devprayagBestText.text = FormatBestWithStars("DevprayagRoute", bestDev);
            if (bugyalBestText != null) bugyalBestText.text = FormatBestWithStars("JoshimathBugyalRoute", bestBugyal);
        }

        private static string FormatBestWithStars(string sceneName, float secs)
        {
            int stars = PlayerPrefs.GetInt($"HillDrive_Stars_{sceneName}", 0);
            string starStr = stars > 0 ? $"  |  {new string('*', stars)} ({stars}/3)" : "";
            return FormatBest("BEST", secs) + starStr;
        }

        private static string FormatBest(string prefix, float secs)
        {
            if (secs <= 0.1f) return $"{prefix}: --:--";
            int m = Mathf.FloorToInt(secs / 60f);
            int s = Mathf.FloorToInt(secs % 60f);
            return $"{prefix}: {m:00}:{s:00}";
        }

        private void OnGUI()
        {
            if (_sceneLoadOp != null)
            {
                GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                int pct = Mathf.RoundToInt(Mathf.Clamp01(_sceneLoadOp.progress / 0.9f) * 100f);
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(0, Screen.height * 0.45f, Screen.width, 60), $"Loading {_loadingSceneName}... {pct}%", style);
                return;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (_perfStyle == null)
            {
                _perfStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.2f, 1f, 0.4f) }
                };
            }

            if (GUI.Button(new Rect(Screen.width - 135, 16, 120, 36), _showDevPerf ? "PERF: ON" : "PERF: OFF"))
            {
                _showDevPerf = !_showDevPerf;
            }

            if (_showDevPerf)
            {
                GUI.Box(new Rect(Screen.width - 520, 60, 505, 36), "");
                GUI.Label(new Rect(Screen.width - 510, 64, 490, 30), _perfDisplayText, _perfStyle);
            }
#endif
        }
    }
}
