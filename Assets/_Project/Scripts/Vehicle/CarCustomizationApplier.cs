using System.Collections.Generic;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Applies saved Thar paint color (via MaterialPropertyBlock so shared material assets stay untouched)
    /// and drivetrain choice (4x4 AWD vs RWD) from PlayerPrefs.
    /// </summary>
    public class CarCustomizationApplier : MonoBehaviour
    {
        public const string PaintPrefKey = "HillDrive_PaintIndex";
        public const string DrivePrefKey = "HillDrive_DriveIndex";

        public static readonly Color[] PaintPalette =
        {
            new Color(0.66f, 0.11f, 0.11f), // Crimson Red
            new Color(0.11f, 0.11f, 0.12f), // Matte Black
            new Color(0.22f, 0.28f, 0.17f), // Himalayan Olive
            new Color(0.88f, 0.89f, 0.90f), // Arctic White
            new Color(0.68f, 0.58f, 0.42f)  // Desert Sand
        };

        public static readonly string[] PaintNames =
        {
            "CRIMSON RED", "MATTE BLACK", "OLIVE GREEN", "ARCTIC WHITE", "DESERT SAND"
        };

        [SerializeField] private Material bodyMaterial;
        [SerializeField] private CarController carController;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private struct PaintTarget
        {
            public MeshRenderer renderer;
            public int materialIndex;
        }

        private readonly List<PaintTarget> _paintTargets = new List<PaintTarget>();
        private MaterialPropertyBlock _propBlock;

        private void Awake()
        {
            CachePaintRenderers();
        }

        private void Start()
        {
            int paintIdx = Mathf.Clamp(PlayerPrefs.GetInt(PaintPrefKey, 0), 0, PaintPalette.Length - 1);
            ApplyPaint(paintIdx);

            if (carController == null) carController = GetComponent<CarController>();
            if (carController != null && carController.enabled)
            {
                int driveIdx = PlayerPrefs.GetInt(DrivePrefKey, 0);
                ApplyDrivetrain(driveIdx);
            }
        }

        public void ApplyPaint(int paintIdx)
        {
            if (_paintTargets.Count == 0) CachePaintRenderers();
            if (_paintTargets.Count == 0) return;

            int clamped = Mathf.Clamp(paintIdx, 0, PaintPalette.Length - 1);
            Color c = PaintPalette[clamped];

            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            _propBlock.SetColor(BaseColorId, c);
            _propBlock.SetColor(ColorId, c);

            for (int i = 0; i < _paintTargets.Count; i++)
            {
                var t = _paintTargets[i];
                if (t.renderer != null)
                    t.renderer.SetPropertyBlock(_propBlock, t.materialIndex);
            }
        }

        public void ApplyDrivetrain(int driveIdx)
        {
            if (carController == null) carController = GetComponent<CarController>();
            if (carController != null)
            {
                carController.SetDriveType(driveIdx == 1 ? DriveType.RearWheelDrive : DriveType.AllWheelDrive);
            }
        }

        private void CachePaintRenderers()
        {
            _paintTargets.Clear();
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.enabled) continue;
                var mats = mr.sharedMaterials;
                if (mats == null) continue;

                for (int s = 0; s < mats.Length; s++)
                {
                    Material sm = mats[s];
                    if (sm == null) continue;

                    if (bodyMaterial != null)
                    {
                        if (sm == bodyMaterial)
                            _paintTargets.Add(new PaintTarget { renderer = mr, materialIndex = s });
                        continue;
                    }

                    string mn = sm.name;
                    bool isBodyPaint = mn.Contains("CarPaaint") || mn.Contains("Coloured_Material") ||
                                       mn.Contains("varnish") || mn.Contains("Paint") ||
                                       mn.Contains("carpaint") || mn.Contains("Bolero");
                    bool isExcluded = mn.Contains("Glass") || mn.Contains("glass") || mn.Contains("Tire") ||
                                      mn.Contains("tire") || mn.Contains("Chrome") || mn.Contains("chrome") ||
                                      mn.Contains("Light") || mn.Contains("light");
                    if (isBodyPaint && !isExcluded)
                    {
                        _paintTargets.Add(new PaintTarget { renderer = mr, materialIndex = s });
                    }
                }
            }
        }
    }
}
