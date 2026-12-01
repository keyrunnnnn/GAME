using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using HillDrive.Environment;

namespace HillDrive.Editor
{
    /// <summary>
    /// Generates clean mobile-ready placeholder textures, WAV audio clips,
    /// and lightweight environment prefabs (Deodar pine tree, crash barrier, retaining wall, rock)
    /// when external CC0 assets are not yet present in the project.
    /// </summary>
    public static class ProceduralAssetFactory
    {
        public const string TexturesDir = "Assets/_Project/Textures";
        public const string TerrainTexDir = "Assets/_Project/Textures/Terrain";
        public const string RoadTexDir = "Assets/_Project/Textures/Road";
        public const string MaterialsDir = "Assets/_Project/Materials";
        public const string EnvPrefabsDir = "Assets/_Project/Prefabs/Environment";
        public const string AudioDir = "Assets/_Project/Audio";
        public const string UiTexDir = "Assets/_Project/UI";

        [MenuItem("HillDrive/1. Generate Placeholder Textures, Audio & Props")]
        public static void GenerateAllPlaceholders()
        {
            EnsureDirectories();
            GenerateTerrainTextures();
            GenerateRoadTextures();
            GenerateSignTextures();
            GenerateUiTextures();
            GenerateAudioPlaceholders();
            CreateEnvironmentPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HillDrive] Generated placeholder textures, audio, and environment prefabs.");
        }

        public static void EnsureDirectories()
        {
            string[] dirs =
            {
                TexturesDir, TerrainTexDir, RoadTexDir, MaterialsDir,
                EnvPrefabsDir, AudioDir, UiTexDir, "Assets/_Project/Terrain"
            };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d))
                    Directory.CreateDirectory(d);
            }
        }

        public static void GenerateTerrainTextures()
        {
            // Grass (Himalayan pine forest floor moss/grass) + Normal
            SaveTileableNoiseWithNormalPng(
                Path.Combine(TerrainTexDir, "Terrain_Grass.png"),
                Path.Combine(TerrainTexDir, "Terrain_Grass_Normal.png"), 512,
                new Color(0.18f, 0.30f, 0.14f), new Color(0.28f, 0.42f, 0.19f),
                scale: 18f, octaves: 4, seed: 101, normalStrength: 2.4f);

            // Soil / Dirt (warm mountain earth + pine needles) + Normal
            SaveTileableNoiseWithNormalPng(
                Path.Combine(TerrainTexDir, "Terrain_Soil.png"),
                Path.Combine(TerrainTexDir, "Terrain_Soil_Normal.png"), 512,
                new Color(0.27f, 0.20f, 0.14f), new Color(0.42f, 0.32f, 0.22f),
                scale: 22f, octaves: 4, seed: 202, normalStrength: 2.8f);

            // Rock / Cliff (layered slate/granite) + Normal
            SaveTileableRockWithNormalPng(
                Path.Combine(TerrainTexDir, "Terrain_Rock.png"),
                Path.Combine(TerrainTexDir, "Terrain_Rock_Normal.png"), 512, seed: 303);

            // High-altitude Snow + subtle Normal
            SaveTileableNoiseWithNormalPng(
                Path.Combine(TerrainTexDir, "Terrain_Snow.png"),
                Path.Combine(TerrainTexDir, "Terrain_Snow_Normal.png"), 512,
                new Color(0.84f, 0.88f, 0.93f), new Color(0.96f, 0.97f, 0.99f),
                scale: 12f, octaves: 3, seed: 404, normalStrength: 1.2f);

            // Grass billboard tuft with alpha
            SaveGrassTuftPng(Path.Combine(TerrainTexDir, "GrassClump.png"), 128);
        }

        public static void GenerateRoadTextures()
        {
            string roadPath = Path.Combine(RoadTexDir, "Road_Asphalt.png");
            const int w = 512;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float grain = TileableFbm(u * 32f, v * 32f, 4, 505);
                    float fine = TileableFbm(u * 96f, v * 96f, 2, 606);

                    // Base weathered mountain asphalt
                    float baseVal = Mathf.Lerp(0.16f, 0.25f, grain * 0.7f + fine * 0.3f);
                    Color c = new Color(baseVal, baseVal, baseVal * 1.03f, 1f);

                    // Gravelly dirty road edges (outer 10% on each side)
                    float edgeDist = Mathf.Min(u, 1f - u);
                    if (edgeDist < 0.11f)
                    {
                        float t = Mathf.InverseLerp(0.11f, 0.02f, edgeDist);
                        Color dirt = new Color(0.36f, 0.30f, 0.23f, 1f);
                        c = Color.Lerp(c, dirt, t * (0.65f + 0.35f * grain));
                    }

                    // Solid white edge lines near u = 0.095 and 0.905
                    if (Mathf.Abs(u - 0.095f) < 0.012f || Mathf.Abs(u - 0.905f) < 0.012f)
                    {
                        c = Color.Lerp(c, new Color(0.86f, 0.86f, 0.84f, 1f), 0.82f - grain * 0.2f);
                    }

                    // Dashed yellow center line (Indian mountain highway style)
                    bool dashOn = (v % 0.5f) < 0.26f;
                    if (dashOn && Mathf.Abs(u - 0.5f) < 0.014f)
                    {
                        c = Color.Lerp(c, new Color(0.92f, 0.74f, 0.18f, 1f), 0.90f - grain * 0.15f);
                    }

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(roadPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            // Road asphalt normal map
            string roadNormalPath = Path.Combine(RoadTexDir, "Road_Asphalt_Normal.png");
            var roadH = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    roadH[y * w + x] = TileableFbm(u * 40f, v * 40f, 3, 505) * 0.7f + TileableFbm(u * 96f, v * 96f, 2, 606) * 0.3f;
                }
            }
            SaveHeightToNormalPng(roadNormalPath, roadH, w, h, 3.0f);
        }

        public static void GenerateSignTextures()
        {
            string signPath = Path.Combine(RoadTexDir, "ChevronSign.png");
            const int w = 256;
            const int h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color yellow = new Color(0.96f, 0.78f, 0.10f);
            Color black = new Color(0.10f, 0.10f, 0.11f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    bool border = u < 0.05f || u > 0.95f || v < 0.05f || v > 0.95f;
                    // Bold black chevron pointing right (material/rotation flips as needed)
                    float chevronDist = Mathf.Abs(v - 0.5f);
                    float stripe = (u * 3.0f - chevronDist * 1.4f + 2.0f) % 1.0f;
                    bool isBlack = border || stripe < 0.45f;
                    pixels[y * w + x] = isBlack ? black : yellow;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(signPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void GenerateUiTextures()
        {
            string wheelPath = Path.Combine(UiTexDir, "SteeringWheel.png");
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(0.5f, 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size) - center;
                    float r = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;

                    float alpha = 0f;
                    Color col = new Color(0.16f, 0.17f, 0.19f, 0f);

                    // Outer rim
                    if (r >= 0.36f && r <= 0.46f)
                    {
                        float rim = 1f - Mathf.Abs(r - 0.41f) / 0.05f;
                        col = Color.Lerp(new Color(0.12f, 0.12f, 0.14f), new Color(0.32f, 0.34f, 0.37f), rim);
                        // Top orange-red center marker
                        if (angle > 80f && angle < 100f)
                            col = new Color(0.92f, 0.35f, 0.15f);
                        alpha = 0.95f;
                    }
                    // Center hub
                    else if (r <= 0.14f)
                    {
                        float hub = 1f - (r / 0.14f);
                        col = Color.Lerp(new Color(0.16f, 0.17f, 0.19f), new Color(0.38f, 0.40f, 0.44f), hub * 0.6f);
                        alpha = 0.95f;
                    }
                    // Three spokes (left 180, right 0, bottom -90)
                    else if (r > 0.12f && r < 0.38f)
                    {
                        bool inLeftSpoke = Mathf.Abs(p.y) < 0.042f && p.x < 0f;
                        bool inRightSpoke = Mathf.Abs(p.y) < 0.042f && p.x > 0f;
                        bool inBottomSpoke = Mathf.Abs(p.x) < 0.048f && p.y < 0f;
                        if (inLeftSpoke || inRightSpoke || inBottomSpoke)
                        {
                            col = new Color(0.24f, 0.26f, 0.29f);
                            alpha = 0.93f;
                        }
                    }

                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(wheelPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static void GenerateAudioPlaceholders()
        {
            // Richer diesel 4x4 SUV idle/rev loop + turbo harmonics
            WriteWav(Path.Combine(AudioDir, "Engine_Loop_Placeholder.wav"), 22050, 2.0f, t =>
            {
                float baseHum = Mathf.Sin(2f * Mathf.PI * 46f * t) * 0.50f;
                float dieselKnock = Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 138f * t) * 0.20f;
                float sub = Mathf.Sin(2f * Mathf.PI * 23f * t) * 0.30f;
                float chug = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 11.5f * t);
                return Mathf.Clamp((baseHum + dieselKnock + sub) * 0.42f * chug, -0.95f, 0.95f);
            });

            // Dual-tone Pahadi SUV/truck horn (0.65s)
            WriteWav(Path.Combine(AudioDir, "Horn_Pahadi.wav"), 22050, 0.65f, t =>
            {
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.65f - t) / 0.06f);
                float toneA = Mathf.Sin(2f * Mathf.PI * 392f * t);
                float toneB = Mathf.Sin(2f * Mathf.PI * 493.88f * t);
                return Mathf.Clamp((toneA * 0.55f + toneB * 0.45f) * 0.52f * env, -0.95f, 0.95f);
            });

            // Heavy suspension / body impact thud (0.35s)
            var impRng = new System.Random(999);
            WriteWav(Path.Combine(AudioDir, "Impact_Thud.wav"), 22050, 0.35f, t =>
            {
                float decay = Mathf.Exp(-t * 14f);
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 42f, t / 0.35f) * t);
                float crunch = (float)(impRng.NextDouble() * 2.0 - 1.0) * 0.45f;
                return Mathf.Clamp((thump * 0.75f + crunch) * decay * 0.85f, -0.95f, 0.95f);
            });

            var rng = new System.Random(707);
            WriteWav(Path.Combine(AudioDir, "Tire_Skid_Placeholder.wav"), 22050, 1.5f, t =>
            {
                float screech = Mathf.Sin(2f * Mathf.PI * 980f * t + 0.4f * Mathf.Sin(2f * Mathf.PI * 37f * t));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                return Mathf.Clamp((screech * 0.35f + noise) * 0.45f, -0.95f, 0.95f);
            });

            WriteWav(Path.Combine(AudioDir, "Dirt_Gravel_Placeholder.wav"), 22050, 1.5f, t =>
            {
                float rumble = Mathf.Sin(2f * Mathf.PI * 42f * t) * 0.25f;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.55f;
                return Mathf.Clamp((rumble + grit) * 0.35f, -0.95f, 0.95f);
            });

            // Phase 6: Water Splash Sound (1.2s rushing splash with noise envelope and water bubbles)
            var splashRng = new System.Random(321);
            WriteWav(Path.Combine(AudioDir, "Water_Splash.wav"), 22050, 1.2f, t =>
            {
                float env = Mathf.Exp(-t * 4.2f);
                float noise = (float)(splashRng.NextDouble() * 2.0 - 1.0);
                float bubble = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(280f, 90f, t / 1.2f) * t) * 0.35f;
                return Mathf.Clamp((noise * 0.65f + bubble) * env * 0.85f, -0.95f, 0.95f);
            });

            // Phase 6: Water Wading / Stream Churning Loop (2.0s loopable churning river water)
            var wadeRng = new System.Random(654);
            WriteWav(Path.Combine(AudioDir, "Water_Wading_Loop.wav"), 22050, 2.0f, t =>
            {
                float surge = 0.70f + 0.30f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float lowChurn = Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.30f + Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.20f;
                float noise = (float)(wadeRng.NextDouble() * 2.0 - 1.0) * 0.50f;
                return Mathf.Clamp((lowChurn + noise) * surge * 0.45f, -0.95f, 0.95f);
            });

            // Phase 6: Engine Water Stall / Intake Hydro-lock choke (1.0s sputter, gasp and stall)
            var stallRng = new System.Random(888);
            WriteWav(Path.Combine(AudioDir, "Engine_Water_Stall.wav"), 22050, 1.0f, t =>
            {
                float chokeEnv = Mathf.Clamp01(1f - t);
                float cough = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(75f, 15f, t) * t) * Mathf.Sin(2f * Mathf.PI * 8f * t);
                float gurgle = (float)(stallRng.NextDouble() * 2.0 - 1.0) * 0.45f * Mathf.Sin(2f * Mathf.PI * 24f * t);
                return Mathf.Clamp((cough * 0.60f + gurgle) * chokeEnv * 0.80f, -0.95f, 0.95f);
            });

            // Phase 7: Mountain Wind Loop (3.0s seamless altitude wind gusts)
            var windRng = new System.Random(444);
            WriteWav(Path.Combine(AudioDir, "Wind_Mountain_Loop.wav"), 22050, 3.0f, t =>
            {
                float gust = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.45f * t + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.9f * t));
                float deepRumble = Mathf.Sin(2f * Mathf.PI * 42f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 68f * t) * 0.20f;
                float hiss = (float)(windRng.NextDouble() * 2.0 - 1.0) * 0.40f;
                float howl = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 310f, gust) * t) * 0.15f * gust;
                return Mathf.Clamp((deepRumble + hiss + howl) * gust * 0.45f, -0.95f, 0.95f);
            });

            // Phase 7: Himalayan Birds Loop (4.0s whistling thrush and monal chirps)
            WriteWav(Path.Combine(AudioDir, "Birds_Himalayan_Loop.wav"), 22050, 4.0f, t =>
            {
                float chirp = 0f;
                if (t >= 0.4f && t <= 0.85f)
                {
                    float p = (t - 0.4f) / 0.45f;
                    float freq = Mathf.Lerp(2200f, 3100f, Mathf.Sin(p * Mathf.PI));
                    float env = Mathf.Sin(p * Mathf.PI);
                    chirp += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
                }
                else if (t >= 1.5f && t <= 1.95f)
                {
                    float p = (t - 1.5f) / 0.45f;
                    float freq = Mathf.Lerp(2600f, 1900f, p);
                    float env = Mathf.Sin(p * Mathf.PI);
                    chirp += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.40f;
                }
                else if (t >= 2.7f && t <= 3.3f)
                {
                    float p = (t - 2.7f) / 0.60f;
                    float trill = Mathf.Sin(2f * Mathf.PI * 18f * t);
                    float freq = 2800f + trill * 250f;
                    float env = Mathf.Sin(p * Mathf.PI);
                    chirp += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.42f;
                }
                return Mathf.Clamp(chirp, -0.95f, 0.95f);
            });

            // Phase 7: Distant Canyon River Rumble (3.0s low roar)
            var rivRng = new System.Random(555);
            WriteWav(Path.Combine(AudioDir, "River_Distant_Rumble.wav"), 22050, 3.0f, t =>
            {
                float deepFlow = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.40f + Mathf.Sin(2f * Mathf.PI * 88f * t) * 0.25f;
                float froth = (float)(rivRng.NextDouble() * 2.0 - 1.0) * 0.35f;
                float surge = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 1.1f * t);
                return Mathf.Clamp((deepFlow + froth) * surge * 0.45f, -0.95f, 0.95f);
            });

            // Phase 7: Cliff Edge Warning Beep (0.35s double pulse alert tone)
            WriteWav(Path.Combine(AudioDir, "Cliff_Edge_Warning_Beep.wav"), 22050, 0.35f, t =>
            {
                float env1 = (t >= 0.02f && t <= 0.14f) ? Mathf.Sin((t - 0.02f) / 0.12f * Mathf.PI) : 0f;
                float env2 = (t >= 0.18f && t <= 0.30f) ? Mathf.Sin((t - 0.18f) / 0.12f * Mathf.PI) : 0f;
                float tone = Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 2220f * t) * 0.4f;
                return Mathf.Clamp(tone * (env1 + env2) * 0.65f, -0.95f, 0.95f);
            });

            // Phase 7: Livestock Moo / Bleat (0.90s formant synthesis)
            WriteWav(Path.Combine(AudioDir, "Livestock_Moo_Bleat.wav"), 22050, 0.90f, t =>
            {
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.90f) * Mathf.PI);
                float f0 = Mathf.Lerp(145f, 115f, t / 0.90f) + Mathf.Sin(2f * Mathf.PI * 6.5f * t) * 4f;
                float h1 = Mathf.Sin(2f * Mathf.PI * f0 * t) * 0.50f;
                float h2 = Mathf.Sin(2f * Mathf.PI * f0 * 2f * t) * 0.30f;
                float h3 = Mathf.Sin(2f * Mathf.PI * f0 * 3f * t) * 0.20f;
                float h4 = Mathf.Sin(2f * Mathf.PI * f0 * 4f * t) * 0.12f;
                return Mathf.Clamp((h1 + h2 + h3 + h4) * env * 0.70f, -0.95f, 0.95f);
            });

            // Phase 7: Soft Shoulder Gravel Crunch Loop (1.5s)
            var shRng = new System.Random(777);
            WriteWav(Path.Combine(AudioDir, "Shoulder_Gravel_Loop.wav"), 22050, 1.5f, t =>
            {
                float rumble = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.30f;
                float grit = (float)(shRng.NextDouble() * 2.0 - 1.0) * 0.60f;
                float burst = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                return Mathf.Clamp((rumble + grit) * burst * 0.42f, -0.95f, 0.95f);
            });
        }

        public static void CreateEnvironmentPrefabs()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material trunkMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_DeodarTrunk.mat"), urpLit, new Color(0.28f, 0.19f, 0.12f), 0.1f, true);
            Material foliageMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_DeodarFoliage.mat"), urpLit, new Color(0.11f, 0.24f, 0.12f), 0.15f, true);
            Material barrierMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_CrashBarrier.mat"), urpLit, new Color(0.76f, 0.78f, 0.80f), 0.45f, true);
            Material barrierPostMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_BarrierPost.mat"), urpLit, new Color(0.90f, 0.68f, 0.14f), 0.25f, true);
            Material stoneWallMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_StoneWall.mat"), urpLit, new Color(0.55f, 0.53f, 0.50f), 0.06f, true);
            Texture2D rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(TerrainTexDir, "Terrain_Rock.png"));
            Texture2D rockNorm = EnsureNormalMapImport(Path.Combine(TerrainTexDir, "Terrain_Rock_Normal.png"));
            if (rockTex != null && stoneWallMat.HasProperty("_BaseMap"))
                stoneWallMat.SetTexture("_BaseMap", rockTex);
            if (rockNorm != null && stoneWallMat.HasProperty("_BumpMap"))
            {
                stoneWallMat.SetTexture("_BumpMap", rockNorm);
                stoneWallMat.EnableKeyword("_NORMALMAP");
            }
            Material rockMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_HimalayanRock.mat"), urpLit, new Color(0.52f, 0.50f, 0.48f), 0.08f, true);
            if (rockTex != null && rockMat.HasProperty("_BaseMap"))
                rockMat.SetTexture("_BaseMap", rockTex);
            if (rockNorm != null && rockMat.HasProperty("_BumpMap"))
            {
                rockMat.SetTexture("_BumpMap", rockNorm);
                rockMat.EnableKeyword("_NORMALMAP");
            }

            // 1. Deodar Pine & Buransh (Himalayan Rhododendron) Trees with LODGroup
            CreateDeodarTreePrefab(Path.Combine(EnvPrefabsDir, "DeodarPine.prefab"), trunkMat, foliageMat);
            Material buranshMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_BuranshBlossom.mat"), urpLit, new Color(0.55f, 0.14f, 0.16f), 0.12f, true);
            CreateBuranshTreePrefab(Path.Combine(EnvPrefabsDir, "BuranshTree.prefab"), trunkMat, buranshMat);

            // 2. Crash Barrier segment (4m long rail + 2 yellow-painted posts)
            CreateCrashBarrierPrefab(Path.Combine(EnvPrefabsDir, "CrashBarrier.prefab"), barrierMat, barrierPostMat);

            // 3. Stone Retaining Wall segment (5m long dry-stone Himalayan masonry wall)
            CreateStoneWallPrefab(Path.Combine(EnvPrefabsDir, "StoneRetainingWall.prefab"), stoneWallMat);

            // 4. Roadside Rock Boulder
            CreateRockPrefab(Path.Combine(EnvPrefabsDir, "MountainRock.prefab"), rockMat);

            // 5. Hairpin Warning Chevron Sign, Kilometer Milestone, and Start/Summit Arch
            Material signMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_ChevronSign.mat"), urpLit, Color.white, 0.25f, true);
            Texture2D signTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(RoadTexDir, "ChevronSign.png"));
            if (signTex != null && signMat.HasProperty("_BaseMap"))
                signMat.SetTexture("_BaseMap", signTex);

            Material milestoneMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_Milestone.mat"), urpLit, new Color(0.92f, 0.88f, 0.78f), 0.15f, true);
            Material milestoneTopMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_MilestoneTop.mat"), urpLit, new Color(0.92f, 0.70f, 0.12f), 0.18f, true);

            CreateHairpinSignPrefab(Path.Combine(EnvPrefabsDir, "HairpinSign.prefab"), barrierMat, signMat);
            CreateMilestonePrefab(Path.Combine(EnvPrefabsDir, "KilometerMilestone.prefab"), milestoneMat, milestoneTopMat);
            CreateArchwayPrefab(Path.Combine(EnvPrefabsDir, "RoadArchway.prefab"), barrierPostMat, milestoneTopMat);
            CreateCheckpointGatePrefab(Path.Combine(EnvPrefabsDir, "CheckpointGate.prefab"), urpLit);
            CreateTrafficVehiclePrefab(Path.Combine(EnvPrefabsDir, "TrafficCar.prefab"), urpLit, "TrafficCar", new Color(0.92f, 0.92f, 0.90f), new Vector3(1.75f, 0.72f, 4.1f), 1.32f, false);
            CreateTrafficVehiclePrefab(Path.Combine(EnvPrefabsDir, "TrafficBus.prefab"), urpLit, "TrafficBus", new Color(0.14f, 0.46f, 0.24f), new Vector3(2.25f, 1.95f, 7.2f), 2.45f, true);
            CreateTrafficVehiclePrefab(Path.Combine(EnvPrefabsDir, "TrafficPickup.prefab"), urpLit, "TrafficPickup", new Color(0.76f, 0.62f, 0.44f), new Vector3(1.85f, 0.85f, 4.6f), 1.45f, false);
            CreateFuelPickupPrefab(Path.Combine(EnvPrefabsDir, "FuelJerrycan.prefab"), urpLit);
            CreateHazardZonePrefab(Path.Combine(EnvPrefabsDir, "WaterCrossingHazard.prefab"), urpLit, HillDrive.Gameplay.RoadHazardType.WaterStream, new Color(0.28f, 0.56f, 0.72f, 0.45f), 0.65f);
            CreateHazardZonePrefab(Path.Combine(EnvPrefabsDir, "MudSlideHazard.prefab"), urpLit, HillDrive.Gameplay.RoadHazardType.MudSlide, new Color(0.32f, 0.22f, 0.14f, 0.75f), 0.58f);

            // Phase 6: Riverbed Boulders (Small, Medium, Large) with Convex Colliders
            CreateBoulderPrefab(Path.Combine(EnvPrefabsDir, "Rock_Boulder_Small.prefab"), "Assets/_Project/Prefabs/Environment/Mesh_Boulder_Small.asset", rockMat, 0.38f, 0.30f, 111);
            CreateBoulderPrefab(Path.Combine(EnvPrefabsDir, "Rock_Boulder_Medium.prefab"), "Assets/_Project/Prefabs/Environment/Mesh_Boulder_Medium.asset", rockMat, 0.75f, 0.60f, 222);
            CreateBoulderPrefab(Path.Combine(EnvPrefabsDir, "Rock_Boulder_Large.prefab"), "Assets/_Project/Prefabs/Environment/Mesh_Boulder_Large.asset", rockMat, 1.35f, 1.10f, 333);

            // Phase 6: Water Splash Particle Prefab
            CreateWaterSplashParticlePrefab(Path.Combine(EnvPrefabsDir, "WaterSplashParticles.prefab"));

            // Phase 7: Atmosphere & Roadside Life Prefabs & Materials
            Material slateMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_SlateRoof.mat"), urpLit, new Color(0.20f, 0.22f, 0.24f), 0.08f, true);
            Material timberMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_TimberWood.mat"), urpLit, new Color(0.42f, 0.28f, 0.16f), 0.12f, true);
            Material templeOrangeMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_TempleOrange.mat"), urpLit, new Color(0.96f, 0.40f, 0.06f), 0.20f, false);
            templeOrangeMat.EnableKeyword("_EMISSION");
            if (templeOrangeMat.HasProperty("_EmissionColor")) templeOrangeMat.SetColor("_EmissionColor", new Color(0.6f, 0.22f, 0.03f));
            Material terraceCropMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_TerraceCrop.mat"), urpLit, new Color(0.35f, 0.52f, 0.18f), 0.06f, true);
            Material cowMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_PahadiCow.mat"), urpLit, new Color(0.48f, 0.32f, 0.20f), 0.15f, true);
            Material goatMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_MountainGoat.mat"), urpLit, new Color(0.72f, 0.70f, 0.65f), 0.15f, true);
            Material hornMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_AnimalHorn.mat"), urpLit, new Color(0.22f, 0.20f, 0.18f), 0.25f, true);

            CreatePahadiCottagePrefab(Path.Combine(EnvPrefabsDir, "PahadiCottage.prefab"), stoneWallMat, timberMat, slateMat);
            CreatePahadiTempleShrinePrefab(Path.Combine(EnvPrefabsDir, "PahadiTempleShrine.prefab"), stoneWallMat, rockMat, templeOrangeMat);
            CreatePrayerFlagStringPrefab(Path.Combine(EnvPrefabsDir, "PrayerFlagString.prefab"), trunkMat, urpLit);
            CreateTerracedFieldRiserPrefab(Path.Combine(EnvPrefabsDir, "TerracedFieldRiser.prefab"), stoneWallMat, terraceCropMat);

            AudioClip mooClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Path.Combine(AudioDir, "Livestock_Moo_Bleat.wav"));
            CreateLivestockPrefab(Path.Combine(EnvPrefabsDir, "PahadiCow.prefab"), cowMat, hornMat, mooClip, LivestockType.PahadiCow);
            CreateLivestockPrefab(Path.Combine(EnvPrefabsDir, "MountainGoat.prefab"), goatMat, hornMat, mooClip, LivestockType.MountainGoat);
        }

        private static void CreateBuranshTreePrefab(string prefabPath, Material trunkMat, Material blossomMat)
        {
            var root = new GameObject("BuranshTree");
            Mesh coneMesh = GetOrCreateConeMesh("Assets/_Project/Prefabs/Environment/Mesh_PineCone.asset", 7, 1f, 1f);
            Mesh lowConeMesh = GetOrCreateConeMesh("Assets/_Project/Prefabs/Environment/Mesh_PineConeLow.asset", 5, 1f, 1f);
            Mesh cylMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            if (cylMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cylMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(tmp);
            }

            var lod0 = new GameObject("LOD0");
            lod0.transform.SetParent(root.transform, false);
            var trunk = new GameObject("Trunk");
            trunk.transform.SetParent(lod0.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            trunk.transform.localScale = new Vector3(0.38f, 1.8f, 0.38f);
            trunk.AddComponent<MeshFilter>().sharedMesh = cylMesh;
            trunk.AddComponent<MeshRenderer>().sharedMaterial = trunkMat;

            var crown1 = new GameObject("Crown_0");
            crown1.transform.SetParent(lod0.transform, false);
            crown1.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            crown1.transform.localScale = new Vector3(2.8f, 2.8f, 2.8f);
            crown1.AddComponent<MeshFilter>().sharedMesh = coneMesh;
            crown1.AddComponent<MeshRenderer>().sharedMaterial = blossomMat;

            var crown2 = new GameObject("Crown_1");
            crown2.transform.SetParent(lod0.transform, false);
            crown2.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            crown2.transform.localScale = new Vector3(2.1f, 2.4f, 2.1f);
            crown2.AddComponent<MeshFilter>().sharedMesh = coneMesh;
            crown2.AddComponent<MeshRenderer>().sharedMaterial = blossomMat;

            var lod1 = new GameObject("LOD1");
            lod1.transform.SetParent(root.transform, false);
            var low = new GameObject("Crown_Low");
            low.transform.SetParent(lod1.transform, false);
            low.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            low.transform.localScale = new Vector3(2.7f, 4.2f, 2.7f);
            low.AddComponent<MeshFilter>().sharedMesh = lowConeMesh;
            low.AddComponent<MeshRenderer>().sharedMaterial = blossomMat;

            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[]
            {
                new LOD(0.20f, new Renderer[] { trunk.GetComponent<Renderer>(), crown1.GetComponent<Renderer>(), crown2.GetComponent<Renderer>() }),
                new LOD(0.02f, new Renderer[] { low.GetComponent<Renderer>() })
            });
            lg.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateFuelPickupPrefab(string prefabPath, Shader urpLit)
        {
            var root = new GameObject("FuelJerrycan");
            Material redCan = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_FuelCan.mat"), urpLit, new Color(0.85f, 0.12f, 0.10f), 0.45f, true);
            redCan.EnableKeyword("_EMISSION");
            if (redCan.HasProperty("_EmissionColor")) redCan.SetColor("_EmissionColor", new Color(0.45f, 0.05f, 0.04f));
            Material capMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_BarrierPost.mat"), urpLit, new Color(0.95f, 0.78f, 0.15f), 0.35f, true);

            var can = GameObject.CreatePrimitive(PrimitiveType.Cube);
            can.transform.SetParent(root.transform, false);
            can.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            can.transform.localScale = new Vector3(0.55f, 0.75f, 0.35f);
            UnityEngine.Object.DestroyImmediate(can.GetComponent<Collider>());
            can.GetComponent<Renderer>().sharedMaterial = redCan;

            var spout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spout.transform.SetParent(root.transform, false);
            spout.transform.localPosition = new Vector3(0.14f, 1.32f, 0f);
            spout.transform.localScale = new Vector3(0.14f, 0.12f, 0.14f);
            UnityEngine.Object.DestroyImmediate(spout.GetComponent<Collider>());
            spout.GetComponent<Renderer>().sharedMaterial = capMat;

            var trig = root.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 2.4f;
            trig.center = new Vector3(0f, 0.9f, 0f);

            root.AddComponent<HillDrive.Gameplay.FuelPickup>();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateHazardZonePrefab(string prefabPath, Shader urpLit, HillDrive.Gameplay.RoadHazardType type, Color color, float grip)
        {
            var root = new GameObject(type == HillDrive.Gameplay.RoadHazardType.WaterStream ? "WaterCrossingHazard" : "MudSlideHazard");
            string matPath = Path.Combine(MaterialsDir, $"Mat_{type}.mat");
            Material mat = GetOrCreateMaterial(matPath, urpLit, color, type == HillDrive.Gameplay.RoadHazardType.WaterStream ? 0.90f : 0.25f, true);

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "SurfacePatch";
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            strip.transform.localScale = new Vector3(8.2f, 0.06f, 12.0f);
            UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
            var mr = strip.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trig = root.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(8.5f, 2.5f, 12.0f);
            trig.center = new Vector3(0f, 1.0f, 0f);

            var hz = root.AddComponent<HillDrive.Gameplay.RoadHazardZone>();
            var so = new SerializedObject(hz);
            so.FindProperty("hazardType").enumValueIndex = (int)type;
            so.FindProperty("gripMultiplier").floatValue = grip;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateCheckpointGatePrefab(string prefabPath, Shader urpLit)
        {
            var root = new GameObject("CheckpointGate");
            Material gateMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_CheckpointGate.mat"), urpLit, new Color(0.96f, 0.68f, 0.12f), 0.3f, false);
            gateMat.EnableKeyword("_EMISSION");
            if (gateMat.HasProperty("_EmissionColor")) gateMat.SetColor("_EmissionColor", new Color(1.4f, 0.8f, 0.1f));

            var pylonL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylonL.name = "Pylon_L";
            pylonL.transform.SetParent(root.transform, false);
            pylonL.transform.localPosition = new Vector3(-4.45f, 1.4f, 0f);
            pylonL.transform.localScale = new Vector3(0.24f, 1.4f, 0.24f);
            UnityEngine.Object.DestroyImmediate(pylonL.GetComponent<Collider>());
            pylonL.GetComponent<Renderer>().sharedMaterial = gateMat;

            var pylonR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylonR.name = "Pylon_R";
            pylonR.transform.SetParent(root.transform, false);
            pylonR.transform.localPosition = new Vector3(4.45f, 1.4f, 0f);
            pylonR.transform.localScale = new Vector3(0.24f, 1.4f, 0.24f);
            UnityEngine.Object.DestroyImmediate(pylonR.GetComponent<Collider>());
            pylonR.GetComponent<Renderer>().sharedMaterial = gateMat;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateTrafficVehiclePrefab(string prefabPath, Shader urpLit, string name, Color bodyColor, Vector3 bodyScale, float cabinY, bool isBus)
        {
            var root = new GameObject(name);
            Material taxiBody = GetOrCreateMaterial(Path.Combine(MaterialsDir, $"Mat_{name}_Body.mat"), urpLit, bodyColor, 0.55f, true);
            Material taxiCab = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_TrafficCab.mat"), urpLit, new Color(0.14f, 0.16f, 0.20f), 0.75f, true);
            Material wheelMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_TrafficTire.mat"), urpLit, new Color(0.10f, 0.10f, 0.11f), 0.15f, true);
            Material headMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, $"Mat_{name}_Headlight.mat"), urpLit, new Color(0.95f, 0.92f, 0.80f), 0.85f, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, isBus ? 1.38f : 0.72f, 0f);
            body.transform.localScale = bodyScale;
            body.GetComponent<Renderer>().sharedMaterial = taxiBody;

            if (!isBus)
            {
                var cab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cab.name = "Cabin";
                cab.transform.SetParent(root.transform, false);
                cab.transform.localPosition = new Vector3(0f, cabinY, -0.25f);
                cab.transform.localScale = new Vector3(bodyScale.x * 0.9f, 0.58f, bodyScale.z * 0.48f);
                UnityEngine.Object.DestroyImmediate(cab.GetComponent<Collider>());
                cab.GetComponent<Renderer>().sharedMaterial = taxiCab;
            }
            else
            {
                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = "YellowStripe";
                stripe.transform.SetParent(root.transform, false);
                stripe.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                stripe.transform.localScale = new Vector3(bodyScale.x + 0.04f, 0.32f, bodyScale.z + 0.04f);
                UnityEngine.Object.DestroyImmediate(stripe.GetComponent<Collider>());
                stripe.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_BarrierPost.mat"), urpLit, new Color(0.90f, 0.68f, 0.14f), 0.25f, true);
            }

            // Headlight dippers
            var dippers = new Renderer[2];
            float hx = bodyScale.x * 0.34f;
            float hz = bodyScale.z * 0.5f + 0.02f;
            for (int i = 0; i < 2; i++)
            {
                var hl = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hl.name = i == 0 ? "Headlight_L" : "Headlight_R";
                hl.transform.SetParent(root.transform, false);
                hl.transform.localPosition = new Vector3(i == 0 ? -hx : hx, 0.72f, hz);
                hl.transform.localScale = new Vector3(0.24f, 0.16f, 0.06f);
                UnityEngine.Object.DestroyImmediate(hl.GetComponent<Collider>());
                var mr = hl.GetComponent<Renderer>();
                mr.sharedMaterial = headMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dippers[i] = mr;
            }

            float wx = bodyScale.x * 0.47f;
            float wz = bodyScale.z * 0.31f;
            Vector3[] wPos =
            {
                new Vector3(-wx, 0.36f, wz),
                new Vector3(wx, 0.36f, wz),
                new Vector3(-wx, 0.36f, -wz),
                new Vector3(wx, 0.36f, -wz)
            };
            var wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"TrafficWheel_{i}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = wPos[i];
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.transform.SetParent(pivot.transform, false);
                cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                cyl.transform.localScale = new Vector3(0.72f, 0.14f, 0.72f);
                UnityEngine.Object.DestroyImmediate(cyl.GetComponent<Collider>());
                cyl.GetComponent<Renderer>().sharedMaterial = wheelMat;
                wheels[i] = pivot.transform;
            }

            var hornGo = new GameObject("Audio_TrafficHorn");
            hornGo.transform.SetParent(root.transform, false);
            var hornSrc = hornGo.AddComponent<AudioSource>();
            hornSrc.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Path.Combine(AudioDir, "Horn_Pahadi.wav"));
            hornSrc.spatialBlend = 0.85f;
            hornSrc.minDistance = 4f;
            hornSrc.maxDistance = 55f;
            hornSrc.volume = 0.55f;
            hornSrc.playOnAwake = false;

            var traffic = root.AddComponent<HillDrive.Gameplay.OncomingTrafficCar>();
            var so = new SerializedObject(traffic);
            so.FindProperty("hornAudio").objectReferenceValue = hornSrc;
            var wProp = so.FindProperty("wheelVisuals");
            wProp.arraySize = 4;
            for (int i = 0; i < 4; i++) wProp.GetArrayElementAtIndex(i).objectReferenceValue = wheels[i];
            var dProp = so.FindProperty("headlightDippers");
            dProp.arraySize = 2;
            for (int i = 0; i < 2; i++) dProp.GetArrayElementAtIndex(i).objectReferenceValue = dippers[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateHairpinSignPrefab(string prefabPath, Material poleMat, Material boardMat)
        {
            var root = new GameObject("HairpinSign");
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            pole.transform.localScale = new Vector3(0.09f, 1.35f, 0.09f);
            UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.GetComponent<Renderer>().sharedMaterial = poleMat;

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "SignBoard";
            board.transform.SetParent(root.transform, false);
            board.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            board.transform.localScale = new Vector3(1.1f, 0.85f, 0.08f);
            UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
            board.GetComponent<Renderer>().sharedMaterial = boardMat;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }



        private static void CreateMilestonePrefab(string prefabPath, Material baseMat, Material topMat)
        {
            var root = new GameObject("KilometerMilestone");
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "StoneBase";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            body.transform.localScale = new Vector3(0.45f, 0.90f, 0.28f);
            body.GetComponent<Renderer>().sharedMaterial = baseMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "YellowCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            cap.transform.localScale = new Vector3(0.47f, 0.24f, 0.30f);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.GetComponent<Renderer>().sharedMaterial = topMat;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }



        private static void CreateArchwayPrefab(string prefabPath, Material pillarMat, Material bannerMat)
        {
            var root = new GameObject("RoadArchway");
            for (int side = -1; side <= 1; side += 2)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = side < 0 ? "Pillar_L" : "Pillar_R";
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.localPosition = new Vector3(side * 4.7f, 2.75f, 0f);
                pillar.transform.localScale = new Vector3(0.32f, 2.75f, 0.32f);
                pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;
            }

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "TopBanner";
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            beam.transform.localScale = new Vector3(10.0f, 0.95f, 0.35f);
            UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.GetComponent<Renderer>().sharedMaterial = bannerMat;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }



        private static void CreateDeodarTreePrefab(string prefabPath, Material trunkMat, Material foliageMat)
        {
            var root = new GameObject("DeodarPine");

            // Shared cone mesh saved as asset so Terrain TreePrototype can instance it cleanly
            Mesh coneMesh = GetOrCreateConeMesh("Assets/_Project/Prefabs/Environment/Mesh_PineCone.asset", 7, 1f, 1f);
            Mesh lowConeMesh = GetOrCreateConeMesh("Assets/_Project/Prefabs/Environment/Mesh_PineConeLow.asset", 5, 1f, 1f);
            Mesh cylMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            if (cylMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cylMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(tmp);
            }

            // LOD 0
            var lod0 = new GameObject("LOD0");
            lod0.transform.SetParent(root.transform, false);

            var trunk = new GameObject("Trunk");
            trunk.transform.SetParent(lod0.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 3.0f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 3.0f, 0.45f);
            trunk.AddComponent<MeshFilter>().sharedMesh = cylMesh;
            trunk.AddComponent<MeshRenderer>().sharedMaterial = trunkMat;

            // 4 stacked Deodar foliage tiers
            float[] heights = { 3.5f, 5.8f, 8.0f, 10.0f };
            float[] radii = { 3.2f, 2.55f, 1.9f, 1.2f };
            float[] tierHeights = { 3.6f, 3.3f, 3.0f, 2.6f };
            var lod0Renderers = new Renderer[5];
            lod0Renderers[0] = trunk.GetComponent<Renderer>();

            for (int i = 0; i < 4; i++)
            {
                var tier = new GameObject($"Foliage_{i}");
                tier.transform.SetParent(lod0.transform, false);
                tier.transform.localPosition = new Vector3(0f, heights[i], 0f);
                tier.transform.localScale = new Vector3(radii[i], tierHeights[i], radii[i]);
                tier.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                var mr = tier.AddComponent<MeshRenderer>();
                mr.sharedMaterial = foliageMat;
                lod0Renderers[i + 1] = mr;
            }

            // LOD 1 (low-poly single silhouette)
            var lod1 = new GameObject("LOD1");
            lod1.transform.SetParent(root.transform, false);

            var lowFoliage = new GameObject("Foliage_Low");
            lowFoliage.transform.SetParent(lod1.transform, false);
            lowFoliage.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            lowFoliage.transform.localScale = new Vector3(3.1f, 9.8f, 3.1f);
            lowFoliage.AddComponent<MeshFilter>().sharedMesh = lowConeMesh;
            var lowMr = lowFoliage.AddComponent<MeshRenderer>();
            lowMr.sharedMaterial = foliageMat;

            var lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.22f, lod0Renderers),
                new LOD(0.02f, new Renderer[] { lowMr })
            });
            lodGroup.RecalculateBounds();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateCrashBarrierPrefab(string prefabPath, Material railMat, Material postMat)
        {
            var root = new GameObject("CrashBarrier");

            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "Rail";
            rail.transform.SetParent(root.transform, false);
            rail.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            rail.transform.localScale = new Vector3(0.14f, 0.28f, 4.1f);
            rail.GetComponent<Renderer>().sharedMaterial = railMat;

            for (int i = -1; i <= 1; i += 2)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = i < 0 ? "Post_Back" : "Post_Front";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(0f, 0.42f, i * 1.6f);
                post.transform.localScale = new Vector3(0.12f, 0.85f, 0.12f);
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
                post.GetComponent<Renderer>().sharedMaterial = postMat;
            }

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }



        private static void CreateStoneWallPrefab(string prefabPath, Material stoneMat)
        {
            var root = new GameObject("StoneRetainingWall");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "MasonryBlock";
            wall.transform.SetParent(root.transform, false);
            wall.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            wall.transform.localScale = new Vector3(0.9f, 2.2f, 5.2f);
            wall.GetComponent<Renderer>().sharedMaterial = stoneMat;

            var coping = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coping.name = "StoneCopingCap";
            coping.transform.SetParent(root.transform, false);
            coping.transform.localPosition = new Vector3(0f, 2.02f, 0f);
            coping.transform.localScale = new Vector3(1.06f, 0.22f, 5.3f);
            UnityEngine.Object.DestroyImmediate(coping.GetComponent<Collider>());
            coping.GetComponent<Renderer>().sharedMaterial = stoneMat;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }



        private static void CreateRockPrefab(string prefabPath, Material rockMat)
        {
            var root = new GameObject("MountainRock");
            Mesh rockMesh = GetOrCreateFacetedRockMesh("Assets/_Project/Prefabs/Environment/Mesh_Rock.asset");
            root.AddComponent<MeshFilter>().sharedMesh = rockMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            var mc = root.AddComponent<MeshCollider>();
            mc.sharedMesh = rockMesh;
            mc.convex = true;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateBoulderPrefab(string prefabPath, string meshAssetPath, Material rockMat, float radiusScale, float heightScale, int seed)
        {
            string name = Path.GetFileNameWithoutExtension(prefabPath);
            var root = new GameObject(name);
            Mesh boulderMesh = GetOrCreateBoulderMesh(meshAssetPath, radiusScale, heightScale, seed);
            root.AddComponent<MeshFilter>().sharedMesh = boulderMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            var mc = root.AddComponent<MeshCollider>();
            mc.sharedMesh = boulderMesh;
            mc.convex = true;

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Mesh GetOrCreateBoulderMesh(string assetPath, float radiusScale, float heightScale, int seed)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] baseVerts =
            {
                new Vector3(-1,  t,  0), new Vector3( 1,  t,  0), new Vector3(-1, -t,  0), new Vector3( 1, -t,  0),
                new Vector3( 0, -1,  t), new Vector3( 0,  1,  t), new Vector3( 0, -1, -t), new Vector3( 0,  1, -t),
                new Vector3( t,  0, -1), new Vector3( t,  0,  1), new Vector3(-t,  0, -1), new Vector3(-t,  0,  1)
            };
            int[] tris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var verts = new Vector3[tris.Length];
            var uvs = new Vector2[tris.Length];
            var flatTris = new int[tris.Length];
            for (int i = 0; i < baseVerts.Length; i++)
            {
                Vector3 v = baseVerts[i].normalized;
                float n = Mathf.PerlinNoise(v.x * 2.8f + seed * 0.17f, v.z * 2.8f + seed * 0.31f);
                float perturb = 0.82f + 0.38f * n;
                baseVerts[i] = new Vector3(v.x * radiusScale * perturb, v.y * heightScale * perturb, v.z * radiusScale * perturb);
            }
            for (int i = 0; i < tris.Length; i++)
            {
                verts[i] = baseVerts[tris[i]];
                uvs[i] = new Vector2(verts[i].x * 0.5f + 0.5f, verts[i].z * 0.5f + 0.5f);
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static void CreateWaterSplashParticlePrefab(string prefabPath)
        {
            var root = new GameObject("WaterSplashParticles");
            var ps = root.AddComponent<ParticleSystem>();
            var psr = root.GetComponent<ParticleSystemRenderer>();

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
            main.startColor = new Color(0.88f, 0.95f, 1f, 0.70f);
            main.gravityModifier = 1.35f;
            main.maxParticles = 50;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.22f;

            Shader partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (partShader != null)
            {
                Material partMat = GetOrCreateMaterial(Path.Combine(MaterialsDir, "Mat_WaterSplashParticle.mat"), partShader, new Color(0.92f, 0.97f, 1f, 0.75f), 0f, false);
                psr.sharedMaterial = partMat;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Mesh GetOrCreateConeMesh(string assetPath, int sides, float radius, float height)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            int vertCount = sides + 2;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            verts[0] = new Vector3(0f, height, 0f); // tip
            uvs[0] = new Vector2(0.5f, 1f);
            verts[sides + 1] = Vector3.zero; // bottom center
            uvs[sides + 1] = new Vector2(0.5f, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a = (float)i / sides * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                uvs[i + 1] = new Vector2((float)i / sides, 0f);
            }

            var tris = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                // Side triangle (outward normal)
                tris[i * 3 + 0] = 0;
                tris[i * 3 + 1] = next + 1;
                tris[i * 3 + 2] = i + 1;

                // Bottom cap
                int b = sides * 3 + i * 3;
                tris[b + 0] = sides + 1;
                tris[b + 1] = i + 1;
                tris[b + 2] = next + 1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static Mesh GetOrCreateFacetedRockMesh(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            // Low-poly 12-vertex icosahedron (< 256 tris limit for Convex MeshCollider)
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] baseVerts =
            {
                new Vector3(-1,  t,  0), new Vector3( 1,  t,  0), new Vector3(-1, -t,  0), new Vector3( 1, -t,  0),
                new Vector3( 0, -1,  t), new Vector3( 0,  1,  t), new Vector3( 0, -1, -t), new Vector3( 0,  1, -t),
                new Vector3( t,  0, -1), new Vector3( t,  0,  1), new Vector3(-t,  0, -1), new Vector3(-t,  0,  1)
            };
            int[] tris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var verts = new Vector3[tris.Length];
            var uvs = new Vector2[tris.Length];
            var flatTris = new int[tris.Length];
            for (int i = 0; i < baseVerts.Length; i++)
            {
                Vector3 v = baseVerts[i].normalized;
                float n = Mathf.PerlinNoise(v.x * 2.3f + 4.1f, v.z * 2.3f + 7.7f);
                float scale = 0.78f + 0.45f * n;
                baseVerts[i] = new Vector3(v.x * scale * 1.25f, v.y * scale * 0.8f, v.z * scale * 1.1f);
            }
            for (int i = 0; i < tris.Length; i++)
            {
                verts[i] = baseVerts[tris[i]];
                uvs[i] = new Vector2(verts[i].x * 0.5f + 0.5f, verts[i].z * 0.5f + 0.5f);
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = "Mesh_Rock" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        public static Material GetOrCreateMaterial(string path, Shader shader, Color color, float smoothness, bool gpuInstancing)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = gpuInstancing;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Texture2D EnsureNormalMapImport(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void SaveTileableNoiseWithNormalPng(string filePath, string normalPath, int size, Color dark, Color light, float scale, int octaves, int seed, float normalStrength)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n = TileableFbm(u * scale, v * scale, octaves, seed);
                    heights[y * size + x] = n;
                    pixels[y * size + x] = Color.Lerp(dark, light, n);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            SaveHeightToNormalPng(normalPath, heights, size, size, normalStrength);
        }

        private static void SaveTileableRockWithNormalPng(string filePath, string normalPath, int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var heights = new float[size * size];
            Color dark = new Color(0.24f, 0.23f, 0.22f);
            Color mid = new Color(0.42f, 0.40f, 0.37f);
            Color warm = new Color(0.48f, 0.42f, 0.35f);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float strata = TileableFbm(u * 8f, v * 28f, 4, seed);
                    float cracks = 1f - Mathf.Abs(TileableFbm(u * 18f, v * 18f, 3, seed + 17) * 2f - 1f);
                    heights[y * size + x] = strata * 0.65f - cracks * 0.35f;
                    Color c = Color.Lerp(dark, mid, strata);
                    c = Color.Lerp(c, warm, cracks * 0.28f);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            SaveHeightToNormalPng(normalPath, heights, size, size, 4.2f);
        }

        private static void SaveHeightToNormalPng(string normalPath, float[] heights, int w, int h, float strength)
        {
            var normTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int ym = (y - 1 + h) % h;
                int yp = (y + 1) % h;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;
                    float dx = (heights[y * w + xp] - heights[y * w + xm]) * strength;
                    float dy = (heights[yp * w + x] - heights[ym * w + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            normTex.SetPixels32(pixels);
            normTex.Apply();
            File.WriteAllBytes(normalPath, normTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(normTex);
        }

        private static void SaveGrassTuftPng(string filePath, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var rng = new System.Random(808);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);

            for (int blade = 0; blade < 22; blade++)
            {
                float baseX = Mathf.Lerp(0.18f, 0.82f, (float)rng.NextDouble());
                float lean = Mathf.Lerp(-0.18f, 0.18f, (float)rng.NextDouble());
                float bladeH = Mathf.Lerp(0.55f, 0.92f, (float)rng.NextDouble());
                Color baseCol = Color.Lerp(new Color(0.14f, 0.26f, 0.10f), new Color(0.28f, 0.44f, 0.18f), (float)rng.NextDouble());

                for (int py = 0; py < (int)(size * bladeH); py++)
                {
                    float t = py / (size * bladeH);
                    float cx = baseX + lean * t * t;
                    float halfW = Mathf.Lerp(0.025f, 0.003f, t);
                    int minX = Mathf.Max(0, (int)((cx - halfW) * size));
                    int maxX = Mathf.Min(size - 1, (int)((cx + halfW) * size));
                    Color col = Color.Lerp(baseCol * 0.7f, baseCol * 1.2f, t);
                    col.a = 1f;
                    for (int px = minX; px <= maxX; px++)
                    {
                        pixels[py * size + px] = col;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static float TileableFbm(float x, float y, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float ox = (seed * 17.3f + i * 31.7f) % 100f;
                float oy = (seed * 29.1f + i * 13.9f) % 100f;
                sum += amp * Mathf.PerlinNoise(x * freq + ox, y * freq + oy);
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        private static void WriteWav(string path, int sampleRate, float durationSeconds, Func<float, float> sampleFunc)
        {
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSeconds);
            using var fs = new FileStream(path, FileMode.Create);
            using var bw = new BinaryWriter(fs);

            int dataBytes = sampleCount * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                short s = (short)(Mathf.Clamp(sampleFunc(t), -1f, 1f) * short.MaxValue);
                bw.Write(s);
            }
        }

        private static void CreatePahadiCottagePrefab(string prefabPath, Material stoneMat, Material timberMat, Material slateMat)
        {
            var root = new GameObject("PahadiCottage");

            // Stone ground floor
            var gf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gf.name = "GroundFloor_Stone";
            gf.transform.SetParent(root.transform, false);
            gf.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            gf.transform.localScale = new Vector3(6.5f, 2.5f, 4.8f);
            gf.GetComponent<Renderer>().sharedMaterial = stoneMat;
            UnityEngine.Object.DestroyImmediate(gf.GetComponent<Collider>());

            // Wooden first floor / living quarters
            var ff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ff.name = "FirstFloor_Timber";
            ff.transform.SetParent(root.transform, false);
            ff.transform.localPosition = new Vector3(0f, 3.55f, 0.15f);
            ff.transform.localScale = new Vector3(6.9f, 2.1f, 5.2f);
            ff.GetComponent<Renderer>().sharedMaterial = timberMat;
            UnityEngine.Object.DestroyImmediate(ff.GetComponent<Collider>());

            // Front wooden balcony / veranda railing
            var bal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bal.name = "Balcony_Veranda";
            bal.transform.SetParent(root.transform, false);
            bal.transform.localPosition = new Vector3(0f, 3.1f, 2.85f);
            bal.transform.localScale = new Vector3(6.9f, 0.9f, 0.7f);
            bal.GetComponent<Renderer>().sharedMaterial = timberMat;
            UnityEngine.Object.DestroyImmediate(bal.GetComponent<Collider>());

            // Slate hip roof cap
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof_Slate";
            roof.transform.SetParent(root.transform, false);
            roof.transform.localPosition = new Vector3(0f, 5.0f, 0.15f);
            roof.transform.localScale = new Vector3(7.4f, 1.1f, 5.6f);
            roof.GetComponent<Renderer>().sharedMaterial = slateMat;
            UnityEngine.Object.DestroyImmediate(roof.GetComponent<Collider>());

            // Solid box collider on root
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 2.7f, 0.3f);
            col.size = new Vector3(7.4f, 5.4f, 5.8f);

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreatePahadiTempleShrinePrefab(string prefabPath, Material stoneMat, Material rockMat, Material orangeMat)
        {
            var root = new GameObject("PahadiTempleShrine");

            // Stone tiered base platform
            var basePlinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlinth.name = "Plinth";
            basePlinth.transform.SetParent(root.transform, false);
            basePlinth.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            basePlinth.transform.localScale = new Vector3(2.4f, 0.5f, 2.4f);
            basePlinth.GetComponent<Renderer>().sharedMaterial = stoneMat;
            UnityEngine.Object.DestroyImmediate(basePlinth.GetComponent<Collider>());

            // Central sanctum / altar
            var sanctum = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sanctum.name = "Sanctum";
            sanctum.transform.SetParent(root.transform, false);
            sanctum.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            sanctum.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            sanctum.GetComponent<Renderer>().sharedMaterial = stoneMat;
            UnityEngine.Object.DestroyImmediate(sanctum.GetComponent<Collider>());

            // Stone spire (shikhar)
            var shikhar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shikhar.name = "Shikhar";
            shikhar.transform.SetParent(root.transform, false);
            shikhar.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            shikhar.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            shikhar.transform.localScale = new Vector3(1.1f, 1.2f, 1.1f);
            shikhar.GetComponent<Renderer>().sharedMaterial = rockMat;
            UnityEngine.Object.DestroyImmediate(shikhar.GetComponent<Collider>());

            // Saffron / orange flag pole
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "FlagPole";
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0.5f, 2.3f, 0.5f);
            pole.transform.localScale = new Vector3(0.06f, 1.5f, 0.06f);
            pole.GetComponent<Renderer>().sharedMaterial = rockMat;
            UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());

            // Sacred triangular flag
            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.name = "SacredFlag";
            flag.transform.SetParent(root.transform, false);
            flag.transform.localPosition = new Vector3(0.72f, 3.4f, 0.5f);
            flag.transform.localScale = new Vector3(0.42f, 0.32f, 0.03f);
            flag.GetComponent<Renderer>().sharedMaterial = orangeMat;
            UnityEngine.Object.DestroyImmediate(flag.GetComponent<Collider>());

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(2.4f, 2.6f, 2.4f);

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreatePrayerFlagStringPrefab(string prefabPath, Material poleMat, Shader urpLit)
        {
            var root = new GameObject("PrayerFlagString");

            // Left and Right wooden poles
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -4.5f : 4.5f;
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = i == 0 ? "Pole_L" : "Pole_R";
                pole.transform.SetParent(root.transform, false);
                pole.transform.localPosition = new Vector3(x, 1.9f, 0f);
                pole.transform.localScale = new Vector3(0.12f, 1.9f, 0.12f);
                pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());
            }

            // Rope spanning across top
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.name = "FlagCord";
            rope.transform.SetParent(root.transform, false);
            rope.transform.localPosition = new Vector3(0f, 3.45f, 0f);
            rope.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rope.transform.localScale = new Vector3(0.025f, 4.5f, 0.025f);
            rope.GetComponent<Renderer>().sharedMaterial = poleMat;
            UnityEngine.Object.DestroyImmediate(rope.GetComponent<Collider>());

            // 5 Sacred Himalayan Lungta colors
            Color[] colors =
            {
                new Color(0.12f, 0.45f, 0.88f), // Blue (Sky/Space)
                new Color(0.95f, 0.95f, 0.95f), // White (Air/Wind)
                new Color(0.85f, 0.15f, 0.12f), // Red (Fire)
                new Color(0.15f, 0.65f, 0.22f), // Green (Water)
                new Color(0.95f, 0.78f, 0.12f)  // Yellow (Earth)
            };

            Material[] flagMats = new Material[colors.Length];
            for (int c = 0; c < colors.Length; c++)
            {
                flagMats[c] = GetOrCreateMaterial(Path.Combine(MaterialsDir, $"Mat_Lungta_{c}.mat"), urpLit, colors[c], 0.15f, false);
            }

            int flagCount = 14;
            for (int f = 0; f < flagCount; f++)
            {
                float t = (float)f / (flagCount - 1);
                float x = Mathf.Lerp(-4.1f, 4.1f, t);
                // Catenary sag in the middle
                float sag = Mathf.Sin(t * Mathf.PI) * 0.45f;
                float y = 3.6f - sag;

                var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flag.name = $"Flag_{f}";
                flag.transform.SetParent(root.transform, false);
                flag.transform.localPosition = new Vector3(x, y - 0.22f, 0f);
                float flutterAngle = Mathf.Sin(f * 1.7f) * 12f;
                flag.transform.localRotation = Quaternion.Euler(flutterAngle, 0f, 0f);
                flag.transform.localScale = new Vector3(0.35f, 0.44f, 0.015f);
                flag.GetComponent<Renderer>().sharedMaterial = flagMats[f % colors.Length];
                UnityEngine.Object.DestroyImmediate(flag.GetComponent<Collider>());
            }

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateTerracedFieldRiserPrefab(string prefabPath, Material stoneMat, Material cropMat)
        {
            var root = new GameObject("TerracedFieldRiser");

            // Dry-stone masonry retaining wall riser
            var riser = GameObject.CreatePrimitive(PrimitiveType.Cube);
            riser.name = "StoneRiser";
            riser.transform.SetParent(root.transform, false);
            riser.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            riser.transform.localScale = new Vector3(14.0f, 1.4f, 0.8f);
            riser.GetComponent<Renderer>().sharedMaterial = stoneMat;
            UnityEngine.Object.DestroyImmediate(riser.GetComponent<Collider>());

            // Agricultural crop field terrace step (khet)
            var terraceBed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            terraceBed.name = "TerraceCropBed";
            terraceBed.transform.SetParent(root.transform, false);
            terraceBed.transform.localPosition = new Vector3(0f, 1.25f, -2.1f);
            terraceBed.transform.localScale = new Vector3(14.0f, 0.35f, 3.6f);
            terraceBed.GetComponent<Renderer>().sharedMaterial = cropMat;
            UnityEngine.Object.DestroyImmediate(terraceBed.GetComponent<Collider>());

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, -1.0f);
            col.size = new Vector3(14.0f, 1.4f, 4.6f);

            root.isStatic = true;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void CreateLivestockPrefab(string prefabPath, Material animalMat, Material hornMat, AudioClip mooClip, LivestockType type)
        {
            string name = type == LivestockType.PahadiCow ? "PahadiCow" : "MountainGoat";
            var root = new GameObject(name);

            float scale = type == LivestockType.PahadiCow ? 1.0f : 0.62f;
            Vector3 bodySize = (type == LivestockType.PahadiCow ? new Vector3(0.85f, 0.78f, 1.60f) : new Vector3(0.48f, 0.44f, 0.95f)) * scale;
            float bodyY = (type == LivestockType.PahadiCow ? 0.75f : 0.48f) * scale;

            // Body
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, bodyY, 0f);
            body.transform.localScale = bodySize;
            body.GetComponent<Renderer>().sharedMaterial = animalMat;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            // Head Node
            var headNode = new GameObject("HeadNode");
            headNode.transform.SetParent(root.transform, false);
            float headZ = (type == LivestockType.PahadiCow ? 0.85f : 0.52f) * scale;
            float headY = (type == LivestockType.PahadiCow ? 1.15f : 0.72f) * scale;
            headNode.transform.localPosition = new Vector3(0f, headY, headZ);

            var headMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            headMesh.name = "HeadMesh";
            headMesh.transform.SetParent(headNode.transform, false);
            headMesh.transform.localScale = (type == LivestockType.PahadiCow ? new Vector3(0.38f, 0.40f, 0.48f) : new Vector3(0.24f, 0.26f, 0.32f)) * scale;
            headMesh.GetComponent<Renderer>().sharedMaterial = animalMat;
            UnityEngine.Object.DestroyImmediate(headMesh.GetComponent<Collider>());

            // Snout / Muzzle
            var snout = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snout.name = "Snout";
            snout.transform.SetParent(headNode.transform, false);
            snout.transform.localPosition = new Vector3(0f, -0.08f * scale, 0.24f * scale);
            snout.transform.localScale = (type == LivestockType.PahadiCow ? new Vector3(0.30f, 0.22f, 0.24f) : new Vector3(0.18f, 0.14f, 0.16f)) * scale;
            snout.GetComponent<Renderer>().sharedMaterial = hornMat;
            UnityEngine.Object.DestroyImmediate(snout.GetComponent<Collider>());

            // Horns (L and R)
            for (int h = 0; h < 2; h++)
            {
                float hx = (h == 0 ? -0.16f : 0.16f) * scale;
                var horn = GameObject.CreatePrimitive(PrimitiveType.Cube);
                horn.name = h == 0 ? "Horn_L" : "Horn_R";
                horn.transform.SetParent(headNode.transform, false);
                horn.transform.localPosition = new Vector3(hx, 0.22f * scale, 0f);
                horn.transform.localRotation = Quaternion.Euler(type == LivestockType.MountainGoat ? -35f : 15f, h == 0 ? -25f : 25f, h == 0 ? -25f : 25f);
                horn.transform.localScale = (type == LivestockType.MountainGoat ? new Vector3(0.08f, 0.35f, 0.08f) : new Vector3(0.08f, 0.24f, 0.08f)) * scale;
                horn.GetComponent<Renderer>().sharedMaterial = hornMat;
                UnityEngine.Object.DestroyImmediate(horn.GetComponent<Collider>());
            }

            // 4 Legs
            var legs = new Transform[4];
            string[] legNames = { "Leg_FL", "Leg_FR", "Leg_BL", "Leg_BR" };
            float legX = bodySize.x * 0.35f;
            float legZ = bodySize.z * 0.35f;
            float legH = bodyY;
            Vector3 legScale = (type == LivestockType.PahadiCow ? new Vector3(0.16f, legH, 0.16f) : new Vector3(0.10f, legH, 0.10f)) * scale;

            for (int i = 0; i < 4; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = legNames[i];
                leg.transform.SetParent(root.transform, false);
                float lx = (i % 2 == 0) ? -legX : legX;
                float lz = (i < 2) ? legZ : -legZ;
                leg.transform.localPosition = new Vector3(lx, legH * 0.5f, lz);
                leg.transform.localScale = legScale;
                leg.GetComponent<Renderer>().sharedMaterial = animalMat;
                UnityEngine.Object.DestroyImmediate(leg.GetComponent<Collider>());
                legs[i] = leg.transform;
            }

            // Solid obstacle box collider on root
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, (bodyY + bodySize.y * 0.5f) * 0.5f, 0.1f * scale);
            box.size = new Vector3(bodySize.x * 1.1f, bodyY + bodySize.y * 0.6f, bodySize.z * 1.15f);

            // AudioSource
            var aSrc = root.AddComponent<AudioSource>();
            aSrc.clip = mooClip;
            aSrc.spatialBlend = 1.0f;
            aSrc.minDistance = 3f;
            aSrc.maxDistance = 55f;
            aSrc.playOnAwake = false;

            // RoadsideLivestock script
            var livestock = root.AddComponent<RoadsideLivestock>();
            var so = new SerializedObject(livestock);
            so.FindProperty("livestockType").enumValueIndex = (int)type;
            so.FindProperty("headTransform").objectReferenceValue = headNode.transform;
            so.FindProperty("bodyTransform").objectReferenceValue = body.transform;
            var legsProp = so.FindProperty("legTransforms");
            legsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
                legsProp.GetArrayElementAtIndex(i).objectReferenceValue = legs[i];
            so.FindProperty("audioSource").objectReferenceValue = aSrc;
            so.FindProperty("mooBleatClip").objectReferenceValue = mooClip;
            so.FindProperty("trotSpeed").floatValue = type == LivestockType.PahadiCow ? 2.5f : 3.8f;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
