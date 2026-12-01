using System;
using System.Collections.Generic;
using System.IO;
using HillDrive.Environment;
using HillDrive.Gameplay;
using TMPro;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace HillDrive.Editor
{
    /// <summary>
    /// Phase 2 Generator for the realistic narrow Himalayan "UttarakhandRoute" map.
    /// Features:
    /// - Variable single-vehicle width (3.3 - 3.7m) with passing bay pull-outs (5.5m) every ~190m & widened hairpins (5.2m).
    /// - Multi-material worn mountain asphalt (faded centerline, dark bitumen patches, gravel/potholed stretches).
    /// - Separate soft shoulder mesh & collider (0.85m loose gravel/dirt) with lower PhysicsMaterial friction.
    /// - Asymmetric hillside carving matching the variable road & shoulder profile.
    /// - Patchy safety barriers (~38% steel crash barriers, ~14% vintage stone parapet walls, ~48% exposed open drops).
    /// - Himalayan roadside shrines (Mandir props), BRO milestones, chevron signs, retaining walls, and rock boulders.
    /// </summary>
    public static class UttarakhandRouteGenerator
    {
        public const string ScenePath = "Assets/_Project/Scenes/UttarakhandRoute.unity";
        public const string TerrainDataPath = "Assets/_Project/Terrain/UttarakhandRouteTerrainData.asset";
        public const string RoadMeshPath = "Assets/_Project/Terrain/UttarakhandRouteRoadMesh.asset";
        public const string ShoulderMeshPath = "Assets/_Project/Terrain/UttarakhandRouteShoulderMesh.asset";

        public const string MatWornAsphaltPath = "Assets/_Project/Materials/Mat_NarrowRoadWornAsphalt.mat";
        public const string MatPatchedPath = "Assets/_Project/Materials/Mat_NarrowRoadPatched.mat";
        public const string MatGravelPotholePath = "Assets/_Project/Materials/Mat_NarrowRoadGravelPothole.mat";
        public const string MatSoftShoulderPath = "Assets/_Project/Materials/Mat_SoftShoulder.mat";
        public const string AsphaltPhysicsMatPath = "Assets/_Project/Materials/PhysicMaterial_PavedAsphalt.physicMaterial";
        public const string ShoulderPhysicsMatPath = "Assets/_Project/Materials/PhysicMaterial_SoftShoulder.physicMaterial";

        public const int TerrainWidth = 2400;
        public const int TerrainLength = 2400;
        public const int TerrainHeight = 650;
        public const int HeightmapResolution = 513; // Mobile 60 FPS heightmap resolution
        public const int AlphamapResolution = 512;

        public const float BaseSingleLaneWidth = 3.5f;
        public const float PassingBayWidth = 5.5f;
        public const float HairpinWidth = 5.2f;
        public const float SoftShoulderWidth = 0.85f;
        public const float HillsideCutSlope = 0.85f;
        public const float HillsideDropSlope = 0.80f;
        public const float MaxCarveDistance = 65.0f;

        public struct RoadSample
        {
            public Vector3 Position;
            public Vector3 Forward;
            public Vector3 Right;
            public float Distance;
            public float HillsideSign; // +1 if +Right is uphill cut, -1 if -Right is uphill cut
            public float RoadWidth;    // Dynamic variable width (3.3m - 5.6m)
            public int MaterialType;   // 0 = Worn Asphalt, 1 = Patched Asphalt, 2 = Gravel Pothole
            public float NormalizedT;  // 0..1 spline progress
            public bool IsSheerCut;    // Phase 6: true on ~35% sheer vertical cliff sections
        }

        private struct RoadLandmark
        {
            public string Title;
            public string Subtitle;
            public int KnotIndex;
        }

        private static readonly RoadLandmark[] Landmarks =
        {
            new RoadLandmark { Title = "DEV BHOOMI UTTARAKHAND", Subtitle = "WELCOME • NH-58 / NH-07 • ELEV 38m", KnotIndex = 1 },
            new RoadLandmark { Title = "RIDGE 1 • SHIVPURI FLANK", Subtitle = "HAIRPIN CLIMB • CAUTION SHARP TURNS", KnotIndex = 7 },
            new RoadLandmark { Title = "RIDGE 1 CREST • BYASI LOOKOUT", Subtitle = "ELEV 170m • COMMENCING DESCENT", KnotIndex = 18 },
            new RoadLandmark { Title = "ALAKNANDA RIVER CANYON", Subtitle = "VALLEY 1 LOW CORRIDOR • ELEV 115m", KnotIndex = 27 },
            new RoadLandmark { Title = "CAUTION: TEEN DHARA LANDSLIDE", Subtitle = "MUD & FALLING ROCKS • BRO SAFETY", KnotIndex = 36 },
            new RoadLandmark { Title = "RIDGE 2 CREST • KODIYALA PASS", Subtitle = "ELEV 305m • GORGE DESCENT AHEAD", KnotIndex = 49 },
            new RoadLandmark { Title = "WATERFALL STREAM CROSSING", Subtitle = "VALLEY 2 LOW • SLIPPERY ROADBED", KnotIndex = 58 },
            new RoadLandmark { Title = "BURANSH ALPINE SWITCHBACKS", Subtitle = "HIGH MOUNTAIN CLIMB • ENGAGE 4WD", KnotIndex = 71 },
            new RoadLandmark { Title = "CHAR DHAM HIGH PASS SUMMIT", Subtitle = "ELEV 440m (2,180m ASL) • JAI BADRI VISHAL", KnotIndex = 82 }
        };

        [MenuItem("HillDrive/9. Build Uttarakhand Route Map")]
        public static void BuildUttarakhandRouteMap()
        {
            ProceduralAssetFactory.EnsureDirectories();
            if (!File.Exists(Path.Combine(ProceduralAssetFactory.TerrainTexDir, "Terrain_Grass.png")))
            {
                ProceduralAssetFactory.GenerateAllPlaceholders();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Step 1: Build the 3-Ridge Himalayan Spline Route (7.35 km, 5-12% grades)
            var roadRoot = new GameObject("MountainRoadRoot");
            var splineGo = new GameObject("RoadSpline");
            splineGo.transform.SetParent(roadRoot.transform, false);
            var splineContainer = splineGo.AddComponent<SplineContainer>();
            Spline spline = splineContainer.Spline;
            spline.Closed = false;

            List<Vector3> waypoints = BuildHimalayanRouteWaypoints();
            for (int i = 0; i < waypoints.Count; i++)
            {
                spline.Add(new BezierKnot((float3)waypoints[i]), TangentMode.AutoSmooth);
            }

            ClampSplineGradeTangents(spline, 0.142f);
            float totalLength = spline.GetLength();
            Debug.Log($"[HillDrive] UttarakhandRoute Spline length: {totalLength:F0}m ({totalLength / 1000f:F2} km)");

            // Step 2: Sample spline with dynamic variable width (single-lane, passing bays, hairpins)
            int sampleCount = Mathf.Max(600, Mathf.CeilToInt(totalLength / 2.5f));
            List<RoadSample> samples = SampleSplineWithVariableWidth(spline, sampleCount, totalLength);

            // Step 3: Generate Mountain Terrain directly FROM route with asymmetric hillside carving
            Terrain terrain = CreateHimalayanTerrainFromRoute(spline, samples);
            HimalayanTerrainGenerator.SetupAtmosphereAndLighting();

            // Step 4: Build Paved Road Mesh (with 3 worn asphalt/gravel submeshes) & Soft Shoulders Collider
            BuildRoadAndShoulderMeshes(roadRoot.transform, samples);

            // Step 5: Place Patchy Barriers (~38%), Stone Parapets (~14%), Shrines, Milestones, and Walls
            PlaceRoadsideBarriersAndProps(roadRoot.transform, terrain, spline, totalLength, samples);

            // Step 6: Create River Water in Valley 1 canyon low point
            CreateAlaknandaRiverWater();

            // Step 7: Create Landmark Signboards, Hazards & Config
            CreateLandmarkSignboards(terrain, waypoints);
            CreateRoadHazardZones(waypoints);
            var routeConfig = CreateRouteConfigManager();

            // Step 7b: Phase 6 River Crossing, Causeway, Boulders & Broken Road Sections
            RiverCrossingBuilder.BuildValley2RiverCrossing(roadRoot.transform, terrain, spline, routeConfig);
            RiverCrossingBuilder.BuildValley1RiverbedWash(roadRoot.transform, terrain, spline);
            RiverCrossingBuilder.BuildBrokenRoadPatches(roadRoot.transform, terrain, spline);

            // Step 8: Build TharCar, Touch Controls UI, and 360 Camera
            CarAndUiBuilder.BuildCarUiAndCamera();
            AndroidMobileOptimizer.ApplyAll();

            // Clean up any stray embedded cameras from vehicle models
            foreach (var c in Camera.allCameras)
            {
                if (c != Camera.main && c.name != "Main Camera")
                {
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
                }
            }

            EnsureSceneInBuildSettings();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            Debug.Log($"[HillDrive] Successfully built Phase 2 UttarakhandRoute! Narrow variable road, soft shoulders, patchy barriers, 60 FPS mobile ready.");
        }

        public static List<Vector3> BuildHimalayanRouteWaypoints()
        {
            Vector2 center = new Vector2(1300f, 1300f);
            float scale = 0.74f;

            List<Vector2> plan2D = new List<Vector2>
            {
                // Ridge 1 Climb with crisp Hairpin Bends (Knots 0..18)
                new Vector2(250, 250), new Vector2(390, 310), new Vector2(540, 355), new Vector2(700, 375), new Vector2(860, 360),
                new Vector2(980, 390), new Vector2(1015, 455), new Vector2(965, 515), new Vector2(840, 525), new Vector2(700, 535),
                new Vector2(550, 545), new Vector2(410, 560), new Vector2(315, 600), new Vector2(275, 670), new Vector2(320, 740),
                new Vector2(430, 775), new Vector2(565, 780), new Vector2(695, 770), new Vector2(810, 745),

                // Ridge 1 Descent into Valley 1 with round bends (Knots 19..26)
                new Vector2(880, 710), new Vector2(970, 660), new Vector2(1040, 620), new Vector2(1110, 650), new Vector2(1130, 730),
                new Vector2(1110, 810), new Vector2(1070, 890), new Vector2(1050, 970),

                // Straightaway 1: Alaknanda River Canyon floor corridor (~600m) (Knots 27..31)
                new Vector2(1060, 1090), new Vector2(1080, 1220), new Vector2(1100, 1350), new Vector2(1110, 1480), new Vector2(1100, 1600),

                // Ridge 2 Climb (Knots 32..49)
                new Vector2(1000, 1680), new Vector2(860, 1740), new Vector2(720, 1770), new Vector2(580, 1770), new Vector2(460, 1750),
                new Vector2(370, 1800), new Vector2(360, 1880), new Vector2(430, 1940), new Vector2(560, 1960), new Vector2(700, 1970),
                new Vector2(840, 1980), new Vector2(970, 2000), new Vector2(1060, 2060), new Vector2(1060, 2140), new Vector2(980, 2190),
                new Vector2(850, 2220), new Vector2(710, 2230), new Vector2(570, 2220),

                // Ridge 2 Descent into Valley 2 Gorge (Knots 50..59)
                new Vector2(470, 2280), new Vector2(450, 2360), new Vector2(530, 2420), new Vector2(670, 2440), new Vector2(820, 2450),
                new Vector2(970, 2440), new Vector2(1110, 2420), new Vector2(1240, 2380), new Vector2(1340, 2320), new Vector2(1410, 2240),

                // Straightaway 2: High Gorge / Plateau corridor (~550m) (Knots 60..63)
                new Vector2(1490, 2120), new Vector2(1580, 1990), new Vector2(1660, 1860), new Vector2(1740, 1730),

                // Ridge 3 High Alpine Pass Climb with 4 tight switchbacks (Knots 64..82)
                new Vector2(1840, 1610), new Vector2(1940, 1490), new Vector2(2030, 1370), new Vector2(2090, 1300), new Vector2(2160, 1310),
                new Vector2(2180, 1380), new Vector2(2170, 1510), new Vector2(2150, 1640), new Vector2(2140, 1770), new Vector2(2160, 1860),
                new Vector2(2220, 1910), new Vector2(2280, 1870), new Vector2(2320, 1750), new Vector2(2360, 1630), new Vector2(2400, 1510),
                new Vector2(2450, 1440), new Vector2(2510, 1460), new Vector2(2520, 1540), new Vector2(2500, 1660), new Vector2(2470, 1780),
                new Vector2(2440, 1900)
            };

            for (int i = 0; i < plan2D.Count; i++)
            {
                plan2D[i] = center + (plan2D[i] - center) * scale;
            }

            float[] cum2D = new float[plan2D.Count];
            for (int i = 1; i < plan2D.Count; i++)
            {
                cum2D[i] = cum2D[i - 1] + Vector2.Distance(plan2D[i - 1], plan2D[i]);
            }

            int[] keyIndices = { 0, 18, 26, 31, 49, 59, 63, plan2D.Count - 1 };
            float[] keyHeights = { 38f, 170f, 115f, 138f, 305f, 225f, 250f, 440f };

            float[] knotY = new float[plan2D.Count];
            for (int k = 0; k < keyIndices.Length - 1; k++)
            {
                int s = keyIndices[k];
                int e = keyIndices[k + 1];
                float sDist = cum2D[s];
                float eDist = cum2D[e];
                float span = eDist - sDist;
                for (int i = s; i <= e; i++)
                {
                    float frac = span > 0.001f ? (cum2D[i] - sDist) / span : 0f;
                    knotY[i] = Mathf.Lerp(keyHeights[k], keyHeights[k + 1], frac);
                }
            }

            var result = new List<Vector3>(plan2D.Count);
            for (int i = 0; i < plan2D.Count; i++)
            {
                result.Add(new Vector3(plan2D[i].x, knotY[i], plan2D[i].y));
            }

            return result;
        }

        private static void ClampSplineGradeTangents(Spline spline, float maxSlope)
        {
            for (int i = 0; i < spline.Count; i++)
            {
                var knot = spline[i];
                float3 tIn = knot.TangentIn;
                float3 tOut = knot.TangentOut;
                float hIn = math.length(new float2(tIn.x, tIn.z));
                float hOut = math.length(new float2(tOut.x, tOut.z));
                if (hIn > 0.001f) tIn.y = math.clamp(tIn.y, -hIn * maxSlope, hIn * maxSlope);
                if (hOut > 0.001f) tOut.y = math.clamp(tOut.y, -hOut * maxSlope, hOut * maxSlope);
                knot.TangentIn = tIn;
                knot.TangentOut = tOut;
                spline[i] = knot;
            }
        }

        private static List<RoadSample> SampleSplineWithVariableWidth(Spline spline, int count, float totalLength)
        {
            var list = new List<RoadSample>(count + 1);
            float accumDist = 0f;
            Vector3 prev = (Vector3)spline.EvaluatePosition(0f);

            Vector2 m1 = new Vector2(600f, 600f);
            Vector2 m2 = new Vector2(750f, 2050f);
            Vector2 m3 = new Vector2(2300f, 1600f);

            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                Vector3 pos = (Vector3)spline.EvaluatePosition(t);
                Vector3 tan = (Vector3)spline.EvaluateTangent(t);
                if (tan.sqrMagnitude < 0.0001f) tan = Vector3.forward;
                tan.Normalize();

                Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                if (i > 0) accumDist += Vector3.Distance(prev, pos);
                prev = pos;

                float dist = accumDist;

                // 1. Base single-vehicle width (3.32 - 3.68m)
                float baseW = BaseSingleLaneWidth + Mathf.Sin(dist * 0.035f) * 0.18f;

                // 2. Hairpin turn widening (up to 5.2m)
                float tAhead = Mathf.Clamp01((dist + 12f) / totalLength);
                Vector3 tanAhead = ((Vector3)spline.EvaluateTangent(tAhead)).normalized;
                float turnAngle = Vector3.Angle(flatFwd, new Vector3(tanAhead.x, 0f, tanAhead.z).normalized);
                float hairpinFactor = Mathf.Clamp01((turnAngle - 7f) / 10f);
                float hairpinW = hairpinFactor * (HairpinWidth - BaseSingleLaneWidth);

                // 3. Passing bay pull-outs every ~190m (30m long + 12m tapers, up to 5.6m)
                float bayCycle = dist % 190f;
                float bayFactor = 0f;
                if (bayCycle >= 20f && bayCycle <= 65f)
                {
                    if (bayCycle < 32f) bayFactor = Mathf.SmoothStep(0f, 1f, (bayCycle - 20f) / 12f);
                    else if (bayCycle <= 53f) bayFactor = 1f;
                    else bayFactor = Mathf.SmoothStep(1f, 0f, (bayCycle - 53f) / 12f);
                }
                float bayW = bayFactor * (PassingBayWidth - BaseSingleLaneWidth + 0.15f);

                float roadWidth = Mathf.Max(baseW + hairpinW, baseW + bayW);

                // Material selection:
                // 2 = Gravel Pothole (Landslide corridor: 2650-3050m, Canyon river: 4600-4850m)
                // 1 = Patched Asphalt (every 75m for 18m)
                // 0 = Worn Asphalt
                int matType = 0;
                if ((dist >= 2650f && dist <= 3050f) || (dist >= 4600f && dist <= 4850f))
                {
                    matType = 2;
                }
                else if ((dist % 75f) < 18f)
                {
                    matType = 1;
                }

                // Hillside orientation
                Vector2 mountainCenter = (pos.z < 1000f) ? m1 : ((pos.x < 1450f) ? m2 : m3);
                Vector2 toMountain = (mountainCenter - new Vector2(pos.x, pos.z)).normalized;
                float dot = toMountain.x * right.x + toMountain.y * right.z;
                float hillsideSign = dot >= 0f ? 1.0f : -1.0f;

                list.Add(new RoadSample
                {
                    Position = pos,
                    Forward = tan,
                    Right = right,
                    Distance = accumDist,
                    HillsideSign = hillsideSign,
                    RoadWidth = roadWidth,
                    MaterialType = matType,
                    NormalizedT = t,
                    IsSheerCut = UttarakhandRouteConfig.IsSheerCutNormalized(t)
                });
            }

            return list;
        }

        private static Terrain CreateHimalayanTerrainFromRoute(Spline spline, List<RoadSample> samples)
        {
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, TerrainDataPath);
            }

            int hRes = HeightmapResolution;
            td.heightmapResolution = hRes;
            td.alphamapResolution = AlphamapResolution;
            td.SetDetailResolution(AlphamapResolution, 16);
            td.size = new Vector3(TerrainWidth, TerrainHeight, TerrainLength);

            float[,] heights = new float[hRes, hRes];
            float cellWorldX = (float)TerrainWidth / (hRes - 1);
            float cellWorldZ = (float)TerrainLength / (hRes - 1);

            // 1. Base Himalayan mountain background heights
            for (int z = 0; z < hRes; z++)
            {
                float wz = z * cellWorldZ;
                for (int x = 0; x < hRes; x++)
                {
                    float wx = x * cellWorldX;

                    float distM1 = Vector2.Distance(new Vector2(wx, wz), new Vector2(600f, 600f));
                    float peak1 = Mathf.Max(0f, 1f - distM1 / 550f) * 230f;

                    float distM2 = Vector2.Distance(new Vector2(wx, wz), new Vector2(750f, 2050f));
                    float peak2 = Mathf.Max(0f, 1f - distM2 / 650f) * 360f;

                    float distM3 = Vector2.Distance(new Vector2(wx, wz), new Vector2(2300f, 1600f));
                    float peak3 = Mathf.Max(0f, 1f - distM3 / 700f) * 490f;

                    float rNoise = RidgedNoise(wx * 0.0016f + 3.1f, wz * 0.0016f + 1.8f, 4) * 110f;
                    float pNoise = Mathf.PerlinNoise(wx * 0.0035f, wz * 0.0035f) * 40f;

                    float canyonDist = (wx * 0.45f + wz * 0.55f);
                    float riverFactor = Mathf.Clamp01(canyonDist / 600f);
                    float baseElev = Mathf.Lerp(16f, 120f, riverFactor);

                    float y = baseElev + peak1 + peak2 + peak3 + rNoise + pNoise;
                    if (canyonDist < 350f)
                    {
                        y = Mathf.Min(y, Mathf.SmoothStep(12f, 35f, canyonDist / 350f));
                    }

                    heights[z, x] = Mathf.Clamp01(y / TerrainHeight);
                }
            }

            // 2. Asymmetric Hillside Carving matching Variable Road Width + Soft Shoulders
            float[,] minSampleDistSq = new float[hRes, hRes];
            int[,] closestSampleIdx = new int[hRes, hRes];
            for (int z = 0; z < hRes; z++)
                for (int x = 0; x < hRes; x++)
                {
                    minSampleDistSq[z, x] = float.MaxValue;
                    closestSampleIdx[z, x] = -1;
                }

            float maxSearchDistSq = MaxCarveDistance * MaxCarveDistance;
            int padCells = Mathf.CeilToInt(MaxCarveDistance / Mathf.Min(cellWorldX, cellWorldZ)) + 1;

            for (int i = 0; i < samples.Count; i++)
            {
                RoadSample s = samples[i];
                int cx = Mathf.RoundToInt(s.Position.x / cellWorldX);
                int cz = Mathf.RoundToInt(s.Position.z / cellWorldZ);

                int x0 = Mathf.Max(0, cx - padCells);
                int x1 = Mathf.Min(hRes - 1, cx + padCells);
                int z0 = Mathf.Max(0, cz - padCells);
                int z1 = Mathf.Min(hRes - 1, cz + padCells);

                for (int gz = z0; gz <= z1; gz++)
                {
                    float wz = gz * cellWorldZ;
                    float dz = wz - s.Position.z;
                    for (int gx = x0; gx <= x1; gx++)
                    {
                        float wx = gx * cellWorldX;
                        float dx = wx - s.Position.x;
                        float d2 = dx * dx + dz * dz;
                        if (d2 < maxSearchDistSq && d2 < minSampleDistSq[gz, gx])
                        {
                            minSampleDistSq[gz, gx] = d2;
                            closestSampleIdx[gz, gx] = i;
                        }
                    }
                }
            }

            for (int gz = 0; gz < hRes; gz++)
            {
                float wz = gz * cellWorldZ;
                for (int gx = 0; gx < hRes; gx++)
                {
                    float d2 = minSampleDistSq[gz, gx];
                    if (d2 >= maxSearchDistSq) continue;

                    int sIdx = closestSampleIdx[gz, gx];
                    if (sIdx < 0) continue;

                    RoadSample s = samples[sIdx];
                    float wx = gx * cellWorldX;
                    float dx = wx - s.Position.x;
                    float dz = wz - s.Position.z;

                    float lateralOffset = (dx * s.Right.x + dz * s.Right.z) * s.HillsideSign;
                    float curH = heights[gz, gx] * TerrainHeight;
                    float roadBedY = s.Position.y - 0.22f;

                    // Dynamically calculate local flat shoulder limit matching variable width
                    float flatLimitHill = s.RoadWidth * 0.5f + SoftShoulderWidth + 0.35f;
                    float flatLimitKhai = s.IsSheerCut ? (s.RoadWidth * 0.5f - 0.15f) : flatLimitHill;

                    float targetH;
                    if (lateralOffset >= -flatLimitKhai && lateralOffset <= flatLimitHill)
                    {
                        targetH = roadBedY;
                    }
                    else if (lateralOffset > flatLimitHill)
                    {
                        // UPHILL CUT: Rock face cuts UP into the hillside
                        float cutDist = lateralOffset - flatLimitHill;
                        float cutH = roadBedY + cutDist * HillsideCutSlope;
                        float blendT = Mathf.Clamp01(cutDist / (MaxCarveDistance - flatLimitHill));
                        float smoothBlend = blendT * blendT * (3f - 2f * blendT);
                        targetH = Mathf.Lerp(cutH, Mathf.Max(curH, cutH), smoothBlend);
                    }
                    else
                    {
                        // DOWNHILL KHAI: Sheer vertical cliff drop on sheer-cut sections, sloped drop otherwise
                        float dropDist = -lateralOffset - flatLimitKhai;
                        float dropSlope = s.IsSheerCut ? 3.2f : HillsideDropSlope;
                        float dropH = roadBedY - dropDist * dropSlope;
                        float blendT = Mathf.Clamp01(dropDist / (MaxCarveDistance - flatLimitKhai));
                        float smoothBlend = blendT * blendT * (3f - 2f * blendT);
                        targetH = Mathf.Lerp(dropH, Mathf.Min(curH, dropH), smoothBlend);
                    }

                    targetH = Mathf.Clamp(targetH, 12f, TerrainHeight - 10f);
                    heights[gz, gx] = targetH / TerrainHeight;
                }
            }

            td.SetHeights(0, 0, heights);

            // Assign Himalayan texture layers
            var layers = new List<TerrainLayer>();
            string[] layerNames = { "Layer_Grass", "Layer_Rock", "Layer_Soil", "Layer_Snow" };
            foreach (var lName in layerNames)
            {
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"Assets/_Project/Terrain/{lName}.terrainlayer");
                if (l != null) layers.Add(l);
            }
            if (layers.Count > 0) td.terrainLayers = layers.ToArray();

            ApplyTerrainAlphamap(td, hRes, samples);

            var oldTerrain = GameObject.Find("UttarakhandTerrain");
            if (oldTerrain != null) UnityEngine.Object.DestroyImmediate(oldTerrain);

            var terrainGo = Terrain.CreateTerrainGameObject(td);
            terrainGo.name = "UttarakhandTerrain";
            terrainGo.transform.position = Vector3.zero;
            var terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 8f;
            terrain.basemapDistance = 450f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return terrain;
        }

        private static void ApplyTerrainAlphamap(TerrainData td, int hRes, List<RoadSample> samples)
        {
            int aRes = td.alphamapResolution;
            int layerCount = td.terrainLayers.Length;
            if (layerCount < 2) return;

            float[,,] alphas = new float[aRes, aRes, layerCount];
            float cellWorldX = (float)TerrainWidth / (aRes - 1);
            float cellWorldZ = (float)TerrainLength / (aRes - 1);

            for (int z = 0; z < aRes; z++)
            {
                float normZ = (float)z / (aRes - 1);
                for (int x = 0; x < aRes; x++)
                {
                    float normX = (float)x / (aRes - 1);
                    float steepness = td.GetSteepness(normX, normZ);
                    float heightM = td.GetHeight(Mathf.RoundToInt(normX * (hRes - 1)), Mathf.RoundToInt(normZ * (hRes - 1)));

                    float rockW = Mathf.Clamp01((steepness - 20f) / 14f);
                    float snowW = layerCount >= 4 ? Mathf.Clamp01((heightM - 380f) / 60f) : 0f;
                    float soilW = Mathf.Clamp01(heightM < 70f ? (70f - heightM) / 50f : 0f);
                    float grassW = Mathf.Clamp01(1f - (rockW + snowW + soilW));

                    float total = grassW + rockW + soilW + snowW;
                    if (total > 0.0001f)
                    {
                        alphas[z, x, 0] = grassW / total;
                        alphas[z, x, 1] = rockW / total;
                        if (layerCount > 2) alphas[z, x, 2] = soilW / total;
                        if (layerCount > 3) alphas[z, x, 3] = snowW / total;
                    }
                }
            }

            // Paint dirt/soil along roadside soft shoulders
            if (layerCount > 2)
            {
                for (int i = 0; i < samples.Count; i += 2)
                {
                    RoadSample s = samples[i];
                    float shoulderOuter = s.RoadWidth * 0.5f + SoftShoulderWidth + 2.5f;
                    float shoulderSq = shoulderOuter * shoulderOuter;
                    int aPad = Mathf.CeilToInt(shoulderOuter / Mathf.Min(cellWorldX, cellWorldZ)) + 1;

                    int cx = Mathf.RoundToInt(s.Position.x / cellWorldX);
                    int cz = Mathf.RoundToInt(s.Position.z / cellWorldZ);
                    int x0 = Mathf.Max(0, cx - aPad);
                    int x1 = Mathf.Min(aRes - 1, cx + aPad);
                    int z0 = Mathf.Max(0, cz - aPad);
                    int z1 = Mathf.Min(aRes - 1, cz + aPad);

                    for (int gz = z0; gz <= z1; gz++)
                    {
                        float dz = gz * cellWorldZ - s.Position.z;
                        for (int gx = x0; gx <= x1; gx++)
                        {
                            float dx = gx * cellWorldX - s.Position.x;
                            float d2 = dx * dx + dz * dz;
                            if (d2 <= shoulderSq)
                            {
                                float d = Mathf.Sqrt(d2);
                                float sWeight = Mathf.Clamp01(1f - Mathf.Abs(d - (s.RoadWidth * 0.5f)) / 3.5f) * 0.85f;
                                alphas[gz, gx, 0] *= (1f - sWeight);
                                alphas[gz, gx, 1] *= (1f - sWeight);
                                alphas[gz, gx, 2] = Mathf.Max(alphas[gz, gx, 2], sWeight);
                            }
                        }
                    }
                }
            }

            td.SetAlphamaps(0, 0, alphas);
        }

        private static void BuildRoadAndShoulderMeshes(Transform parent, List<RoadSample> samples)
        {
            int count = samples.Count;

            // 1. Paved Road Mesh (2 vertices per cross-section)
            var pavedVerts = new Vector3[count * 2];
            var pavedUvs = new Vector2[count * 2];
            var trisWorn = new List<int>();
            var trisPatched = new List<int>();
            var trisGravel = new List<int>();

            // 2. Soft Shoulders Mesh (6 vertices per cross-section)
            var shoulderVerts = new Vector3[count * 6];
            var shoulderUvs = new Vector2[count * 6];
            var shoulderTris = new List<int>();

            for (int i = 0; i < count; i++)
            {
                RoadSample s = samples[i];
                float hw = s.RoadWidth * 0.5f;
                float shW = SoftShoulderWidth;

                Vector3 leftPaved = s.Position - s.Right * hw;
                Vector3 rightPaved = s.Position + s.Right * hw;

                // Paved road vertices
                int pVi = i * 2;
                pavedVerts[pVi + 0] = leftPaved;
                pavedVerts[pVi + 1] = rightPaved;

                float v = s.Distance / 12f;
                pavedUvs[pVi + 0] = new Vector2(0.02f, v);
                pavedUvs[pVi + 1] = new Vector2(0.98f, v);

                // Soft Shoulder vertices:
                // - Sloped shoulder (~65%): 0.85m loose shoulder + gentle 0.65m skirt
                // - Sheer vertical cut (~35%): valley side has NO shoulder and drops vertically 18m straight down!
                float leftShW = (s.IsSheerCut && s.HillsideSign > 0f) ? 0.0f : shW;
                float rightShW = (s.IsSheerCut && s.HillsideSign < 0f) ? 0.0f : shW;
                float leftSkirtOut = (s.IsSheerCut && s.HillsideSign > 0f) ? 0.04f : (shW + 0.65f);
                float rightSkirtOut = (s.IsSheerCut && s.HillsideSign < 0f) ? 0.04f : (shW + 0.65f);
                float leftSkirtDrop = (s.IsSheerCut && s.HillsideSign > 0f) ? 18.0f : 0.45f;
                float rightSkirtDrop = (s.IsSheerCut && s.HillsideSign < 0f) ? 18.0f : 0.45f;

                Vector3 leftShoulder = s.Position - s.Right * (hw + leftShW);
                Vector3 rightShoulder = s.Position + s.Right * (hw + rightShW);
                Vector3 leftSkirt = s.Position - s.Right * (hw + leftSkirtOut) + Vector3.down * leftSkirtDrop;
                Vector3 rightSkirt = s.Position + s.Right * (hw + rightSkirtOut) + Vector3.down * rightSkirtDrop;

                int sVi = i * 6;
                shoulderVerts[sVi + 0] = leftSkirt;
                shoulderVerts[sVi + 1] = leftShoulder;
                shoulderVerts[sVi + 2] = leftPaved;
                shoulderVerts[sVi + 3] = rightPaved;
                shoulderVerts[sVi + 4] = rightShoulder;
                shoulderVerts[sVi + 5] = rightSkirt;

                shoulderUvs[sVi + 0] = new Vector2(0f, v);
                shoulderUvs[sVi + 1] = new Vector2(0.2f, v);
                shoulderUvs[sVi + 2] = new Vector2(0.4f, v);
                shoulderUvs[sVi + 3] = new Vector2(0.6f, v);
                shoulderUvs[sVi + 4] = new Vector2(0.8f, v);
                shoulderUvs[sVi + 5] = new Vector2(1f, v);

                if (i > 0)
                {
                    int pA = (i - 1) * 2;
                    int pB = i * 2;

                    // Assign paved quad to appropriate material submesh
                    List<int> targetTris = s.MaterialType == 2 ? trisGravel : (s.MaterialType == 1 ? trisPatched : trisWorn);
                    targetTris.Add(pA + 0); targetTris.Add(pB + 0); targetTris.Add(pB + 1);
                    targetTris.Add(pA + 0); targetTris.Add(pB + 1); targetTris.Add(pA + 1);

                    // Shoulder quads
                    int sA = (i - 1) * 6;
                    int sB = i * 6;

                    // Left skirt & shoulder
                    shoulderTris.Add(sA + 0); shoulderTris.Add(sB + 0); shoulderTris.Add(sB + 1);
                    shoulderTris.Add(sA + 0); shoulderTris.Add(sB + 1); shoulderTris.Add(sA + 1);
                    shoulderTris.Add(sA + 1); shoulderTris.Add(sB + 1); shoulderTris.Add(sB + 2);
                    shoulderTris.Add(sA + 1); shoulderTris.Add(sB + 2); shoulderTris.Add(sA + 2);

                    // Right shoulder & skirt
                    shoulderTris.Add(sA + 3); shoulderTris.Add(sB + 3); shoulderTris.Add(sB + 4);
                    shoulderTris.Add(sA + 3); shoulderTris.Add(sB + 4); shoulderTris.Add(sA + 4);
                    shoulderTris.Add(sA + 4); shoulderTris.Add(sB + 4); shoulderTris.Add(sB + 5);
                    shoulderTris.Add(sA + 4); shoulderTris.Add(sB + 5); shoulderTris.Add(sA + 5);
                }
            }

            // Create Paved Road Mesh with 3 submeshes
            var pavedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(RoadMeshPath);
            if (pavedMesh == null)
            {
                pavedMesh = new Mesh { name = "UttarakhandRouteRoadMesh" };
                pavedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                AssetDatabase.CreateAsset(pavedMesh, RoadMeshPath);
            }
            else
            {
                pavedMesh.Clear();
                pavedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            pavedMesh.vertices = pavedVerts;
            pavedMesh.uv = pavedUvs;
            pavedMesh.subMeshCount = 3;
            pavedMesh.SetTriangles(trisWorn.ToArray(), 0);
            pavedMesh.SetTriangles(trisPatched.ToArray(), 1);
            pavedMesh.SetTriangles(trisGravel.ToArray(), 2);
            pavedMesh.RecalculateNormals();
            pavedMesh.RecalculateBounds();
            EditorUtility.SetDirty(pavedMesh);

            // Load Materials & PhysicsMaterials
            var matWorn = AssetDatabase.LoadAssetAtPath<Material>(MatWornAsphaltPath);
            var matPatched = AssetDatabase.LoadAssetAtPath<Material>(MatPatchedPath);
            var matGravel = AssetDatabase.LoadAssetAtPath<Material>(MatGravelPotholePath);
            var matShoulder = AssetDatabase.LoadAssetAtPath<Material>(MatSoftShoulderPath);
            var asphaltPhysMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(AsphaltPhysicsMatPath);
            var shoulderPhysMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(ShoulderPhysicsMatPath);

            var oldRoadGo = parent.Find("MountainRoadMesh")?.gameObject;
            if (oldRoadGo != null) UnityEngine.Object.DestroyImmediate(oldRoadGo);

            var roadMeshGo = new GameObject("MountainRoadMesh");
            roadMeshGo.transform.SetParent(parent, false);
            roadMeshGo.isStatic = true;
            roadMeshGo.AddComponent<MeshFilter>().sharedMesh = pavedMesh;
            var mr = roadMeshGo.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new Material[] { matWorn, matPatched, matGravel };
            var pavedMc = roadMeshGo.AddComponent<MeshCollider>();
            pavedMc.sharedMesh = pavedMesh;
            if (asphaltPhysMat != null) pavedMc.material = asphaltPhysMat;

            // Create Soft Shoulders Mesh
            var shoulderMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShoulderMeshPath);
            if (shoulderMesh == null)
            {
                shoulderMesh = new Mesh { name = "UttarakhandRouteShoulderMesh" };
                shoulderMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                AssetDatabase.CreateAsset(shoulderMesh, ShoulderMeshPath);
            }
            else
            {
                shoulderMesh.Clear();
                shoulderMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            shoulderMesh.vertices = shoulderVerts;
            shoulderMesh.uv = shoulderUvs;
            shoulderMesh.triangles = shoulderTris.ToArray();
            shoulderMesh.RecalculateNormals();
            shoulderMesh.RecalculateBounds();
            EditorUtility.SetDirty(shoulderMesh);

            var oldShoulderGo = parent.Find("MountainRoad_SoftShoulders")?.gameObject;
            if (oldShoulderGo != null) UnityEngine.Object.DestroyImmediate(oldShoulderGo);

            var shoulderGo = new GameObject("MountainRoad_SoftShoulders");
            shoulderGo.transform.SetParent(parent, false);
            shoulderGo.isStatic = true;
            shoulderGo.tag = "SoftShoulder";
            shoulderGo.AddComponent<MeshFilter>().sharedMesh = shoulderMesh;
            var sMr = shoulderGo.AddComponent<MeshRenderer>();
            sMr.sharedMaterial = matShoulder;
            var shoulderMc = shoulderGo.AddComponent<MeshCollider>();
            shoulderMc.sharedMesh = shoulderMesh;
            if (shoulderPhysMat != null) shoulderMc.material = shoulderPhysMat;

            // Phase 6: Visually obvious Hazard Curb Strips along 35% Sheer-Cut Cliff Edges
            BuildSheerCutHazardCurbs(parent, samples);
        }

        private static void BuildSheerCutHazardCurbs(Transform parent, List<RoadSample> samples)
        {
            var oldCurbs = parent.Find("MountainRoad_SheerCurbs")?.gameObject;
            if (oldCurbs != null) UnityEngine.Object.DestroyImmediate(oldCurbs);

            var curbVerts = new List<Vector3>();
            var curbTris = new List<int>();
            var curbUvs = new List<Vector2>();

            bool inRun = false;
            int runStartVert = 0;

            for (int i = 0; i < samples.Count; i++)
            {
                RoadSample s = samples[i];
                if (!s.IsSheerCut)
                {
                    inRun = false;
                    continue;
                }

                float hw = s.RoadWidth * 0.5f;
                Vector3 khaiDir = -s.Right * s.HillsideSign;
                Vector3 innerEdge = s.Position + khaiDir * (hw - 0.14f);
                Vector3 topInner = innerEdge + Vector3.up * 0.14f;
                Vector3 topOuter = s.Position + khaiDir * (hw + 0.04f) + Vector3.up * 0.14f;
                Vector3 botOuter = s.Position + khaiDir * (hw + 0.04f) + Vector3.down * 0.10f;

                int baseIdx = curbVerts.Count;
                curbVerts.Add(innerEdge);
                curbVerts.Add(topInner);
                curbVerts.Add(topOuter);
                curbVerts.Add(botOuter);

                float v = s.Distance / 4f;
                curbUvs.Add(new Vector2(0f, v));
                curbUvs.Add(new Vector2(0.33f, v));
                curbUvs.Add(new Vector2(0.66f, v));
                curbUvs.Add(new Vector2(1f, v));

                if (inRun && baseIdx >= runStartVert + 4)
                {
                    int prev = baseIdx - 4;
                    for (int k = 0; k < 3; k++)
                    {
                        curbTris.Add(prev + k); curbTris.Add(baseIdx + k); curbTris.Add(baseIdx + k + 1);
                        curbTris.Add(prev + k); curbTris.Add(baseIdx + k + 1); curbTris.Add(prev + k + 1);
                    }
                }
                else
                {
                    inRun = true;
                    runStartVert = baseIdx;
                }
            }

            if (curbVerts.Count < 8) return;

            Mesh curbMesh = new Mesh { name = "SheerCutHazardCurbMesh" };
            curbMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            curbMesh.vertices = curbVerts.ToArray();
            curbMesh.uv = curbUvs.ToArray();
            curbMesh.triangles = curbTris.ToArray();
            curbMesh.RecalculateNormals();
            curbMesh.RecalculateBounds();

            Material hazardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SheerCliffHazard.mat");
            if (hazardMat == null)
            {
                hazardMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                hazardMat.name = "Mat_SheerCliffHazard";
                hazardMat.SetColor("_BaseColor", new Color(0.95f, 0.55f, 0.05f)); // Bright safety orange-amber edge
                AssetDatabase.CreateAsset(hazardMat, "Assets/_Project/Materials/Mat_SheerCliffHazard.mat");
            }

            var curbGo = new GameObject("MountainRoad_SheerCurbs");
            curbGo.transform.SetParent(parent, false);
            curbGo.isStatic = true;
            curbGo.AddComponent<MeshFilter>().sharedMesh = curbMesh;
            curbGo.AddComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        private static void PlaceRoadsideBarriersAndProps(
            Transform parent, Terrain terrain, Spline spline, float totalLength, List<RoadSample> samples)
        {
            var barrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "CrashBarrier.prefab"));
            var parapetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "StoneParapetWall.prefab"));
            var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "StoneRetainingWall.prefab"));
            var mandirPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "RoadsideMandir.prefab"));
            var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "MountainRock.prefab"));
            var signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "HairpinSign.prefab"));
            var milestonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "KilometerMilestone.prefab"));
            var archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Path.Combine(ProceduralAssetFactory.EnvPrefabsDir, "RoadArchway.prefab"));

            var barriersGroup = new GameObject("CrashBarriers");
            barriersGroup.transform.SetParent(parent, false);
            var parapetsGroup = new GameObject("StoneParapetWalls");
            parapetsGroup.transform.SetParent(parent, false);
            var wallsGroup = new GameObject("StoneRetainingWalls");
            wallsGroup.transform.SetParent(parent, false);
            var signsGroup = new GameObject("RoadSignsAndMilestones");
            signsGroup.transform.SetParent(parent, false);
            var shrinesGroup = new GameObject("RoadsideShrines");
            shrinesGroup.transform.SetParent(parent, false);
            var rocksGroup = new GameObject("RoadsideBoulders");
            rocksGroup.transform.SetParent(parent, false);

            if (archPrefab != null)
            {
                SpawnAtSplineT(archPrefab, signsGroup.transform, spline, 0.005f);
                SpawnAtSplineT(archPrefab, signsGroup.transform, spline, 0.992f);
            }

            // Roadside Hindu Shrines at 4 sacred locations
            if (mandirPrefab != null)
            {
                float[] shrineTs = { 0.09f, 0.22f, 0.42f, 0.98f };
                for (int s = 0; s < shrineTs.Length; s++)
                {
                    float st = shrineTs[s];
                    Vector3 sPos = (Vector3)spline.EvaluatePosition(st);
                    Vector3 sTan = ((Vector3)spline.EvaluateTangent(st)).normalized;
                    Vector3 sFlat = new Vector3(sTan.x, 0, sTan.z).normalized;
                    Vector3 sRight = Vector3.Cross(Vector3.up, sFlat).normalized;

                    int sIdx = Mathf.Clamp(Mathf.RoundToInt(st * (samples.Count - 1)), 0, samples.Count - 1);
                    float sSign = samples[sIdx].HillsideSign;
                    Vector3 sCutDir = (sSign >= 0f ? sRight : -sRight);
                    float sHw = samples[sIdx].RoadWidth * 0.5f;

                    Vector3 mandirPos = sPos + sCutDir * (sHw + SoftShoulderWidth + 1.8f);
                    mandirPos.y = terrain != null ? terrain.SampleHeight(mandirPos) + 0.1f : mandirPos.y;
                    Quaternion mandirRot = Quaternion.LookRotation(-sCutDir, Vector3.up);
                    SpawnProp(mandirPrefab, shrinesGroup.transform, mandirPos, mandirRot);
                }
            }

            float stepDist = 6.0f;
            int steps = Mathf.FloorToInt(totalLength / stepDist);
            float nextMilestone = 1000f;
            int lastSignStep = -20;
            var rng = new System.Random(777);

            for (int i = 3; i < steps - 3; i++)
            {
                float dist = i * stepDist;
                float t = dist / totalLength;
                Vector3 pos = (Vector3)spline.EvaluatePosition(t);
                Vector3 tan = ((Vector3)spline.EvaluateTangent(t)).normalized;
                Vector3 flatFwd = new Vector3(tan.x, 0f, tan.z).normalized;
                if (flatFwd.sqrMagnitude < 0.001f) continue;
                Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

                int sampleIdx = Mathf.Clamp(Mathf.RoundToInt(t * (samples.Count - 1)), 0, samples.Count - 1);
                RoadSample curSample = samples[sampleIdx];
                float sign = curSample.HillsideSign;
                float hw = curSample.RoadWidth * 0.5f;
                Vector3 khaiDir = (sign >= 0f ? -right : right);
                Vector3 cutDir = (sign >= 0f ? right : -right);

                // Sample terrain drop on valley side
                Vector3 valleyCheck = pos + khaiDir * 15f;
                float valleyH = terrain != null ? terrain.SampleHeight(valleyCheck) : pos.y - 10f;
                float drop = pos.y - valleyH;

                float tAhead = Mathf.Clamp01((dist + 16f) / totalLength);
                Vector3 tanAhead = ((Vector3)spline.EvaluateTangent(tAhead)).normalized;
                float turnAngle = Vector3.Angle(flatFwd, new Vector3(tanAhead.x, 0f, tanAhead.z).normalized);

                // Patchy Barriers Distribution:
                // ~38% steel crash barriers on sharp curves & deep drops
                // ~14% vintage stone parapet masonry walls
                // ~48% exposed open drops
                bool isRiverCrossing = (dist >= 5055f && dist <= 5130f);
                bool isBarrierSection = !isRiverCrossing && ((turnAngle > 9f) || (drop > 14f) || ((dist % 90f) < 22f));
                bool isParapetSection = !isRiverCrossing && !isBarrierSection && ((dist % 140f) < 32f);

                if (isBarrierSection && barrierPrefab != null)
                {
                    Vector3 bPos = pos + khaiDir * (hw + SoftShoulderWidth + 0.35f);
                    bPos.y = terrain != null ? Mathf.Max(terrain.SampleHeight(bPos), pos.y - 0.25f) : pos.y;
                    Quaternion bRot = Quaternion.LookRotation(flatFwd, Vector3.up);
                    SpawnProp(barrierPrefab, barriersGroup.transform, bPos, bRot);
                }
                else if (isParapetSection && parapetPrefab != null)
                {
                    Vector3 pPos = pos + khaiDir * (hw + SoftShoulderWidth + 0.35f);
                    pPos.y = terrain != null ? Mathf.Max(terrain.SampleHeight(pPos), pos.y - 0.25f) : pos.y;
                    Quaternion pRot = Quaternion.LookRotation(flatFwd, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
                    SpawnProp(parapetPrefab, parapetsGroup.transform, pPos, pRot);
                }

                // Stone Retaining Walls on cut slope (periodic steep cuts)
                if (wallPrefab != null && dist > 50f && (i % 3 == 0) && (turnAngle > 6f || (dist % 80f < 24f)))
                {
                    Vector3 wPos = pos + cutDir * (hw + SoftShoulderWidth + 0.75f);
                    wPos.y = terrain != null ? terrain.SampleHeight(wPos) - 0.1f : pos.y;
                    Quaternion wRot = Quaternion.LookRotation(flatFwd, Vector3.up);
                    SpawnProp(wallPrefab, wallsGroup.transform, wPos, wRot);
                }

                // Roadside rock boulders on cut ditch
                if (rockPrefab != null && dist > 50f && (i % 4 == 0))
                {
                    float rDist = hw + SoftShoulderWidth + 0.45f + (float)rng.NextDouble() * 0.9f;
                    Vector3 rPos = pos + cutDir * rDist;
                    rPos.y = terrain != null ? terrain.SampleHeight(rPos) : pos.y;
                    float rs = 0.65f + (float)rng.NextDouble() * 0.7f;
                    var rGo = SpawnProp(rockPrefab, rocksGroup.transform, rPos, Quaternion.Euler((float)rng.NextDouble() * 20f, (float)rng.NextDouble() * 360f, 0f));
                    rGo.transform.localScale = new Vector3(rs, rs * 0.75f, rs);
                }

                // Hairpin chevrons on sharp turns
                if (signPrefab != null && i - lastSignStep > 16 && t < 0.96f && turnAngle > 14f)
                {
                    Vector3 signPos = pos + (turnAngle > 0f ? -right : right) * (hw + SoftShoulderWidth + 0.65f);
                    Quaternion signRot = Quaternion.LookRotation(-flatFwd, Vector3.up);
                    SpawnProp(signPrefab, signsGroup.transform, signPos, signRot);
                    lastSignStep = i;
                }

                // Kilometer Milestones every 1 km
                if (milestonePrefab != null && dist >= nextMilestone && dist < totalLength - 150f)
                {
                    Vector3 mPos = pos + cutDir * (hw + SoftShoulderWidth + 0.55f);
                    Quaternion mRot = Quaternion.LookRotation(-flatFwd, Vector3.up);
                    SpawnProp(milestonePrefab, signsGroup.transform, mPos, mRot);
                    nextMilestone += 1000f;
                }
            }

            // Batch static barrier, parapet, and wall meshes for mobile 60 FPS performance
            BatchStaticChildren(barriersGroup.transform, "BatchedBarriers", 250f);
            BatchStaticChildren(parapetsGroup.transform, "BatchedParapets", 250f);
            BatchStaticChildren(wallsGroup.transform, "BatchedWalls", 250f);
        }

        private static void BatchStaticChildren(Transform group, string batchPrefix, float cellSize)
        {
            if (group == null) return;
            var renderers = group.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return;

            var buckets = new Dictionary<(Vector2Int cell, Material mat), List<CombineInstance>>();
            foreach (var mr in renderers)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mr.sharedMaterial == null) continue;

                Vector3 p = mr.transform.position;
                var cell = new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
                var key = (cell, mr.sharedMaterial);
                if (!buckets.TryGetValue(key, out var list))
                {
                    list = new List<CombineInstance>();
                    buckets[key] = list;
                }

                list.Add(new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    transform = mr.transform.localToWorldMatrix
                });
                mr.enabled = false;
            }

            var combinedParent = new GameObject($"{batchPrefix}_Combined");
            combinedParent.transform.SetParent(group, false);
            combinedParent.isStatic = true;

            int idx = 0;
            foreach (var kv in buckets)
            {
                var combinedMesh = new Mesh
                {
                    name = $"{batchPrefix}_{idx++}",
                    indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
                };
                combinedMesh.CombineMeshes(kv.Value.ToArray(), true, true);

                var chunkGo = new GameObject(combinedMesh.name);
                chunkGo.transform.SetParent(combinedParent.transform, false);
                chunkGo.isStatic = true;
                chunkGo.AddComponent<MeshFilter>().sharedMesh = combinedMesh;
                chunkGo.AddComponent<MeshRenderer>().sharedMaterial = kv.Key.mat;
            }
        }

        private static void SpawnAtSplineT(GameObject prefab, Transform parent, Spline spline, float t)
        {
            Vector3 pos = (Vector3)spline.EvaluatePosition(t);
            Vector3 tan = ((Vector3)spline.EvaluateTangent(t)).normalized;
            Vector3 flat = new Vector3(tan.x, 0f, tan.z).normalized;
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(flat, Vector3.up);
            SpawnProp(prefab, parent, pos, rot);
        }

        private static GameObject SpawnProp(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = UnityEngine.Object.Instantiate(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        private static void CreateAlaknandaRiverWater()
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "AlaknandaRiver_Water";
            water.transform.position = new Vector3(340f, 15.5f, 340f);
            water.transform.localScale = new Vector3(90f, 1f, 90f);
            UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());

            var mr = water.GetComponent<MeshRenderer>();
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_NainiLakeWater.mat");
            if (waterMat != null) mr.sharedMaterial = waterMat;
        }

        private static void CreateLandmarkSignboards(Terrain terrain, List<Vector3> waypoints)
        {
            var root = new GameObject("Uttarakhand_Landmarks");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material boardMat = ProceduralAssetFactory.GetOrCreateMaterial(
                "Assets/_Project/Materials/Mat_HighwaySignGreen.mat", urpLit, new Color(0.06f, 0.32f, 0.16f), 0.2f, true);
            Material postMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_CrashBarrier.mat");

            for (int i = 0; i < Landmarks.Length; i++)
            {
                var lm = Landmarks[i];
                int idx = Mathf.Clamp(lm.KnotIndex, 0, waypoints.Count - 1);
                Vector3 wp = waypoints[idx];
                Vector3 signPos = wp + new Vector3(5.5f, 0f, 0f);
                if (terrain != null)
                {
                    signPos.y = terrain.SampleHeight(signPos) + terrain.transform.position.y;
                }

                var sign = new GameObject($"Sign_{lm.Title.Replace(" ", "_")}");
                sign.transform.SetParent(root.transform, false);
                sign.transform.position = signPos;

                if (idx > 0)
                {
                    Vector3 prev = waypoints[idx - 1];
                    Vector3 dir = (wp - prev).normalized;
                    sign.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }

                var postL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                postL.name = "Post_L";
                postL.transform.SetParent(sign.transform, false);
                postL.transform.localPosition = new Vector3(-1.45f, 1.4f, 0f);
                postL.transform.localScale = new Vector3(0.09f, 1.4f, 0.09f);
                UnityEngine.Object.DestroyImmediate(postL.GetComponent<Collider>());
                if (postMat != null) postL.GetComponent<Renderer>().sharedMaterial = postMat;

                var postR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                postR.name = "Post_R";
                postR.transform.SetParent(sign.transform, false);
                postR.transform.localPosition = new Vector3(1.45f, 1.4f, 0f);
                postR.transform.localScale = new Vector3(0.09f, 1.4f, 0.09f);
                UnityEngine.Object.DestroyImmediate(postR.GetComponent<Collider>());
                if (postMat != null) postR.GetComponent<Renderer>().sharedMaterial = postMat;

                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "Board";
                board.transform.SetParent(sign.transform, false);
                board.transform.localPosition = new Vector3(0f, 2.5f, 0f);
                board.transform.localScale = new Vector3(3.3f, 1.25f, 0.08f);
                UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
                board.GetComponent<Renderer>().sharedMaterial = boardMat;

                var titleTmp = CreateBoardTmp(sign.transform, "TitleTmp", new Vector3(0f, 2.75f, -0.06f), 2.1f, Color.white);
                titleTmp.text = lm.Title;
                var subTmp = CreateBoardTmp(sign.transform, "SubTmp", new Vector3(0f, 2.30f, -0.06f), 1.35f, new Color(0.95f, 0.85f, 0.35f));
                subTmp.text = lm.Subtitle;
            }
        }

        private static TextMeshPro CreateBoardTmp(Transform parent, string name, Vector3 localPos, float fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(3.1f, 0.55f);
            return tmp;
        }

        private static void CreateRoadHazardZones(List<Vector3> waypoints)
        {
            var root = new GameObject("Uttarakhand_Hazards");

            int mudIdx = Mathf.Clamp(36, 0, waypoints.Count - 1);
            Vector3 mudPos = waypoints[mudIdx];
            var mudGo = new GameObject("Hazard_Mudslide_Landslide");
            mudGo.transform.SetParent(root.transform, false);
            mudGo.transform.position = mudPos + Vector3.up * 0.15f;
            var mudBox = mudGo.AddComponent<BoxCollider>();
            mudBox.isTrigger = true;
            mudBox.size = new Vector3(14f, 4f, 45f);
            var mudZone = mudGo.AddComponent<RoadHazardZone>();
            var mudSo = new SerializedObject(mudZone);
            mudSo.FindProperty("hazardType").enumValueIndex = (int)RoadHazardType.MudSlide;
            mudSo.FindProperty("gripMultiplier").floatValue = 0.52f;
            mudSo.ApplyModifiedPropertiesWithoutUndo();

            var mudDecal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mudDecal.name = "MudPatch_Visual";
            mudDecal.transform.SetParent(mudGo.transform, false);
            mudDecal.transform.localPosition = Vector3.zero;
            mudDecal.transform.localScale = new Vector3(10f, 0.05f, 38f);
            UnityEngine.Object.DestroyImmediate(mudDecal.GetComponent<Collider>());
            var mudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_MudSlide.mat");
            if (mudMat != null) mudDecal.GetComponent<Renderer>().sharedMaterial = mudMat;

            int waterIdx = Mathf.Clamp(58, 0, waypoints.Count - 1);
            Vector3 waterPos = waypoints[waterIdx];
            var streamGo = new GameObject("Hazard_Waterfall_StreamCrossing");
            streamGo.transform.SetParent(root.transform, false);
            streamGo.transform.position = waterPos + Vector3.up * 0.15f;
            var streamBox = streamGo.AddComponent<BoxCollider>();
            streamBox.isTrigger = true;
            streamBox.size = new Vector3(14f, 4f, 32f);
            var streamZone = streamGo.AddComponent<RoadHazardZone>();
            var streamSo = new SerializedObject(streamZone);
            streamSo.FindProperty("hazardType").enumValueIndex = (int)RoadHazardType.WaterStream;
            streamSo.FindProperty("gripMultiplier").floatValue = 0.58f;
            streamSo.ApplyModifiedPropertiesWithoutUndo();

            var waterDecal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterDecal.name = "WaterCrossing_Visual";
            waterDecal.transform.SetParent(streamGo.transform, false);
            waterDecal.transform.localPosition = Vector3.zero;
            waterDecal.transform.localScale = new Vector3(10f, 0.06f, 26f);
            UnityEngine.Object.DestroyImmediate(waterDecal.GetComponent<Collider>());
            var streamMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_WaterStream.mat");
            if (streamMat != null) waterDecal.GetComponent<Renderer>().sharedMaterial = streamMat;
        }

        private static UttarakhandRouteConfig CreateRouteConfigManager()
        {
            var go = new GameObject("[UttarakhandRouteManager]");
            var config = go.AddComponent<UttarakhandRouteConfig>();
            config.startElevationMeters = 38f;
            config.ridge1CrestElevationMeters = 170f;
            config.valley1ElevationMeters = 115f;
            config.ridge2CrestElevationMeters = 305f;
            config.valley2ElevationMeters = 225f;
            config.summitElevationMeters = 440f;
            config.routeLengthKm = 7.35f;
            config.riverCanyonDepthMeters = 72f;

            config.singleLaneBaseWidth = BaseSingleLaneWidth;
            config.passingBayWidth = PassingBayWidth;
            config.hairpinWidth = HairpinWidth;
            config.passingBayIntervalMeters = 190f;
            config.softShoulderWidthMeters = SoftShoulderWidth;
            config.softShoulderFriction = 0.40f;
            config.barrierCoveragePercent = 38f;
            config.parapetWallCoveragePercent = 14f;

            config.softShoulderGrip = 0.42f;
            config.softShoulderDrag = 1100f;
            config.softShoulderSink = 1400f;
            config.tiltThresholdDeg = 32f;
            config.tiltTimeoutSec = 0.70f;
            config.fallDropThreshold = 8.0f;
            config.screenFadeDurationSec = 0.40f;

            config.hillsideCutSlope = HillsideCutSlope;
            config.hillsideDropSlope = HillsideDropSlope;
            config.roadBedFlattenWidth = 6.2f;
            config.hillsideBlendDistance = MaxCarveDistance;
            config.asphaltGrip = 1.0f;
            config.mudslideGrip = 0.52f;
            config.waterfallStreamGrip = 0.58f;
            config.targetFrameRate = 60;

            // Phase 5: Single-Lane Oncoming Traffic & Yielding
            config.maxActiveVehicles = 4;
            config.oncomingTrafficProbability = 0.70f;
            config.trafficYieldRule = HillDrive.Gameplay.Traffic.YieldRuleType.AiAlwaysYields;
            config.passingBayTuckOffset = 1.45f;
            config.aiReverseSpeedMs = 2.4f;
            config.aiHonkDuration = 1.4f;
            return config;
        }

        private static void EnsureSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i].enabled = true;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static float RidgedNoise(float x, float z, int octaves)
        {
            float sum = 0f;
            float freq = 1f;
            float amp = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = Mathf.PerlinNoise(x * freq, z * freq);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                sum += r * r * amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum;
        }
    }
}
