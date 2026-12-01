using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Generates a small-scale, geographically grounded Haldwani-to-Nainital (NH-109) scene
    /// computed from real WGS84 coordinates and elevations (Haldwani 424m -> Kathgodam 554m ->
    /// Ranibagh 589m -> Jeolikote 1219m -> Beerbhatti 1450m -> Hanuman Garhi 1951m -> Tallital/Naini Lake 1938m),
    /// surrounded by Naina Peak (2615m), the Gaula river valley, and Naini Lake.
    /// </summary>
    public static class HaldwaniNainitalGenerator
    {
        public const string ScenePath = "Assets/_Project/Scenes/HaldwaniNainital.unity";
        public const string TerrainDataPath = "Assets/_Project/Terrain/HaldwaniNainitalTerrainData.asset";
        public const string RoadMeshPath = "Assets/_Project/Terrain/HaldwaniNainitalRoadMesh.asset";

        // Real WGS84 origin & projection constants (Uttarakhand Kumaon foothills ~29.3 deg N)
        private const double OriginLat = 29.205;
        private const double OriginLon = 79.410;
        private const double MetersPerDegLat = 111132.0;
        private const double MetersPerDegLon = 97078.8; // 111320 * cos(29.3 deg)

        // Small-scale compression so ~41 km real route fits into ~5.3 km playable hill climb
        private const float HorizontalScale = 11.2f; // 11.2 real meters = 1 game meter
        private const float VerticalScale = 4.6f;    // 4.6 real elevation meters = 1 game meter
        private const float BaseRealElev = 400f;
        private const float BaseGameY = 28f;
        private const float WorldOffsetX = 180f;
        private const float WorldOffsetZ = 140f;

        private const int TerrainWidth = 2400;
        private const int TerrainLength = 2400;
        private const int TerrainHeight = 620;

        private struct GeoLandmark
        {
            public string Name;
            public double Lat;
            public double Lon;
            public float ElevationM;
            public bool IsRoadPoint;
            public float InfluenceRadius;

            public Vector3 ToWorld()
            {
                float realX = (float)((Lon - OriginLon) * MetersPerDegLon);
                float realZ = (float)((Lat - OriginLat) * MetersPerDegLat);
                float x = WorldOffsetX + realX / HorizontalScale;
                float z = WorldOffsetZ + realZ / HorizontalScale;
                float y = BaseGameY + (ElevationM - BaseRealElev) / VerticalScale;
                return new Vector3(x, y, z);
            }
        }

        // Real NH-109 & surrounding Kumaon topographic anchors
        private static readonly GeoLandmark[] GeoAnchors =
        {
            new GeoLandmark { Name = "HALDWANI\n424m",       Lat = 29.2225, Lon = 79.5286, ElevationM = 424f,  IsRoadPoint = true,  InfluenceRadius = 420f },
            new GeoLandmark { Name = "KATHGODAM\n554m",      Lat = 29.2790, Lon = 79.5540, ElevationM = 554f,  IsRoadPoint = true,  InfluenceRadius = 320f },
            new GeoLandmark { Name = "RANIBAGH\n589m",       Lat = 29.2870, Lon = 79.5480, ElevationM = 589f,  IsRoadPoint = true,  InfluenceRadius = 280f },
            new GeoLandmark { Name = "SALARI RIDGE\n860m",   Lat = 29.3150, Lon = 79.5220, ElevationM = 860f,  IsRoadPoint = true,  InfluenceRadius = 290f },
            new GeoLandmark { Name = "JEOLIKOTE\n1219m",     Lat = 29.3480, Lon = 79.4890, ElevationM = 1219f, IsRoadPoint = true,  InfluenceRadius = 300f },
            new GeoLandmark { Name = "BEERBHATTI\n1450m",    Lat = 29.3580, Lon = 79.4980, ElevationM = 1450f, IsRoadPoint = true,  InfluenceRadius = 260f },
            new GeoLandmark { Name = "HANUMAN GARHI\n1951m", Lat = 29.3780, Lon = 79.4620, ElevationM = 1951f, IsRoadPoint = true,  InfluenceRadius = 260f },
            new GeoLandmark { Name = "TALLITAL\n1945m",      Lat = 29.3782, Lon = 79.4655, ElevationM = 1945f, IsRoadPoint = true,  InfluenceRadius = 220f },
            new GeoLandmark { Name = "NAINITAL LAKE\n1938m", Lat = 29.3900, Lon = 79.4600, ElevationM = 1938f, IsRoadPoint = true,  InfluenceRadius = 240f },

            // Surrounding topographic ridges & valleys (non-road anchors)
            new GeoLandmark { Name = "Naina Peak",           Lat = 29.4120, Lon = 79.4580, ElevationM = 2615f, IsRoadPoint = false, InfluenceRadius = 380f },
            new GeoLandmark { Name = "Ayarpatta Ridge",      Lat = 29.3830, Lon = 79.4410, ElevationM = 2340f, IsRoadPoint = false, InfluenceRadius = 320f },
            new GeoLandmark { Name = "Sher-ka-Danda",        Lat = 29.3970, Lon = 79.4760, ElevationM = 2380f, IsRoadPoint = false, InfluenceRadius = 320f },
            new GeoLandmark { Name = "Bhimtal Ridge",        Lat = 29.3420, Lon = 79.5620, ElevationM = 1480f, IsRoadPoint = false, InfluenceRadius = 450f },
            new GeoLandmark { Name = "Gaula Valley Floor",   Lat = 29.2650, Lon = 79.5750, ElevationM = 480f,  IsRoadPoint = false, InfluenceRadius = 420f },
            new GeoLandmark { Name = "Bhabhar Plains",       Lat = 29.2150, Lon = 79.4700, ElevationM = 415f,  IsRoadPoint = false, InfluenceRadius = 520f },
        };

        [MenuItem("HillDrive/6. Build Haldwani-to-Nainital Real-Data Map")]
        public static void BuildHaldwaniNainitalMap()
        {
            ProceduralAssetFactory.EnsureDirectories();
            if (!File.Exists(Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Grass.png")))
            {
                ProceduralAssetFactory.GenerateAllPlaceholders();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Terrain terrain = CreateGeoTerrain();
            HimalayanTerrainGenerator.SetupAtmosphereAndLighting();

            List<Vector3> nh109Waypoints = BuildSwitchbackRouteFromGeoAnchors();
            MountainRoadGenerator.BuildRoadFromWaypoints(
                terrain, nh109Waypoints, RoadMeshPath, MountainRoadGenerator.RoadMaterialPath, 1500);

            CreateNainiLakeWater();
            CreateRealLandmarkSignboards(terrain);

            CarAndUiBuilder.BuildCarUiAndCamera();
            AndroidMobileOptimizer.ApplyAll();

            EnsureBothScenesInBuildSettings();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            Debug.Log("[HillDrive] Built small-scale real-data Haldwani -> Nainital (NH-109) map!");
        }

        private static Terrain CreateGeoTerrain()
        {
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, TerrainDataPath);
            }

            int hRes = HimalayanTerrainGenerator.HeightmapResolution;
            td.heightmapResolution = hRes;
            td.alphamapResolution = HimalayanTerrainGenerator.AlphamapResolution;
            td.SetDetailResolution(HimalayanTerrainGenerator.DetailResolution, 16);
            td.size = new Vector3(TerrainWidth, TerrainHeight, TerrainLength);

            // Load real SRTM/DEM heightmap from Assets/Heightmaps/Nainital if provided; otherwise compute IDW geo-terrain
            float[,] customHeights = HimalayanTerrainGenerator.LoadCustomHeightmapFromFolder("Assets/Heightmaps/Nainital", hRes);
            if (customHeights != null)
            {
                td.SetHeights(0, 0, customHeights);
            }
            else
            {
                // Convert geo anchors once
                var anchorsWorld = new Vector3[GeoAnchors.Length];
                for (int i = 0; i < GeoAnchors.Length; i++) anchorsWorld[i] = GeoAnchors[i].ToWorld();
                Vector3 nainiLakePos = anchorsWorld[8]; // NAINITAL LAKE
                Vector3 haldwaniPos = anchorsWorld[0];

                var heights = new float[hRes, hRes];
                for (int z = 0; z < hRes; z++)
                {
                    float wz = (float)z / (hRes - 1) * TerrainLength;
                    for (int x = 0; x < hRes; x++)
                    {
                        float wx = (float)x / (hRes - 1) * TerrainWidth;

                        // IDW elevation field computed from real Uttarakhand GPS/elevation points
                        float weightedSum = 0f;
                        float weightTotal = 0f;
                        for (int a = 0; a < anchorsWorld.Length; a++)
                        {
                            float dx = wx - anchorsWorld[a].x;
                            float dz = wz - anchorsWorld[a].z;
                            float r = GeoAnchors[a].InfluenceRadius;
                            float d2 = dx * dx + dz * dz + 1600f;
                            float w = (r * r) / d2;
                            weightedSum += anchorsWorld[a].y * w;
                            weightTotal += w;
                        }
                        float baseY = weightedSum / Mathf.Max(0.0001f, weightTotal);

                        // Flatten Bhabhar plains in the far south near Haldwani
                        float plainsFactor = Mathf.Clamp01((wz - haldwaniPos.z) / 380f);
                        float ridged = RidgedNoise(wx * 0.0022f + 1.4f, wz * 0.0022f + 3.7f, 4);
                        float detail = Mathf.PerlinNoise(wx * 0.008f, wz * 0.008f) * 14f;
                        float y = baseY + plainsFactor * (ridged * 78f + detail - 22f);

                        // Carve crescent Naini Lake tectonic basin around Naini Lake anchor
                        float lx = (wx - nainiLakePos.x) / 105f;
                        float lz = (wz - nainiLakePos.z) / 145f;
                        float lakeDist = Mathf.Sqrt(lx * lx + lz * lz);
                        if (lakeDist < 1.35f)
                        {
                            float bowl = 1f - Mathf.SmoothStep(0.55f, 1.35f, lakeDist);
                            float lakeBedY = nainiLakePos.y - 12f;
                            y = Mathf.Lerp(y, lakeBedY, bowl);
                        }

                        heights[z, x] = Mathf.Clamp01(y / TerrainHeight);
                    }
                }

                td.SetHeights(0, 0, heights);
            }

            // Reuse existing TerrainLayers and tree/grass prototypes
            var baseTd = AssetDatabase.LoadAssetAtPath<TerrainData>(HimalayanTerrainGenerator.TerrainDataPath);
            if (baseTd != null)
            {
                td.terrainLayers = baseTd.terrainLayers;
                td.treePrototypes = baseTd.treePrototypes;
                td.detailPrototypes = baseTd.detailPrototypes;
                td.RefreshPrototypes();
            }

            GameObject go = Terrain.CreateTerrainGameObject(td);
            go.name = "HaldwaniNainitalTerrain";
            go.transform.position = Vector3.zero;
            go.isStatic = true;

            Terrain terrain = go.GetComponent<Terrain>();
            HimalayanTerrainGenerator.ConfigureMobileTerrainSettings(terrain);
            EditorUtility.SetDirty(td);
            return terrain;
        }

        private static List<Vector3> BuildSwitchbackRouteFromGeoAnchors()
        {
            // Collect real road geo anchors (Haldwani -> Kathgodam -> Ranibagh -> Salari -> Jeolikote -> Beerbhatti -> Hanuman Garhi -> Tallital -> Naini Lake)
            var core = new List<Vector3>();
            for (int i = 0; i < GeoAnchors.Length; i++)
            {
                if (GeoAnchors[i].IsRoadPoint)
                    core.Add(GeoAnchors[i].ToWorld());
            }

            // Build sweeping, well-spaced mountain switchbacks between hill anchors without razor U-turns or crossings
            var waypoints = new List<Vector3>();
            waypoints.Add(core[0]); // Haldwani
            waypoints.Add(Vector3.Lerp(core[0], core[1], 0.5f));
            waypoints.Add(core[1]); // Kathgodam
            waypoints.Add(core[2]); // Ranibagh

            // Hill segments: Ranibagh -> Salari -> Jeolikote -> Beerbhatti -> Hanuman Garhi
            for (int i = 2; i < 6; i++)
            {
                Vector3 prevPt = waypoints[waypoints.Count - 1];
                Vector3 a = core[i];
                Vector3 b = core[i + 1];
                Vector3 dir = b - a;
                float seg2D = new Vector2(dir.x, dir.z).magnitude;
                Vector3 flatDir = new Vector3(dir.x, 0f, dir.z).normalized;
                if (flatDir.sqrMagnitude < 0.0001f) flatDir = Vector3.forward;
                Vector3 perp = Vector3.Cross(Vector3.up, flatDir).normalized;

                if (i == 4)
                {
                    // Jeolikote -> Beerbhatti: swing East (+perp) outside the next ridge leg so there is zero overlap
                    Vector3 mid = Vector3.Lerp(a, b, 0.50f) + perp * 56f;
                    waypoints.Add(mid);
                }
                else if (i == 5)
                {
                    // Beerbhatti -> Hanuman Garhi: swing Northeast (+perp) along upper ridge, never south toward Jeolikote
                    waypoints.Add(Vector3.Lerp(a, b, 0.35f) + perp * 64f);
                    waypoints.Add(Vector3.Lerp(a, b, 0.72f) + perp * 42f);
                }
                else
                {
                    float sign = (i % 2 == 0) ? 1f : -1f;
                    if (seg2D < 240f)
                    {
                        float swing = Mathf.Clamp(seg2D * 0.32f, 55f, 88f);
                        waypoints.Add(Vector3.Lerp(a, b, 0.50f) + perp * (swing * sign));
                    }
                    else
                    {
                        // Wide horseshoe switchback legs with >= 70m separation between turns
                        float swing = Mathf.Clamp(seg2D * 0.28f, 70f, 110f);
                        waypoints.Add(Vector3.Lerp(a, b, 0.30f) + perp * (swing * sign));
                        waypoints.Add(Vector3.Lerp(a, b, 0.70f) - perp * (swing * sign * 0.85f));
                    }
                }
                waypoints.Add(b);
            }

            // Hanuman Garhi -> Tallital -> Naini Lake promenade finish (wide sweeping ridge arc)
            Vector3 hg = core[6];
            Vector3 finish = core[8] + new Vector3(58f, 0.6f, -35f);
            Vector3 tallitalArc = Vector3.Lerp(hg, finish, 0.50f) + new Vector3(36f, 0f, -14f);
            waypoints.Add(tallitalArc);
            waypoints.Add(finish);

            // 2D clearance enforcement pass so non-adjacent switchback points stay >= 56m apart (prevents terrain cliff bury)
            const float minLegSeparation = 56f;
            for (int iter = 0; iter < 12; iter++)
            {
                for (int i = 2; i < waypoints.Count - 1; i++)
                {
                    for (int j = i + 2; j < waypoints.Count; j++)
                    {
                        Vector2 pi = new Vector2(waypoints[i].x, waypoints[i].z);
                        Vector2 pj = new Vector2(waypoints[j].x, waypoints[j].z);
                        Vector2 delta = pi - pj;
                        float dist = delta.magnitude;
                        if (dist < minLegSeparation)
                        {
                            Vector2 pushDir = dist > 0.01f ? delta / dist : new Vector2(1f, 0f);
                            float push = (minLegSeparation - dist) * 0.55f;
                            Vector3 wi = waypoints[i];
                            wi.x = Mathf.Clamp(wi.x + pushDir.x * push, 140f, TerrainWidth - 140f);
                            wi.z = Mathf.Clamp(wi.z + pushDir.y * push, 140f, TerrainLength - 140f);
                            waypoints[i] = wi;

                            if (j < waypoints.Count - 1)
                            {
                                Vector3 wj = waypoints[j];
                                wj.x = Mathf.Clamp(wj.x - pushDir.x * push, 140f, TerrainWidth - 140f);
                                wj.z = Mathf.Clamp(wj.z - pushDir.y * push, 140f, TerrainLength - 140f);
                                waypoints[j] = wj;
                            }
                        }
                    }
                }
            }

            // Smooth monotonic grade clamping (max 10.5% climb so Thar climbs smoothly)
            for (int pass = 0; pass < 6; pass++)
            {
                for (int i = 1; i < waypoints.Count; i++)
                {
                    float dist2D = Vector2.Distance(new Vector2(waypoints[i - 1].x, waypoints[i - 1].z), new Vector2(waypoints[i].x, waypoints[i].z));
                    float maxStep = Mathf.Max(2f, dist2D * 0.105f);
                    float dy = waypoints[i].y - waypoints[i - 1].y;
                    if (Mathf.Abs(dy) > maxStep)
                    {
                        Vector3 p = waypoints[i];
                        p.y = waypoints[i - 1].y + Mathf.Sign(dy) * maxStep;
                        waypoints[i] = p;
                    }
                }
            }

            return waypoints;
        }

        private static void CreateNainiLakeWater()
        {
            Vector3 lakeCenter = GeoAnchors[8].ToWorld();
            var lake = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lake.name = "NainiLake_Water";
            lake.transform.position = new Vector3(lakeCenter.x, lakeCenter.y - 1.2f, lakeCenter.z);
            lake.transform.localScale = new Vector3(230f, 1.5f, 320f);
            UnityEngine.Object.DestroyImmediate(lake.GetComponent<Collider>());

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material lakeMat = ProceduralAssetFactory.GetOrCreateMaterial(
                "Assets/_Project/Materials/Mat_NainiLakeWater.mat", urpLit, new Color(0.06f, 0.28f, 0.34f, 0.92f), 0.92f, true);
            lake.GetComponent<Renderer>().sharedMaterial = lakeMat;
        }

        private static void CreateRealLandmarkSignboards(Terrain terrain)
        {
            var root = new GameObject("NH109_Landmarks");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material boardMat = ProceduralAssetFactory.GetOrCreateMaterial(
                "Assets/_Project/Materials/Mat_HighwaySignGreen.mat", urpLit, new Color(0.07f, 0.34f, 0.17f), 0.2f, true);
            Material postMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");

            for (int i = 0; i < GeoAnchors.Length; i++)
            {
                if (!GeoAnchors[i].IsRoadPoint) continue;
                Vector3 p = GeoAnchors[i].ToWorld();
                Vector3 signPos = p + new Vector3(6.2f, 0f, 0f);
                if (terrain != null)
                {
                    signPos.y = terrain.SampleHeight(signPos) + terrain.transform.position.y;
                }

                var sign = new GameObject($"Sign_{GeoAnchors[i].Name.Replace("\n", "_")}");
                sign.transform.SetParent(root.transform, false);
                sign.transform.position = signPos;

                // Orient sign to face approaching driver from previous anchor
                if (i > 0)
                {
                    Vector3 prev = GeoAnchors[i - 1].ToWorld();
                    Vector3 dir = new Vector3(p.x - prev.x, 0f, p.z - prev.z);
                    if (dir.sqrMagnitude > 0.01f)
                        sign.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }

                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(sign.transform, false);
                post.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                post.transform.localScale = new Vector3(0.12f, 1.6f, 0.12f);
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
                if (postMat != null) post.GetComponent<Renderer>().sharedMaterial = postMat;

                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.SetParent(sign.transform, false);
                board.transform.localPosition = new Vector3(0f, 3.1f, 0f);
                board.transform.localScale = new Vector3(3.6f, 1.5f, 0.12f);
                UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
                board.GetComponent<Renderer>().sharedMaterial = boardMat;

                var labelGo = new GameObject("Text");
                labelGo.transform.SetParent(board.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, 0f, -0.55f);
                labelGo.transform.localScale = new Vector3(1f / 3.6f, 1f / 1.5f, 1f);
                var tmp = labelGo.AddComponent<TextMeshPro>();
                tmp.text = GeoAnchors[i].Name;
                tmp.fontSize = 4.2f;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
            }
        }

        private static void EnsureBothScenesInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/HillDrive.unity", true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static float RidgedNoise(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = Mathf.PerlinNoise(x * freq, y * freq);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                sum += r * r * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.05f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }
    }
}
