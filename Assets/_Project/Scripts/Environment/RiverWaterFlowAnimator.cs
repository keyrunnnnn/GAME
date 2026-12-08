using UnityEngine;

namespace HillDrive.Environment
{
    /// <summary>
    /// Phase 6: Mobile-friendly flowing river water animator.
    /// Drives wave oscillations, UV flow vectors, and foam crest animations
    /// on the stream crossing water plane.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class RiverWaterFlowAnimator : MonoBehaviour
    {
        [Header("River Flow & Animation")]
        [Tooltip("Flow velocity along the river channel (m/s).")]
        [SerializeField] private float flowSpeed = 1.35f;

        [Tooltip("2D direction vector of river flow across the plane UV space.")]
        [SerializeField] private Vector2 flowDirection = new Vector2(0f, 1f);

        [Tooltip("Wave scale frequency multiplier.")]
        [SerializeField] private float waveScale = 3.5f;

        [Tooltip("Foam crest threshold on turbulent ripples (0..1).")]
        [Range(0f, 1f)]
        [SerializeField] private float foamThreshold = 0.62f;

        [Header("Visual Colors")]
        [SerializeField] private Color shallowWaterColor = new Color(0.16f, 0.58f, 0.66f, 0.82f);
        [SerializeField] private Color deepWaterColor = new Color(0.06f, 0.26f, 0.38f, 0.94f);
        [SerializeField] private Color foamColor = new Color(0.92f, 0.97f, 1.00f, 0.90f);

        private MeshRenderer _renderer;
        private Material _materialInstance;
        private Vector2 _currentOffset;

        private static readonly int FlowSpeedId = Shader.PropertyToID("_FlowSpeed");
        private static readonly int FlowDirectionId = Shader.PropertyToID("_FlowDirection");
        private static readonly int WaveScaleId = Shader.PropertyToID("_WaveScale");
        private static readonly int FoamThresholdId = Shader.PropertyToID("_FoamThreshold");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            if (_renderer != null)
            {
                _materialInstance = _renderer.material;
                ApplyMaterialProperties();
            }
        }

        private void OnValidate()
        {
            if (_materialInstance != null)
            {
                ApplyMaterialProperties();
            }
        }

        public void ApplyMaterialProperties()
        {
            if (_materialInstance == null) return;

            if (_materialInstance.HasProperty(FlowSpeedId))
            {
                int idx = _materialInstance.shader != null ? _materialInstance.shader.FindPropertyIndex("_FlowSpeed") : -1;
                if (idx >= 0 && _materialInstance.shader.GetPropertyType(idx) == UnityEngine.Rendering.ShaderPropertyType.Vector)
                    _materialInstance.SetVector(FlowSpeedId, new Vector4(flowDirection.x * flowSpeed, flowDirection.y * flowSpeed, 0f, 0f));
                else
                    _materialInstance.SetFloat(FlowSpeedId, flowSpeed);
            }
            if (_materialInstance.HasProperty(FlowDirectionId)) _materialInstance.SetVector(FlowDirectionId, new Vector4(flowDirection.x, flowDirection.y, 0, 0));
            if (_materialInstance.HasProperty(WaveScaleId)) _materialInstance.SetFloat(WaveScaleId, waveScale);
            if (_materialInstance.HasProperty(FoamThresholdId)) _materialInstance.SetFloat(FoamThresholdId, foamThreshold);
            if (_materialInstance.HasProperty(BaseColorId)) _materialInstance.SetColor(BaseColorId, shallowWaterColor);
            if (_materialInstance.HasProperty(DeepColorId)) _materialInstance.SetColor(DeepColorId, deepWaterColor);
            if (_materialInstance.HasProperty(FoamColorId)) _materialInstance.SetColor(FoamColorId, foamColor);
        }

        private void Update()
        {
            if (_materialInstance == null) return;

            // Fallback UV scrolling for standard shaders that don't have built-in _Time animation
            if (_materialInstance.HasProperty("_BaseMap"))
            {
                _currentOffset += flowDirection.normalized * (flowSpeed * 0.15f * Time.deltaTime);
                _currentOffset.x = Mathf.Repeat(_currentOffset.x, 1f);
                _currentOffset.y = Mathf.Repeat(_currentOffset.y, 1f);
                _materialInstance.SetTextureOffset("_BaseMap", _currentOffset);
            }
        }

        private void OnDestroy()
        {
            if (_materialInstance != null)
            {
                Destroy(_materialInstance);
            }
        }
    }
}
