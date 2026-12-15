using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Applies per-vehicle customization (Body Color, Alloy Wheels, Tires, Headlights,
    /// Front Grille, Window Tint, Number Plates, and Rear Window Text) using MaterialPropertyBlock
    /// so shared material assets stay untouched and mobile performance remains optimal.
    /// </summary>
    public class CarCustomizationApplier : MonoBehaviour
    {
        public const string PaintPrefKey = "HillDrive_PaintIndex";
        public const string DrivePrefKey = "HillDrive_DriveIndex";

        public static Color[] PaintPalette => VehicleCustomizationCatalog.BodyColors;
        public static string[] PaintNames => VehicleCustomizationCatalog.BodyColorNames;

        [SerializeField] private Material bodyMaterial;
        [SerializeField] private CarController carController;
        [SerializeField] private string vehicleIdOverride;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private struct MatTarget
        {
            public MeshRenderer renderer;
            public int materialIndex;
        }

        private readonly List<MatTarget> _paintTargets = new List<MatTarget>();
        private readonly List<MatTarget> _rimTargets = new List<MatTarget>();
        private readonly List<MatTarget> _tireTargets = new List<MatTarget>();
        private readonly List<MatTarget> _headlightTargets = new List<MatTarget>();
        private readonly List<MatTarget> _grilleTargets = new List<MatTarget>();
        private readonly List<MatTarget> _fenderTargets = new List<MatTarget>();
        private readonly List<MatTarget> _glassTargets = new List<MatTarget>();
        private readonly List<GameObject> _g63GrilleVariants = new List<GameObject>();

        private MaterialPropertyBlock _propBlock;
        private bool _cached;

        private TextMeshPro _frontPlateTmp;
        private TextMeshPro _rearPlateTmp;
        private TextMeshPro _rearGlassTmp;
        private GameObject _frontPlateBg;
        private GameObject _rearPlateBg;

        public string ResolvedVehicleId
        {
            get
            {
                if (!string.IsNullOrEmpty(vehicleIdOverride)) return vehicleIdOverride;
                return gameObject.name.Replace("(Clone)", "").Replace("Showcase_", "").Trim();
            }
        }

        private void Awake()
        {
            CacheTargets();
        }

        private void Start()
        {
            var saved = VehicleCustomizationStore.Load(ResolvedVehicleId);
            ApplyCustomization(saved);

            if (carController == null) carController = GetComponent<CarController>();
            if (carController != null && carController.enabled)
            {
                int driveIdx = PlayerPrefs.GetInt(DrivePrefKey, 0);
                ApplyDrivetrain(driveIdx);
            }
        }

        public void ApplyPaint(int paintIdx)
        {
            if (!_cached) CacheTargets();
            int clamped = Mathf.Clamp(paintIdx, 0, VehicleCustomizationCatalog.BodyColors.Length - 1);
            ApplyColorToTargets(_paintTargets, VehicleCustomizationCatalog.BodyColors[clamped], 0.18f, 0.84f);
        }

        public void ApplyDrivetrain(int driveIdx)
        {
            if (carController == null) carController = GetComponent<CarController>();
            if (carController != null)
            {
                carController.SetDriveType(driveIdx == 1 ? DriveType.RearWheelDrive : DriveType.AllWheelDrive);
            }
        }

        public void ApplyCustomization(VehicleCustomizationData data)
        {
            if (data == null) return;
            if (!_cached) CacheTargets();

            // 1. Body Color
            int cIdx = Mathf.Clamp(data.bodyColorIndex, 0, VehicleCustomizationCatalog.BodyColors.Length - 1);
            ApplyColorToTargets(_paintTargets, VehicleCustomizationCatalog.BodyColors[cIdx], 0.18f, 0.84f);

            // 2. Alloy Wheels
            int rIdx = Mathf.Clamp(data.alloyIndex, 0, VehicleCustomizationCatalog.AlloyWheelColors.Length - 1);
            float rimMet = rIdx == 1 ? 0.25f : (rIdx == 4 ? 0.96f : 0.85f);
            float rimSmooth = rIdx == 1 ? 0.35f : (rIdx == 4 ? 0.94f : 0.80f);
            ApplyColorToTargets(_rimTargets, VehicleCustomizationCatalog.AlloyWheelColors[rIdx], rimMet, rimSmooth);

            // 3. Tires
            int tIdx = Mathf.Clamp(data.tireIndex, 0, VehicleCustomizationCatalog.TireColors.Length - 1);
            float tireSmooth = tIdx == 0 ? 0.22f : (tIdx == 1 ? 0.15f : 0.08f);
            ApplyColorToTargets(_tireTargets, VehicleCustomizationCatalog.TireColors[tIdx], 0.0f, tireSmooth);

            // 4. Headlights
            int hIdx = Mathf.Clamp(data.headlightIndex, 0, VehicleCustomizationCatalog.HeadlightColors.Length - 1);
            Color hCol = VehicleCustomizationCatalog.HeadlightColors[hIdx];
            ApplyHeadlightTint(hCol);

            // 5. Front Grille
            if (_g63GrilleVariants.Count > 0)
            {
                int activeG = Mathf.Clamp(data.grilleIndex, 0, _g63GrilleVariants.Count - 1);
                for (int i = 0; i < _g63GrilleVariants.Count; i++)
                {
                    if (_g63GrilleVariants[i] != null)
                        _g63GrilleVariants[i].SetActive(i == activeG);
                }
            }
            else if (_grilleTargets.Count > 0)
            {
                Color gCol = data.grilleIndex switch
                {
                    1 => new Color(0.10f, 0.10f, 0.11f),
                    2 => new Color(0.86f, 0.88f, 0.90f),
                    3 => new Color(0.22f, 0.24f, 0.26f),
                    _ => new Color(0.30f, 0.32f, 0.35f)
                };
                float gMet = data.grilleIndex == 2 ? 0.92f : 0.25f;
                float gSmooth = data.grilleIndex == 2 ? 0.90f : 0.35f;
                ApplyColorToTargets(_grilleTargets, gCol, gMet, gSmooth);
            }

            // 6. Window Tint (ensure URP Transparent surface so alpha actually tints/clears)
            int wIdx = Mathf.Clamp(data.windowTintIndex, 0, VehicleCustomizationCatalog.WindowTintAlphas.Length - 1);
            float alpha = VehicleCustomizationCatalog.WindowTintAlphas[wIdx];
            ApplyGlassTint(_glassTargets, new Color(0.04f, 0.06f, 0.08f, alpha));

            // 6b. Fender
            if (_fenderTargets.Count > 0)
            {
                Color fCol = data.fenderIndex switch
                {
                    1 => new Color(0.08f, 0.08f, 0.09f),
                    2 => new Color(0.22f, 0.24f, 0.26f),
                    3 => new Color(0.14f, 0.14f, 0.12f),
                    _ => new Color(0.12f, 0.12f, 0.13f)
                };
                float fSmooth = data.fenderIndex == 1 ? 0.85f : 0.25f;
                ApplyColorToTargets(_fenderTargets, fCol, 0.15f, fSmooth);
            }

            // 7. Number Plates & Rear Window Text
            UpdatePlateAndGlassTexts(data.numberPlateText, data.rearWindowText);
        }

        private void ApplyColorToTargets(List<MatTarget> targets, Color c, float metallic, float smoothness)
        {
            if (targets.Count == 0) return;
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            _propBlock.Clear();
            _propBlock.SetColor(BaseColorId, c);
            _propBlock.SetColor(ColorId, c);
            _propBlock.SetFloat(MetallicId, metallic);
            _propBlock.SetFloat(SmoothnessId, smoothness);

            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t.renderer != null)
                    t.renderer.SetPropertyBlock(_propBlock, t.materialIndex);
            }
        }

        private void ApplyGlassTint(List<MatTarget> targets, Color c)
        {
            if (targets.Count == 0) return;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t.renderer == null) continue;
                var mats = Application.isPlaying ? t.renderer.materials : t.renderer.sharedMaterials;
                if (t.materialIndex >= mats.Length || mats[t.materialIndex] == null) continue;
                var mat = mats[t.materialIndex];
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, c);
                if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, c);
            }
        }

        private void ApplyHeadlightTint(Color c)
        {
            if (_headlightTargets.Count == 0) return;
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            _propBlock.Clear();
            _propBlock.SetColor(BaseColorId, c);
            _propBlock.SetColor(ColorId, c);
            _propBlock.SetColor(EmissionColorId, c * 1.35f);

            for (int i = 0; i < _headlightTargets.Count; i++)
            {
                var t = _headlightTargets[i];
                if (t.renderer != null)
                    t.renderer.SetPropertyBlock(_propBlock, t.materialIndex);
            }
        }

        private void UpdatePlateAndGlassTexts(string plateText, string rearText)
        {
            EnsureTextOverlays();
            string cleanPlate = string.IsNullOrWhiteSpace(plateText) ? "" : plateText.Trim().ToUpperInvariant();
            bool showPlate = !string.IsNullOrEmpty(cleanPlate);

            if (_frontPlateBg != null) _frontPlateBg.SetActive(showPlate);
            if (_rearPlateBg != null) _rearPlateBg.SetActive(showPlate);
            if (_frontPlateTmp != null) _frontPlateTmp.text = cleanPlate;
            if (_rearPlateTmp != null) _rearPlateTmp.text = cleanPlate;

            if (_rearGlassTmp != null)
            {
                string cleanRear = string.IsNullOrWhiteSpace(rearText) ? "" : rearText.Trim().ToUpperInvariant();
                _rearGlassTmp.gameObject.SetActive(!string.IsNullOrEmpty(cleanRear));
                _rearGlassTmp.text = cleanRear;
            }
        }

        private void EnsureTextOverlays()
        {
            if (_frontPlateTmp != null && _rearPlateTmp != null && _rearGlassTmp != null) return;

            // Compute rotation-independent local-space vehicle bounds from active exterior MeshFilters
            Bounds localBounds = new Bounds(Vector3.up * 0.9f, new Vector3(1.8f, 1.6f, 4.2f));
            bool hasBounds = false;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(false))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                string n = mr.name.ToLowerInvariant();
                if (n.Contains("shadow") || n.Contains("plate") || n.Contains("rearwindow") || n.Contains("lod1") || n.Contains("lod2")) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = transform.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                Vector3 s = Vector3.Scale(mb.size, mf.transform.lossyScale);
                if (Mathf.Abs(s.x) > 8f || Mathf.Abs(s.y) > 8f || Mathf.Abs(s.z) > 12f) continue;
                Bounds lb = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                if (!hasBounds) { localBounds = lb; hasBounds = true; }
                else localBounds.Encapsulate(lb);
            }

            float frontZ = Mathf.Clamp(localBounds.max.z - 0.06f, 1.45f, 3.20f);
            float rearZ = Mathf.Clamp(localBounds.min.z + 0.08f, -3.20f, -1.45f);
            float minY = Mathf.Max(0.05f, localBounds.min.y);
            float height = Mathf.Max(1.1f, localBounds.max.y - minY);
            float plateY = Mathf.Clamp(minY + height * 0.26f, 0.38f, 0.68f);
            float glassY = Mathf.Clamp(minY + height * 0.78f, 1.05f, 1.85f);
            float glassZ = localBounds.min.z + localBounds.size.z * 0.14f;

            (_frontPlateBg, _frontPlateTmp) = CreatePlateOverlay("FrontNumberPlate",
                new Vector3(0f, plateY, frontZ), Quaternion.Euler(0f, 180f, 0f));
            (_rearPlateBg, _rearPlateTmp) = CreatePlateOverlay("RearNumberPlate",
                new Vector3(0f, plateY, rearZ), Quaternion.identity);

            var glassGo = new GameObject("RearWindowCustomText");
            glassGo.transform.SetParent(transform, false);
            glassGo.transform.localPosition = new Vector3(0f, glassY, glassZ);
            glassGo.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            _rearGlassTmp = glassGo.AddComponent<TextMeshPro>();
            _rearGlassTmp.alignment = TextAlignmentOptions.Center;
            _rearGlassTmp.enableAutoSizing = true;
            _rearGlassTmp.fontSizeMin = 0.8f;
            _rearGlassTmp.fontSizeMax = 2.4f;
            _rearGlassTmp.color = new Color(0.96f, 0.96f, 0.98f, 0.96f);
            _rearGlassTmp.rectTransform.sizeDelta = new Vector2(1.45f, 0.45f);
        }

        private (GameObject bg, TextMeshPro tmp) CreatePlateOverlay(string goName, Vector3 localPos, Quaternion localRot)
        {
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = goName;
            var col = bg.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            bg.transform.SetParent(transform, false);
            bg.transform.localPosition = localPos;
            bg.transform.localRotation = localRot;
            bg.transform.localScale = new Vector3(0.48f, 0.115f, 1f);

            var mr = bg.GetComponent<MeshRenderer>();
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = new Material(unlit);
            mat.SetColor(BaseColorId, new Color(0.95f, 0.95f, 0.93f, 1f));
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var txtGo = new GameObject("PlateText");
            txtGo.transform.SetParent(bg.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.3f;
            tmp.fontSizeMax = 0.85f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.08f, 0.08f, 0.10f, 1f);
            tmp.rectTransform.sizeDelta = new Vector2(0.95f, 0.85f);
            return (bg, tmp);
        }

        private void CacheTargets()
        {
            _cached = true;
            _paintTargets.Clear();
            _rimTargets.Clear();
            _tireTargets.Clear();
            _headlightTargets.Clear();
            _grilleTargets.Clear();
            _fenderTargets.Clear();
            _glassTargets.Clear();
            _g63GrilleVariants.Clear();

            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                string goLower = mr.name.ToLowerInvariant();
                if (goLower.Contains("grille") && goLower.Contains("a_material"))
                {
                    _g63GrilleVariants.Add(mr.gameObject);
                }

                if (!mr.enabled) continue;
                var mats = mr.sharedMaterials;
                if (mats == null) continue;

                for (int s = 0; s < mats.Length; s++)
                {
                    Material sm = mats[s];
                    if (sm == null) continue;

                    if (bodyMaterial != null && sm == bodyMaterial)
                    {
                        _paintTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    string mn = sm.name.ToLowerInvariant();
                    bool isInterior = mn.Contains("interior") || mn.Contains("int_") || mn.Contains("_int_") ||
                                      mn.Contains("leather") || mn.Contains("seat") || mn.Contains("dash") ||
                                      mn.Contains("carpet") || mn.Contains("needle") || mn.Contains("speedo") ||
                                      mn.Contains("steer") || mn.Contains("pedal") || mn.Contains("belt");

                    if (mn.Contains("glass") || mn.Contains("window") || mn.Contains("windshield") || mn.Contains("sunroof"))
                    {
                        if (!mn.Contains("light") && !mn.Contains("lamp") && !mn.Contains("plass"))
                            _glassTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    if (mn.Contains("headlight") || mn.Contains("tharlights") || mn.Contains("glows") ||
                        mn.Contains("lights_plass") || mn.Contains("front light") || mn.Contains("foglight"))
                    {
                        _headlightTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    if (mn.Contains("tire") || mn.Contains("tyre") || mn.Contains("wheel_rubber") ||
                        mn.Contains("roda.0") || mn.Contains("wheel_rf.1") || mn.Contains("wheel_rf.2") || mn.Contains("rubber"))
                    {
                        _tireTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    if (mn.Contains("rim") || mn.Contains("wheel_rf.0") || mn.Contains("wheel_rf.3") || mn.Contains("roda.1") ||
                        (goLower.Contains("wheel") && (mn.Contains("chrome") || mn.Contains("metal") || mn.Contains("silver"))))
                    {
                        _rimTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    if (mn.Contains("grill") || goLower.Contains("grill") || mn.Contains("radiator") ||
                        goLower.Contains("slat") || mn.Contains("chrome") || mn.Contains("ext_1") ||
                        mn.Contains("grade.") || mn.Contains("hilux_mb01"))
                    {
                        if (!isInterior)
                            _grilleTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    if (!isInterior && (mn.Contains("fender") || goLower.Contains("fender") || mn.Contains("arch") ||
                        goLower.Contains("flare") || mn.Contains("cladding") || mn.Contains("blacktrim") ||
                        mn.Contains("thartrim") || mn.Contains("bumper") || mn.Contains("ext_chassis") ||
                        mn.Contains("chass_partss") || mn.Contains("trim") || mn.Contains("plastic") ||
                        mn.Contains("matte") || mn.Contains("black") || mn.Contains("dark") ||
                        mn.Contains("chassis") || mn.Contains("frame") || mn.Contains("carbon") ||
                        mn.Contains("secondary") || mn.Contains("underbody") || mn.Contains("mud") ||
                        mn.Contains("boot_ok") || mn.Contains("hilux_mb02")))
                    {
                        _fenderTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    bool isBodyPaint = mn.Contains("carpaaint") || mn.Contains("coloured_material") ||
                                       mn.Contains("varnish") || mn.Contains("paint") || mn.Contains("tharbody") ||
                                       mn.Contains("carpaint") || mn.Contains("bolero") ||
                                       mn == "primary" || mn == "primary.001" ||
                                       mn.Contains("jimny_color_m08") || mn.Contains("jimny_color_m07") || mn.Contains("jimny_color_f03");

                    bool isExcluded = isInterior || mn.Contains("chrome") || mn.Contains("light") ||
                                      mn.Contains("plastic") || mn.Contains("trim") || mn.Contains("decal") || mn.Contains("badge");

                    if (isBodyPaint && !isExcluded)
                    {
                        _paintTargets.Add(new MatTarget { renderer = mr, materialIndex = s });
                    }
                }
            }

            // Ensure Fender, Grille, and Tire tabs ALWAYS have valid exterior material targets even on batched multi-submesh Body_LOD0
            if (_fenderTargets.Count == 0 && _grilleTargets.Count > 0)
                _fenderTargets.AddRange(_grilleTargets);
            if (_grilleTargets.Count == 0 && _fenderTargets.Count > 0)
                _grilleTargets.AddRange(_fenderTargets);
            if (_fenderTargets.Count == 0 && _paintTargets.Count > 0)
                _fenderTargets.AddRange(_paintTargets);
            if (_grilleTargets.Count == 0 && _paintTargets.Count > 0)
                _grilleTargets.AddRange(_paintTargets);
            if (_tireTargets.Count == 0 && _rimTargets.Count > 0)
                _tireTargets.AddRange(_rimTargets);
        }
    }
}
