using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Controls Thar headlights, brake lights, and reverse lights using emissive materials
    /// and optional mobile-safe front SpotLights.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarLightsController : MonoBehaviour
    {
        [Header("Light Mesh Renderers")]
        [SerializeField] private Renderer[] headlightRenderers;
        [SerializeField] private Renderer[] brakeLightRenderers;
        [SerializeField] private Renderer[] reverseLightRenderers;

        [Header("Optional SpotLight Beams")]
        [SerializeField] private Light[] headlightBeams;

        [Header("Emissive Colors")]
        [SerializeField] private Color headlightBaseColor = new Color(0.95f, 0.92f, 0.82f);
        [SerializeField] private Color headlightEmission = new Color(3.5f, 3.2f, 2.6f);
        [SerializeField] private Color tailBaseColor = new Color(0.55f, 0.05f, 0.05f);
        [SerializeField] private Color tailIdleEmission = new Color(0.45f, 0.03f, 0.03f);
        [SerializeField] private Color brakeEmission = new Color(4.5f, 0.15f, 0.12f);
        [SerializeField] private Color reverseBaseColor = new Color(0.85f, 0.85f, 0.85f);
        [SerializeField] private Color reverseEmission = new Color(2.2f, 2.2f, 2.0f);

        public bool HeadlightsOn { get; private set; }

        private CarController _car;
        private Material _headlightMat;
        private Material _brakeMat;
        private Material _reverseMat;
        private bool _lastBraking;
        private bool _lastReversing;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _car = GetComponent<CarController>();
            AutoDiscoverRenderersIfEmpty();

            _headlightMat = CreateRuntimeLightMaterial("Mat_RuntimeHeadlight", headlightBaseColor);
            _brakeMat = CreateRuntimeLightMaterial("Mat_RuntimeBrakeLight", tailBaseColor);
            _reverseMat = CreateRuntimeLightMaterial("Mat_RuntimeReverseLight", reverseBaseColor);

            AssignMaterial(headlightRenderers, _headlightMat);
            AssignMaterial(brakeLightRenderers, _brakeMat);
            AssignMaterial(reverseLightRenderers, _reverseMat);

            ApplyHeadlights();
            ApplyBrakeAndReverse(true);
        }

        private void Update()
        {
            if (_car == null) return;
            if (_car.IsBraking != _lastBraking || _car.IsReversing != _lastReversing)
            {
                ApplyBrakeAndReverse(false);
            }
        }

        private static bool HasAnyValidRenderer(Renderer[] arr)
        {
            if (arr == null || arr.Length == 0) return false;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] != null && arr[i].gameObject.activeInHierarchy) return true;
            return false;
        }

        private void AutoDiscoverRenderersIfEmpty()
        {
            bool needHead = !HasAnyValidRenderer(headlightRenderers);
            bool needBrake = !HasAnyValidRenderer(brakeLightRenderers);
            bool needRev = !HasAnyValidRenderer(reverseLightRenderers);
            AlignHeadlightBeamsToVehicleBounds();
            if (!needHead && !needBrake && !needRev) return;

            var heads = new System.Collections.Generic.List<Renderer>();
            var brakes = new System.Collections.Generic.List<Renderer>();
            var revs = new System.Collections.Generic.List<Renderer>();

            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                string matNames = "";
                if (r.sharedMaterials != null)
                {
                    foreach (var m in r.sharedMaterials)
                        if (m != null) matNames += " " + m.name.ToLowerInvariant();
                }

                if (needHead && (n.Contains("headlight") || n.Contains("head_light") || n.Contains("frontlight") || n.Contains("tharlights") || matNames.Contains("headlight") || matNames.Contains("tharlights") || matNames.Contains("lights_plass")))
                    heads.Add(r);
                else if (needBrake && (n.Contains("brakelight") || n.Contains("taillight") || n.Contains("tail_light") || n.Contains("rearlight") || matNames.Contains("brake") || matNames.Contains("tail") || matNames.Contains("stop_light")))
                    brakes.Add(r);
                else if (needRev && (n.Contains("reverselight") || n.Contains("backuplight") || matNames.Contains("reverse")))
                    revs.Add(r);
            }

            // Guaranteed visible emissive lens fallback if prefab has fused/unnamed light meshes
            if (needHead && heads.Count == 0)
                heads.AddRange(CreateFallbackLightLenses("RuntimeHeadlightLens", isFront: true));
            if (needBrake && brakes.Count == 0)
                brakes.AddRange(CreateFallbackLightLenses("RuntimeBrakeLightLens", isFront: false));

            if (needHead && heads.Count > 0) headlightRenderers = heads.ToArray();
            if (needBrake && brakes.Count > 0) brakeLightRenderers = brakes.ToArray();
            if (needRev && revs.Count > 0) reverseLightRenderers = revs.ToArray();
        }

        private void AlignHeadlightBeamsToVehicleBounds()
        {
            if (headlightBeams == null || headlightBeams.Length < 2) return;
            if (gameObject.name.Contains("TharCar")) return;
            Bounds b = ComputeLocalMeshBounds();
            float x = b.extents.x * 0.68f;
            float y = b.min.y + b.size.y * 0.45f;
            float z = b.max.z - 0.05f;
            if (headlightBeams[0] != null) headlightBeams[0].transform.localPosition = new Vector3(-x, y, z);
            if (headlightBeams[1] != null) headlightBeams[1].transform.localPosition = new Vector3(x, y, z);
        }

        private Bounds ComputeLocalMeshBounds()
        {
            Bounds b = new Bounds(Vector3.up * 0.9f, new Vector3(1.8f, 1.6f, 4.1f));
            bool hasB = false;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = transform.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                Vector3 s = Vector3.Scale(mb.size, mf.transform.lossyScale);
                Bounds lb = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                if (!hasB) { b = lb; hasB = true; } else b.Encapsulate(lb);
            }
            return b;
        }

        private Renderer[] CreateFallbackLightLenses(string prefix, bool isFront)
        {
            Bounds b = ComputeLocalMeshBounds();

            float x = b.extents.x * 0.72f;
            float y = b.min.y + b.size.y * (isFront ? 0.44f : 0.46f);
            float z = isFront ? (b.max.z - 0.04f) : (b.min.z + 0.05f);
            Vector3 scale = isFront ? new Vector3(0.28f, 0.16f, 0.06f) : new Vector3(0.26f, 0.14f, 0.06f);

            var list = new Renderer[2];
            for (int side = 0; side < 2; side++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"{prefix}_{(side == 0 ? "L" : "R")}";
                var col = go.GetComponent<Collider>();
                if (col != null) DestroyImmediate(col);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(side == 0 ? -x : x, y, z);
                go.transform.localScale = scale;
                var mr = go.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                list[side] = mr;
            }
            return list;
        }

        public void ToggleHeadlights()
        {
            SetHeadlights(!HeadlightsOn);
        }

        public void SetHeadlights(bool enabled)
        {
            HeadlightsOn = enabled;
            ApplyHeadlights();
            ApplyBrakeAndReverse(true);
        }

        private void ApplyHeadlights()
        {
            if (_headlightMat != null)
            {
                SetEmission(_headlightMat, HeadlightsOn ? headlightEmission : Color.black);
            }

            if (headlightBeams != null)
            {
                foreach (var l in headlightBeams)
                {
                    if (l != null) l.enabled = HeadlightsOn;
                }
            }
        }

        private void ApplyBrakeAndReverse(bool force)
        {
            bool braking = _car != null && _car.IsBraking;
            bool reversing = _car != null && _car.IsReversing;
            if (!force && braking == _lastBraking && reversing == _lastReversing) return;

            _lastBraking = braking;
            _lastReversing = reversing;

            if (_brakeMat != null)
            {
                Color emit = braking ? brakeEmission : (HeadlightsOn ? tailIdleEmission : Color.black);
                SetEmission(_brakeMat, emit);
            }

            if (_reverseMat != null)
            {
                SetEmission(_reverseMat, reversing ? reverseEmission : Color.black);
            }
        }

        private static Material CreateRuntimeLightMaterial(string name, Color baseColor)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(urpLit) { name = name };
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            mat.EnableKeyword("_EMISSION");
            return mat;
        }

        private static void AssignMaterial(Renderer[] renderers, Material mat)
        {
            if (renderers == null || mat == null) return;
            foreach (var r in renderers)
            {
                if (r != null) r.sharedMaterial = mat;
            }
        }

        private static void SetEmission(Material mat, Color color)
        {
            if (color.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, color);
            }
            else
            {
                mat.SetColor(EmissionColorId, Color.black);
            }
        }
    }
}
