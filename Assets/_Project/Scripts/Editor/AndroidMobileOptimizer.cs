using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using HillDrive.Environment;

namespace HillDrive.Editor
{
    /// <summary>
    /// Phase 8: Comprehensive Android Mobile Performance Optimizer.
    /// Applies:
    /// 1. GPU instancing on all materials to eliminate redundant draw calls.
    /// 2. Mobile ASTC texture compression.
    /// 3. Mobile URP settings (short shadow distance, 1 cascade, 0.9x render scale, HDR off).
    /// 4. Terrain LOD and distance tuning (heightmapPixelError 6.0, treeDistance 320m, detail 75m).
    /// 5. Camera far clip and culling optimization.
    /// 6. 50 Hz physics fixed timestep for rock-solid WheelCollider stability.
    /// </summary>
    public static class AndroidMobileOptimizer
    {
        [MenuItem("HillDrive/5. Apply Android Mobile Optimizations")]
        public static void ApplyAll()
        {
            ApplyGpuInstancingToMaterials();
            ApplyTerrainDetailTuning();
            ApplyCameraOptimization();
            ApplyTextureCompression();
            ApplyMobileUrpSettings();
            ApplyPhysicsAndQuality();
            EnsureQualityPresetControllerInScene();

            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Applied all Phase 8 Android mobile performance optimizations!");
        }

        public static void ApplyGpuInstancingToMaterials()
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials" });
            int count = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null && !mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }
            Debug.Log($"[HillDrive] Enabled GPU Instancing on {count} materials in Assets/_Project/Materials.");
        }

        public static void ApplyTerrainDetailTuning()
        {
            var terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            terrain.heightmapPixelError = 6.0f; // Slashes vertex buffer load on mobile GPUs
            terrain.treeDistance = 320f;        // Avoids rendering distant trees on mobile
            terrain.treeBillboardDistance = 130f;
            terrain.detailObjectDistance = 75f;
            terrain.basemapDistance = 480f;

            EditorUtility.SetDirty(terrain.terrainData);
            EditorUtility.SetDirty(terrain);
            Debug.Log("[HillDrive] Optimized Terrain heightmapPixelError (6.0), treeDistance (320m), and detailObjectDistance (75m).");
        }

        public static void ApplyCameraOptimization()
        {
            var cam = Camera.main;
            if (cam == null) return;

            cam.farClipPlane = 1200f; // Culls distant geometry hidden behind fog
            EditorUtility.SetDirty(cam);
        }

        public static void ApplyTextureCompression()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Textures", "Assets/_Project/UI" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
                androidSettings.overridden = true;
                androidSettings.maxTextureSize = path.Contains("UI") ? 512 : 512;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                androidSettings.compressionQuality = 50;
                importer.SetPlatformTextureSettings(androidSettings);
                importer.SaveAndReimport();
            }
        }

        public static void ApplyMobileUrpSettings()
        {
            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/SourceFiles/Settings/Mobile_RPAsset.asset");
            if (mobileRp == null) return;

            mobileRp.shadowDistance = 55f;
            mobileRp.shadowCascadeCount = 1;
            mobileRp.msaaSampleCount = 1;
            mobileRp.supportsHDR = false;
            mobileRp.renderScale = 0.90f;
            EditorUtility.SetDirty(mobileRp);

            GraphicsSettings.defaultRenderPipeline = mobileRp;
        }

        public static void ApplyPhysicsAndQuality()
        {
            int mobileIdx = System.Array.IndexOf(QualitySettings.names, "Mobile");
            if (mobileIdx >= 0)
            {
                QualitySettings.SetQualityLevel(mobileIdx, true);
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 0.02f; // 50 Hz physics for stable WheelCollider behavior on mobile
        }

        public static void EnsureQualityPresetControllerInScene()
        {
            var existing = Object.FindAnyObjectByType<QualityPresetController>();
            if (existing == null)
            {
                var go = new GameObject("QualityPresetController");
                go.AddComponent<QualityPresetController>();
                Debug.Log("[HillDrive] Added QualityPresetController to active scene.");
            }
        }
    }
}
