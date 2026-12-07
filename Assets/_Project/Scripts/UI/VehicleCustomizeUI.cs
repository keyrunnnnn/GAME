using System;
using System.Collections.Generic;
using HillDrive.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.UI
{
    /// <summary>
    /// Mobile-friendly Vehicle Customization UI panel on the Home Screen.
    /// Dynamically displays only categories supported by the currently selected vehicle,
    /// updates the 3D preview immediately, and supports Apply, Reset, and Back.
    /// </summary>
    public class VehicleCustomizeUI : MonoBehaviour
    {
        [Header("Containers")]
        [SerializeField] private Transform categoryTabContainer;
        [SerializeField] private Transform optionsContainer;
        [SerializeField] private GameObject textInputGroup;
        [SerializeField] private TMP_InputField textInputField;
        [SerializeField] private TextMeshProUGUI textInputLabel;
        [SerializeField] private TextMeshProUGUI categoryHeaderLabel;

        [Header("Action Buttons")]
        [SerializeField] private Button applyButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button backButton;

        private string _carId;
        private CarCustomizationApplier _applier;
        private VehicleCustomizationProfile _profile;
        private VehicleCustomizationData _workingData;
        private VehicleCustomizationData _savedSnapshot;
        private CustomizationCategory _activeCategory = CustomizationCategory.BodyColor;
        private Action _onClose;

        private readonly List<GameObject> _spawnedTabs = new List<GameObject>();
        private readonly List<GameObject> _spawnedOptions = new List<GameObject>();

        private void Awake()
        {
            if (applyButton != null) applyButton.onClick.AddListener(OnApplyClicked);
            if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
            if (textInputField != null) textInputField.onValueChanged.AddListener(OnTextChanged);
        }

        public void OpenForVehicle(string carId, GameObject previewGo, Action onClose)
        {
            _carId = carId;
            _onClose = onClose;
            _profile = VehicleCustomizationCatalog.GetProfile(carId);
            _savedSnapshot = VehicleCustomizationStore.Load(carId);
            _workingData = _savedSnapshot.Clone();

            _applier = previewGo != null ? previewGo.GetComponent<CarCustomizationApplier>() : null;
            if (_applier == null && previewGo != null)
                _applier = previewGo.AddComponent<CarCustomizationApplier>();

            gameObject.SetActive(true);
            BuildCategoryTabs();
            SelectCategory(CustomizationCategory.BodyColor);
        }

        private void BuildCategoryTabs()
        {
            foreach (var go in _spawnedTabs) Destroy(go);
            _spawnedTabs.Clear();

            var cats = new (CustomizationCategory cat, string label)[]
            {
                (CustomizationCategory.BodyColor, "COLOR"),
                (CustomizationCategory.AlloyWheels, "WHEELS"),
                (CustomizationCategory.Tires, "TIRES"),
                (CustomizationCategory.Headlights, "LIGHTS"),
                (CustomizationCategory.FrontGrille, "GRILLE"),
                (CustomizationCategory.Fender, "FENDER"),
                (CustomizationCategory.WindowTint, "TINT"),
                (CustomizationCategory.NumberPlate, "PLATE"),
                (CustomizationCategory.RearWindowText, "REAR TXT")
            };

            foreach (var (cat, label) in cats)
            {
                if (!_profile.Supports(cat)) continue;
                var btnGo = CreateUiButton(categoryTabContainer, $"Tab_{cat}", label, new Color(0.14f, 0.20f, 0.28f, 0.95f), 110f, 44f);
                var captured = cat;
                btnGo.GetComponent<Button>().onClick.AddListener(() => SelectCategory(captured));
                _spawnedTabs.Add(btnGo);
            }
        }

        private void SelectCategory(CustomizationCategory cat)
        {
            _activeCategory = cat;
            foreach (var go in _spawnedOptions) Destroy(go);
            _spawnedOptions.Clear();

            if (textInputGroup != null) textInputGroup.SetActive(false);
            if (categoryHeaderLabel != null) categoryHeaderLabel.text = cat.ToString().ToUpperInvariant();

            switch (cat)
            {
                case CustomizationCategory.BodyColor:
                    BuildColorSwatches();
                    break;
                case CustomizationCategory.AlloyWheels:
                    BuildOptionList(VehicleCustomizationCatalog.AlloyWheelNames, _workingData.alloyIndex, i =>
                    {
                        _workingData.alloyIndex = i;
                        ApplyPreview();
                    });
                    break;
                case CustomizationCategory.Tires:
                    BuildOptionList(VehicleCustomizationCatalog.TireNames, _workingData.tireIndex, i =>
                    {
                        _workingData.tireIndex = i;
                        ApplyPreview();
                    });
                    break;
                case CustomizationCategory.Headlights:
                    BuildOptionList(VehicleCustomizationCatalog.HeadlightNames, _workingData.headlightIndex, i =>
                    {
                        _workingData.headlightIndex = i;
                        ApplyPreview();
                    });
                    break;
                case CustomizationCategory.FrontGrille:
                    BuildOptionList(VehicleCustomizationCatalog.GrilleNames, _workingData.grilleIndex, i =>
                    {
                        _workingData.grilleIndex = i;
                        ApplyPreview();
                    });
                    break;
                case CustomizationCategory.WindowTint:
                    BuildOptionList(VehicleCustomizationCatalog.WindowTintNames, _workingData.windowTintIndex, i =>
                    {
                        _workingData.windowTintIndex = i;
                        ApplyPreview();
                    });
                    break;
                case CustomizationCategory.NumberPlate:
                    ShowTextInput("NUMBER PLATE TEXT (MAX 12)", _workingData.numberPlateText, 12);
                    break;
                case CustomizationCategory.RearWindowText:
                    ShowTextInput("REAR GLASS TEXT (MAX 18)", _workingData.rearWindowText, 18);
                    break;
            }
        }

        private void BuildColorSwatches()
        {
            var colors = VehicleCustomizationCatalog.BodyColors;
            for (int i = 0; i < colors.Length; i++)
            {
                int idx = i;
                var go = CreateUiButton(optionsContainer, $"Swatch_{i}", "", colors[i], 64f, 64f);
                go.GetComponent<Button>().onClick.AddListener(() =>
                {
                    _workingData.bodyColorIndex = idx;
                    ApplyPreview();
                });
                _spawnedOptions.Add(go);
            }
        }

        private void BuildOptionList(string[] names, int selectedIdx, Action<int> onPick)
        {
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                Color bg = idx == selectedIdx
                    ? new Color(0.18f, 0.52f, 0.34f, 0.96f)
                    : new Color(0.14f, 0.18f, 0.24f, 0.94f);
                var go = CreateUiButton(optionsContainer, $"Opt_{i}", names[i], bg, 155f, 54f);
                go.GetComponent<Button>().onClick.AddListener(() =>
                {
                    onPick?.Invoke(idx);
                    SelectCategory(_activeCategory);
                });
                _spawnedOptions.Add(go);
            }
        }

        private void ShowTextInput(string title, string currentVal, int maxLen)
        {
            if (textInputGroup == null || textInputField == null) return;
            textInputGroup.SetActive(true);
            if (textInputLabel != null) textInputLabel.text = title;
            textInputField.characterLimit = maxLen;
            textInputField.SetTextWithoutNotify(currentVal ?? "");
        }

        private void OnTextChanged(string val)
        {
            if (_activeCategory == CustomizationCategory.NumberPlate)
                _workingData.numberPlateText = val;
            else if (_activeCategory == CustomizationCategory.RearWindowText)
                _workingData.rearWindowText = val;
            ApplyPreview();
        }

        private void ApplyPreview()
        {
            if (_applier != null)
                _applier.ApplyCustomization(_workingData);
        }

        private void OnApplyClicked()
        {
            _savedSnapshot = _workingData.Clone();
            VehicleCustomizationStore.Save(_carId, _savedSnapshot);
            ApplyPreview();
            ClosePanel();
        }

        private void OnResetClicked()
        {
            _workingData = VehicleCustomizationData.CreateDefault(_carId);
            ApplyPreview();
            SelectCategory(_activeCategory);
        }

        private void OnBackClicked()
        {
            if (_applier != null)
                _applier.ApplyCustomization(_savedSnapshot);
            ClosePanel();
        }

        private void ClosePanel()
        {
            gameObject.SetActive(false);
            _onClose?.Invoke();
        }

        private static GameObject CreateUiButton(Transform parent, string name, string label, Color bg, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg;
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;

            if (!string.IsNullOrEmpty(label))
            {
                var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(go.transform, false);
                var rt = txtGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(4, 2);
                rt.offsetMax = new Vector2(-4, -2);
                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                tmp.text = label;
                tmp.fontSize = 18;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
            }
            return go;
        }
    }
}
