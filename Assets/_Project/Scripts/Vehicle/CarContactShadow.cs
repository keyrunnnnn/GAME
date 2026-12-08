using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Renders a lightweight, grounded ambient-occlusion contact shadow directly beneath the vehicle
    /// so cars look solidly planted on mountain roads even on mobile devices with medium shadow resolution.
    /// </summary>
    public class CarContactShadow : MonoBehaviour
    {
        [SerializeField] private float width = 2.35f;
        [SerializeField] private float length = 4.65f;
        [SerializeField] private float hoverOffset = 0.045f;
        [SerializeField] private float maxRayDistance = 2.2f;
        [SerializeField] private float shadowOpacity = 0.68f;

        private Transform _shadowQuad;
        private Material _shadowMat;
        private static Texture2D _sharedSoftShadowTex;

        private void Start()
        {
            BuildShadowQuad();
        }

        private void BuildShadowQuad()
        {
            if (_shadowQuad != null) return;

            if (_sharedSoftShadowTex == null)
            {
                _sharedSoftShadowTex = GenerateSoftRoundedShadowTexture(128, 128);
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "VehicleContactShadow";
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            _shadowQuad = go.transform;
            _shadowQuad.SetParent(transform, false);
            _shadowQuad.localPosition = new Vector3(0f, hoverOffset, 0f);
            _shadowQuad.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _shadowQuad.localScale = new Vector3(width, length, 1f);

            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = Shader.Find("Unlit/Transparent");
            _shadowMat = new Material(urpUnlit);
            _shadowMat.SetTexture("_BaseMap", _sharedSoftShadowTex);
            _shadowMat.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.05f, shadowOpacity));

            // Configure URP transparent surface
            _shadowMat.SetFloat("_Surface", 1f);
            _shadowMat.SetFloat("_Blend", 0f);
            _shadowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _shadowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _shadowMat.SetFloat("_ZWrite", 0f);
            _shadowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _shadowMat.renderQueue = 2950;

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _shadowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void LateUpdate()
        {
            if (_shadowQuad == null) return;

            Vector3 origin = transform.position + transform.up * 0.65f;
            int mask = ~(1 << gameObject.layer);
            if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, maxRayDistance, mask, QueryTriggerInteraction.Ignore))
            {
                _shadowQuad.position = hit.point + hit.normal * hoverOffset;
                Vector3 projFwd = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                if (projFwd.sqrMagnitude > 0.001f)
                {
                    _shadowQuad.rotation = Quaternion.LookRotation(projFwd, hit.normal) * Quaternion.Euler(90f, 0f, 0f);
                }

                float heightFade = 1f - Mathf.Clamp01((hit.distance - 0.55f) / 1.4f);
                if (_shadowMat != null)
                {
                    _shadowMat.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.05f, shadowOpacity * heightFade));
                }
                _shadowQuad.gameObject.SetActive(heightFade > 0.02f);
            }
            else
            {
                _shadowQuad.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_shadowMat != null) Destroy(_shadowMat);
        }

        private static Texture2D GenerateSoftRoundedShadowTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = ((y + 0.5f) / h) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = ((x + 0.5f) / w) * 2f - 1f;
                    // Rounded box SDF for realistic SUV underbody AO footprint
                    float bx = Mathf.Max(0f, Mathf.Abs(nx) - 0.34f) / 0.66f;
                    float by = Mathf.Max(0f, Mathf.Abs(ny) - 0.44f) / 0.56f;
                    float dist = Mathf.Sqrt(bx * bx + by * by);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.85f);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
