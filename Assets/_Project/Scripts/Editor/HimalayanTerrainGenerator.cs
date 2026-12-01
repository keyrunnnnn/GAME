using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HillDrive.Editor
{
    /// <summary>
    /// Generates the 2000x2000 Himalayan foothills terrain (from Assets/Heightmaps if present,
    /// otherwise procedural ridged + Perlin mountain topography), configures terrain layers,
    /// mobile-optimized terrain settings, Himalayan mist fog, directional lighting, and URP volume.
    /// </summary>
    public static class HimalayanTerrainGenerator
    {
        public const int TerrainWidth = 2000;
        public const int TerrainLength = 2000;
        public const int TerrainHeight = 600;
        public const int HeightmapResolution = 1025;
        public const int AlphamapResolution = 512;
        public const int DetailResolution = 512;

        public const string TerrainDataPath = "Assets/_Project/Terrain/HimalayanTerrainData.asset";
        public const string VolumeProfilePath = "Assets/_Project/Terrain/HillDriveVolumeProfile.asset";

        [MenuItem("HillDrive/2. Generate Himalayan Terrain & Atmosphere")]
        public static Terrain GenerateTerrainAndAtmosphere()
        {
            ProceduralAssetFactory.EnsureDirectories();
            if (!File.Exists(Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Grass.png")))
            {
                ProceduralAssetFactory.GenerateAllPlaceholders();
            }

            TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (terrainData == null)
            {
                terrainData = new TerrainData();
                AssetDatabase.CreateAsset(terrainData, TerrainDataPath);
            }

            terrainData.heightmapResolution = HeightmapResolution;
            terrainData.alphamapResolution = AlphamapResolution;
            terrainData.SetDetailResolution(DetailResolution, 16);
            terrainData.size = new Vector3(TerrainWidth, TerrainHeight, TerrainLength);

            float[,] heights = LoadCustomHeightmapFromFolder("Assets/Heightmaps", HeightmapResolution)
                               ?? GenerateProceduralHimalayanHeights(HeightmapResolution);
            terrainData.SetHeights(0, 0, heights);

            SetupTerrainLayers(terrainData);
            SetupPrototypes(terrainData);
            PaintSplatmap(terrainData);

            Terrain terrain = CreateOrUpdateTerrainObject(terrainData);
            ConfigureMobileTerrainSettings(terrain);
            SetupAtmosphereAndLighting();

            EditorUtility.SetDirty(terrainData);
            AssetDatabase.SaveAssets();
            Debug.Log("[HillDrive] Generated Himalayan terrain (2000x2000x600m) and misty atmosphere.");
            return terrain;
        }

        public static float[,] LoadCustomHeightmapFromFolder(string folderPath, int targetRes)
        {
            if (!Directory.Exists(folderPath)) return null;

            string[] rawFiles = Directory.GetFiles(folderPath, "*.raw", SearchOption.AllDirectories);
            if (rawFiles.Length > 0)
            {
                byte[] bytes = File.ReadAllBytes(rawFiles[0]);
                int srcRes = Mathf.RoundToInt(Mathf.Sqrt(bytes.Length / 2f));
                if (srcRes * srcRes * 2 == bytes.Length && srcRes > 16)
                {
                    Debug.Log($"[HillDrive] Loading 16-bit RAW heightmap: {rawFiles[0]} ({srcRes}x{srcRes})");
                    var heights = new float[targetRes, targetRes];
                    for (int y = 0; y < targetRes; y++)
                    {
                        int sy = Mathf.Clamp(Mathf.RoundToInt((float)y / (targetRes - 1) * (srcRes - 1)), 0, srcRes - 1);
                        for (int x = 0; x < targetRes; x++)
                        {
                            int sx = Mathf.Clamp(Mathf.RoundToInt((float)x / (targetRes - 1) * (srcRes - 1)), 0, srcRes - 1);
                            int idx = (sy * srcRes + sx) * 2;
                            ushort val = (ushort)(bytes[idx] | (bytes[idx + 1] << 8));
                            heights[y, x] = val / 65535f;
                        }
                    }
                    return heights;
                }
            }

            string[] pngFiles = Directory.GetFiles(folderPath, "*.png", SearchOption.AllDirectories);
            if (pngFiles.Length > 0)
            {
                byte[] bytes = File.ReadAllBytes(pngFiles[0]);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    Debug.Log($"[HillDrive] Loading PNG heightmap: {pngFiles[0]} ({tex.width}x{tex.height})");
                    var heights = new float[targetRes, targetRes];
                    for (int y = 0; y < targetRes; y++)
                    {
                        float v = (float)y / (targetRes - 1);
                        for (int x = 0; x < targetRes; x++)
                        {
                            float u = (float)x / (targetRes - 1);
                            heights[y, x] = tex.GetPixelBilinear(u, v).grayscale;
                        }
                    }
                    UnityEngine.Object.DestroyImmediate(tex);
                    return heights;
                }
                UnityEngine.Object.DestroyImmediate(tex);
            }

            return null;
        }

        private static float[,] GenerateProceduralHimalayanHeights(int res)
        {
            var heights = new float[res, res];

            for (int y = 0; y < res; y++)
            {
                float nz = (float)y / (res - 1);
                for (int x = 0; x < res; x++)
                {
                    float nx = (float)x / (res - 1);

                    // Diagonal Himalayan ridge rising toward North-East, deep river valley on South-West/South-East
                    float ridgeBias = Mathf.Clamp01(0.14f + 0.52f * nx + 0.42f * nz);
                    float valleyCut = Mathf.Exp(-Mathf.Pow((nx * 0.85f - nz * 0.45f + 0.12f) * 3.1f, 2f)) * 0.22f;

                    // Multi-octave ridged multifractal for sharp Himalayan spurs & ridges
                    float ridged = RidgedFbm(nx * 3.2f + 1.7f, nz * 3.2f + 4.3f, 5);
                    float rolling = Fbm(nx * 2.1f + 9.2f, nz * 2.1f + 3.4f, 4);
                    float detail = Fbm(nx * 14f + 5.1f, nz * 14f + 2.8f, 3) * 0.035f;

                    float h = 0.08f
                              + ridgeBias * 0.42f
                              + ridged * (0.28f + 0.22f * ridgeBias)
                              + rolling * 0.14f
                              + detail
                              - valleyCut;

                    heights[y, x] = Mathf.Clamp01(h);
                }
            }

            // Light 2-pass smoothing so slopes feel natural rather than jagged
            SmoothHeights(heights, res, 2);
            return heights;
        }

        public static void PaintSplatmap(TerrainData terrainData)
        {
            int res = terrainData.alphamapResolution;
            int layerCount = terrainData.terrainLayers.Length;
            if (layerCount < 4) return;

            var splat = new float[res, res, layerCount];
            for (int y = 0; y < res; y++)
            {
                float nz = (float)y / (res - 1);
                for (int x = 0; x < res; x++)
                {
                    float nx = (float)x / (res - 1);
                    float worldH = terrainData.GetInterpolatedHeight(nx, nz);
                    float slope = terrainData.GetSteepness(nx, nz);
                    float noise = Mathf.PerlinNoise(nx * 28f + 1.3f, nz * 28f + 7.9f);

                    // 0 = Grass, 1 = Soil, 2 = Rock/Cliff, 3 = Snow
                    float rock = Mathf.InverseLerp(26f, 42f, slope);
                    float snow = Mathf.InverseLerp(370f, 455f, worldH + (noise - 0.5f) * 45f) * (1f - Mathf.InverseLerp(38f, 52f, slope));
                    float soil = Mathf.Clamp01(0.25f + (noise - 0.45f) * 0.9f) * (1f - snow) * (1f - rock * 0.7f);
                    float grass = Mathf.Clamp01(1f - rock - snow - soil * 0.55f);

                    float sum = grass + soil + rock + snow;
                    if (sum < 0.0001f) { grass = 1f; sum = 1f; }

                    splat[y, x, 0] = grass / sum;
                    splat[y, x, 1] = soil / sum;
                    splat[y, x, 2] = rock / sum;
                    splat[y, x, 3] = snow / sum;
                }
            }

            terrainData.SetAlphamaps(0, 0, splat);
        }

        private static void SetupTerrainLayers(TerrainData terrainData)
        {
            TerrainLayer grass = CreateTerrainLayer("Assets/_Project/Terrain/Layer_Grass.terrainlayer",
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Grass.png"),
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Grass_Normal.png"), 18f);
            TerrainLayer soil = CreateTerrainLayer("Assets/_Project/Terrain/Layer_Soil.terrainlayer",
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Soil.png"),
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Soil_Normal.png"), 14f);
            TerrainLayer rock = CreateTerrainLayer("Assets/_Project/Terrain/Layer_Rock.terrainlayer",
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Rock.png"),
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Rock_Normal.png"), 26f);
            TerrainLayer snow = CreateTerrainLayer("Assets/_Project/Terrain/Layer_Snow.terrainlayer",
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Snow.png"),
                null, 22f);

            terrainData.terrainLayers = new[] { grass, soil, rock, snow };
        }

        private static TerrainLayer CreateTerrainLayer(string assetPath, string texPath, string normalPath, float tileSize)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(assetPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, assetPath);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!string.IsNullOrEmpty(normalPath))
            {
                layer.normalMapTexture = ProceduralAssetFactory.EnsureNormalMapImport(normalPath);
                layer.normalScale = 1.1f;
            }
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.smoothness = 0.08f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static void SetupPrototypes(TerrainData terrainData)
        {
            var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "DeodarPine.prefab"));
            var buranshPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "BuranshTree.prefab"));
            var treeList = new System.Collections.Generic.List<TreePrototype>();
            if (treePrefab != null) treeList.Add(new TreePrototype { prefab = treePrefab, bendFactor = 0.1f });
            if (buranshPrefab != null) treeList.Add(new TreePrototype { prefab = buranshPrefab, bendFactor = 0.15f });
            if (treeList.Count > 0) terrainData.treePrototypes = treeList.ToArray();

            var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                Path.Combine(ProceduralAssetFactory.TerrainTexDir, "GrassClump.png"));
            if (grassTex != null)
            {
                terrainData.detailPrototypes = new[]
                {
                    new DetailPrototype
                    {
                        prototypeTexture = grassTex,
                        renderMode = DetailRenderMode.GrassBillboard,
                        usePrototypeMesh = false,
                        minWidth = 0.7f,
                        maxWidth = 1.4f,
                        minHeight = 0.5f,
                        maxHeight = 1.1f,
                        healthyColor = new Color(0.32f, 0.48f, 0.22f),
                        dryColor = new Color(0.45f, 0.42f, 0.24f),
                        noiseSpread = 0.3f
                    }
                };
            }
            terrainData.RefreshPrototypes();
        }

        private static Terrain CreateOrUpdateTerrainObject(TerrainData terrainData)
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            GameObject go = existing != null ? existing.gameObject : Terrain.CreateTerrainGameObject(terrainData);
            go.name = "HimalayanTerrain";
            go.transform.position = Vector3.zero;
            go.isStatic = true;

            var terrain = go.GetComponent<Terrain>();
            terrain.terrainData = terrainData;
            var collider = go.GetComponent<TerrainCollider>();
            if (collider != null) collider.terrainData = terrainData;

            return terrain;
        }

        public static void ConfigureMobileTerrainSettings(Terrain terrain)
        {
            terrain.heightmapPixelError = 16f;
            terrain.basemapDistance = 240f;
            terrain.treeDistance = 380f;
            terrain.treeBillboardDistance = 75f;
            terrain.treeCrossFadeLength = 15f;
            terrain.treeMaximumFullLODCount = 28;
            terrain.detailObjectDistance = 45f;
            terrain.detailObjectDensity = 0.30f;
            terrain.drawInstanced = true;
            terrain.shadowCastingMode = ShadowCastingMode.On;
        }

        public static void SetupAtmosphereAndLighting()
        {
            Material sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            if (sky != null)
            {
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.68f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.53f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.19f);

            // Himalayan misty distance fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.73f, 0.80f, 0.86f);
            RenderSettings.fogDensity = 0.0018f;

            // Directional Light
            Light dirLight = null;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }
            if (dirLight == null)
            {
                var lgo = new GameObject("Directional Light");
                dirLight = lgo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.transform.rotation = Quaternion.Euler(34f, 132f, 0f);
            dirLight.color = new Color(1.0f, 0.94f, 0.84f);
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.72f;
            dirLight.lightmapBakeType = LightmapBakeType.Mixed;

            // Lightweight mobile URP Volume (Bloom + subtle color grading)
            var volGo = GameObject.Find("PostProcessVolume");
            if (volGo == null) volGo = new GameObject("PostProcessVolume");
            var volume = volGo.GetComponent<Volume>() ?? volGo.AddComponent<Volume>();
            volume.isGlobal = true;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.55f);
            bloom.highQualityFiltering.Override(false);

            if (!profile.TryGet(out ColorAdjustments colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.08f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(8f);

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static float RidgedFbm(float x, float y, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = Mathf.PerlinNoise(x * freq, y * freq);
                float ridge = 1f - Mathf.Abs(n * 2f - 1f);
                ridge *= ridge;
                sum += ridge * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.05f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        private static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, y * freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        private static void SmoothHeights(float[,] h, int res, int passes)
        {
            var tmp = new float[res, res];
            for (int p = 0; p < passes; p++)
            {
                for (int y = 1; y < res - 1; y++)
                {
                    for (int x = 1; x < res - 1; x++)
                    {
                        tmp[y, x] = (h[y, x] * 4f + h[y - 1, x] + h[y + 1, x] + h[y, x - 1] + h[y, x + 1]) / 8f;
                    }
                }
                for (int y = 1; y < res - 1; y++)
                    for (int x = 1; x < res - 1; x++)
                        h[y, x] = tmp[y, x];
            }
        }
    }
}
