using System;
using HillDrive.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HillDrive.Environment
{
    public enum MobileQualityPreset
    {
        BatterySaver30,
        Balanced60,
        HighFidelity60
    }

    /// <summary>
    /// Phase 8: Mobile Quality Presets (Battery Saver 30 FPS, Balanced 45-60 FPS, High Fidelity).
    /// Dynamically modulates real-time shadow distance, terrain mesh geometric detail / pixel error,
    /// tree / vegetation draw distances, target frame rate, and render scale on mobile devices.
    /// </summary>
    public class QualityPresetController : MonoBehaviour
    {
        [Header("Active Preset")]
        [SerializeField] private MobileQualityPreset currentPreset = MobileQualityPreset.Balanced60;

        [Header("Scene References")]
        [SerializeField] private Terrain sceneTerrain;
        [SerializeField] private UniversalRenderPipelineAsset urpAsset;

        public MobileQualityPreset CurrentPreset => currentPreset;

        public string CurrentPresetDisplay => currentPreset switch
        {
            MobileQualityPreset.BatterySaver30 => "LOW (30 FPS)",
            MobileQualityPreset.Balanced60 => "BALANCED (60 FPS)",
            MobileQualityPreset.HighFidelity60 => "HIGH (60 FPS)",
            _ => "BALANCED"
        };

        private void Awake()
        {
            if (sceneTerrain == null) sceneTerrain = Terrain.activeTerrain;
            if (urpAsset == null)
            {
                urpAsset = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            }

            int saved = GameSettings.QualityPreset;
            currentPreset = (MobileQualityPreset)Mathf.Clamp(saved, 0, 2);
            ApplyPreset(currentPreset);
        }

        public void CycleQuality()
        {
            int next = ((int)currentPreset + 1) % 3;
            ApplyPreset((MobileQualityPreset)next);
        }

        public void ApplyPreset(MobileQualityPreset preset)
        {
            currentPreset = preset;
            GameSettings.QualityPreset = (int)preset;

            switch (preset)
            {
                case MobileQualityPreset.BatterySaver30:
                    Application.targetFrameRate = 30;
                    QualitySettings.vSyncCount = 0;
                    if (urpAsset != null)
                    {
                        urpAsset.shadowDistance = 35f;
                        urpAsset.renderScale = 0.80f;
                    }
                    if (sceneTerrain != null)
                    {
                        sceneTerrain.heightmapPixelError = 9f;
                        sceneTerrain.treeDistance = 220f;
                        sceneTerrain.treeBillboardDistance = 100f;
                        sceneTerrain.detailObjectDistance = 50f;
                        sceneTerrain.basemapDistance = 380f;
                    }
                    break;

                case MobileQualityPreset.Balanced60:
                    Application.targetFrameRate = 60;
                    QualitySettings.vSyncCount = 0;
                    if (urpAsset != null)
                    {
                        urpAsset.shadowDistance = 55f;
                        urpAsset.renderScale = 0.90f;
                    }
                    if (sceneTerrain != null)
                    {
                        sceneTerrain.heightmapPixelError = 6f;
                        sceneTerrain.treeDistance = 320f;
                        sceneTerrain.treeBillboardDistance = 130f;
                        sceneTerrain.detailObjectDistance = 75f;
                        sceneTerrain.basemapDistance = 480f;
                    }
                    break;

                case MobileQualityPreset.HighFidelity60:
                    Application.targetFrameRate = 60;
                    QualitySettings.vSyncCount = 0;
                    if (urpAsset != null)
                    {
                        urpAsset.shadowDistance = 80f;
                        urpAsset.renderScale = 1.0f;
                    }
                    if (sceneTerrain != null)
                    {
                        sceneTerrain.heightmapPixelError = 4.5f;
                        sceneTerrain.treeDistance = 450f;
                        sceneTerrain.treeBillboardDistance = 160f;
                        sceneTerrain.detailObjectDistance = 110f;
                        sceneTerrain.basemapDistance = 600f;
                    }
                    break;
            }

            Debug.Log($"[HillDrive] Applied Mobile Quality: {CurrentPresetDisplay}");
        }
    }
}
